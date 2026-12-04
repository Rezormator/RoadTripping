using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Camera Bob Config", fileName = "CameraBobConfig")]
public class CameraBobConfig : ScriptableObject
{
    [field: SerializeField] public float VerticalAmplitude { get; private set; } = 0.02f;
    [field: SerializeField] public float SideAmplitude { get; private set; } = 0.015f;
    [field: SerializeField] public float RollAngle { get; private set; } = 0.7f;
    [field: SerializeField] public float Frequency { get; private set; } = 1.4f;
    [field: SerializeField] public float ReferenceSpeed { get; private set; } = 4f;
    [field: SerializeField] public float BlendSpeed { get; private set; } = 6f;
}
