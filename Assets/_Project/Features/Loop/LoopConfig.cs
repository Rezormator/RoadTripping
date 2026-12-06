using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Loop Config", fileName = "LoopConfig")]
public class LoopConfig : ScriptableObject
{
    [field: SerializeField, Min(0.1f)] public float ActivationRadius { get; private set; } = 8f;

    [field: Header("Blink")]
    [field: SerializeField] public FlickerPattern Pattern { get; private set; }
    [field: SerializeField] public LightGroup Lights { get; private set; } = LightGroup.Street | LightGroup.Car | LightGroup.Flashlight;
    [field: SerializeField] public FlickerPattern SkyPattern { get; private set; }
    [field: SerializeField] public LightGroup SkyLights { get; private set; } = LightGroup.Sky;
}
