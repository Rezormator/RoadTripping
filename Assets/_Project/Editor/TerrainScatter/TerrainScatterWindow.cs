using System.Collections.Generic;
using System.Linq;
using RoadTripping.EditorTools.TerrainPainting;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    public class TerrainScatterWindow : EditorWindow
    {
        private enum BrushMode
        {
            Off,
            Erase,
            Add
        }

        private static readonly ScatterKind[] Kinds = { ScatterKind.Trees, ScatterKind.Grass, ScatterKind.Rocks };
        private static readonly string[] KindTitles = { "Trees", "Grass", "Rocks" };
        private static readonly string[] BrushModes = { "Off", "Erase", "Add" };
        private const double AutoApplyDelay = 0.6;
        private const string RadiusPref = "RoadTripping.TerrainScatter.EraseRadius";

        [SerializeField] private TerrainTargetMode targetMode;
        [SerializeField] private GameObject group;
        [SerializeField] private bool autoApply;
        [SerializeField] private float brushRadius = 10f;
        [SerializeField] private float brushStrength = 1f;
        [SerializeField] private ScatterKind addKind = ScatterKind.Trees;

        private TerrainScatterPreset preset;
        private SerializedObject serialized;
        private Vector2 scroll;
        private readonly Dictionary<ScatterKind, int> counts = new Dictionary<ScatterKind, int>();
        private bool countsDirty = true;
        private double applyAt = -1;
        private readonly HashSet<ScatterKind> pending = new HashSet<ScatterKind>();

        private BrushMode brush;
        private TerrainScatterEraser.Groups eraseGroups = new TerrainScatterEraser.Groups { trees = true, grass = true, rocks = true };
        private readonly HashSet<TerrainData> strokeUndo = new HashSet<TerrainData>();
        private TerrainScatterBrush.Stroke addStroke;
        private Vector3 lastDab;
        private int strokeUndoGroup;

        [MenuItem("Tools/Terrain Auto Scatter")]
        private static void Open()
        {
            GetWindow<TerrainScatterWindow>("Terrain Auto Scatter");
        }

        private void OnEnable()
        {
            brushRadius = EditorPrefs.GetFloat(RadiusPref, brushRadius);
            EditorApplication.update += Tick;
            EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                preset = TerrainScatterDefaults.EnsureDefault();
                Repaint();
            };
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            SetBrush(BrushMode.Off);
        }

        private void OnSelectionChange()
        {
            if (targetMode == TerrainTargetMode.Selected)
            {
                countsDirty = true;
                Repaint();
            }
        }

        private void OnFocus() => countsDirty = true;

        private List<Terrain> Targets() => TerrainPaintTarget.Collect(targetMode, group);

        private void Tick()
        {
            if (applyAt < 0 || EditorApplication.timeSinceStartup < applyAt)
                return;
            applyAt = -1;
            if (preset != null && pending.Count > 0)
                TerrainScatterer.Scatter(preset, pending.ToList(), Targets());
            pending.Clear();
            countsDirty = true;
            Repaint();
        }

        private void OnGUI()
        {
            if (preset == null)
                preset = TerrainScatterDefaults.EnsureDefault();
            if (serialized == null || serialized.targetObject != preset)
                serialized = new SerializedObject(preset);
            serialized.Update();

            List<Terrain> terrains = Targets();
            if (countsDirty)
            {
                foreach (ScatterKind kind in Kinds)
                    counts[kind] = TerrainScatterer.Count(preset, kind, terrains);
                countsDirty = false;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawTarget(terrains);
            DrawRoadLimit();
            for (int i = 0; i < Kinds.Length; i++)
                DrawKind(Kinds[i], KindTitles[i], terrains);
            DrawBrush();
            EditorGUILayout.EndScrollView();

            serialized.ApplyModifiedProperties();
            DrawFooter(terrains);
        }

        private void DrawTarget(List<Terrain> terrains)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUI.BeginChangeCheck();
                targetMode = (TerrainTargetMode)EditorGUILayout.EnumPopup("Scatter on", targetMode);
                if (targetMode == TerrainTargetMode.Group)
                    group = (GameObject)EditorGUILayout.ObjectField("Group", group, typeof(GameObject), true);
                if (EditorGUI.EndChangeCheck())
                    countsDirty = true;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"Terrains: {terrains.Count}");
                    using (new EditorGUI.DisabledScope(terrains.Count == 0))
                    {
                        if (GUILayout.Button("Select", GUILayout.Width(70)))
                            Selection.objects = terrains.Select(t => (Object)t.gameObject).ToArray();
                    }
                }
            }
        }

        private void DrawRoadLimit()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                string key = "TerrainScatter.Fold.Road";
                bool open = SessionState.GetBool(key, false);
                using (new EditorGUILayout.HorizontalScope())
                {
                    open = EditorGUILayout.Foldout(open, "Near road only", true, EditorStyles.foldoutHeader);
                    SerializedProperty on = serialized.FindProperty("nearRoadOnly");
                    on.boolValue = EditorGUILayout.Toggle(on.boolValue, GUILayout.Width(18));
                }
                SessionState.SetBool(key, open);
                if (!open)
                    return;
                using (new EditorGUI.DisabledScope(!serialized.FindProperty("nearRoadOnly").boolValue))
                {
                    EditorGUILayout.PropertyField(serialized.FindProperty("maxRoadDistance"));
                    EditorGUILayout.PropertyField(serialized.FindProperty("roadFade"));
                }
                EditorGUILayout.PropertyField(serialized.FindProperty("seed"));
            }
        }

        private void DrawKind(ScatterKind kind, string title, List<Terrain> terrains)
        {
            SerializedProperty rules = serialized.FindProperty(FieldName(kind));
            SerializedProperty enabled = rules.FindPropertyRelative("enabled");
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                string key = "TerrainScatter.Fold." + title;
                bool open = SessionState.GetBool(key, true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    open = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(counts.TryGetValue(kind, out int n) ? n.ToString("N0") : "-", EditorStyles.miniLabel);
                    using (new EditorGUI.DisabledScope(terrains.Count == 0))
                    {
                        if (GUILayout.Button("Scatter", EditorStyles.miniButtonLeft, GUILayout.Width(58)))
                            Run(new[] { kind }, terrains);
                        if (GUILayout.Button("Clear", EditorStyles.miniButtonRight, GUILayout.Width(46)))
                            Clear(new[] { kind }, terrains);
                    }
                    enabled.boolValue = EditorGUILayout.Toggle(enabled.boolValue, GUILayout.Width(18));
                }
                SessionState.SetBool(key, open);
                if (!open)
                    return;

                EditorGUI.BeginChangeCheck();
                using (new EditorGUI.DisabledScope(!enabled.boolValue))
                {
                    DrawItems(rules, kind != ScatterKind.Trees, "TerrainScatter.Fold.Items." + title);
                    SubHeader("Amount");
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("density"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("scale"));
                    if (kind == ScatterKind.Trees)
                    {
                        EditorGUILayout.PropertyField(rules.FindPropertyRelative("minSpacing"));
                        EditorGUILayout.PropertyField(rules.FindPropertyRelative("rotationRange"));
                    }
                    SubHeader("Where");
                    DrawLayerChips(rules.FindPropertyRelative("allowedLayers"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("minLayerWeight"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("maxSlope"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("roadClearance"));
                    SubHeader("Clumps");
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("clumpScale"));
                    EditorGUILayout.PropertyField(rules.FindPropertyRelative("clumping"));
                    if (kind != ScatterKind.Trees)
                    {
                        SubHeader("Placement");
                        EditorGUILayout.PropertyField(rules.FindPropertyRelative("alignToSlope"));
                        EditorGUILayout.PropertyField(rules.FindPropertyRelative("positionJitter"));
                        if (HasTextures(rules))
                        {
                            EditorGUILayout.PropertyField(rules.FindPropertyRelative("textureMode"));
                            EditorGUILayout.PropertyField(rules.FindPropertyRelative("dryTint"));
                        }
                    }
                }
                if (EditorGUI.EndChangeCheck() && autoApply && kind != ScatterKind.Trees)
                {
                    pending.Add(kind);
                    applyAt = EditorApplication.timeSinceStartup + AutoApplyDelay;
                }
            }
        }

        private void DrawItems(SerializedProperty rules, bool allowTextures, string foldKey)
        {
            SerializedProperty items = rules.FindPropertyRelative("items");
            EditorGUILayout.Space(2);
            bool open = EditorGUILayout.Foldout(SessionState.GetBool(foldKey, false), $"Objects ({items.arraySize})", true);
            SessionState.SetBool(foldKey, open);
            if (!open)
                return;
            int remove = -1;
            for (int i = 0; i < items.arraySize; i++)
            {
                SerializedProperty item = items.GetArrayElementAtIndex(i);
                SerializedProperty prefab = item.FindPropertyRelative("prefab");
                SerializedProperty texture = item.FindPropertyRelative("texture");
                Object asset = prefab.objectReferenceValue != null ? prefab.objectReferenceValue : texture.objectReferenceValue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    Rect thumb = GUILayoutUtility.GetRect(36, 36, GUILayout.Width(36), GUILayout.Height(36));
                    Texture preview = asset != null ? AssetPreview.GetAssetPreview(asset) ?? AssetPreview.GetMiniThumbnail(asset) : null;
                    if (preview != null)
                        GUI.DrawTexture(thumb, preview, ScaleMode.ScaleToFit);
                    else
                        EditorGUI.DrawRect(thumb, new Color(0f, 0f, 0f, 0.2f));
                    if (asset != null && AssetPreview.IsLoadingAssetPreview(asset.GetInstanceID()))
                        Repaint();
                    using (new EditorGUILayout.VerticalScope())
                    {
                        if (prefab.objectReferenceValue != null || !allowTextures)
                            EditorGUILayout.PropertyField(prefab, GUIContent.none);
                        else
                            EditorGUILayout.PropertyField(texture, GUIContent.none);
                        SerializedProperty weight = item.FindPropertyRelative("weight");
                        weight.floatValue = EditorGUILayout.Slider("Weight", weight.floatValue, 0f, 5f);
                    }
                    if (GUILayout.Button("✕", GUILayout.Width(22), GUILayout.Height(36)))
                        remove = i;
                }
            }
            if (remove >= 0)
                items.DeleteArrayElementAtIndex(remove);

            Rect drop = GUILayoutUtility.GetRect(0, 26, GUILayout.ExpandWidth(true));
            GUI.Box(drop, allowTextures ? "Drop prefabs or textures here" : "Drop prefabs here", EditorStyles.helpBox);
            Event e = Event.current;
            if (!drop.Contains(e.mousePosition) || (e.type != EventType.DragUpdated && e.type != EventType.DragPerform))
                return;
            Object[] dropped = DragAndDrop.objectReferences
                .Where(o => o is GameObject || (allowTextures && o is Texture2D)).ToArray();
            DragAndDrop.visualMode = dropped.Length > 0 ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
            if (e.type == EventType.DragPerform && dropped.Length > 0)
            {
                DragAndDrop.AcceptDrag();
                foreach (Object o in dropped)
                {
                    items.InsertArrayElementAtIndex(items.arraySize);
                    SerializedProperty added = items.GetArrayElementAtIndex(items.arraySize - 1);
                    added.FindPropertyRelative("prefab").objectReferenceValue = o as GameObject;
                    added.FindPropertyRelative("texture").objectReferenceValue = o as Texture2D;
                    added.FindPropertyRelative("weight").floatValue = 1f;
                }
                GUI.changed = true;
            }
            e.Use();
        }

        private static void DrawLayerChips(SerializedProperty allowed)
        {
            var names = new HashSet<string>();
            for (int i = 0; i < allowed.arraySize; i++)
            {
                Object layer = allowed.GetArrayElementAtIndex(i).objectReferenceValue;
                if (layer != null)
                    names.Add(layer.name);
            }

            PaintLayer[] all = (PaintLayer[])System.Enum.GetValues(typeof(PaintLayer));
            const int perRow = 4;
            for (int start = 0; start < all.Length; start += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int i = start; i < Mathf.Min(start + perRow, all.Length); i++)
                    {
                        string layerName = "TL_" + all[i];
                        bool on = names.Contains(layerName);
                        bool now = GUILayout.Toggle(on, ObjectNames.NicifyVariableName(all[i].ToString()), EditorStyles.miniButton);
                        if (now == on)
                            continue;
                        if (now)
                        {
                            TerrainLayer asset = FindLayer(layerName);
                            if (asset == null)
                                continue;
                            allowed.InsertArrayElementAtIndex(allowed.arraySize);
                            allowed.GetArrayElementAtIndex(allowed.arraySize - 1).objectReferenceValue = asset;
                        }
                        else
                        {
                            for (int k = allowed.arraySize - 1; k >= 0; k--)
                            {
                                Object layer = allowed.GetArrayElementAtIndex(k).objectReferenceValue;
                                if (layer == null || layer.name == layerName)
                                {
                                    allowed.GetArrayElementAtIndex(k).objectReferenceValue = null;
                                    allowed.DeleteArrayElementAtIndex(k);
                                }
                            }
                        }
                    }
                }
            }
            if (names.Count == 0)
                EditorGUILayout.LabelField("No layer picked: placed on any ground.", EditorStyles.miniLabel);
        }

        private static TerrainLayer FindLayer(string name)
        {
            return AssetDatabase.FindAssets(name + " t:TerrainLayer")
                .Select(g => AssetDatabase.LoadAssetAtPath<TerrainLayer>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(l => l != null && l.name == name);
        }

        private static bool HasTextures(SerializedProperty rules)
        {
            SerializedProperty items = rules.FindPropertyRelative("items");
            for (int i = 0; i < items.arraySize; i++)
                if (items.GetArrayElementAtIndex(i).FindPropertyRelative("texture").objectReferenceValue != null)
                    return true;
            return false;
        }

        private static void SubHeader(string text)
        {
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField(text, EditorStyles.miniBoldLabel);
        }

        private void DrawBrush()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
                var mode = (BrushMode)GUILayout.Toolbar((int)brush, BrushModes);
                if (mode != brush)
                    SetBrush(mode);

                EditorGUI.BeginChangeCheck();
                brushRadius = EditorGUILayout.Slider("Radius", brushRadius, 1f, 100f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat(RadiusPref, brushRadius);
                    SceneView.RepaintAll();
                }

                if (brush == BrushMode.Add)
                {
                    addKind = (ScatterKind)GUILayout.Toolbar((int)addKind, KindTitles);
                    brushStrength = EditorGUILayout.Slider("Strength", brushStrength, 0.1f, 1f);
                }
                else
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        eraseGroups.trees = GUILayout.Toggle(eraseGroups.trees, "Trees", EditorStyles.miniButtonLeft);
                        eraseGroups.grass = GUILayout.Toggle(eraseGroups.grass, "Grass", EditorStyles.miniButtonMid);
                        eraseGroups.rocks = GUILayout.Toggle(eraseGroups.rocks, "Rocks", EditorStyles.miniButtonRight);
                    }
                }

                if (brush != BrushMode.Off)
                    EditorGUILayout.LabelField("Drag over a terrain. Shift + wheel: radius, Esc: stop, Ctrl+Z: undo a stroke.",
                        EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void DrawFooter(List<Terrain> terrains)
        {
            EditorGUILayout.Space(2);
            autoApply = EditorGUILayout.ToggleLeft("Auto apply grass and rocks", autoApply);
            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(terrains.Count == 0))
            {
                if (GUILayout.Button("Scatter all", GUILayout.Height(28)))
                    Run(Kinds, terrains);
                if (GUILayout.Button("Clear all", GUILayout.Height(28), GUILayout.Width(80)))
                    Clear(Kinds, terrains);
            }
        }

        private static string FieldName(ScatterKind kind) => kind == ScatterKind.Trees ? "trees" : kind == ScatterKind.Grass ? "grass" : "rocks";

        private void SetBrush(BrushMode mode)
        {
            if (brush == mode)
                return;
            brush = mode;
            SceneView.duringSceneGui -= OnSceneGUI;
            if (mode != BrushMode.Off)
                SceneView.duringSceneGui += OnSceneGUI;
            SceneView.RepaintAll();
            Repaint();
        }

        private void OnSceneGUI(SceneView view)
        {
            if (preset == null)
                return;

            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout)
                HandleUtility.AddDefaultControl(id);

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                SetBrush(BrushMode.Off);
                e.Use();
                return;
            }

            if (e.type == EventType.ScrollWheel && e.shift)
            {
                float delta = Mathf.Abs(e.delta.y) > Mathf.Abs(e.delta.x) ? e.delta.y : e.delta.x;
                brushRadius = Mathf.Clamp(brushRadius * (1f - delta * 0.03f), 1f, 100f);
                EditorPrefs.SetFloat(RadiusPref, brushRadius);
                e.Use();
                Repaint();
            }

            if (e.type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                Undo.CollapseUndoOperations(strokeUndoGroup);
                addStroke = null;
                countsDirty = true;
                Repaint();
                e.Use();
                return;
            }

            List<Terrain> terrains = Targets();
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TerrainScatterEraser.Raycast(ray, terrains, out RaycastHit hit))
                return;

            bool adding = brush == BrushMode.Add;
            bool active = adding || eraseGroups.Any;
            Color tint = !active ? Color.gray : adding ? new Color(0.35f, 0.9f, 0.4f) : new Color(1f, 0.35f, 0.25f);
            Handles.color = new Color(tint.r, tint.g, tint.b, 0.12f);
            Handles.DrawSolidDisc(hit.point, hit.normal, brushRadius);
            Handles.color = tint;
            Handles.DrawWireDisc(hit.point, hit.normal, brushRadius, 2f);

            if (e.button == 0 && !e.alt && active)
            {
                if (e.type == EventType.MouseDown)
                {
                    strokeUndo.Clear();
                    Undo.IncrementCurrentGroup();
                    Undo.SetCurrentGroupName(adding ? "Paint Scatter" : "Erase Scatter");
                    strokeUndoGroup = Undo.GetCurrentGroup();
                    GUIUtility.hotControl = id;
                    if (adding)
                        addStroke = TerrainScatterBrush.Begin(preset, addKind);
                    lastDab = new Vector3(float.MaxValue, 0f, 0f);
                }
                if (e.type == EventType.MouseDown || (e.type == EventType.MouseDrag && GUIUtility.hotControl == id))
                {
                    if (adding)
                    {
                        if (addStroke != null && (hit.point - lastDab).sqrMagnitude >= brushRadius * brushRadius * 0.25f)
                        {
                            TerrainScatterBrush.Add(addStroke, hit.point, brushRadius, brushStrength, preset, addKind, terrains);
                            lastDab = hit.point;
                        }
                    }
                    else
                    {
                        TerrainScatterEraser.Erase(hit.point, brushRadius, preset, eraseGroups, terrains, strokeUndo);
                    }
                    e.Use();
                }
            }

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
                view.Repaint();
        }

        private void Run(IList<ScatterKind> kinds, List<Terrain> terrains)
        {
            TerrainScatterer.Scatter(preset, kinds, terrains);
            countsDirty = true;
            GUIUtility.ExitGUI();
        }

        private void Clear(IList<ScatterKind> kinds, List<Terrain> terrains)
        {
            foreach (ScatterKind kind in kinds)
                TerrainScatterer.Clear(preset, kind, terrains);
            countsDirty = true;
            GUIUtility.ExitGUI();
        }
    }
}
