using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Zenject;

public class PauseMenuView : UIView
{
    [Header("Layout")]
    [SerializeField] private Color dimColor = new(0f, 0f, 0f, 0.6f);
    [SerializeField] private Vector2 menuMin = new(0.03f, 0.6f);
    [SerializeField] private Vector2 menuMax = new(0.25f, 0.93f);
    [SerializeField] private Vector2 panelMin = new(0.25f, 0.07f);
    [SerializeField] private Vector2 panelMax = new(0.97f, 0.93f);
    [SerializeField] private Color panelColor = new(0.04f, 0.04f, 0.04f, 0.55f);
    [SerializeField] private float panelPadding = 28f;

    [Header("Menu")]
    [SerializeField] private float itemHeight = 52f;
    [SerializeField] private float itemSpacing = 6f;
    [SerializeField] private float itemFontSize = 30f;
    [SerializeField] private Color itemColor = new(0.72f, 0.72f, 0.72f, 1f);
    [SerializeField] private Color itemHoverColor = Color.white;
    [SerializeField] private float markerWidth = 3f;

    [Header("Settings")]
    [SerializeField] private float tabFontSize = 22f;
    [SerializeField] private float tabHeight = 44f;
    [SerializeField] private float rowHeight = 56f;
    [SerializeField] private float rowFontSize = 22f;
    [SerializeField] private float labelWidth = 180f;
    [SerializeField] private float valueWidth = 80f;
    [SerializeField] private float sliderWidth = 420f;
    [SerializeField] private float sliderGap = 20f;
    [SerializeField] private float sliderHeight = 6f;
    [SerializeField] private float handleSize = 20f;
    [SerializeField] private float sliderHitHeight = 44f;
    [SerializeField] private Color trackColor = new(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color fillColor = new(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color textColor = new(0.9f, 0.9f, 0.9f, 1f);

    private IPauseService _pause;
    private AudioSettingsService _audio;
    private ILocalizationService _localization;
    private RectTransform _settingsPanel;
    private Image _settingsMarker;

    [Inject]
    public void Construct(IPauseService pause, AudioSettingsService audio, ILocalizationService localization)
    {
        _pause = pause;
        _audio = audio;
        _localization = localization;
    }

    private void Start()
    {
        EnsureEventSystem();
        Build();
        _pause.Changed += OnPauseChanged;
        OnPauseChanged(_pause.IsPaused);
    }

    private void OnDestroy()
    {
        if (_pause != null)
            _pause.Changed -= OnPauseChanged;
    }

    private void OnPauseChanged(bool paused)
    {
        SetVisible(paused);
        SetSettingsOpen(false);

        if (!paused)
        {
            _audio.Save();
            EventSystem.current?.SetSelectedGameObject(null);
        }
    }

    private void SetSettingsOpen(bool open)
    {
        _settingsPanel.gameObject.SetActive(open);
        _settingsMarker.enabled = open;
    }

    private void Build()
    {
        Image dim = Stretch(CreateRect("Dim", transform), 0f).gameObject.AddComponent<Image>();
        dim.color = dimColor;

        RectTransform menu = Anchor(CreateRect("Menu", transform), menuMin, menuMax);
        CreateMenuItem(menu, 0, "menu.resume", () => _pause.SetPaused(false));
        _settingsMarker = CreateMenuItem(menu, 1, "menu.settings", () => SetSettingsOpen(!_settingsPanel.gameObject.activeSelf));
        CreateMenuItem(menu, 2, "menu.quit", Quit);

        _settingsPanel = Anchor(CreateRect("Settings", transform), panelMin, panelMax);
        _settingsPanel.gameObject.AddComponent<Image>().color = panelColor;
        RectTransform content = Stretch(CreateRect("Content", _settingsPanel), panelPadding);
        BuildSoundTab(content);
    }

    private Image CreateMenuItem(RectTransform parent, int index, string key, Action onClick)
    {
        RectTransform rect = TopRow(CreateRect(key, parent), index * (itemHeight + itemSpacing), itemHeight);

        Image hit = Stretch(CreateRect("Hit", rect), 0f).gameObject.AddComponent<Image>();
        hit.color = Color.clear;

        Image marker = CreateRect("Marker", rect).gameObject.AddComponent<Image>();
        marker.rectTransform.anchorMin = Vector2.zero;
        marker.rectTransform.anchorMax = new Vector2(0f, 1f);
        marker.rectTransform.pivot = new Vector2(0f, 0.5f);
        marker.rectTransform.sizeDelta = new Vector2(markerWidth, 0f);
        marker.raycastTarget = false;
        marker.enabled = false;

        TextMeshProUGUI label = CreateText(Stretch(CreateRect("Label", rect), 0f), key, itemFontSize, TextAlignmentOptions.MidlineLeft);
        label.rectTransform.offsetMin = new Vector2(markerWidth + 14f, 0f);
        label.color = Color.white;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        ColorBlock colors = button.colors;
        colors.normalColor = itemColor;
        colors.highlightedColor = itemHoverColor;
        colors.selectedColor = itemColor;
        colors.pressedColor = itemHoverColor * 0.8f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => onClick());

        return marker;
    }

    private void BuildSoundTab(RectTransform content)
    {
        RectTransform tabs = TopRow(CreateRect("Tabs", content), 0f, tabHeight);
        TextMeshProUGUI tab = CreateText(CreateRect("Sound", tabs), "settings.tab.sound", tabFontSize, TextAlignmentOptions.MidlineLeft);
        tab.rectTransform.anchorMin = Vector2.zero;
        tab.rectTransform.anchorMax = new Vector2(0f, 1f);
        tab.rectTransform.pivot = new Vector2(0f, 0.5f);
        tab.rectTransform.sizeDelta = new Vector2(tab.preferredWidth, 0f);
        tab.color = Color.white;

        Image underline = CreateRect("Underline", tab.rectTransform).gameObject.AddComponent<Image>();
        underline.rectTransform.anchorMin = Vector2.zero;
        underline.rectTransform.anchorMax = new Vector2(1f, 0f);
        underline.rectTransform.sizeDelta = new Vector2(0f, 2f);
        underline.rectTransform.pivot = new Vector2(0.5f, 0f);
        underline.raycastTarget = false;

        Image divider = CreateRect("Divider", tabs).gameObject.AddComponent<Image>();
        divider.rectTransform.anchorMin = Vector2.zero;
        divider.rectTransform.anchorMax = new Vector2(1f, 0f);
        divider.rectTransform.sizeDelta = new Vector2(0f, 1f);
        divider.rectTransform.pivot = new Vector2(0.5f, 0f);
        divider.color = trackColor;
        divider.raycastTarget = false;

        for (int i = 0; i < _audio.Channels.Count; i++)
            CreateVolumeRow(content, tabHeight + 24f + i * rowHeight, _audio.Channels[i]);
    }

    private void CreateVolumeRow(RectTransform parent, float top, AudioConfig.Channel channel)
    {
        RectTransform row = TopRow(CreateRect(channel.Id.ToString(), parent), top, rowHeight);

        TextMeshProUGUI label = CreateText(CreateRect("Label", row), channel.LabelKey, rowFontSize, TextAlignmentOptions.MidlineLeft);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = new Vector2(0f, 1f);
        label.rectTransform.pivot = new Vector2(0f, 0.5f);
        label.rectTransform.sizeDelta = new Vector2(labelWidth, 0f);

        TextMeshProUGUI value = CreateText(CreateRect("Value", row), null, rowFontSize, TextAlignmentOptions.MidlineLeft);
        value.rectTransform.anchorMin = Vector2.zero;
        value.rectTransform.anchorMax = new Vector2(0f, 1f);
        value.rectTransform.pivot = new Vector2(0f, 0.5f);
        value.rectTransform.anchoredPosition = new Vector2(labelWidth + sliderWidth + sliderGap, 0f);
        value.rectTransform.sizeDelta = new Vector2(valueWidth, 0f);

        RectTransform sliderRect = CreateRect("Slider", row);
        sliderRect.anchorMin = new Vector2(0f, 0.5f);
        sliderRect.anchorMax = new Vector2(0f, 0.5f);
        sliderRect.pivot = new Vector2(0f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(labelWidth, 0f);
        sliderRect.sizeDelta = new Vector2(sliderWidth, sliderHitHeight);
        sliderRect.gameObject.AddComponent<Image>().color = Color.clear;

        Image track = CreateRect("Track", sliderRect).gameObject.AddComponent<Image>();
        track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        track.rectTransform.sizeDelta = new Vector2(0f, sliderHeight);
        track.color = trackColor;
        track.raycastTarget = false;

        RectTransform fillArea = CreateRect("Fill Area", sliderRect);
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(0f, sliderHeight);
        Image fill = Stretch(CreateRect("Fill", fillArea), 0f).gameObject.AddComponent<Image>();
        fill.color = fillColor;
        fill.raycastTarget = false;

        RectTransform handleArea = Stretch(CreateRect("Handle Area", sliderRect), 0f);
        handleArea.anchorMin = new Vector2(0f, 0.5f);
        handleArea.anchorMax = new Vector2(1f, 0.5f);
        handleArea.offsetMin = new Vector2(handleSize * 0.5f, 0f);
        handleArea.offsetMax = new Vector2(-handleSize * 0.5f, 0f);
        Image handle = CreateRect("Handle", handleArea).gameObject.AddComponent<Image>();
        handle.rectTransform.sizeDelta = new Vector2(handleSize, handleSize);
        handle.color = Color.white;

        Slider slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.SetValueWithoutNotify(_audio.Get(channel.Id));
        value.text = Percent(slider.value);

        slider.onValueChanged.AddListener(volume =>
        {
            _audio.Set(channel.Id, volume);
            value.text = Percent(volume);
        });
    }

    private TextMeshProUGUI CreateText(RectTransform rect, string key, float size, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = key != null ? _localization.Get(key) : string.Empty;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = textColor;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static void Quit()
    {
        Debug.Log("Quit is not implemented yet");
    }

    private static string Percent(float volume) => $"{Mathf.RoundToInt(volume * 100f)}%";

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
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

    private static RectTransform Anchor(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform TopRow(RectTransform rect, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(0f, height);
        return rect;
    }
}
