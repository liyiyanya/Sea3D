using System;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using OceanCube.Gameplay;

// 使用编辑器只读网格，不开启 FBX 的运行时 Read/Write。
public static class HarborBridgeCheck
{
    static void Require(bool ok, string message)
    {
        if(!ok) throw new InvalidOperationException("A03 "+message);
    }

    static void Read(Transform part,out Vector3[] points,out int[] triangles)
    {
        var mesh=part.GetComponent<MeshFilter>().sharedMesh;
        using(var snapshot=MeshUtility.AcquireReadOnlyMeshData(mesh)){
            var data=snapshot[0];
            Require(data.subMeshCount==1 && part.lossyScale==Vector3.one,part.name+" 的网格或比例已改变");
            using(var vertices=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp))
            using(var indices=new NativeArray<int>(data.GetSubMesh(0).indexCount,Allocator.Temp)){
                data.GetVertices(vertices);
                data.GetIndices(indices,0);
                points=vertices.ToArray();
                triangles=indices.ToArray();
            }
        }
    }

    static void ClipEdge(Vector3 a,Vector3 b,ref float bottom,ref float top)
    {
        const float width=HarborBridge.HalfWidth;
        if(Mathf.Abs(a.x)<=width){
            bottom=Mathf.Min(bottom,a.y);
            top=Mathf.Max(top,a.y);
        }
        for(int side=-1;side<=1;side+=2){
            float x=side*width;
            if((a.x-x)*(b.x-x)>=0) continue;
            float y=Mathf.Lerp(a.y,b.y,(x-a.x)/(b.x-a.x));
            bottom=Mathf.Min(bottom,y);
            top=Mathf.Max(top,y);
        }
    }

    public static void Verify(HarborLook look)
    {
        Read(look.launch,out var boat,out _);
        float low=0,high=0,beam=0;
        float rest=look.launch.parent.position.y + HarborBridge.RestOffset;
        // 覆盖两个摇摆轴的极限以及平稳姿态。船头沿 +Z 时本地 Z 是横向。
        for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++){
            var rot=Quaternion.Euler(i*HarborBridge.Roll,0,j*HarborBridge.Pitch);
            foreach(var p in boat){
                Vector3 q=rot*p;
                low=Mathf.Min(low,rest+q.y-HarborBridge.Bob);
                high=Mathf.Max(high,rest+q.y+HarborBridge.Bob);
                beam=Mathf.Max(beam,Mathf.Abs(q.z));
            }
        }
        Debug.Log($"A03_SHIP draft={-low:F4} air={high:F4} halfWidth={beam:F4}");
        Require(-low<=HarborBridge.Draft && high<=HarborBridge.AirDraft && beam<=HarborBridge.HalfWidth,"船体超出标定范围");

        Read(look.bridge,out var stones,out var faces);
        float lintel=float.PositiveInfinity;
        // 扫描三角形落在通道里的顶点及穿过两侧采样线的边，不能只量拱顶。
        for(int k=0;k<faces.Length;k++){
            Vector3 a=stones[faces[k]], b=stones[faces[k%3==2?k-2:k+1]];
            Require(a.x*b.x>0,"石拱跨过中线，不可直接分开");
            if(Mathf.Abs(a.x)<=HarborBridge.HalfWidth) lintel=Mathf.Min(lintel,a.y);
            float x=Mathf.Sign(a.x)*HarborBridge.HalfWidth;
            if((a.x-x)*(b.x-x)<0)
                lintel=Mathf.Min(lintel,Mathf.Lerp(a.y,b.y,(x-a.x)/(b.x-a.x)));
        }
        Debug.Log($"A03_ARCH underside={lintel:F4} sample={HarborBridge.Top:F2}");
        Require(!float.IsInfinity(lintel) && lintel>=HarborBridge.Top,"采样顶线穿过石拱");
        var moved=new Vector3[stones.Length];
        for(int angle=-90;angle<=90;angle++){
            HarborBridge.Motion(angle,out float split,out float drop,out float twist);
            Quaternion rotation=Quaternion.AngleAxis(twist,Vector3.forward);
            for(int i=0;i<stones.Length;i++){
                Vector3 p=stones[i];
                moved[i]=rotation*(p+Vector3.right*(Mathf.Sign(p.x)*split))-Vector3.up*drop;
            }
            for(int k=0;k<faces.Length;k+=3){
                var a=moved[faces[k]];
                var b=moved[faces[k+1]];
                var c=moved[faces[k+2]];
                var min=Vector3.Min(a,Vector3.Min(b,c));
                var max=Vector3.Max(a,Vector3.Max(b,c));
                if(min.x>HarborBridge.HalfWidth || max.x<-HarborBridge.HalfWidth ||
                    min.y>HarborBridge.AirDraft || max.y<-HarborBridge.Draft) continue;
                float bottom=float.PositiveInfinity,top=float.NegativeInfinity;
                ClipEdge(a,b,ref bottom,ref top);
                ClipEdge(b,c,ref bottom,ref top);
                ClipEdge(c,a,ref bottom,ref top);
                if(bottom<=HarborBridge.AirDraft && top>=-HarborBridge.Draft)
                    throw new InvalidOperationException("A03 断桥扫过船身 "+angle);
            }
        }

        var voyage=new Voyage(Resources.Load<TextAsset>("level01").text);
        int samples=0;
        foreach(var route in voyage.edges){
            var reading=HarborBridge.Sample(route);
            if(!reading.HasValue) continue;
            samples++;
            Require(reading.Value.CanPass,"正常水位");
            Require(HarborBridge.Sample(route,HarborBridge.Top-.50f).Value.Blockage==PassageBlockage.InsufficientHeadroom,"桥下过低");
            Require(HarborBridge.Sample(route,HarborBridge.Bottom+.10f).Value.Blockage==PassageBlockage.InsufficientDepth,"搁浅");
            var from=SeaView.Port(route.from);
            var to=SeaView.Port(route.to);
            for(int i=0;i<=100;i++){
                var p=HarborBridge.Approach(from,to,i*.01f);
                Require(p.z<.21f || Mathf.Abs(p.x)<.001f,"未对准桥心");
            }
        }
        Require(samples==2 && voyage.Current.left==5 && !voyage.CanUndo,"测量范围或回合改变");
        Debug.Log("A03_OK mesh, 181 angles, two samples and water limits");
    }
}
