using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIView : MonoBehaviour
{
    [SerializeField] private bool visibleOnStart = true;

    private CanvasGroup _group;

    public bool IsVisible { get; private set; }

    protected virtual void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        SetVisible(visibleOnStart);
    }

    public void Show() => SetVisible(true);

    public void Hide() => SetVisible(false);

    public void SetVisible(bool visible)
    {
        IsVisible = visible;
        _group.alpha = visible ? 1f : 0f;
        _group.interactable = visible;
        _group.blocksRaycasts = visible;
    }
}
