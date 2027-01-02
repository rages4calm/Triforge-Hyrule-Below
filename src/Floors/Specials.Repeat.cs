namespace HyruleBelow;

/// A floor he plays several times: a bell, a mark on the floor for each take, and plates that have to be held all at once.
/// Places are tiles (left upper of 2 x 2).
internal sealed class Again
{
    /// The walk of a take, in frames: half a minute.
    public const int Length = 1800;

    /// Bars right across a way: up while nobody stands on their plate.
    internal sealed class Grille
    {
        public int X, Y, W, H, Plate;

        public IEnumerable<int> Tiles => Enumerable.Range(0, W * H).Select(k => (Y + k / W) * Storey.N + X + k % W);
    }

    public int Takes;
    public (int X, int Y) Bell;
    public readonly List<(int X, int Y)> Marks = new(), Plates = new();
    public readonly List<Grille> Grilles = new();

    /// Foes are wanted here (and come back with each take).
    public bool Foes;

    /// From the third take on the first self is not on his side.
    public bool Grudge;

    /// The order in which the plates can be taken, one in each take (for the robot, and for a hint).
    public int[] Order = [];

    /// Steps of the longest walk from a mark to its plate.
    public int Longest;

    /// What nothing else may stand on or right beside.
    public IEnumerable<(int X, int Y)> Places => Marks.Concat(Plates).Append(Bell).Concat(Grilles.SelectMany(g => new[] { (g.X, g.Y), (g.X + g.W - 2, g.Y + g.H - 2), (g.X + g.W / 2 - 1, g.Y + g.H / 2 - 1) }));
}

internal sealed partial class Storey
{
    /// He plays this floor several times (Parts/Repeat); null: once, like all others.
    public Again Again;
}

internal static partial class Storeys
{
    /// An ordinary storey of the block, before anything has been put into it: the t-th try with this plan; null: no luck.
    internal static Storey Bare(ulong seed, int floor, Section p, int t, int card)
    {
        var s = Try(seed, floor, p, t, card);
        return s != null && s.Whole(out _) && s.Roomy() && s.Pockets() == 0 ? s : null;
    }
}

internal static partial class Specials
{
    // these plans have room for a bell and ways that part soon; the thin ones (islands, zigzag) come only when they fit by chance
    private static readonly Storeys.More[] s_again = [Storeys.More.Wheel, Storeys.More.Keep, Storeys.More.Plus, Storeys.More.Hourglass, Storeys.More.Horseshoe, Storeys.More.Window, Storeys.More.Chasm, Storeys.More.Terrace, Storeys.More.Pillars];

    internal static bool Plain;   // for the tests: as if nothing else had fitted

    private static Storey RepeatOwn(ulong seed, int floor, Storeys.Section q)
    {
        int card = Storeys.Card(seed, floor), below = Storeys.Card(seed, floor - 1), above = Storeys.Card(seed, floor + 1);
        var r = new Rng(seed, floor, Rng.Purpose("repeat"));
        for (int t = Plain ? 130 : 0; t < 130; t++)
        {
            int plan;
            do
            {
                plan = t < 4 ? card : t < 90 ? 100 + (int)s_again[r.Below(s_again.Length)] : r.Below(6);
            }
            while (t >= 4 && (plan == below || plan == above));   // (not the same hall twice in a row)
            if (Storeys.Bare(seed, floor, q, t, plan) is { } s && Lay(s, floor, r, t))
            {
                s.Tries = t + 1;
                return s;
            }
        }
        // (hardly ever: one plain hall where it always fits; it has no narrow way, so no bars)
        for (int t = 0; ; t++)
        {
            var s = new Storey { Look = q.Look, Name = "repeat" };
            s.Hall(8, Storeys.Top + 4, 48, 42).Walls();
            s.Hole(26, 24, 12, 16);
            s.StairsUp(q.B, Storeys.Top);
            s.StairsDown(q.A, Storeys.Top);
            s.Ledge();
            s.Whole(out _);
            if (Lay(s, floor, r, 130 + t, false) || t > 40)
            {
                return s;
            }
        }
    }

