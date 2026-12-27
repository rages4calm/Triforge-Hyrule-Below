namespace HyruleBelow;

// What the belts and the ice need to know of a storey.
internal sealed partial class Storey
{
    /// Kinds of tiles (Storey.Kind) that never fall but are no firm ground either: on a belt, on ice.
    public const byte Belt = 8, Frozen = 9;

    /// A belt in the floor (tiles). Way: where it runs, in the game's own order: 0 north, 1 south, 2 west, 3 east.
    /// Open: it runs to an edge, and carries over it.
    public readonly record struct Band(int X, int Y, int W, int H, int Way, bool Open)
    {
        public bool Flat => Way >= 2;
        public int Long => Flat ? W : H;
        public int Broad => Flat ? H : W;
    }

    public readonly List<Band> Bands = new();

    /// By tile of a belt, and of the lip where one ends at an edge: its way.
    public readonly Dictionary<int, int> Runs = new();

    /// How much faster than the game's own belts (half a pixel in a frame) these run.
    public float Haste;

    /// The belts' colours, once they were drawn: made from the floor's own.
    public uint[] BeltInk;

    /// What a tile of a trick does by the game's own rules (its number for it); 0: nothing.
    public byte Carries(int tile) => Kind[tile] switch
    {
        Belt when Runs.TryGetValue(tile, out int way) => (byte)(0x68 + way),
        Frozen => 0x0e,
        _ => 0,
    };
}

// Block 6: belts in the floor. Whole bands, four to eight tiles broad (two on a narrow way), from one end of a free stretch to the other. Some help
// him along, some work against him, some end at an edge. He walks three times as fast as the slow ones and twice as fast as
// the quick ones: he can always get off.
internal static partial class TrickPlan
{
    private const int Gap = 2;   // firm ground between two belts

