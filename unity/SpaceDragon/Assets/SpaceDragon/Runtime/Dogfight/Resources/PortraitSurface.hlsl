// Shared by the flight deck and The Hum. UV1 is the undeformed surface
// relative to the eyes, in adult-scale millimetres. A blink, a head turn
// or a change of clothes should never move pigment across the face.
#ifndef SPACE_DRAGON_PORTRAIT_SURFACE
#define SPACE_DRAGON_PORTRAIT_SURFACE

TEXTURE2D(_PortraitMap); SAMPLER(sampler_PortraitMap);

struct Portrait
{
    half3 base, normal, poreNormal, strand;
    half hair, oil, occlusion, skin, fibres, beard, glint;
};

float2 comb(float3 q, float id, float beard, out float2 side)
{
    // Two overlapping charts. U cuts across the locks and V follows them.
    // Sweep back over the crown, then follow the temples down to the nape.
    float x = q.x, y = q.y, z = q.z;
    float curve = sin(.053*y+.029*z+id);
    float crown = smoothstep(15,100,y);
    float along = y-z*.63;
    float front = x + 3*curve + 2*sin(.055*x+.04*y);
    float across = z + 3*sin(y*.048+x*.013);
    float sideV = y;
    if (id < 1.5)
    {
        // Swept quiff, clipped sides and short, downward stubble.
        front = x - .47*along + 4*curve - .002*x*y;
        across = .78*y-.26*z+1.8*sin(.046*z);
        sideV = -z;
        along = lerp(along,y*.84,beard);
        front = lerp(front,x+.26*y*sign(x)+1.8*curve,beard);
        across = lerp(across,z-.28*y,beard);
        sideV = lerp(sideV,y,beard);
    }
    else if (id < 2.5)
    {
        // Long hair arcs away from the part, then folds over the shoulder.
        front += 30*smoothstep(-15,104,y)*tanh(.036*(x+11)) - .13*z;
        across -= .35*y + 8*sin(y*.022+.65) + .0028*max(0,y)*max(0,y);
        along = y-z*crown;
    }
    else if (id < 3.5)
    {
        // Short tousled locks.
        front += 4.1*sin(.072*x-.068*along) + .22*y;
        across += 6*curve-.34*y;
    }
    else if (id < 4.5)
    {
        // Gather toward the high tie.
        front += x*.003*y-.17*y;
        across += .57*y+.24*x;
    }
    else
    {
        // Fringes and two low bunches.
        float tail = smoothstep(83,126,abs(x));
        front += lerp(-.4*along,sign(x)*9*sin(.027*y),tail);
        across += .15*y;
        along = lerp(along,y,tail);
    }
    float2 scale = lerp(float2(1./69.,1./135.),float2(1./39.,1./15.),beard);
    side = float2(across,sideV)*scale;
    return float2(front,along)*scale;
}

// Direction of an increasing V at constant U. Reconstruct it from the
// deformed surface so both reflections follow the hairstyle in motion.
half3 fibreDirection(float3 dx, float3 dy, float2 uv)
{
    float2 a = ddx(uv), b = ddy(uv);
    float3 flow = dy*a.x-dx*b.x;
    flow *= rsqrt(max(dot(flow,flow),1e-24));
    return half3(flow * (a.x*b.y < a.y*b.x ? -1 : 1));
}

