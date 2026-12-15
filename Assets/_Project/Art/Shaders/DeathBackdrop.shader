Shader "Kamer vol/Death Backdrop"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half _Fade;

            half3 SampleScene(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 diagonal = 0.0012 * float2(_ScreenParams.y / _ScreenParams.x, 1);
                float2 opposite = diagonal * float2(1, -1);
                half3 blurred = (SampleScene(uv) + SampleScene(uv + diagonal) +
                    SampleScene(uv - diagonal) + SampleScene(uv + opposite) +
                    SampleScene(uv - opposite)) * 0.2h;
                half3 softened = lerp(blurred, Luminance(blurred).xxx, 0.25h);
                // Blend over the original eye image, preserving luminance and most of its colour.
                return half4(softened, 0.72h * _Fade);
            }
            ENDHLSL
        }
    }
}
