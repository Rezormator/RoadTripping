using System.Collections.Generic;
using UnityEditor;

[CustomEditor(typeof(FlickerPattern))]
public class FlickerPatternEditor : Editor
{
    private static readonly HashSet<string> RandomFields = new HashSet<string>
    {
        BackingField(nameof(FlickerPattern.ChangesPerSecond)),
        BackingField(nameof(FlickerPattern.IntensityRange)),
        BackingField(nameof(FlickerPattern.OffChance))
    };

    private static readonly HashSet<string> CurveFields = new HashSet<string>
    {
        BackingField(nameof(FlickerPattern.IntensityCurve))
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty mode = serializedObject.FindProperty(BackingField(nameof(FlickerPattern.Mode)));
        bool isCurve = mode.enumValueIndex == (int)FlickerPattern.FlickerMode.Curve;
        HashSet<string> hidden = isCurve ? RandomFields : CurveFields;

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (hidden.Contains(property.name))
                continue;

            using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                EditorGUILayout.PropertyField(property, true);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static string BackingField(string propertyName) => $"<{propertyName}>k__BackingField";
}
