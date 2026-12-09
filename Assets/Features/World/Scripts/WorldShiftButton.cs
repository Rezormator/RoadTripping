using UnityEngine;
using Zenject;

public class WorldShiftButton : MonoBehaviour, IInteractable
{
    private WorldService _world;

    public string HintKey => "hint.world.shift";

    [Inject]
    public void Construct(WorldService world)
    {
        _world = world;
    }

    public void Interact()
    {
        _world.RequestShift();
    }
}
