Shader "Hidden/SpaceDragon/TownDriveSurfaces"
{
    Properties
    {
        _Variation ("Aggregate, pits, stain, moisture", 2D) = "gray" {}
        _Finish ("Surface", Float) = 1
        _RoadContrast ("Reduce sky glare on asphalt", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-80" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // Over the original lit surface. Keep its scan, local lighting,
            // occlusion, shadows and fog. No new depth or shadow caster.
            ZWrite Off
            ZTest LEqual
            Offset 0, -1
            Cull Back
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Finish;
                float _RoadContrast;
            CBUFFER_END
            TEXTURE2D(_Variation);
            SAMPLER(sampler_Variation);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 modelPosition : TEXCOORD2;
                half atlasRow : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.modelPosition = v.positionOS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.atlasRow = v.uv.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 toEye = GetWorldSpaceViewDir(i.world);
                float distance2 = dot(toEye, toEye);
                half fade = 1 - smoothstep(625., 8100., distance2);
                clip(fade - .001h);

                half3 n = normalize(i.normalWS);
                half top = saturate((n.y - .85h) * 7.0h);
                // Face-projected metre coordinates. Use object coordinates
                // only for the location of hand-placed fixtures in the shop.
                float2 p = abs(n.y) > .65h ? i.world.xz :
                    (abs(n.x) > abs(n.z) ? i.world.zy : i.world.xy);
                float2 rotated = float2(dot(p, float2(.8, .6)), dot(p, float2(-.6, .8)));
                half4 fine = SAMPLE_TEXTURE2D(_Variation, sampler_Variation, p * .59);
                half4 broad = SAMPLE_TEXTURE2D(_Variation, sampler_Variation, rotated * .043);
                half4 mottling = SAMPLE_TEXTURE2D(_Variation, sampler_Variation, p * float2(.105, .206));
                half film = broad.a * .52h + mottling.b * .29h + fine.b * .19h;
                half water = smoothstep(.56h, .76h, film);
                half grit = saturate(1.1h - .72h * fine.r - .38h * fine.g);
                half stain = .065h * grit + .045h * broad.g;
                half sheen = 0;
                float x = abs(i.modelPosition.x), z = i.modelPosition.z;
                if (_Finish < 3.5)
                {
                    // Road, gutter, then parking. Thin discontinuous lengths
                    // of sealant emerge at the edge of resurfaced sections.
                    half lip = abs(mottling.a - .49h);
                    half seam = (1 - smoothstep(.003h, .017h, lip)) *
                        smoothstep(.52h, .71h, broad.b) * (1 - smoothstep(64., 400., distance2));
                    stain += lerp(.19h, .06h, _RoadContrast) * seam + .055h * (1 - broad.b);
                    if (_Finish > 1.5 && _Finish < 2.5) water = .38h + .62h * water;
                    if (_Finish > 2.5)
                    {
                        // Parked engines leave a few oil-dark patches near
                        // the head of a bay. Stall pitch matches Plaza.Lot.
                        float2 bay = float2((x - 3.45) / 3.2, (z + 15.25) / 16);
                        float2 oil = (frac(bay + .5) - .5) * float2(3.2, 11);
                        half within = step(2., x) * step(x, 24.) * step(-66., z) * step(z, -13.);
                        half spot = 1 - smoothstep(.055, .31, dot(oil, oil) + .13 * fine.a);
                        stain += within * spot * (.09h + .35h * mottling.g);
                    }
                    // Additive glints ignore cast shadows. Preserve moisture
                    // through albedo on the driving surface and glints at edges.
                    sheen = top * water * (1 - _RoadContrast);
                    stain += top * lerp(.20h, .08h, _RoadContrast) * water;
                }
                else
                {
                    // Splashback and runoff along painted masonry and rack
                    // feet. Give labels, shelf prices and the scales a pass.
                    half protectedInk = _Finish > 4.5 ? step(.5h, i.atlasRow) : 0;
                    half dampBase = 1 - smoothstep(.015, .45, i.modelPosition.y);
                    half4 runoff = SAMPLE_TEXTURE2D(_Variation, sampler_Variation, p * float2(.76, .064));
                    stain += (1 - top) * (.14h * dampBase * fine.b +
                        .082h * smoothstep(.56h, .82h, runoff.g) * broad.b);
                    if (_Finish > 4.5)
                    {
                        half floorMask = top * (1 - smoothstep(.006, .03, abs(i.modelPosition.y)));
                        // Water under the two banks of annuals, interrupted
                        // at table ends. The covered aisle stays dry.
                        half bank = step(1.6, z) * step(z, 15.8) *
                            (1 - smoothstep(1.27, 1.63, abs(frac((z - 3.5) / 3.28 + .5) - .5) * 3.28));
                        half edge = smoothstep(1.18, 2.1, x + .57 * fine.a) * (1 - smoothstep(3.5, 4.4, x));
                        sheen = bank * edge * floorMask * smoothstep(.33h, .63h, film);
                        // Off-axis wheel rub from laden carts at the shelving.
                        float track = abs(x + .13 * (broad.a - .5) - .57);
                        half rub = (1 - smoothstep(.014, .065, track)) * step(20., z);
                        stain += floorMask * (.16h * rub * mottling.g + .092h * (1 - broad.b)) + .29h * sheen;
                    }
                    fade *= 1 - protectedInk;
                }
                // Premultiplied response. Damp areas darken up close and
                // catch a cool sliver of the sky at shallow viewing angles.
                half grazing = 1 - saturate(dot(n, normalize(toEye)));
                half glint = grazing * grazing * sheen * fade;
                return half4(half3(.011h,.017h,.023h) * glint, 1 - saturate(stain * fade));
            }
            ENDHLSL
        }
    }
}
