using System;
using UnityEngine;

// Only enabled by -raceBenchmark. Force a real draw even with the window hidden.
// No screenshots, pixel readbacks or file writes inside the measurement loop.
public sealed class FrameProbe
{
    readonly Camera view;
    readonly double[] intervals = new double[10000];
    readonly int fps;
    double start, previous;
    int count, late;

    public FrameProbe(Camera camera, int target)
    {
        view = camera;
        fps = target;
        view.enabled = false;
        view.targetTexture = new RenderTexture(target==30 ? 1280 : 1920, target==30 ? 720 : 1080, 24);
    }

    public void Draw()
    {
        view.Render();
        double now = Time.realtimeSinceStartupAsDouble;
        if(Time.timeAsDouble<3) return;
        if(previous==0) { start = previous = now; return; }
        double ms = (now-previous)*1000;
        previous = now;
        intervals[count++] = ms;
        if(ms>1500.0/fps) late++;
        if(now-start<38 && count<intervals.Length) return;
        Array.Sort(intervals,0,count);
        double P(double q) => intervals[(int)Math.Ceiling(count*q)-1];
        Debug.Log(FormattableString.Invariant($"BENCH {view.targetTexture.width}x{view.targetTexture.height} cap={fps} samples={count} seconds={now-start:F3} fps={count/(now-start):F2} p50_ms={P(.5):F3} p95_ms={P(.95):F3} p99_ms={P(.99):F3} max_ms={P(1):F3} late={late}"));
        Application.Quit(now-start>=38 ? 0 : 4);
    }
}
