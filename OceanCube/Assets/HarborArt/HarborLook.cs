using UnityEngine;

// 只读取已提交的步数。预览时桥和水面仍会运动，时间保持不变。
[ExecuteAlways]
public sealed class HarborLook : MonoBehaviour
{
    public Transform surface, launch, beluga, bridge, sluice;
    Vector3 previous;
    float course=-8, bearing=-8, gateDrop;
    bool initialized;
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

    public void Synchronize(SeaView scene, int sailed, bool home, bool opened, bool sailing)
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

        // 翻转的断桥沿导轨沉下，闸门开启后完全潜入水下，别挡住救援艇。
        bridge.position = Vector3.down*(1.56f*Mathf.SmoothStep(0,1,Mathf.Abs(axis.y)));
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
        bearing = Mathf.MoveTowardsAngle(bearing, course, Time.deltaTime*284);
        launch.localPosition = Vector3.up * (.021f*Mathf.Sin(t*2.34f)-.032f);
        launch.localRotation = Quaternion.Euler(2*Mathf.Sin(t*2.15f), bearing, 1.9f*Mathf.Sin(t*1.63f));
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
            -lens.right*Mathf.Clamp((aspect-1)*.37f,.12f,.322f)*camera.orthographicSize;
        foreach (var glow in glows) glow.rotation = lens.rotation;
    }
}