    // true: bell, marks, plates and bars are in, and it can be done
    private static bool Lay(Storey s, int floor, Rng r, int turn, bool barred = true)
    {
        var again = new Again { Takes = floor < 40 ? 2 : 3, Foes = floor is > 60 and < 70, Grudge = floor > 80 };
        int bars = barred && (floor is > 40 and < 60 || floor > 80) ? 1 : 0;
        // nothing of his that would have to come back with every take
        foreach (var (x, y) in s.Pots)
        {
            Out(s, x, y, 2, 2);
        }
        s.Pots.Clear();
        int rooms = s.Rooms();
        if (!PlaceBell(s, again, r, rooms, turn) || bars > 0 && !PlaceBars(s, again, r) || !PlacePlates(s, again, r, rooms))
        {
            return false;
        }
        if (Prove(s, again) is { } order)
        {
            again.Order = order;
        }
        else
        {
            return false;
        }
        s.Again = again;
        s.IsRiddle = true;
        foreach (var bar in again.Grilles)
        {
            s.Blocked.UnionWith(bar.Tiles);
        }
        foreach (var (x, y) in again.Places)
        {
            s.Foes.RemoveAll(f => Math.Abs(f.X - x) < 5 && Math.Abs(f.Y - y) < 5);
        }
        s.Foes.RemoveAll(f => !s.Reached[f.Y * Storey.N + f.X]);
        return true;
    }

    private static void Out(Storey s, int x, int y, int w, int h)
    {
        for (int k = 0; k < w * h; k++)
        {
            s.Body.Remove((y + k / w) * Storey.N + x + k % w);
        }
    }

    private static bool ByStairs(Storey s, int x, int y, int far = 6) => y < Storeys.Top + 9 && (Math.Abs(x - s.Up.X - 1) < far || Math.Abs(x - s.Down.X - 1) < far);

