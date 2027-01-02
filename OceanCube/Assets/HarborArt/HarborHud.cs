using UnityEngine;

// 独立美术场景与基础场景共用一次航行、撤销和回港的实现。
public partial class OceanGame
{
    HarborLook look;
    GUIStyle type;
    static readonly Color Ink = new Color(.042f,.205f,.252f);
    static readonly Color Paper = new Color(.997f,.979f,.905f,.955f);
    static readonly Color Jade = new Color(.026f,.392f,.414f);
    static readonly Color Gold = new Color(1,.695f,.278f);

    static void Round(Rect r, Color c, float radius=10)
    {
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }

    void Letter(Rect r, string text, int size, Color color, bool bold=false, bool center=false)
    {
        if(type==null) type=new GUIStyle(GUI.skin.label) { font=font, wordWrap=true, padding=new RectOffset() };
        type.fontSize=size;
        type.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
        type.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        type.normal.textColor=color;
        GUI.Label(r,text,type);
    }

    bool Command(Rect r, string text, bool enabled=true, bool selected=false, bool main=false)
    {
        bool hot=enabled && r.Contains(Event.current.mousePosition);
        Color fill=main ? Gold : (selected ? Jade : Paper);
        Color ink=selected ? Color.white : Ink;
        if(!enabled) {fill=new Color(.84f,.89f,.86f,.68f); ink=new Color(.154f,.269f,.292f,.63f);}
        if(hot) fill=Color.Lerp(fill, Color.white,.21f);
        if(enabled) Round(new Rect(r.x,r.y+3,r.width,r.height),new Color(0,.093f,.146f,.23f),14);
        Round(r,fill,14);
        Letter(r,text,17,ink,true,true);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    static readonly Color Caution = new Color(1,.51f,.32f);
    static readonly Color Seafoam = new Color(.5f,.938f,.77f);

    void BridgeCard(OceanCube.Gameplay.PassageResult sample)
    {
        // 显示保守截面和所需尺寸。文字与颜色同时表达风险，预览和实际出航都由 Voyage 复核。
        Color accent=sample.CanPass ? Seafoam : Caution;
        Round(new Rect(32,453,256,170),new Color(.012f,.094f,.158f,.14f),20);
        Round(new Rect(32,449,256,170),Ink,20);
        Letter(new Rect(51,462,101,33),"断桥测算",18,Paper,true);
        Round(new Rect(167,465,101,27),accent,14);
        Letter(new Rect(167,465,101,27),PassageLabel(sample),14,Ink,true,true);

        Color caption=new Color(.693f,.814f,.82f);
        Letter(new Rect(52,503,91,23),"参考截面",13,caption);
        Letter(new Rect(141,503,67,23),"可用",13,caption,false,true);
        Letter(new Rect(204,503,67,23),"所需",13,caption,false,true);
        Round(new Rect(52,531,216,1),new Color(.76f,.91f,.9f,.24f),0);
        void Row(int y,string name,float available,float need,OceanCube.Gameplay.PassageBlockage flag) {
            Color mark=(sample.Blockage & flag)!=0 ? Caution : Seafoam;
            Letter(new Rect(52,y,90,32),name,15,Paper);
            Letter(new Rect(141,y,67,32),available.ToString("F2"),18,mark,true,true);
            Letter(new Rect(204,y,67,32),need.ToString("F2"),17,Paper,false,true);
        }
        Row(538,"水深",sample.AvailableDepth,HarborBridge.Draft,OceanCube.Gameplay.PassageBlockage.InsufficientDepth);
        Row(573,"桥下净高",sample.AvailableHeadroom,HarborBridge.AirDraft,OceanCube.Gameplay.PassageBlockage.InsufficientHeadroom);
    }

    // 罗盘只提示哪些方向通航，不捕获点击。
    void Compass(Vector2 p)
    {
        Round(new Rect(p.x-28,p.y-28,56,56),Ink,28);
        for(int j=0;j<8;j++){
            float angle=j*Mathf.PI/4;
            Vector2 v=new Vector2(Mathf.Cos(angle),-Mathf.Sin(angle));
            var name=HarborCompass.Directions[j];
            bool active=direction==name;
            var option=voyage.Inspect(name);
            bool open=option.CanSail;
            bool obstructed=!open && option.Candidate!=null;
            Color c=obstructed ? Caution : active ? (open?Gold:Caution) : open?Seafoam:new Color(.24f,.36f,.38f);
            if(active || open || obstructed)
                for(int k=10;k<=16;k+=2) Round(new Rect(p.x+v.x*k-1,p.y+v.y*k-1,2,2),c,1);
            float r=active?4:open || obstructed?3:2;
            Round(new Rect(p.x+v.x*20-r,p.y+v.y*20-r,r*2,r*2),c,r);
        }
        Round(new Rect(p.x-4,p.y-4,8,8),Gold,4);
    }

    void DrawHarbor()
    {
        Matrix4x4 matrix=GUI.matrix;
        var ui=Layout.Current();
        GUI.matrix=Matrix4x4.TRS(new Vector3(ui.safe.x,Screen.height-ui.safe.yMax,0),
            Quaternion.identity,new Vector3(ui.scale,ui.scale,1));
        var s=voyage.Current;
        bool won=s.outcome=="won",lost=s.outcome=="lost";
        bool playing=!home && s.outcome=="playing" && travel==0;
        bool blocked=direction!=null && choice==null;
        bool ready=choice!=null && (pointer==None || pull>=1);
        var sample=Reading;
        bool measured=playing && sample.HasValue && (refused.HasValue || HarborBridge.Approaches(Candidate));
        bool stop=measured && !sample.Value.CanPass;
        string title=home?"我的港湾":won?(s.whale?"双重救援成功":"居民平安上岸"):
            lost?"航行步数用尽":s.passenger?"送居民前往灯塔":"到车站接上居民";
        string cue=home?(saved?"白鲸正在港湾等你。":"灯塔又亮起来了。"):lost?"撤销上一步，换条航线再试。":
            won?(s.whale?"居民和白鲸都安全了。":"断桥下传来一声鲸鸣。"):
            choice!=null?choice.cue:s.whale?"白鲸游出了隧道，送居民回家吧。":
            s.node=="PORT"?"滑动方块，松手出发。五步内将居民送到灯塔。":
            !s.passenger?"居民还在车站，先去接人。":s.node=="BRIDGE"?"向灯塔前进，或折返车站。":
            s.node=="GATE"?"转动水闸，帮白鲸游出隧道。":"留意水下的白鲸。";
        if(measured && !stop) cue=Candidate.from=="GATE" ? "开闸放出白鲸，再沿标线驶入断桥。" : "小船将对准桥心，直行入桥。";
        if(blocked) cue="这条水道不通。换个亮起的方向，松手不扣步。";
        if(stop && voyage.Bridge!=null){
            bool low=sample.Value.Blockage==OceanCube.Gameplay.PassageBlockage.InsufficientDepth;
            float deficit=low ? voyage.Bridge.Draft-sample.Value.AvailableDepth :
                voyage.Bridge.HeightAboveWater-sample.Value.AvailableHeadroom;
            cue=(low ? $"水深差{deficit:F2}，船会搁浅。" : $"净高差{deficit:F2}，船顶会碰桥。")+
                (EditorTrial ? "\n请在试航窗口换水位。" : "\n切回正常水位即可过桥。");
        }
        if(playing && direction==null && !stop){
            if(s.node=="STATION" && s.passenger) cue=s.whale?"居民已上船，白鲸也安全了。":"居民已上船。\n可以走断桥，或绕去鲸湾。";
            if(s.node=="BAY" && s.passenger && !s.whale) cue="白鲸困在水下。\n前往水闸，帮它脱困。";
            if(tideMenu && tideHover!=0){
                title=TideNames[tideHover]+"预览";
                cue="水面 "+Meter(Tides[tideHover])+"   "+TideNotes[tideHover]+"\n选中才会改变试航水位。";
            }
        }
        if(travel>0){
            title="驶向"+NameOf(s.node)+"…";
            cue=s.node=="STATION"?"小船正靠近浮台。":s.node=="LIGHT"?"沿着灯光，驶向岸边的台阶。":
                s.node=="BRIDGE" && s.whale?"水闸打开了！白鲸正在上浮。":"沿水道航行中。";
        }
        string hint=stop?(refused.HasValue?"已停船":"无法进桥"):blocked?"此路不通":ready?"松开出发":direction!=null?"再滑远一点":"滑动方块";
        string sub=direction!=null?"滑回起点取消":"亮点指示可行方向";
        if(voyage.Bridge!=null && direction==null && TideIndex>=3 && (s.node=="GATE" || s.node=="STATION"))
            sub="橙点表示进桥受阻";
        if(stop) sub=refused.HasValue?"没有消耗步数":"松开不会扣步";
        if(heldKey!=KeyCode.None) sub="按 Esc 取消";
        string location=home?"已回港":NameOf(s.node)+(Candidate==null?"":"  →  "+NameOf(Candidate.to));
        string budget=home?"":choice==null?"余 "+s.left+" 步":s.left+" → "+(s.left-1)+" 步";
        string hour=look.Hour<1.6f?"晴昼":look.Hour<3.6f?"落日":"月夜";
        var box=ui.panel;
        if(!ui.portrait && !playing) box.height=260;
        var shadow=box;
        shadow.y+=4;
        Round(shadow,new Color(.012f,.094f,.158f,.13f),20);
        Round(box,Paper,20);
        if(ui.portrait){
            float w=ui.width;
            Letter(new Rect(31,22,w-172,30),"一立方海  /  失落的灯塔",17,Ink,true);
            Letter(new Rect(w-129,22,97,30),budget,16,Jade,true,true);
            Letter(new Rect(31,52,w-159,28),playing && direction!=null ? hint+" · "+location : title,17,Ink,true);
            Letter(new Rect(31,82,w-146,51),cue,15,Ink);
            if(playing) Compass(new Vector2(w-62,95));
            if(measured){
                var info=sample.Value;
                var r=ui.measurement;
                Round(r,Ink,17);
                Letter(new Rect(31,r.y+6,w-60,31),"断桥测算   "+PassageLabel(info),16,
                    info.CanPass?Seafoam:Caution,true);
                Letter(new Rect(31,r.y+34,w-60,35),$"水深 {info.AvailableDepth:F2} / {HarborBridge.Draft:F2}     净高 {info.AvailableHeadroom:F2} / {HarborBridge.AirDraft:F2}",15,Paper);
            }
        } else {
            Color tint=look.Hour<1.62f ? Ink : Paper;
            Round(new Rect(32,32,42,42),Ink,21);
            Round(new Rect(51,40,12,12),Gold,6);
            for(int j=0;j<2;j++)
                for(int i=0;i<24;i++) Round(new Rect(41+i,55+j*5+1.5f*Mathf.Sin(i*.327f),2,2.5f),Paper,1);
            Letter(new Rect(87,32,220,42),"一 立 方 海",21,tint,true);
            Letter(new Rect(53,117,161,25),"第一航区   /   "+hour,14,Jade,true);
            Letter(new Rect(52,147,212,42),"失落的灯塔",29,Ink,true);
            Round(new Rect(53,201,214,1),new Color(.12f,.36f,.4f,.19f),0);
            Letter(new Rect(53,211,218,31),title,19,Ink,true);
            Letter(new Rect(53,245,213,62),cue,15,new Color(.192f,.33f,.356f));
            Letter(new Rect(53,310,147,31),location,16,Jade,true);
            Letter(new Rect(190,310,80,31),budget,16,Ink,true,true);
            if(playing){
                Compass(new Vector2(81,391));
                Letter(new Rect(124,366,150,26),hint,17,(blocked || stop)?new Color(.74f,.25f,.07f):Jade,true);
                Letter(new Rect(124,393,150,22),sub,14,Ink);
            }
            if(measured) BridgeCard(sample.Value);
        }
        if(!home) for(int j=0;j<voyage.moveBudget;j++){
            float width=(box.width-42)/voyage.moveBudget;
            Color bar=j>=s.left?new Color(.765f,.829f,.807f):j==s.left-1 && choice!=null?Gold:Jade;
            Round(new Rect(box.x+21+j*width,ui.portrait?133:345,width-4,4),bar,2);
        }
        if(travel==0){
            if(!home){
                bool free=!tideMenu && pointer==None && Input.touchCount<2;
                if(IconButton(ui.undo,false,free && voyage.CanUndo)){voyage.Undo();Restore();}
                if(IconButton(ui.restart,true,free)){voyage.Reset();Restore();}
            }
            if(home || won){
                float x=ui.portrait?ui.width-185:ui.width*.5f-84;
                if(Command(new Rect(x,ui.height-75,168,51),home?"再次出航":"确认回港",true,false,true)){
                    if(home){home=false;Restore();}
                    else ReturnHome();
                }
            }
        }
        if(playing) DrawTides(ui);
        GUI.matrix=matrix;
    }
}
