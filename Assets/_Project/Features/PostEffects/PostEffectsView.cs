using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostEffectsView : MonoBehaviour
{
    private static readonly int PosterizeEnabledId = Shader.PropertyToID("_RTPosterizeEnabled");
    private static readonly int PosterizeLevelsId = Shader.PropertyToID("_RTPosterizeLevels");
    private static readonly int DitherStrengthId = Shader.PropertyToID("_RTDitherStrength");

    [SerializeField] private PostEffectsConfig config;

    private UniversalRenderPipelineAsset _pipeline;
    private float _originalRenderScale;
    private UpscalingFilterSelection _originalUpscalingFilter;

    private Volume _volume;
    private VolumeProfile _profile;
    private FilmGrain _grain;
    private Vignette _vignette;
    private ColorAdjustments _color;
    private Tonemapping _tonemapping;

    private void OnEnable()
    {
        _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (_pipeline != null)
        {
            _originalRenderScale = _pipeline.renderScale;
            _originalUpscalingFilter = _pipeline.upscalingFilter;
        }

        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _grain = _profile.Add<FilmGrain>(true);
        _vignette = _profile.Add<Vignette>(true);
        _color = _profile.Add<ColorAdjustments>(true);
        _tonemapping = _profile.Add<Tonemapping>(true);

        _volume = gameObject.AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = 100f;
        _volume.sharedProfile = _profile;

        EnableCameraPostProcessing();
        Apply();
    }

    private void Update()
    {
        Apply();
    }

    private void OnDisable()
    {
        if (_pipeline != null)
        {
            _pipeline.renderScale = _originalRenderScale;
            _pipeline.upscalingFilter = _originalUpscalingFilter;
        }

        Shader.SetGlobalFloat(PosterizeEnabledId, 0f);

        if (_volume != null)
            Destroy(_volume);
        if (_profile != null)
            Destroy(_profile);
    }

    private void Apply()
    {
        if (config == null)
            return;

        if (_pipeline != null)
        {
            _pipeline.renderScale = config.Pixelation ? config.RenderScale : _originalRenderScale;
            _pipeline.upscalingFilter = config.Pixelation ? UpscalingFilterSelection.Point : _originalUpscalingFilter;
        }

        Shader.SetGlobalFloat(PosterizeEnabledId, config.Posterize ? 1f : 0f);
        Shader.SetGlobalFloat(PosterizeLevelsId, config.ColorLevels);
        Shader.SetGlobalFloat(DitherStrengthId, config.Dither ? config.DitherStrength : 0f);

        _grain.active = config.FilmGrain;
        _grain.intensity.Override(config.GrainIntensity);

        _vignette.active = config.Vignette;
        _vignette.intensity.Override(config.VignetteIntensity);

        _color.active = config.ColorAdjustments;
        _color.contrast.Override(config.Contrast);
        _color.saturation.Override(config.Saturation);
        _color.postExposure.Override(config.PostExposure);

        _tonemapping.active = config.Tonemapping;
        _tonemapping.mode.Override(TonemappingMode.ACES);
    }

    private static void EnableCameraPostProcessing()
    {
        Camera camera = Camera.main;
        if (camera != null && camera.TryGetComponent(out UniversalAdditionalCameraData data))
            data.renderPostProcessing = true;
    }
}
