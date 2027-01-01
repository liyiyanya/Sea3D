using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

public static class SeaSetup
{
    const string ScenePath = "Assets/Harbor.unity";
    static void Check(bool value, string reason)
    {
        if (!value) throw new System.Exception(reason);
    }

    public static void Verify()
    {
        var data = Resources.Load<TextAsset>("level01").text;
        Voyage Play(string moves)
        {
            var v = new Voyage(data);
            foreach (var m in moves) Check(v.Sail(v.Preview(m.ToString())), moves);
            return v;
        }
        var blocked=Play("");
        Check(!blocked.Sail(blocked.Preview("L")) && blocked.Current.left==5,"blocked");
        var direct=Play("RLL").Current;
        Check(direct.outcome=="won" && direct.left==2 && !direct.whale,"RLL");
        var release=Play("RRRR");
        Check(release.Current.gate && release.Current.whale,"release");
        release.Undo();
        Check(!release.Current.gate && !release.Current.whale && release.Current.left==2 && release.Current.node=="GATE","undo");
        var both=Play("RRRRL").Current;
        Check(both.whale && both.outcome=="won" && both.left==0,"RRRRL");
        Check(Play("RLRLL").Current.outcome=="won","RLRLL");
        foreach(var moves in new[]{"RRRRR","RLRLR","RLRRR"}) Check(Play(moves).Current.outcome=="lost",moves);
        Debug.Log("SEA_OK rules");

        if (!GraphicsSettings.defaultRenderPipeline)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
            Check(renderer,"URP renderer");
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, "Assets/OceanPipeline.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
        }
        if (!File.Exists(ScenePath)) Initialize();
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var game = Object.FindObjectOfType<OceanGame>();
        Check(scene.isLoaded && game && game.view && game.view.ship && game.view.water && game.view.lens,"scene references");
        Check(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset,"URP");
        Debug.Log("SEA_OK scene + URP");
    }

    static Material Paint(string name, Color color)
    {
        var path="Assets/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor",color);
        if(color.a<1){
            mat.SetFloat("_Surface",1);
            mat.SetOverrideTag("RenderType","Transparent");
            mat.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0);
            mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue=3000;
        }
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    static void Initialize()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("一立方海");
        var game=root.AddComponent<OceanGame>();
        var view=root.AddComponent<SeaView>();
        game.view=view;
        view.solid=Paint("Harbor",Color.white);
        view.glass=Paint("Ocean",new Color(.035f,.61f,.69f,.51f));
        view.Create();
        var sun=new GameObject("日光").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(50,-35,0);
        sun.intensity=1.35f;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.68f,.76f,.82f);
        PlayerSettings.productName="一立方海";
        PlayerSettings.companyName="OceanCube";
        Check(EditorSceneManager.SaveScene(scene,ScenePath),"Save scene");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
    }
}
