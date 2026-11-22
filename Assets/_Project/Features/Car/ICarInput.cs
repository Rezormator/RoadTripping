using UnityEngine;

public interface ICarInput
{
    float Throttle { get; }
    float Steer { get; }
    bool HandbrakePressed { get; }
    bool EnginePressed { get; }
    bool ShifterHeld { get; }
    Vector2 ShifterDelta { get; }
}
