using UnityEngine;

public sealed class CameraDirector
{
    public enum Shot { Tracking, Bend, Finish }
    public Shot Current { get; private set; }
    double lastSwitch = -1000;
    float fromBend, fromFinish, bend, finish;
    readonly Camera camera;
    public readonly int[] Order = new int[Race.Horses];
    readonly float[] velocity = new float[Race.Horses];
    readonly double[] position = new double[Race.Horses];
    float previousSize;
    Vector2 previousMid;
    double previousTick;
    public int Leader => Order[0];

    public double Rank(Pack pack, double alpha)
    {
        // Unwrapped distance preserves order as the leaders cross the lap seam.
        for(int i=0;i<Order.Length;i++)
        {
            position[i]=pack.Sample(i,alpha);
            velocity[i]=(float)pack.Speed(i);
            int j=i;
            while(j>0 && position[Order[j-1]]<position[i])
            {
                Order[j]=Order[j-1];
                j--;
            }
            Order[j]=i;
        }
        return position[Leader];
    }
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
        float yaw = Mathf.Lerp(25,15,bend)*(1-finish);
        float elevation = Mathf.Lerp(46+6*bend,53,finish);
        var inward = Vector3.Cross(tangent,Vector3.up);
        var horizontal = Quaternion.AngleAxis(yaw,Vector3.up)*inward;
        var rotation = Quaternion.LookRotation(horizontal)*Quaternion.Euler(elevation,0,0);
        var right = rotation*Vector3.right;
        var up = rotation*Vector3.up;
        var forward = rotation*Vector3.forward;
        var origin = Broadcast.Track(center);
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        Vector2 requiredLow = low, requiredHigh = high;
        // Keep the front group fully framed. Progressively release distant runners
        // instead of snapping the view whenever third and fourth swap places.
        for(int i=0;i<runners.Length;i++)
        {
            var runner = runners[i];
            var delta = runner.position + Vector3.up*1.08f + runner.forward*.19f - origin;
            var point = new Vector2(Vector3.Dot(right,delta),Vector3.Dot(up,delta));
            var radius = new Vector2(Extent(right,runner),Extent(up,runner));
            float behind = (float)(position[Leader]-position[i]);
            if(behind<=4.5f)
            {
                requiredLow=Vector2.Min(requiredLow,point-radius);
                requiredHigh=Vector2.Max(requiredHigh,point+radius);
            }
            // Make room before a fast challenger reaches the front group.
            float closing = Mathf.Clamp(velocity[i]-velocity[Leader],0,5);
            float release = Mathf.Max(0,behind-4.5f-.42f*closing)*1.55f;
            low = Vector2.Min(low,point-radius+Vector2.one*release);
            high = Vector2.Max(high,point+radius-Vector2.one*release);
        }
        float dt = (float)((tick-previousTick)/Pack.Hz);
        float ease = previousSize==0 ? 1 : 1-Mathf.Exp(-3.8f*dt);
        Vector2 mid = Vector2.Lerp(previousMid,(high+low)*.5f,ease);
        // Expand immediately when needed, then ease back toward the front group.
        var half = Vector2.Max(high-mid,mid-low);
        float needed = Mathf.Max(4.7f,Mathf.Max(half.y/.716f,half.x/(camera.aspect*.78f)));
        var requiredHalf = Vector2.Max(requiredHigh-mid,mid-requiredLow);
        float minimum = Mathf.Max(requiredHalf.y/.73f,requiredHalf.x/(camera.aspect*.79f));
        float rate = needed>previousSize ? 1-Mathf.Exp(-9*dt) : ease*.6f;
        float size = previousSize==0 ? needed : Mathf.Max(minimum,Mathf.Lerp(previousSize,needed,rate));
        previousTick=tick;
        previousSize=size;
        previousMid=mid;
        camera.orthographicSize = size;
        var aim = origin + right*(mid.x+.10f*size) + up*(mid.y-.03f*size);
        camera.transform.SetPositionAndRotation(aim-forward*32,rotation);
    }

    static float Extent(Vector3 axis, Transform runner) =>
        1.30f*Mathf.Abs(Vector3.Dot(axis,runner.forward)) +
        .37f*Mathf.Abs(Vector3.Dot(axis,runner.right)) + 1.1f*Mathf.Abs(axis.y);
}
