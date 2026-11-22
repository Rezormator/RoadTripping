using TMPro;
using UnityEngine;

public class InputHintRow : MonoBehaviour
{
    [SerializeField] private RectTransform keyBox;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private RectTransform labelRect;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private float keyPadding = 16f;
    [SerializeField] private float minKeyWidth = 32f;
    [SerializeField] private float labelSpacing = 10f;

    public void Set(string key, string label)
    {
        keyText.text = key;
        labelText.text = label;

        float keyWidth = Mathf.Max(minKeyWidth, keyText.GetPreferredValues(key).x + keyPadding);
        keyBox.sizeDelta = new Vector2(keyWidth, keyBox.sizeDelta.y);
        labelRect.anchoredPosition = new Vector2(-(keyWidth + labelSpacing), labelRect.anchoredPosition.y);
    }
}
