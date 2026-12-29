Shader "SpaceDragon/Dogfight/Orbit Stars"
{
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vertex
            {
                float3 direction : POSITION;
                float2 corner : TEXCOORD0;
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Point
            {
                float4 clip : SV_POSITION;
                half2 offset : TEXCOORD0;
                half4 tint : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Point Vert(Vertex v)
            {
                Point o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Infinite celestial sphere. Only camera rotation changes a bearing.
                // Resolve even the faintest points with a soft subpixel footprint.
                o.clip = TransformWorldToHClip(GetCameraPositionWS() + v.direction);
                float scale = max(1.0, _ScaledScreenParams.y / 800.0);
                o.offset = v.corner * (1.65h + 4.8h * v.tint.a);
                o.clip.xy += o.offset * (2 * scale / _ScaledScreenParams.xy) * o.clip.w;
                o.tint = v.tint;
                return o;
            }
            half4 Frag(Point i) : SV_Target
            {
                half m = i.tint.a;
                half d2 = dot(i.offset, i.offset);
                half width = .45h + .35h * m;
                half core = exp2(-d2 / (width * width));
                half sheen = exp2(-.47h * d2) * m * m;
                half energy = .08h + .44h * m + 2.9h * m * m * m;
                return half4(i.tint.rgb * energy * (core + .071h * sheen), 0);
            }
            ENDHLSL
        }
    }
}
