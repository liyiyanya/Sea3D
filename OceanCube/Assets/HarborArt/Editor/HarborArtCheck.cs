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
        OceanCube.Gameplay.Editor.PassageClearanceTests.Verify();
        HarborBridgeCheck.Verify(Object.FindObjectOfType<HarborLook>());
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
            Require(!failed && Time.time<85,"错误或超时");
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
            // 预览只移动机关。采样不应提前消耗步数、救出白鲸或改变灯光。
            void PreviewCheck(string node, int left, bool measured) {
                Require(state.node==node && state.left==left && look.Hour==5-left,"预览改变回合");
                Require((view.ship.position-SeaView.Port(node)-Vector3.up*.1f).sqrMagnitude<1e-5f,"预览移动船只");
                Require(!state.gate && !state.whale && look.Reading.HasValue==measured,"预览影响机关或测量");
                if(measured){
                    var sample=look.Reading.Value;
                    Require(sample.CanPass && view.trail.enabled && view.trail.positionCount==33,"缺少路线");
                    Require(Mathf.Abs(sample.AvailableHeadroom-HarborBridge.Top)<.001f,"净高错误");
                    Require(Mathf.Abs(view.trail.GetPosition(29).x)<.001f,"航线偏离中线");
                }
            }
            next=Time.time+.64f;
            switch(stage++){
                case 0: Require(state.left==5,"开局"); Snap("Day"); choice.SetValue(game,voyage.Preview("R")); break;
                case 1: Require(look.Hour==0 && !voyage.CanUndo,"预览耗步"); Snap("Preview"); choice.SetValue(game,null); break;
                case 2: Sail("R"); break;
                case 3: Require(state.passenger,"乘客"); choice.SetValue(game,voyage.Preview("L")); break;
                case 4: PreviewCheck("STATION",4,true); Snap("BridgeFromStation"); choice.SetValue(game,voyage.Preview("R")); break;
                case 5: PreviewCheck("STATION",4,false); choice.SetValue(game,null); break;
                case 6: PreviewCheck("STATION",4,false); Require(!view.trail.enabled,"取消后航线仍在"); Sail("R"); break;
                case 7: Snap("Bay"); Sail("R"); break;
                case 8: Require(state.node=="GATE" && look.Hour==3,"落日"); Snap("Dusk"); choice.SetValue(game,voyage.Preview("R")); break;
                case 9: PreviewCheck("GATE",2,true); Snap("BridgeFromGate"); choice.SetValue(game,null); break;
                case 10: PreviewCheck("GATE",2,false); choice.SetValue(game,voyage.Preview("R")); break;
                case 11: PreviewCheck("GATE",2,true); Sail("R"); break;
                case 12:
                    Require(state.whale && state.gate && !look.Reading.HasValue,"放鲸");
                    voyage.Undo(); Call("Restore"); break;
                case 13: PreviewCheck("GATE",2,false); Sail("R"); break;
                case 14: Sail("L"); break;
                case 15: Require(state.outcome=="won" && state.whale && look.Hour==5,"月夜"); Snap("Night"); break;
                case 16:
                    // 模拟回港表现，不调用写盘方法。
                    type.GetField("saved",Hidden).SetValue(game,true);
                    type.GetField("home",Hidden).SetValue(game,true);
                    voyage.Reset(); Call("Restore"); break;
                case 17:
                    Require(home && look.Hour==5 && view.whale.gameObject.activeSelf,"回港");
                    type.GetField("home",Hidden).SetValue(game,false);
                    Call("Restore"); break;
                case 18:
                    Require(!home && look.Hour==0 && state.left==5,$"再次出航 home={home}, hour={look.Hour}, left={state.left}");
                    Debug.Log($"ART_RESTART home={home}, hour={look.Hour}, left={state.left}");
                    Sail("R"); break;
                case 19: Sail("L"); break;
                case 20:
                    Require(state.node=="BRIDGE" && !state.whale && !look.Reading.HasValue,"进桥");
                    Snap("UnderBridge"); Sail("L"); break;
                case 21:
                    Require(state.outcome=="won" && state.left==2 && !state.whale,"普通送达");
                    Debug.Log("A03_OK E02/E06 preview, cancel, switch, undo, RLL, RRRRL");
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
