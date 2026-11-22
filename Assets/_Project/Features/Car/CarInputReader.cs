using UnityEngine;
using UnityEngine.InputSystem;

public class CarInputReader : ICarInput
{
    private readonly InputAction _move;
    private readonly InputAction _handbrake;
    private readonly InputAction _engine;
    private readonly InputAction _headlights;
    private readonly InputAction _shifter;
    private readonly InputAction _pointer;

    public CarInputReader()
    {
        _move = InputSystem.actions.FindAction("Move");
        _handbrake = InputSystem.actions.FindAction("Jump");
        _engine = InputSystem.actions.FindAction("Engine");
        _headlights = InputSystem.actions.FindAction("Headlights");
        _shifter = InputSystem.actions.FindAction("Shifter");
        _pointer = InputSystem.actions.FindAction("Look");
    }

    public float Throttle => _move.ReadValue<Vector2>().y;
    public float Steer => _move.ReadValue<Vector2>().x;
    public bool HandbrakePressed => _handbrake.WasPressedThisFrame();
    public bool EnginePressed => _engine.WasPressedThisFrame();
    public bool HeadlightsPressed => _headlights.WasPressedThisFrame();
    public bool ShifterHeld => _shifter.IsPressed();
    public Vector2 ShifterDelta => _pointer.ReadValue<Vector2>();
}
