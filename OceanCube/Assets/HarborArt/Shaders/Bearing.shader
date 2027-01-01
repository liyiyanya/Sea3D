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
                float f=frac(i.uv.x*8-seconds*.75);
                float tip=smoothstep(.867,.942,i.uv.x);
                float dash=1-smoothstep(.593,.691,f);
                return float4(lerp(float3(1,.984,.767),float3(1,.68,.118),tip),max(tip,dash));
            }
            ENDHLSL
        }
    }
}
