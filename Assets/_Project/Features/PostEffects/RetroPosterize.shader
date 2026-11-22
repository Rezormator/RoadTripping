Shader "RoadTripping/RetroPosterize"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "RetroPosterize"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _RTPosterizeEnabled;
            float _RTPosterizeLevels;
            float _RTDitherStrength;

            static const float Bayer4x4[16] =
            {
                 0.0,  8.0,  2.0, 10.0,
                12.0,  4.0, 14.0,  6.0,
                 3.0, 11.0,  1.0,  9.0,
                15.0,  7.0, 13.0,  5.0
            };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
                if (_RTPosterizeEnabled < 0.5)
                    return color;

                float levels = max(_RTPosterizeLevels, 2.0) - 1.0;
                uint2 cell = uint2(input.positionCS.xy) % 4;
                float threshold = (Bayer4x4[cell.y * 4 + cell.x] + 0.5) / 16.0 - 0.5;

                float3 gamma = LinearToSRGB(saturate(color.rgb));
                gamma += threshold * _RTDitherStrength / levels;
                gamma = floor(saturate(gamma) * levels + 0.5) / levels;

                return half4(SRGBToLinear(gamma), color.a);
            }
            ENDHLSL
        }
    }
}
