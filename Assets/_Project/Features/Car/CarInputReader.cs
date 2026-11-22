using UnityEngine;
using UnityEngine.InputSystem;

public class CarInputReader : ICarInput
{
    private readonly InputAction _move;
    private readonly InputAction _handbrake;
    private readonly InputAction _shifter;
    private readonly InputAction _pointer;

    public CarInputReader()
    {
        _move = InputSystem.actions.FindAction("Move");
        _handbrake = InputSystem.actions.FindAction("Jump");
        _shifter = InputSystem.actions.FindAction("Shifter");
        _pointer = InputSystem.actions.FindAction("Look");
    }

    public float Throttle => _move.ReadValue<Vector2>().y;
    public float Steer => _move.ReadValue<Vector2>().x;
    public bool HandbrakeHeld => _handbrake.IsPressed();
    public bool ShifterHeld => _shifter.IsPressed();
    public Vector2 ShifterDelta => _pointer.ReadValue<Vector2>();
}
