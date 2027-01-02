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
        OceanCube.Gameplay.Editor.BridgePassageTests.Verify();
        OceanCube.Gameplay.Editor.PassageIntegrationTests.Verify();
        HarborCompassCheck.Verify();
        HarborTideCheck.Verify();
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
            Require(!failed && Time.time<115,"错误或超时");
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
            Require(look.surface.localScale.x>=6*Mathf.Sqrt(3) &&
                Mathf.Abs(look.surface.position.y-look.WaterY)<.0001f,"水平截面不足");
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
            // 将鼠标与不同的触点编号送入游戏实际使用的手势处理方法。
            Vector2 center=view.lens.WorldToScreenPoint(Vector3.zero);
            bool Begin(int id,Vector2 pos)=>(bool)type.GetMethod("BeginSwipe",Hidden).Invoke(game,new object[]{id,pos});
            void Drag(int id,Vector2 delta,bool end=false){
                float distance=(float)type.GetProperty("CommitDistance",Hidden).GetValue(game);
                type.GetMethod("MoveSwipe",Hidden).Invoke(game,new object[]{id,center+delta*distance,end});
            }
            bool Tide(int i)=>(bool)type.GetMethod("SetTide",Hidden).Invoke(game,new object[]{i});
            void Aim(string move)=>type.GetMethod("Aim",Hidden).Invoke(game,new object[]{move});
            void CheckTide(float y){
                Require(Mathf.Abs(look.WaterY-y)<.0001f && Mathf.Abs(view.ship.position.y-y-.1f)<.0001f,
                    "水面与船身未同步");
                Require(Mathf.Abs(Shader.GetGlobalFloat("_HarborWaterY")-y)<.0001f &&
                    Mathf.Abs(view.transform.Find("Station").position.y-y)<.0001f,"浮台与着色器水位");
            }
            next=Time.time+.7f;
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
                    voyage.Reset(); Call("Restore"); break;
                case 22:
                    Require(!Begin(-1,Vector2.one),"背景误触");
                    Require(Begin(-1,center),"方块拾取");
                    Drag(-1,.65f*Vector2.up,true);
                    Require(!voyage.CanUndo && choice.GetValue(game)==null,"短滑耗步");
                    Require(Begin(-1,center),"再次拾取");
                    Drag(-1,Vector2.left*1.2f);
                    Require(choice.GetValue(game)==voyage.Preview("L"),"左滑未预览");
                    Drag(-1,Vector2.zero,true);
                    Require(!voyage.CanUndo && choice.GetValue(game)==null,"滑回起点未取消");
                    Require(Begin(4,center),"触摸拾取");
                    Drag(4,Vector2.right*1.4f);
                    Drag(9,Vector2.right*1.4f,true);
                    Require(!voyage.CanUndo && choice.GetValue(game)==voyage.Preview("R"),"其他触点抢占");
                    Call("CancelGesture");
                    Drag(4,Vector2.right*1.4f,true);
                    Require(!voyage.CanUndo && Begin(-1,center),"取消后误提交");
                    Drag(-1,1.4f*Vector2.up,true);
                    Drag(-1,1.4f*Vector2.up,true);
                    Require(!Begin(7,center),"航行中仍可操作");
                    break;
                case 23:
                    Require(state.node=="STATION" && state.left==4 && state.passenger,"上滑接人");
                    Require(Begin(7,center),"触摸车站");
                    Drag(7,Vector2.left*1.4f,true);
                    Require(voyage.Current.left==4 && Begin(8,center),"不通误扣步");
                    Drag(8,Vector2.up*1.4f);
                    Require(choice.GetValue(game)==voyage.Preview("U"),"触摸预览");
                    Drag(8,Vector2.down*1.4f,true);
                    break;
                case 24:
                    Require(state.node=="BRIDGE" && state.left==3 && Begin(10,center),"改向入桥");
                    Drag(10,new Vector2(-1,1),true);
                    break;
                case 25:
                    Require(state.outcome=="won" && state.left==2,"左上滑抵达灯塔");
                    Debug.Log("GESTURE_OK background, short, cancel, pointer ID, blocked, single commit, U D UL");
                    voyage.Reset(); Call("Restore"); break;
                case 26:
                    Require(Tide(1),"正常试航");
                    Sail("U"); Require(!Tide(3),"航行中换水位"); break;
                case 27: Sail("U"); break;
                case 28: Sail("U"); break;
                case 29:
                    Require(state.node=="GATE" && state.left==2 && !state.gate && Tide(3),"水闸高水位");
                    break;
                case 30:
                    CheckTide(.05f); Aim("U");
                    Require(!game.CanChangeTrial && !Tide(2),"受阻预览仍可切换");
                    break;
                case 31:
                    Require(look.Reading.HasValue && !look.Reading.Value.CanPass &&
                        Mathf.Abs(look.Reading.Value.AvailableHeadroom-.87f)<.0001f &&
                        view.trail.enabled && choice.GetValue(game)==null,"拒航丢失净高或轨迹");
                    Call("CancelGesture");
                    Require(Begin(-1,center),"高水位拾取"); Drag(-1,Vector2.up*1.5f,true);
                    Require(voyage.Current.Equals(state) && Tide(4),"拒航开闸、放鲸或扣步"); break;
                case 32: CheckTide(-1.04f); Aim("U"); break;
                case 33:
                    Require(look.Reading.HasValue && !look.Reading.Value.CanPass &&
                        Mathf.Abs(look.Reading.Value.AvailableDepth-.16f)<.0001f &&
                        Mathf.Abs(view.trail.GetPosition(1).y+.985f)<.0001f,"水深或航线位置");
                    Call("CancelGesture"); Require(Tide(2),"临界水位"); break;
                case 34:
                    CheckTide(.03f); Aim("U"); break;
                case 35:
                    Require(look.Reading.HasValue && look.Reading.Value.CanPass &&
                        Mathf.Abs(look.Reading.Value.AvailableHeadroom-.89f)<.0001f,"临界不可通过");
                    Call("CancelGesture");
                    Require(Begin(17,center),"临界拾取"); Drag(17,Vector2.up*1.5f,true); break;
                case 36:
                    Require(state.node=="BRIDGE" && state.whale && state.gate && state.left==1,"未放鲸");
                    voyage.Undo(); Call("Restore"); Require(Tide(0),"退出试航"); break;
                case 37:
                    CheckTide(0);
                    Require(state.node=="GATE" && !state.whale && !state.gate && state.left==2 &&
                        voyage.Bridge==null,"撤销或默认规则未恢复");
                    voyage.Bridge=HarborBridge.Trial(.05f);
                    Require(!Tide(4),"覆盖了编辑器配置"); break;
                case 38: Aim("U"); break;
                case 39:
                    Require(look.Reading.HasValue && !look.Reading.Value.CanPass,"编辑器配置未生效");
                    voyage.Bridge=null; break;
                case 40:
                    CheckTide(0);
                    Require(game.CanChangeTrial && !look.Reading.HasValue && !view.trail.enabled &&
                        state.left==2 && !state.whale,"关闭试航窗口后残留预览");
                    Debug.Log("A04_OK gate, four tides, preview lock, blocked, release, undo, editor detach");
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
