using System.Collections.Generic;

public class InteractionService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private IInteractable _target;

    public InteractionService(IPlayerInput input)
    {
        _input = input;
    }

    public IInteractable Target => _target;
    public bool HasTarget => !string.IsNullOrEmpty(_target?.HintKey);

    public void Tick(IInteractable target, float deltaTime)
    {
        _target = target;

        if (target == null)
            return;

        if (_input.InteractPressed)
            target.Interact();

        if (_input.InteractHeld && target is IHoldInteractable holdable)
            holdable.InteractHeld(deltaTime);
    }

    public void CollectHints(List<InputHint> hints)
    {
        string key = _target?.HintKey;
        if (!string.IsNullOrEmpty(key))
            hints.Add(new InputHint("Interact", key, true));
    }
}
