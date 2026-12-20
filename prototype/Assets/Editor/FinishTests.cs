using System;
using System.Collections.Generic;
using UnityEngine;

public static class FinishTests
{
    static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception("Finish: "+reason);
    }

    static double Sweep(int w, double nose, bool burst)
    {
        var race = new Race();
        race.Reset(0);
        var pack = new Pack(start:nose-Finish.Nose-(burst ? 140 : 0));
        if (burst)
        {
            for(int n=1;n<=4;n++) race.Call(0,1+(w+1)%Race.Horses+15*(n-1));
            for(int t=0;t<600;t++) pack.Advance(race);
        }
        for(int n=1;n<=5;n++) race.Call(0,1+w+15*(n-1));
        int tick = pack.Tick;
        var plan = Finish.Plan(race,pack);
        Check(plan!=null && pack.Tick==tick && plan.Winner==w,"lock");
        double[] speed = new double[Race.Horses];
        for(int i=0;i<Race.Horses;i++) speed[i] = tick==0 ? 14 : pack.Speed(i);
        double start = Math.Floor(plan.Gate/Finish.Spacing)*Finish.Spacing;
        Check(plan.Gate-start>=Finish.Nose && plan.Gate-start<=79,"stripe off straight");
        Check(plan.RevealTick>=tick && plan.WinnerTick-plan.RevealTick>=45,"reveal timing");
        bool revealed=false;
        int crossed = 0;
        while(crossed<Race.Horses)
        {
            double front=pack.Distance(0);
            for(int h=1;h<Race.Horses;h++) front=Math.Max(front,pack.Distance(h));
            if(!revealed && front>=start)
            {
                Check(plan.RevealTick==pack.Tick && front<start+80,"late or curved reveal");
                revealed=true;
            }
            if(pack.Tick>=tick+81 && pack.Tick<plan.WinnerTick)
            {
                double root=pack.Distance(w);
                bool possible=root%Finish.Spacing<=79-Finish.Nose &&
                    (Math.Floor(root/Finish.Spacing)==Math.Floor((nose-Finish.Nose)/Finish.Spacing)
                    || pack.Tick>=plan.RevealTick+81);
                for(int j=0;j<Race.Horses;j++)
                    if(j!=w && root-pack.Distance(j)<1.3) possible=false;
                Check(!possible,"missed earlier finish");
            }
            pack.Advance(race);
            Check(pack.Tick-tick<900,"timeout");
            for(int i=0;i<Race.Horses;i++)
            {
                double v = pack.Speed(i);
                Check(v>0 && Math.Abs(v-speed[i])<.30,"velocity discontinuity");
                speed[i]=v;
                double noseNow = pack.Distance(i)+Finish.Nose;
                if(noseNow<plan.Gate || pack.Sample(i,0)+Finish.Nose>=plan.Gate) continue;
                double actual = pack.Tick-(noseNow-plan.Gate)*Pack.Hz/v;
                Check(Math.Abs(actual-plan.Crossing(i))<1e-6,"forecast drift");
                if(i==w)
                {
                    Check(revealed && actual>=plan.RevealTick+45-1e-6,"too soon");
                    for(int j=0;j<Race.Horses;j++)
                        if(j!=w) Check(plan.Gate-Finish.Nose-pack.Sample(j,actual-pack.Tick+1)>=1.299999,"margin");
                }
                else Check(actual>plan.WinnerTick,"wrong winner");
                crossed++;
            }
        }
        if(!burst)
        {
            double local=(nose-Finish.Nose+Pack.Lap)%Finish.Spacing;
            if(local<59) Check(plan.RevealTick==tick && plan.WinnerTick-tick<=90,"straight delay");
            if(local>=80) Check(plan.WinnerTick-plan.RevealTick==81,"curve delay");
        }
        return (plan.WinnerTick-tick)/Pack.Hz;
    }

    public static void Run()
    {
        var delays = new List<double>();
        for(int w=0;w<Race.Horses;w++)
        {
            for(int m=0;m<Pack.Lap;m++) delays.Add(Sweep(w,m,false));
            foreach(double gate in new[]{Finish.Nose,80+Finish.Nose,Finish.Nose+Finish.Spacing,80+Finish.Nose+Finish.Spacing})
                foreach(double dx in new[]{-.01,0,.01}) delays.Add(Sweep(w,gate+dx,false));
            for(int m=0;m<Pack.Lap;m+=10) delays.Add(Sweep(w,m,true));
        }
        delays.Sort();
        var demo = new Demo();
        for(int id=0;id<Race.Horses;id++)
        {
            while(demo.Plan==null && demo.Pack.Tick<45000) demo.Advance();
            var plan = demo.Plan;
            Check(plan!=null && plan.Winner==DemoCalls.WinnerFor(id),"rotation");
            while(demo.Pack.Tick<plan.ResetTick) demo.Advance();
            Check(demo.Race.Id==id && demo.Pack.Tick-plan.WinnerTick>=300,"hold");
            demo.Advance();
            Check(demo.Race.Id==id+1 && demo.Plan==null && demo.Race.Winner<0,"reset");
        }
        for(int t=0;t<1270;t++) demo.Advance();
        demo.Reset(Race.Horses);
        Check(demo.Plan!=null,"duplicate reset");
        demo.Reset(Race.Horses+1);
        Check(demo.Plan==null && demo.Race.Winner<0,"cancel");
        Debug.Log($"Finish passed: {delays.Count} cases, median {delays[delays.Count/2]:F3}s, max {delays[delays.Count-1]:F3}s, over 12s {delays.FindAll(d=>d>12).Count}");
    }
}
