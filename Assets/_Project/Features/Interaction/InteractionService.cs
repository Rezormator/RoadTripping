using System.Collections.Generic;

public class InteractionService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private readonly CarryService _carry;
    private readonly List<IInteractBlocker> _blockers;
    private IInteractable _target;

    public InteractionService(IPlayerInput input, CarryService carry, List<IInteractBlocker> blockers)
    {
        _input = input;
        _carry = carry;
        _blockers = blockers;
    }

    public IInteractable Target => _target;
    public bool HasTarget => !string.IsNullOrEmpty(_target?.HintKey);

    public void Tick(IInteractable target, float deltaTime)
    {
        if (IsBlocked(target))
            target = null;

        _target = target;

        if (target == null)
            return;

        if (_input.InteractPressed)
            target.Interact();

        if (_input.InteractHeld && target is IHoldInteractable holdable)
            holdable.InteractHeld(deltaTime);
    }

    private bool IsBlocked(IInteractable target)
    {
        if (target == null)
            return false;

        if (target is IHandsInteractable { NeedsHands: true } && _carry.HasLargeItem)
            return true;

        foreach (IInteractBlocker blocker in _blockers)
            if (blocker.BlocksInteract)
                return true;

        return false;
    }

    public void CollectHints(List<InputHint> hints)
    {
        string key = _target?.HintKey;
        if (!string.IsNullOrEmpty(key))
            hints.Add(new InputHint("Interact", key, true));
    }
}
