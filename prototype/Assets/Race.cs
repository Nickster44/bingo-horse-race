using System;

public sealed class Race
{
    public const int Horses = 15;
    public const string Letters = "BINGO";
    public int Id { get; private set; } = -1;
    public int Winner { get; private set; } = -1;
    public int Last { get; private set; }
    readonly bool[] seen = new bool[76];
    readonly int[] counts = new int[Horses];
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
        int lane = (ball - 1) % Horses;
        if (++counts[lane] == Letters.Length) Winner = lane;
        return true;
    }
}

public static class DemoCalls
{
    // Race zero: #4 opens a lead. #1 gets B1, I16, N31, G46 and O61.
    // Rotate column numbers within each row, visiting all fifteen winners.
    static readonly int[] sequence = {
        4, 22, 10, 19, 2, 13, 34, 1, 37, 25, 6, 17, 12, 49, 39,
        40, 21, 16, 31, 46, 32, 8, 51, 52, 15, 47, 11, 5, 61
    };
    public static int WinnerFor(int id) => (id % Race.Horses)*7 % Race.Horses;
    public static void Tick(Race race, int tick) => Emit(race,tick/2400,tick%2400);

    public static void Emit(Race race, int id, int local)
    {
        race.Reset(id);
        if (local % 45 != 0 || local/45 >= sequence.Length) return;
        int cell = sequence[local/45]-1;
        race.Call(id, 1 + cell/Race.Horses*Race.Horses + (cell+WinnerFor(id))%Race.Horses);
    }
}
