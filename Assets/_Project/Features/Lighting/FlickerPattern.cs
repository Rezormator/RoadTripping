using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Flicker Pattern", fileName = "FlickerPattern")]
public class FlickerPattern : ScriptableObject
{
    public enum FlickerMode
    {
        Random,
        Curve
    }

    public enum EndState
    {
        Restore,
        StayOff,
        StayOn
    }

    [field: SerializeField] public FlickerMode Mode { get; private set; } = FlickerMode.Random;
    [field: SerializeField] public Vector2 DurationRange { get; private set; } = new Vector2(0.6f, 1.5f);

    [field: Header("Random")]
    [field: SerializeField] public float ChangesPerSecond { get; private set; } = 12f;
    [field: SerializeField] public Vector2 IntensityRange { get; private set; } = new Vector2(0.1f, 1.2f);
    [field: SerializeField, Range(0f, 1f)] public float OffChance { get; private set; } = 0.35f;

    [field: Header("Curve")]
    [field: SerializeField] public AnimationCurve IntensityCurve { get; private set; } =
        new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.2f, 0f), new Keyframe(0.35f, 1f),
                           new Keyframe(0.5f, 0.2f), new Keyframe(0.7f, 0f), new Keyframe(1f, 1f));

    [field: Header("Loop")]
    [field: SerializeField, Min(0f)] public float TeleportAt { get; private set; } = 1f;

    [field: Header("Result")]
    [field: SerializeField] public bool AffectEmission { get; private set; } = true;
    [field: SerializeField] public EndState End { get; private set; } = EndState.Restore;
}
