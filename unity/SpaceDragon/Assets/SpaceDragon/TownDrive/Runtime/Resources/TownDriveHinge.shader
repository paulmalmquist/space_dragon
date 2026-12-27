// The exported van is one mesh per paint, even across the door seams.
// Split only during boarding. Both halves sample the same immutable mesh.
Shader "Hidden/SpaceDragon/TownDriveHinge"
{
    Properties
    {
        _BaseColor("Paint", Color) = (1,1,1,1)
        _Moving("Moving leaf", Float) = 0
        _CarX("Car X", Vector) = (1,0,0,0)
        _CarY("Car Y", Vector) = (0,1,0,0)
        _CarZ("Car Z", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _CarX, _CarY, _CarZ;
                float _Moving;
            CBUFFER_END
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Output { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 car : TEXCOORD1; float3 world : TEXCOORD2; };
            Output vert(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normalWS = TransformObjectToWorldNormal(v.normal);
                o.car = float3(dot(v.vertex,_CarX), dot(v.vertex,_CarY), dot(v.vertex,_CarZ));
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                float3 p = i.car;
                bool panel = p.x < -.805 && p.z > .095 && p.z < 1.34 && p.y > .335 && p.y < 1.125;
                bool mirror = p.x < -.92 && p.z > .88 && p.z < 1.25 && p.y >= 1.125 && p.y < 1.31;
                if ((panel || mirror) != (_Moving > .5)) discard;
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                half3 n = normalize(i.normalWS);
                if (dot(n,v) < 0) n = -n;
                Light sun = GetMainLight();
                half3 lit = max(SampleSH(n), half3(.12,.12,.12)) + .72 * sun.color * saturate(dot(n,sun.direction));
                half spec = pow(saturate(dot(n,normalize(sun.direction+v))),32);
                return half4(_BaseColor.rgb * lit + .28 * sun.color * spec, 1);
            }
            ENDHLSL
        }
    }
}
