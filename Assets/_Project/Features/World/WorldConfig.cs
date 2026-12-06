using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/World Config", fileName = "WorldConfig")]
public class WorldConfig : ScriptableObject
{
    [field: SerializeField] public WorldState StartState { get; private set; } = WorldState.Reality;

    [field: Header("Blink")]
    [field: SerializeField] public FlickerPattern Pattern { get; private set; }
    [field: SerializeField] public LightGroup Lights { get; private set; } = LightGroup.Street | LightGroup.Car | LightGroup.Flashlight;
    [field: SerializeField] public FlickerPattern SkyPattern { get; private set; }
    [field: SerializeField] public LightGroup SkyLights { get; private set; } = LightGroup.Sky;
}
