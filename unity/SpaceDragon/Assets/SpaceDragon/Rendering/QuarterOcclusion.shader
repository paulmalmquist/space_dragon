Shader "Hidden/SpaceDragon/QuarterOcclusion"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float EyeDepth(float2 uv)
        {
            return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
        }

        // Opposing horizon slopes cancel on a plane. Reject unrelated depth
        // layers beyond the local radius to avoid silhouettes against the sky.
        float Horizon(float2 uv, float depth, float radius)
        {
            float dz = depth - EyeDepth(uv);
            return dz * rsqrt(radius * radius + dz * dz) * saturate(1 - abs(dz) / .48);
        }

        float Pair(float2 uv, float2 offset, float depth, float radius)
        {
            return saturate(Horizon(uv + offset, depth, radius) + Horizon(uv - offset, depth, radius) - .045);
        }

        float2 Occlusion(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float depth = EyeDepth(uv);
            float radius = min(.12, .035 * depth);
            float2 shift = abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11)) * (.5 * radius / depth);
            float ao = Pair(uv, float2(shift.x, 0), depth, radius)
                     + Pair(uv, float2(0, shift.y), depth, radius)
                     + Pair(uv, shift * .50, depth, .707 * radius)
                     + Pair(uv, shift * float2(-.50, .50), depth, .707 * radius);
            return float2(.12 * ao * saturate(1 - depth / 40), depth);
        }

        half4 Apply(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float2 ao = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rg;
            float keep = saturate(1 - abs(ao.y - EyeDepth(uv)) / (.055 + .018 * ao.y));
            half shade = 1 - ao.x * keep;
            return half4(shade, shade, shade, 1);
        }
        ENDHLSL

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Occlusion
            ENDHLSL
        }
        Pass
        {
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Apply
            ENDHLSL
        }
    }
}
