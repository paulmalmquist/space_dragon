Shader "SpaceDragon/Dogfight/Spacecraft Wing"
{
    Properties
    {
        _BaseMap("Original wing surface detail",2D)="white"{}
        _NormalMap("Original RGB tangent normal",2D)="bump"{}
        _MaskMap("Original occlusion and roughness",2D)="white"{}
        _EmissionMap("Original restrained emissive detail",2D)="black"{}
        _PlateColor("Metal alloy",Color)=(.26,.30,.34,1)
        _Metallic("Metallic",Range(0,1))=.88
        _Smoothness("Smoothness",Range(0,1))=.65
        _NormalStrength("Normal strength",Range(0,2))=.65
        _Mecha("Mecha armor panels (SD-155)",Range(0,1))=0
        _KeepHue("Keep the original color under the alloy",Range(0,1))=0
        _PanelSize("Panel size in metres",Float)=.42
        [HDR] _SeamColor("Vent glow",Color)=(1.6,.30,.07,1)
        _SeamHeat("Engine heat for the vents",Range(0,1))=.3
        [HideInInspector] _Cull("Cull",Float)=0
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode"="UniversalForward"}
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MaskMap);SAMPLER(sampler_MaskMap);
            TEXTURE2D(_EmissionMap);SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST,_NormalMap_ST,_MaskMap_ST,_EmissionMap_ST;
                half4 _PlateColor;
                half _Metallic,_Smoothness,_NormalStrength,_Cull;
                half _Mecha,_KeepHue,_PanelSize,_SeamHeat;
                half4 _SeamColor;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;float3 panelPosition:TEXCOORD4;half3 panelAxes:TEXCOORD5;};
            // Armor panels in the model's own space, in metres, so they stay put as the dragon flies.
            float PanelHash(float2 cell){return frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453);}
            void PanelSeam(float2 q,out float seam,out float id)
            {
                q.x+=floor(q.y)*.5;
                float2 f=abs(frac(q)-.5);
                float edge=max(f.x,f.y);
                float blur=max(fwidth(edge),.0001);
                seam=smoothstep(.465-blur,.465+blur,edge);
                id=PanelHash(floor(q));
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;VertexNormalInputs normals=GetVertexNormalInputs(input.normalOS,input.tangentOS);
                output.positionWS=TransformObjectToWorld(input.positionOS.xyz);output.positionCS=TransformWorldToHClip(output.positionWS);
                output.normalWS=normals.normalWS;output.tangentWS=half4(normals.tangentWS,input.tangentOS.w*GetOddNegativeScale());output.uv=input.uv;
                float3 scale=float3(length(UNITY_MATRIX_M._m00_m10_m20),length(UNITY_MATRIX_M._m01_m11_m21),length(UNITY_MATRIX_M._m02_m12_m22));
                output.panelPosition=input.positionOS.xyz*scale;output.panelAxes=abs(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(input.uv,_BaseMap)).rgb;
                half3 normalTS=SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,TRANSFORM_TEX(input.uv,_NormalMap)).rgb*2-1;
                // glTF normals are RGB, not Unity's AG/DXT5nm encoding.
                normalTS.xy*=_NormalStrength;normalTS=normalize(normalTS);
                half4 mask=SAMPLE_TEXTURE2D(_MaskMap,sampler_MaskMap,TRANSFORM_TEX(input.uv,_MaskMap));
                half faceSign=IS_FRONT_VFACE(face,1.0h,-1.0h);
                half3 n=normalize(input.normalWS)*faceSign,t=normalize(input.tangentWS.xyz);
                half3 b=cross(n,t)*input.tangentWS.w;
                half3 normal=normalize(t*normalTS.x+b*normalTS.y+n*normalTS.z);
                half luminance=dot(original,half3(.2126h,.7152h,.0722h));
                // Retain authored wear/veins as embossed alloy relief, remove the
                // broad brown membrane tint and use restrained directional sheen.
                half detail=saturate(luminance*2.4h);
                half brush=sin(input.uv.y*640)*.025h*saturate(1-length(fwidth(input.uv))*600);
                SurfaceData surface=(SurfaceData)0;
                half3 alloy=_PlateColor.rgb*lerp(.62h,1.22h,detail);
                surface.albedo=lerp(alloy,lerp(original,alloy,.4h),_KeepHue);
                surface.metallic=_Metallic;surface.smoothness=clamp(_Smoothness+(1-mask.g)*.12h+brush,.25h,.82h);
                surface.normalTS=normalTS;surface.occlusion=lerp(.65h,1.0h,mask.r);surface.alpha=1;
                surface.emission=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,TRANSFORM_TEX(input.uv,_EmissionMap)).rgb*.15h;
                if(_Mecha>.001h)
                {
                    float3 p=input.panelPosition/max(_PanelSize,.05h);
                    half3 w=input.panelAxes/max(input.panelAxes.x+input.panelAxes.y+input.panelAxes.z,.0001h);
                    float seamX,idX,seamY,idY,seamZ,idZ;
                    PanelSeam(p.zy,seamX,idX);PanelSeam(p.xz,seamY,idY);PanelSeam(p.xy,seamZ,idZ);
                    half seam=(half)(w.x*seamX+w.y*seamY+w.z*seamZ)*_Mecha;
                    half id=(half)(w.x>=w.y&&w.x>=w.z?idX:w.y>=w.z?idY:idZ);
                    // Dark recessed seams, a slight shade change from plate to plate, and a few glowing vents.
                    surface.albedo*=lerp(1.0h,.32h,seam)*(1+(id-.5h)*.16h*_Mecha);
                    surface.smoothness=saturate(surface.smoothness-seam*.25h);
                    surface.occlusion*=lerp(1.0h,.7h,seam);
                    surface.emission+=_SeamColor.rgb*seam*step(.9h,id)*lerp(.25h,1.0h,_SeamHeat);
                }
                InputData lighting=(InputData)0;
                lighting.positionWS=input.positionWS;lighting.normalWS=normal;lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);lighting.bakedGI=SampleSH(normal);
                lighting.vertexLighting=VertexLighting(input.positionWS,normal);
                lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);lighting.shadowMask=half4(1,1,1,1);
                return UniversalFragmentPBR(lighting,surface);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
