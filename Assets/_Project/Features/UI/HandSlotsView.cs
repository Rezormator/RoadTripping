using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class HandSlotsView : UIView
{
    private class Slot
    {
        public RectTransform Rect;
        public Image Background;
        public Image Icon;
        public TMP_Text Label;
        public Carryable Item;
    }

    [SerializeField] private float slotSize = 90f;
    [SerializeField] private float spacing = 10f;
    [SerializeField] private float iconPadding = 10f;
    [SerializeField] private float fontSize = 16f;
    [SerializeField] private Color idleColor = new(0f, 0f, 0f, 0.4f);
    [SerializeField] private Color activeColor = new(1f, 1f, 1f, 0.3f);
    [SerializeField] private Color labelColor = new(1f, 1f, 1f, 0.9f);

    private CarryService _carry;
    private IPlayerSeating _seating;
    private ILocalizationService _localization;
    private Slot _left;
    private Slot _right;

    [Inject]
    public void Construct(CarryService carry, ILocalizationService localization, IPlayerSeating seating)
    {
        _seating = seating;
        _carry = carry;
        _localization = localization;
    }

    protected override void Awake()
    {
        base.Awake();
        _left = CreateSlot("Left");
        _right = CreateSlot("Right");
    }

    private void LateUpdate()
    {
        if (_carry == null)
            return;

        bool visible = !_seating.IsSeated;
        if (IsVisible != visible)
            SetVisible(visible);

        bool large = _carry.HasLargeItem;
        Layout(_left, large ? 0f : -(slotSize + spacing) * 0.5f, large ? slotSize * 2f + spacing : slotSize);
        Layout(_right, (slotSize + spacing) * 0.5f, slotSize);
        _right.Rect.gameObject.SetActive(!large);

        Fill(_left, _carry.Get(Hand.Left), large || _carry.Active == Hand.Left);
        Fill(_right, _carry.Get(Hand.Right), _carry.Active == Hand.Right);
    }

    private void Layout(Slot slot, float x, float width)
    {
        slot.Rect.anchoredPosition = new Vector2(x, 0f);
        slot.Rect.sizeDelta = new Vector2(width, slotSize);
    }

    private void Fill(Slot slot, Carryable item, bool active)
    {
        slot.Background.color = active ? activeColor : idleColor;
        if (slot.Item == item)
            return;

        slot.Item = item;
        Sprite icon = item != null ? item.Icon : null;
        slot.Icon.sprite = icon;
        slot.Icon.enabled = icon != null;
        slot.Label.enabled = item != null && icon == null;
        if (slot.Label.enabled)
            slot.Label.text = string.IsNullOrEmpty(item.NameKey) ? item.name : _localization.Get(item.NameKey);
    }

    private Slot CreateSlot(string name)
    {
        RectTransform rect = CreateRect(name, transform);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);

        Image background = rect.gameObject.AddComponent<Image>();
        background.raycastTarget = false;

        Image icon = Stretch(CreateRect("Icon", rect), iconPadding).gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;

        TextMeshProUGUI label = Stretch(CreateRect("Label", rect), iconPadding * 0.5f).gameObject.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.color = labelColor;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        label.enabled = false;

        return new Slot { Rect = rect, Background = background, Icon = icon, Label = label };
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject child = new(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Stretch(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
        return rect;
    }
}
