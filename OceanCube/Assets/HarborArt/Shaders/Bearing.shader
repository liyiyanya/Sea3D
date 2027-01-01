Shader "OceanCube/Bearing"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "HarborCommon.hlsl"

            float4 frag(Pixel i):SV_Target
            {
                float v=abs(2*i.uv.y-1);
                float u=frac(i.uv.x*8-seconds*.89+v*.17);
                float edge=smoothstep(.49,.91,v);
                float dash=1-smoothstep(.59,.72,u);
                float3 paint=lerp(guideColor(),float3(1,1,.96),.41);
                return float4(lerp(paint,float3(.027,.27,.33),edge),dash*(1-.49*edge));
            }
            ENDHLSL
        }
    }
}
