using System;
using UnityEngine;

public static class MotionTests
{
    static void Require(bool ok, int tick, string reason)
    {
        if (!ok) throw new Exception($"Motion at {tick}: {reason}");
    }

    public static void Run()
    {
        var pack = new Pack();
        var race = new Race();
        race.Reset(0);
        double min = 20, max = 0, spread = 0;
        int wraps = 0, swaps = 0;
        bool ahead = false;
        // Horse 1 leads, 2 passes, then all fifteen sit at four for ten simulated minutes.
        for(int t=0;t<37200;t++)
        {
            if(t==0) for(int n=1;n<=3;n++) race.Call(0,1+15*(n-1));
            if(t==600) for(int n=1;n<=4;n++) race.Call(0,2+15*(n-1));
            if(t==1200) for(int i=0;i<Race.Horses;i++) for(int n=1;n<=4;n++) race.Call(0,i+1+15*(n-1));
            pack.Advance(race);
            double front = 0, rear = double.MaxValue;
            for(int i=0;i<Race.Horses;i++)
            {
                double v = pack.Speed(i);
                Require(v>=9.19999 && v<=18.80001,t,"speed");
                min = Math.Min(min,v);
                max = Math.Max(max,v);
                double d = pack.Distance(i);
                front = Math.Max(front,d);
                rear = Math.Min(rear,d);
                Require(pack.Sample(i,.5)>pack.Sample(i,0) && pack.Sample(i,.5)<d,t,"interpolation");
            }
            spread = Math.Max(spread,front-rear);
            Require(front-rear<=19.501 && race.Winner<0,t,"spread or premature lock");
            if(t>=360 && t<600) Require(pack.Distance(0)>pack.Distance(1),t,"1 lead");
            if(t>=960 && t<1200) Require(pack.Distance(1)>pack.Distance(0),t,"2 lead");
            if(t>=1500)
            {
                Require(front-rear<=2.701,t,"tied spread");
                if(ahead != (pack.Distance(0)>pack.Distance(1))) swaps++;
                ahead = pack.Distance(0)>pack.Distance(1);
            }
            if((int)(pack.Distance(0)/Pack.Lap) > (int)(pack.Sample(0,0)/Pack.Lap)) wraps++;
        }
        Require(wraps>25 && swaps>10,pack.Tick,"insufficient wraps or tie changes");
        CompareCadences();
        Debug.Log($"Motion passed: speed {min:F2}-{max:F2} m/s, spread {spread:F2} m, wraps {wraps}, tied 1/2 changes {swaps}");
    }

    static void CompareCadences()
    {
        var slow = new Pack();
        var fast = new Pack();
        var a = new Race();
        var b = new Race();
        for(int frame=1;frame<=36000;frame++)
        {
            DemoCalls.Tick(a,fast.Tick);
            fast.Advance(a);
            for(int i=0;i<Race.Horses;i++) fast.Sample(i,.5);
            if(frame%2!=0) continue;
            while(slow.Tick<frame)
            {
                DemoCalls.Tick(b,slow.Tick);
                slow.Advance(b);
            }
            Require(a.Winner==b.Winner,frame,"replay winner");
            for(int i=0;i<Race.Horses;i++)
                Require(fast.Sample(i,.5)==slow.Sample(i,.5) && fast.Speed(i)==slow.Speed(i),frame,"replay drift");
        }
    }
}
