using UnityEngine;

// 美术场景使用相同的手势状态处理鼠标和单指。坐标以屏幕左下角为原点。
public partial class OceanGame
{
    const int None=-2, Mouse=-1;
    int pointer=None;
    Vector2 origin;
    string direction;
    float pull;
    Quaternion rotation;
    KeyCode heldKey;
    int lastTouchFrame=-10;
    static readonly KeyCode[] Arrows={KeyCode.RightArrow,KeyCode.UpArrow,KeyCode.LeftArrow,KeyCode.DownArrow};

    struct Layout
    {
        public Rect safe,undo,restart,panel,measurement;
        public float scale,width,height;
        public bool portrait;
        public static Layout Current()
        {
            Rect r=Screen.safeArea;
            if(r.width<1 || r.height<1) r=new Rect(0,0,Screen.width,Screen.height);
            bool small=r.width/r.height<1.06f;
            float k=small ? Mathf.Min(r.width/420,r.height/570) : Mathf.Min(r.width/1120,r.height/710);
            float w=r.width/k,h=r.height/k;
            float x=small ? 16 : 32;
            return new Layout{
                safe=r,scale=k,width=w,height=h,portrait=small,
                undo=new Rect(x,h-77,56,56), restart=new Rect(x+68,h-77,56,56),
                panel=small ? new Rect(14,14,w-28,127) : new Rect(32,101,256,335),
                measurement=small ? new Rect(14,h-168,w-28,76) : new Rect(32,449,256,170)
            };
        }

        public bool OverUI(Vector2 pos,bool measured)
        {
            Vector2 p=new Vector2(pos.x-safe.x,safe.yMax-pos.y)/scale;
            return !safe.Contains(pos) || undo.Contains(p) || restart.Contains(p) ||
                panel.Contains(p) || (measured && measurement.Contains(p)) ||
                (!portrait && p.x<285 && p.y<91);
        }
    }

    float CommitDistance => Mathf.Max(26,Mathf.Min(Screen.width,Screen.height)*.075f);

    void ResetGesture()
    {
        CancelGesture();
        rotation=HarborCompass.Rotation(voyage.Current.pose);
    }

    void CancelGesture()
    {
        pointer=None;
        heldKey=KeyCode.None;
        direction=null;
        pull=0;
        choice=null;
    }

    void OnApplicationFocus(bool focused) { if(!focused && look) CancelGesture(); }
    void OnApplicationPause(bool paused) { if(paused && look) CancelGesture(); }

    bool BeginSwipe(int id,Vector2 pos)
    {
        if(pointer!=None || travel>0 || home || voyage.Current.outcome!="playing" ||
           Layout.Current().OverUI(pos,look.Reading.HasValue)) return false;
        Ray ray=view.lens.ScreenPointToRay(pos);
        Ray local=new Ray(view.shell.InverseTransformPoint(ray.origin),view.shell.InverseTransformDirection(ray.direction));
        if(!new Bounds(Vector3.zero,Vector3.one*6).IntersectRay(local)) return false;
        CancelGesture();
        origin=pos;
        pointer=id;
        return true;
    }

    void MoveSwipe(int id,Vector2 pos,bool released)
    {
        if(pointer==None || pointer!=id) return;
        Vector2 delta=pos-origin;
        float amount=delta.magnitude/CommitDistance;
        pull=Mathf.Clamp01((amount-.19f)/.81f);
        string selected=pull<=0 ? null : HarborCompass.Sector(delta);
        // 留少量角度缓冲，防止手指在相邻扇区之间抖动。
        if(selected!=null && direction!=null && direction!=selected){
            int old=System.Array.IndexOf(HarborCompass.Directions,direction);
            float angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
            if(Mathf.Abs(Mathf.DeltaAngle(old*45,angle))<26) selected=direction;
        }
        direction=selected;
        choice=direction==null ? null : voyage.Preview(direction);
        if(!released) return;
        if(amount>=1 && choice!=null) Confirm();
        CancelGesture();
    }

    void ReadGestures()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) { CancelGesture(); return; }
        if(Input.GetKeyDown(KeyCode.Z)){ voyage.Undo(); Restore(); return; }
        if(voyage.Current.outcome!="playing") return;
        if(Input.touchCount>0){
            lastTouchFrame=Time.frameCount;
            if(Input.touchCount!=1){ CancelGesture(); return; }
            var finger=Input.GetTouch(0);
            if(finger.phase==TouchPhase.Canceled){ CancelGesture(); return; }
            if(finger.phase==TouchPhase.Began) BeginSwipe(finger.fingerId,finger.position);
            else MoveSwipe(finger.fingerId,finger.position,finger.phase==TouchPhase.Ended);
            return;
        }
        if(pointer>=0) CancelGesture();
        // 部分设备在触摸结束后会继续产生一次模拟鼠标事件。
        if(Time.frameCount-lastTouchFrame>2){
            if(Input.GetMouseButtonDown(0)) BeginSwipe(Mouse,Input.mousePosition);
            if(pointer==Mouse){
                bool up=Input.GetMouseButtonUp(0);
                if(!up && !Input.GetMouseButton(0)) CancelGesture();
                else MoveSwipe(Mouse,Input.mousePosition,up);
                return;
            }
        }
        // 方向键同样按住预览，放开出发。Esc 可取消。
        for(int i=0;i<Arrows.Length;i++) if(Input.GetKeyDown(Arrows[i])){
            heldKey=Arrows[i]; direction=HarborCompass.Directions[i*2];
            choice=voyage.Preview(direction); pull=1;
        }
        if(heldKey!=KeyCode.None && Input.GetKeyUp(heldKey)){
            if(choice!=null) Confirm();
            CancelGesture();
        }
    }

    void UpdateHarbor()
    {
        if(!home && travel==0) ReadGestures();
        if(pointer==None && Input.touchCount==0){
            if(Input.GetMouseButton(1)) yaw+=Input.GetAxis("Mouse X")*3;
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.06f,.72f,1.4f);
        }
        var s=voyage.Current;
        Quaternion target=HarborCompass.Rotation(s.pose);
        if(choice!=null){
            var arrival=HarborCompass.Rotation(choice.nextPose);
            target=pointer==None ? arrival : Quaternion.Slerp(target,arrival,pull);
        } else if(direction!=null) {
            // 断开的水道只轻轻让位，回弹不耗步。
            target=Quaternion.Slerp(Quaternion.identity,HarborCompass.Turn(direction),.11f*pull)*target;
        }
        rotation=Quaternion.RotateTowards(rotation,target,Time.deltaTime*325);
        if(Quaternion.Angle(rotation,target)<.08f){
            rotation=target;
            AdvanceShip(s);
        }
        view.Focus(yaw,zoom);
        // 基础版水体网格不显示，独立美术版按真实方块姿态裁剪世界水平面。
        view.Frame(0,ship,s.passenger,s.whale,home,saved,choice);
        view.shell.rotation=rotation;
        look.Synchronize(view,voyage.moveBudget-s.left,home,s.whale || (home && saved),
            travel>0,choice,approachingBridge && travel>0);
    }
}
