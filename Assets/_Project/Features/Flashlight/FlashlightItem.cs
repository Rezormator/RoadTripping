using UnityEngine;

public class FlashlightItem : MonoBehaviour, IUsable
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Light beam;
    [SerializeField] private FlickerLight flicker;
    [SerializeField] private bool startOn;
    [SerializeField] private string buttonName = "Button";
    [SerializeField] private float pressDepth = 0.002f;
    [SerializeField] private float pressTime = 0.12f;
    [SerializeField, ColorUsage(false, true)] private Color glow = new(3f, 2.7f, 2.2f);

    private Transform _button;
    private Vector3 _buttonRest;
    private float _pressTimer;
    private bool _isOn;
    private float _intensity;
    private Renderer[] _renderers;
    private MaterialPropertyBlock _block;

    public string UseHintKey => _isOn ? "hint.flashlight.off" : "hint.flashlight.on";

    private void Awake()
    {
        _isOn = startOn;
        _intensity = beam.intensity;
        _renderers = GetComponentsInChildren<MeshRenderer>(true);
        _block = new MaterialPropertyBlock();

        foreach (Transform part in GetComponentsInChildren<Transform>(true))
            if (part.name == buttonName)
            {
                _button = part;
                _buttonRest = part.localPosition;
                break;
            }
    }

    private void Start()
    {
        if (flicker != null)
            flicker.LitProvider = () => _isOn;
    }

    private void Update()
    {
        float level = _isOn ? (flicker != null ? flicker.Level : 1f) : 0f;
        beam.enabled = level > 0f;
        beam.intensity = _intensity * level;
        ApplyGlow(level);
        AnimateButton();
    }

    public void Use()
    {
        _isOn = !_isOn;
        _pressTimer = pressTime;
    }

    private void ApplyGlow(float level)
    {
        foreach (Renderer part in _renderers)
        {
            part.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, glow * level);
            part.SetPropertyBlock(_block);
        }
    }

    private void AnimateButton()
    {
        if (_button == null)
            return;

        _pressTimer = Mathf.Max(_pressTimer - Time.deltaTime, 0f);
        float press = _pressTimer > 0f ? Mathf.Sin(Mathf.PI * (1f - _pressTimer / Mathf.Max(pressTime, 0.01f))) : 0f;
        _button.localPosition = _buttonRest + _button.parent.InverseTransformVector(-transform.up * (pressDepth * press));
    }
}
