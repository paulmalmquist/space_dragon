#ifndef SPACE_DRAGON_NEAR_ORBIT_GEOGRAPHY
#define SPACE_DRAGON_NEAR_ORBIT_GEOGRAPHY
float _SDOrbitLegacy;
TEXTURE2D(_CloudMap); SAMPLER(sampler_CloudMap);
TEXTURE2D(_CloudDetailMap); SAMPLER(sampler_CloudDetailMap);
float2 NearOrbitUv(float3 direction)
{
    direction = normalize(direction);
    return float2(frac(atan2(direction.z,direction.x)/6.28318530718),acos(clamp(direction.y,-1.0,1.0))/3.14159265359);
}
float2 NearOrbitWeatherUv(float2 geographyUv)
{
    // Compose the Atlantic weather front over the visible Mediterranean cap.
    // The historic cloud reference was almost clear there. This is an artistic
    // 19.8-degree longitude rotation, shared by clouds and their surface shadows.
    return float2(frac(geographyUv.x-.055),geographyUv.y);
}
half NearOrbitDetailFade(float2 uv,float distanceMetres)
{
    // Fade tile detail before it shimmers at the horizon and at the polar UV
    // singularity. Macro geography is sampled spherically and remains seamless.
    return (1-smoothstep(3500.0,14000.0,distanceMetres))
        *smoothstep(.015,.055,uv.y)*(1-smoothstep(.945,.985,uv.y));
}
half NearOrbitCloudDensity(half broad,half fine,half detailFade)
{
    // Real sheared satellite weather fronts supply structure. Fine noise erodes
    // only their edges; it must not turn the atlas back into repeated blobs.
    half density=saturate(broad+(fine-.5h)*detailFade*.11h);
    return smoothstep(.055h,.73h,density)*.92h;
}

// The cloud deck and its projected shadow must use the same holes and wisps.
// Shear the existing periodic billow field at a smaller scale. Integer turns
// keep both sheets seamless where the weather atlas wraps in longitude.
float2 NearOrbitWispUv(float2 p)
{
    return float2(5*p.x-2*p.y,4*p.x+10*p.y);
}
struct NearOrbitWeather
{
    half broad, billow, alpha;
    half2 slopes;
};
NearOrbitWeather NearOrbitSampleWeather(float2 uv, float2 dx, float2 dy, float2 tiles, half fade)
{
    half3 weather = SAMPLE_TEXTURE2D_GRAD(_CloudMap,sampler_CloudMap,uv,dx,dy).rgb;
    half3 billow = SAMPLE_TEXTURE2D_GRAD(_CloudDetailMap,sampler_CloudDetailMap,uv*tiles,dx*tiles,dy*tiles).rgb;
    NearOrbitWeather result;
    result.broad = weather.r;
    result.billow = billow.r;
    result.slopes = (weather.gb*2-1)+(billow.gb*2-1)*.22h*fade;
    result.alpha = NearOrbitCloudDensity(weather.r,billow.r,fade);
    UNITY_BRANCH if (_SDOrbitLegacy < .5)
    {
        half3 wisp = SAMPLE_TEXTURE2D_GRAD(_CloudDetailMap,sampler_CloudDetailMap,
            NearOrbitWispUv(uv*tiles),NearOrbitWispUv(dx*tiles),NearOrbitWispUv(dy*tiles)).rgb;
        half curls = (billow.r-.5h)*.42h + (wisp.r-.5h)*.74h;
        // No freestanding noise on clear sky. Break up the front while keeping
        // a translucent fringe and opaque, sculpted cloud banks.
        half density = weather.r + curls*fade*smoothstep(.015h,.24h,weather.r);
        result.alpha = smoothstep(.04h,.62h,density)*.96h;
        result.billow = saturate(.5h+curls*1.8h);
        half2 slope = wisp.gb*2-1;
        result.slopes += half2(.5h*slope.x+.4h*slope.y, slope.y-.2h*slope.x)*.38h*fade;
    }
    return result;
}
half NearOrbitRegionWeight(float2 uv)
{
    // Regional crop is a high-resolution view of the same globe. Feather to its
    // lower-resolution parent without seams when a camera looks past the cap.
    float2 edge=min(uv,1-uv);
    return smoothstep(0.0,.045,min(edge.x,edge.y));
}
#endif
