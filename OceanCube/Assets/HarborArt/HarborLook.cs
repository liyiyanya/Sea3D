using UnityEngine;

// 只读取已提交的步数。预览时桥和水面仍会运动，时间保持不变。
[ExecuteAlways]
public sealed partial class HarborLook : MonoBehaviour
{
    public Transform surface, launch, beluga, bridge, sluice;
    Vector3 previous;
    float course=-8, bearing=-8, gateDrop;
    bool initialized;
    MaterialPropertyBlock bridgePaint;
    static readonly int Split = Shader.PropertyToID("_BridgeSplit");
    static readonly int Target = Shader.PropertyToID("_HarborTarget");
    MeshRenderer masonry;
    static readonly int SeaLevel = Shader.PropertyToID("_HarborWaterY");
    Transform station;
    float tideFrom, tideGoal, tideProgress=1;
    public float WaterY { get; private set; }
    public OceanCube.Gameplay.PassageResult? Reading { get; private set; }

    void OnDisable()
    {
        wake.Clear();
        Shader.SetGlobalVector("_WhaleRipple",Vector4.zero);
        Shader.SetGlobalVector(Target,Vector4.zero);
        Shader.SetGlobalFloat(SeaLevel,0);
    }
    public Transform[] glows;
    public float Hour { get; private set; }

    void OnEnable()
    {
        if(!Application.isPlaying) {
            Shader.SetGlobalVector("_HarborSky",new Vector4(1,0,0,0));
            Shader.SetGlobalMatrix("_HarborInverse",Matrix4x4.identity);
            Shader.SetGlobalVector("_HarborBoat",SeaView.Port("PORT"));
        }
    }

    void Tide(SeaView scene,float target)
    {
        if(!initialized) {
            // 车站是浮台，旅客与两盏站灯随台升降。灯塔和山城保留原高度。
            station=scene.transform.Find("Station");
            scene.resident.SetParent(station,true);
            glows[1].SetParent(station,true);
            glows[2].SetParent(station,true);
            var rock=new MaterialPropertyBlock();
            rock.SetFloat("_Island",1);
            scene.transform.Find("Beacon").GetComponent<MeshRenderer>().SetPropertyBlock(rock);
            scene.transform.Find("Village").GetComponent<MeshRenderer>().SetPropertyBlock(rock);
        }
        if(tideGoal!=target){
            tideFrom=WaterY;
            tideGoal=target;
            tideProgress=0;
        }
        tideProgress=Mathf.MoveTowards(tideProgress,1,Time.deltaTime*2);
        WaterY=tideProgress>=1 ? target : Mathf.SmoothStep(tideFrom,target,tideProgress);
        Shader.SetGlobalFloat(SeaLevel,WaterY);
        // SeaView.Frame 每帧先定位船和鲸。只叠加表现偏移，不改变航线的逻辑坐标。
        Vector3 lift=Vector3.up*WaterY;
        surface.localPosition=station.localPosition=lift;
        scene.ship.position+=lift;
        scene.whale.position+=lift;
    }