Portrait portraitMaterial(Surface i, half3 paint, half3 n)
{
    Portrait s = (Portrait)0;
    float3 q = i.rest;
    half adult = 1-step(2.5h,_PortraitId);
    half face = saturate(i.masks.g+i.masks.b);
    float2 xy = float2(abs(q.x),q.y);
    half cheek = exp2(-dot((xy-float2(43,-28))*float2(.035,.05),
                           (xy-float2(43,-28))*float2(.035,.05)));
    half front = smoothstep(-45,-10,q.z);
    half brow = smoothstep(18,33,q.y)*(1-smoothstep(47,69,q.y));
    half nose = (1-smoothstep(7,19,xy.x))*smoothstep(-54,-34,q.y)*(1-smoothstep(0,23,q.y));
    half lip = (1-smoothstep(18,31,xy.x))*(1-smoothstep(5,13,abs(q.y+63)))*front;
    half lid = (1-smoothstep(12,22,abs(xy.x-31)))*(1-smoothstep(6,17,abs(q.y-2)))*front;
    half beard = (1-step(1.5h,_PortraitId))*smoothstep(39,69,-q.y)*smoothstep(-89,-54,q.z)*(1-lip);
    half hair = smoothstep(.16h,.86h,i.masks.g);
    s.hair = hair;
    s.beard = beard;
    s.skin = face*(1-hair);
    s.occlusion = lerp(.29h,1,i.masks.r)*lerp(.69h,1,i.masks.a);

    float2 uvSide;
    float2 uvFront = comb(q,_PortraitId,beard,uvSide);
    float3 dx = ddx(i.world), dy = ddy(i.world);
    // Choose the charts on the continuous head surface. A triangle's
    // geometric normal creates small wedges of crossed hair at the temples.
    float3 skull = float3(q.x, max(0,q.y-30), (q.z+70)*.84);
    half side = smoothstep(.46,.94,abs(skull.x)*rsqrt(max(1,dot(skull,skull))));
    if (_PortraitId>4.5) side *= 1-smoothstep(105,143,xy.x);
    half3 f = fibreDirection(dx,dy,uvFront);
    half3 g = fibreDirection(dx,dy,uvSide);
    if (dot(f,g)<0) g=-g;
    half3 strand = lerp(f,g,side);
    s.strand = SafeNormalize(strand-n*dot(strand,n));
    half a = SAMPLE_TEXTURE2D(_PortraitMap,sampler_PortraitMap,uvFront).a;
    half b = SAMPLE_TEXTURE2D(_PortraitMap,sampler_PortraitMap,uvSide).a;
    half fibres = lerp(a,b,side)-.5h;
    s.fibres = fibres;

    // Keep the skin noise out of painted brows, lips and the eyelids.
    // Repeat in millimetres, with the side of the head in its own plane.
    float2 uv = q.xy + float2(.13,.18)*q.z + _PortraitId*19.38;
    half3 pore = SAMPLE_TEXTURE2D(_PortraitMap,sampler_PortraitMap,uv/36.).rgb;
    half3 temple = SAMPLE_TEXTURE2D(_PortraitMap,sampler_PortraitMap,q.zy/36.).rgb;
    pore = lerp(pore,temple,side)-.5h;
    half variation = SAMPLE_TEXTURE2D(_PortraitMap,sampler_PortraitMap,uv/123.).b-.5h;
    half detail = (1-.93h*max(lip,lid))*(.56h+.44h*adult)*s.skin;
    half3 t = SafeNormalize(i.tangent.xyz);
    half3 bitangent = cross(n,t)*i.tangent.w;
    half2 micro = SAMPLE_TEXTURE2D(_SurfaceNormal,sampler_SurfaceNormal,i.uv).rg*2-1;
    half gloss = SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,i.uv).a;
    s.normal = normalize(n + (t*micro.x+bitangent*micro.y)*lerp(.44h,.68h,hair));
    half3 fine = pore.x*t+pore.y*bitangent;
    s.poreNormal = normalize(s.normal + fine*(.34h*detail) + cross(n,s.strand)*(.37h*fibres*hair));
    s.oil = saturate(.23h+.42h*gloss+front*(.23h*brow+.37h*nose+.105h*cheek)
                    +.17h*lip-.2h*pore.b+.12h*variation);
    s.glint = saturate(.34h+1.7h*fibres);

    half3 skinColour = lerp(paint, dot(paint,half3(.26h,.62h,.12h)).xxx,.064h*s.skin);
    skinColour *= 1 + half3(.046h,-.022h,-.04h)*front*(cheek+.6h*nose)
                      + detail*(pore.b*.205h+variation*half3(.133h,.198h,.225h));
    // An independent colour and value component breaks up the original
    // broad, painted locks. Preserve dark roots in creases.
    half3 hairColour = paint*(1.10h+fibres*1.19h) + half3(.007h,.004h,.002h)*s.glint;
    s.base = lerp(skinColour,hairColour,hair)*_Tint.rgb;
    return s;
}

