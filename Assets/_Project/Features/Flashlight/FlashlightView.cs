using UnityEngine;
using Zenject;

[RequireComponent(typeof(Light))]
public class FlashlightView : MonoBehaviour
{
    [SerializeField] private FlickerLight flicker;

    private FlashlightService _flashlight;
    private Light _light;
    private float _intensity;

    [Inject]
    public void Construct(FlashlightService flashlight)
    {
        _flashlight = flashlight;
    }

    private void Awake()
    {
        _light = GetComponent<Light>();
        _intensity = _light.intensity;
    }

    private void Start()
    {
        if (flicker != null)
            flicker.LitProvider = () => _flashlight.IsOn;
    }

    private void Update()
    {
        if (_flashlight == null)
            return;

        _flashlight.Tick();

        float level = _flashlight.IsOn ? (flicker != null ? flicker.Level : 1f) : 0f;
        _light.enabled = level > 0f;
        _light.intensity = _intensity * level;
    }
}
