using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Export
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Race regression failed");
    }

    public static void Test()
    {
        var r = new Race();
        for (int w = 0; w < 5; w++)
        {
            r.Reset(w);
            Check(!r.Call(w, 0) && !r.Call(w, 76) && !r.Call(w-1, 1));
            for (int i = 0; i < 5; i++)
                foreach (int n in new[]{1,2,3,15})
                {
                    int ball = 15*i+n;
                    Check(r.Call(w,ball) && !r.Call(w,ball) && r.Winner == -1);
                }
            r.Reset(w);
            Check(r.Call(w,15*w+5) && r.Winner == w);
            Check(!r.Call(w,15*((w+1)%5)+5) && r.Winner == w);
        }
        r = new Race();
        for (int t = 0; t < 12000; t++)
        {
            DemoCalls.Tick(r,t);
            Check(r.Winner == (t%2400 < 1260 ? -1 : (2+t/2400)%5));
        }
        MotionTests.Run();
        FinishTests.Run();
        Debug.Log("Race tests passed");
    }

    public static void Build()
    {
        Test();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        new GameObject("Race").AddComponent<Broadcast>();
        const string path = "Assets/Demo.unity";
        Check(EditorSceneManager.SaveScene(scene,path));
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.productName = "Bingo Horse Race Demo";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.runInBackground = true;
        var report = BuildPipeline.BuildPlayer(new[]{path}, "../artifacts/player/Race.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Check(report.summary.result == BuildResult.Succeeded);
    }
}
