using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainPainting
{
    public class TerrainPaintWindow : EditorWindow
    {
        public const string PresetFolder = "Assets/_Project/World/Terrain/Presets";

        private static readonly string[] Tabs = { "Target", "Layers", "Auto Paint", "Fill / Clear" };
        private const double AutoApplyDelay = 0.5;

        [SerializeField] private int tab;
        [SerializeField] private TerrainPaintPreset preset;
        [SerializeField] private TerrainTargetMode targetMode;
        [SerializeField] private GameObject group;
        [SerializeField] private bool autoApply;
        [SerializeField] private PaintLayer fillLayer;

        private List<TerrainPaintPreset> presets = new List<TerrainPaintPreset>();
        private SerializedObject serialized;
        private Vector2 scroll;
        private double applyAt = -1;
        private bool applyRegenerates;
        private bool applyPaints;

        [MenuItem("Tools/Terrain Paint")]
        private static void Open()
        {
            GetWindow<TerrainPaintWindow>("Terrain Paint");
        }

        private void OnEnable()
        {
            RefreshPresets();
            EditorApplication.update += Tick;
            EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                TerrainPaintDefaults.EnsureDefaults();
                RefreshPresets();
                Repaint();
            };
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
        }

        private void OnFocus()
        {
            RefreshPresets();
        }

        private void OnSelectionChange()
        {
            if (targetMode == TerrainTargetMode.Selected)
                Repaint();
        }

        private void RefreshPresets()
        {
            presets = AssetDatabase.FindAssets("t:" + nameof(TerrainPaintPreset))
                .Select(guid => AssetDatabase.LoadAssetAtPath<TerrainPaintPreset>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(p => p != null)
                .OrderBy(p => p.name)
                .ToList();
            if (preset == null && presets.Count > 0)
                preset = presets[0];
        }

        private void Tick()
        {
            if (applyAt < 0 || EditorApplication.timeSinceStartup < applyAt)
                return;
            applyAt = -1;
            if (preset != null && applyRegenerates)
                TerrainLayerGenerator.Generate(preset, TerrainLayerGenerator.AllLayers);
            if (applyPaints)
                RunAutoPaint(false);
            applyRegenerates = false;
            applyPaints = false;
        }

        private void Schedule(bool regenerate)
        {
            applyAt = EditorApplication.timeSinceStartup + AutoApplyDelay;
            if (regenerate)
                applyRegenerates = true;
            else
                applyPaints = true;
        }

        private List<Terrain> Targets() => TerrainPaintTarget.Collect(targetMode, group);

        private void RunAutoPaint(bool regenerate)
        {
            if (preset != null)
                TerrainAutoPainter.Apply(preset, Targets(), regenerate);
        }

        private void OnGUI()
        {
            DrawPresetBar();
            if (preset == null)
            {
                EditorGUILayout.HelpBox("No preset selected.", MessageType.Info);
                return;
            }
            if (serialized == null || serialized.targetObject != preset)
                serialized = new SerializedObject(preset);
            serialized.Update();

            EditorGUILayout.Space();
            tab = GUILayout.Toolbar(tab, Tabs);
            EditorGUILayout.Space();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawTarget(); break;
                case 1: DrawLayers(); break;
                case 2: DrawAutoPaint(); break;
                case 3: DrawFillClear(); break;
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawPresetBar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int index = Mathf.Max(0, presets.IndexOf(preset));
                string[] names = presets.Select(p => p.name).ToArray();
                int picked = EditorGUILayout.Popup("Preset", index, names);
                if (presets.Count > 0 && (picked != index || preset == null))
                    preset = presets[picked];
                if (GUILayout.Button("New", GUILayout.Width(50)))
                    CreatePreset();
                if (GUILayout.Button("Restore", GUILayout.Width(65)) &&
                    EditorUtility.DisplayDialog("Terrain Paint", "Overwrite the default presets with their original values?", "Overwrite", "Cancel"))
                {
                    TerrainPaintDefaults.CreateAll(overwrite: true);
                    RefreshPresets();
                }
            }
            if (preset != null && !string.IsNullOrEmpty(preset.description))
                EditorGUILayout.LabelField(preset.description, EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawTarget()
        {
            targetMode = (TerrainTargetMode)EditorGUILayout.EnumPopup("Paint", targetMode);
            if (targetMode == TerrainTargetMode.Group)
                group = (GameObject)EditorGUILayout.ObjectField("Group", group, typeof(GameObject), true);

            List<Terrain> terrains = Targets();
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Terrains in target: {terrains.Count}");
                using (new EditorGUI.DisabledScope(terrains.Count == 0))
                {
                    if (GUILayout.Button("Select", GUILayout.Width(70)))
                        Selection.objects = terrains.Select(t => (Object)t.gameObject).ToArray();
                }
            }
        }

        private void DrawLayers()
        {
            EditorGUI.BeginChangeCheck();
            Section("Texture style", null, "style", "textureSize", "colorSteps", "noiseCells");
            foreach (PaintLayer layer in TerrainLayerGenerator.AllLayers)
                DrawLayer(layer);
            bool changed = EditorGUI.EndChangeCheck();
            serialized.ApplyModifiedProperties();
            if (changed && autoApply)
                Schedule(true);

            EditorGUILayout.Space();
            autoApply = EditorGUILayout.ToggleLeft("Auto apply", autoApply);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Regenerate textures"))
                    TerrainLayerGenerator.Generate(preset, TerrainLayerGenerator.AllLayers);
                if (GUILayout.Button("Assign layers to target"))
                    TerrainAutoPainter.AssignLayers(preset, Targets());
            }
        }

        private void DrawLayer(PaintLayer layer)
        {
            SerializedProperty look = serialized.FindProperty(LookField(layer));
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(layer.ToString()), EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    Texture2D preview = TerrainLayerGenerator.Preview(preset, layer);
                    Rect rect = GUILayoutUtility.GetRect(56, 56, GUILayout.Width(56), GUILayout.Height(56));
                    if (preview != null)
                        EditorGUI.DrawPreviewTexture(rect, preview);
                    else
                        EditorGUI.DrawRect(rect, look.FindPropertyRelative("baseColor").colorValue);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.PropertyField(look.FindPropertyRelative("baseColor"), new GUIContent("Base"));
                        EditorGUILayout.PropertyField(look.FindPropertyRelative("accentColor"), new GUIContent("Accent"));
                        EditorGUILayout.PropertyField(look.FindPropertyRelative("variation"));
                        EditorGUILayout.PropertyField(look.FindPropertyRelative("speckles"));
                        EditorGUILayout.PropertyField(look.FindPropertyRelative("tileSize"));
                    }
                }
            }
        }

        private void DrawAutoPaint()
        {
            EditorGUI.BeginChangeCheck();
            Section("Road shoulder", null, "gravelWidth", "shoulderWidth", "shoulderFade", "edgeJitter", "edgeNoiseScale");
            Section("Slopes", "useSlopes", "dirtSlope", "rockSlope", "slopeSoftness");
            Section("Height tint", "useHeight", "lowlandDark", "highlandLight", "heightBlendNoise");
            Section("Noise patches", "usePatches", "patchScale", "patchCoverage", "patchSoftness");
            Section("Under trees", "useNeedles", "needleRadius", "treeNameFilter");
            Section("Blending", null, "sharpness", "seed");
            bool changed = EditorGUI.EndChangeCheck();
            serialized.ApplyModifiedProperties();
            if (changed && autoApply)
                Schedule(false);

            EditorGUILayout.Space();
            autoApply = EditorGUILayout.ToggleLeft("Auto apply", autoApply);
            if (GUILayout.Button("Apply", GUILayout.Height(28)))
            {
                RunAutoPaint(false);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawFillClear()
        {
            fillLayer = (PaintLayer)EditorGUILayout.EnumPopup("Layer", fillLayer);
            if (GUILayout.Button("Fill target"))
            {
                Dictionary<PaintLayer, TerrainLayer> layers = TerrainLayerGenerator.GetOrGenerate(preset, new[] { fillLayer });
                TerrainAutoPainter.Fill(Targets(), layers[fillLayer]);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.Space();
            if (GUILayout.Button("Clear target"))
                TerrainAutoPainter.Clear(Targets());
        }

        private void Section(string title, string toggle, params string[] fields)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                string key = "TerrainPaint.Fold." + title;
                bool open = SessionState.GetBool(key, true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    open = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
                    if (toggle != null)
                    {
                        SerializedProperty enabled = serialized.FindProperty(toggle);
                        enabled.boolValue = EditorGUILayout.Toggle(enabled.boolValue, GUILayout.Width(18));
                    }
                }
                SessionState.SetBool(key, open);
                if (!open)
                    return;
                using (new EditorGUI.DisabledScope(toggle != null && !serialized.FindProperty(toggle).boolValue))
                {
                    foreach (string field in fields)
                        EditorGUILayout.PropertyField(serialized.FindProperty(field));
                }
            }
        }

        private static string LookField(PaintLayer layer)
        {
            string name = layer.ToString();
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        private void CreatePreset()
        {
            Directory.CreateDirectory(PresetFolder);
            var created = TerrainPaintDefaults.LowPolyDusk();
            string path = AssetDatabase.GenerateUniqueAssetPath(PresetFolder + "/MyPreset.asset");
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            RefreshPresets();
            preset = created;
        }
    }
}
