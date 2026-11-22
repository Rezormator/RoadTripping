using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Post Effects Config", fileName = "PostEffectsConfig")]
public class PostEffectsConfig : ScriptableObject
{
    [field: Header("Pixelation")]
    [field: SerializeField] public bool Pixelation { get; private set; } = true;
    [field: SerializeField, Range(0.1f, 1f)] public float RenderScale { get; private set; } = 0.4f;

    [field: Header("Posterize")]
    [field: SerializeField] public bool Posterize { get; private set; } = true;
    [field: SerializeField, Range(2, 64)] public int ColorLevels { get; private set; } = 10;
    [field: SerializeField] public bool Dither { get; private set; } = true;
    [field: SerializeField, Range(0f, 2f)] public float DitherStrength { get; private set; } = 1f;

    [field: Header("Film Grain")]
    [field: SerializeField] public bool FilmGrain { get; private set; } = true;
    [field: SerializeField, Range(0f, 1f)] public float GrainIntensity { get; private set; } = 0.4f;

    [field: Header("Vignette")]
    [field: SerializeField] public bool Vignette { get; private set; } = true;
    [field: SerializeField, Range(0f, 1f)] public float VignetteIntensity { get; private set; } = 0.35f;

    [field: Header("Color")]
    [field: SerializeField] public bool ColorAdjustments { get; private set; } = true;
    [field: SerializeField, Range(-100f, 100f)] public float Contrast { get; private set; } = 15f;
    [field: SerializeField, Range(-100f, 100f)] public float Saturation { get; private set; } = -20f;
    [field: SerializeField, Range(-3f, 3f)] public float PostExposure { get; private set; } = 0f;

    [field: Header("Tonemapping")]
    [field: SerializeField] public bool Tonemapping { get; private set; } = true;
}
