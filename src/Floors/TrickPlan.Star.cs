namespace HyruleBelow;

// Block 3: a star on the floor swaps floor and sky. Wall-to-wall strips of the floor belong to one of two sets: what the one
// set gives, the other takes. Between two strips of different sets there is always a star, so he can always go on or back.

// What a star needs besides its squares.
internal sealed partial class Storey
{
    private readonly HashSet<int> _outside = new();

    // squares at the tower's outer side: where they are missing is open air, not a pit (a pit is shaded as if it had walls)
    private void FindOutside()
    {
        _outside.Clear();
        if (Trick != Trick.Star)
        {
            return;
        }
        var next = new Stack<int>(Enumerable.Range(0, N * N).Where(t => M[t] == Air && Kind[t] == 0));
        while (next.TryPop(out int t))
        {
            for (int k = 0; k < 4; k++)
            {
                int x = (t & 63) + (k == 0 ? -1 : k == 1 ? 1 : 0), y = (t >> 6) + (k == 2 ? -1 : k == 3 ? 1 : 0);
                if (x is >= 0 and < N && y is >= 0 and < N && Kind[y * N + x] is 1 or 2 && _outside.Add(y * N + x))
                {
                    next.Push(y * N + x);
                }
            }
        }
    }

    /// The brave floor: the two sets change places by themselves, and for a moment both are there.
    public bool Restless;

    /// The riddle's lights (left upper tile of 2 x 2): one is fetched by touching it.
    public readonly List<(int X, int Y)> StarLights = new();

    /// The foes of this floor stand on squares that go: one step on the star, and they fall.
    public bool IsTrap;

    /// Connected squares of one set: one piece for the eye, with one border and a row of stars. By tile, 0: none.
    public sealed record Panel(int Set, int X, int Y, int W, int H, HashSet<int> Tiles, HashSet<int> Shown, (int X, int Y, int W, int H) Box);

    private List<Panel> _panels;
    private Panel[] _panelAt;

    public IReadOnlyList<Panel> Panels
    {
        get
        {
            if (_panels == null)
            {
                FindPanels();
            }
            return _panels;
        }
    }

    public Panel PanelAt(int tile)
    {
        _ = Panels;
        return _panelAt[tile];
    }

    // in pixels, without a corner that reaches a little further than the rest
    private static (int X, int Y, int W, int H) BoxOf(HashSet<int> tiles)
    {
        if (tiles.Count == 0)
        {
            return default;
        }
        var columns = tiles.GroupBy(t => t % N).ToDictionary(g => g.Key, g => g.Count());
        var rows = tiles.GroupBy(t => t / N).ToDictionary(g => g.Key, g => g.Count());
        var x = columns.Where(c => c.Value * 2 >= columns.Values.Max()).Select(c => c.Key).ToArray();
        var y = rows.Where(c => c.Value * 2 >= rows.Values.Max()).Select(c => c.Key).ToArray();
        return (x.Min() * 8, y.Min() * 8, (x.Max() + 1 - x.Min()) * 8, (y.Max() + 1 - y.Min()) * 8);
    }

    private void FindPanels()
    {
        var all = new List<Panel>();
        var at = new Panel[N * N];
        for (int i = 0; i < N * N; i++)
        {
            if (Kind[i] is not (1 or 2) || at[i] != null)
            {
                continue;
            }
            var tiles = new HashSet<int> { i };
            var next = new Stack<int>([i]);
            while (next.TryPop(out int t))
            {
                foreach (int n in new[] { t - 1, t + 1, t - N, t + N })
                {
                    if (n is >= 0 and < N * N && Kind[n] == Kind[i] && tiles.Add(n))
                    {
                        next.Push(n);
                    }
                }
            }
            int x0 = tiles.Min(t => t % N), y0 = tiles.Min(t => t / N);
            var shown = tiles.Where(t => Enumerable.Range(0, 9).All(k => tiles.Contains(t + (k / 3 - 1) * N + k % 3 - 1) || Kind[t + (k / 3 - 1) * N + k % 3 - 1] == 0 && M[t + (k / 3 - 1) * N + k % 3 - 1] is Floor or Wall)).ToHashSet();
            var panel = new Panel(Kind[i], x0 * 8, y0 * 8, (tiles.Max(t => t % N) + 1 - x0) * 8, (tiles.Max(t => t / N) + 1 - y0) * 8, tiles, shown, BoxOf(shown));
            all.Add(panel);
            foreach (int t in tiles)
            {
                at[t] = panel;
            }
        }
        _panelAt = at;
        _panels = all;
    }

    /// A star here (left upper tile of 2 x 2); the view draws it and the floor around it, so that it can shine.
    public void Star(int x, int y)
    {
        Stars.Add((x, y));
        for (int j = y - 2; j < y + 4; j++)
        {
            for (int i = x - 2; i < x + 4; i++)
            {
                if (At(i, j) == Floor && !Body.Contains(j * N + i) && !Rim.Contains(j * N + i))
                {
                    Loose.Add(j * N + i);
                }
            }
        }
    }
}

