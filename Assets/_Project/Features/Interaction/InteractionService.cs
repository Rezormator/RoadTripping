using System.Collections.Generic;

public class InteractionService : IInputHintSource
{
    private readonly IPlayerInput _input;
    private IInteractable _target;

    public InteractionService(IPlayerInput input)
    {
        _input = input;
    }

    public bool HasTarget => !string.IsNullOrEmpty(_target?.HintKey);

    public void Tick(IInteractable target)
    {
        _target = target;

        if (target != null && _input.InteractPressed)
            target.Interact();
    }

    public void CollectHints(List<InputHint> hints)
    {
        string key = _target?.HintKey;
        if (!string.IsNullOrEmpty(key))
            hints.Add(new InputHint("Interact", key));
    }
}
