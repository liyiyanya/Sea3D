using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 通过真实的 Update、Confirm、Undo 和渲染循环复测。测试期间不确认回港，不写入玩家存档。
[InitializeOnLoad]
public static class HarborArtCheck
{
    const string Flag="OceanCube.ArtTest";
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    static int stage,frame;
    static float next;
    static bool failed;
    static HarborArtCheck()
    {
        if(SessionState.GetBool(Flag,false)) Listen();
    }

    public static void Rebuild()
    {
        HarborArtSetup.Generate();
        Run();
    }

    public static void Run()
    {
        SeaSetup.Verify();
        EditorSceneManager.OpenScene(HarborArtSetup.ScenePath);
        SessionState.SetBool(Flag,true);
        Listen();
        EditorApplication.EnterPlaymode();
    }

    static void Listen()
    {
        Application.logMessageReceived += (message,stack,type) => {
            if(type==LogType.Error || type==LogType.Assert || type==LogType.Exception) failed=true;
        };
        EditorApplication.update -= Check;
        EditorApplication.update += Check;
    }

    static void Shot(Camera camera,string name)
    {
        var target=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
        var original=camera.targetTexture;
        var active=RenderTexture.active;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try {
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            image.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/"+name+".png",image.EncodeToPNG());
        } finally {
            camera.targetTexture=original;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
        }
        Debug.Log("ART_SHOT "+name);
    }

    static void Require(bool ok,string label) { if(!ok) throw new Exception(label); }

    static void Check()
    {
        if(!EditorApplication.isPlaying || Time.frameCount<5 || frame==Time.frameCount) return;
        frame=Time.frameCount;
        if(Time.time<next) return;
        try {
            Require(!failed && Time.time<55,"错误或超时");
            var game=Object.FindObjectOfType<OceanGame>();
            var look=game.GetComponent<HarborLook>();
            var view=game.view;
            var type=typeof(OceanGame);
            var voyage=(Voyage)type.GetField("voyage",Hidden).GetValue(game);
            var choice=type.GetField("choice",Hidden);
            void Call(string method)=>type.GetMethod(method,Hidden).Invoke(game,null);
            void Sail(string dir){
                var step=voyage.Preview(dir);
                Require(step!=null,dir);
                choice.SetValue(game,step);
                Call("Confirm");
                next=Time.time+.55f;
            }
            Require(view.water.sharedMesh.vertexCount==8 && look.launch && look.beluga,"未初始化");
            var state=voyage.Current;
            bool home=(bool)type.GetField("home",Hidden).GetValue(game);
            float hour=home ? 5f : voyage.moveBudget-state.left;
            Require(Mathf.Abs(look.surface.localScale.x-2*view.water.sharedMesh.vertices[1].x)<.001f,
                "海面超出截面");
            // MoveTowards 会精确抵达目标，再校验整点，避免在过渡的倒数一帧做断言。
            if((float)type.GetField("travel",Hidden).GetValue(game)>0 || look.Hour!=hour) return;
            void Snap(string file)=>Shot(view.lens,file);
            next=Time.time+.64f;
            switch(stage++){
                case 0: Require(state.left==5,"开局"); Snap("Day"); choice.SetValue(game,voyage.Preview("R")); break;
                case 1: Require(look.Hour==0 && !voyage.CanUndo,"预览耗步"); Snap("Preview"); choice.SetValue(game,null); break;
                case 2: Sail("R"); break;
                case 3: Require(state.passenger,"乘客"); Sail("R"); break;
                case 4: Snap("Bay"); Sail("R"); break;
                case 5: Require(state.node=="GATE" && look.Hour==3,"落日"); Snap("Dusk"); Sail("R"); break;
                case 6: Require(state.whale && state.gate,"放鲸"); voyage.Undo(); Call("Restore"); break;
                case 7: Require(!state.whale && !state.gate && look.Hour==3,"撤销"); Sail("R"); break;
                case 8: Sail("L"); break;
                case 9: Require(state.outcome=="won" && state.whale && look.Hour==5,"月夜"); Snap("Night"); break;
                case 10:
                    // 模拟回港表现，不调用写盘方法。
                    type.GetField("saved",Hidden).SetValue(game,true);
                    type.GetField("home",Hidden).SetValue(game,true);
                    voyage.Reset(); Call("Restore"); break;
                case 11:
                    Require(home && look.Hour==5 && view.whale.gameObject.activeSelf,"回港");
                    type.GetField("home",Hidden).SetValue(game,false);
                    Call("Restore"); break;
                case 12:
                    Require(!home && look.Hour==0 && state.left==5,$"再次出航 home={home}, hour={look.Hour}, left={state.left}");
                    Debug.Log($"ART_RESTART home={home}, hour={look.Hour}, left={state.left}");
                    Done(!failed); break;
            }
        } catch(Exception ex) { Debug.LogException(ex); Done(false); }
    }

    static void Done(bool ok)
    {
        SessionState.SetBool(Flag,false);
        EditorApplication.update -= Check;
        Debug.Log(ok?"ART_OK":"ART_FAILED");
        EditorApplication.Exit(ok?0:1);
    }
}
