Shader "SpaceDragon/TownDrive/WetFilm"
{
    Properties
    {
        _BaseMap("Asphalt detail", 2D) = "white" {}
        _BumpMap("Asphalt normal", 2D) = "bump" {}
        _WetMask("Authored wetness / smoothness / flattening / coverage", 2D) = "black" {}
        _BaseColor("Damp asphalt tint", Color) = (0.24,0.28,0.30,1)
        _MaskWorld("World minimum XZ / inverse size XZ", Vector) = (-165,-98,0.005524862,0.00877193)
        _DetailScale("Detail repeat metres", Float) = 2.08
        _NormalStrength("Micro normal strength", Range(0,1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "WetSkyFilm"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            // The imported road includes coincident context/ribbon surfaces.
            // Only the nearest lifted coating may blend at each pixel.
            ZWrite On
            ZTest Less
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define _ALPHAPREMULTIPLY_ON 1
            #define _SPECULAR_SETUP 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_WetMask); SAMPLER(sampler_WetMask);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _MaskWorld;
                float _DetailScale;
                half _NormalStrength;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 worldUv = (input.positionWS.xz - _MaskWorld.xy) * _MaskWorld.zw;
                half4 wet = SAMPLE_TEXTURE2D(_WetMask, sampler_WetMask, worldUv);
                // Coverage is zero beyond the explicit S0-175 region. No global
                // material, road or terrain response is altered by this film.
                clip(wet.a - 0.005h);
                float2 detailUv = input.positionWS.xz / _DetailScale;
                half3 asphalt = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, detailUv).rgb;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, detailUv), _NormalStrength * (1.0h - wet.b));
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normalize(half3(normalTS.x, normalTS.z, normalTS.y));
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fog;
                lighting.vertexLighting = half3(0,0,0);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = asphalt * _BaseColor.rgb;
                surface.specular = half3(0.028h,0.028h,0.028h);
                surface.metallic = 0;
                surface.smoothness = wet.g;
                surface.normalTS = normalTS;
                surface.occlusion = 1;
                surface.alpha = lerp(0.18h, 0.72h, wet.r);
                half4 color = UniversalFragmentPBR(lighting, surface);
                // Fog and edge coverage must also attenuate the premultiplied
                // reflection. Otherwise low-alpha edges add a solid blue band.
                color.rgb = MixFog(color.rgb / max(color.a, 0.0001h), input.fog) * color.a;
                return color * wet.a;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
