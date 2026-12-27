Shader "Hidden/TownDrive/SignLettering"
{
    Properties { _MainTex ("Glyphs", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            ZTest LEqual
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Vertex { float3 position : POSITION; float2 uv : TEXCOORD0; half4 ink : COLOR; };
            struct Varying { float4 clipPosition : SV_POSITION; float2 uv : TEXCOORD0; half4 ink : COLOR; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.clipPosition = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                o.ink = v.ink;
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - .36h);
                return half4(i.ink.rgb, 1);
            }
            ENDHLSL
        }
    }
}
