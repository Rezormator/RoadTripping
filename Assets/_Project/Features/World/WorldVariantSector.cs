using UnityEngine;
using Zenject;

public class WorldVariantSector : MonoBehaviour
{
    [SerializeField] private GameObject reality;
    [SerializeField] private GameObject liminal;

    private WorldService _world;

    [Inject]
    public void Construct(WorldService world)
    {
        _world = world;
        _world.Changed += Apply;
        Apply(_world.Current);
    }

    private void OnDestroy()
    {
        if (_world != null)
            _world.Changed -= Apply;
    }

    private void Apply(WorldState state)
    {
        if (reality != null)
            reality.SetActive(state == WorldState.Reality);

        if (liminal != null)
            liminal.SetActive(state == WorldState.Liminal);
    }
}
