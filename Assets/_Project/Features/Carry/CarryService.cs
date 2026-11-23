using System.Collections.Generic;

public class CarryService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly IPlayerSeating _seating;
    private StoragePlacement? _placement;

    public CarryService(IPlayerInput input, IPlayerSeating seating)
    {
        _input = input;
        _seating = seating;
    }

    public Carryable Held { get; private set; }
    public bool Rotated { get; private set; }

    public bool CanPickUp => Held == null && !_seating.IsSeated;
    public bool CanUseHands => Held != null && !_seating.IsSeated;
    public bool WantsDrop => CanUseHands && _placement == null && _input.DropPressed;
    public bool WantsStore => CanUseHands && _placement is { IsFree: true } && _input.InteractPressed;

    public void PickUp(Carryable item)
    {
        if (!CanPickUp)
            return;

        Held = item;
        Rotated = false;
    }

    public void Tick(StoragePlacement? placement)
    {
        _placement = placement;

        if (CanUseHands && _placement != null && _input.RotatePressed)
            Rotated = !Rotated;
    }

    public Carryable Release()
    {
        Carryable released = Held;
        Held = null;
        _placement = null;
        return released;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (!CanUseHands)
            return;

        if (_placement == null)
        {
            hints.Add(new InputHint("Drop", "hint.drop"));
            return;
        }

        if (_placement.Value.IsFree)
            hints.Add(new InputHint("Interact", "hint.place"));

        hints.Add(new InputHint("Rotate", "hint.rotate"));
    }
}
