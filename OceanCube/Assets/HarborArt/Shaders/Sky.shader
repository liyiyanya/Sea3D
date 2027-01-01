Shader "OceanCube/Sky"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex skyVert
            #pragma fragment frag
            #include "HarborCommon.hlsl"
            Pixel skyVert(Input i)
            {
                Pixel o=vert(i);
                o.position=float4(i.vertex.xy*2,UNITY_RAW_FAR_CLIP_VALUE,1);
                o.position.y *= _ProjectionParams.x;
                o.uv=i.vertex.xy+.5;
                return o;
            }
            float4 frag(Pixel i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=(uv-float2(.847,.761-.203*dusk))*float2(_ScreenParams.x/_ScreenParams.y,1);
                float3 top=palette(float3(.396,.731,.828),float3(.466,.414,.674),float3(.027,.062,.169));
                float3 horizon=palette(float3(.984,.977,.876),float3(1,.758,.492),float3(.241,.405,.611));
                float3 col=lerp(horizon,top,smoothstep(.39,1.09,uv.y));
                float d=length(p);
                float cloud=mist(uv*float2(4,14)+float2(seconds*.005,0));
                cloud+=.35*mist(uv*float2(13,43)+float2(seconds*.006,0));
                col+=smoothstep(.63,1.16,cloud)*float3(.12,.109,.088)*(1-night*.72);
                float3 glow=palette(float3(.283,.19,.101),float3(.745,.311,.092),float3(.273,.56,.717));
                col+=glow*(.42*exp(-d*4)+.52*exp(-d*14));
                float2 starUv=p*86;
                float id=hash21(floor(starUv));
                float intensity=smoothstep(.963,1,id)*night*smoothstep(.47,.7,uv.y);
                col+=intensity*(.6+.4*sin(seconds*2+id*719))*(1-smoothstep(0,.131,length(frac(starUv)-.5)));
                float radius=.046+.012*dusk;
                col=lerp(col,palette(float3(1,.996,.86),float3(1,.937,.719),float3(.886,1,1)),1-smoothstep(radius-.002,radius,d));
                float2 land=float2(uv.x,uv.y);
                for(int k=0;k<3;k++) {
                    float2 q=float2(land.x*7.6+k*1.3,k+.91);
                    float h=mist(q)*.153+mist(q*3.67)*.052+mist(q*19)*.009;
                    float silhouette=1-smoothstep(0,.004,land.y-(.428+h-k*.046));
                    float3 ink=palette(float3(.416,.668,.704),float3(.372,.291,.469),float3(.058,.119,.266));
                    float fade=(.17+.212*k)*smoothstep(.319,.557,land.y);
                    col=lerp(col,ink,silhouette*fade);
                }
                float sea=smoothstep(0,.007,.371-uv.y);
                float3 surf=palette(float3(.529,.792,.823),float3(.326,.357,.535),float3(.034,.094,.221));
                float ripples=mist(uv*float2(29,434)+float2(.23,.37)*seconds);
                float3 coast=lerp(horizon,surf,saturate(.187+(.37-uv.y)*2.6));
                coast+=glow*exp(-abs(p.x)*9)*smoothstep(.352,.9,ripples)*.52;
                coast+=(ripples-.5)*.058;
                col=lerp(col,coast,sea);
                for(int j=0;j<3;j++) {
                    float2 g=(p+float2(.042-j*.048,-.136+j*.023+.009*sin(j*3+seconds)))*(41+j*11);
                    float wing=abs(g.y-.225*sqrt(abs(g.x))+.169*g.x*g.x);
                    col=lerp(col,float3(.147,.324,.42),.72*(1-night)*(1-smoothstep(.018,.106,wing+g.x*g.x*.076)));
                }
                float vignette=length((uv-.5)*float2(1,.8));
                return float4(col*(1-.126*smoothstep(.27,.717,vignette)),1);
            }
            ENDHLSL
        }
    }
}
