public readonly struct InputHint
{
    public InputHint(string actionName, string labelKey, bool contextual = false)
    {
        ActionName = actionName;
        LabelKey = labelKey;
        Contextual = contextual;
    }

    public string ActionName { get; }
    public string LabelKey { get; }
    public bool Contextual { get; }
}
