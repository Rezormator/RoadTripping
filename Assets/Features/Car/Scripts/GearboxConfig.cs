using System;
using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Gearbox Config", fileName = "GearboxConfig")]
public class GearboxConfig : ScriptableObject
{
    [Serializable]
    public class Gear
    {
        [field: SerializeField] public float MaxSpeedKmh { get; private set; }
        [field: SerializeField] public float TorqueFactor { get; private set; } = 1f;
    }

    [field: Header("Gears")]
    [field: SerializeField] public Gear[] Gears { get; private set; } = new Gear[0];
    [field: SerializeField, Range(0f, 1f)] public float LuggingTorqueFactor { get; private set; } = 0.3f;

    [field: Header("Reverse")]
    [field: SerializeField] public float ReverseMaxSpeedKmh { get; private set; } = 20f;
    [field: SerializeField] public float ReverseTorqueFactor { get; private set; } = 1.5f;

    [field: Header("Shifter")]
    [field: SerializeField] public float ShifterSensitivity { get; private set; } = 0.006f;
    [field: SerializeField] public float ShiftKnobTiltAngle { get; private set; } = 12f;

    public float TopSpeedKmh => Gears.Length > 0 ? Gears[Gears.Length - 1].MaxSpeedKmh : 0f;
}
