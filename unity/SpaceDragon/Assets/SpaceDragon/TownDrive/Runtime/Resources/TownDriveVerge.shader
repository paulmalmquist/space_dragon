Shader "Hidden/SpaceDragon/StreetVerge"
{
    Properties { _Aggregate("Aggregate and damp spots",2D)="gray" {} }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            TEXTURE2D(_Aggregate); SAMPLER(sampler_Aggregate);
            struct Varyings { float4 clip : SV_POSITION; half4 tint : COLOR; float3 world : TEXCOORD0; half3 sunlight : TEXCOORD1; };
            Varyings Vert(float4 vertex : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings result;
                result.clip = TransformObjectToHClip(vertex.xyz);
                Light sun = GetMainLight();
                half3 n = TransformObjectToWorldNormal(normal);
                n = n.y < 0 ? -n : n;
                result.world = TransformObjectToWorld(vertex.xyz);
                result.tint = half4(color.rgb,ComputeFogFactor(result.clip.z));
                result.sunlight = sun.color * saturate(dot(n,sun.direction)) * .54;
                return result;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 detail = SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,i.world.xz*.57);
                half4 stains = SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,i.world.xz*.116);
                half rough = clamp(.65h+.39h*detail.g+.17h*stains.b+.13h*detail.r,.54h,1.21h);
                half shade = GetMainLight(TransformWorldToShadowCoord(i.world)).shadowAttenuation;
                half3 light = half3(.29,.34,.39) + i.sunlight*shade;
                return half4(MixFog(i.tint.rgb*light*rough,i.tint.a),1);
            }
            ENDHLSL
        }
    }
}
