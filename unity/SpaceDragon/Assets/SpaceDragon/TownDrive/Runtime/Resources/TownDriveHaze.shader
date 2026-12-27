Shader "Hidden/SpaceDragon/StreetMist"
{
    Properties { _Veil("Veil",Color) = (.48,.56,.63,.14) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Veil;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float altitude : TEXCOORD0; };
            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(vertex.xyz);
                output.clip = TransformWorldToHClip(world);
                output.altitude = world.y;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_Veil.rgb, _Veil.a * exp2(-max(0, input.altitude - 1) / 18));
            }
            ENDHLSL
        }
    }
}
