Shader "SpaceDragon/FirstContact/Projected design"
{
    Properties { _SignalState("Time, reveal, sweep, answered", Vector) = (0,1.1,2,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+6" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SignalState;
            CBUFFER_END

            struct Input
            {
                float3 vertex : POSITION;
                float3 direction : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float4 ink : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Expand each stroke by its world-space width in the eye's own view.
            Output Vert(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 v = TransformWorldToView(TransformObjectToWorld(i.vertex));
                float2 dir = mul((float3x3)UNITY_MATRIX_MV, i.direction).xy;
                float2 side = float2(-dir.y, dir.x) * rsqrt(max(dot(dir, dir), 0.0001));
                v.xy += side * i.uv.x * i.uv.y;
                o.position = mul(UNITY_MATRIX_P, float4(v, 1));
                o.local = float3(i.vertex.xy, i.uv.x);
                o.ink = i.color;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float reveal = smoothstep(0., 0.15, _SignalState.y - i.local.y);
                float scan = 1.0 - smoothstep(0., 0.23, abs(i.local.x - _SignalState.z));
                float contour = 1.0 - smoothstep(0.14, 1., abs(i.local.z));
                float raster = 0.92 + 0.08 * sin(167.0 * i.local.y - 3.0 * _SignalState.x);
                float gain = raster + 0.85 * scan + 0.65 * (1.0 - reveal);
                float3 glow = i.ink.rgb * gain;
                glow += i.ink.b * float3(0.1, 0.07, 0.0) * _SignalState.w;
                return half4(glow, i.ink.a) * (reveal * contour);
            }
            ENDHLSL
        }
    }
}
