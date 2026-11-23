using UnityEngine;
using Zenject;

public class CarInteriorLightsView : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Renderer[] gauges;
    [SerializeField] private Material gaugeMaterial;
    [SerializeField] private Renderer[] needles;
    [SerializeField] private Material needleMaterial;
    [SerializeField] private Material lensMaterial;
    [SerializeField] private Light domeLight;
    [SerializeField] private Renderer domeLens;
    [SerializeField] private InteriorLampSwitch domeSwitch;
    [SerializeField] private OpenablePart[] doors;
    [SerializeField] private Light trunkLight;
    [SerializeField] private Renderer trunkLens;
    [SerializeField] private InteriorLampSwitch trunkSwitch;
    [SerializeField] private OpenablePart trunk;
    [SerializeField] private FlickerLight flicker;

    private CarConfig _config;
    private MaterialPropertyBlock _block;
    private Color _gaugeEmission;
    private Color _needleEmission;
    private CourtesyLight _dome;
    private CourtesyLight _trunk;

    [Inject]
    public void Construct(CarConfig config)
    {
        _config = config;
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _dome = new CourtesyLight(domeLight, domeLens, lensMaterial, _block);
        _trunk = new CourtesyLight(trunkLight, trunkLens, lensMaterial, _block);

        _gaugeEmission = AssignMaterial(gauges, gaugeMaterial);
        _needleEmission = AssignMaterial(needles, needleMaterial);
    }

    private void LateUpdate()
    {
        if (_config == null)
            return;

        float flickerLevel = flicker != null ? flicker.Level : 1f;

        _dome.Update(AnyOpen(doors), IdleLevel(domeSwitch), flickerLevel, _config);
        _trunk.Update(trunk != null && trunk.IsOpen, IdleLevel(trunkSwitch), flickerLevel, _config);

        ApplyEmission(gauges, _gaugeEmission * flickerLevel);
        ApplyEmission(needles, _needleEmission * flickerLevel);
    }

    private static Color AssignMaterial(Renderer[] renderers, Material material)
    {
        if (material == null)
            return Color.black;

        foreach (Renderer target in renderers)
            target.sharedMaterial = material;

        return material.GetColor(EmissionColorId);
    }

    private void ApplyEmission(Renderer[] renderers, Color emission)
    {
        foreach (Renderer target in renderers)
        {
            target.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, emission);
            target.SetPropertyBlock(_block);
        }
    }

    private float IdleLevel(InteriorLampSwitch lampSwitch)
    {
        if (lampSwitch == null)
            return 0f;

        switch (lampSwitch.Current)
        {
            case InteriorLampSwitch.Mode.Dim:
                return _config.CourtesyLightIdleLevel;
            case InteriorLampSwitch.Mode.Bright:
                return 1f;
            default:
                return 0f;
        }
    }

    private static bool AnyOpen(OpenablePart[] parts)
    {
        foreach (OpenablePart part in parts)
        {
            if (part != null && part.IsOpen)
                return true;
        }

        return false;
    }

    private class CourtesyLight
    {
        private readonly LampSet _lamp;
        private readonly Renderer _lens;
        private readonly MaterialPropertyBlock _block;
        private readonly Color _emission;
        private float _level;
        private float _hold;

        public CourtesyLight(Light light, Renderer lens, Material lensMaterial, MaterialPropertyBlock block)
        {
            _lamp = new LampSet(light);
            _lens = lens;
            _block = block;

            if (lens == null || lensMaterial == null)
                return;

            lens.sharedMaterial = lensMaterial;
            _emission = lensMaterial.GetColor(EmissionColorId);
        }

        public void Update(bool open, float idleLevel, float flickerLevel, CarConfig config)
        {
            if (open)
            {
                _level = 1f;
                _hold = config.CourtesyLightHoldTime;
            }
            else if (_hold > 0f)
            {
                _hold -= Time.deltaTime;
            }
            else
            {
                _level = Mathf.MoveTowards(_level, idleLevel, Time.deltaTime / Mathf.Max(config.CourtesyLightFadeTime, 0.01f));
            }

            float level = _level * flickerLevel;
            _lamp.Apply(level);

            if (_lens == null)
                return;

            _lens.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, _emission * level);
            _lens.SetPropertyBlock(_block);
        }
    }
}
