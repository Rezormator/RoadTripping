using System.Collections.Generic;
using UnityEngine.InputSystem;

public class HintLearning
{
    private class Progress
    {
        public InputAction Action;
        public int Uses;
        public float Time;
    }

    private readonly Dictionary<string, Progress> _progress = new Dictionary<string, Progress>();
    private readonly int _uses;
    private readonly float _time;

    public HintLearning(int uses, float time)
    {
        _uses = uses;
        _time = time;
    }

    public void Filter(List<InputHint> hints, float deltaTime)
    {
        for (int i = hints.Count - 1; i >= 0; i--)
        {
            if (hints[i].Contextual)
                continue;

            Progress progress = Get(hints[i].ActionName);
            if (progress.Uses >= _uses || progress.Time >= _time)
            {
                hints.RemoveAt(i);
                continue;
            }

            progress.Time += deltaTime;
            if (progress.Action != null && progress.Action.WasPerformedThisFrame())
                progress.Uses++;
        }
    }

    private Progress Get(string actionName)
    {
        if (_progress.TryGetValue(actionName, out Progress progress))
            return progress;

        progress = new Progress { Action = InputSystem.actions.FindAction(actionName) };
        _progress[actionName] = progress;
        return progress;
    }
}
