using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class InputHintsView : UIView
{
    [SerializeField] private InputHintRow rowPrefab;
    [SerializeField] private float rowHeight = 40f;
    [SerializeField] private string bindingGroup = "Keyboard&Mouse";

    private readonly List<InputHint> _hints = new List<InputHint>();
    private readonly List<InputHint> _shown = new List<InputHint>();
    private readonly List<InputHintRow> _rows = new List<InputHintRow>();
    private readonly Dictionary<string, string> _keyNames = new Dictionary<string, string>();
    private List<IInputHintSource> _sources;
    private ILocalizationService _localization;

    [Inject]
    public void Construct(List<IInputHintSource> sources, ILocalizationService localization)
    {
        _sources = sources;
        _localization = localization;
    }

    private void LateUpdate()
    {
        _hints.Clear();
        foreach (IInputHintSource source in _sources)
            source.CollectHints(_hints);

        if (IsSame(_hints, _shown))
            return;

        _shown.Clear();
        _shown.AddRange(_hints);
        Rebuild();
    }

    private void Rebuild()
    {
        while (_rows.Count < _shown.Count)
            _rows.Add(Instantiate(rowPrefab, transform));

        for (int i = 0; i < _rows.Count; i++)
        {
            bool used = i < _shown.Count;
            _rows[i].gameObject.SetActive(used);
            if (!used)
                continue;

            InputHint hint = _shown[i];
            ((RectTransform)_rows[i].transform).anchoredPosition = new Vector2(0f, i * rowHeight);
            _rows[i].Set(KeyName(hint.ActionName), _localization.Get(hint.LabelKey));
        }

        SetVisible(_shown.Count > 0);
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

    private static bool IsSame(List<InputHint> a, List<InputHint> b)
    {
        if (a.Count != b.Count)
            return false;

        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].ActionName != b[i].ActionName || a[i].LabelKey != b[i].LabelKey)
                return false;
        }

        return true;
    }
}
