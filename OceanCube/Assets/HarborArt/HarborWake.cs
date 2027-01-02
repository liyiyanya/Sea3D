using UnityEngine;

// 保留约半秒的水平航迹。路径弯曲时旧浪留在原地，不跟着船头旋转。
public sealed class HarborWake
{
    static readonly int Hull=Shader.PropertyToID("_WakeHull");
    static readonly int Track=Shader.PropertyToID("_WakeTrack");
    const float Interval=.12f;
    readonly Vector4[] points=new Vector4[5];
    bool ready;
    float elapsed, energy, arrival=1;
    Vector2 previous;

    public void Clear()
    {
        ready=false;
        Shader.SetGlobalVector(Hull,Vector4.zero);
    }

    public void Update(Vector3 position,float bearing,bool sailing,float dt)
    {
        Vector2 p=new Vector2(position.x,position.z);
        float distance=(p-previous).magnitude;
        if(!ready || (!sailing && distance>.2f) || dt>.5f){
            ready=true;
            previous=p;
            elapsed=energy=distance=0;
            arrival=1;
            for(int i=0;i<points.Length;i++) points[i]=new Vector4(p.x,p.y,0,0);
        }

        float speed=sailing && dt>0 ? distance/dt : 0;
        energy=Mathf.MoveTowards(energy,Mathf.Clamp01(speed*.32f),dt*(speed>.1f?9:2));
        if(speed>.35f) arrival=0;
        else arrival=Mathf.Min(1,arrival+dt*1.35f);

        elapsed+=dt;
        while(elapsed>=Interval){
            elapsed-=Interval;
            for(int i=points.Length-1;i>0;i--) points[i]=points[i-1];
            Vector2 sample=Vector2.Lerp(p,previous,elapsed/dt);
            points[0]=new Vector4(sample.x,sample.y,0,0);
        }
        previous=p;
        float a=bearing*Mathf.Deg2Rad;
        Shader.SetGlobalVector(Hull,new Vector4(Mathf.Cos(a),-Mathf.Sin(a),energy,arrival));
        if(energy>0){
            for(int i=0;i<points.Length;i++) points[i].z=elapsed+i*Interval;
            Shader.SetGlobalVectorArray(Track,points);
        }
    }
}
