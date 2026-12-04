using System.Collections.Generic;
using UnityEngine;

public class StoragePlacementService : IInputHintSource, IInteractBlocker
{
    private readonly CarryService _carry;
    private readonly IPlayerInput _input;
    private readonly List<StorageArea> _areas = new();
    private Carryable _previousHeld;
    private Carryable _rotatedItem;

    public StoragePlacementService(CarryService carry, IPlayerInput input)
    {
        _carry = carry;
        _input = input;
    }

    public IReadOnlyList<StorageArea> Areas => _areas;
    public StorableItem Item { get; private set; }
    public StorageArea Target { get; private set; }
    public RectInt Rect { get; private set; }
    public int Level { get; private set; }
    public int QuarterTurns { get; private set; }
    public bool CanPlace { get; private set; }
    public bool BlocksInteract => Target != null;

    public void Register(StorageArea area)
    {
        if (!_areas.Contains(area))
            _areas.Add(area);
    }

    public void Unregister(StorageArea area)
    {
        _areas.Remove(area);
    }

    public void Tick(RaycastHit? hit)
    {
        bool justTaken = _carry.Held != _previousHeld;
        _previousHeld = _carry.Held;
        Target = null;
        CanPlace = false;

        Item = _carry.CanUseHands ? _carry.Held.GetComponent<StorableItem>() : null;
        if (Item == null)
            return;

        if (_carry.Held != _rotatedItem)
        {
            _rotatedItem = _carry.Held;
            QuarterTurns = 0;
        }

        if (hit == null || !TryFind(hit.Value, out StorageArea target, out Vector2 point, out int level))
            return;

        if (_input.RotatePressed)
            QuarterTurns = (QuarterTurns + 1) % 4;

        Target = target;
        Level = level;
        Rect = target.Grid.Fit(point, Item.Footprint(QuarterTurns), out bool fits);
        CanPlace = fits && target.Grid.CanPlace(Rect, level, Item.Size.y);

        if (!CanPlace || justTaken || !_input.InteractPressed)
            return;

        _carry.Release();
        Item.Place(Target, Rect, Level, QuarterTurns);
        Item = null;
        Target = null;
        CanPlace = false;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (Target == null)
            return;

        if (CanPlace)
            hints.Add(new InputHint("Interact", "hint.place", true));

        hints.Add(new InputHint("Rotate", "hint.rotate", true));
    }

    private bool TryFind(RaycastHit hit, out StorageArea target, out Vector2 point, out int level)
    {
        foreach (StorageArea area in _areas)
            if (area.TryGetCell(hit.point, hit.normal, out point, out level))
            {
                target = area;
                return true;
            }

        target = null;
        point = default;
        level = 0;
        return false;
    }
}
