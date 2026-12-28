namespace HyruleBelow;

/// The riddles of the puzzle climb (Mode.Puzzles). What each of them is and does: src/Riddles.
internal enum Puzzle : byte { None, Plate, Choir, Watch, Liars, Scale, Follow, Quiz, Bed, Coop, Lights, Easy, DoNot }

internal sealed partial class Storey
{
    /// The riddle this floor is made for; its stairs open by Goal.Trick. None: an ordinary floor.
    public Puzzle Puzzle;

    /// How hard: 0 for the first of its kind in a climb, up to 3.
    public int Hard;

    /// Its ground: nothing else may be put there. (Kind of these tiles; for whoever walks it is firm floor.)
    public const byte Ground = 90;
}

/// Which floor has which riddle, and the hall it is in. Pure logic, the same for the same tower.
internal static class Puzzles
{
    /// The climb that is made now is a puzzle climb. Set as it begins.
    public static bool On { get; set; }

    /// For the tests: this one on every floor of riddles.
    public static Puzzle Only { get; set; }
    public static int OnlyHard { get; set; } = -1;

    /// Where it is played, in room pixels: 192 x 192.
    public const int Left = 160, Top = 176, Size = 192;

    // the floors of a block that are made for a riddle (the 6th has one of the climb's old ones)
    private static readonly int[] s_steps = [1, 3, 8, 9];

    private static (ulong Seed, (Puzzle What, int Hard)[] All) s_deck;

    public static (Puzzle What, int Hard) Of(ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1, at = Array.IndexOf(s_steps, step);
        if (!On || at < 0 || floor is < 1 or > 99)
        {
            return default;
        }
        var deck = s_deck;
        if (deck.All == null || deck.Seed != seed)
        {
            s_deck = deck = (seed, Deal(seed));
        }
        var (what, hard) = deck.All[(floor - 1) / 10 * 4 + at];
        return (Only != Puzzle.None ? Only : what, OnlyHard >= 0 ? OnlyHard : hard);
    }

    // forty floors: the plate that runs comes first, the last one asks about the climb itself, two are jokes, and of the
    // others none comes again before three others were there
    private static (Puzzle, int)[] Deal(ulong seed)
    {
        const int many = 40;
        var r = new Rng(seed, 0, Rng.Purpose("riddles of the climb"));
        var all = new Puzzle[many];
        all[0] = Puzzle.Plate;
        all[many - 1] = Puzzle.Quiz;
        all[r.Range(4, 9)] = Puzzle.DoNot;
        all[r.Range(20, 27)] = Puzzle.Easy;
        var rest = new List<Puzzle>();
        for (int i = 1; i < many - 1; i++)
        {
            if (all[i] != Puzzle.None)
            {
                continue;
            }
            if (rest.Count == 0)
            {
                for (var p = Puzzle.Plate; p <= Puzzle.Lights; p++)
                {
                    rest.Add(p);
                }
            }
            bool Near(Puzzle p)
            {
                for (int k = 1; k <= 3; k++)
                {
                    if (i >= k && all[i - k] == p || i + k < many && all[i + k] == p)
                    {
                        return true;
                    }
                }
                return false;
            }
            var free = rest.Where(p => !Near(p)).ToList();
            all[i] = r.Of(free.Count > 0 ? free : rest);
            rest.Remove(all[i]);
        }
        var seen = new int[(int)Puzzle.DoNot + 1];
        return all.Select(p => (p, Math.Min(3, seen[(int)p]++))).ToArray();
    }

    /// Tiles (left upper of 2 x 2, or of a larger piece) that stand there and never move.
    public static IEnumerable<(int X, int Y, int W, int H)> Stands(Puzzle what) => what switch
    {
        Puzzle.Choir => Enumerable.Range(0, 4).Select(k => (22 + k * 6 - 1, 23, 2, 2)),
        Puzzle.Liars => Enumerable.Range(0, 3).Select(k => (22 + k * 9, 25, 2, 2)),
        Puzzle.Watch => [(31, 32, 2, 2)],
        Puzzle.Scale => [(30, 23, 4, 2)],
        Puzzle.Quiz => [(31, 25, 2, 2)],
        Puzzle.Coop => [(26, 40, 1, 6), (37, 40, 1, 6), (26, 46, 12, 1)],
        _ => [],
    };

    public static Storey Own(ulong seed, int floor, Storeys.Section q)
    {
        var (what, hard) = Of(seed, floor);
        if (what == Puzzle.None)
        {
            return null;
        }
        var s = new Storey { Look = q.Look, Name = "riddle", Puzzle = what, Hard = hard, IsRiddle = true };
        const int y0 = Storeys.Top + 4;
        s.Hall(8, y0, 48, 38, 6).Walls();
        s.Hole(28, y0, 8, 7, true);
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        for (int y = Top / 8; y < (Top + Size) / 8; y++)
        {
            for (int x = Left / 8; x < (Left + Size) / 8; x++)
            {
                s.Kind[y * Storey.N + x] = Storey.Ground;
            }
        }
        foreach (var (x, y, w, h) in Stands(what))
        {
            s.Put(x, y, w, h);
        }
        foreach (int x in new[] { 10, 52 })
        {
            foreach (int y in new[] { y0 + 12, y0 + 27 })
            {
                s.Torches.Add((x, y));
                s.Put(x, y, 2, 2);
            }
        }
        s.Whole(out _);
        return s;
    }
}
