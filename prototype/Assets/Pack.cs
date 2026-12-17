using System;

// Centreline metres. Wrapping belongs only in the track sampler.
public sealed class Pack
{
    public const int Hz = 60;
    public const double Lap = 160 + 44 * Math.PI;
    readonly double damping, start, cruise, gap, step, blend;
    readonly int seed;
    readonly double[] goal = new double[5], first = new double[5], second = new double[5];
    readonly double[] offset = new double[5], previous = new double[5];
    public int Tick { get; private set; }

    public Pack(int seed = 173, double cruise = 14, double gap = 2.5,
                double maxCorrection = 3, double dampingSeconds = .36, double start = 10)
    {
        if (!(cruise > maxCorrection && maxCorrection > 0 && gap > 0 && dampingSeconds > 0))
            throw new ArgumentOutOfRangeException(nameof(cruise), "Require positive tuning and cruise above correction");
        damping = dampingSeconds;
        this.start = start;
        this.seed = seed;
        this.cruise = cruise;
        this.gap = gap;
        step = maxCorrection / Hz;
        blend = 1 - Math.Exp(-1 / (Hz * dampingSeconds));
        for (int i=0; i<5; i++) previous[i] = start;
    }

    public double Distance(int i) => start + Tick * cruise / Hz + offset[i];
    public double Sample(int i, double alpha) => previous[i] + alpha * (Distance(i) - previous[i]);
    public double Speed(int i) => (Distance(i) - previous[i]) * Hz;

    public Pack Snapshot()
    {
        var copy = new Pack(seed, cruise, gap, step * Hz, damping, start);
        copy.Tick = Tick;
        Array.Copy(goal, copy.goal, 5);
        Array.Copy(first, copy.first, 5);
        Array.Copy(second, copy.second, 5);
        Array.Copy(offset, copy.offset, 5);
        Array.Copy(previous, copy.previous, 5);
        return copy;
    }

    public void Advance(Race race)
    {
        int lead = 0;
        for (int i=0; i<5; i++) lead = Math.Max(lead, race.Count(i));
        for (int i=0; i<5; i++)
        {
            previous[i] = Distance(i);
            double phase = seed * .731 + race.Id * 2.17 + i * 2.4;
            double wave = .78 * Math.Sin(Tick * (.71 + .06*i) / Hz + phase);
            double target = gap * (race.Count(i) - lead) + wave;
            // Keep the same integrator through lock. Tighten the field behind the winner.
            if (race.Winner >= 0)
                target = i == race.Winner ? 0 : -2.7 - 1.15 * (4 - race.Count(i)) + .6 * wave;
            // A slew limit bounds speed. Cascaded filters soften acceleration and jerk
            // without overshoot on a burst or jumping on the next simulated race.
            goal[i] += Math.Max(-step, Math.Min(step, target - goal[i]));
            first[i] += blend * (goal[i] - first[i]);
            second[i] += blend * (first[i] - second[i]);
            offset[i] += blend * (second[i] - offset[i]);
        }
        Tick++;
    }
}
