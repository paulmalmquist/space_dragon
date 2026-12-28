Shader "Hidden/SpaceDragon/PalmettoSky"
{
    Properties
    {
        [NoScaleOffset] _CloudLight ("Cumulus and cirrus", 2D) = "black" {}
        _TowardSun ("Sun direction", Vector) = (.509,.786,.351,0)
        _Horizon ("Coastal haze", Color) = (.735,.802,.855,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CloudLight);
            SAMPLER(sampler_CloudLight);
            CBUFFER_START(UnityPerMaterial)
                float4 _TowardSun;
                float4 _Horizon;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 view : TEXCOORD0; };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(vertex.xyz);
                o.view = vertex.xyz;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.view);
                float elevation = saturate(ray.y);
                float toward = saturate(dot(ray, _TowardSun.xyz));
                // Azimuth wraps. Keep the vertical axis clamped and prevent
                // the azimuth seam from selecting the coarsest mip.
                float2 uv = float2(atan2(ray.x, ray.z) * (0.5 / PI), asin(elevation) * (2.0 / PI));
                float2 dx = ddx(uv), dy = ddy(uv);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                float3 cloud = SAMPLE_TEXTURE2D_GRAD(_CloudLight, sampler_CloudLight, uv, dx, dy).rgb;

                // Thin high veils pick up the sun. The actual solar disc uses
                // the directional light, including in the rear-view camera.
                float3 clear = lerp(float3(.135,.326,.666), float3(.033,.126,.355), sqrt(elevation));
                clear += float3(.44,.47,.51) * cloud.b * .46;
                float glow = .24 * pow(toward, 6) + .24 * pow(toward, 38)
                           + .012 / max(.00045, 1.002 - toward)
                           + 7 * smoothstep(.999978, .999995, toward);
                clear += float3(1,.91,.76) * glow;

                // The bake contains integrated opacity and light through a 3D
                // cloud deck. The blue base cools the shaded undersides, while
                // progressively denser sea haze absorbs distant banks.
                float3 cumulus = cloud.r * float3(.076,.139,.235) + cloud.g * float3(1.83,1.80,1.75);
                float3 deck = (1-cloud.r) * clear + cumulus;
                float visibility = smoothstep(.058,.13,elevation) * (1 - exp2(-10*elevation));
                float3 sky = lerp(clear, deck, visibility);
                float haze = exp2(-7.8 * elevation);
                sky = lerp(sky, _Horizon.rgb, haze);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
