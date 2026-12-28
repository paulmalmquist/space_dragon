Shader "Hidden/SpaceDragon/PalmettoCanopy"
{
    Properties { _Sprays("Blender plant studies", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Sprays);
        SAMPLER(sampler_Sprays);
        struct Varyings
        {
            float4 clipPos : SV_POSITION;
            float3 world : TEXCOORD0;
            float2 uv : TEXCOORD1;
            half4 tint : COLOR;
            half3 normal : TEXCOORD2;
            half fog : TEXCOORD3;
        };
        Varyings Plant(float4 position : POSITION, half3 normal : NORMAL, half4 color : COLOR, float2 uv : TEXCOORD0)
        {
            Varyings o;
            o.world = TransformObjectToWorld(position.xyz);
            o.normal = TransformObjectToWorldNormal(normal);
            o.clipPos = TransformWorldToHClip(o.world);
            o.uv = uv;
            o.tint = color;
            o.fog = ComputeFogFactor(o.clipPos.z);
            return o;
        }
        half3 Paint(Varyings i)
        {
            half4 spray = SAMPLE_TEXTURE2D(_Sprays, sampler_Sprays, i.uv);
            // Choose bark by its reserved UV interval. At a triangle edge
            // a pixel centre may extrapolate a leaf UV slightly below zero.
            if (i.uv.x < -.35)
            {
                half grain = frac(sin(dot(floor(i.world.xz*31) + floor(i.world.y*4)*.07,float2(12.91,78.12)))*137.7);
                return i.tint.rgb * (.77h + .32h*grain);
            }
            clip(spray.a - .24h);
            half luminance = dot(spray.rgb,half3(.23h,.66h,.11h));
            return lerp(spray.rgb,luminance.xxx,.19h) * half3(.94h,.99h,1.11h) * i.tint.rgb;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Plant
            #pragma fragment Foliage
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Foliage(Varyings i) : SV_Target
            {
                half3 pigment = Paint(i);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half sunlit = saturate(.42h+.58h*dot(normalize(i.normal),sun.direction));
                half3 ambient = half3(.40h,.48h,.52h);
                half3 lit = pigment * (ambient + sun.color * (.83h * sunlit * sun.shadowAttenuation));
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Plant
            #pragma fragment Cast
            half4 Cast(Varyings i) : SV_Target { return half4(Paint(i),1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Plant
            #pragma fragment Depth
            half Depth(Varyings i) : SV_Target { Paint(i); return i.clipPos.z; }
            ENDHLSL
        }
    }
}
