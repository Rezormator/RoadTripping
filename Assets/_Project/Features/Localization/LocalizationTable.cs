using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Localization Table", fileName = "LocalizationTable")]
public class LocalizationTable : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [field: SerializeField] public string Key { get; private set; }
        [field: SerializeField, TextArea] public string Value { get; private set; }
    }

    [field: SerializeField] public List<Entry> Entries { get; private set; } = new List<Entry>();
}