    private static bool BeltsFit(Storey s, ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1;
        var r = new Rng(seed, floor, Rng.Purpose("belts") - 977 * s.Foes.Count - s.Pots.Count);
        // how many, how many of them to an edge, and how many at least
        var (many, edges, least) = step switch { 1 => (3, 1, 2), 2 => (4, 2, 2), 7 => (5, 2, 3), 8 => (8, 6, 3), _ => (6, 3, 3) };
        s.Haste = step switch { 1 => 0, 2 => .1f, _ => .25f };
        var free = Quiet(s, 2);
        bool Open(int x, int y) => s.At(x, y) is Storey.Pit or Storey.Air;
        var lip = new bool[N * N];
        int ground = 0;
        for (int t = 0; t < N * N; t++)
        {
            ground += s.M[t] == Storey.Floor ? 1 : 0;
            for (int k = 0; k < 9 && free[t] && !lip[t]; k++)
            {
                lip[t] = Open(t % N + k % 3 - 1, t / N + k / 3 - 1);
            }
        }
        var way = Way(s.Stand, (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999);
        if (way == null)
        {
            return false;
        }
        var on = Along(way, 4);
        // every free stretch, flat and upright, in every breadth
        var all = new List<(Storey.Band Band, int Worth)>();
        foreach (bool flat in new[] { true, false })
        {
            foreach (int broad in new[] { 8, 6, 4, 2 })
            {
                for (int line = 0; line + broad <= N; line++)
                {
                    // (a thin one only where there is no room for more: on a bridge)
                    bool Beside(int at) => broad == 2 && (line > 0 && Bare(at, line - 1) || line + broad < N && Bare(at, line + broad));
                    bool Bare(int at, int over)
                    {
                        int t = flat ? over * N + at : at * N + over;
                        return free[t] && !lip[t];
                    }
                    bool Clear(int at)
                    {
                        for (int k = 0; k < broad; k++)
                        {
                            int t = flat ? (line + k) * N + at : at * N + line + k;
                            if (!free[t] || lip[t])
                            {
                                return false;
                            }
                        }
                        return !Beside(at);
                    }
                    for (int a = 0; a < N; a++)
                    {
                        if (!Clear(a))
                        {
                            continue;
                        }
                        int b = a;
                        while (b < N && Clear(b))
                        {
                            b++;
                        }
                        if (b - a >= (broad == 2 ? 6 : 8))
                        {
                            Candidates(all, flat, line, broad, a, b);
                        }
                        a = b;
                    }
                }
            }
        }

        // right behind an end lies the lip of an edge, over the whole breadth
        bool Drops(bool flat, int line, int broad, int at, int outward)
        {
            for (int k = 0; k < broad; k++)
            {
                int x = flat ? at : line + k, y = flat ? line + k : at;
                if (s.At(x, y) != Storey.Floor || !lip[y * N + x] || !Open(x + (flat ? outward : 0), y + (flat ? 0 : outward)))
                {
                    return false;
                }
            }
            return true;
        }

        void Candidates(List<(Storey.Band, int)> to, bool flat, int line, int broad, int a, int b)
        {
            bool low = Drops(flat, line, broad, a - 1, -1), high = Drops(flat, line, broad, b, 1);
            const int longest = 26;
            foreach (int end in new[] { 0, 1 })
            {
                int from = end == 0 ? a : Math.Max(a, b - longest), till = end == 0 ? Math.Min(b, a + longest) : b;
                int x = flat ? from : line, y = flat ? line : from, w = flat ? till - from : broad, h = flat ? broad : till - from;
                int crossed = 0;
                for (int t = 0; t < w * h; t++)
                {
                    crossed += on[(y + t / w) * N + x + t % w] ? 1 : 0;
                }
                to.Add((new Storey.Band(x, y, w, h, (flat ? 2 : 0) + end, end == 0 ? low : high), Math.Min(crossed, 60) / 2 + (till - from) + broad * 2));
            }
        }

        var foes = s.Foes.ToArray();
        for (int turn = 0; turn < 3 && all.Count > 0; turn++)
        {
            Choose();
            if (s.Bands.Count >= least && s.Bands.Exists(IsAlong) && Footing(s) >= 40)
            {
                return true;
            }
            Debug?.Invoke($"floor {floor} {s.Name}: {s.Bands.Count} belts, near the way {s.Bands.Exists(IsAlong)}, firm {Footing(s)}, of {all.Count}");
            s.Bands.Clear();
            s.Runs.Clear();
            Array.Clear(s.Kind);
            s.Foes.Clear();
            s.Foes.AddRange(foes);
            many = Math.Max(least, many - 1);
        }
        return false;

        bool IsAlong(Storey.Band b) => Enumerable.Range(0, b.W * b.H).Any(t => on[(b.Y + t / b.W) * N + b.X + t % b.W]);

        void Choose()
        {
            int covered = 0;
            for (int k = 0; k < many; k++)
            {
                int open = s.Bands.Count(b => b.Open);
                var fit = all.Where(c => Apart(s, c.Band) && (!c.Band.Open || open < edges) && s.Foes.Count - Riders(s, c.Band) >= 3
                    && covered + c.Band.W * c.Band.H <= ground * (step == 8 ? 45 : 34) / 100).ToList();
                if (fit.Count == 0)
                {
                    break;
                }
                // edges first as long as some are due; then one of the best, so that no two floors get the same
                if (open < edges && fit.Any(c => c.Band.Open) && (k % 2 == 0 || step >= 8))
                {
                    fit = fit.Where(c => c.Band.Open).ToList();
                }
                var band = r.Of(fit.OrderByDescending(c => c.Worth).Take(Math.Max(3, fit.Count / 5)).ToList()).Band;
                // a broad one becomes two lanes, one each way
                if (band.Broad == 8 && !band.Open && r.Chance(60))
                {
                    var (one, two) = band.Flat ? (band with { H = 4 }, band with { Y = band.Y + 4, H = 4, Way = band.Way ^ 1 }) : (band with { W = 4 }, band with { X = band.X + 4, W = 4, Way = band.Way ^ 1 });
                    bool back = band.Flat ? Drops(true, two.Y, 4, two.Way == 2 ? two.X - 1 : two.X + two.W, two.Way == 2 ? -1 : 1) : Drops(false, two.X, 4, two.Way == 0 ? two.Y - 1 : two.Y + two.H, two.Way == 0 ? -1 : 1);
                    if (!back)
                    {
                        Lay(s, one);
                        Lay(s, two);
                    }
                    else
                    {
                        Lay(s, band);
                    }
                }
                else
                {
                    Lay(s, band);
                }
                covered += band.W * band.H;
            }
        }
    }

    // the way from stairs to stairs and what is near it: the shortest one hugs the walls, he does not
    private static bool[] Along(List<(int X, int Y)> way, int far)
    {
        var along = new bool[N * N];
        foreach (var (px, py) in way)
        {
            for (int y = Math.Max(0, py - far); y <= Math.Min(N - 1, py + 1 + far); y++)
            {
                for (int x = Math.Max(0, px - far); x <= Math.Min(N - 1, px + 1 + far); x++)
                {
                    along[y * N + x] = true;
                }
            }
        }
        return along;
    }

    private static void Lay(Storey s, Storey.Band b)
    {
        // over the lip too, or he would stop just before the edge
        int more = b.Open ? 1 : 0;
        int x0 = b.X - (b.Way == 2 ? more : 0), y0 = b.Y - (b.Way == 0 ? more : 0), w = b.W + (b.Flat ? more : 0), h = b.H + (b.Flat ? 0 : more);
        for (int y = y0; y < y0 + h; y++)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                s.Kind[y * N + x] = Storey.Belt;
                s.Runs[y * N + x] = b.Way;
            }
        }
        if (b.Open)
        {
            s.Foes.RemoveAll(f => On(b, f));   // (nobody is carried out before he has even come)
        }
        s.Bands.Add(b);
    }

    private static bool On(Storey.Band b, (int X, int Y) foe) => foe.X + 2 > b.X && foe.X < b.X + b.W && foe.Y + 2 > b.Y && foe.Y < b.Y + b.H;

    private static int Riders(Storey s, Storey.Band b) => b.Open ? s.Foes.Count(f => On(b, f)) : 0;

    private static bool Apart(Storey s, Storey.Band b)
    {
        foreach (var o in s.Bands)
        {
            if (b.X < o.X + o.W + Gap && o.X < b.X + b.W + Gap && b.Y < o.Y + o.H + Gap && o.Y < b.Y + b.H + Gap)
            {
                return false;
            }
        }
        return true;
    }

    // bare floor with so many tiles between it and everything that stands there, and nothing of the stairs' own ground
    private static bool[] Quiet(Storey s, int far, bool round = false)
    {
        var quiet = new bool[N * N];
        for (int t = 0; t < N * N; t++)
        {
            quiet[t] = IsBare(s, t % N, t / N);
        }
        foreach (int t in s.Body)
        {
            for (int y = Math.Max(0, t / N - far); y <= Math.Min(N - 1, t / N + far); y++)
            {
                for (int x = Math.Max(0, t % N - far); x <= Math.Min(N - 1, t % N + far); x++)
                {
                    if (!round || Math.Abs(y - t / N) + Math.Abs(x - t % N) <= far)
                    {
                        quiet[y * N + x] = false;
                    }
                }
            }
        }
        return quiet;
    }

    // places on firm ground with room around them: what a goal needs (a plate, a lamp, a key), away from the stairs
    private static int Footing(Storey s)
    {
        int count = 0;
        for (int t = 0; t < N * N; t++)
        {
            int x = t % N, y = t / N;
            count += y >= Storeys.Top + 11 && s.Reached[t] && s.IsFirm(x, y) && s.Stand(x - 1, y - 1) && s.Stand(x + 1, y - 1) && s.Stand(x - 1, y + 1) && s.Stand(x + 1, y + 1) ? 1 : 0;
        }
        return count;
    }
}
