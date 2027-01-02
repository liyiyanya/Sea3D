using UnityEngine;

public partial class OceanGame : MonoBehaviour
{
    public SeaView view;
    Voyage voyage;
    Route choice;
    bool approachingBridge;
    Vector3 ship, from;
    float yaw=23, zoom=1, angle, travel;
    bool home, saved;
    Font font;
    const string WhaleKey="OceanCube.L01.Whale";
#if UNITY_EDITOR
    public Voyage TrialVoyage => voyage;
    public bool CanChangeTrial => voyage != null && !home && travel == 0 && choice == null
        && voyage.Current.outcome == "playing" && (!look || (!tideMenu && GestureIdle));
#endif
    static string NameOf(string node)
    {
        switch(node){
            case "PORT": return "码头";
            case "STATION": return "车站";
            case "BAY": return "鲸湾";
            case "GATE": return "水闸";
            case "LIGHT": return "灯塔";
            default: return "断桥";
        }
    }

    void Start()
    {
        voyage=new Voyage(Resources.Load<TextAsset>("level01").text);
        saved=PlayerPrefs.GetInt(WhaleKey)==1;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Noto Sans SC","Droid Sans Fallback","Arial"},24);
        look = GetComponent<HarborLook>();
        if(look) HarborCompass.Extend(voyage);
        Restore();
    }

    void Restore()
    {
        choice=null;
        travel=0;
        approachingBridge=false;
        ship=SeaView.Port(voyage.Current.node);
        if(look) ResetGesture();
        else angle=-90*voyage.Current.pose;
    }

    void Confirm()
    {
        if(!voyage.Sail(choice)) return;
        approachingBridge=look && HarborBridge.Approaches(choice);
        choice=null;
        from=ship;
        travel=1;
    }

    void Update()
    {
        if(look){ UpdateHarbor(); return; }
        var s=voyage.Current;
        if(Input.GetMouseButton(1)) yaw+=Input.GetAxis("Mouse X")*3;
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.06f,.72f,1.4f);
        view.Focus(yaw,zoom);
        if(!home && travel==0){
            if(Input.GetKeyDown(KeyCode.LeftArrow)) choice=voyage.Preview("L");
            if(Input.GetKeyDown(KeyCode.RightArrow)) choice=voyage.Preview("R");
            if(Input.GetKeyDown(KeyCode.Escape)) choice=null;
            if(Input.GetKeyDown(KeyCode.Z)){voyage.Undo();Restore();}
            if(Input.GetKeyDown(KeyCode.Return)) Confirm();
        }
        s=voyage.Current;
        float target=-90*(choice==null?s.pose:choice.nextPose);
        angle=Mathf.MoveTowardsAngle(angle,target,Time.deltaTime*210);
        if(Mathf.Abs(Mathf.DeltaAngle(angle,target))<.01f) AdvanceShip(s);
        view.Frame(angle,ship,s.passenger,s.whale,home,saved,choice);
    }

    void AdvanceShip(Turn s)
    {
        if(travel<=0) return;
        travel=Mathf.Max(0,travel-Time.deltaTime*(approachingBridge ? .82f : 1.5f));
        float progress=Mathf.SmoothStep(0,1,1-travel);
        Vector3 targetPort=SeaView.Port(s.node);
        ship=approachingBridge ? HarborBridge.Approach(from,targetPort,progress)
                              : Vector3.Lerp(from,targetPort,progress);
    }

    void OnGUI()
    {
        if(voyage==null) return;
        if(look) { DrawHarbor(); return; }
        var s=voyage.Current;
        var label=new GUIStyle(GUI.skin.label){font=font,fontSize=20,wordWrap=true};
        label.normal.textColor=new Color(.04f,.22f,.27f);
        var button=new GUIStyle(GUI.skin.button){font=font,fontSize=18};
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/680f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float mid=Screen.width/scale/2, bottom=Screen.height/scale-78;
        GUI.Label(new Rect(30,32,340,48),"一立方海  /  失落的灯塔",label);
        string title=home?"我的港湾":s.outcome=="won"?(s.whale?"居民和白鲸都获救了":"居民平安上岸"):
            s.outcome=="lost"?"步数用尽，试试撤销":s.passenger?"居民已上船，前往灯塔":"五步内送车站居民到灯塔";
        if(travel>0) title="驶向"+NameOf(s.node)+"…";
        GUI.Label(new Rect(30,93,270,80),title,label);
        GUI.Label(new Rect(30,150,280,80),home?(saved?"居民已回家 · 白鲸 1 只":"居民已回家"):
            NameOf(s.node)+"   余 "+s.left+" 步"+(choice==null?"":" → "+(s.left-1)),label);
        string hint=choice!=null?choice.cue:s.outcome=="won"&&!s.whale&&!saved?"断桥下传来一声鲸鸣。":"右键观察 · 滚轮缩放";
        GUI.Label(new Rect(30,220,222,180),hint,label);
        if(travel>0) return;
        bool Click(float x,string text) => GUI.Button(new Rect(mid+x,bottom,144,48),text,button);
        if(home){
            if(Click(-72,"再次出航")){home=false;Restore();}
            return;
        }
        if(s.outcome=="playing"){
            foreach(var dir in new[]{"L","R"}){
                var route=voyage.Preview(dir);
                GUI.enabled=route!=null;
                if(Click(dir=="L"?-232:-76,(dir=="L"?"左转 · ":"右转 · ")+(route==null?"不通":NameOf(route.to)))) choice=route;
            }
            GUI.enabled=choice!=null;
            if(Click(80,"确认航行")) Confirm();
            if(choice!=null && GUI.Button(new Rect(mid-72,bottom-50,144,40),"取消预览",button)) choice=null;
            GUI.enabled=true;
        }
        if(s.outcome=="won" && Click(-72,"确认回港")) ReturnHome();
        GUI.enabled=voyage.CanUndo;
        if(GUI.Button(new Rect(30,bottom,96,46),"撤销",button)){voyage.Undo();Restore();}
        GUI.enabled=true;
        if(GUI.Button(new Rect(138,bottom,96,46),"重来",button)){voyage.Reset();Restore();}
    }
    void ReturnHome()
    {
        saved|=voyage.Current.whale;
        PlayerPrefs.SetInt(WhaleKey,saved?1:0);
        PlayerPrefs.SetInt("OceanCube.L01.Resident",1);
        PlayerPrefs.Save();
        home=true;voyage.Reset();Restore();
    }
}
