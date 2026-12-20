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
        r.Reset(0);
        foreach(int n in new[]{1,16,31,46,61}) Check(r.Call(0,n));
        Check(r.Winner==0);
        for (int w=0;w<Race.Horses;w++)
        {
            int id=w+1;
            r.Reset(id);
            Check(!r.Call(id,0) && !r.Call(id,76) && !r.Call(id-1,1));
            // Hold one row back, varying which row completes the column.
            int missing=w%5;
            for(int row=0;row<5;row++)
            {
                if(row==missing) continue;
                for(int i=0;i<15;i++)
                {
                    int ball=15*row+i+1;
                    Check(r.Call(id,ball) && !r.Call(id,ball) && r.Winner<0);
                    Check(r.Count(i)==row+(row<missing ? 1 : 0));
                }
            }
            r.Reset(id);
            Check(r.Call(id,15*missing+w+1) && r.Winner==w && r.Count(w)==5);
            Check(!r.Call(id,15*missing+1+(w+1)%15) && r.Winner==w);
        }
        r = new Race();
        for (int t=0;t<36000;t++)
        {
            DemoCalls.Tick(r,t);
            Check(r.Winner==(t%2400<1260 ? -1 : DemoCalls.WinnerFor(t/2400)));
        }
        // Compare shuffled calls against an independent row-by-row board scan.
        var random = new System.Random(912);
        var balls = new int[75];
        var seen = new bool[76];
        for(int id=100;id<600;id++)
        {
            r.Reset(id);
            System.Array.Clear(seen,0,seen.Length);
            for(int i=0;i<75;i++) balls[i]=i+1;
            for(int i=74;i>=0 && r.Winner<0;i--)
            {
                int j=random.Next(i+1);
                int ball=balls[j];
                balls[j]=balls[i];
                seen[ball]=true;
                Check(r.Call(id,ball) && !r.Call(id,ball));
                int expected=-1;
                for(int h=1;h<=15;h++)
                    if(seen[h] && seen[h+15] && seen[h+30] && seen[h+45] && seen[h+60]) expected=h-1;
                Check(r.Winner==expected);
            }
            Check(r.Winner>=0);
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
