Shader "SpaceDragon/Dogfight/Cabin Portrait"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        _SurfaceNormal("Tangent normal", 2D) = "bump" {}
        _SurfaceData("Metal and finish", 2D) = "black" {}
        _Detail("Surface grain", 2D) = "gray" {}
        _Tint("Dye", Vector) = (1,1,1,1)
        _Story("Use room and outdoor lights", Float) = 0
        _PortraitId("Family member", Float) = 0
        _PortraitMap("Follicles and comb", 2D) = "gray" {}
        _Kind("Face / cloth / plates / eye / cabin", Float) = 0
        _Station("Lamp centre", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _Tint, _Station;
                float _Kind, _PortraitId, _Story;
            CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
            TEXTURE2D(_SurfaceNormal);  SAMPLER(sampler_SurfaceNormal);
            TEXTURE2D(_SurfaceData);    SAMPLER(sampler_SurfaceData);
            TEXTURE2D(_Detail);         SAMPLER(sampler_Detail);


            struct Vertex
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                half4 visibility : COLOR;
                float3 rest : TEXCOORD1;
            };
            struct Surface
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 masks : COLOR;
                float3 rest : TEXCOORD4;
            };
            Surface Vert(Vertex v)
            {
                Surface o;
                o.world = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz, false), v.tangent.w);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.masks = v.visibility;
                o.rest = v.rest;
                return o;
            }

            // Compress just the shoulder of the luminance curve. Preserve
            // detail on the lit cheek and broad, bright porcelain reflections.
            half3 response(half3 value)
            {
                half3 high = max(value - .58h, 0);
                return min(value,.58h) + high / (1 + 2.38h*high);
            }
            half3 skinDiffuse(half cosine, half skin)
            {
                half3 bleed = half3(.38h,.19h,.12h)*skin;
                return saturate((cosine+bleed)/(1+bleed));
            }
            half highlight(half cosine, half power)
            {
                return exp2((saturate(cosine)-1)*power);
            }
            // Broad overhead light boxes, dark glazing below the sill.
            // The widths increase with roughness. The reflected rectangles
            // stretch around the edges of the curved armour and shell.
            half3 strips(half3 r, half rough)
            {
                half crown = abs(r.x);
                half span = .094h+rough*.39h;
                half key = 1-smoothstep(.01h,.075h+span,abs(crown-.48h));
                half edge = 1-smoothstep(.006h,.064h+span,abs(r.y-.24h));
                return half3(.89h,.85h,.79h)*key*saturate(r.y*2.5h)
                     + half3(.42h,.71h,1)*edge*crown + .07h*saturate(r.y+.4h);
            }

            half3 roomLight(Surface i, float3 p, half3 n, half3 v, half3 paint)
            {
                // All the hard surfaces share the same trim sheet. Use
                // dimensions in room space for grain, stitches and fasteners.
                float2 uv = float2(frac(i.uv.x*13),i.uv.y);
                half strip = floor(i.uv.x*13);
                if (strip>10.5h) return paint * 1.45h;
                half leather = 1-step(.4h,abs(strip-9));
                float2 m = p.xz+float2(.68,1.21)*p.y;
                half3 grit = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,m*2.25).rgb-.5h;
                half3 polish = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,m*float2(.34,8)).rgb-.5h;
                half3 cloud = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,m*.081).rgb-.5h;
                float edge = min(.5-abs(uv.x-.5),.5-abs(uv.y-.5));
                float welt = 1-smoothstep(.002,.004+fwidth(edge),abs(edge-.125));
                half metal = saturate(1-leather-step(strip,1.5h));
                half3 albedo = paint*half3(.92h,.92h,.86h);
                albedo *= 1+grit.b*.32h+polish.b*.2h+cloud.b*.32h;
                albedo += leather*welt*.023h;
                half burnish = (1-smoothstep(.05h,.09h,edge))*metal;
                albedo += burnish*.045h;
                n = normalize(n + grit*lerp(.034h,.17h,leather) + .038h*polish*metal);
                half3 r = reflect(-v,n);
                half soffit = saturate((p.y+.14)*1.28);
                half side = saturate(1.64-abs(p.x));
                half3 overhead = normalize(float3(-p.x,2.85-p.y,.38*sin(p.z*3)));
                half above = saturate(dot(n,overhead));
                half interval = .5h+.5h*cos(3.14h*(p.z-.25h));
                half3 fill = half3(.154h,.20h,.27h)+half3(.745h,.715h,.695h)*above*(.67h+.54h*interval)
                    + half3(.065h,.135h,.22h)*saturate(n.z*.5h+.5h);
                half3 reflection = strips(r,.68h+leather*.27h) * (.018h+metal*.051h+burnish*.14h)
                    * (1+polish.b*.45h);
                half floorShade = saturate(.9+side*.15-.61*saturate(abs(p.x)-.45)*(1-soffit));
                half floorGlance = highlight(abs(dot(v,n)),5);
                half3 colour = (albedo*fill + reflection*(.46h+floorGlance))*floorShade;
                // Screen wash and the pool of light at the Core.
                float3 core = p-float3(1.1,1.14,1.8);
                colour += (albedo+.024h)*half3(.025h,.42h,.57h)*saturate(.94-dot(core,core));
                return response(colour);
            }

            #include "PortraitSurface.hlsl"

            half4 Frag(Surface i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 n = normalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 p = i.world + float3(0,128,0);
                if (_Kind > 3.5) return half4(roomLight(i,p,n,v,albedo),1);

                if ((_Kind < .5h && _PortraitId > .5h) || (_Story > .5h && _Kind > 2.5h))
                {
                    Portrait surface = portraitMaterial(i,albedo,n);
                    half3 result = 0;
                    if (_Story>.5h)
                        result = portraitStory(i,surface,v);
                    else
                        result = portraitDeck(surface,v,p);
                    return half4(result,1);
                }

                half skin = i.masks.b;
                half hair = i.masks.g;
                half cavity = i.masks.a;
                half ao = i.masks.r;
                half cloth = 1-step(.4h,abs(_Kind-1));
                half plate = 1-step(.4h,abs(_Kind-2));
                half eye = step(2.5h,_Kind);
                half suit = plate+cloth;
                half3 grain = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,i.uv * lerp(26,8,suit)).rgb-.5h;
                half3 marks = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,i.uv * 2.7).rgb-.5h;
                half2 micro = SAMPLE_TEXTURE2D(_SurfaceNormal,sampler_SurfaceNormal,i.uv).rg*2-1;
                half4 finish = SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,i.uv);
                half3 t = SafeNormalize(i.tangent.xyz);
                half3 b = cross(n,t)*i.tangent.w;
                half2 detail = micro*(.38h+.32h*cloth+.08h*plate) + grain.xy*(.037h+.038h*skin+.081h*suit);
                n = normalize(n+(detail.x*t+detail.y*b)*(1-eye));

                // Station lights stay above the controls when the head turns.
                // The far windows make a narrow cool edge. Local task lighting
                // fills the underside of the chin and the working fingers.
                half3 l = normalize(_Station.xyz-p);
                half3 rim = normalize(half3(-.66h,.44h,.79h));
                half3 uplight = normalize(half3(.12h,-.71h,-.65h));
                half3 h = SafeNormalize(l+v);
                half facing = saturate(dot(n,v));
                half grazing = highlight(facing,7);
                half nl = dot(n,l);
                half side = saturate(dot(n,rim));
                half back = saturate(dot(uplight,n));
                half3 wrap = skinDiffuse(nl,skin);
                half3 substrate = albedo * _Tint.rgb;
                half grey = dot(substrate,half3(.25h,.64h,.11h));
                substrate = lerp(substrate,grey.xxx,.24h*plate+.18h*cloth+.075h*skin);
                substrate *= 1+grain.b*(.095h+.062h*skin)+marks.r*(.069h+.048h*plate);
                half3 irradiance = half3(.19h,.227h,.286h) * (.98h+.30h*n.y)
                    + half3(.99h,.916h,.835h)*wrap + half3(.29h,.48h,.74h)*side
                    + half3(.099h,.183h,.265h)*back;
                half occ = lerp(.27h,1,ao)*lerp(.67h,1,cavity);
                half3 diffuse = substrate*irradiance*occ;
                // A warm penumbra at the terminator, restrained oily sheen,
                // and a little transmission through the ears.
                half warm = highlight(1-abs(nl+.035h),6)*skin;
                diffuse += substrate*half3(.18h,.031h,.013h)*warm*occ;
                diffuse += skin*substrate*half3(.16h,.026h,.014h)*side*grazing*occ;

                half gloss = saturate(finish.a+grain.g*.12h+marks.r*.08h) * (1-.58h*suit);
                half spec = highlight(dot(n,h),lerp(38,138,gloss));
                half3 reflection = strips(reflect(-v,n),1-.47h*gloss);
                half3 sheen = lerp(half3(1,.89h,.79h),substrate,finish.r*.57h);
                half3 light = (.009h+.020h*skin+.006h*plate)*spec*sheen;
                light += reflection*(.008h+plate*.004h+grazing*(.028h+plate*.009h))*sheen;
                light += half3(.24h,.49h,.88h)*grazing*side*(.103h+.046h*suit);
                // Anisotropic highlights over the curved locks, following
                // comb direction with independent fine strand breakup.
                half3 strand = SafeNormalize(half3(.16h,1,.17h)-n*dot(n,half3(.16h,1,.17h)));
                half strandDot = dot(strand,h)+.16h+.065h*marks.g;
                half band = exp2(-strandDot*strandDot*34)*saturate(nl);
                half fibres = SAMPLE_TEXTURE2D(_Detail,sampler_Detail,i.uv*float2(36,3)).g;
                half3 hairLight = half3(.048h,.035h,.025h)*band*(.29h+fibres)
                    + half3(.062h,.088h,.14h)*side*grazing*(.36h+.91h*fibres);
                light = lerp(light,hairLight,hair);
                diffuse *= 1+hair*(fibres-.5h)*.46h;
                // The black flight suit and gloves receive the same broad
                // bounced light as the other operators, even on the shadow side.
                half shoulder = saturate(n.y*.64h+.46h);
                half desk = saturate(1.16h-abs((half)p.y-.93h)*3);
                half3 bounce = half3(.018h,.033h,.048h)*desk*(.32h+.68h*shoulder);
                bounce += half3(.011h,.014h,.021h)*(.34h+shoulder);
                half3 colour = diffuse+(light+bounce*suit)*occ;
                colour += hair*(half3(.023h,.019h,.017h)*(.25h+shoulder)
                    + half3(.017h,.028h,.045h)*grazing)*occ;
                colour += skin*half3(.008h,.013h,.021h)*(.25h+back+grazing)*occ;
                if (eye>.5h)
                    colour = albedo * (.55h+.48h*saturate(nl)) + .032h*highlight(dot(n,h),290);
                return half4(response(colour),1);
            }
            ENDHLSL
        }
    }
}
