using System;

// Gate distances are unwrapped. The roots must be on the straight at nose contact.
public sealed class Finish
{
    public const double Nose = 1.46, Spacing = Pack.Lap/2;
    public const double Straight = 80, MinMargin = 1.3;
    public const int RunIn = 81, ShortRun = 45; // 1.35 s normally, 0.75 s near a bend.
    public readonly int RevealTick;
    public readonly double Gate;
    public readonly int LockTick, Winner;
    readonly double[] crossings = new double[Race.Horses];
    public double Crossing(int i) => crossings[i];
    public double WinnerTick => crossings[Winner];
    public int ResetTick => (int)Math.Ceiling(WinnerTick) + 5 * Pack.Hz;

    Finish(double gate, int tick, int winner, int reveal)
    {
        RevealTick = reveal;
        Gate = gate;
        LockTick = tick;
        Winner = winner;
    }

    public static Finish Plan(Race race, Pack live)
    {
        if (race.Winner < 0) return null;
        var pack = live.Snapshot();
        int reveal = -1;
        double section = double.NaN;
        // Search in time order. A gate at the predicted nose position is safe if
        // all other noses are behind it, since every trajectory moves forward.
        while(pack.Tick-live.Tick < 60*Pack.Hz)
        {
            double front = pack.Distance(0);
            for(int i=1;i<Race.Horses;i++) front=Math.Max(front,pack.Distance(i));
            double start = Spacing*Math.Floor(front/Spacing);
            if(start!=section)
            {
                reveal=pack.Tick;
                section=start;
            }
            double gate=pack.Distance(race.Winner)+Nose;
            double remaining=start+Straight-1-gate;
            int elapsed=pack.Tick-reveal;
            bool nearEnd=remaining < (RunIn-elapsed)*pack.Speed(race.Winner)/Pack.Hz;
            if(remaining>=0 && gate>=start+Nose && elapsed>=ShortRun && (elapsed>=RunIn || nearEnd))
            {
                bool clear=true;
                for(int i=0;i<Race.Horses;i++)
                    if(i!=race.Winner && gate-pack.Distance(i)-Nose<MinMargin) clear=false;
                if(clear)
                {
                    var plan=new Finish(gate,live.Tick,race.Winner,reveal);
                    plan.crossings[race.Winner]=pack.Tick;
                    int left=Race.Horses-1;
                    while(left>0 && pack.Tick-live.Tick<60*Pack.Hz)
                    {
                        pack.Advance(race);
                        for(int i=0;i<Race.Horses;i++)
                        {
                            if(plan.crossings[i]!=0 || pack.Distance(i)+Nose<gate) continue;
                            double before=pack.Sample(i,0);
                            plan.crossings[i]=pack.Tick-1+(gate-Nose-before)/(pack.Distance(i)-before);
                            left--;
                        }
                    }
                    return left==0 ? plan : null;
                }
            }
            pack.Advance(race);
        }
        return null;
    }
}

public sealed class Demo
{
    public readonly Race Race = new Race();
    public readonly Pack Pack = new Pack();
    public Finish Plan { get; private set; }
    int start, retry;

    public void Reset(int id)
    {
        if (id <= Race.Id) return;
        Race.Reset(id);
        start = retry = Pack.Tick;
        Plan = null;
    }

    public void Advance()
    {
        if (Race.Id<0 || (Plan!=null && Pack.Tick>=Plan.ResetTick)) Reset(Race.Id+1);
        DemoCalls.Emit(Race,Race.Id,Pack.Tick-start);
        if (Race.Winner>=0 && Plan==null && Pack.Tick>=retry)
        {
            Plan = Finish.Plan(Race,Pack);
            retry = Pack.Tick + Pack.Hz;
        }
        Pack.Advance(Race);
    }
}
