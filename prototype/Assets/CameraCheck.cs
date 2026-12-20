using UnityEngine;
using System;

public sealed class CameraCheck
{
    readonly Vector2[] badges = new Vector2[Race.Horses];
    float minBadge = float.MaxValue, maxZoom, previousSize;
    int frames, finishes, cropped, swaps, lastLeader=-1;
    bool trailed, returned, passed=true;
    CameraDirector.Shot last;
    int changed = -1000;
    int shots, delayed, immediate;

    public void Inspect(Camera camera, Transform[] horses, Demo demo, CameraDirector director, TextMesh[] labels, bool stripe)
    {
        int tick = demo.Pack.Tick;
        frames++;
        shots |= 1<<(int)director.Current;
        var active=demo.Plan;
        Check(stripe==(active!=null && tick>=active.RevealTick),"stripe timing",tick);
        if(active!=null && tick==active.LockTick+1)
        {
            if(stripe) immediate++;
            else delayed++;
        }
        if(last!=director.Current)
        {
            if(last<=CameraDirector.Shot.Chase && director.Current<=CameraDirector.Shot.Chase)
                Check(tick-changed>=4*Pack.Hz,"rapid shot",tick);
            changed = tick;
            last = director.Current;
        }
        if(previousSize>0 && !director.Cut) maxZoom=Mathf.Max(maxZoom,Mathf.Abs(camera.orthographicSize/previousSize-1));
        previousSize=camera.orthographicSize;
        Vector2 Pixel(Vector3 world) => Vector2.Scale(camera.WorldToViewportPoint(world),new Vector2(1280,720));
        int leader = director.Leader;
        if(lastLeader!=leader) swaps++;
        lastLeader=leader;
        int visible=0;
        bool crop=false;
        for(int i=0;i<Race.Horses;i++)
        {
            var h = horses[i];
            double gap = demo.Pack.Distance(leader)-demo.Pack.Distance(i);
            Check(gap>=0,"leader order",tick);
            if(director.CloseUp ? i==active.Winner : gap<=4.5)
            {
                for(int k=0;k<8;k++)
                {
                    var p=Pixel(h.TransformPoint(new Vector3((k&1)==0?-.37f:.37f,(k&2)==0?0:2.17f,(k&4)==0?-1.1f:1.46f)));
                    Check(p.x>0 && p.x<1280 && p.y>75 && p.y<658,"front group clipped",tick);
                }
            }
            var body = Pixel(h.position+Vector3.up);
            if(body.x<0 || body.x>1280 || body.y<75 || body.y>658)
            {
                crop=true;
                if(demo.Race.Id==0 && i==0 && gap>8) trailed=true;
            }
            bool shown=labels[i].gameObject.activeInHierarchy;
            Check(i!=leader || shown,"leader number hidden",tick);
            if(!shown) continue;
            if(demo.Race.Id==0 && i==0 && trailed && leader==0 && demo.Race.Winner<0) returned=true;
            var badge=Pixel(labels[i].transform.position);
            Check(badge.y>95 && badge.y<638 && badge.x>22 && badge.x<1258,"badge clipped",tick);
            for(int j=0;j<visible;j++)
            {
                var d=badge-badges[j];
                minBadge=Mathf.Min(minBadge,Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y)));
            }
            badges[visible++]=badge;
        }
        if(crop) cropped++;
        var plan=demo.Plan;
        if(stripe && plan.WinnerTick-tick<=81 && tick<=plan.WinnerTick)
        {
            var line=Pixel(Broadcast.Track((float)(plan.Gate%Pack.Lap),Broadcast.Lane(plan.Winner)));
            Check(line.x>10 && line.x<1270,"stripe offscreen",tick);
        }
        if(plan==null || tick!=(int)Math.Ceiling(plan.WinnerTick)) return;
        finishes++;
        Check(director.Current==CameraDirector.Shot.Finish && leader==plan.Winner,"finish framing",tick);
        for(int i=0;i<Race.Horses;i++)
        {
            var nose = Pixel(horses[i].TransformPoint(new Vector3(0,1.7f,1.46f)));
            var gate = Pixel(Broadcast.Track((float)(plan.Gate%Pack.Lap),Broadcast.Lane(i)));
            Check(i==plan.Winner ? nose.x>=gate.x-.1f : nose.x<gate.x,"false visual winner",tick);
        }
    }

    void Check(bool ok,string reason,int tick)
    {
        if(!ok && passed) Debug.LogError($"Camera {reason} at {tick}");
        passed &= ok;
    }

    public bool Report()
    {
        Debug.Log($"Camera shots {shots}, immediate {immediate}, delayed {delayed}");
        Debug.Log($"Camera frames {frames}, finishes {finishes}, min badge spacing {minBadge:F1}, peak zoom step {maxZoom:P2}, cropped {cropped}, swaps {swaps}, trailed {trailed}, returned {returned}");
        return shots==511 && delayed>0 && immediate>0 && passed && finishes==Race.Horses && minBadge>=42 && cropped>0 && swaps>15 && maxZoom<.05f && returned;
    }
}
