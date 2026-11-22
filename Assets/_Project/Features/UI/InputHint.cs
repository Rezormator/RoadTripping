public readonly struct InputHint
{
    public InputHint(string actionName, string labelKey)
    {
        ActionName = actionName;
        LabelKey = labelKey;
    }

    public string ActionName { get; }
    public string LabelKey { get; }
}