half3 portraitKey(Portrait s, half3 v, half3 l)
{
    half3 h = SafeNormalize(v+l);
    half nl = dot(s.normal,l);
    half3 scatter = skinDiffuse(nl,s.skin);
    half facing = saturate(dot(s.normal,v));
    half3 colour = s.base*scatter;
    half edge = highlight(1-abs(nl+.025h),5);
    colour += s.skin*s.base*half3(.21h,.043h,.017h)*edge;
    half skinSpec = highlight(dot(s.poreNormal,h),lerp(85,285,s.oil));
    half lobe = highlight(dot(s.normal,h),32);
    colour += s.skin*(.023h*lobe+(.018h+.084h*s.oil)*skinSpec)*saturate(nl*2.6h);

    // Two displaced bands along the comb. The broader, tinted one
    // remains visible either side of the crisp reflected strip.
    half axis = dot(s.strand,h);
    half bend = dot(s.poreNormal,h);
    half primary = axis + (.086h+.094h*s.fibres)*bend;
    half secondary = axis - .19h*bend;
    half narrow = exp2(-primary*primary*70);
    half broad = exp2(-secondary*secondary*18);
    half glints = .17h+1.42h*s.glint;
    half3 silk = half3(.11h,.104h,.099h)*narrow*glints
               + half3(.054h,.035h,.024h)*broad*(.72h+s.fibres*1.9h);
    colour += silk*s.hair*(1-.76h*s.beard)*saturate(nl+.25h)*(.60h+.40h*facing);
    return colour;
}

half3 portraitStory(Surface i, Portrait s, half3 v)
{
    // Story receives its key, window light and practical lights from URP.
    // The flight deck's isolated layer and fake station lights stay local.
    float4 shadowCoord = TransformWorldToShadowCoord(i.world);
    Light main = GetMainLight(shadowCoord);
    half3 ambient = max(0,SampleSH(s.normal));
    half3 light = main.color*(main.distanceAttenuation*main.shadowAttenuation);
    half3 colour = ambient*s.base + portraitKey(s,v,main.direction)*light;
    half3 eyeLight = ambient+light*saturate(dot(s.normal,main.direction));
    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light lamp = GetAdditionalLight(lightIndex,i.world);
            half3 radiance = lamp.color*(lamp.distanceAttenuation*lamp.shadowAttenuation);
            colour += portraitKey(s,v,lamp.direction)*radiance;
            eyeLight += radiance*saturate(dot(s.normal,lamp.direction));
        LIGHT_LOOP_END
    #endif
    return _Kind>2.5h ? s.base*max(.24h,eyeLight) : colour*s.occlusion;
}

half3 portraitDeck(Portrait s, half3 v, float3 p)
{
    half3 l = normalize(_Station.xyz-p);
    half3 rim = normalize(half3(-.66h,.44h,.79h));
    half3 uplight = normalize(half3(.12h,-.71h,-.65h));
    half side = saturate(dot(s.normal,rim));
    half back = saturate(dot(s.normal,uplight));
    half grazing = highlight(dot(s.normal,v),6);
    half3 sky = half3(.19h,.227h,.286h)*(.98h+.30h*s.normal.y);
    half3 colour = s.base*(sky+half3(.099h,.183h,.265h)*back)
        + half3(.99h,.916h,.835h)*portraitKey(s,v,l)
        + half3(.29h,.48h,.74h)*portraitKey(s,v,rim);
    half3 reflection = strips(reflect(-v,s.poreNormal),1-.50h*s.oil);
    colour += s.skin*(reflection*(.014h+grazing*.043h)*s.oil
        + half3(.007h,.011h,.016h)*(.25h+back+grazing)
        + half3(.044h,.065h,.108h)*grazing*side
        + s.base*half3(.18h,.024h,.014h)*side*grazing);
    half shoulder = saturate(s.normal.y*.64h+.46h);
    half3 hairFill = half3(.019h,.013h,.009h)*(.18h+shoulder)
        + half3(.026h,.041h,.069h)*grazing*(side+.2h);
    colour += s.hair*hairFill*(.93h+1.92h*s.fibres);
    // The knitted neck seal shares the skin draw. Give it a restrained
    // reflection of the roof so the folds stay visible.
    colour += (1-s.skin-s.hair)*(.016h*reflection+.006h*shoulder);
    return response(colour*s.occlusion);
}
#endif
