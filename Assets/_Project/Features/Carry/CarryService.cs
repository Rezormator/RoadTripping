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

    public bool CanPickUp => Held == null && !_seating.IsSeated;

    public bool WantsDrop => Held != null && !_seating.IsSeated && _input.DropPressed;

    public void PickUp(Carryable item)
    {
        if (CanPickUp)
            Held = item;
    }

    public Carryable Release()
    {
        Carryable released = Held;
        Held = null;
        return released;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (Held != null && !_seating.IsSeated)
            hints.Add(new InputHint("Drop", "hint.drop"));
    }
}
