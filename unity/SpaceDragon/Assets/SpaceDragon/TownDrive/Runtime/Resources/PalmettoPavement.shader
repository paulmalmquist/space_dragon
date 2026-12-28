Shader "Hidden/SpaceDragon/PalmettoPavement"
{
    Properties { _Aggregate("Stone, weather and water",2D)="gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-70" "RenderType"="Transparent" }
        Pass
        {
            Blend DstColor Zero, Zero One
            ZTest LEqual
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Finish
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Aggregate); SAMPLER(sampler_Aggregate);
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 road : TEXCOORD1;
            };
            Varyings Vert(float4 pos : POSITION, float4 road : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.road = road;
                return o;
            }
            half4 Finish(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float2 st = i.road.xy;
                float lateral = st.x;
                float edge = i.road.z-abs(lateral);
                float lane = abs(frac((lateral+i.road.z)/i.road.w) - .5) * i.road.w;
                half4 stone = SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*.73);
                half4 mottling = SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*float2(.047,.083));
                half4 tar = SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,st*float2(.18,.044));
                half fade = 1-smoothstep(27,125,distance(_WorldSpaceCameraPos,i.world));
                // Paired tyre paths wander together as the asphalt takes a set.
                half path = abs(lane-.80 + .23*(tar.a-.5));
                half rubber = (1-smoothstep(.023,.34,path)) * (.04+.21*mottling.g);
                half grit = (stone.r-.52)*.24 + (stone.g-.5)*.12;
                half channel = (1-smoothstep(.18,.9,edge))*(.16+.22*tar.b);
                half tarLine = 1-smoothstep(.015,.048,abs(lane-1.42+.22*(tar.g-.5)));
                half seam = tarLine * smoothstep(.45,.61,mottling.a) * .42;
                half repair = smoothstep(.48,.63,tar.b) * smoothstep(.47,.82,mottling.g);
                // Irregular chipped paint at the stripe scale, never cut the guide lines.
                half marking = max(1-smoothstep(.036,.16,abs(lane-i.road.w*.5)),1-smoothstep(.035,.12,abs(edge-.38)));
                half chips = smoothstep(.58,.76,stone.r+.22*(tar.b-.5))*marking;
                half wear = rubber+channel+seam+grit+.18*repair+.42*chips;
                half3 response = (1-clamp(wear,-.155,.69))*lerp(half3(1,1,1),half3(1.066,1.014,.93),tar.g);
                return half4(lerp(half3(1,1,1),response,fade),1);
            }
            ENDHLSL
        }
    }
}
