# PostEffects

Retro post processing: film grain, vignette, color, posterize with dithering and lower render resolution.

## Main
- PostEffectsView: creates a Volume at runtime with Film Grain, Vignette, Color Adjustments and Tonemapping. It also changes the URP render scale and turns on posterize.
- PostEffectsConfig: all the settings.

## Resources
- Prefabs/PostEffects.prefab.
- Configurations/PostEffectsConfig.asset.
- Shaders/RetroPosterize.shader. Its material lives in Global/Art/Shaders/PostEffects.
