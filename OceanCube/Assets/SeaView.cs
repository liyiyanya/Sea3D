using UnityEngine;
using UnityEngine.Rendering;

// 半满时，水面是旋转方块与世界水平面的交线。用六面网格保持水体在玻璃内。
public class SeaView : MonoBehaviour
{
    public Transform shell, ship, whale, gate, resident;
    public MeshFilter water;
    public LineRenderer trail;
    public Camera lens;
    public Material solid, glass;
    [System.Serializable]
    struct Paint { public Renderer renderer; public Color tint; }
    [SerializeField] System.Collections.Generic.List<Paint> paints = new System.Collections.Generic.List<Paint>();
    void Awake()
    {
        var block=new MaterialPropertyBlock();
        foreach(var paint in paints){
            block.SetColor("_BaseColor",paint.tint);
            paint.renderer.SetPropertyBlock(block);
        }
    }
    Mesh volume;
    float previousAngle = float.NaN;
    static readonly Color chalk = new Color(.98f,.95f,.83f);
    static readonly Color red = new Color(.97f,.28f,.07f);
    static readonly Color navy = new Color(.05f,.22f,.28f);

    Transform Part(Transform parent, string label, Vector3 pos, Vector3 size, Color tint,
                   PrimitiveType shape = PrimitiveType.Cube)
    {
        var o = GameObject.CreatePrimitive(shape);
        o.name = label;
        o.transform.SetParent(parent,false);
        o.transform.localPosition = pos;
        o.transform.localScale = size;
        DestroyImmediate(o.GetComponent<Collider>());
        var r = o.GetComponent<Renderer>();
        r.sharedMaterial = solid;
        paints.Add(new Paint{renderer=r,tint=tint});
        var colors = new MaterialPropertyBlock();
        colors.SetColor("_BaseColor",tint);
        r.SetPropertyBlock(colors);
        return o.transform;
    }

    Transform Group(string label)
    {
        var t = new GameObject(label).transform;
        t.SetParent(transform,false);
        return t;
    }

    public static Vector3 Port(string name)
    {
        switch(name) {
            case "STATION": return new Vector3(1.7f,0,-1.25f);
            case "BRIDGE": return new Vector3(0,0,1.15f);
            case "LIGHT": return new Vector3(-.65f,0,2.18f);
            case "GATE": return new Vector3(.5f,0,-2.1f);
            case "BAY": return new Vector3(-1.9f,0,-1);
            default: return new Vector3(-.55f,0,-1.9f);
        }
    }

