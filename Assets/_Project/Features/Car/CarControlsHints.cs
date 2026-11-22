using System.Collections.Generic;

public class CarControlsHints : IInputHintSource
{
    private readonly CarDrivingService _driving;
    private readonly CarEngineService _engine;

    public CarControlsHints(CarDrivingService driving, CarEngineService engine)
    {
        _driving = driving;
        _engine = engine;
    }

    public void CollectHints(List<InputHint> hints)
    {
        if (!_driving.IsDriven)
            return;

        hints.Add(new InputHint("Shifter", "hint.gearbox"));
        hints.Add(new InputHint("Jump", _driving.HandbrakeEngaged ? "hint.handbrake.release" : "hint.handbrake.engage"));
        hints.Add(new InputHint("Engine", _engine.IsRunning ? "hint.engine.stop" : "hint.engine.start"));
    }
}