    public void Synchronize(SeaView scene, Turn state, int sailed, bool home, bool opened, bool sailing, Route preview, bool entering,
        float displayWater, OceanCube.Gameplay.PassageResult? clearance)
    {
        Tide(scene,displayWater);
        float goal = home ? 5f : Mathf.Clamp(sailed, 0, 5);
        Hour = Mathf.MoveTowards(Hour, goal, Time.deltaTime * Mathf.Max(1.52f, 2.4f * Mathf.Abs(goal-Hour)));
        float day = 1 - Mathf.SmoothStep(0, 1, Hour/3f);
        float night = Mathf.SmoothStep(0, 1, (Hour-3f)/2f);
        Shader.SetGlobalVector("_HarborSky", new Vector4(day, 1-day-night, night, Hour));

        // 边长 6 的体对角线约 10.392。水平面足够大，边界由六个玻璃面裁剪。
        Quaternion turn=scene.shell.rotation;
        surface.localScale=new Vector3(10.5f,10.5f,1);
        Shader.SetGlobalMatrix("_HarborInverse", Matrix4x4.Rotate(Quaternion.Inverse(turn)));
        Shader.SetGlobalVector("_HarborBoat", scene.ship.position);

        float degrees=Quaternion.Angle(Quaternion.identity,turn);
        HarborBridge.Motion(degrees,out float split,out float drop,out float twist);
        var orientation=Quaternion.Slerp(Quaternion.identity,turn,degrees<.01f ? 0 : Mathf.Abs(twist)/degrees);
        bridge.SetPositionAndRotation(Vector3.down*drop,orientation);
        if(!masonry){
            masonry=bridge.GetComponent<MeshRenderer>();
            bridgePaint=new MaterialPropertyBlock();
        }
        bridgePaint.SetFloat(Split,split);
        masonry.SetPropertyBlock(bridgePaint);
        // 同一航段可能因试航水位切换而改变结论。读数立即更新，动画仅作表现。
        Reading=clearance ?? HarborBridge.Sample(preview);
        Preview(scene,preview);
        gateDrop = Mathf.MoveTowards(gateDrop,opened ? 1.48f : 0,Time.deltaTime*2.84f);
        Vector3 gate = scene.gate.position;
        gate.y = -Mathf.Abs(gate.y)-gateDrop+WaterY;
        sluice.position = gate;

        float t = Time.time;
        Vector3 delta = scene.ship.position-previous;
        delta.y=0;
        if(initialized && sailing && delta.sqrMagnitude>1e-7f)
            course = -Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg;
        if(!sailing && delta.sqrMagnitude>.25f) course=-8;
        previous = scene.ship.position;
        initialized = true;
        Vector3 waterline=scene.ship.position;
        waterline.y=HarborBridge.WaterY;
        bool docked=(waterline-SeaView.Port("BRIDGE")).sqrMagnitude<.0001f;
        // 在车站沿码头停靠，让船艏避开栈桥。
        if(!entering && (waterline-SeaView.Port("STATION")).sqrMagnitude < .36f)
            course=90;
        if(docked || (entering && scene.ship.position.z >= .20f)) course=-90;
        if(state.node=="LIGHT" && !sailing) course=180;
        // 撤销可直接恢复到桥洞，船身同时复位到中线。
        bearing = (docked || restoring || state.node=="STATION" || state.node=="LIGHT") && !sailing ? course : Mathf.MoveTowardsAngle(bearing,course,Time.deltaTime*355);
        launch.localPosition = Vector3.up * (HarborBridge.Bob*Mathf.Sin(t*2.34f)+HarborBridge.RestOffset);
        launch.localRotation = Quaternion.Euler(HarborBridge.Roll*Mathf.Sin(t*2.15f), bearing,
            HarborBridge.Pitch*Mathf.Sin(t*1.63f));
        Rescue(scene,state,home,opened,sailing);
        wake.Update(scene.ship.position,bearing,sailing,Time.deltaTime);

        var camera = scene.lens;
        Rect screen=Screen.safeArea;
        if(screen.width>0 && screen.height>0) camera.pixelRect=screen;
        float aspect=camera.aspect;
        float zoom=camera.orthographicSize/6.5f;
        var lens=camera.transform;
        lens.rotation=Quaternion.Euler(17.5f,lens.eulerAngles.y-6*night,0);
        // 由各轴在屏幕上的投影求外接框，侧翻和角翻时都把八个顶点留在画面内。
        float Extent(Vector3 axis){
            Vector3 v=Quaternion.Inverse(turn)*axis;
            return 3*(Mathf.Abs(v.x)+Mathf.Abs(v.y)+Mathf.Abs(v.z));
        }
        bool narrow=aspect<1.06f;
        float horizontal=Extent(lens.right);
        float vertical=Extent(lens.up);
        float size=narrow ? Mathf.Max(vertical/.56f,horizontal/(aspect*.89f)) :
            Mathf.Max(5.31f,Mathf.Max(vertical/.79f,horizontal/(aspect*.68f)));
        camera.orthographicSize=zoom*size;
        float shift=narrow ? 0 : Mathf.Clamp(.32f+(1.58f-aspect)*.14f,.275f,.44f);
        lens.position=-lens.forward*18 -lens.up*camera.orthographicSize*(narrow ? -.022f : .074f)
            -lens.right*shift*camera.orthographicSize;
        foreach (var glow in glows) glow.rotation = lens.rotation;
    }

    void Preview(SeaView scene, Route route)
    {
        if(route==null) {
            Shader.SetGlobalVector(Target,Vector4.zero);
            return;
        }
        Vector3 from=SeaView.Port(route.from), to=SeaView.Port(route.to);
        bool landing=route.to=="LIGHT";
        if(landing) to=ToLight(1);
        bool measured=Reading.HasValue;
        bool clear=measured && Reading.Value.CanPass;
        // W 为 0 时隐藏，1 为普通目的地，2 为已测量通过，3 为风险提示。
        Shader.SetGlobalVector(Target,new Vector4(to.x,WaterY,to.z,measured ? (clear ? 2 : 3) : 1));
        int count=measured ? 33 : landing ? 18 : 2;
        var line=scene.trail;
        line.widthMultiplier=measured ? .103f : .087f;
        line.positionCount=count;
        for(int i=0;i<count;i++){
            float u=(float)i/(count-1);
            var p=measured ? HarborBridge.Approach(from,to,u) : landing ? ToLight(u) : Vector3.Lerp(from,to,u);
            line.SetPosition(i,p+Vector3.up*(WaterY+.055f));
        }
    }
}
