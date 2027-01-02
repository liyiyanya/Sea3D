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
            struct SkyPixel
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 birdA : TEXCOORD1;
                float4 birdB : TEXCOORD2;
                float4 birdC : TEXCOORD3;
                float3 sail : TEXCOORD4;
                float3 streak : TEXCOORD5;
            };

            // 每只海鸟沿稍有错位的椭圆盘旋。把轨迹、远近和振翅相位留在顶点阶段计算。
            float4 orbit(float j,float aspect)
            {
                float t=seconds*.32-j*.44;
                float size=(.017-.0025*j)*(1+.18*sin(t));
                float x=.853+.079*cos(t)+.009*sin(2*t+j);
                float y=lerp(.76,.838-.166*dusk,smoothstep(.76,1.4,aspect));
                y+=.033*sin(t)+.01*sin(seconds*.84+j*2)-.012*j;
                return float4(x,y,size,.12+.17*sin(seconds*5.8+j*2.4));
            }

            SkyPixel skyVert(Input i)
            {
                SkyPixel o;
                o.position=float4(i.vertex.xy*2,UNITY_RAW_FAR_CLIP_VALUE,1);
                o.position.y *= _ProjectionParams.x;
                o.uv=i.vertex.xy+.5;
                float aspect=_ScreenParams.x/_ScreenParams.y;
                o.birdA=orbit(0,aspect);
                o.birdB=orbit(1,aspect);
                o.birdC=orbit(2,aspect);
                // 黄昏的帆船从山岬外驶过，首尾在远雾中淡去。
                float trip=frac(.35+seconds/43);
                o.sail=float3(.765+.24*trip,.344+.001*sin(seconds*2),
                    smoothstep(0,.12,trip)*(1-smoothstep(.85,1,trip))*dusk);
                float shower=seconds/23+.73;
                float phase=frac(shower)*16;
                float h=hash21(float2(floor(shower),.737));
                o.streak=float3(.97-.105*phase,.904-.06*h-.104*phase,
                    night*smoothstep(0,.12,phase)*(1-smoothstep(.42,1,phase)));
                return o;
            }

            float gull(float2 uv,float2 ratio,float4 bird)
            {
                float2 q=(uv-bird.xy)*ratio/bird.z;
                float x=abs(q.x);
                float arc=4*x*(1-x)*.17+x*bird.w;
                float width=.083-.063*saturate(x);
                float aa=.65/(_ScreenParams.y*bird.z);
                return 1-smoothstep(width-aa,width+aa,max(abs(q.y-arc),x-1));
            }

            float distantSail(float2 p,float ripple)
            {
                // 水线以下倒映的帆影由海面波纹切开。
                bool reflected=p.y<0;
                if(reflected) p=float2(p.x+.49*(ripple-.5),-p.y*1.34);
                float deck=max(abs(p.y-.065)-.06,abs(p.x)-.407-.99*p.y);
                float mast=max(abs(p.x+.046)-.012,abs(p.y-.59)-.51);
                float mainSail=max(max(-p.x,p.x+.52*p.y-.55),.22-p.y);
                float jib=max(max(p.x+.095,-p.x+.46*p.y-.454),.20-p.y);
                float aa=.72/(_ScreenParams.y*.044);
                float mask=1-smoothstep(-aa,aa,min(min(mast,deck),min(mainSail,jib)));
                return mask*(reflected ? .53*smoothstep(.17,.77,ripple) : 1);
            }

            float4 frag(SkyPixel i):SV_Target
            {
                float2 uv=i.uv;
                float2 ratio=float2(_ScreenParams.x/_ScreenParams.y,1);
                float2 p=(uv-float2(.847,.761-.203*dusk))*ratio;
                float3 top=palette(float3(.396,.731,.828),float3(.466,.414,.674),float3(.027,.062,.169));
                float3 horizon=palette(float3(.984,.977,.876),float3(1,.758,.492),float3(.241,.405,.611));
                float3 col=lerp(horizon,top,smoothstep(.39,1.09,uv.y));
                float d=length(p);
                float cloud=mist(uv*float2(4,14)+float2(seconds*.005,0));
                cloud+=.35*mist(uv*float2(13,43)+float2(seconds*.006,0));
                col+=smoothstep(.63,1.16,cloud)*float3(.12,.109,.088)*(1-night*.72);
                float3 glow=palette(float3(.283,.19,.101),float3(.745,.311,.092),float3(.273,.56,.717));
                col+=glow*(.42*exp(-d*4)+.52*exp(-d*14));
                if(night>0 && uv.y>.49){
                    // 星位独立于日月高度，撤销时只改变亮度。
                    float2 starUv=uv*ratio*39;
                    float id=hash21(floor(starUv));
                    float2 offset=frac(float2(829,367)*id)*.68+.16;
                    float intensity=smoothstep(.836,1,id)*night*smoothstep(.49,.72,uv.y);
                    float rad=max(.062,44/_ScreenParams.y);
                    col+=intensity*(.48+.18*sin(seconds*1.62+id*719))*
                        (1-smoothstep(0,rad,length(frac(starUv)-offset)));
                    if(i.streak.z>0){
                        float2 tail=(uv-i.streak.xy)*ratio;
                        float2 dir=normalize(float2(.105,.104)*ratio);
                        float along=dot(tail,dir);
                        float across=abs(dot(tail,float2(-dir.y,dir.x)));
                        float traceMask=1-smoothstep(0,.002,max(across,-along));
                        col+=float3(.48,.69,.85)*traceMask*(1-smoothstep(0,.085,along))*i.streak.z;
                    }
                }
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
                if(i.sail.z>0 && abs(uv.y-.344)<.06){
                    float boat=distantSail((uv-i.sail.xy)*ratio/.044,ripples);
                    col=lerp(col,float3(.258,.209,.363),.79*boat*i.sail.z);
                }
                if(night<1 && uv.x>.69 && uv.y>.56){
                    float flock=max(gull(uv,ratio,i.birdA),max(gull(uv,ratio,i.birdB),gull(uv,ratio,i.birdC)));
                    col=lerp(col,float3(.147,.324,.42),.73*(1-night)*flock);
                }
                float vignette=length((uv-.5)*float2(1,.8));
                return float4(col*(1-.126*smoothstep(.27,.717,vignette)),1);
            }
            ENDHLSL
        }
    }
}
