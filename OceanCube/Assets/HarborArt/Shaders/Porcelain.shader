Shader "OceanCube/Porcelain"
{
    Properties {
        _Beluga("Whale", Float) = 0
        _BridgeSplit("Drawbridge", Float) = 0
        _Island("Island foundations", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex bend
            #pragma fragment frag
            #include "HarborCommon.hlsl"
            float _Beluga, _BridgeSplit, _Island;
            Pixel bend(Input i)
            {
                // 两侧石拱在原模型中已经分开，沿各自的局部 X 轴整体平移。
                i.vertex.x += sign(i.vertex.x)*_BridgeSplit;
                if(_Beluga>.5) {
                    float x=i.vertex.x;
                    i.vertex.y+=.113*smoothstep(.03,.93,x)*sin(3.3*seconds-x*2.7);
                }
                // 仅延伸岸岛零水线以下的基岩，退潮时不让岛屿悬空。
                i.vertex.y+=_Island*min(0.0,_HarborWaterY)*smoothstep(0,.4,-i.vertex.y);
                return vert(i);
            }
            float4 frag(Pixel i):SV_Target
            {
                float3 p=i.pos, n=normalize(i.normal);
                clip(harborMargins(p)+.001);
                float3 v=GetWorldSpaceNormalizeViewDir(p);
                float3 sun=normalize(float3(-.58-.36*dusk,1-.69*dusk,-.44+.69*dusk));
                float3 raw=i.color.rgb;
                float roof=step(.17,i.color.a)*step(i.color.a,.73);
                raw=lerp(raw,raw.g*float3(1.69,.71,.466),dusk*roof);
                float3 ambient=palette(float3(.61,.724,.79),float3(.58,.46,.47),float3(.194,.32,.506));
                float3 key=palette(float3(.555,.474,.38),float3(.764,.515,.209),float3(.324,.425,.506));
                float light=saturate(dot(n,sun)*.84+.16);
                float3 shaded=raw*(ambient*(.883+.132*n.y)+key*light);
                float rim=pow(saturate(1-dot(n,v)),3);
                float3 glint=palette(float3(1,.94,.78),float3(1,.62,.34),float3(.26,.69,1));
                shaded+=glint*(.29*pow(saturate(dot(n,normalize(sun+v))),38)+.154*rim);
                float above=p.y-_HarborWaterY;
                float y=saturate(-above*2);
                float exposed=_Island*smoothstep(0,.08,-p.y)*smoothstep(0,.08,above);
                shaded*=lerp(float3(1,1,1),float3(.54,.72,.68),exposed);
                float halo=length(p-float3(-1.78,2.355,2.08));
                float warm=exp(-halo*2.4)+.67*exp(-2.53*length(p-float3(2.43,.77+_HarborWaterY,-1.5)));
                // 落日后，台阶和甲板上的旅客由门灯与船灯补光。
                warm+=.85*exp(-3.08*length(p-float3(-1.78,.83,1.62)));
                warm+=.69*exp(-3.4*length(p-(_HarborBoat.xyz+float3(0,.47,0))));
                shaded+=float3(.99,.526,.12)*warm*(dusk*.61+night);
                if(i.color.a<.17) shaded=palette(float3(1,.79,.34),float3(1,.834,.417),float3(1,.96,.663));
                float depth=saturate(-above*.334);
                float3 waterLight=(raw*(.45+.43*saturate(n.y))+.23*rim)*float3(.63,1.04,1.14);
                waterLight+=sunLace(p.xz+p.xy*.68+float2(0,p.y))*(.433-.25*_Beluga)*float3(.51,1,1);
                waterLight*=1-.48*night+.29*_Beluga;
                float3 wet=lerp(waterLight,pool(depth),(.196+.6*depth)*(1-.69*_Beluga));
                shaded+=_Beluga*.211*night*raw;
                float3 c=lerp(shaded,wet,y);
                float guide=step(1.5,_HarborTarget.w)*(1-smoothstep(.35,.98,length(p.xz-_HarborTarget.xz)));
                float ring=exp(-19*abs(length(float2(p.x,p.y-.205))-.80))*smoothstep(.02,.24,p.y);
                c+=guide*ring*guideColor()*(.42+.16*sin(seconds*3));
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
