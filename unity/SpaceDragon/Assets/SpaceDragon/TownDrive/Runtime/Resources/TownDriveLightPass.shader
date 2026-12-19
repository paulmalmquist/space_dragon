// Shared by the hinged entry pane and feathered floor contacts. Loaded
// from Resources to keep the one transparent pass available in players.
Shader "Hidden/SpaceDragon/TownDriveLightPass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half2 uv : TEXCOORD2;
                half2 data : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.data = input.color.ra;
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (input.data.x < .5h)
                {
                    half2 d = input.uv * input.uv;
                    half edge = 1.0h - smoothstep(.005h, 1.0h, dot(d,d));
                    return half4(.009h, .012h, .016h, edge * input.data.y);
                }
                // Clear at normal incidence. Grazing views carry more of the
                // room's warm fill or the porch's cool sky, from either side.
                half3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half incidence = dot(v, normalize(input.normalWS));
                half f = 1.0h - saturate(abs(incidence));
                half3 tint = incidence > 0 ? half3(.28h,.24h,.19h) : half3(.24h,.36h,.48h);
                return half4(tint, .075h + .32h * f * f * f);
            }
            ENDHLSL
        }
    }
}
