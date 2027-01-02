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
                float3 source=TransformObjectToWorld(float3(0,0,0));
                // 仅扩大塔灯的投影面。其余窗灯和栈桥灯仍用原尺寸。
                bool tower=distance(source,float3(-1.78,2.347,2.08))<.06;
                if(tower){
                    i.vertex.xy*=3.35;
                    i.uv=(i.uv-.5)*3.35+.5;
                }
                Pixel o=vert(i);
                o.color=float4(source,tower?1:0);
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
                float glow=halo*(.15+.71*dusk+1.07*night);
                if(i.color.a>.5 && night+dusk>.01) {
                    // 将旋转的灯轴投影到正交相机平面，光束在玻璃边缘衰减。
                    float a=seconds*.85;
                    float3 axis=normalize(float3(cos(a),-.15,sin(a)));
                    float3 ray=GetWorldSpaceNormalizeViewDir(i.pos);
                    float3 projected=axis-ray*dot(ray,axis);
                    float3 delta=i.pos-i.color.xyz;
                    float len2=dot(projected,projected);
                    float along=dot(projected,delta)/max(len2,.02);
                    float radius=.067+.108*max(0,along);
                    float spread=length(delta-along*projected)/radius;
                    float3 edge=harborMargins(i.color.xyz+axis*along);
                    float inside=smoothstep(0,.42,min(edge.x,min(edge.y,edge.z)));
                    float cone=(1-smoothstep(.2,1.25,spread))*smoothstep(.11,.34,along);
                    cone*=inside*smoothstep(.03,.32,len2)*(1-smoothstep(.34,4.6,along));
                    float pulse=pow(saturate(dot(ray,axis)),16);
                    glow+=cone*(.205*dusk+.41*night)+halo*pulse*(.45*dusk+.86*night);
                }
                return float4(float3(1,.64,.245),glow);
            }
            ENDHLSL
        }
    }
}
