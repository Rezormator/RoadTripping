using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class InputHintsView : UIView
{
    private class Row
    {
        public InputHintRow View;
        public CanvasGroup Group;
        public InputHint Hint;
        public float Alpha;
        public bool Wanted;
        public bool InUse;
    }

    [SerializeField] private InputHintRow rowPrefab;
    [SerializeField] private float rowHeight = 40f;
    [SerializeField] private string bindingGroup = "Keyboard&Mouse";
    [SerializeField] private float fadeTime = 0.2f;
    [SerializeField] private int learnUses = 3;
    [SerializeField] private float learnTime = 20f;

    private readonly List<InputHint> _hints = new List<InputHint>();
    private readonly List<Row> _rows = new List<Row>();
    private readonly Dictionary<string, string> _keyNames = new Dictionary<string, string>();
    private List<IInputHintSource> _sources;
    private ILocalizationService _localization;
    private HintLearning _learning;

    [Inject]
    public void Construct(List<IInputHintSource> sources, ILocalizationService localization)
    {
        _sources = sources;
        _localization = localization;
    }

    protected override void Awake()
    {
        base.Awake();
        Show();
        _learning = new HintLearning(learnUses, learnTime);
    }

    private void LateUpdate()
    {
        if (_sources == null)
            return;

        _hints.Clear();
        foreach (IInputHintSource source in _sources)
            source.CollectHints(_hints);

        _learning.Filter(_hints, Time.deltaTime);

        foreach (Row row in _rows)
            row.Wanted = false;

        for (int i = 0; i < _hints.Count; i++)
        {
            Row row = FindRow(_hints[i]) ?? TakeRow(_hints[i]);
            row.Wanted = true;
            ((RectTransform)row.View.transform).anchoredPosition = new Vector2(0f, -i * rowHeight);
        }

        float step = Time.deltaTime / Mathf.Max(fadeTime, 0.01f);
        foreach (Row row in _rows)
        {
            if (!row.InUse)
                continue;

            row.Alpha = Mathf.MoveTowards(row.Alpha, row.Wanted ? 1f : 0f, step);
            row.Group.alpha = row.Alpha;

            if (!row.Wanted && row.Alpha <= 0f)
            {
                row.InUse = false;
                row.View.gameObject.SetActive(false);
            }
        }
    }

    private Row FindRow(InputHint hint)
    {
        foreach (Row row in _rows)
        {
            if (row.InUse && row.Hint.ActionName == hint.ActionName && row.Hint.LabelKey == hint.LabelKey)
                return row;
        }

        return null;
    }

    private Row TakeRow(InputHint hint)
    {
        Row row = _rows.Find(candidate => !candidate.InUse);
        if (row == null)
        {
            InputHintRow view = Instantiate(rowPrefab, transform);
            row = new Row { View = view, Group = view.gameObject.AddComponent<CanvasGroup>() };
            _rows.Add(row);
        }

        row.Hint = hint;
        row.InUse = true;
        row.Alpha = 0f;
        row.Group.alpha = 0f;
        row.View.gameObject.SetActive(true);
        row.View.Set(KeyName(hint.ActionName), _localization.Get(hint.LabelKey));
        return row;
    }

    private string KeyName(string actionName)
    {
        if (_keyNames.TryGetValue(actionName, out string name))
            return name;

        name = BindingName(InputSystem.actions.FindAction(actionName)) ?? actionName;
        _keyNames[actionName] = name;
        return name;
    }

    private string BindingName(InputAction action)
    {
        if (action == null)
            return null;

        foreach (InputBinding binding in action.bindings)
        {
            if (binding.isComposite || string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(bindingGroup))
                continue;

            return InputControlPath.ToHumanReadableString(binding.effectivePath,
                                                          InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        return null;
    }
}
