Shader "OceanCube/Lantern"
{

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Blend SrcAlpha One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex lightVert
            #pragma fragment frag
            #include "HarborCommon.hlsl"

            Pixel lightVert(Input i)
            {
                Pixel o=vert(i);
                // 光晕位于灯罩前，避免灯罩从中间截断光斑。
                o.position=TransformWorldToHClip(o.pos+GetWorldSpaceNormalizeViewDir(o.pos)*.49);
                return o;
            }
            float4 frag(Pixel i):SV_Target
            {
                float2 d=(i.uv-.5)*2;
                float r=length(d);
                float spoke=exp(-abs(d.y)*42)*exp(-abs(d.x)*5);
                float halo=saturate(exp(-4*r)+spoke*.46-r*.023);
                return float4(float3(1,.57,.136),halo*(.15+.71*dusk+1.07*night));
            }
            ENDHLSL
        }
    }
}
