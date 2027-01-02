using UnityEngine;

// 只为美术场景补足登船、上岸与放鲸的连续动作。航次快照仍由 Voyage 保存。
public sealed partial class HarborLook
{
    readonly HarborWake wake=new HarborWake();
    public Transform Traveller { get; private set; }
    bool restoring=true, hadPassenger, wasFree, atLight, pickingUp;
    float boardTime, landTime, releaseTime;
    static readonly Vector3 FrontSeat=new Vector3(.365f,.22f,0);
    static readonly Vector3 Steps=new Vector3(-1.78f,.54f,1.51f);
    static readonly Vector3 Quay=new Vector3(-1.48f,0,.56f);

    // 原版终点在灯塔背后。美术版从桥心绕到台阶前，预览和实航用同一条曲线。
    public static Vector3 ToLight(float u)
    {
        Vector3 a=SeaView.Port("BRIDGE");
        float v=1-u;
        return v*v*a+2*v*u*new Vector3(-.38f,0,Quay.z)+u*u*Quay;
    }

    public void RestoreMotion()
    {
        restoring=true;
        wake.Clear();
    }

    void Rescue(SeaView scene,Turn state,bool home,bool free,bool sailing)
    {
        if(!Traveller){
            Traveller=scene.resident.Find("Traveller");
            Traveller.SetParent(scene.transform,true);
            Traveller.gameObject.name="HarborPassenger";
        }
        bool arrived=state.outcome=="won" && !sailing;
        float dt=Time.deltaTime;
        if(restoring){
            pickingUp=false;
            boardTime=landTime=releaseTime=2;
            restoring=false;
        } else {
            if(state.passenger && !hadPassenger) pickingUp=true;
            if(arrived && !atLight) landTime=0;
            if(free && !wasFree) releaseTime=0;
        }

        if(pickingUp && !sailing){pickingUp=false; boardTime=0;}
        hadPassenger=state.passenger;
        atLight=arrived;
        wasFree=free;

        Vector3 deck=launch.TransformPoint(FrontSeat);
        var deckFacing=launch.rotation*Quaternion.Euler(0,36,0);
        Vector3 waiting=scene.resident.position+Vector3.up*.009f;
        float t=Time.time;
        Vector3 pos;
        Quaternion facing;
        if(arrived || home){
            // 船头到第一级，接着走上其余台阶。低潮的落差也从真实甲板高度计算。
            landTime=Mathf.Min(2,landTime+dt);
            float hop=Mathf.Clamp01(landTime/.34f);
            float walk=Mathf.Clamp01((landTime-.34f)/.59f);
            var stair=Vector3.Lerp(new Vector3(Steps.x,.16f,.975f),Steps,walk);
            stair.y+=.036f*Mathf.Abs(Mathf.Sin(walk*5*Mathf.PI));
            pos=Vector3.Lerp(deck,stair,hop)+Vector3.up*(.68f*hop*(1-hop));
            facing=Quaternion.Euler(0,Mathf.Lerp(-12,205,Mathf.SmoothStep(0,1,(landTime-.81f)/.32f)),0);
        } else if(!state.passenger || pickingUp){
            pos=waiting;
            facing=Quaternion.Euler(0,216+7*Mathf.Sin(t*1.55f),4*Mathf.Sin(2.7f*t));
        } else {
            // 快速连续出航时优先让旅客坐稳，避免在两条航段间拖行。
            boardTime=sailing ? 2 : Mathf.Min(2,boardTime+dt);
            float u=Mathf.Clamp01(boardTime/.38f);
            pos=Vector3.Lerp(waiting,deck,u)+Vector3.up*(.81f*u*(1-u));
            facing=Quaternion.Slerp(Quaternion.Euler(0,216,0),deckFacing,u);
        }
        Traveller.SetPositionAndRotation(pos,facing);

        // 开闸后，白鲸从水下穿到方块前侧，沿弧线探头换气再回落。
        // 坐标以显示水面为基准，预览和静态水位切换不会触发解救动画。
        releaseTime=Mathf.Min(2,releaseTime+dt);
        float rise=free ? Mathf.SmoothStep(0,1,(releaseTime-.19f)/.98f) : 0;
        float crest=Mathf.Sin(Mathf.PI*rise);
        var below=new Vector3(-.75f,-1.04f,-1.58f);
        var above=home ? new Vector3(.96f,.06f,-2.18f) : new Vector3(-1.27f,.068f,-1.79f);
        Vector3 whale=Vector3.Lerp(below,above,rise);
        whale.y+=WaterY+.42f*crest+.048f*Mathf.Sin(t*1.53f);
        whale.x+=.115f*Mathf.Sin(t*.72f);
        Shader.SetGlobalVector("_WhaleRipple",new Vector4(whale.x,whale.z,rise,crest));
        beluga.SetPositionAndRotation(whale,Quaternion.Euler(0,6*Mathf.Cos(t*.77f)-27*crest,
            -5+3*Mathf.Sin(t*1.3f)-19*Mathf.Sin(rise*2*Mathf.PI)));
    }
}
