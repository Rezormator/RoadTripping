using System.Collections.Generic;

public class CarryService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly IPlayerSeating _seating;

    public CarryService(IPlayerInput input, IPlayerSeating seating)
    {
        _input = input;
        _seating = seating;
    }

    public Carryable Held { get; private set; }
    public float DropHoldTime { get; private set; }
    public bool DropReleased { get; private set; }

    public bool CanPickUp => Held == null && !_seating.IsSeated;
    public bool CanUseHands => Held != null && !_seating.IsSeated;
    public bool MustDrop => Held != null && _seating.IsSeated;

    public void PickUp(Carryable item)
    {
        if (!CanPickUp)
            return;

        Held = item;
        DropHoldTime = 0f;
    }

    public void Tick(float deltaTime)
    {
        DropReleased = false;

        if (!CanUseHands)
        {
            DropHoldTime = 0f;
            return;
        }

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
        DropHoldTime = 0f;
        DropReleased = false;
        return released;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (CanUseHands)
            hints.Add(new InputHint("Drop", "hint.drop"));
    }
}
