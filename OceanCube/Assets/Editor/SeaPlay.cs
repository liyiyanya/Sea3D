using UnityEditor;
using UnityEngine;

// 仅由命令行显式启动，手动打开工程不会触发测试或退出。
[InitializeOnLoad]
public static class SeaPlay
{
    const string Flag = "OceanCube.CheckPlay";
    static int frames;
    static bool failed;
    static SeaPlay()
    {
        if (SessionState.GetBool(Flag,false)) Listen();
    }

    public static void Run()
    {
        SeaSetup.Verify();
        SessionState.SetBool(Flag,true);
        Listen();
        EditorApplication.EnterPlaymode();
    }

    static void Listen()
    {
        Application.logMessageReceived += (message,stack,type) => {
            if (type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true;
        };
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount<5 || ++frames<15) return;
        EditorApplication.update -= Tick;
        var game=Object.FindObjectOfType<OceanGame>();
        bool ok=!failed && game && game.view && game.view.lens.isActiveAndEnabled &&
            game.view.water.sharedMesh && game.view.water.sharedMesh.vertexCount==8 &&
            (game.view.ship.position-SeaView.Port("PORT")).magnitude<.2f;
        SessionState.SetBool(Flag,false);
        Debug.Log(ok?"SEA_OK play":"SEA_PLAY_FAILED");
        EditorApplication.Exit(ok?0:1);
    }
}
