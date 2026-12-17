using System;

public sealed class Race
{
    public const string Letters = "BINGO";
    public int Id { get; private set; } = -1;
    public int Winner { get; private set; } = -1;
    public int Last { get; private set; }
    readonly bool[] seen = new bool[76];
    readonly int[] counts = new int[5];
    public int Count(int lane) => counts[lane];

    public void Reset(int id)
    {
        if (id <= Id) return; // Monotonic IDs in the simulator only.
        Id = id;
        Winner = -1;
        Last = 0;
        Array.Clear(seen, 0, seen.Length);
        Array.Clear(counts, 0, counts.Length);
    }

    public bool Call(int id, int ball)
    {
        if (Id < 0 || Id != id || Winner >= 0 || ball < 1 || ball > 75 || seen[ball]) return false;
        seen[ball] = true;
        Last = ball;
        int lane = (ball - 1) / 15;
        if (++counts[lane] == 5) Winner = lane;
        return true;
    }
}

public static class DemoCalls
{
    static readonly int[] sequence = {1,16,31,46,61,32,17,62,33,2,47,18,34,19,35};
    public static void Tick(Race race, int tick)
    {
        Emit(race, tick / 2400, tick % 2400);
    }

    public static void Emit(Race race, int id, int local)
    {
        race.Reset(id);

        if (local % 90 != 0 || local / 90 >= sequence.Length) return;
        int ball = sequence[local / 90];
        race.Call(id, 1 + (ball - 1 + 15 * (id % 5)) % 75);
    }
}
