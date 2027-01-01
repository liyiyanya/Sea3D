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
        // 显示保守截面和所需尺寸。文字与颜色同时表达风险，提示不改变航行权限。
        Color accent=sample.CanPass ? Seafoam : Caution;
        Round(new Rect(32,379,256,170),new Color(.012f,.094f,.158f,.14f),20);
        Round(new Rect(32,375,256,170),Ink,20);
        Letter(new Rect(51,388,101,33),"断桥测算",18,Paper,true);
        Round(new Rect(167,391,101,27),accent,14);
        Letter(new Rect(167,391,101,27),HarborBridge.Verdict(sample.Blockage),14,Ink,true,true);

        Color caption=new Color(.693f,.814f,.82f);
        Letter(new Rect(52,429,91,23),"参考截面",13,caption);
        Letter(new Rect(141,429,67,23),"可用",13,caption,false,true);
        Letter(new Rect(204,429,67,23),"所需",13,caption,false,true);
        Round(new Rect(52,457,216,1),new Color(.76f,.91f,.9f,.24f),0);
        void Row(int y,string name,float available,float need,OceanCube.Gameplay.PassageBlockage flag) {
            Color mark=(sample.Blockage & flag)!=0 ? Caution : Seafoam;
            Letter(new Rect(52,y,90,32),name,15,Paper);
            Letter(new Rect(141,y,67,32),available.ToString("F2"),18,mark,true,true);
            Letter(new Rect(204,y,67,32),need.ToString("F2"),17,Paper,false,true);
        }
        Row(464,"水深",sample.AvailableDepth,HarborBridge.Draft,OceanCube.Gameplay.PassageBlockage.InsufficientDepth);
        Row(499,"桥下净高",sample.AvailableHeadroom,HarborBridge.AirDraft,OceanCube.Gameplay.PassageBlockage.InsufficientHeadroom);
    }

    void DrawHarbor()
    {
        Matrix4x4 matrix = GUI.matrix;
        float scale=Mathf.Min(Screen.width/1120f, Screen.height/710f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float mid=Screen.width/scale/2, bottom=Screen.height/scale-74;
        var s=voyage.Current;
        bool won=s.outcome=="won", lost=s.outcome=="lost";
        string title=home?"我的港湾":won?(s.whale?"双重救援成功":"居民平安上岸"):
            lost?"航行步数用尽":s.passenger?"送居民前往灯塔":"到车站接上居民";
        string cue=home?(saved?"白鲸正在港湾等你。":"灯塔又亮起来了。"):lost?"可以撤销上一步，换条航线再试。":
            won?(s.whale?"居民和白鲸都安全了。":"断桥下传来一声鲸鸣。"):
            choice!=null?choice.cue:s.whale?"闸门开启，白鲸游出了隧道。":s.passenger?"五步内抵达灯塔。留意水下的白鲸。":"先选方向预览航线，再确认出发。五步内送居民到灯塔。";
        if(HarborBridge.Approaches(choice))
            cue=choice.from=="GATE" ? "确认后开闸放出白鲸，再沿水面标线驶向断桥。" : "桥洞已露出水面。确认后小船会对准桥心，直行入桥。";
        if(travel>0){title="驶向"+NameOf(s.node)+"…";cue="正在航行";}
        Color tint=Color.Lerp(Ink,Paper,Mathf.SmoothStep(0,1,look.Hour/4));
        Round(new Rect(32,32,42,42),Ink,21);
        Round(new Rect(51,40,12,12),Gold,6);
        for(int j=0;j<2;j++)
            for(int i=0;i<24;i++) Round(new Rect(41+i,55+j*5+1.5f*Mathf.Sin(i*.327f),2,2.5f),Paper,1);
        Letter(new Rect(87,32,220,42),"一 立 方 海",21,tint,true);
        string hour=look.Hour<1.6f?"晴昼":look.Hour<3.6f?"落日":"月夜";
        Round(new Rect(32,105,256,260),new Color(.012f,.094f,.158f,.13f),20);
        Round(new Rect(32,101,256,260),Paper,20);
        Letter(new Rect(53,117,161,25),"第一航区   /   "+hour,14,Jade,true);
        Letter(new Rect(52,147,212,42),"失落的灯塔",29,Ink,true);
        Round(new Rect(53,201,214,1),new Color(.12f,.36f,.4f,.19f),0);
        Letter(new Rect(53,211,218,31),title,19,Ink,true);
        Letter(new Rect(53,245,213,62),cue,15,new Color(.192f,.33f,.356f));
        string destination=choice==null?"":"  →  "+NameOf(choice.to);
        Letter(new Rect(53,310,147,31),home?"已回港":NameOf(s.node)+destination,16,Jade,true);
        if(!home){
            string budget=choice==null?"余 "+s.left+" 步":s.left+" → "+(s.left-1)+" 步";
            Letter(new Rect(190,310,80,31),budget,16,Ink,true,true);
            for(int j=0;j<voyage.moveBudget;j++){
                float width=214f/voyage.moveBudget;
                Color bar=j>=s.left?new Color(.765f,.829f,.807f):j==s.left-1 && choice!=null?Gold:Jade;
                Round(new Rect(53+j*width,345,width-4,4),bar,2);
            }
        }
        if(!home && travel==0 && HarborBridge.Approaches(choice) && look.Reading.HasValue)
            BridgeCard(look.Reading.Value);
        if(travel==0){
            if(home){
                if(Command(new Rect(mid-84,bottom,168,49),"再次出航",true,false,true)){home=false;Restore();}
            } else {
                if(Command(new Rect(32,bottom,88,49),"撤销",voyage.CanUndo)){voyage.Undo();Restore();}
                if(Command(new Rect(130,bottom,88,49),"重来")){voyage.Reset();Restore();}
                if(won && Command(new Rect(mid-84,bottom,168,49),"确认回港",true,false,true)) ReturnHome();
                if(s.outcome=="playing"){
                    var left=voyage.Preview("L");
                    var right=voyage.Preview("R");
                    string Target(Route r)=>r==null?"不通":NameOf(r.to);
                    if(Command(new Rect(mid-235,bottom,145,49),"左转 · "+Target(left),left!=null,left!=null&&choice==left)) choice=left;
                    if(Command(new Rect(mid-80,bottom,145,49),"右转 · "+Target(right),right!=null,right!=null&&choice==right)) choice=right;
                    if(Command(new Rect(mid+75,bottom,160,49),"确认航行",choice!=null,false,true)) Confirm();
                    if(choice!=null && Command(new Rect(mid+245,bottom,111,49),"取消预览")) choice=null;
                }
            }
        }
        GUI.matrix=matrix;
    }
}
