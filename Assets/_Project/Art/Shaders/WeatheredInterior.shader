Shader "Kamer vol/Weathered Interior"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [NoScaleOffset][Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Relief", Range(0,2)) = 1
        _Smoothness("Finish", Range(0,1)) = 0.3
        _Metallic("Metal", Range(0,1)) = 0
        [NoScaleOffset] _WearMap("Patina (R) / streaks (G) / grain (B)", 2D) = "gray" {}
        _DetailAlbedoMapScale("Weathering", Range(0,1)) = 0.65
        _DetailNormalMapScale("Wear frequency", Range(0.1,8)) = 1
        _SpecColor("Stain tint",Color) = (.44,.32,.21,1)
        [Toggle(_PROJECT_GRAIN)] _ProjectGrain("Project wood grain onto trim", Float) = 0
        [Toggle(_FLOOR_CONTACT)] _FloorContact("Floor contact shading", Float) = 0
        _DetailAlbedoMap("Contact map (world XZ)", 2D) = "white" {}
        _OcclusionStrength("Contact strength",Range(0,1)) = 0.8
        [HideInInspector] _Surface("Surface type", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Interior"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment InteriorFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma shader_feature_local_fragment _FLOOR_CONTACT
            #pragma shader_feature_local_fragment _PROJECT_GRAIN
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            TEXTURE2D(_WearMap);
            SAMPLER(sampler_WearMap);

            half4 InteriorFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Object projection keeps the stains attached when a hinged door swings.
                float3 local = TransformWorldToObject(input.positionWS);
                float3 n = abs(TransformWorldToObjectNormal(input.normalWS));
                float2 plane = n.y > max(n.x,n.z) ? local.xz : float2(n.x > n.z ? local.z : local.x, local.y);
                #if defined(_PROJECT_GRAIN)
                    // The original lintel UVs collapse to a line on several frames.
                    input.uv = plane.yx * _BaseMap_ST.xy + _BaseMap_ST.zw;
                #endif
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                half3 wear = SAMPLE_TEXTURE2D(_WearMap,sampler_WearMap,plane * _DetailNormalMapScale).rgb;
                half stain = smoothstep(.34h,.84h,wear.r * .72h + wear.g * .28h + (wear.b-.5h)*.18h);
                half amount = stain * _DetailAlbedoMapScale;
                surface.albedo *= lerp(1.0h.xxx,_SpecColor.rgb,amount);
                surface.albedo *= 1.0h + (wear.b-.5h)*.23h*_DetailAlbedoMapScale;
                surface.smoothness = saturate(surface.smoothness + (wear.g-.5h)*.24h - amount*.19h);
                #if defined(_FLOOR_CONTACT)
                    float2 uv = input.positionWS.xz * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw;
                    half contact = SAMPLE_TEXTURE2D(_DetailAlbedoMap,sampler_DetailAlbedoMap,uv).r;
                    surface.albedo *= lerp(1.0h,contact,_OcclusionStrength);
                    surface.occlusion *= lerp(1.0h,contact,_OcclusionStrength);
                #endif
                InputData data;
                InitializeInputData(input,surface.normalTS,data);
                InitializeBakedGIData(input,data);
                half4 color = UniversalFragmentPBR(data,surface);
                return half4(MixFog(color.rgb,data.fogCoord),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }
}
