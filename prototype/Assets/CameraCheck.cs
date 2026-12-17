using UnityEngine;
using System;

// Only used in the unattended player capture. Units are 1280 by 720 pixels.
public sealed class CameraCheck
{
    readonly Vector2[] badges = new Vector2[5], heads = new Vector2[5];
    float minBadge = float.MaxValue, minHead = float.MaxValue, maxZoom;
    float previousSize, minClearance=float.MaxValue;
    float totalWidth;
    int frames, finishes;
    public bool Passed { get; private set; } = true;
    CameraDirector.Shot last;
    int changed = -1000;

    public void Inspect(Camera camera, Transform[] horses, Demo demo, CameraDirector.Shot shot)
    {
        int tick = demo.Pack.Tick;
        frames++;
        if(last!=shot)
        {
            Check(tick-changed>=4*Pack.Hz || shot==CameraDirector.Shot.Finish,"rapid shot",tick);
            changed = tick;
            last = shot;
        }
        if(previousSize>0) maxZoom=Mathf.Max(maxZoom,Mathf.Abs(camera.orthographicSize/previousSize-1));
        previousSize=camera.orthographicSize;
        Vector2 Pixel(Vector3 world) => Vector2.Scale(camera.WorldToViewportPoint(world),new Vector2(1280,720));
        float left=1280, right=0;
        for(int i=0;i<5;i++)
        {
            Transform h = horses[i];
            for(int k=0;k<8;k++)
            {
                var p=Pixel(h.TransformPoint(new Vector3((k&1)==0?-.37f:.37f,(k&2)==0?0:2.17f,(k&4)==0?-1.1f:1.46f)));
                left=Mathf.Min(left,p.x);
                right=Mathf.Max(right,p.x);
                Check(p.x>0 && p.x<1280 && p.y>82 && p.y<658,"silhouette clipped",tick);
            }
            var badge = badges[i] = Pixel(h.position+Vector3.up*1.45f)-Vector2.right*48;
            Check(badge.y>104 && badge.y<636 && badge.x>22 && badge.x<1258,"letter clipped",tick);
            heads[i]=Pixel(h.GetChild(4).position);
            for(int j=0;j<i;j++)
            {
                var d = badge-badges[j];
                minBadge = Mathf.Min(minBadge,Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y)));
                minHead = Mathf.Min(minHead,Vector2.Distance(heads[i],heads[j]));
            }
        }
        totalWidth += (right-left)/1280;
        for(int i=0;i<5;i++)
            for(int j=0;j<5;j++)
                if(i!=j) minClearance=Mathf.Min(minClearance,Vector2.Distance(badges[i],heads[j]));
        var plan=demo.Plan;
        if(plan==null || tick!=(int)Math.Ceiling(plan.WinnerTick)) return;
        finishes++;
        Check(shot==CameraDirector.Shot.Finish,"wrong shot",tick);
        for(int i=0;i<5;i++)
        {
            var nose = Pixel(horses[i].TransformPoint(new Vector3(0,1.7f,1.46f)));
            var gate = Pixel(Broadcast.Track((float)(plan.Gate%Pack.Lap),2*(i-2)));
            Check(i==plan.Winner ? nose.x>=gate.x-.1f : nose.x<gate.x,"false visual winner",tick);
        }
    }

    void Check(bool ok,string reason,int tick)
    {
        if(!ok && Passed) Debug.LogError($"Camera {reason} at {tick}");
        Passed &= ok;
    }

    public bool Report()
    {
        Debug.Log($"Camera frames {frames}, finishes {finishes}, min badge spacing {minBadge:F1}, helmet spacing {minHead:F1}, peak zoom step {maxZoom:P2}, badge to other helmet {minClearance:F1}, mean bounds width {totalWidth/frames:P1}");
        return Passed && finishes==5 && minBadge>=44 && minHead>=30 && minClearance>=47 && maxZoom<.02f;
    }
}
