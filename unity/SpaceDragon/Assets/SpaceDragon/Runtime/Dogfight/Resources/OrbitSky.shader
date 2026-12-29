Shader "SpaceDragon/Dogfight/Orbit Sky"
{
    Properties
    {
        _MainTex ("Nebula panorama", 2D) = "black" {}
        _Billows ("Periodic density", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Billows); SAMPLER(sampler_Billows);
            struct Vertex { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Sky
            {
                float4 clip : SV_POSITION;
                float3 ray : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Sky Vert(Vertex v)
            {
                Sky o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = TransformObjectToHClip(v.pos);
                o.ray = v.pos;
                return o;
            }
            float Field(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Billows, sampler_Billows, uv).r - .5;
            }
            half4 Frag(Sky i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float2 uv = float2(.5 - atan2(d.z, d.x) / TWO_PI, .5 + asin(clamp(d.y,-1,1)) / PI);
                // Use the same panorama and periodic texture as the scene. Project
                // density in several directions so clouds have no meridian seam.
                half3 base = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
                float2 p = float2(.89*d.x + .43*d.z, d.y + .34*d.x - .16*d.z);
                float a = Field(p * float2(.61,1.1) + .28);
                float b = Field(float2(d.z - d.x, p.y * 2.7) + a * .21);
                float c = Field(p * float2(4.4,8.5) + b * .32 + a * .55);
                float fine = Field(float2(p.x - d.z*.3, p.y) * float2(16,28) + c*.5);
                float dust = a*.66 + b*.41 + c*.25 + fine*.12;
                float lane = p.y - .10*d.z + dust*.53;
                half bank = exp2(-12 * lane * lane);
                half filaments = saturate(.43 + dust*1.55 + c*.5 + fine*.28);
                half burn = bank * filaments;
                // Amber light grazing the cloud edge, cool scattered light on
                // the opposite bank, and a dark gap behind the forward reticle.
                half warm = smoothstep(.08, .66, -d.x+.13*d.z);
                half3 gas = lerp(half3(.028h,.078h,.14h), half3(.20h,.074h,.025h), warm);
                half3 sky = base * (.23h + .52h*filaments) + half3(.001h,.002h,.005h);
                sky += gas * burn * (.27h + burn * 1.45h);
                sky += half3(.26h,.185h,.12h) * warm * pow(saturate(burn), 4);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
