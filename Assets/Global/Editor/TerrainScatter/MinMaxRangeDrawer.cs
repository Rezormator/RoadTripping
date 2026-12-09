using UnityEditor;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainScatter
{
    [CustomPropertyDrawer(typeof(MinMaxRangeAttribute))]
    public class MinMaxRangeDrawer : PropertyDrawer
    {
        private const float FieldWidth = 44f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Vector2)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var range = (MinMaxRangeAttribute)attribute;
            Vector2 value = property.vector2Value;
            float min = value.x, max = value.y;

            EditorGUI.BeginProperty(position, label, property);
            Rect rest = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var minRect = new Rect(rest.x, rest.y, FieldWidth, rest.height);
            var sliderRect = new Rect(rest.x + FieldWidth + 4f, rest.y, rest.width - 2f * (FieldWidth + 4f), rest.height);
            var maxRect = new Rect(rest.xMax - FieldWidth, rest.y, FieldWidth, rest.height);

            EditorGUI.BeginChangeCheck();
            min = EditorGUI.FloatField(minRect, min);
            EditorGUI.MinMaxSlider(sliderRect, ref min, ref max, range.Min, range.Max);
            max = EditorGUI.FloatField(maxRect, max);
            if (EditorGUI.EndChangeCheck())
            {
                min = Mathf.Clamp(min, range.Min, range.Max);
                max = Mathf.Clamp(max, min, range.Max);
                property.vector2Value = new Vector2((float)System.Math.Round(min, 2), (float)System.Math.Round(max, 2));
            }

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
