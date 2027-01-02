Shader "OceanCube/Depth"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-40" }
        Pass
        {
            ZWrite Off Cull Front Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "HarborCommon.hlsl"

            float4 frag(Pixel i):SV_Target
            {
                float3 p=i.pos;
                p.y-=_HarborWaterY;
                float depth=saturate(-p.y*.323);
                float wave=sin(p.y*3+seconds*.32)*.059;
                float3 sea=pool(depth);
                float lace=sunLace(p.xz*.91+float2(0,p.y));
                float3 q=abs(i.local)*6;
                float lower=saturate((-p.y-1.65)*.73);
                float shafts=mist(float2((p.x-.38*p.y+.29*p.z+wave)*3,seconds*.15));
                sea+=float3(.24,.88,1)*((1-depth)*.21*shafts+.225*lower*lace)*(1-night*.39);
                sea*=1-.19*pow(saturate(abs(p.z)*.332),4)*lower;
                float horizon=1-smoothstep(-.012,.012,p.y);
                float3 air=palette(float3(.89,1,1),float3(.943,.771,.628),float3(.438,.673,.915));
                float edge=max(max(min(q.x,q.y),min(q.x,q.z)),min(q.y,q.z));
                float waterEdge=smoothstep(2.977,2.999,edge);
                return float4(lerp(lerp(air,sea,horizon),air,waterEdge*.43),lerp(.081+.412*waterEdge,.974,horizon));
            }
            ENDHLSL
        }
    }
}
