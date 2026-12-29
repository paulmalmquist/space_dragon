Shader "SpaceDragon/Dogfight/Near Orbit Surface"
{
    Properties
    {
        _BaseMap("Global satellite RGB, land alpha", 2D) = "white" {}
        _RegionMap("Detailed regional satellite RGB, land alpha", 2D) = "white" {}
        _RegionUv("Region UV minimum and size", Vector) = (.433333,.2,.2,.2)
        _TerrainMap("Regional elevation and tangent slopes", 2D) = "gray" {}
        _CloudMap("Satellite cloud density and slopes", 2D) = "black" {}
        _CloudDetailMap("Periodic billow height and slopes", 2D) = "gray" {}
        _CloudRepeat("Local cloud repeats", Float) = 128
        _CloudHeight("Cloud layer height in metres", Float) = 140
        _PlanetRadius("Surface radius in metres", Float) = 26000
        _HazeColor("Atmospheric blue gray", Color) = (0.13,0.23,0.32,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NearOrbitGeography.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RegionMap); SAMPLER(sampler_RegionMap);
            TEXTURE2D(_TerrainMap); SAMPLER(sampler_TerrainMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _HazeColor;
                float4 _RegionUv;
                float _CloudRepeat, _CloudHeight, _PlanetRadius;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half3 tangentWS : TEXCOORD3; float3 directionOS : TEXCOORD4; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.directionOS = input.normalOS;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                float3 viewVector = GetWorldSpaceViewDir(input.positionWS);
                half3 view = normalize(viewVector);
                half detailFade = NearOrbitDetailFade(input.uv,length(viewVector));
                half3 tangent = normalize(input.tangentWS - n * dot(n,input.tangentWS));
                half3 bitangent = cross(n,tangent);
                float2 regionalUv=(input.uv-_RegionUv.xy)/_RegionUv.zw;
                half regionWeight=NearOrbitRegionWeight(regionalUv);
                half4 globalColor=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv);
                half4 regionalColor=SAMPLE_TEXTURE2D(_RegionMap,sampler_RegionMap,regionalUv);
                half4 terrain=SAMPLE_TEXTURE2D(_TerrainMap,sampler_TerrainMap,regionalUv);
                half4 satellite=lerp(globalColor,regionalColor,regionWeight);
                half land=satellite.a;
                // The normal field now follows measured macro terrain; remove the
                // repeated cellular fold tile that dominated the former close view.
                half2 slopes=(terrain.gb*2-1)*land*regionWeight;
                half3 reliefNormal = normalize(n - tangent*slopes.x - bitangent*slopes.y);
                Light sun = GetMainLight();
                half ndl = dot(n,sun.direction);
                half daylight = smoothstep(-.12h,.3h,ndl);
                half3 baseColor=lerp(half3(.008h,.025h,.045h),satellite.rgb,land);

                // Project the light ray up to the independent cloud layer. This
                // bounded local tangent approximation needs no
                // global shadow cascade or volumetric loop for distant scenery.
                float3 sunOS = TransformWorldToObjectDir(sun.direction);
                float3 cloudDirection = normalize(input.directionOS + sunOS*(_CloudHeight/_PlanetRadius/max(.25,ndl)));
                float2 cloudUv = NearOrbitWeatherUv(NearOrbitUv(cloudDirection));
                // Preserve local derivatives across atan2's longitude wrap; a
                // 1-to-0 UV jump must not select a blurry mip stripe at the seam.
                float2 shadowDx=ddx(input.uv),shadowDy=ddy(input.uv),cloudTiles=float2(_CloudRepeat,_CloudRepeat*.5);
                NearOrbitWeather weather = NearOrbitSampleWeather(cloudUv,shadowDx,shadowDy,cloudTiles,detailFade);
                half cloudShadow = weather.alpha*daylight;
                UNITY_BRANCH if (_SDOrbitLegacy < .5)
                {
                    // One coarser read of the very same coast picks up the nearby
                    // shore on water and local colour contrast on land. This is a
                    // visual shelf, not bathymetry. Drop it at grazing angles.
                    half facing = saturate(dot(n,view));
                    half localWeight = regionWeight*detailFade*smoothstep(.045h,.22h,facing);
                    half4 neighbourhood = SAMPLE_TEXTURE2D_LOD(_RegionMap,sampler_RegionMap,regionalUv,3.5);
                    half shelf = saturate(neighbourhood.a*1.65h)*localWeight;
                    half3 rock = satellite.rgb + (regionalColor.rgb-neighbourhood.rgb)*(.48h*localWeight*neighbourhood.a);
                    half upland = saturate(terrain.r*3.2h)*regionWeight;
                    rock = max(0,rock)*half3(1.05h,1.19h,1.12h) + half3(.024h,.026h,.021h)*upland;
                    half3 mountain = normalize(n - 1.5h*(tangent*slopes.x+bitangent*slopes.y));
                    half3 earth = rock*(half3(.09h,.12h,.17h)+sun.color*(.07h+.73h*saturate(dot(mountain,sun.direction))));

                    // Filtered patches of wind roughen the reflection, but cannot
                    // move the coastline or produce glints on the land.
                    float2 swellTiles = cloudTiles*11;
                    half3 swell = SAMPLE_TEXTURE2D_GRAD(_CloudDetailMap,sampler_CloudDetailMap,
                        input.uv*swellTiles,shadowDx*swellTiles,shadowDy*swellTiles).rgb;
                    half2 waves = (swell.gb*2-1)*detailFade;
                    half3 waterNormal = normalize(n-.095h*tangent*waves.x-.055h*bitangent*waves.y);
                    half3 ocean = lerp(half3(.008h,.055h,.172h),half3(.014h,.225h,.29h),shelf);
                    ocean *= (.9h+(swell.r-.5h)*.34h*detailFade)*(.09h+sun.color*.7h*saturate(ndl));
                    half3 bisector = SafeNormalize(view+sun.direction);
                    half gloss = saturate(dot(waterNormal,bisector));
                    half grazing = pow(1-facing,3);
                    half spark = pow(gloss,160.0h)*.28h + pow(gloss,20.0h)*.055h;
                    ocean += daylight*(half3(.013h,.047h,.11h)*grazing + sun.color*spark*(1-cloudShadow));

                    half3 ground = lerp(ocean,earth,smoothstep(.08h,.92h,land))*(1-.62h*cloudShadow);
                    half distanceFog = 1-exp2(-length(viewVector)*.00016);
                    half3 air = lerp(half3(.037h,.125h,.31h),_HazeColor.rgb,.25h)*(.12h+.88h*daylight);
                    return half4(lerp(ground,air,max(grazing*.62h,distanceFog*.58h)),1);
                }
                half3 diffuse = half3(.035h,.05h,.065h) + sun.color*(.035h+.62h*saturate(dot(reliefNormal,sun.direction)));
                half3 color = baseColor*diffuse*(1-cloudShadow*.48h);
                half3 halfway = normalize(view+sun.direction);
                half fresnel = .025h+.16h*pow(1-saturate(dot(reliefNormal,view)),5);
                half glint = pow(saturate(dot(reliefNormal,halfway)),110.0h);
                color += sun.color*glint*fresnel*(1-land)*daylight*(1-cloudShadow*.85h);
                // A quiet reflected sky gradient makes water read as a surface,
                // instead of a constant navy cutout behind the photographic coast.
                half oceanView=pow(1-saturate(dot(n,view)),3);
                color += half3(.006h,.018h,.03h)*oceanView*(1-land)*daylight*(1-cloudShadow*.5h);
                half limb = pow(1-saturate(dot(n,view)),4);
                half aerial=1-exp2(-length(viewVector)*.00024);
                color = lerp(color,_HazeColor.rgb*(.15h+daylight*.8h),max(limb*.3h,aerial*.75h));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
