using System;
using System.Collections.Generic;
using UnityEngine;

// 美术试玩场景的航图扩展。沿用 Voyage 的预览、历史、胜负和存档，基础关卡仍为七条航段。
public static class HarborCompass
{
    public static readonly string[] Directions={"R","UR","U","UL","L","DL","D","DR"};
    static readonly Quaternion[] rotations=Orientations();

    public static string Sector(Vector2 delta)
    {
        if(delta.sqrMagnitude<.0001f) return null;
        int index=Mathf.RoundToInt(Mathf.Atan2(delta.y,delta.x)*4/Mathf.PI);
        return Directions[(index+8)%8];
    }

    public static Quaternion Rotation(int pose) => rotations[pose];

    public static Quaternion Turn(string d)
    {
        int x=d.Contains("R")?1:d.Contains("L")?-1:0;
        int y=d.Contains("U")?1:d.Contains("D")?-1:0;
        // 正向绕棱所在的轴转 90 度，斜向绕体对角线转 120 度。反向手势是逆变换。
        return x*y==0 ? Quaternion.AngleAxis(90,new Vector3(y,0,-x))
                      : Quaternion.AngleAxis(120,new Vector3(y,-x,-x));
    }

    static int Index(List<Quaternion> poses,Quaternion rotation) =>
        poses.FindIndex(q=>Mathf.Abs(Quaternion.Dot(q,rotation))>.99999f);

    static Quaternion[] Orientations()
    {
        // 前四项保持 G01 的 Z 轴编号。只存离散朝向，浮点插值不参与寻路。
        var poses=new List<Quaternion>();
        for(int i=0;i<4;i++) poses.Add(Quaternion.AngleAxis(-90*i,Vector3.forward));
        for(int i=0;i<poses.Count;i++)
            foreach(string dir in Directions){
                var q=Quaternion.Normalize(Turn(dir)*poses[i]);
                if(Index(poses,q)<0) poses.Add(q);
            }
        if(poses.Count!=24) throw new InvalidOperationException("立方体朝向表异常");
        return poses.ToArray();
    }

    static int After(int pose,string dir)
    {
        var next=Turn(dir)*Rotation(pose);
        int result=Array.FindIndex(rotations,q=>Mathf.Abs(Quaternion.Dot(q,next))>.99999f);
        if(result<0) throw new InvalidOperationException("方块无法对齐");
        return result;
    }

    public static void Extend(Voyage voyage)
    {
        var map=new List<Route>(voyage.edges);
        int Add(string from,int pose,string move,string to)
        {
            int next=After(pose,move);
            if(map.Exists(e=>e.from==from && e.pose==pose && e.move==move))
                throw new InvalidOperationException("航道重复 "+from+pose+move);
            if(to=="BRIDGE" && next!=0) throw new InvalidOperationException("进桥时未复位");
            string action=to=="STATION"?"board":to=="LIGHT"?"dock":
                from=="GATE" && to=="BRIDGE"?"release":"none";
            string cue=to=="STATION"?"居民会在车站自动登船。":
                to=="LIGHT"?"灯塔就在前方，可以送居民上岸了。":
                to=="BRIDGE"?"水道已经对准桥洞。":
                to=="GATE"?"前方是水闸。到达后观察下一条航线。":"前方是鲸湾，留意水下的白鲸。";
            map.Add(new Route{from=from,pose=pose,move=move,to=to,nextPose=next,@event=action,cue=cue});
            return next;
        }

        // 三条新接人路线。反向翻转可直达断桥，绕行鲸湾和水闸可同时救鲸。
        void Rescue(string outDir,string bay,string gate,string back,string release=null)
        {
            int station=Add("PORT",0,outDir,"STATION");
            Add("STATION",station,back,"BRIDGE");
            int inlet=Add("STATION",station,bay,"BAY");
            int lockPose=Add("BAY",inlet,gate,"GATE");
            Add("GATE",lockPose,release??back,"BRIDGE");
        }
        Rescue("U","U","U","D","U");
        Rescue("UR","R","L","DL");
        Rescue("DR","R","L","UL");

        // 开局先去看鲸或绕水闸。两次翻转后可接到人，仍能在五步内返航。
        void Detour(string first,string via,string a,string b)
        {
            int pose=Add("PORT",0,first,via);
            foreach(string dir in new[]{a,b}){
                int station=Add(via,pose,dir,"STATION");
                if(map.Exists(e=>e.from=="STATION" && e.pose==station && e.to=="BRIDGE")) continue;
                string back=Array.Find(Directions,d=>After(station,d)==0);
                if(back==null) throw new InvalidOperationException("缺少返桥航线");
                Add("STATION",station,back,"BRIDGE");
            }
        }
        Detour("L","BAY","D","DR");
        Detour("D","BAY","UR","UL");
        Detour("UL","BAY","R","UL");
        Detour("DL","GATE","U","DL");
        foreach(string d in new[]{"U","UL","DL"}) Add("BRIDGE",0,d,"LIGHT");
        foreach(string d in new[]{"UR","DR","D"}) Add("BRIDGE",0,d,"STATION");
        voyage.edges=map.ToArray();
    }
}
