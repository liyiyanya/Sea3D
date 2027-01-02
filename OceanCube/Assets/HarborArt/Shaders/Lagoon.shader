Shader "OceanCube/Lagoon"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "HarborCommon.hlsl"

            // 船艏方向、浪强、靠岸波纹进度。每个航迹点记录世界 XZ 和波龄。
            float4 _WakeHull, _WakeTrack[5], _WhaleRipple;

            float wakeFoam(float2 uv, float2 hull, float n)
            {
                float age=_WakeHull.w;
                float ring=abs(length(hull*float2(.78,1))-.32-age*.84-.063*n);
                float arrival=(1-smoothstep(.009,.046,ring))*age*(1-age)*2.4;
                if(_WakeHull.z<=0) return arrival;

                // 找到水面片元最近的实际航段。浪峰向两侧传播，逐渐破碎。
                float3 from=float3(_HarborBoat.xz,0);
                float nearest=100, time=0;
                [unroll] for(int j=0;j<5;j++){
                    float3 to=_WakeTrack[j].xyz;
                    float3 leg=to-from;
                    float along=saturate(dot(uv-from.xy,leg.xy)/max(dot(leg.xy,leg.xy),.00001));
                    float3 foot=from+along*leg;
                    float2 offset=uv-foot.xy;
                    float d2=dot(offset,offset);
                    if(d2<nearest){ nearest=d2; time=foot.z; }
                    from=to;
                }
                float width=.215+1.13*time+.083*(n-.5);
                float side=sqrt(nearest);
                float crest=1-smoothstep(.012,.069,abs(side-width));
                float lace=1-smoothstep(.007,.036,abs(side-.74*width));
                float churn=(1-smoothstep(.015,.17,side))*smoothstep(.42,.69,n);
                float strength=_WakeHull.z*smoothstep(-.28,.17,-hull.x)*(1-smoothstep(.22,.48,time));
                return arrival+strength*((crest+.51*lace)*(.42+.57*n)+churn);
            }

            float4 frag(Pixel i):SV_Target
            {
                float3 p=i.pos;
                // 水面保持世界水平。六个面与水平面的交线可围成四边形或六边形。
                float3 margins=harborMargins(p);
                clip(margins);
                // 将墙面法向距离换算成沿水面的距离，斜转时浪边宽度保持不变。
                float3 up=mul((float3x3)_HarborInverse,float3(0,1,0));
                float3 dist=margins*rsqrt(max(1.0-up*up,1e-6));
                float span=min(dist.x,min(dist.y,dist.z));
                float2 uv=p.xz;
                float t=seconds*.61;
                float2 d=uv-_HarborBoat.xz;
                float2 shift=uv+float2(sin(uv.y*4+t),cos(uv.x*2.61-t))*.19;
                float2 q=shift*float2(3.3,9.3);
                float n=mist(q+float2(t,-t*.72))*.657+mist(q*2.34-t*.91)*.343;
                float glimmer=smoothstep(.627,.87,n);
                float energy=sunLace(uv*.816);
                float3 lit=palette(float3(.185,.893,.866),float3(.422,.667,.738),float3(.087,.529,.627));
                float3 ink=pool(.65);
                float3 c=lerp(ink,lit,saturate(.433+.393*n+.061*p.z));
                float3 gold=palette(float3(.71,1,1),float3(1,.63,.22),float3(.353,.793,1));
                float shine=abs(p.x+.44*p.z-1.33+.18*(n-.5));
                float stripe=exp(-shine*1.81);
                c+=gold*(.12*energy+.148*glimmer+.21*stripe*glimmer);
                c+=palette(float3(.031,.021,0),float3(.917,.338,.092),float3(.191,.466,.79))*stripe*(.196+.76*n);
                float shadow=.32*exp(-2.36*length((uv-float2(2.47,-1.064))*float2(1,.66)));
                shadow+=.43*exp(-1.53*length(uv-float2(-1.78,2.08)));
                shadow+=.317*exp(-length(uv-float2(2.32,2.24))*1.05);
                float2 bow=_WakeHull.xy;
                if(dot(bow,bow)<.5) bow=float2(1,0);
                float2 hull=float2(dot(d,bow),dot(d,float2(-bow.y,bow.x)));
                float boat=length(hull*float2(.69,1.44));
                shadow+=.48*exp(-boat*boat*4.6);
                c*=1-saturate(shadow);
                float rim=abs(boat-.485-.076*sin(atan2(d.y,d.x)*4+t)-.04*n);
                float arcs=(1-smoothstep(.006,.036,rim))*smoothstep(.26,.652,n);
                float foam=1-smoothstep(.005,.049+n*.022,span);
                foam+=.661*(1-smoothstep(.011,.041,abs(span-n*.206)))*smoothstep(.325,.648,n);
                float wakes=arcs+foam+smoothstep(.765,.851,n)*1.76;
                c=lerp(c,gold*1.13,saturate(wakes)*.823);
                c+=float3(1,.59,.197)*(night+dusk*.71)*exp(-abs(p.x+1.78)*5)*exp(-abs(p.z-2.08)*.743)*(.37+glimmer);
                if(_WakeHull.z>0 || (_WakeHull.w>0 && _WakeHull.w<1)){
                    float3 froth=palette(float3(.84,1,.95),float3(1,.90,.70),float3(.48,.94,1));
                    c=lerp(c,froth,saturate(wakeFoam(uv,hull,n)));
                }
                if(_WhaleRipple.z>.05){
                    float2 relative=(uv-_WhaleRipple.xy)*float2(.61,1);
                    float radius=length(relative)+n*.068;
                    float age=frac(seconds*.89);
                    float wave=1-smoothstep(.012,.049,abs(radius-.41-age*.39));
                    float splash=1-smoothstep(.014,.072,abs(radius-.32-.12*_WhaleRipple.w));
                    float pattern=wave*(1-age)*.68+splash*(.29+_WhaleRipple.w);
                    c=lerp(c,float3(.72,.99,1),saturate(pattern*_WhaleRipple.z*(.41+n)));
                }
                // 水面光圈定位目标，颜色与航线和测深卡一致。
                if (_HarborTarget.w>.5) {
                    float range=length(uv-_HarborTarget.xz);
                    float phase=frac(seconds*.77);
                    float guide=1-smoothstep(.011,.035,abs(range-.36));
                    float ripple=(1-smoothstep(.004,.034,abs(range-.34-.42*phase)))*(1-phase);
                    float center=1-smoothstep(.05,.10,range);
                    c*=1-.32*exp(-range*range*7);
                    c=lerp(c,guideColor()*1.16,saturate(center+guide+ripple));
                }
                return float4(c,.813+.139*foam);
            }
            ENDHLSL
        }
    }
}
