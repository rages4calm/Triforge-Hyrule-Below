namespace HyruleBelow;

// What the wind needs to know of a storey.
internal sealed partial class Storey
{
    /// The ways the wind blows here, one step each ((1, 0): to the east); more than one: they take turns. None: no wind.
    public readonly List<(int X, int Y)> Winds = new();

    /// What stands there against the wind (tiles).
    public readonly List<(int X, int Y, int W, int H)> Breaks = new();

    /// The sand behind them, once it was drawn.
    public List<(Pic Pic, int X, int Y)> Sand;

    /// The riddle: the weathercock, the ball's basket, the plates. Left upper tiles of 2 x 2.
    public (int X, int Y) Cock, Basket;
    public readonly List<(int X, int Y)> Plates = new();

    /// Outside, where the wind blows. (Not in a hall and not in its gates.)
    public bool IsOutside(int x, int y) => Deck(x, y);

    /// Nothing gets past here: a wall, or something that stands there.
    public bool IsBlocked(int x, int y) => At(x, y) == Wall || Body.Contains(y * N + x) || Solid.Contains(y * N + x);

    /// By tile: calm while the wind blows that way, because it lies behind something, or indoors.
    public bool[] Lee((int X, int Y) wind)
    {
        const int thing = 8, wall = 10;   // (so many tiles far a column shelters, and a wall)
        var calm = new bool[N * N];
        var light = new HashSet<int>();   // (a pot is carried away: nobody shall trust it)
        foreach (var (x, y) in Pots)
        {
            light.UnionWith([y * N + x, y * N + x + 1, y * N + N + x, y * N + N + x + 1]);
        }
        for (int t = 0; t < N * N; t++)
        {
            int x = t % N, y = t / N;
            calm[t] = At(x, y) is Floor or Wall && !Deck(x, y);
            for (int k = 1; k <= wall && !calm[t]; k++)
            {
                int i = x - wind.X * k, j = y - wind.Y * k;
                calm[t] = At(i, j) == Wall || k <= thing && IsBlocked(i, j) && !light.Contains(j * N + i);
            }
        }
        return calm;
    }

    /// Where the riddle's ball comes to rest that the wind takes from this cell (2 x 2 tiles). false: it goes over an edge,
    /// and that is the first cell with nothing under it.
    public ((int X, int Y) To, bool Rests) Roll((int X, int Y) from, (int X, int Y) wind)
    {
        for (var at = from; ;)
        {
            (int X, int Y) next = (at.X + 2 * wind.X, at.Y + 2 * wind.Y);
            bool open = false;
            for (int k = 0; k < 4; k++)
            {
                int i = next.X + k % 2, j = next.Y + k / 2;
                if (IsBlocked(i, j) || At(i, j) == Floor && !Deck(i, j))
                {
                    return (at, true);
                }
                open |= At(i, j) != Floor;
            }
            if (open)
            {
                return (next, false);
            }
            at = next;
        }
    }
}

// Block 5: no outer walls, and a wind. Two gates in the north, and before them platforms in the open air: every floor has a
// plan of its own, with low walls and columns behind which it is calm. The 6th is a riddle: a weathercock, a ball, a plate.
internal static partial class TrickPlan
{
    private static readonly string[] s_wide = ["pier", "well"], s_middle = ["ring", "mill", "vee"], s_narrow = ["meander", "isles", "comb", "ladder"];

    // which plan a step of a block has: wide ones first, the narrow ones for the brave floor and the last one
    private static string EdgePlan(ulong seed, int floor)
    {
        var r = new Rng(seed, (floor - 1) / 10, Rng.Purpose("edge plans"));
        string[] Mixed(string[] all)
        {
            all = [.. all];
            for (int k = all.Length - 1; k > 0; k--)
            {
                int j = r.Below(k + 1);
                (all[k], all[j]) = (all[j], all[k]);
            }
            return all;
        }
        string[] wide = Mixed(s_wide), middle = Mixed(s_middle), narrow = Mixed(s_narrow);
        return ((floor - 1) % 10 + 1) switch { 1 => wide[0], 2 => middle[0], 3 => middle[1], 7 => r.Chance(50) ? wide[1] : middle[2], 8 => narrow[0], _ => narrow[1] };
    }

