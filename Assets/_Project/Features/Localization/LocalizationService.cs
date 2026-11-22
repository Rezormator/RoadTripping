using System.Collections.Generic;

public class LocalizationService : ILocalizationService
{
    private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

    public LocalizationService(LocalizationTable table)
    {
        foreach (LocalizationTable.Entry entry in table.Entries)
        {
            if (!string.IsNullOrEmpty(entry.Key))
                _values[entry.Key] = entry.Value;
        }
    }

    public string Get(string key) =>
        _values.TryGetValue(key, out string value) ? value : key;
}
