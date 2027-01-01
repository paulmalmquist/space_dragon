Shader "SpaceDragon/TownDrive/FilmedSky"
{
    Properties
    {
        _Tex("CC0 floating point sky", Cube) = "grey" {}
        _Exposure("Exposure", Float) = 0.55
        _Rotation("Azimuth", Float) = 212
        _Tint("Tint", Color) = (0.88,0.98,1,1)
        _HorizonLift("Cloud elevation remap", Range(0,0.6)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Exposure, _Rotation, _HorizonLift;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float angle = radians(_Rotation);
                direction.xz = float2(cos(angle)*direction.x-sin(angle)*direction.z,
                    sin(angle)*direction.x+cos(angle)*direction.z);
                // The photographed cloud bank sits much lower than this CC0
                // sky's clouds. Remap sky elevation only, never the camera or
                // world horizon. Keep explicit mip0 for the visible sky; the
                // same cube's convolved mips remain available to reflections.
                direction.y += _HorizonLift * (1.0 - abs(direction.y));
                half3 radiance = SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, normalize(direction), 0).rgb;
                return half4(radiance * _Tint.rgb * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
