using UnityEngine;

public interface IPlayerInput
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool JumpPressed { get; }
    bool SprintHeld { get; }
    bool CrouchHeld { get; }
    bool InteractPressed { get; }
    bool InteractHeld { get; }
    bool DropPressed { get; }
    bool DropHeld { get; }
    bool DropReleased { get; }
    bool RotatePressed { get; }
    bool UsePressed { get; }
    bool LeftHandPressed { get; }
    bool RightHandPressed { get; }
    bool SwitchHandPressed { get; }
}