    private static Storey EdgeOwn(ulong seed, int floor, Storeys.Section q)
    {
        int step = (floor - 1) % 10 + 1;
        if (step is 4 or 5 or 10)
        {
            return null;
        }
        for (int t = 0; t < 80; t++)
        {
            var r = new Rng(seed, floor, Rng.Purpose("edge") - t);
            var s = step == 6 ? WindField(r, q, floor) : EdgeStorey(EdgePlan(seed, floor), r, q, step);
            if (s != null && s.Whole(out _) && s.Roomy() && s.Pockets() == 0 && s.Foes.RemoveAll(k => !s.Reached[k.Y * N + k.X]) >= 0 && s.Foes.Count >= 3)
            {
                return s;
            }
            Debug?.Invoke($"floor {floor} {s?.Name ?? "-"}: try {t} whole {s?.Whole(out _)} roomy {s?.Roomy()} pockets {s?.Pockets()} foes {s?.Foes.Count}");
        }
        return null;
    }

    // An ordinary plan of another block: there has to be enough of it in the open air.
    private static bool EdgeFit(Storey s, ulong seed, int floor)
    {
        if (Enumerable.Range(0, N * N).Count(t => s.IsOutside(t % N, t / N) && s.M[t] == Storey.Floor) < 300)
        {
            return false;
        }
        EdgeWinds(s, new Rng(seed, floor, Rng.Purpose("winds")), (floor - 1) % 10 + 1);
        return true;
    }

