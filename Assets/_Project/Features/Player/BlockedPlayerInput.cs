using UnityEngine;

public class BlockedPlayerInput : IPlayerInput
{
    public Vector2 Move => Vector2.zero;
    public Vector2 Look => Vector2.zero;
    public bool JumpPressed => false;
    public bool SprintHeld => false;
    public bool CrouchHeld => false;
    public bool InteractPressed => false;
    public bool InteractHeld => false;
    public bool FlashlightPressed => false;
    public bool DropPressed => false;
    public bool DropHeld => false;
    public bool DropReleased => false;
    public bool RotatePressed => false;
}
