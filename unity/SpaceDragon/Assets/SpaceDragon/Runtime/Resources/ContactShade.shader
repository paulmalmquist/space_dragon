Shader "SpaceDragon/FirstContact/Contact shade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            // Multiply the scene colour without affecting depth or camera alpha.
            Blend Zero OneMinusSrcAlpha
            ColorMask RGB
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 positionOS : POSITION;
                float3 disc : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 disc : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Output Vert(Input input)
            {
                Output output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.disc = input.disc;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 square = input.disc.xy * input.disc.xy;
                float falloff = saturate(1.0 - dot(square, square));
                return half4(0, 0, 0, input.disc.z * falloff * falloff);
            }
            ENDHLSL
        }
    }
}
