using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : IPlayerInput
{
    private readonly InputAction _move;
    private readonly InputAction _look;
    private readonly InputAction _jump;
    private readonly InputAction _sprint;
    private readonly InputAction _crouch;
    private readonly InputAction _interact;
    private readonly InputAction _drop;
    private readonly InputAction _rotate;
    private readonly InputAction _use;
    private readonly InputAction _leftHand;
    private readonly InputAction _rightHand;
    private readonly InputAction _switchHand;
    private readonly ICursorService _cursor;
    private readonly List<ILookBlocker> _lookBlockers;

    public PlayerInputReader(ICursorService cursor, List<ILookBlocker> lookBlockers)
    {
        _cursor = cursor;
        _lookBlockers = lookBlockers;
        _move = InputSystem.actions.FindAction("Move");
        _look = InputSystem.actions.FindAction("Look");
        _jump = InputSystem.actions.FindAction("Jump");
        _sprint = InputSystem.actions.FindAction("Sprint");
        _crouch = InputSystem.actions.FindAction("Crouch");
        _interact = InputSystem.actions.FindAction("Interact");
        _drop = InputSystem.actions.FindAction("Drop");
        _rotate = InputSystem.actions.FindAction("Rotate");
        _use = InputSystem.actions.FindAction("Attack");
        _leftHand = InputSystem.actions.FindAction("Previous");
        _rightHand = InputSystem.actions.FindAction("Next");
        _switchHand = InputSystem.actions.FindAction("SwitchHand");
    }

    public Vector2 Move => _move.ReadValue<Vector2>();
    public Vector2 Look => CanLook() ? _look.ReadValue<Vector2>() : Vector2.zero;
    public bool JumpPressed => _jump.WasPressedThisFrame();
    public bool SprintHeld => _sprint.IsPressed();
    public bool CrouchHeld => _crouch.IsPressed();
    public bool InteractPressed => _interact.WasPressedThisFrame();
    public bool InteractHeld => _interact.IsPressed();
    public bool DropPressed => _drop.WasPressedThisFrame();
    public bool DropHeld => _drop.IsPressed();
    public bool DropReleased => _drop.WasReleasedThisFrame();
    public bool RotatePressed => _rotate.WasPressedThisFrame();
    public bool UsePressed => _cursor.IsLocked && _use.WasPressedThisFrame();
    public bool LeftHandPressed => _leftHand.WasPressedThisFrame();
    public bool RightHandPressed => _rightHand.WasPressedThisFrame();
    public bool SwitchHandPressed => _cursor.IsLocked && _switchHand.WasPressedThisFrame();

    private bool CanLook()
    {
        if (!_cursor.IsLocked)
            return false;

        foreach (ILookBlocker blocker in _lookBlockers)
        {
            if (blocker.BlocksLook)
                return false;
        }

        return true;
    }
}
