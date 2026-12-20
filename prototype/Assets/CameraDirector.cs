using UnityEngine;

public sealed class CameraDirector
{
    public enum Shot { Sweep, Rail, Overlook, HeadOn, Chase, Approach, Finish, Victory, Pullback }
    static readonly Shot[] rotationOrder = {Shot.Sweep, Shot.Rail, Shot.Overlook, Shot.HeadOn, Shot.Chase};
    public bool CloseUp => Current==Shot.Victory || Current==Shot.Pullback;
    public bool Cut { get; private set; }
    int raceId = -1;
    double started;
    public Shot Current { get; private set; }
    double lastSwitch;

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

    // Cut between separated rigs. Move continuously within each shot, on the
    // simulation clock, so captures and the interactive player share timing.
    public void Frame(Transform[] runners, float center, Vector3 tangent, double tick, Finish plan, int id)
    {
        bool reset = id!=raceId;
        if(reset) { started=tick; raceId=id; }
        float age=(float)((tick-started)/Pack.Hz);
        float until=plan==null ? float.PositiveInfinity : (float)((plan.WinnerTick-tick)/Pack.Hz);
        int slot=(int)(age/4.2f)%5;
        Shot target = rotationOrder[(slot+id%5*2)%rotationOrder.Length];
        if(plan!=null)
        {
            if(until<=-2.95f) target=Shot.Pullback;
            else if(until<=-.68f) target=Shot.Victory;
            else if(until<=1.6f || (plan.WinnerTick-plan.LockTick<=2*Pack.Hz)) target=Shot.Finish;
            else target=Shot.Approach;
        }
        Cut=reset || Current!=target;
        if(Cut)
        {
            Current=target;
            previousSize=0;
            lastSwitch=tick;
            Debug.Log($"Shot {Current} at {tick:F1}");
        }
        float seconds=(float)((tick-lastSwitch)/Pack.Hz);
        float t=Mathf.SmoothStep(0,1,seconds/4.2f);
        float yaw, elevation, floor=4.7f, zoom=1;
        switch(Current)
        {
            case Shot.Rail:
                yaw=Mathf.Lerp(17,-12,t); elevation=16+6*t; floor=3.35f; break;
            case Shot.Overlook:
                yaw=Mathf.Lerp(-28,16,t); elevation=51; zoom=1.22f-.2f*t; break;
            case Shot.HeadOn:
                yaw=Mathf.Lerp(-56,-22,t); elevation=23-9*t; floor=3.4f; break;
            case Shot.Chase:
                yaw=Mathf.Lerp(54,24,t); elevation=21+16*t; floor=3.9f; break;
            case Shot.Approach:
                yaw=Mathf.Lerp(-33,0,t); elevation=29+12*t; break;
            case Shot.Finish:
                yaw=0; elevation=42; floor=4; break;
            case Shot.Victory:
                t=Mathf.SmoothStep(0,1,seconds/2.27f);
                yaw=Mathf.Lerp(-62,-12,t); elevation=11+7*t; floor=2.35f-.4f*t; break;
            case Shot.Pullback:
                t=Mathf.SmoothStep(0,1,seconds/2.05f);
                yaw=Mathf.Lerp(32,58,t); elevation=24+23*t; floor=3.4f+5.5f*t; break;
            default:
                yaw=Mathf.Lerp(38,12,t); elevation=44-15*t; zoom=1.15f-.15f*t; break;
        }
        var inward = Vector3.Cross(tangent,Vector3.up);
        var horizontal = Quaternion.AngleAxis(yaw,Vector3.up)*inward;
        var rotation = Quaternion.LookRotation(horizontal)*Quaternion.Euler(elevation,0,0);
        var right = rotation*Vector3.right;
        var up = rotation*Vector3.up;
        var forward = rotation*Vector3.forward;
        if(CloseUp)
        {
            var focus=runners[plan.Winner].position+Vector3.up*1.12f+right*.18f;
            camera.orthographicSize=floor;
            camera.transform.SetPositionAndRotation(focus-forward*32,rotation);
            return;
        }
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
        if(Current==Shot.Finish && until>0)
        {
            // Reserve space in front of the pack for the line. As the distance
            // closes, let the group retake the frame without changing the axis.
            float gateX=Vector3.Dot(Broadcast.Track((float)(plan.Gate%Pack.Lap))-origin,right);
            high.x=Mathf.Max(high.x,gateX+.6f);
            requiredHigh.x=Mathf.Max(requiredHigh.x,gateX+.6f);
        }
        float dt = (float)((tick-previousTick)/Pack.Hz);
        float ease = previousSize==0 ? 1 : 1-Mathf.Exp(-3.8f*dt);
        Vector2 mid = Vector2.Lerp(previousMid,(high+low)*.5f,ease);
        // Expand immediately when needed, then ease back toward the front group.
        if(Current==Shot.Finish) mid.x=(low.x+high.x)*.5f;
        var half = Vector2.Max(high-mid,mid-low);
        float needed = zoom*Mathf.Max(floor,Mathf.Max(half.y/.716f,half.x/(camera.aspect*.78f)));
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
