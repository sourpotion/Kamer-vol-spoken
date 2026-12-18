Shader "Kamer vol/Lantern Glass"
{
    Properties
    {
        [HDR] _Core("Light through glass", Color) = (2.8,1.3,.51,1)
        _Edge("Smoked edges", Color) = (.5,.22,.11,1)
        _Flutes("Flutes",Range(4,48)) = 18
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Core, _Edge;
                half _Flutes;
            CBUFFER_END
            struct Vertex { float3 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interp { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Interp Vert(Vertex v)
            {
                Interp o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Interp i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half rib = cos(i.uv.x * _Flutes * TWO_PI);
                half band = saturate(1 - abs(i.uv.y * 2 - 1));
                half light = smoothstep(0,.84h,band) * (.84h+.16h*rib);
                return half4(lerp(_Edge.rgb,_Core.rgb,light),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
