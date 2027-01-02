Shader "OceanCube/Crystal"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "HarborCommon.hlsl"

            float4 frag(Pixel i):SV_Target
            {
                float3 q=abs(i.local)*6;
                float edge=3-max(max(min(q.x,q.y),min(q.x,q.z)),min(q.z,q.y));
                float width=max(fwidth(edge),.004);
                float outer=1-smoothstep(.009,.012+width,edge);
                float bevel=(1-smoothstep(.017,.065,edge))*(.63+.313*sin(dot(i.pos,float3(2.03,1.56,-1.63))));
                float inner=1-smoothstep(.001,.002+width,abs(edge-.051));
                float seam=outer*.954+bevel*.393+inner*.333;
                float3 p=i.pos;
                p.y-=_HarborWaterY;
                float3 sky=palette(float3(.942,1,1),float3(1,.916,.746),float3(.557,.937,1));
                float3 v=GetWorldSpaceNormalizeViewDir(i.pos);
                float fresnel=pow(1-saturate(dot(i.normal,v)),2);
                float under=1-smoothstep(-.04,.006,p.y);
                float h=saturate(-p.y/3);
                float sheen=abs(p.x+p.z*.816-p.y*.43);
                float streak=exp(-abs(sheen-2.44)*12)*.061+exp(-abs(sheen-2.14)*37)*.051;
                float shafts=mist(float2((p.x+.27*p.z-.27*p.y)*4,seconds*.167));
                float3 glass=lerp(sky,pool(h)+sky*(1-h)*shafts*.217,under);
                float alpha=.023+fresnel*.166+streak+.107*under+.099*h;
                float waterEdge=exp(-abs(p.y)*62);
                float2 dustPos=float2(p.x+.548*p.z,p.y-.094*seconds)*float2(8.4,6.7);
                float seed=hash21(floor(dustPos));
                float motes=(1-smoothstep(.013,.124,length(frac(dustPos)-.5)))*step(.75,seed);
                float sparkle=motes*under*(.206+.631*night)*(.56+.44*sin(21*seed+seconds*1.8));
                float weight=saturate(seam+waterEdge*.88+sparkle);
                return float4(lerp(glass,sky,weight),saturate(alpha+weight));
            }
            ENDHLSL
        }
    }
}