internal static partial class TrickPlan
{
    // ---- an ordinary plan

    // the strips on the way from stairs to stairs: how deep (in stones of 16 pixels, even: whole stars), and which set the
    // first one belongs to; the others take turns. The first entry of 7 and 9 is the field on which the foes stand
    private static (int[] Deep, int First) StarStrips(int step, Rng r) => step switch
    {
        1 => ([2, 2], 1),       // the way behind him falls, the way before him comes
        2 => ([2, 2], 2),       // two stars, or the same one twice
        3 => (r.Chance(50) ? [2, 4] : [4, 2], 2),
        7 => ([6, 2], 0),
        9 => ([6, 2, 2], 0),
        _ => ([2, 2], 1 + r.Below(2)),
    };

    /// The plan for the next try. Some have no place at all where a straight strip parts the stairs (rows of columns, a board
    /// of holes): on a star's floor and one with blocks another one comes soon, never the one of the floors beside it.
    public static int CardFor(ulong seed, int floor, int card, int turn)
    {
        if (turn < 6 || turn > 45 || Of(seed, floor) is not (Trick.Star or Trick.Blocks or Trick.Belts or Trick.Ice))
        {
            return turn < 30 ? card : turn % 6;
        }
        // (floors beside each other take from different halves)
        Storeys.More[] good = floor % 2 == 0 ? [Storeys.More.Chasm, Storeys.More.Zigzag, Storeys.More.Horseshoe, Storeys.More.Terrace, Storeys.More.Wheel]
            : [Storeys.More.Balcony, Storeys.More.Keep, Storeys.More.Plus, Storeys.More.Window, Storeys.More.Islands, Storeys.More.Spiral];
        int at = new Rng(seed, (floor - 1) / 10, Rng.Purpose("star cards")).Below(good.Length) + floor / 2 + turn / 4;
        var beside = new[] { floor - 1, floor + 1 }.Where(f => f % 5 != 0).Select(f => Storeys.Card(seed, f)).ToArray();   // (5 and 10 have no card)
        while (beside.Contains(100 + (int)good[at % good.Length]))
        {
            at++;
        }
        return 100 + (int)good[at % good.Length];
    }

    private static bool StarFit(Storey s, ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1;
        var r = new Rng(seed, floor, Rng.Purpose("star"));
        s.Grain = 16;
        var foes = s.Foes.ToArray();
        var cuts = new Cuts(s, r);
        string why = "no way";
        for (int turn = 0; turn < 14 && cuts.Way != null; turn++)
        {
            why = Swaps(s, r, step, turn, cuts);
            if (why == null)
            {
                s.AsAtFirst();
                why = !s.Whole(out _) ? "not whole" : !s.Roomy() ? "tight" : s.Pockets() > 0 ? "pockets" : s.IsAvoidable() ? "avoidable" : s.Foes.Count < 3 ? "no foes" : null;
            }
            if (why == null)
            {
                return true;
            }
            foreach (var (x, y) in s.Squares)
            {
                foreach (int t in s.TilesOf(x, y))
                {
                    s.Lay(t, Storey.Floor);
                }
            }
            Clear(s);
            s.IsTrap = false;
            s.Foes.Clear();
            s.Foes.AddRange(foes);
        }
        Debug?.Invoke($"floor {floor} {s.Name}: {why}");
        return false;
    }

    // Where a storey can be cut in two: straight strips from wall to wall (or to a hole) that part the stairs from each
    // other, one alone or two together where two ways lead round something.
    private sealed class Cuts
    {
        public readonly List<(int X, int Y)> Way;
        private readonly Storey _s;
        private readonly Rng _r;
        private readonly bool[] _ground = new bool[C * C], _holds = new bool[C * C], _stand = new bool[N * N];
        private readonly Dictionary<int, List<HashSet<int>>> _known = new();

