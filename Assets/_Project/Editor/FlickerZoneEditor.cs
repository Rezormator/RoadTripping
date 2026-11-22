using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(FlickerZone))]
public class FlickerZoneEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Play"))
                ((FlickerZone)target).Play();
        }
    }
}
