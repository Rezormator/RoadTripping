using UnityEngine;

public interface ICarInput
{
    float Throttle { get; }
    float Steer { get; }
    bool HandbrakeHeld { get; }
    bool ShifterHeld { get; }
    Vector2 ShifterDelta { get; }
}
