Shader "Kamer vol/Lantern Glow"
{
    Properties { [HDR] _Color("Glow",Color) = (.4,.2,.08,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Vertex { float3 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interp { float4 positionCS:SV_POSITION; half2 uv:TEXCOORD0; half fade:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Interp Vert(Vertex v)
            {
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 center = TransformObjectToWorld(0.0.xxx);
                float3 view = TransformWorldToView(center);
                float scale = length(TransformObjectToWorldDir(float3(1,0,0), false));
                o.uv = v.positionOS.xy * 2;
                o.fade = smoothstep(.4,1.3,-view.z);
                view.xy += v.positionOS.xy * scale;
                o.positionCS = mul(UNITY_MATRIX_P,float4(view,1));
                return o;
            }
            half4 Frag(Interp i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half r2 = dot(i.uv,i.uv);
                half glow = saturate(1-r2);
                return half4(_Color.rgb * i.fade * glow * glow / (1 + 26*r2),0);
            }
            ENDHLSL
        }
    }
}