    public void Create()
    {
        shell = Group("可翻转的海港");
        for(int a=0;a<3;a++)
        for(int i=-1;i<=1;i+=2)
        for(int j=-1;j<=1;j+=2){
            Vector3 p = Vector3.zero, size = Vector3.one*.028f;
            size[a]=6; p[(a+1)%3]=3*i; p[(a+2)%3]=3*j;
            Part(shell,"玻璃棱",p,size,Color.white);
        }
        for(int side=-1;side<=1;side+=2){
            Part(shell,"桥墩",new Vector3(side*1.1f,-.6f,1.4f),new Vector3(.55f,2.7f,.6f),chalk);
            Part(shell,"桥头",new Vector3(side*1.9f,.8f,1.4f),new Vector3(1.6f,.24f,.7f),chalk);
            for(int k=0;k<4;k++){
                float h=.65f+.3f*k;
                Vector3 pos=new Vector3(side*2.4f,-2.6f+h/2,-1.5f+k*.85f);
                Part(shell,"山城",pos,new Vector3(.82f,h,.7f),chalk);
                Part(shell,"屋顶",pos+Vector3.up*h*.5f,new Vector3(.9f,.15f,.8f),navy);
            }
        }
        gate=Part(shell,"闸门",new Vector3(0,-2.4f,-2.38f),new Vector3(1.55f,1,.12f),navy);
        Part(transform,"车站浮台",new Vector3(2.42f,0,-1.35f),new Vector3(1,.2f,1.7f),chalk);
        Part(transform,"车站",new Vector3(2.5f,.42f,-1.25f),new Vector3(.72f,.65f,1.25f),navy);
        Part(transform,"站顶",new Vector3(2.5f,.83f,-1.25f),new Vector3(.85f,.16f,1.4f),red);
        resident=Part(transform,"居民",new Vector3(2.15f,.25f,-2),Vector3.one*.18f,red,PrimitiveType.Capsule);
        for(int i=0;i<6;i++)
            Part(transform,"灯塔",new Vector3(-1.55f,.2f+i*.4f,2.36f),
                new Vector3(.8f-i*.06f,.2f,.8f-i*.06f),i==4?red:chalk,PrimitiveType.Cylinder);
        Part(transform,"灯火",new Vector3(-1.55f,2.55f,2.36f),Vector3.one*.38f,Color.yellow,PrimitiveType.Sphere);
        ship=Group("救援船");
        Part(ship,"船身",Vector3.zero,new Vector3(.8f,.34f,.4f),red,PrimitiveType.Sphere);
        Part(ship,"驾驶室",Vector3.up*.19f,new Vector3(.33f,.24f,.29f),chalk);
        Part(ship,"烟囱",new Vector3(-.12f,.36f,0),new Vector3(.1f,.12f,.1f),navy,PrimitiveType.Cylinder);
        whale=Group("白鲸");
        Part(whale,"鲸身",Vector3.zero,new Vector3(1.3f,.5f,.48f),Color.white,PrimitiveType.Sphere);
        Part(whale,"尾鳍",Vector3.right*.62f,new Vector3(.36f,.09f,.65f),Color.white,PrimitiveType.Sphere);
        Part(whale,"眼睛",new Vector3(-.36f,.05f,-.2f),Vector3.one*.075f,navy,PrimitiveType.Sphere);
        water=Group("海水").gameObject.AddComponent<MeshFilter>();
        water.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glass;
        trail=Group("预览航线").gameObject.AddComponent<LineRenderer>();
        trail.sharedMaterial=solid;
        trail.widthMultiplier=.055f;
        trail.positionCount=2;
        trail.enabled=false;
        lens=Group("主镜头").gameObject.AddComponent<Camera>();
        lens.tag="MainCamera";
        lens.orthographic=true;
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=new Color(.79f,.89f,.92f);
        Focus(23,1);
        Frame(0,Port("PORT"),false,false,false,false,null);
    }

    public void Focus(float yaw,float zoom)
    {
        lens.transform.rotation=Quaternion.Euler(22,yaw,0);
        lens.transform.position=-lens.transform.forward*18;
        lens.orthographicSize=6.5f*zoom;
    }

    void Fill(float degrees)
    {
        if (previousAngle==degrees && volume) return;
        previousAngle=degrees;
        if(!volume){volume=new Mesh {name="水平海面"}; water.sharedMesh=volume;}
        float r=degrees*Mathf.Deg2Rad;
        float extent=3/Mathf.Max(Mathf.Abs(Mathf.Cos(r)),Mathf.Abs(Mathf.Sin(r)));
        var q=Quaternion.Euler(0,0,Mathf.Repeat(degrees+45,90)-45);
        var pts=new Vector3[8];
        for(int k=0;k<2;k++){
            float z=k==0?-3:3;
            pts[k*4]=new Vector3(-extent,0,z);
            pts[k*4+1]=new Vector3(extent,0,z);
            pts[k*4+2]=q*new Vector3(3,-3,z);
            pts[k*4+3]=q*new Vector3(-3,-3,z);
        }
        volume.vertices=pts;
        volume.triangles=new[]{0,1,2,0,2,3,4,6,5,4,7,6,0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0};
        volume.RecalculateNormals();
        volume.RecalculateBounds();
    }

    public void Frame(float angle,Vector3 pos,bool aboard,bool released,bool home,bool saved,Route preview)
    {
        shell.localRotation=Quaternion.Euler(0,0,angle);
        Fill(angle);
        ship.position=pos+Vector3.up*.1f;
        resident.gameObject.SetActive(!aboard&&!home);
        gate.localPosition=new Vector3(0,released?-1.3f:-2.4f,-2.38f);
        whale.gameObject.SetActive(!home||saved);
        whale.position=home||released?new Vector3(.82f,.06f,-2.42f):new Vector3(-1,-.85f,-1.6f);
        trail.enabled=preview!=null;
        if(preview!=null){
            trail.SetPosition(0,pos+Vector3.up*.05f);
            trail.SetPosition(1,Port(preview.to)+Vector3.up*.05f);
        }
    }
}
