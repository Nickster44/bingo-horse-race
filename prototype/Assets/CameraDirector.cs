using UnityEngine;

public sealed class CameraDirector
{
    public enum Shot { Tracking, Bend, Finish }
    public Shot Current { get; private set; }
    double lastSwitch = -1000;
    float fromBend, fromFinish, bend, finish;
    readonly Camera camera;
    public CameraDirector(Camera camera) { this.camera = camera; }

    // Use continuous weights across each transition, independent of render cadence.
    public void Frame(Transform[] runners, float center, Vector3 tangent, double tick, Finish plan)
    {
        float local = center % (float)Finish.Spacing;
        bool curve = local>=80;
        float until = plan==null ? float.PositiveInfinity : (float)((plan.WinnerTick-tick)/Pack.Hz);
        bool approaching = until<=2.45f && until>=-1.5f;
        Shot target = approaching ? Shot.Finish : curve ? Shot.Bend : Shot.Tracking;
        bool ordinary = tick-lastSwitch>=4*Pack.Hz && (until>6.45f || until< -1.5f);
        if(target!=Current && (approaching || ordinary || (Current==Shot.Finish && plan==null)))
        {
            fromBend = bend;
            fromFinish = finish;
            Current = target;
            lastSwitch = tick;
            Debug.Log($"Shot {Current} at {tick:F1}");
        }
        float weight = Mathf.SmoothStep(0,1,(float)((tick-lastSwitch)/(2*Pack.Hz)));
        bend = Mathf.Lerp(fromBend,Current==Shot.Bend ? 1 : 0,weight);
        finish = Mathf.Lerp(fromFinish,Current==Shot.Finish ? 1 : 0,weight);
        float yaw = Mathf.Lerp(43,31,bend)*(1-finish);
        float elevation = Mathf.Lerp(39+6*bend,49,finish);
        var inward = Vector3.Cross(tangent,Vector3.up);
        var horizontal = Quaternion.AngleAxis(yaw,Vector3.up)*inward;
        var rotation = Quaternion.LookRotation(horizontal)*Quaternion.Euler(elevation,0,0);
        var right = rotation*Vector3.right;
        var up = rotation*Vector3.up;
        var forward = rotation*Vector3.forward;
        var origin = runners[2].position;
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        // Project conservative boxes for all five silhouettes, including the nose.
        foreach(var runner in runners)
        {
            var delta = runner.position + Vector3.up*1.08f + runner.forward*.19f - origin;
            var point = new Vector2(Vector3.Dot(right,delta),Vector3.Dot(up,delta));
            var radius = new Vector2(Extent(right,runner),Extent(up,runner));
            low = Vector2.Min(low,point-radius);
            high = Vector2.Max(high,point+radius);
        }
        Vector2 mid = (high+low)*.5f;
        Vector2 span = high-low;
        // Leave room for the header and progress row, plus a little space ahead.
        float size = Mathf.Max(4.3f,Mathf.Max(span.y/.735f,span.x/(camera.aspect*.81f))*.5f);
        camera.orthographicSize = size;
        var aim = origin + right*(mid.x+.08f*size) + up*(mid.y-.03f*size);
        camera.transform.SetPositionAndRotation(aim-forward*32,rotation);
    }

    static float Extent(Vector3 axis, Transform runner) =>
        1.30f*Mathf.Abs(Vector3.Dot(axis,runner.forward)) +
        .37f*Mathf.Abs(Vector3.Dot(axis,runner.right)) + 1.1f*Mathf.Abs(axis.y);
}
