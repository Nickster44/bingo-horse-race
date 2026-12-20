using System;

// Centreline metres. Wrapping belongs only in the track sampler.
public sealed class Pack
{
    public const int Hz = 60;
    public const double Lap = 160 + 44 * Math.PI;
    readonly double damping, start, cruise, gap, step, blend;
    readonly int seed;
    readonly double[] goal = new double[Race.Horses], first = new double[Race.Horses], second = new double[Race.Horses];
    readonly double[] offset = new double[Race.Horses], previous = new double[Race.Horses];
    public int Tick { get; private set; }

    public Pack(int seed = 173, double cruise = 14, double gap = 4.2,
                double maxCorrection = 4.8, double dampingSeconds = .30, double start = 10)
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
        for (int i=0; i<Race.Horses; i++) previous[i] = start;
    }

    public double Distance(int i) => start + Tick * cruise / Hz + offset[i];
    public double Sample(int i, double alpha) => previous[i] + alpha * (Distance(i) - previous[i]);
    public double Speed(int i) => (Distance(i) - previous[i]) * Hz;

    public Pack Snapshot()
    {
        var copy = new Pack(seed, cruise, gap, step * Hz, damping, start);
        copy.Tick = Tick;
        Array.Copy(goal, copy.goal, Race.Horses);
        Array.Copy(first, copy.first, Race.Horses);
        Array.Copy(second, copy.second, Race.Horses);
        Array.Copy(offset, copy.offset, Race.Horses);
        Array.Copy(previous, copy.previous, Race.Horses);
        return copy;
    }

    public void Advance(Race race)
    {
        int lead = 0;
        for (int i=0; i<Race.Horses; i++) lead = Math.Max(lead, race.Count(i));
        for (int i=0; i<Race.Horses; i++)
        {
            previous[i] = Distance(i);
            double phase = seed * .731 + race.Id * 2.17 + i * 2.4;
            double wave = 1.35 * Math.Sin(Tick * (.71 + .06*i) / Hz + phase);
            double target = gap * (race.Count(i) - lead) + wave;
            // Keep the same integrator through lock. Tighten the field behind the winner.
            if (race.Winner >= 0)
                target = i == race.Winner ? 0 : -3.1 - 3.6 * (4 - race.Count(i)) + .6 * wave;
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
