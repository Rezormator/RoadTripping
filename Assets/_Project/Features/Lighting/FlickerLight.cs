using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class FlickerLight : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private struct EmissiveSlot
    {
        public Renderer renderer;
        public int index;
        public Color baseColor;
    }

    [SerializeField] private LightGroup group = LightGroup.Street;
    [SerializeField] private bool controlsLights = true;

    [Header("Random Flicker")]
    [SerializeField] private bool randomFlicker;
    [SerializeField] private FlickerPattern randomPattern;
    [SerializeField] private float randomInterval = 5f;
    [SerializeField, Range(0f, 1f)] private float randomChance = 0.1f;

    private readonly List<EmissiveSlot> _emissiveSlots = new List<EmissiveSlot>();
    private LightFlickerService _service;
    private MaterialPropertyBlock _block;
    private Light[] _lights;
    private bool[] _baseEnabled;
    private float[] _baseIntensity;
    private FlickerPattern _pattern;
    private System.Random _random = new System.Random();
    private float _duration;
    private float _remaining;
    private float _nextChange;
    private float _randomTimer;

    public LightGroup Group => group;
    public float Level { get; private set; } = 1f;
    public System.Func<bool> LitProvider { get; set; }

    public bool IsLit
    {
        get
        {
            if (!controlsLights)
                return LitProvider != null && LitProvider();

            for (int i = 0; i < _lights.Length; i++)
            {
                bool enabled = IsFlickering ? _baseEnabled[i] : _lights[i].enabled;
                if (enabled && _baseIntensity[i] > 0f)
                    return true;
            }

            return false;
        }
    }

    public bool IsFlickering => _pattern != null;

    [Inject]
    public void Construct(LightFlickerService service)
    {
        _service = service;
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _lights = GetComponentsInChildren<Light>(true);
        _baseEnabled = new bool[_lights.Length];
        _baseIntensity = new float[_lights.Length];
        for (int i = 0; i < _lights.Length; i++)
            _baseIntensity[i] = _lights[i].intensity;

        FindEmissiveSlots();
    }

    private void Start()
    {
        _service ??= ResolveFromScene();
        _service?.Register(this);
    }

    private LightFlickerService ResolveFromScene()
    {
        if (!ProjectContext.HasInstance)
            return null;

        DiContainer container = ProjectContext.Instance.Container.Resolve<SceneContextRegistry>()
            .TryGetContainerForScene(gameObject.scene);
        return container?.TryResolve<LightFlickerService>();
    }

    private void OnDestroy()
    {
        _service?.Unregister(this);
    }

    public void Play(FlickerPattern pattern) => Play(pattern, Random.Range(int.MinValue, int.MaxValue));

    public void Play(FlickerPattern pattern, int seed)
    {
        if (pattern == null)
            return;

        if (!IsFlickering)
            CaptureEnabledState();

        _pattern = pattern;
        _random = new System.Random(seed);
        _duration = Mathf.Max(Range(pattern.DurationRange), 0.01f);
        _remaining = _duration;
        _nextChange = 0f;
    }

    private void Update()
    {
        if (IsFlickering)
            UpdateFlicker();
        else if (randomFlicker)
            UpdateRandom();
    }

    private void UpdateRandom()
    {
        _randomTimer += Time.deltaTime;
        if (_randomTimer < randomInterval)
            return;

        _randomTimer = 0f;
        if (Random.value < randomChance)
            Play(randomPattern);
    }

    private void UpdateFlicker()
    {
        _remaining -= Time.deltaTime;
        if (_remaining <= 0f)
        {
            Finish();
            return;
        }

        if (_pattern.Mode == FlickerPattern.FlickerMode.Curve)
        {
            ApplyLevel(_pattern.IntensityCurve.Evaluate(1f - _remaining / _duration), _pattern.AffectEmission);
            return;
        }

        _nextChange -= Time.deltaTime;
        if (_nextChange > 0f)
            return;

        _nextChange = 1f / Mathf.Max(_pattern.ChangesPerSecond, 0.01f);
        float level = _random.NextDouble() < _pattern.OffChance ? 0f : Range(_pattern.IntensityRange);
        ApplyLevel(level, _pattern.AffectEmission);
    }

    private float Range(Vector2 range) => Mathf.Lerp(range.x, range.y, (float)_random.NextDouble());

    private void Finish()
    {
        FlickerPattern.EndState end = _pattern.End;
        bool affectEmission = _pattern.AffectEmission;
        _pattern = null;
        Level = end == FlickerPattern.EndState.StayOff ? 0f : 1f;
        if (!controlsLights)
            return;

        switch (end)
        {
            case FlickerPattern.EndState.StayOff:
                ApplyLevel(0f, affectEmission);
                SetLightsEnabled(false);
                break;
            case FlickerPattern.EndState.StayOn:
                ApplyLevel(1f, affectEmission);
                SetLightsEnabled(true);
                break;
            default:
                RestoreBaseState();
                break;
        }
    }

    private void ApplyLevel(float level, bool affectEmission)
    {
        Level = level;
        if (!controlsLights)
            return;

        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i].enabled = level > 0f;
            _lights[i].intensity = _baseIntensity[i] * level;
        }

        if (!affectEmission)
            return;

        foreach (EmissiveSlot slot in _emissiveSlots)
        {
            slot.renderer.GetPropertyBlock(_block, slot.index);
            _block.SetColor(EmissionColorId, slot.baseColor * level);
            slot.renderer.SetPropertyBlock(_block, slot.index);
        }
    }

    private void RestoreBaseState()
    {
        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i].enabled = _baseEnabled[i];
            _lights[i].intensity = _baseIntensity[i];
        }

        _block.Clear();
        foreach (EmissiveSlot slot in _emissiveSlots)
            slot.renderer.SetPropertyBlock(_block, slot.index);
    }

    private void SetLightsEnabled(bool enabled)
    {
        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i].enabled = enabled;
            _lights[i].intensity = _baseIntensity[i];
        }
    }

    private void CaptureEnabledState()
    {
        for (int i = 0; i < _lights.Length; i++)
            _baseEnabled[i] = _lights[i].enabled;
    }

    private void FindEmissiveSlots()
    {
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !material.IsKeywordEnabled("_EMISSION") || !material.HasProperty(EmissionColorId))
                    continue;

                _emissiveSlots.Add(new EmissiveSlot
                {
                    renderer = renderer,
                    index = i,
                    baseColor = material.GetColor(EmissionColorId)
                });
            }
        }
    }
}
