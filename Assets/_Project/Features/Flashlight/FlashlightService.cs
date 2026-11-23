using System.Collections.Generic;

public class FlashlightService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly IPlayerSeating _seating;

    public FlashlightService(IPlayerInput input, IPlayerSeating seating)
    {
        _input = input;
        _seating = seating;
    }

    public bool IsOn { get; private set; }

    public void Tick()
    {
        if (_seating.IsSeated)
            IsOn = false;
        else if (_input.FlashlightPressed)
            IsOn = !IsOn;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (!_seating.IsSeated)
            hints.Add(new InputHint("Flashlight", IsOn ? "hint.flashlight.off" : "hint.flashlight.on"));
    }
}
