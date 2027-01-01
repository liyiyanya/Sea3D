using UnityEngine;

// 只读取已提交的步数。预览时桥和水面仍会运动，时间保持不变。
[ExecuteAlways]
public sealed class HarborLook : MonoBehaviour
{
    public Transform surface, launch, beluga, bridge, sluice;
    Vector3 previous;
    float course=-8, bearing=-8, gateDrop;
    bool initialized;
    MaterialPropertyBlock bridgePaint;
    static readonly int Split = Shader.PropertyToID("_BridgeSplit");
    static readonly int Target = Shader.PropertyToID("_HarborTarget");
    MeshRenderer masonry;
    Route lastPreview;
    public OceanCube.Gameplay.PassageResult? Reading { get; private set; }

    void OnDisable() => Shader.SetGlobalVector(Target, Vector4.zero);
    public Transform[] glows;
    public float Hour { get; private set; }

    void OnEnable()
    {
        if(!Application.isPlaying) {
            Shader.SetGlobalVector("_HarborSky",new Vector4(1,0,0,0));
            Shader.SetGlobalVector("_HarborRoll",new Vector4(1,0,3,0));
            Shader.SetGlobalVector("_HarborBoat",SeaView.Port("PORT"));
        }
    }

    public void Synchronize(SeaView scene, int sailed, bool home, bool opened, bool sailing, Route preview, bool entering)
    {
        float goal = home ? 5f : Mathf.Clamp(sailed, 0, 5);
        Hour = Mathf.MoveTowards(Hour, goal, Time.deltaTime * Mathf.Max(1.52f, 2.4f * Mathf.Abs(goal-Hour)));
        float day = 1 - Mathf.SmoothStep(0, 1, Hour/3f);
        float night = Mathf.SmoothStep(0, 1, (Hour-3f)/2f);
        Shader.SetGlobalVector("_HarborSky", new Vector4(day, 1-day-night, night, Hour));

        // 与 SeaView 使用相同的水平截面。在 45° 时宽度达到对角线长度。
        Vector3 axis = scene.shell.right;
        float half = 3 / Mathf.Max(Mathf.Abs(axis.x), Mathf.Abs(axis.y));
        surface.localScale = new Vector3(half*2, 6, 1);
        Shader.SetGlobalVector("_HarborRoll", new Vector4(axis.x,axis.y,half,0));
        Shader.SetGlobalVector("_HarborBoat", scene.ship.position);

        HarborBridge.Motion(scene.shell.eulerAngles.z,out float split,out float drop,out float twist);
        bridge.SetPositionAndRotation(Vector3.down*drop, Quaternion.Euler(0,0,twist));
        if(!masonry){
            masonry=bridge.GetComponent<MeshRenderer>();
            bridgePaint=new MaterialPropertyBlock();
        }
        bridgePaint.SetFloat(Split,split);
        masonry.SetPropertyBlock(bridgePaint);
        Preview(scene,preview);
        gateDrop = Mathf.MoveTowards(gateDrop,opened ? 1.48f : 0,Time.deltaTime*2.84f);
        Vector3 gate = scene.gate.position;
        gate.y = -Mathf.Abs(gate.y)-gateDrop;
        sluice.position = gate;

        float t = Time.time;
        Vector3 delta = scene.ship.position-previous;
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
            course=course>0 ? 90 : -90;
        if(docked || (entering && scene.ship.position.z >= .20f)) course=-90;
        // 撤销可直接恢复到桥洞，船身同时复位到中线。
        bearing = docked && !sailing ? course : Mathf.MoveTowardsAngle(bearing,course,Time.deltaTime*355);
        launch.localPosition = Vector3.up * (HarborBridge.Bob*Mathf.Sin(t*2.34f)+HarborBridge.RestOffset);
        launch.localRotation = Quaternion.Euler(HarborBridge.Roll*Mathf.Sin(t*2.15f), bearing,
            HarborBridge.Pitch*Mathf.Sin(t*1.63f));
        beluga.localPosition = new Vector3((opened?-.22f:.254f)+.109f*Mathf.Sin(t*.72f), (opened?-.032f:-.192f)+.045f*Mathf.Sin(t*1.53f), .02f);
        beluga.localRotation = Quaternion.Euler(0, 6*Mathf.Cos(t*.77f), -5+3*Mathf.Sin(t*1.3f));

        var camera = scene.lens;
        float aspect = camera.aspect;
        float zoom = camera.orthographicSize/6.5f; // 本帧原镜头的缩放
        float turn = Mathf.Abs(Mathf.Sin(scene.shell.eulerAngles.z * Mathf.Deg2Rad * 2));
        camera.orthographicSize = zoom * Mathf.Max(5.31f+.84f*turn, 6.46f/aspect);
        var lens = camera.transform;
        lens.rotation = Quaternion.Euler(17.5f, lens.eulerAngles.y-6*night, 0);
        lens.position = -lens.forward*18 - lens.up*camera.orthographicSize*.074f
            -lens.right*Mathf.Clamp(.32f+(1.58f-aspect)*.14f,.275f,.44f)*camera.orthographicSize;
        foreach (var glow in glows) glow.rotation = lens.rotation;
    }

    void Preview(SeaView scene, Route route)
    {
        if (route!=lastPreview) {
            Reading=HarborBridge.Sample(route);
            lastPreview=route;
        }
        if(route==null) {
            Shader.SetGlobalVector(Target,Vector4.zero);
            return;
        }
        Vector3 from=SeaView.Port(route.from), to=SeaView.Port(route.to);
        bool measured=Reading.HasValue;
        bool clear=measured && Reading.Value.CanPass;
        // W 为 0 时隐藏，1 为普通目的地，2 为已测量通过，3 为风险提示。
        Shader.SetGlobalVector(Target,new Vector4(to.x,0,to.z,measured ? (clear ? 2 : 3) : 1));
        int count=measured ? 33 : 2;
        var line=scene.trail;
        line.widthMultiplier=measured ? .103f : .087f;
        line.positionCount=count;
        for(int i=0;i<count;i++){
            float u=(float)i/(count-1);
            var p=measured ? HarborBridge.Approach(from,to,u) : Vector3.Lerp(from,to,u);
            line.SetPosition(i,p+Vector3.up*.055f);
        }
    }
}
