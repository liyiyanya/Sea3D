using UnityEngine;

// 左下角纯图形控件。白色透明遮罩只生成一次，字体和屏幕分辨率不影响箭头。
public partial class OceanGame
{
    Texture2D undoIcon, restartIcon;
    int pressedIconId;
    bool pressedRestart;

    static float StrokeDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab=b-a;
        return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude)).magnitude;
    }

    // 坐标原点在图标左上，向下为正。半圆和两段水平线构成左回弯箭头。
    static float UndoDistance(Vector2 p)
    {
        Vector2 tip=new Vector2(3,8);
        float d=StrokeDistance(p,tip,new Vector2(8,3));
        d=Mathf.Min(d,StrokeDistance(p,tip,new Vector2(8,13)));
        d=Mathf.Min(d,StrokeDistance(p,tip,new Vector2(14,8)));
        d=Mathf.Min(d,StrokeDistance(p,new Vector2(10,20),new Vector2(14,20)));
        if(p.x>=14) d=Mathf.Min(d,Mathf.Abs((p-new Vector2(14,14)).magnitude-6));
        return d;
    }

    // 顺时针圆形箭头，右侧开口。圆弧端点相对于圆心为 (8, ±3)。
    static float RestartDistance(Vector2 p)
    {
        Vector2 v=p-new Vector2(11.6f,12);
        v.y=Mathf.Abs(v.y);
        float d=v.y*8 < v.x*3 ? (v-new Vector2(8,3)).magnitude
                              : Mathf.Abs(v.magnitude-Mathf.Sqrt(73));
        Vector2 tip=new Vector2(19.6f,9);
        d=Mathf.Min(d,StrokeDistance(p,tip,new Vector2(19.6f,3.5f)));
        return Mathf.Min(d,StrokeDistance(p,tip,new Vector2(14.1f,9)));
    }

    static Texture2D MakeIcon(bool restart)
    {
        const int size=96;
        const float step=24f/size;
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++){
            var p=new Vector2((x+.5f)*step,24-(y+.5f)*step);
            float d=restart ? RestartDistance(p) : UndoDistance(p);
            float coverage=Mathf.Clamp01(.5f+(1.22f-d)/step);
            pixels[y*size+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*coverage));
        }
        var image=new Texture2D(size,size,TextureFormat.RGBA32,true){
            name=restart ? "Harbor.Restart" : "Harbor.Undo",
            hideFlags=HideFlags.HideAndDontSave,
            filterMode=FilterMode.Trilinear,
            wrapMode=TextureWrapMode.Clamp
        };
        image.SetPixels32(pixels);
        image.Apply(true,true);
        return image;
    }

    bool IconButton(Rect r, bool restart, bool enabled)
    {
        // 保留完整矩形作为触控区域，让 IMGUI 处理移出取消和松手点击。
        bool previous=GUI.enabled;
        GUI.enabled=enabled && previous;
        int before=GUIUtility.hotControl;
        bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
        GUI.enabled=previous;
        if(before==0 && GUIUtility.hotControl!=0){
            pressedIconId=GUIUtility.hotControl;
            pressedRestart=restart;
        }
        if(Event.current.type!=EventType.Repaint) return clicked;

        bool active=enabled && previous;
        bool held=pressedIconId!=0 && pressedIconId==GUIUtility.hotControl && restart==pressedRestart;
        bool over=active && r.Contains(Event.current.mousePosition);
        bool pressed=held && over;
        bool hover=over && GUIUtility.hotControl==0 && !Application.isMobilePlatform;
        Color fill=pressed ? Jade : hover ? Color.white : Paper;
        Color ink=pressed ? Paper : hover ? Jade : Ink;
        if(!active){
            fill=new Color(.84f,.89f,.86f,.68f);
            ink=new Color(.154f,.269f,.292f,.63f);
        }

        float side=Mathf.Min(r.width,r.height);
        float radius=side*.29f;
        if(active) Round(new Rect(r.x,r.y+3,r.width,r.height),new Color(0,.093f,.146f,.23f),radius);
        if(pressed) r.y+=2;
        Round(r,fill,radius);
        if(restart && !restartIcon) restartIcon=MakeIcon(true);
        if(!restart && !undoIcon) undoIcon=MakeIcon(false);
        float size=side*.56f;
        Rect glyph=new Rect(r.center.x-size*.5f,r.center.y-size*.5f,size,size);
        GUI.DrawTexture(glyph,restart ? restartIcon : undoIcon,ScaleMode.ScaleToFit,true,0,ink,0,0);
        return clicked;
    }

    void OnDestroy()
    {
        if(undoIcon) Destroy(undoIcon);
        if(restartIcon) Destroy(restartIcon);
    }
}
