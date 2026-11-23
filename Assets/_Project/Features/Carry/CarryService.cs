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
    public float DropHoldTime { get; private set; }
    public bool DropReleased { get; private set; }

    public bool CanPickUp => Held == null && !_seating.IsSeated;
    public bool CanUseHands => Held != null && !_seating.IsSeated;
    public bool WantsStore => CanUseHands && _placement is { IsFree: true } && _input.InteractPressed;

    public void PickUp(Carryable item)
    {
        if (!CanPickUp)
            return;

        Held = item;
        Rotated = false;
        DropHoldTime = 0f;
    }

    public void Tick(StoragePlacement? placement, float deltaTime)
    {
        _placement = placement;
        DropReleased = false;

        if (!CanUseHands)
        {
            DropHoldTime = 0f;
            return;
        }

        if (_placement != null && _input.RotatePressed)
            Rotated = !Rotated;

        if (_input.DropHeld)
            DropHoldTime += deltaTime;
        else if (_input.DropReleased && DropHoldTime > 0f)
            DropReleased = true;
        else
            DropHoldTime = 0f;
    }

    public Carryable Release()
    {
        Carryable released = Held;
        Held = null;
        _placement = null;
        DropHoldTime = 0f;
        DropReleased = false;
        return released;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (!CanUseHands)
            return;

        if (_placement != null)
        {
            if (_placement.Value.IsFree)
                hints.Add(new InputHint("Interact", "hint.place"));

            hints.Add(new InputHint("Rotate", "hint.rotate"));
        }

        hints.Add(new InputHint("Drop", "hint.drop"));
    }
}
