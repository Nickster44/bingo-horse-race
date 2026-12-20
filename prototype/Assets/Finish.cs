using System;

// Gate distances are unwrapped. The roots must be on the straight at nose contact.
public sealed class Finish
{
    public const double Nose = 1.46, First = 20, Last = 60, Spacing = Pack.Lap/2;
    public const double MinApproach = 4, MinMargin = 1.3;
    public readonly double Gate;
    public readonly int LockTick, Winner;
    readonly double[] crossings = new double[Race.Horses];
    public double Crossing(int i) => crossings[i];
    public double WinnerTick => crossings[Winner];
    public int ResetTick => (int)Math.Ceiling(WinnerTick) + 5 * Pack.Hz;

    Finish(double gate, int tick, int winner)
    {
        Gate = gate;
        LockTick = tick;
        Winner = winner;
    }

    public static Finish Plan(Race race, Pack live)
    {
        if (race.Winner < 0) return null;
        var pack = live.Snapshot();
        double front = double.NegativeInfinity;
        for (int i=0;i<Race.Horses;i++) front = Math.Max(front, pack.Distance(i)+Nose);
        double half = Spacing * Math.Floor(front / Spacing);
        // Simulate only the locked state. No subsequent calls can alter these trajectories.
        for (int attempt=0;attempt<8;attempt++)
        {
            double gate = half + (attempt/2)*Spacing + (attempt%2==0 ? First : Last);
            if (gate<=front) continue;
            var plan = new Finish(gate, live.Tick, race.Winner);
            int remaining = Race.Horses;
            bool safe = true;
            while (remaining>0)
            {
                if (pack.Tick-live.Tick >= 60*Pack.Hz) return null;
                pack.Advance(race);
                for (int i=0;i<Race.Horses;i++)
                {
                    if (plan.crossings[i]!=0 || pack.Distance(i)+Nose<gate) continue;
                    double before = pack.Sample(i,0);
                    double alpha = (gate-Nose-before)/(pack.Distance(i)-before);
                    double tick = pack.Tick-1+alpha;
                    plan.crossings[i] = tick;
                    remaining--;
                    if (i!=race.Winner) continue;
                    if (tick-live.Tick < MinApproach*Pack.Hz) safe=false;
                    for (int j=0;j<Race.Horses;j++)
                        if (i!=j && gate-Nose-pack.Sample(j,alpha)<MinMargin) safe=false;
                }
            }
            if (safe) return plan;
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
