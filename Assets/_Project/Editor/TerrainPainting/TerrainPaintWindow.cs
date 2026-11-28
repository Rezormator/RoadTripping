using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainPainting
{
    public class TerrainPaintWindow : EditorWindow
    {
        private const double AutoApplyDelay = 0.5;

        [SerializeField] private TerrainTargetMode targetMode;
        [SerializeField] private GameObject group;
        [SerializeField] private bool autoApply;

        private TerrainPaintPreset preset;
        private SerializedObject serialized;
        private Vector2 scroll;
        private double applyAt = -1;

        [MenuItem("Tools/Terrain Auto Paint")]
        private static void Open()
        {
            GetWindow<TerrainPaintWindow>("Terrain Auto Paint");
        }

        private void OnEnable()
        {
            EditorApplication.update += Tick;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
        }

        private void OnSelectionChange()
        {
            if (targetMode == TerrainTargetMode.Selected)
                Repaint();
        }

        private void Tick()
        {
            if (applyAt < 0 || EditorApplication.timeSinceStartup < applyAt)
                return;
            applyAt = -1;
            Paint();
        }

        private List<Terrain> Targets() => TerrainPaintTarget.Collect(targetMode, group);

        private void Paint()
        {
            if (preset != null)
                TerrainAutoPainter.Apply(preset, Targets(), true);
        }

        private void OnGUI()
        {
            if (preset == null)
                preset = TerrainPaintDefaults.Load();
            if (serialized == null || serialized.targetObject != preset)
                serialized = new SerializedObject(preset);
            serialized.Update();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawTarget();
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                EditorGUILayout.PropertyField(serialized.FindProperty("style"), new GUIContent("Texture style"));
            Section("Road shoulder", null, "gravelWidth", "shoulderWidth", "shoulderFade", "edgeJitter", "edgeNoiseScale");
            Section("Slopes", "useSlopes", "dirtSlope", "rockSlope", "slopeSoftness");
            Section("Height tint", "useHeight", "lowlandDark", "highlandLight", "heightBlendNoise");
            Section("Noise patches", "usePatches", "patchScale", "patchCoverage", "patchSoftness");
            Section("Under trees", "useNeedles", "needleRadius", "treeNameFilter");
            Section("Blending", null, "sharpness", "seed");
            bool changed = EditorGUI.EndChangeCheck();
            serialized.ApplyModifiedProperties();
            if (changed && autoApply)
                applyAt = EditorApplication.timeSinceStartup + AutoApplyDelay;
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            autoApply = EditorGUILayout.ToggleLeft("Auto apply", autoApply);
            if (GUILayout.Button("Apply", GUILayout.Height(28)))
            {
                Paint();
                GUIUtility.ExitGUI();
            }
        }

        private void DrawTarget()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                targetMode = (TerrainTargetMode)EditorGUILayout.EnumPopup("Paint", targetMode);
                if (targetMode == TerrainTargetMode.Group)
                    group = (GameObject)EditorGUILayout.ObjectField("Group", group, typeof(GameObject), true);

                List<Terrain> terrains = Targets();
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
    }
}