    // one wind for a floor; on the last two they take turns
    private static void EdgeWinds(Storey s, Rng r, int step)
    {
        int k = r.Below(100);
        (int X, int Y) wind = k < 34 ? (1, 0) : k < 68 ? (-1, 0) : k < 92 ? (0, 1) : (0, -1);
        // (close under a wall nobody would ever feel it: then it comes from the side)
        if (wind.Y != 0 && Way(s.Stand, (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999) is { } way)
        {
            var calm = s.Lee(wind);
            if (way.Count(p => !calm[p.Y * N + p.X]) < 24)
            {
                wind = (k & 1) == 0 ? (1, 0) : (-1, 0);
            }
        }
        s.Winds.Add(wind);
        if (step >= 8)
        {
            s.Winds.Add(r.Chance(55) ? (-wind.X, -wind.Y) : wind.X != 0 ? (0, 1) : (r.Chance(50) ? 1 : -1, 0));
        }
    }

    private static Storey EdgeStorey(string name, Rng r, Storeys.Section q, int step)
    {
        const int y0 = Storeys.Top + 4;
        var s = new Storey { Look = q.Look, Name = name, Trick = Trick.Edge };
        bool flip = r.Chance(50), even = true;
        int F(int x, int w) => flip ? 64 - x - w : x;
        void Both(int x, int y, int w, int h) => s.Open(x, y, w, h).Open(64 - x - w, y, w, h);
        int high = r.Even(6, 8), gate = 14, y = y0 + high + 8;   // y: the platforms' first row
        var holes = new List<(int X, int Y, int W, int H)>();
        var lands = new List<(int X, int Y, int W, int H)>();
        var chests = new List<(int X, int Y)>();
        switch (name)
        {
            case "pier":   // one long platform before both gates, two lookouts far out
                gate = r.Even(12, 16);
                s.Open(4, y, 56, 18);
                Both(10, y + 18, 14, 8);
                if (r.Chance(50)) holes.Add((26, y + 6, 12, 6));
                chests.Add((16, y + 22));
                chests.Add((46, y + 22));
                break;
            case "well":   // a square with a well of sky in its middle
                s.Open(4, y, 56, 28);
                holes.Add((18, y + 8, 28, 12));
                chests.Add((31, y + 23));
                break;
            case "ring":   // round like a wheel, its hub in the middle
                Both(8, y, 24, 28);
                s.Open(4, y + 6, 56, 16).Open(14, y + 28, 36, 4);
                holes.Add((20, y + 8, 24, 16));
                holes.Add((16, y + 10, 32, 10));
                lands.Add((25, y + 12, 14, 8));
                lands.Add((30, y + 20, 4, 4));
                if (r.Chance(50)) lands.Add((F(16, 9), y + 13, 9, 4));
                chests.Add((31, y + 14));
                break;
            case "mill":   // four sails round a hub: two of them are the way, two are lookouts
                even = false;
                s.Open(F(8, 20), y, 20, 8).Open(F(38, 22), y, 22, 8);
                s.Open(F(22, 20), y + 10, 20, 12).Open(F(22, 6), y + 8, 6, 2);
                s.Open(F(42, 18), y + 14, 18, 8).Open(F(52, 8), y + 8, 8, 6);
                s.Open(F(4, 18), y + 12, 18, 6).Open(F(4, 8), y + 18, 8, 10);
                s.Open(F(34, 8), y + 22, 8, 8).Open(F(34, 20), y + 26, 20, 6);
                chests.Add((F(7, 2), y + 23));
                chests.Add((F(47, 2), y + 28));
                break;
            case "vee":   // court by court down to the lowest one, and up again
                Both(8, y, 20, 10);
                Both(12, y + 8, 14, 12);
                s.Open(20, y + 16, 24, 14);
                Both(4, y + 12, 8, 6);
                holes.Add((30, y + 20, 4, 4));
                chests.Add((31, y + 26));
                break;
            case "meander":   // down, along, up, along, down, along, up
                Both(6, y, 22, 8);
                Both(6, y + 8, 8, 22);
                Both(14, y + 22, 6, 8);
                Both(20, y + 12, 8, 18);
                s.Open(28, y + 12, 8, 8);
                chests.Add((31, y + 13));
                break;
            case "isles":   // islands, bridges between them
                Both(8, y, 20, 6);
                Both(10, y + 6, 4, 6);
                Both(4, y + 12, 16, 10);
                Both(20, y + 15, 5, 4);
                s.Open(25, y + 11, 14, 12).Open(30, y + 23, 4, 3).Open(22, y + 26, 20, 6);
                chests.Add((31, y + 28));
                break;
            case "comb":   // a long spine, two short teeth between the two that carry the way
                Both(6, y, 22, 8);
                Both(6, y + 8, 8, 14);
                Both(20, y + 12, 8, 10);
                s.Open(4, y + 22, 56, 8);
                chests.Add((23, y + 14));
                chests.Add((39, y + 14));
                break;
            default:   // "ladder": two rails, and rungs between them
                Both(6, y, 22, 8);
                Both(6, y + 8, 10, 22);
                foreach (int at in new[] { 10, 18, 26 })
                {
                    s.Open(16, y + at, 32, 4);
                }
                s.Open(26, y + 16, 12, 8);
                chests.Add((31, y + 19));
                break;
        }
        s.Hall(8, y0, 48, high).Way(gate, y0 + high, 8, 8).Way(56 - gate, y0 + high, 8, 8).Walls();
        s.Hole(28, y0, 8, high, true);   // (the short way between the stairs is broken)
        foreach (var (x, j, w, h) in holes)
        {
            s.Hole(x, j, w, h, true);
        }
        foreach (var (x, j, w, h) in lands)
        {
            s.Fill(x, j, w, h);
        }
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        EdgeWinds(s, r, step);
        foreach (var (x, j) in chests)
        {
            EdgeChest(s, x, j);
        }
        Shelter(s, r, y, step switch { 1 => 3, 8 or 9 => 6, _ => 4 }, even);
        EdgeFurnish(s, r, y);
        return s;
    }

    private static void EdgeChest(Storey s, int cx, int cy)
    {
        foreach (int k in Enumerable.Range(0, 49).OrderBy(k => Math.Abs(k % 7 - 3) + Math.Abs(k / 7 - 3) + s.ByTheEdge(cx + k % 7 - 3, cy + k / 7 - 3)))
        {
            int x = cx + k % 7 - 3, y = cy + k / 7 - 3;
            if (Bare(s, x, y, 2, 2) && s.Stand(x, y + 2))
            {
                s.Chests.Add((x, y));
                Stands(s, x, y, 2, 2);
                Taken(s, x - 1, y + 2, 4, 2);
                return;
            }
        }
    }

    // free floor in the open air, one tile more on every side (nothing stands on an edge)
    private static bool Bare(Storey s, int x, int y, int w, int h)
    {
        for (int j = y - 1; j <= y + h; j++)
        {
            for (int i = x - 1; i <= x + w; i++)
            {
                if (s.At(i, j) != Storey.Floor || !s.IsOutside(i, j) || s.Taken.Contains(j * N + i))
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static void Taken(Storey s, int x, int y, int w, int h)
    {
        for (int j = y; j < y + h; j++)
        {
            for (int i = x; i < x + w; i++)
            {
                s.Taken.Add(j * N + i);
            }
        }
    }

    private static void Stands(Storey s, int x, int y, int w, int h)
    {
        s.Put(x, y, w, h);
        Taken(s, x, y, w, h);
    }

    // does everything stay as wide as it was with these things on the floor?
    private static bool StaysOpen(Storey s, int rooms, params (int X, int Y, int W, int H)[] things)
    {
        var mine = new HashSet<int>();
        foreach (var (x, y, w, h) in things)
        {
            for (int k = 0; k < w * h; k++)
            {
                int t = (y + k / w) * N + x + k % w;
                if (!s.Body.Contains(t))
                {
                    mine.Add(t);
                }
            }
        }
        s.Body.UnionWith(mine);
        bool open = s.Rooms() <= rooms && s.Roomy() && s.Whole(out _) && s.Pockets() == 0;
        s.Body.ExceptWith(mine);
        return open;
    }

    // Low walls across the wind, and columns, along the way from stairs to stairs: from one to the next it is not far.
    private static void Shelter(Storey s, Rng r, int first, int many, bool even)
    {
        var way = Way(s.Stand, (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999);
        if (way == null)
        {
            return;
        }
        int rooms = s.Rooms();
        for (int k = 0; k < many; k++)
        {
            var wind = s.Winds[k % s.Winds.Count];
            // where on the way it still blows, and how far from the next calm place
            var calm = s.Lee(wind);
            var far = new int[way.Count];
            int run = 99;
            for (int i = 0; i < way.Count; i++)
            {
                run = calm[way[i].Y * N + way[i].X] ? 0 : run + 1;
                far[i] = run;
            }
            run = 99;
            for (int i = way.Count - 1; i >= 0; i--)
            {
                run = calm[way[i].Y * N + way[i].X] ? 0 : run + 1;
                far[i] = Math.Min(far[i], run);
            }
            var worth = new int[N * N];
            for (int i = 0; i < way.Count; i++)
            {
                // (nobody walks along the wall by a ruler: a little less some tiles beside it)
                for (int n = 0; n < 121; n++)
                {
                    int dx = n % 11 - 5, dy = n / 11 - 5, t = (way[i].Y + dy) * N + way[i].X + dx;
                    if ((uint)t < N * N)
                    {
                        worth[t] = Math.Max(worth[t], Math.Min(far[i], 24) * (8 - Math.Max(Math.Abs(dx), Math.Abs(dy))) / 8);
                    }
                }
            }
            (int X, int Y, int W, int H) best = default;
            float most = 16;
            foreach (int size in new[] { 6, 4, 2 })
            {
                if (size == 2 && best != default)
                {
                    break;   // (a single stone only where nothing wider has room)
                }
                int w = wind.X != 0 ? 2 : size, h = wind.X != 0 ? size : 2;
                for (int y = first + 4; y + h < 62; y++)
                {
                    for (int x = 4; x + w < 60; x++)
                    {
                        if ((x & 1) != 0 || (y & 1) != 0 || !Bare(s, x, y, w, h) || s.Breaks.Any(b => x < b.X + b.W + 5 && b.X < x + w + 5 && y < b.Y + b.H + 5 && b.Y < y + h + 5) || even && !(x + w <= 30 || x == 32 - w / 2))
                        {
                            continue;
                        }
                        float gain = 0;
                        for (int n = 0; n < w * h; n++)
                        {
                            for (int d = 1; d <= 8; d++)
                            {
                                int i = x + n % w + wind.X * d, j = y + n / w + wind.Y * d;
                                gain += (uint)i < N && (uint)j < N ? worth[j * N + i] : 0;
                                i = 63 - i;
                                gain += even && (uint)i < N && (uint)j < N ? worth[j * N + i] : 0;
                            }
                        }
                        gain = gain / size * (.7f + .6f * r.Part());
                        if (gain > most && StaysOpen(s, rooms, (x, y, w, h), even ? (64 - x - w, y, w, h) : (x, y, w, h)))
                        {
                            most = gain;
                            best = (x, y, w, h);
                        }
                    }
                }
            }
            if (best == default)
            {
                continue;
            }
            Break(s, best);
            if (even && best.X + best.W <= 32)
            {
                Break(s, (64 - best.X - best.W, best.Y, best.W, best.H));
            }
        }
    }

    // a low wall of the game's own stone blocks; the sand lies behind it
    private static void Break(Storey s, (int X, int Y, int W, int H) at)
    {
        for (int k = 0; k < at.W * at.H / 4; k++)
        {
            s.Piece(1, 0x5e, at.X + k % (at.W / 2) * 2, at.Y + k / (at.W / 2) * 2);
        }
        s.Breaks.Add(at);
        Stands(s, at.X, at.Y, at.W, at.H);
    }

    // lamps at the rims, pots indoors, places for foes
    private static void EdgeFurnish(Storey s, Rng r, int first)
    {
        int rooms = s.Rooms();
        bool Rim(int x, int y) => Enumerable.Range(0, 36).Any(k => s.At(x - 2 + k % 6, y - 2 + k / 6) is Storey.Air or Storey.Pit);
        int lamps = 2 * r.Range(1, 2), pots = 2 * r.Range(1, 2);
        for (int k = 0; k < 200 && s.Torches.Count < lamps; k++)
        {
            int x = r.Range(5, 29), y = r.Range(first + 1, 56), m = 62 - x;
            if (Bare(s, x, y, 2, 2) && Bare(s, m, y, 2, 2) && Rim(x, y) && Rim(m, y) && s.Torches.All(t => Math.Abs(t.X - x) + Math.Abs(t.Y - y) > 12) && StaysOpen(s, rooms, (x, y, 2, 2), (m, y, 2, 2)))
            {
                foreach (int at in new[] { x, m })
                {
                    s.Torches.Add((at, y));
                    Stands(s, at, y, 2, 2);
                    Taken(s, at - 1, y - 1, 4, 4);
                }
            }
        }
        for (int k = 0; k < 60 && s.Pots.Count < pots; k++)
        {
            int x = r.Range(8, 25), y = r.Range(Storeys.Top + 9, first - 10);
            bool Free(int px) => s.Inside(px, y, 2, 2) && !s.IsOutside(px, y) && Enumerable.Range(0, 4).All(n => !s.Taken.Contains((y + n / 2) * N + px + n % 2)) && s.NearWall(px, y, 1)
                && !(y < Storeys.Top + 12 && (px + 2 > s.Up.X - 3 && px < s.Up.X + 7 || px + 2 > s.Down.X - 3 && px < s.Down.X + 7)) && !Enumerable.Range(0, 16).Any(n => s.At(px - 1 + n % 4, y - 1 + n / 4) == Storey.Pit);
            if (Free(x) && Free(62 - x) && StaysOpen(s, rooms, (x, y, 2, 2), (62 - x, y, 2, 2)))
            {
                foreach (int at in new[] { x, 62 - x })
                {
                    s.Pots.Add((at, y));
                    Stands(s, at, y, 2, 2);
                }
            }
        }
        for (int k = 0; k < 400 && s.Foes.Count < 6; k++)
        {
            int x = r.Range(5, 57), y = r.Range(first + 2, 58);
            if (Bare(s, x, y, 2, 2))
            {
                s.Foes.Add((x, y));
                Taken(s, x - 2, y - 2, 6, 6);
            }
        }
    }

    // ---- the captain's platform: a wind that takes turns from both sides

    private static void EdgeArena(Storey s, ulong seed, int floor)
    {
        bool side = new Rng(seed, floor, Rng.Purpose("winds")).Chance(50);
        s.Winds.Add(side ? (1, 0) : (-1, 0));
        s.Winds.Add(side ? (-1, 0) : (1, 0));
    }

    // ---- the riddle of the 6th floor: he turns the weathercock, the wind rolls the ball, and it has to stop on the plate

    private static readonly (int X, int Y)[] s_winds = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    private static Storey WindField(Rng r, Storeys.Section q, int floor)
    {
        const int y0 = Storeys.Top + 4, first = y0 + 14, x0 = 8, wide = 48, high = 28;
        var s = new Storey { Look = q.Look, Name = "windfield", Trick = Trick.Edge, IsRiddle = true };
        s.Hall(8, y0, 48, 6).Way(14, y0 + 6, 8, 8).Way(42, y0 + 6, 8, 8);
        s.Open(x0, first, wide, high - 4).Open(x0 + 6, first + high - 4, wide - 12, 4).Walls();
        s.Hole(28, y0, 8, 6, true);
        // one or two wells, and a low wall before each gate: the ball never comes into the hall
        int wells = r.Range(1, 2);
        for (int k = 0; k < 40 && wells > 0; k++)
        {
            int x = r.Even(12, 46), y = r.Even(first + 8, first + 20), w = r.Even(4, 8);
            if (Math.Abs(x + w / 2 - 32) > 4 + w / 2 + 2 && s.Inside(x - 4, y - 4, w + 8, 12))
            {
                s.Hole(x, y, w, 4);
                wells--;
            }
        }
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        Break(s, (14, first + 4, 8, 2));
        Break(s, (42, first + 4, 8, 2));
        s.Cock = (30, first + 14);
        Stands(s, s.Cock.X, s.Cock.Y, 2, 2);
        Taken(s, s.Cock.X - 4, s.Cock.Y - 4, 10, 10);
        int rooms = s.Rooms();
        int stones = r.Range(7, 10);
        for (int k = 0; k < 200 && stones > 0; k++)
        {
            int shape = r.Below(4), w = shape == 1 ? 4 : 2, h = shape == 2 ? 4 : 2, x = r.Even(x0 + 2, x0 + wide - 2 - w), y = r.Even(first + 6, first + high - 2 - h);
            if (Bare(s, x, y, w, h) && StaysOpen(s, rooms, (x, y, w, h)))
            {
                Break(s, (x, y, w, h));
                Taken(s, x - 2, y - 2, w + 4, h + 4);
                stones--;
            }
        }
        s.Breaks.Clear();   // (no sand here: the wind comes from everywhere)
        s.Winds.AddRange(s_winds);
        int plates = floor < 60 ? 1 : 2;
        var starts = new List<(int X, int Y)>();
        for (int y = first + 6; y < first + high - 4; y += 2)
        {
            for (int x = x0 + 4; x < x0 + wide - 4; x += 2)
            {
                if (Bare(s, x, y, 2, 2))
                {
                    starts.Add((x, y));
                }
            }
        }
        for (int k = 0; k < 30 && starts.Count > 0; k++)
        {
            s.Basket = r.Of(starts);
            if (Lay(s, r, plates))
            {
                Taken(s, s.Basket.X - 1, s.Basket.Y - 1, 4, 4);
                foreach (var (x, y) in s.Plates)
                {
                    Taken(s, x - 1, y - 1, 4, 4);
                }
                EdgeFurnish(s, r, 999);
                // (what the foes' places want is not in the ball's way)
                for (int n = 0; n < 400 && s.Foes.Count < 5; n++)
                {
                    int x = r.Range(x0 + 2, x0 + wide - 4), y = r.Range(first + 7, first + high - 3);
                    if (Bare(s, x, y, 2, 2))
                    {
                        s.Foes.Add((x, y));
                        Taken(s, x - 2, y - 2, 6, 6);
                    }
                }
                return s;
            }
        }
        return null;
    }

    // the plates: where the ball comes to rest after four to seven gusts and not before, and it never gets stuck for good
    private static bool Lay(Storey s, Rng r, int plates)
    {
        s.Plates.Clear();
        s.Answer.Clear();
        var from = s.Basket;
        int least = plates == 1 ? 4 : 2, most = plates == 1 ? 6 : 4;
        for (int k = 0; k < plates; k++)
        {
            var steps = Rolls(s, from);
            var fit = steps.Where(p => p.Value.Step >= least && p.Value.Step <= most && Math.Abs(p.Key.X - s.Basket.X) + Math.Abs(p.Key.Y - s.Basket.Y) > 8
                && !OnRim(s, p.Key) && (Math.Abs(p.Key.X - s.Cock.X) > 4 || Math.Abs(p.Key.Y - s.Cock.Y) > 6) && !s.Plates.Contains(p.Key)).Select(p => p.Key).OrderBy(p => p.Y * N + p.X).ToList();
            if (fit.Count == 0)
            {
                return false;
            }
            var plate = r.Of(fit);
            // from wherever it may lie: a way to the plate, or over an edge
            foreach (var at in steps.Keys)
            {
                var on = Rolls(s, at);
                if (!on.ContainsKey(plate) && !on.Keys.Any(p => s_winds.Any(w => !s.Roll(p, w).Rests)))
                {
                    return false;
                }
            }
            var way = new List<(int X, int Y)>();
            for (var at = plate; at != from; at = steps[at].From)
            {
                way.Add(steps[at].Wind);
            }
            way.Reverse();
            s.Answer.AddRange(way);
            s.Plates.Add(plate);
            from = plate;
        }
        return s.Answer.Count is >= 4 and <= 7;
    }

    private static bool OnRim(Storey s, (int X, int Y) cell) => Enumerable.Range(0, 16).Any(k => s.At(cell.X - 1 + k % 4, cell.Y - 1 + k / 4) is Storey.Air or Storey.Pit);

    /// Every place where the ball can come to rest from here: after how many gusts, from where, with which wind.
    public static Dictionary<(int X, int Y), (int Step, (int X, int Y) From, (int X, int Y) Wind)> Rolls(Storey s, (int X, int Y) from)
    {
        var all = new Dictionary<(int X, int Y), (int Step, (int X, int Y) From, (int X, int Y) Wind)> { [from] = (0, from, default) };
        var next = new Queue<(int X, int Y)>([from]);
        while (next.TryDequeue(out var at))
        {
            foreach (var wind in s_winds)
            {
                var (to, rests) = s.Roll(at, wind);
                if (rests && all.TryAdd(to, (all[at].Step + 1, at, wind)))
                {
                    next.Enqueue(to);
                }
            }
        }
        return all;
    }

    /// The next gust that brings the ball nearer to this plate; null: only a new ball helps.
    public static (int X, int Y)? NextWind(Storey s, (int X, int Y) ball, (int X, int Y) plate)
    {
        var steps = Rolls(s, ball);
        if (ball == plate || !steps.ContainsKey(plate))
        {
            return null;
        }
        var at = plate;
        while (steps[at].From != ball)
        {
            at = steps[at].From;
        }
        return steps[at].Wind;
    }
}
