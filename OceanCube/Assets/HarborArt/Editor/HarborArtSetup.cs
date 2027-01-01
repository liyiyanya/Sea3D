using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class HarborArtSetup
{
    const string Root = "Assets/HarborArt/";
    public const string ScenePath = Root+"HarborArt.unity";

    static Material Paint(string shaderName, string fileName=null)
    {
        var shader = Shader.Find("OceanCube/"+shaderName);
        if(!shader) throw new Exception("未找到 "+shaderName);
        if(ShaderUtil.ShaderHasError(shader)){
            foreach(var e in ShaderUtil.GetShaderMessages(shader)) Debug.LogError($"ART_SHADER {shaderName} {e.line} {e.message}");
            throw new Exception("Shader "+shaderName);
        }
        string path=Root+(fileName??shaderName)+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material) {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material,path);
        }
        return material;
    }

    static Transform Surface(Transform parent, string shader, PrimitiveType shape, Vector3 pos, float scale)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.name=shader;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=scale*Vector3.one;
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.sharedMaterial=Paint(shader);
        return obj.transform;
    }

    // 仅在命令行显式重建美术副本。绝不把更改写回原 Harbor 场景。
    public static void Generate()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("场景生成只供批处理使用");
        SeaSetup.Verify();
        var scene=EditorSceneManager.GetActiveScene();
        var view=Object.FindObjectOfType<SeaView>();
        var look=view.gameObject.AddComponent<HarborLook>();
        foreach(var r in view.GetComponentsInChildren<MeshRenderer>(true)) r.enabled=false;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Models/Harbor.fbx");
        if(!model) throw new Exception("Harbor.fbx 未导入");
        var paint=Paint("Porcelain");
        var pearl=Paint("Porcelain","Whale");
        pearl.SetFloat("_Beluga",1);
        EditorUtility.SetDirty(pearl);
        Transform Piece(string name,Transform parent) {
            var source=model.transform.Find(name);
            if(!source) throw new Exception("缺少 "+name);
            var mesh=source.GetComponent<MeshFilter>().sharedMesh;
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=name=="Beluga"?pearl:paint;
            Debug.Log("ART_MESH "+name+" "+mesh.bounds+" "+source.localScale+" "+source.localEulerAngles+" "+mesh.colors32.Length);
            return obj.transform;
        }
        view.gate.localScale=Vector3.one;
        view.resident.localScale=Vector3.one;
        view.resident.localPosition=new Vector3(2.12f,.211f,-1.965f);
        Piece("Station",view.transform);
        Piece("Traveller",view.resident);
        Piece("Beacon",view.transform);
        Piece("Village",view.transform);
        look.bridge=Piece("Bridge",view.shell);
        look.sluice=Piece("Gate",view.gate);
        Piece("Reef",view.transform);
        look.launch=Piece("Launch",view.ship);
        look.beluga=Piece("Beluga",view.whale);
        Surface(view.shell,"Crystal",PrimitiveType.Cube,Vector3.zero,6);
        Surface(view.shell,"Depth",PrimitiveType.Cube,Vector3.zero,6);
        look.surface=Surface(view.transform,"Lagoon",PrimitiveType.Quad,Vector3.zero,6);
        look.surface.localRotation=Quaternion.Euler(90,0,0);
        Surface(view.lens.transform,"Sky",PrimitiveType.Quad,Vector3.forward*34,36);
        Transform Glow(float x,float y,float z,float size) =>
            Surface(view.transform,"Lantern",PrimitiveType.Quad,new Vector3(x,y,z),size);
        look.glows=new []{ Glow(-1.78f,2.347f,2.08f,2.87f),Glow(2.43f,.791f,-1.545f,1.44f),
            Glow(2.8f,.577f,-2.055f,.86f), Glow(1.807f,.78f,.76f,.99f),
            Glow(2.38f,1.728f,2.081f,1.91f),Glow(1.49f,1.138f,1.939f,1.42f) };
        view.trail.sharedMaterial=Paint("Bearing");
        view.trail.widthMultiplier=.075f;
        view.trail.numCapVertices=5;
        view.lens.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        view.lens.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        if(!EditorSceneManager.SaveScene(scene, ScenePath, true)) throw new Exception("不能创建美术副本");
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("ART_SCENE saved");
    }
}
