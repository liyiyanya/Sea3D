using OceanCube.Gameplay;
using UnityEngine;

// 试航参数只存在于本局，默认关闭。编辑器窗口已接管时仅展示它的读数。
public partial class OceanGame
{
    static readonly float[] Tides={0,0,.03f,.05f,-1.04f};
    static readonly string[] TideNames={"水位试航","正常水位","临界水位","高水位","低水位"};
    static readonly string[] TideNotes={"","正常通行","刚好通过","桥下过低","水深不足"};
    bool tideMenu;
    int tideHover;
    static Rect TideRow(Layout ui,int i)
    {
        Rect button=ui.tide;
        float top=ui.portrait ? button.y-314 : button.yMax+12;
        return new Rect(button.xMax-248,top+48+(i-1)*49,238,44);
    }

    // 鼠标悬停或单指按住只改变画面。点选后才调用 SetTide 交给 G03。
    int HoverTide(Layout ui,Vector2 position)
    {
        Vector2 p=new Vector2(position.x-ui.safe.x,ui.safe.yMax-position.y)/ui.scale;
        for(int i=1;i<Tides.Length;i++) if(TideRow(ui,i).Contains(p)) return i;
        return 0;
    }

    float DisplayWater => tideMenu && tideHover!=0 ? Tides[tideHover] : voyage.Bridge?.WaterY ?? 0f;
    void ReadTidePreview()
    {
        tideHover=0;
        if(!tideMenu || EditorTrial) return;
        if(Input.touchCount==1) {
            var touch=Input.GetTouch(0);
            if(touch.phase!=TouchPhase.Canceled && touch.phase!=TouchPhase.Ended)
                tideHover=HoverTide(Layout.Current(),touch.position);
        } else if(!Application.isMobilePlatform && Input.touchCount==0)
            tideHover=HoverTide(Layout.Current(),Input.mousePosition);
    }
    BridgePassage localTrial,observedTrial;
    bool EditorTrial => voyage.Bridge!=null && voyage.Bridge!=localTrial;
    bool GestureIdle => pointer==None && heldKey==KeyCode.None && direction==null && choice==null;
    int TideIndex => voyage.Bridge==null ? 0 : System.Array.IndexOf(Tides,voyage.Bridge.WaterY,1);

    bool SetTide(int mode)
    {
        if(mode<0 || mode>=Tides.Length || home || travel>0 || !GestureIdle || EditorTrial ||
           voyage.Current.outcome!="playing") return false;

        CancelGesture();
        localTrial=mode==0 ? null : HarborBridge.Trial(Tides[mode]);
        voyage.Bridge=observedTrial=localTrial;
        tideMenu=false;
        return true;
    }

    static string Meter(float y) => y.ToString("+0.00;-0.00;0.00",System.Globalization.CultureInfo.InvariantCulture);

    // 只有这一个入口。收起时给海面和船只留出完整的拖动区域。
    void DrawTides(Layout ui)
    {
        var r=ui.tide;
        int mode=TideIndex;
        bool trial=voyage.Bridge!=null;
        bool editable=!EditorTrial && GestureIdle && Input.touchCount<2;
        Color fill=trial ? Ink : Paper;
        Color ink=trial ? Paper : Ink;
        Round(new Rect(r.x,r.y+3,r.width,r.height),new Color(.012f,.094f,.158f,.13f),r.height*.5f);
        Round(r,fill,r.height*.5f);
        Color accent=trial ? (mode>=3 ? Caution : Seafoam) : Jade;
        for(int j=0;j<2;j++)
            for(int i=0;i<21;i++) Round(new Rect(r.x+15+i,r.center.y-4+j*6+1.5f*Mathf.Sin(i*.37f),2,2),accent,1);
        string label=mode<=0 ? "水位试航" : TideNames[mode];
        if(EditorTrial) label="编辑器";
        if(trial) label+="  "+Meter(voyage.Bridge.WaterY);
        Letter(new Rect(r.x+40,r.y,r.width-48,r.height),label,trial?14:16,ink,true,true);
        if(editable && GUI.Button(r,GUIContent.none,GUIStyle.none)){
            tideMenu=!tideMenu;
            refused=null;
        }
        if(!tideMenu) return;

        const float w=258,h=302;
        float left=r.xMax-w, top=ui.portrait ? r.y-h-12 : r.yMax+12;
        Rect box=new Rect(left,top,w,h);
        if(Event.current.type==EventType.MouseDown && !box.Contains(Event.current.mousePosition)
            && !r.Contains(Event.current.mousePosition)){
            tideMenu=false;
            Event.current.Use();
            return;
        }
        Round(new Rect(left,top+4,w,h),new Color(.012f,.094f,.158f,.17f),20);
        Round(box,Paper,20);
        Letter(new Rect(left+18,top+9,140,32),"断桥试航",18,Ink,true);
        Letter(new Rect(left+114,top+10,134,32),Application.isMobilePlatform?"按住预览水位":"悬停预览水位",13,Jade,false,true);

        for(int i=1;i<Tides.Length;i++){
            var row=TideRow(ui,i);
            bool selected=i==mode;
            Color text=selected ? Paper : Ink;
            Round(row,selected ? Ink : tideHover==i ? new Color(.69f,.88f,.79f) : new Color(.84f,.91f,.86f,.65f),12);
            Letter(new Rect(row.x+11,row.y,73,44),TideNames[i],15,text,true);
            Letter(new Rect(row.x+80,row.y,62,44),Meter(Tides[i]),14,text,false,true);
            Color note=i>=3 ? (selected ? Caution : new Color(.69f,.25f,.1f)) : (selected ? Seafoam : Jade);
            Letter(new Rect(row.x+144,row.y,88,44),TideNotes[i],14,note,true,true);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none) && editable) SetTide(i);
        }
        var exit=new Rect(left+10,top+245,w-20,46);
        Letter(exit,trial ? "退出试航" : "取消",16,Jade,true,true);
        if(GUI.Button(exit,GUIContent.none,GUIStyle.none)) SetTide(0);
    }

    string PassageLabel(PassageResult sample)
    {
        if(!sample.CanPass) return HarborBridge.Verdict(sample.Blockage);
        if(voyage.Bridge==null) return "预计可通过";
        float margin=Mathf.Min(sample.AvailableHeadroom-voyage.Bridge.HeightAboveWater,
            sample.AvailableDepth-voyage.Bridge.Draft);
        return margin<=.000001f ? "刚好通过" : "可以通过";
    }
}
