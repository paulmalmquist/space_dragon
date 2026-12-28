Shader "Hidden/SpaceDragon/StreetVerge"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings { float4 clip : SV_POSITION; half4 tint : COLOR; };
            Varyings Vert(float4 vertex : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings result;
                result.clip = TransformObjectToHClip(vertex.xyz);
                Light sun = GetMainLight();
                half3 n = TransformObjectToWorldNormal(normal);
                n = n.y < 0 ? -n : n;
                result.tint = half4(color.rgb * (half3(.34,.39,.43) + sun.color * saturate(dot(n,sun.direction)) * .54), ComputeFogFactor(result.clip.z));
                return result;
            }
            half4 Frag(Varyings input) : SV_Target { return half4(MixFog(input.tint.rgb, input.tint.a),1); }
            ENDHLSL
        }
    }
}
