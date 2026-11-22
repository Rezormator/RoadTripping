using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    // Tools/RoadTripping/Terrain Auto Scatter: places trees, grass and rocks on terrains from a preset.
    public class TerrainScatterWindow : EditorWindow
    {
        private const string AllTerrainsPref = "RoadTripping.TerrainScatter.AllTerrains";
        private const string PresetPref = "RoadTripping.TerrainScatter.Preset";
        private const string RadiusPref = "RoadTripping.TerrainScatter.EraseRadius";

        private List<TerrainScatterPreset> presets = new List<TerrainScatterPreset>();
        private TerrainScatterPreset preset;
        private Editor presetEditor;
        private bool allTerrains = true;
        private Vector2 scroll;

        // Erase brush
        private bool erasing;
        private float eraseRadius = 10f;
        private TerrainScatterEraser.Groups eraseGroups = new TerrainScatterEraser.Groups { trees = true, grass = true, rocks = true };
        private readonly HashSet<TerrainData> strokeUndo = new HashSet<TerrainData>();
        private int strokeUndoGroup;

        [MenuItem("Tools/RoadTripping/Terrain Auto Scatter")]
        private static void Open()
        {
            GetWindow<TerrainScatterWindow>("Terrain Auto Scatter");
        }

        private void OnEnable()
        {
            allTerrains = EditorPrefs.GetBool(AllTerrainsPref, true);
            eraseRadius = EditorPrefs.GetFloat(RadiusPref, 10f);
            // Assets cannot be created during a domain reload, so the default preset is made a bit later.
            EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                TerrainScatterDefaults.EnsureDefault();
                RefreshPresets();
                Repaint();
            };
            RefreshPresets();
        }

        private void OnDisable()
        {
            SetErasing(false);
            if (presetEditor != null)
                DestroyImmediate(presetEditor);
        }

        private void OnFocus() => RefreshPresets();

        private void OnSelectionChange() => Repaint();

        private void RefreshPresets()
        {
            presets = AssetDatabase.FindAssets("t:" + nameof(TerrainScatterPreset))
                .Select(g => AssetDatabase.LoadAssetAtPath<TerrainScatterPreset>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null)
                .OrderBy(p => p.name)
                .ToList();

            if (preset == null)
            {
                string saved = EditorPrefs.GetString(PresetPref, "");
                preset = presets.FirstOrDefault(p => AssetDatabase.GetAssetPath(p) == saved) ?? presets.FirstOrDefault();
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Trees become terrain trees: random size and turn, always upright.\n" +
                "Grass and rocks become terrain detail meshes: random size, they follow the slope, " +
                "and Unity turns each one randomly.\n" +
                "Allowed layers come from Terrain Auto Paint, so paint the terrain first.",
                MessageType.Info);

            DrawPresetPicker();
            if (preset == null)
                return;

            EditorGUI.BeginChangeCheck();
            allTerrains = EditorGUILayout.ToggleLeft("Apply to all terrains", allTerrains);
            if (EditorGUI.EndChangeCheck())
                EditorPrefs.SetBool(AllTerrainsPref, allTerrains);
            if (!allTerrains)
            {
                int selected = TerrainScatterer.CollectTerrains(false).Count;
                EditorGUILayout.HelpBox(selected == 0
                    ? "Select the terrains to change in the Hierarchy or the Scene view."
                    : $"Only the {selected} selected terrain(s) will change.", MessageType.None);
            }

            EditorGUILayout.Space();
            DrawButtons();

            EditorGUILayout.Space();
            DrawEraseBrush();

            EditorGUILayout.Space();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            Editor.CreateCachedEditor(preset, null, ref presetEditor);
            presetEditor.OnInspectorGUI();
            EditorGUILayout.EndScrollView();
        }

        private void DrawPresetPicker()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int index = Mathf.Max(0, presets.IndexOf(preset));
                string[] names = presets.Select(p => p.name).ToArray();
                if (names.Length > 0)
                {
                    int picked = EditorGUILayout.Popup("Preset", index, names);
                    if (picked != index || preset == null)
                    {
                        preset = presets[picked];
                        EditorPrefs.SetString(PresetPref, AssetDatabase.GetAssetPath(preset));
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("Preset", "none yet");
                }

                if (GUILayout.Button("New", GUILayout.Width(50)))
                    CreatePreset();
                using (new EditorGUI.DisabledScope(preset == null))
                {
                    if (GUILayout.Button("Ping", GUILayout.Width(50)))
                        EditorGUIUtility.PingObject(preset);
                }
            }
        }

        private void DrawButtons()
        {
            if (GUILayout.Button("Scatter all", GUILayout.Height(28)))
                Run(new[] { ScatterKind.Trees, ScatterKind.Grass, ScatterKind.Rocks });

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Trees")) Run(new[] { ScatterKind.Trees });
                if (GUILayout.Button("Grass")) Run(new[] { ScatterKind.Grass });
                if (GUILayout.Button("Rocks")) Run(new[] { ScatterKind.Rocks });
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clear trees")) Clear(ScatterKind.Trees);
                if (GUILayout.Button("Clear grass")) Clear(ScatterKind.Grass);
                if (GUILayout.Button("Clear rocks")) Clear(ScatterKind.Rocks);
            }
        }

        private void DrawEraseBrush()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Erase brush", EditorStyles.boldLabel);

                EditorGUI.BeginChangeCheck();
                eraseRadius = EditorGUILayout.Slider("Radius", eraseRadius, 1f, 100f);
                if (EditorGUI.EndChangeCheck())
                {
                    EditorPrefs.SetFloat(RadiusPref, eraseRadius);
                    SceneView.RepaintAll();
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    eraseGroups.trees = GUILayout.Toggle(eraseGroups.trees, "Trees", "Button");
                    eraseGroups.grass = GUILayout.Toggle(eraseGroups.grass, "Grass", "Button");
                    eraseGroups.rocks = GUILayout.Toggle(eraseGroups.rocks, "Rocks", "Button");
                }

                bool on = GUILayout.Toggle(erasing, erasing ? "Erasing: ON" : "Erasing: OFF", "Button", GUILayout.Height(26));
                if (on != erasing)
                    SetErasing(on);

                if (erasing)
                    EditorGUILayout.HelpBox("Drag with the left mouse button over a terrain. Shift + wheel changes the radius, " +
                                            "Esc stops, Ctrl+Z undoes a whole stroke.", MessageType.None);
            }
        }

        private void SetErasing(bool on)
        {
            if (erasing == on)
                return;
            erasing = on;
            SceneView.duringSceneGui -= OnSceneGUI;
            if (on)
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
                SetErasing(false);
                e.Use();
                return;
            }

            if (e.type == EventType.ScrollWheel && e.shift)
            {
                float delta = Mathf.Abs(e.delta.y) > Mathf.Abs(e.delta.x) ? e.delta.y : e.delta.x;
                eraseRadius = Mathf.Clamp(eraseRadius * (1f - delta * 0.03f), 1f, 100f);
                EditorPrefs.SetFloat(RadiusPref, eraseRadius);
                e.Use();
                Repaint();
            }

            // End the stroke even if the mouse is released away from the terrain.
            if (e.type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                Undo.CollapseUndoOperations(strokeUndoGroup);
                e.Use();
                return;
            }

            List<Terrain> terrains = TerrainScatterer.CollectTerrains(allTerrains);
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!TerrainScatterEraser.Raycast(ray, terrains, out RaycastHit hit))
                return;

            Color tint = eraseGroups.Any ? new Color(1f, 0.35f, 0.25f) : Color.gray;
            Handles.color = new Color(tint.r, tint.g, tint.b, 0.12f);
            Handles.DrawSolidDisc(hit.point, hit.normal, eraseRadius);
            Handles.color = tint;
            Handles.DrawWireDisc(hit.point, hit.normal, eraseRadius, 2f);

            if (e.button == 0 && !e.alt && eraseGroups.Any)
            {
                if (e.type == EventType.MouseDown)
                {
                    strokeUndo.Clear();
                    Undo.IncrementCurrentGroup();
                    Undo.SetCurrentGroupName("Erase Scatter");
                    strokeUndoGroup = Undo.GetCurrentGroup();
                    GUIUtility.hotControl = id;
                }
                if (e.type == EventType.MouseDown || (e.type == EventType.MouseDrag && GUIUtility.hotControl == id))
                {
                    TerrainScatterEraser.Erase(hit.point, eraseRadius, preset, eraseGroups, terrains, strokeUndo);
                    e.Use();
                }
            }

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
                view.Repaint();
        }

        private void Run(IList<ScatterKind> kinds)
        {
            TerrainScatterer.Scatter(preset, kinds, allTerrains);
            GUIUtility.ExitGUI();
        }

        private void Clear(ScatterKind kind)
        {
            TerrainScatterer.Clear(preset, kind, allTerrains);
            GUIUtility.ExitGUI();
        }

        private void CreatePreset()
        {
            Directory.CreateDirectory(TerrainScatterDefaults.PresetFolder);
            TerrainScatterPreset created = TerrainScatterDefaults.Create();
            string path = AssetDatabase.GenerateUniqueAssetPath(TerrainScatterDefaults.PresetFolder + "/ScatterPreset.asset");
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            RefreshPresets();
            preset = created;
            EditorPrefs.SetString(PresetPref, path);
        }
    }
}
