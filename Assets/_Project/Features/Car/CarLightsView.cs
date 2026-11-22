using UnityEngine;
using Zenject;

public class CarLightsView : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Renderer frontLights;
    [SerializeField] private Renderer rearLights;
    [SerializeField] private Material frontMaterial;
    [SerializeField] private Material rearMaterial;
    [SerializeField] private Light[] headlights;
    [SerializeField] private Light headlightGlow;
    [SerializeField] private Light[] rearLamps;
    [SerializeField] private FlickerLight flicker;

    private CarLightsService _lights;
    private MaterialPropertyBlock _block;
    private LampSet _front;
    private LampSet _glow;
    private LampSet _rear;
    private Color _frontEmission;
    private Color _rearEmission;

    [Inject]
    public void Construct(CarLightsService lights)
    {
        _lights = lights;
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _front = new LampSet(headlights);
        _glow = new LampSet(headlightGlow);
        _rear = new LampSet(rearLamps);
        _frontEmission = PrepareRenderer(frontLights, frontMaterial);
        _rearEmission = PrepareRenderer(rearLights, rearMaterial);
    }

    private void Start()
    {
        if (flicker != null)
            flicker.LitProvider = () => _lights.HeadlightsOn;
    }

    private void Update()
    {
        _lights?.Tick();
    }

    private void LateUpdate()
    {
        if (_lights == null)
            return;

        float flickerLevel = flicker != null ? flicker.Level : 1f;
        float front = _lights.FrontLevel * flickerLevel;
        float rear = _lights.RearLevel * flickerLevel;

        _front.Apply(front);
        _glow.Apply(front);
        _rear.Apply(rear);
        ApplyEmission(frontLights, _frontEmission, front);
        ApplyEmission(rearLights, _rearEmission, rear);
    }

    private static Color PrepareRenderer(Renderer target, Material material)
    {
        if (target == null)
            return Color.black;

        if (material != null)
            target.sharedMaterial = material;

        Material shared = target.sharedMaterial;
        return shared != null && shared.HasProperty(EmissionColorId) ? shared.GetColor(EmissionColorId) : Color.black;
    }

    private void ApplyEmission(Renderer target, Color baseEmission, float level)
    {
        if (target == null)
            return;

        target.GetPropertyBlock(_block);
        _block.SetColor(EmissionColorId, baseEmission * level);
        target.SetPropertyBlock(_block);
    }
}