        public Cuts(Storey s, Rng r)
        {
            (_s, _r) = (s, r);
            for (int t = 0; t < N * N; t++)
            {
                _stand[t] = s.Stand(t % N, t / N);
                int c = (t >> 7) * C + ((t & 63) >> 1);
                if (s.M[t] == Storey.Floor)
                {
                    _ground[c] = true;
                    _holds[c] |= !IsBare(s, t & 63, t >> 6);
                }
            }
            Way = TrickPlan.Way((x, y) => _stand[y * N + x], (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999);
        }

        /// All cuts of that depth.
        public List<HashSet<int>> Of(int deep)
        {
            if (_known.TryGetValue(deep, out var cuts))
            {
                return cuts;
            }
            _known[deep] = cuts = new();
            var strips = new List<HashSet<int>>();
            for (int k = 0; k < 2 * C; k++)
            {
                strips.AddRange(StripsAt(k < C, k % C, deep, _ground).Where(strip => strip.Count <= 170 && !strip.Any(c => _holds[c]) && IsClean(strip)));
            }
            cuts.AddRange(strips.Where(strip => IsParted(strip)).Select(Trim));
            // between a row of holes: every piece of floor in these rows, but none that is not needed
            for (int k = 0; k < 2 * C; k++)
            {
                var pieces = StripsAt(k < C, k % C, deep, _ground).Where(piece => piece.Count <= 170 && !piece.Any(c => _holds[c])).ToList();
                var band = pieces.SelectMany(piece => piece).ToHashSet();
                if (pieces.Count < 2 || cuts.Exists(cut => cut.IsSubsetOf(band)) || !IsParted(band))
                {
                    continue;
                }
                foreach (var piece in pieces)
                {
                    var less = band.Except(piece).ToHashSet();
                    band = IsParted(less) ? less : band;
                }
                if (band.Count <= 170 && IsClean(band))
                {
                    cuts.Add(band);
                }
            }
            if (cuts.Count >= 6)
            {
                return cuts;
            }
            var here = strips.Where(strip => Way.Exists(p => Touches(p, strip)) && !cuts.Contains(strip)).ToList();
            for (int k = 0; k < 60 && here.Count > 0 && strips.Count > 1 && cuts.Count < 24; k++)
            {
                HashSet<int> a = _r.Of(here), b = _r.Of(strips);
                if (!cuts.Contains(a) && !cuts.Contains(b) && !b.Any(c => a.Contains(c) || Beside(c, a)) && a.Concat(b).ToHashSet() is var both && IsParted(both))
                {
                    cuts.Add(Trim(both));
                }
            }
            return cuts;
        }

        // without its thin arms, where it still parts the stairs then
        private static HashSet<int> CoreOf(HashSet<int> strip) => strip.Where(c => Enumerable.Range(0, 4).Any(k => Enumerable.Range(0, 4).All(i => strip.Contains(c - k % 2 - k / 2 * C + i % 2 + i / 2 * C)))).ToHashSet();

        private HashSet<int> Trim(HashSet<int> strip)
        {
            var core = CoreOf(strip);
            return core.Count > 0 && core.Count < strip.Count && IsParted(core) && IsClean(core) ? core : strip;
        }

        // no way from stairs to stairs without these stones
        private bool IsParted(HashSet<int> stones)
        {
            var seen = new bool[N * N];
            var next = new Stack<int>();
            int goal = (_s.Up.Y + 6) * N + _s.Up.X + 1;
            void Come(int t)
            {
                if (t is >= 0 and < N * N && !seen[t] && _stand[t] && !Touches((t % N, t / N), stones))
                {
                    seen[t] = true;
                    next.Push(t);
                }
            }
            Come((_s.Down.Y + 6) * N + _s.Down.X + 1);
            while (next.TryPop(out int t))
            {
                Come(t - 1);
                Come(t + 1);
                Come(t - N);
                Come(t + N);
            }
            return !seen[goal];
        }

        // what stays beside the strip is nowhere narrower than three tiles
        private bool IsClean(HashSet<int> strip)
        {
            int x0 = strip.Min(c => c % C) * 2 - 3, y0 = strip.Min(c => c / C) * 2 - 3, x1 = strip.Max(c => c % C) * 2 + 4, y1 = strip.Max(c => c / C) * 2 + 4;
            bool Before(int x, int y) => _s.At(x, y) == Storey.Floor && !_s.Rim.Contains(y * N + x);
            bool After(int x, int y) => Before(x, y) && !strip.Contains(y / 2 * C + x / 2);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (After(x, y) && !InBlock(After, x, y) && InBlock(Before, x, y))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool InBlock(Func<int, int, bool> floor, int x, int y)
        {
            for (int k = 0; k < 9; k++)
            {
                int i = x - k % 3, j = y - k / 3;
                bool all = true;
                for (int n = 0; n < 9 && all; n++)
                {
                    all = floor(i + n % 3, j + n / 3);
                }
                if (all)
                {
                    return true;
                }
            }
            return false;
        }

        /// So many cuts, one of each depth, with room for a star between them; null: there are none.
        public List<HashSet<int>> Take(int[] deep, bool trap, int turn)
        {
            for (int k = 0; k < 20; k++)
            {
                var sets = new List<HashSet<int>>();
                foreach (int wanted in deep)
                {
                    // (where it does not fit a shallower one does; the foes' field stays at least four deep at first)
                    for (int d = wanted; d >= (trap && sets.Count == 0 && turn < 8 ? 4 : 2); d -= 2)
                    {
                        var free = Of(d).Where(cut => sets.All(other => !cut.Any(c => Near(c, other)))).ToList();
                        if (free.Count > 0)
                        {
                            // (one without thin ends, if there is one)
                            var good = free.Where(cut => CoreOf(cut).Count == cut.Count).ToList();
                            sets.Add(_r.Of(good.Count > 0 ? good : free));
                            break;
                        }
                    }
                }
                if (sets.Count == deep.Length || sets.Count >= 2 && k > 12)
                {
                    return sets;
                }
            }
            return null;
        }

        private static bool Near(int c, HashSet<int> stones)
        {
            for (int k = 0; k < 49; k++)
            {
                int x = c % C + k % 7 - 3, y = c / C + k / 7 - 3;
                if (x is >= 0 and < C && y is >= 0 and < C && stones.Contains(y * C + x))
                {
                    return true;
                }
            }
            return false;
        }
    }

    // null: done; else what does not fit
    private static string Swaps(Storey s, Rng r, int step, int turn, Cuts cuts)
    {
        var (deep, first) = StarStrips(step, r);
        var way = cuts.Way;
        bool trap = step is 7 or 9;
        var sets = cuts.Take(deep, trap, turn);
        if (sets == null)
        {
            return $"no strips: {cuts.Of(2).Count} of 2, {cuts.Of(4).Count} of 4";
        }
        var field = sets[0];
        sets = [.. sets.OrderBy(set => way.FindIndex(p => Touches(p, set)))];
        if (first == 0)
        {
            first = sets.IndexOf(field) % 2 == 0 ? 1 : 2;   // (the foes' field is there at first)
        }
        byte KindOf(int k) => (byte)((first + k + 1) % 2 + 1);
        for (int k = 0; k < sets.Count; k++)
        {
            foreach (int c in sets[k])
            {
                int x = c % C * 2, y = c / C * 2;
                s.Square(x, y, Enumerable.Range(0, 4).Select(i => (y + i / 2) * N + x + i % 2).Where(t => s.M[t] == Storey.Floor), KindOf(k));
            }
        }
        // the pieces of firm floor between the strips. Whoever stands on one that has strips of both sets needs a star there
        var piece = new int[N * N];
        int pieces = 0;
        for (int i = 0; i < N * N; i++)
        {
            if (piece[i] != 0 || !Firm(i % N, i / N))
            {
                continue;
            }
            pieces++;
            var tiles = new List<int> { i };
            piece[i] = pieces;
            for (int k = 0; k < tiles.Count; k++)
            {
                foreach (int n in new[] { tiles[k] - 1, tiles[k] + 1, tiles[k] - N, tiles[k] + N })
                {
                    if (n is >= 0 and < N * N && piece[n] == 0 && Firm(n % N, n / N))
                    {
                        piece[n] = pieces;
                        tiles.Add(n);
                    }
                }
            }
            bool start = tiles.Contains((s.Down.Y + 6) * N + s.Down.X + 1);
            var kinds = new HashSet<int>();
            var edge = new List<(int X, int Y)>();
            foreach (int t in tiles)
            {
                for (int k = 0; k < 16; k++)
                {
                    int x = t % N - 1 + k % 4, y = t / N - 1 + k / 4;
                    if (x is >= 0 and < N && y is >= 0 and < N && s.Kind[y * N + x] is > 0 and var kind)
                    {
                        kinds.Add(kind);
                        if (kind == 2 || !start)
                        {
                            edge.Add((x, y));
                        }
                    }
                }
            }
            if (!(kinds.Count == 2 || start && kinds.Contains(2)))
            {
                continue;
            }
            if (s.Stars.Count == 5)
            {
                return "too many stars";
            }
            if (Place(s, r, tiles, edge, way, step == 1, turn > 5) is not { } star)
            {
                return "no place for a star";
            }
            s.Star(star.X, star.Y);
        }
        s.Foes.RemoveAll(f => AtEdge(s, f.X - 1, f.Y - 1, 4) || !s.IsFirm(f.X, f.Y) || s.Stars.Any(p => Math.Abs(p.X - f.X) < 5 && Math.Abs(p.Y - f.Y) < 5));
        if (trap)
        {
            s.IsTrap = true;
            s.Foes.InsertRange(0, OnField(s, r, field));
            if (s.Foes.Count > 6)
            {
                s.Foes.RemoveRange(6, s.Foes.Count - 6);
            }
        }
        for (int k = 0; k < 300 && s.Foes.Count < 3; k++)
        {
            int x = r.Range(9, 53), y = r.Range(Storeys.Top + 14, 53);
            if (Inside(s, x - 1, y - 1, 4, 4) && s.Stars.All(p => Math.Abs(p.X - x) > 4 || Math.Abs(p.Y - y) > 4) && s.Foes.All(f => Math.Abs(f.X - x) > 4 || Math.Abs(f.Y - y) > 4))
            {
                s.Foes.Add((x, y));
            }
        }
        return null;

        bool Firm(int x, int y) => s.Stand(x, y) && s.IsFirm(x, y);
    }

    // bare firm floor, nothing on it
    private static bool Inside(Storey s, int x, int y, int w, int h)
    {
        for (int j = y; j < y + h; j++)
        {
            for (int i = x; i < x + w; i++)
            {
                int t = j * N + i;
                if (s.At(i, j) != Storey.Floor || s.Kind[t] != 0 || s.Rim.Contains(t) || s.Body.Contains(t) || s.Solid.Contains(t) || s.Seam.ContainsKey(t))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // where the star of this piece of floor lies: near the strip it brings, near the way, and he can get past it
    private static bool AtEdge(Storey s, int x, int y, int size) => Enumerable.Range(0, size * size).Any(k => s.At(x + k % size, y + k / size) is Storey.Air or Storey.Pit || s.Kind[(y + k / size) * N + x + k % size] == 2);

    private static (int X, int Y)? Place(Storey s, Rng r, List<int> piece, List<(int X, int Y)> edge, List<(int X, int Y)> way, bool onTheWay, bool tight)
    {
        var good = new List<(float Worth, int X, int Y)>();
        foreach (int t in piece)
        {
            int x = t % N, y = t / N;
            if (y < Storeys.Top + 8 || !(tight ? Inside(s, x - 1, y - 1, 4, 4) && !AtEdge(s, x - 2, y - 2, 6) : Inside(s, x - 2, y - 2, 6, 6)) || !IsBare(s, x, y) || !IsBare(s, x + 1, y + 1))
            {
                continue;
            }
            int strip = edge.Min(e => Math.Max(Math.Max(x - e.X, e.X - x - 1), Math.Max(y - e.Y, e.Y - y - 1)));
            int off = way.Min(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y));
            good.Add((Math.Abs(strip - 5) * 2 + Math.Min(off, 20) * (onTheWay ? 3 : 1) + 4 * r.Part(), x, y));
        }
        int rooms = s.Rooms();
        foreach (var (_, x, y) in good.OrderBy(g => g.Worth).Take(16))
        {
            var own = Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2).ToArray();
            s.Body.UnionWith(own);
            bool free = s.Rooms() <= rooms;
            s.Body.ExceptWith(own);
            if (free)
            {
                return (x, y);
            }
        }
        return null;
    }

    // places for foes in the middle of a field of squares, apart from each other
    private static List<(int X, int Y)> OnField(Storey s, Rng r, HashSet<int> field)
    {
        var free = new List<(int X, int Y)>();
        foreach (int c in field)
        {
            int x = c % C * 2, y = c / C * 2;
            if (s.Stand(x, y) && Enumerable.Range(0, 16).All(k => s.Kind[(y - 1 + k / 4) * N + x - 1 + k % 4] == 1) && Enumerable.Range(0, 9).All(k => field.Contains(c + k % 3 - 1 + (k / 3 - 1) * C)))
            {
                free.Add((x, y));
            }
        }
        var places = new List<(int X, int Y)>();
        while (free.Count > 0 && places.Count < 6)
        {
            var at = r.Of(free);
            places.Add(at);
            free.RemoveAll(f => Math.Abs(f.X - at.X) < 6 && Math.Abs(f.Y - at.Y) < 6);
        }
        return places;
    }

    // before the gatehouse there is open air under a hole, no pit (which would be shaded as if it had walls)
    private static void OpenHoles(Storey s, bool open)
    {
        for (int t = 28 * N; open && t < N * N; t++)
        {
            s.M[t] = s.M[t] == Storey.Pit ? Storey.Air : s.M[t];
        }
    }

    // ---- the trick turned on the foes: they all stand on one great field, and the star lies before it

    private static Storey Trap(ulong seed, int floor, Storeys.Section q)
    {
        const int y0 = Storeys.Top + 4;
        var r = new Rng(seed, floor, Rng.Purpose("trap"));
        bool open = r.Chance(50);
        var s = new Storey { Look = q.Look, Name = open ? "stage" : "trap", Trick = Trick.Star, IsTrap = true };
        int x0, top, w, low;   // the field: its left upper corner, its size
        int h = 4 * r.Range(3, 4);
        if (open)
        {
            (x0, top, w) = (4, 34, 56);
            h = 12;
            low = top + h + 8;
            s.Hall(8, y0, 48, 8).Way(14, y0 + 8, 8, 8).Way(42, y0 + 8, 8, 8).Open(x0, 28, w, low - 28).Walls();
            s.Hole(28, y0, 8, 8).Hole(28, 28, 8, 6);
        }
        else
        {
            (x0, top, w) = (8, y0 + 14, 48);
            low = Math.Min(y0 + 42, top + h + 12);
            s.Hall(x0, y0, w, low - y0, r.Chance(50) ? 8 : 0).Walls();
            s.Hole(28, y0, 8, 14);
        }
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        OpenHoles(s, open);
        // the field with everybody on it, in one piece or left and right of a firm middle; and what comes when it is gone: a
        // bridge from bank to bank
        s.Grain = 16;
        if (r.Chance(50))
        {
            Rect(s, x0, top, w, h, 1);
        }
        else
        {
            Rect(s, x0, top, w / 2 - 4, h, 1);
            Rect(s, 36, top, w / 2 - 4, h, 1);
            s.Hole(28, top, 8, h);
        }
        int bridge = open ? 28 : y0 + 9;
        s.Fill(28, bridge, 8, 4);
        Rect(s, 28, bridge, 8, 4, 2);
        int starY = open ? 30 : top - 5;
        foreach (int x in new[] { 25 - 2, 39 })
        {
            s.Star(x, starY);
        }
        s.Star(31, top + h + (low - top - h) / 2 - 1);
        s.Chests.Add((r.Chance(50) ? 12 : 50, low - (Storey.SureChests ? 6 : 4)));
        s.Put(s.Chests[0].X, s.Chests[0].Y, 2, 2);
        foreach (int x in new[] { 20, 42 })
        {
            s.Torches.Add((x, low - 4));
            s.Put(x, low - 4, 2, 2);
        }
        for (int k = 0; k < 400 && s.Foes.Count < 6; k++)
        {
            int x = r.Range(x0 + 2, x0 + w - 4), y = r.Range(top + 2, top + h - 4);
            if (Enumerable.Range(0, 16).All(i => s.Kind[(y - 1 + i / 4) * N + x - 1 + i % 4] == 1) && s.Foes.All(f => Math.Abs(f.X - x) > 5 || Math.Abs(f.Y - y) > 4))
            {
                s.Foes.Add((x, y));
            }
        }
        s.AsAtFirst();
        return s.Whole(out _) && s.Pockets() == 0 ? s : null;
    }

    // ---- the brave floor: a board of floor and sky that changes by itself, with firm places to rest

    private static Storey Board(ulong seed, int floor, Storeys.Section q)
    {
        const int y0 = Storeys.Top + 4;
        var r = new Rng(seed, floor, Rng.Purpose("board"));
        bool open = r.Chance(50);
        var s = new Storey { Look = q.Look, Name = open ? "terrace of the board" : "board", Trick = Trick.Star, Restless = true };
        int x0, top, columns, rows, shaft;
        if (open)
        {
            // under the open sky before a gatehouse
            (x0, top, columns, rows) = (4, 32, 14, 6);
            s.Hall(8, y0, 48, 8).Way(14, y0 + 8, 8, 8).Way(42, y0 + 8, 8, 8).Open(x0, 28, 56, 28).Walls();
            s.Hole(28, y0, 8, 8);
            shaft = top + 4 * r.Range(2, 3);
            s.Hole(28, 28, 8, shaft - 28);
        }
        else
        {
            (x0, top, columns, rows) = (8, y0 + 10, 12, 8);
            s.Hall(x0, y0, 48, 42, r.Chance(50) ? 8 : 0).Walls();
            shaft = top + 4 * r.Range(4, 5);
            s.Hole(28, y0, 8, shaft - y0);
        }
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        OpenHoles(s, open);
        bool Whole((int X, int Y) c)
        {
            for (int k = 0; k < 16; k++)
            {
                int x = x0 + c.X * 4 + k % 4, y = top + c.Y * 4 + k / 4;
                if (s.At(x, y) != Storey.Floor || s.Seam.ContainsKey(y * N + x) || s.Rim.Contains(y * N + x))
                {
                    return false;
                }
            }
            return true;
        }
        var cells = Enumerable.Range(0, columns * rows).Select(k => (X: k % columns, Y: k / columns)).Where(Whole).ToHashSet();
        // places to rest: two in the middle of the south, one on each side, and two by chance
        var firm = new HashSet<(int X, int Y)>();
        int low = rows - 1 - r.Below(2), side = 1 + r.Below(3), high = rows / 2 - (open ? 0 : 1);
        for (int k = 0; k < 2; k++)
        {
            firm.Add((columns / 2 - 1 + k, low));
            firm.Add((k == 0 ? side : columns - 1 - side, high));
        }
        var free = cells.Where(c => firm.All(f => Math.Abs(f.X - c.X) + Math.Abs(f.Y - c.Y) > 2)).OrderBy(c => c.Y * N + c.X).ToArray();
        for (int k = 0; k < 2; k++)
        {
            var (x, y) = r.Of(free);
            firm.Add((x, y));
            firm.Add((columns - 1 - x, y));
        }
        // which square belongs to which set: a chessboard, or rows in turn that lie askew
        int form = r.Below(3);
        byte SetOf(int x, int y) => (byte)(1 + (form switch { 0 => x + y, 1 => (x < columns / 2 ? x : columns - 1 - x) + y * 3, _ => (x + 2 * y) / 2 } & 1));
        foreach (var (x, y) in cells.OrderBy(c => c.Y * N + c.X))
        {
            if (!firm.Contains((x, y)))
            {
                int tx = x0 + x * 4, ty = top + y * 4;
                s.Square(tx, ty, Enumerable.Range(0, 16).Select(k => (ty + k / 4) * N + tx + k % 4), SetOf(x, y));
            }
        }
        foreach (int x in open ? new[] { 9, 53 } : new[] { x0 + 2, 52 - x0 + 8 })
        {
            int y = open ? y0 + 5 : top - 3;
            if (s.Inside(x, y, 2, 2))
            {
                s.Torches.Add((x, y));
                s.Put(x, y, 2, 2);
            }
        }
        foreach (var (x, y) in firm.Where(cells.Contains).OrderBy(c => -c.Y * N + c.X))
        {
            if (s.Foes.Count < 6)
            {
                s.Foes.Add((x0 + x * 4 + 1, top + y * 4 + 1));
            }
        }
        s.AsAtFirst();
        return s.Whole(out _) && s.Pockets() == 0 ? s : null;
    }

    // ---- the captain's platform: his moats and the rim change places

    private static void StarArena(Storey s, ulong seed, int floor)
    {
        // the wings fall and the moats beside the middle close, or the other way round: both platforms are whole
        bool round = s.At(21, Storeys.Top + 18) != Storey.Floor;
        int left = round ? 11 : 14, top = round ? 33 : 32;
        s.Grain = 16;
        s.Star(31, 40);
        foreach (int x in new[] { left, N - left - 4 })
        {
            Rect(s, x, top, 4, 2 * (41 - top), 1);
        }
        foreach (int x in new[] { 22, 38 })
        {
            Rect(s, x, 33, 4, 16, 2);
        }
    }

    // a whole rectangle of squares (those at its right and lower end may be smaller)
    private static void Rect(Storey s, int x, int y, int w, int h, byte set)
    {
        int n = s.Grain / 8;
        for (int j = y; j < y + h; j += n)
        {
            for (int i = x; i < x + w; i += n)
            {
                s.Square(i, j, Enumerable.Range(0, n * n).Select(k => (i + k % n, j + k / n)).Where(p => p.Item1 < x + w && p.Item2 < y + h).Select(p => p.Item2 * N + p.Item1).ToArray(), set);
            }
        }
    }

    // ---- the riddle of the 6th floor: islands, bridges that come and go, three lights to fetch

    private static readonly (int X, int Y, int W, int H)[] s_isles =
    [
        (10, 28, 20, 6), (34, 28, 20, 6),   // the two banks before the gates
        (10, 38, 8, 8), (22, 38, 8, 8), (34, 38, 8, 8), (46, 38, 8, 8),
        (10, 50, 8, 6), (22, 50, 8, 6), (34, 50, 8, 6), (46, 50, 8, 6),
    ];

    // every bridge there could be: the two isles, its left upper tile (4 x 4)
    private static readonly (int A, int B, int X, int Y)[] s_bridges =
    [
        (0, 2, 12, 34), (0, 3, 24, 34), (1, 4, 36, 34), (1, 5, 48, 34),
        (2, 3, 18, 40), (3, 4, 30, 40), (4, 5, 42, 40),
        (2, 6, 12, 46), (3, 7, 24, 46), (4, 8, 36, 46), (5, 9, 48, 46),
        (6, 7, 18, 51), (7, 8, 30, 51), (8, 9, 42, 51),
    ];

    private static Storey StarOwn(ulong seed, int floor, Storeys.Section q)
    {
        if ((floor - 1) % 10 + 1 is 7 or 8)
        {
            return (floor - 1) % 10 + 1 == 7 ? Trap(seed, floor, q) : Board(seed, floor, q);
        }
        if ((floor - 1) % 10 + 1 != 6)
        {
            return null;
        }
        var r = new Rng(seed, floor, Rng.Purpose("isles"));
        for (int turn = 0; turn < 20000; turn++)
        {
            // what each bridge is: 0 none, 1 and 2 the two sets, 3 firm
            var kind = new int[s_bridges.Length];
            for (int k = 0; k < kind.Length; k++)
            {
                kind[k] = r.Below(100) switch { < 22 => 0, < 54 => 1, < 88 => 2, _ => 3 };
            }
            var isles = Enumerable.Range(2, 8).ToList();
            var stars = new List<int>();
            for (int k = 0, n = 2 + r.Below(2); k < n; k++)
            {
                int at = k == 0 && r.Chance(60) ? 0 : 2 + r.Below(4);   // (the lower isles are too low for one to walk round it)
                if (!stars.Contains(at))
                {
                    stars.Add(at);
                    isles.Remove(at);
                }
            }
            var lights = new List<int>();
            for (int k = 0; k < 3; k++)
            {
                lights.Add(r.Of(isles));
                isles.Remove(lights[k]);
            }
            // a light can be fetched only while one of the two sets is there
            if (stars.Count < 2 || lights.Any(l => Enumerable.Range(0, kind.Length).Where(k => kind[k] != 0 && (s_bridges[k].A == l || s_bridges[k].B == l)).Select(k => kind[k]).Distinct().ToArray() is not [1 or 2]))
            {
                continue;
            }
            if (Solve(kind, stars, lights, out var way, out var reached) is >= 4 and <= 6 && reached.Count >= 9 && Isles(q, kind, stars, lights, way, reached) is { } s && s.Whole(out _) && s.Roomy() && s.Pockets() == 0)
            {
                return s;
            }
        }
        return null;
    }

    // the fewest swaps that fetch all lights and end before the stairs up; -1: it cannot be done.
    // way: the isles one after the other, -1 - isle where its star is stepped on
    private static int Solve(int[] kind, List<int> stars, List<int> lights, out List<int> way, out HashSet<int> reached)
    {
        way = null;
        reached = new HashSet<int>();
        const int n = 10;
        var best = new int[n * 16];
        var from = new int[n * 16];
        Array.Fill(best, 999);
        var next = new PriorityQueue<int, int>();
        best[0] = 0;
        from[0] = -1;
        next.Enqueue(0, 0);
        int end = -1;
        while (next.TryDequeue(out int node, out int cost))
        {
            if (cost > best[node])
            {
                continue;
            }
            int isle = node % n, state = node / n & 1, got = node / n >> 1;
            reached.Add(isle);
            if (got == 7 && isle == 1 && end < 0)
            {
                end = node;
            }
            void Come(int to, int now, int more)
            {
                int light = lights.IndexOf(to), have = light < 0 ? got : got | 1 << light, there = (have << 1 | now) * n + to;
                if (cost + more < best[there])
                {
                    best[there] = cost + more;
                    from[there] = node;
                    next.Enqueue(there, cost + more);
                }
            }
            // (a swap costs 100, a bridge 1: the fewest swaps, and among those the shortest way)
            if (stars.Contains(isle))
            {
                Come(isle, 1 - state, 100);
            }
            for (int k = 0; k < kind.Length; k++)
            {
                if ((kind[k] == 3 || kind[k] == state + 1) && (s_bridges[k].A == isle || s_bridges[k].B == isle))
                {
                    Come(s_bridges[k].A + s_bridges[k].B - isle, state, 1);
                }
            }
        }
        if (end < 0)
        {
            return -1;
        }
        way = new List<int>();
        for (int node = end; node >= 0; node = from[node])
        {
            way.Add(from[node] >= 0 && from[node] % n == node % n ? -1 - node % n : node % n);
        }
        way.Reverse();
        return best[end] / 100;
    }

    private static Storey Isles(Storeys.Section q, int[] kind, List<int> stars, List<int> lights, List<int> way, HashSet<int> reached)
    {
        const int y0 = Storeys.Top + 4;
        var s = new Storey { Look = q.Look, Name = "isles", Trick = Trick.Star, IsRiddle = true };
        s.Hall(8, y0, 48, 8).Way(14, y0 + 8, 8, 8).Way(42, y0 + 8, 8, 8);
        s.Open(10, 28, 44, 6);
        for (int k = 2; k < s_isles.Length; k++)
        {
            if (reached.Contains(k))
            {
                var (x, y, w, h) = s_isles[k];
                s.Open(x, y, w, h);
            }
        }
        for (int k = 0; k < kind.Length; k++)
        {
            if (kind[k] != 0 && reached.Contains(s_bridges[k].A) && reached.Contains(s_bridges[k].B))
            {
                s.Open(s_bridges[k].X, s_bridges[k].Y, 4, 4);
            }
        }
        s.Walls();
        s.Hole(28, y0, 8, 8).Hole(30, 28, 4, 6);
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        OpenHoles(s, true);
        for (int k = 0; k < kind.Length; k++)
        {
            var (a, b, x, y) = s_bridges[k];
            if (kind[k] is 1 or 2 && reached.Contains(a) && reached.Contains(b))
            {
                s.Square(x, y, Enumerable.Range(0, 16).Select(i => (y + i / 4) * N + x + i % 4), (byte)kind[k]);
            }
        }
        foreach (int k in stars)
        {
            var (x, y) = StarOf(k);
            s.Star(x, y);
        }
        foreach (int k in lights)
        {
            s.StarLights.Add((s_isles[k].X + 3, s_isles[k].Y + s_isles[k].H / 2 - 1));
        }
        foreach (int k in way)
        {
            var (x, y, w, h) = s_isles[Math.Max(k, -1 - k)];
            // (beside the star where he only walks past it)
            s.Answer.Add(k < 0 ? StarOf(-1 - k) : k == 1 ? (q.B + 1, 30) : k == 0 ? (q.A + 1, 30) : stars.Contains(k) ? (x + 1, y + h - 3) : (x + w / 2 - 1, y + h / 2 - 1));
        }
        foreach (int x in new[] { 9, 53 })
        {
            s.Torches.Add((x, y0 + 5));
            s.Put(x, y0 + 5, 2, 2);
        }
        s.Foes.AddRange([(12, y0 + 3), (24, y0 + 4), (38, y0 + 4), (50, y0 + 3)]);
        s.AsAtFirst();
        return s;
        (int X, int Y) StarOf(int k) => k == 0 ? (25, 30) : (s_isles[k].X + 3, s_isles[k].Y + 3);
    }
}