    // bare floor for two by two tiles and so many around them
    private static bool IsClear(Storey s, int x, int y, int around = 1)
    {
        for (int j = y - around; j < y + 2 + around; j++)
        {
            for (int i = x - around; i < x + 2 + around; i++)
            {
                int t = j * Storey.N + i;
                if (s.At(i, j) != Storey.Floor || s.Body.Contains(t) || s.Rim.Contains(t) || s.Solid.Contains(t) || s.Kind[t] != 0 || s.Seam.ContainsKey(t))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // ---- the bell, in sight of the stairs he comes from, and the marks in a row before it

    private static bool PlaceBell(Storey s, Again again, Rng r, int rooms, int turn)
    {
        var far = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        var found = new List<(int X, int Y, int Way, int Worth)>();
        int n = again.Takes;
        for (int y = Storeys.Top + 7; y < 50; y++)
        {
            for (int x = 9; x < 54; x++)
            {
                if (Math.Abs(x - s.Down.X - 1) > 13 || y > s.Down.Y + 21 || ByStairs(s, x, y) || !IsClear(s, x, y))
                {
                    continue;
                }
                for (int way = 0; way < 3; way++)
                {
                    if (Enumerable.Range(0, n).All(k => MarkAt(x, y, way, k, n) is var (mx, my) && IsClear(s, mx, my, 0) && !ByStairs(s, mx, my, 4) && far[my * Storey.N + mx] >= 0))
                    {
                        // (right before his nose as he comes in, and the row below it is the one that reads best)
                        int steps = far[MarkAt(x, y, way, 0, n).Y * Storey.N + MarkAt(x, y, way, 0, n).X];
                        found.Add((x, y, way, steps + Math.Abs(steps - 9) + (way == 0 ? 0 : 7) + r.Below(6)));
                    }
                }
            }
        }
        foreach (var (x, y, way, _) in found.OrderBy(f => f.Worth).ThenBy(f => f.Y * 64 + f.X).Take(12))
        {
            s.Put(x, y, 2, 2);
            if (s.Whole(out _) && s.Pockets() == 0 && s.Rooms() <= rooms && s.Roomy())
            {
                again.Bell = (x, y);
                again.Marks.Clear();
                again.Marks.AddRange(Enumerable.Range(0, n).Select(k => MarkAt(x, y, way, k, n)));
                return true;
            }
            Out(s, x, y, 2, 2);
        }
        return false;
    }

    private static (int X, int Y) MarkAt(int x, int y, int way, int k, int n) => way switch
    {
        0 => (x + (n == 2 ? k * 4 - 2 : k * 3 - 3), y + 3),
        1 => (x + 3, y - 2 + k * 3),
        _ => (x - 3, y - 2 + k * 3),
    };

    // ---- bars across a way: what lies behind them opens only while somebody holds the first plate

    private static bool PlaceBars(Storey s, Again again, Rng r)
    {
        const int N = Storey.N;
        var (mx, my) = again.Marks[0];
        var found = new List<(Again.Grille Bars, int Behind)>();
        int all = 0;
        var open = s.Explore(mx, my);
        for (int i = 0; i < N * N; i++)
        {
            all += open[i] >= 0 ? 1 : 0;
        }
        bool Free(int x, int y)
        {
            int t = y * N + x;
            return s.At(x, y) == Storey.Floor && !s.Rim.Contains(t) && !s.Body.Contains(t) && !s.Solid.Contains(t);
        }
        for (int side = 0; side < 2; side++)
        {
            for (int b = Storeys.Top + 7; b < 56; b++)
            {
                for (int a = 8; a < 56; a++)
                {
                    // a run of two rows (or columns) from edge to edge
                    bool Both(int i) => side == 0 ? Free(i, b) && Free(i, b + 1) : Free(b, i) && Free(b + 1, i);
                    bool Any(int i) => side == 0 ? Free(i, b) || Free(i, b + 1) : Free(b, i) || Free(b + 1, i);
                    if (b > 54 || !Both(a) || Any(a - 1))
                    {
                        continue;
                    }
                    int end = a;
                    while (end < 60 && Both(end))
                    {
                        end++;
                    }
                    int length = end - a;
                    if (length is < 4 or > 10 || length % 2 != 0 || Any(end))
                    {
                        continue;
                    }
                    var bar = side == 0 ? new Again.Grille { X = a, Y = b, W = length, H = 2 } : new Again.Grille { X = b, Y = a, W = 2, H = length };
                    if (again.Marks.Append(again.Bell).Any(m => m.X + 3 > bar.X && m.X < bar.X + bar.W + 1 && m.Y + 3 > bar.Y && m.Y < bar.Y + bar.H + 1) || ByStairs(s, bar.X, bar.Y, 7) || ByStairs(s, bar.X + bar.W - 2, bar.Y, 7))
                    {
                        continue;
                    }
                    s.Body.UnionWith(bar.Tiles);
                    var far = s.Explore(mx, my);
                    int behind = Enumerable.Range(0, N * N).Count(i => open[i] >= 0 && far[i] < 0 && s.Stand(i % N, i / N));
                    bool stairs = far[(s.Down.Y + 6) * N + s.Down.X + 1] >= 0 && far[(s.Up.Y + 6) * N + s.Up.X + 1] >= 0;
                    s.Body.ExceptWith(bar.Tiles);
                    if (stairs && behind >= 30 && behind * 5 < all * 2)
                    {
                        found.Add((bar, behind));
                    }
                }
            }
        }
        if (found.Count == 0)
        {
            return false;
        }
        again.Grilles.Add(r.Of(found).Bars);
        return true;
    }

    // ---- the plates: far from the bell and from each other, two of them left and right of the middle where that goes

    private static bool PlacePlates(Storey s, Again again, Rng r, int rooms)
    {
        const int N = Storey.N;
        var (mx, my) = again.Marks[0];
        foreach (var bar in again.Grilles)
        {
            s.Body.UnionWith(bar.Tiles);
        }
        var shut = s.Explore(mx, my);
        foreach (var bar in again.Grilles)
        {
            s.Body.ExceptWith(bar.Tiles);
        }
        var far = s.Explore(mx, my);
        bool Good(int i) => far[i] is >= 15 and < 150 && !ByStairs(s, i % N, i / N, 8) && IsClear(s, i % N, i / N)
            && again.Marks.Append(again.Bell).All(m => Math.Abs(m.X - i % N) + Math.Abs(m.Y - i / N) > 9)
            && again.Grilles.All(b => i % N + 3 < b.X || i % N > b.X + b.W + 1 || i / N + 3 < b.Y || i / N > b.Y + b.H + 1);
        var all = Enumerable.Range(0, N * N).Where(Good).ToList();
        var before = all.Where(i => shut[i] >= 0).ToList();
        var behind = all.Where(i => shut[i] < 0).ToList();
        if (before.Count < 2 || again.Grilles.Count > 0 && behind.Count == 0)
        {
            return false;
        }
        int bound = again.Grilles.Count, free = again.Takes - bound;
        (int Worth, List<int> Plates) best = (0, null);
        for (int k = 0; k < 160; k++)
        {
            var set = new List<int>();
            int first = r.Of(before), mirror = first / N * N + 62 - first % N;
            set.Add(first);
            bool twins = before.Contains(mirror) && Math.Abs(mirror % N - first % N) > 12;
            set.Add(twins && free > 1 ? mirror : r.Of(before));
            while (set.Count < free)
            {
                // (the third in the middle, if there is a place)
                int other = r.Of(before);
                set.Add(other);
            }
            set.RemoveRange(free, set.Count - free);
            for (int b = 0; b < bound; b++)
            {
                set.Add(r.Of(behind));
            }
            int near = int.MaxValue;
            for (int a = 0; a < set.Count; a++)
            {
                for (int b = a + 1; b < set.Count; b++)
                {
                    near = Math.Min(near, Math.Abs(set[a] % N - set[b] % N) + Math.Abs(set[a] / N - set[b] / N));
                }
            }
            if (near < 12)
            {
                continue;
            }
            int middle = set.Count(i => i % N == 31), worth = Math.Min(near, 30) + Math.Min(40, set.Min(i => far[i])) + (twins ? 24 : 0) + (middle > 0 ? 10 : 0) + r.Below(12);
            if (worth > best.Worth)
            {
                best = (worth, set);
            }
        }
        if (best.Plates == null)
        {
            return false;
        }
        again.Plates.AddRange(best.Plates.Select(i => (i % N, i / N)));
        // whoever stands on one is not in the others' way
        foreach (var (x, y) in again.Plates)
        {
            s.Put(x, y, 2, 2);
        }
        bool clear = s.Rooms() <= rooms;
        foreach (var (x, y) in again.Plates)
        {
            Out(s, x, y, 2, 2);
        }
        s.Whole(out _);
        return clear;
    }

    // ---- can it be done?

    /// The plates in an order in which he gets to one more with every take, with half of its time to spare: those before it are
    /// held by his earlier selves (who stand there like posts), bars are shut whose plate nobody holds. Null: it cannot be done.
    public static int[] Prove(Storey s, Again again)
    {
        const int N = Storey.N;
        var held = new List<int>();
        bool Try()
        {
            int take = held.Count;
            if (take == again.Takes)
            {
                return true;
            }
            var posts = new HashSet<int>();
            foreach (var bar in again.Grilles.Where(b => !held.Contains(b.Plate)))
            {
                posts.UnionWith(bar.Tiles);
            }
            foreach (int p in held)
            {
                posts.UnionWith(Enumerable.Range(0, 4).Select(k => (again.Plates[p].Y + k / 2) * N + again.Plates[p].X + k % 2));
            }
            posts.ExceptWith(s.Body);
            s.Body.UnionWith(posts);
            var far = s.Explore(again.Marks[take].X, again.Marks[take].Y);
            s.Body.ExceptWith(posts);
            for (int p = 0; p < again.Plates.Count; p++)
            {
                int steps = far[again.Plates[p].Y * N + again.Plates[p].X];
                // (8 pixels a step, a pixel and a half a frame)
                if (held.Contains(p) || steps < 0 || steps * 16 / 3 > Again.Length / 2)
                {
                    continue;
                }
                held.Add(p);
                int longest = again.Longest;
                again.Longest = Math.Max(longest, steps);
                if (Try())
                {
                    return true;
                }
                again.Longest = longest;
                held.RemoveAt(held.Count - 1);
            }
            return false;
        }
        again.Longest = 0;
        if (again.Plates.Count != again.Takes || again.Marks.Count != again.Takes || !Try())
        {
            return null;
        }
        // with all bars shut both stairs and the bell are open to him
        var shut = again.Grilles.SelectMany(b => b.Tiles).Where(t => !s.Body.Contains(t)).ToHashSet();
        s.Body.UnionWith(shut);
        var way = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        s.Body.ExceptWith(shut);
        bool good = way[(s.Up.Y + 6) * N + s.Up.X + 1] >= 0 && way[again.Marks[0].Y * N + again.Marks[0].X] >= 0;
        return good && s.Whole(out _) ? [.. held] : null;
    }
}
