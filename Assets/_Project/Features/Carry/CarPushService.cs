using System.Collections.Generic;

public class CarPushService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly IPlayerSeating _seating;
    private readonly CarryService _carry;

    public CarPushService(IPlayerInput input, IPlayerSeating seating, CarryService carry)
    {
        _input = input;
        _seating = seating;
        _carry = carry;
    }

    public CarPushable Target { get; set; }
    public bool CanPush => Target != null && Target.CanBePushed && _carry.Held == null && !_seating.IsSeated;
    public bool PushPressed => CanPush && _input.DropPressed;

    public void CollectHints(List<InputHint> hints)
    {
        if (CanPush)
            hints.Add(new InputHint("Drop", "hint.push", true));
    }
}
