namespace HyruleBelow;

// Block 2: brittle stones. They lie in straight strips from wall to wall (or to a hole), right across the way from stairs
// to stairs: nobody gets past without crossing one. A strip is made of whole stones of 16 x 16 pixels.
internal static partial class TrickPlan
{
    private const int N = Storey.N, C = N / 2;   // C: stones to a side

    // how deep the strips of a step are (stones along the way), one entry for every time the way is cut
    private static int[] Strips(int step) => step switch
    {
        1 => [3],
        2 => [5],
        3 => [3, 4],
        7 => [7],
        9 => [4, 3, 3],
        _ => [3],
    };

    private static bool CrumbleFit(Storey s, ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1;
        var r = new Rng(seed, floor, Rng.Purpose("brittle"));
        s.Grain = 16;
        // by stone: is there floor, and may all of it fall?
        bool[] ground = new bool[C * C], holds = new bool[C * C];
        for (int t = 0; t < N * N; t++)
        {
            int c = (t >> 7) * C + ((t & 63) >> 1);
            if (s.M[t] == Storey.Floor)
            {
                ground[c] = true;
                holds[c] |= !IsBare(s, t & 63, t >> 6);
            }
        }
        var stones = new HashSet<int>();
        if (step == 8)
        {
            Brave(s, r, ground, holds, stones);
        }
        else
        {
            // where a deep strip does not fit, two or three shallow ones do
            foreach (int deep in Strips(step))
            {
                for (int left = deep, next = deep; left >= 2 && next >= 2; next = Math.Min(next, left))
                {
                    if (Cut(s, r, next, ground, holds, stones))
                    {
                        left -= next;
                    }
                    else
                    {
                        next--;
                    }
                }
            }
        }
        foreach (int c in stones)
        {
            int x = c % C * 2, y = c / C * 2;
            s.Square(x, y, Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2).Where(t => s.M[t] == Storey.Floor), 3);
        }
        if (stones.Count >= 4 && !s.IsAvoidable())
        {
            return true;
        }
        Debug?.Invoke($"floor {floor} {s.Name}: {stones.Count} stones, avoidable {s.IsAvoidable()}");
        Clear(s);
        return false;
    }

    // Cuts every way between the stairs once: strips are laid across the shortest way that is left, until there is none.
    // Those that were there before stay out of it. False: no strip fits (then nothing is added).
    private static bool Cut(Storey s, Rng r, int deep, bool[] ground, bool[] holds, HashSet<int> stones)
    {
        var mine = new HashSet<int>();
        bool Firm(int x, int y)
        {
            for (int k = 0; k < 4; k++)
            {
                if (mine.Contains((y + k / 2) / 2 * C + (x + k % 2) / 2))
                {
                    return false;
                }
            }
            return s.Stand(x, y);
        }
        for (int turn = 0; turn < 8; turn++)
        {
            var way = Way(Firm, (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999);
            if (way == null)
            {
                stones.UnionWith(mine);
                return mine.Count > 0;
            }
            var on = way.Select(p => p.Y / 2 * C + p.X / 2).ToHashSet();
            var fit = new List<HashSet<int>>();
            for (int k = 0; k < 2 * C; k++)
            {
                foreach (var strip in StripsAt(k < C, k % C, deep, ground))
                {
                    if (!strip.Overlaps(on) || strip.Count > 150 || strip.Any(c => holds[c] || mine.Contains(c) || Beside(c, stones)))
                    {
                        continue;
                    }
                    // right across the way: without it he has to go a long way round, or there is none
                    int first = way.FindIndex(p => Touches(p, strip)), last = way.FindLastIndex(p => Touches(p, strip));
                    if (first < 1 || last >= way.Count - 1)
                    {
                        continue;
                    }
                    bool Without(int x, int y) => Firm(x, y) && !Touches((x, y), strip);
                    if (Way(Without, way[first - 1], way[last + 1], last - first + 26) == null)
                    {
                        fit.Add(strip);
                    }
                }
            }
            if (fit.Count == 0)
            {
                return false;
            }
            mine.UnionWith(r.Of(fit));
        }
        return false;
    }

    private static bool Touches((int X, int Y) p, HashSet<int> strip)
    {
        for (int k = 0; k < 4; k++)
        {
            if (strip.Contains((p.Y + k / 2) / 2 * C + (p.X + k % 2) / 2))
            {
                return true;
            }
        }
        return false;
    }

    private static bool Beside(int c, HashSet<int> stones)
    {
        for (int k = 0; k < 25 && stones.Count > 0; k++)
        {
            int x = c % C + k % 5 - 2, y = c / C + k / 5 - 2;
            if (x is >= 0 and < C && y is >= 0 and < C && stones.Contains(y * C + x))
            {
                return true;
            }
        }
        return false;
    }

    // the pieces of floor in some rows (flat) or columns of stones, each from wall to wall
    private static IEnumerable<HashSet<int>> StripsAt(bool flat, int at, int deep, bool[] ground)
    {
        if (at + deep > C)
        {
            yield break;
        }
        bool In(int x, int y) => x is >= 0 and < C && y is >= 0 and < C && (flat ? y >= at && y < at + deep : x >= at && x < at + deep) && ground[y * C + x];
        var seen = new HashSet<int>();
        for (int k = 0; k < C * deep; k++)
        {
            int x = flat ? k / deep : at + k % deep, y = flat ? at + k % deep : k / deep;
            if (!In(x, y) || seen.Contains(y * C + x))
            {
                continue;
            }
            var strip = new HashSet<int>();
            var next = new Stack<(int X, int Y)>([(x, y)]);
            while (next.TryPop(out var p))
            {
                if (In(p.X, p.Y) && strip.Add(p.Y * C + p.X))
                {
                    next.Push((p.X - 1, p.Y));
                    next.Push((p.X + 1, p.Y));
                    next.Push((p.X, p.Y - 1));
                    next.Push((p.X, p.Y + 1));
                }
            }
            seen.UnionWith(strip);
            // full depth somewhere: not only a corner that reaches into these rows
            if (strip.GroupBy(c => flat ? c % C : c / C).Any(g => g.Count() == deep))
            {
                yield return strip;
            }
        }
    }

    // the shortest way on foot, both ends in it; null: none, or it is longer than that
    private static List<(int X, int Y)> Way(Func<int, int, bool> stand, (int X, int Y) from, (int X, int Y) to, int longest)
    {
        var back = new int[N * N];
        var steps = new int[N * N];
        Array.Fill(back, -1);
        var next = new Queue<int>();
        int start = from.Y * N + from.X, goal = to.Y * N + to.X;
        back[start] = start;
        next.Enqueue(start);
        while (next.TryDequeue(out int t))
        {
            if (t == goal)
            {
                var way = new List<(int X, int Y)>();
                for (; ; t = back[t])
                {
                    way.Add((t % N, t / N));
                    if (t == start)
                    {
                        way.Reverse();
                        return way;
                    }
                }
            }
            if (steps[t] >= longest)
            {
                continue;
            }
            for (int k = 0; k < 4; k++)
            {
                int x = t % N + (k == 0 ? -1 : k == 1 ? 1 : 0), y = t / N + (k == 2 ? -1 : k == 3 ? 1 : 0);
                if (x is >= 0 and < N && y is >= 0 and < N && back[y * N + x] < 0 && stand(x, y))
                {
                    back[y * N + x] = t;
                    steps[y * N + x] = steps[t] + 1;
                    next.Enqueue(y * N + x);
                }
            }
        }
        return null;
    }

    // the brave floor: everything below the stairs' own ground, but for the plinths of what stands there and some places to rest
    private static void Brave(Storey s, Rng r, bool[] ground, bool[] holds, HashSet<int> stones)
    {
        int first = (Storeys.Top + 14) / 2 + r.Below(3);
        for (int c = first * C; c < C * C; c++)
        {
            if (ground[c] && !holds[c])
            {
                stones.Add(c);
            }
        }
        for (int k = 0; k < 4; k++)
        {
            int x = r.Range(3, C - 6), y = r.Range(first + 3, C - 5);
            for (int i = 0; i < 9; i++)
            {
                stones.Remove((y + i / 3) * C + x + i % 3);
            }
        }
    }

    public static Action<string> Debug;

    /// Takes a trick's squares out again (the plan did not work).
    private static void Clear(Storey s)
    {
        Array.Clear(s.Kind);
        s.Loose.Clear();
        s.Ledges.Clear();
        s.Squares.Clear();
        s.Gaps.Clear();
        s.Stars.Clear();
        s.Ferries.Clear();
        s.Answer.Clear();
        foreach (var (x, y) in s.Orbs)
        {
            s.Body.ExceptWith(Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2));
        }
        s.Orbs.Clear();
        s.Fields.Clear();
        s.Blocked.Clear();
    }

    // the captain's platform: its border does not hold, two or three stones deep; before the gate and under the lamps it does
    private static void CrumbleArena(Storey s, ulong seed, int floor)
    {
        const int first = Storeys.Top + 18;
        int deep = 2 * (floor < 40 ? 2 : 3);
        s.Grain = 16;
        bool Edge(int x, int y)
        {
            for (int j = y - deep; j < y + 2 + deep; j += 2)
            {
                for (int i = x - deep; i < x + 2 + deep; i += 2)
                {
                    if (j >= first && s.At(i, j) == Storey.Air)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        var stones = new List<(int X, int Y)>();
        for (int y = first + 4; y < N; y += 2)
        {
            for (int x = 0; x < N; x += 2)
            {
                bool all = Enumerable.Range(0, 4).All(k => IsBare(s, x + k % 2, y + k / 2));
                if (all && Edge(x, y))
                {
                    stones.Add((x, y));
                }
            }
        }
        foreach (var (x, y) in stones)
        {
            s.Square(x, y, Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2), 3);
        }
    }

    // ---- the riddle of the 6th floor: a field of big stones over the sky, each of which carries him once

    private const int FieldX = 20, FieldY = Storeys.Top + 14, Columns = 6, Rows = 6;

    /// The left upper corner of a stone of the field, in room pixels.
    public static (int X, int Y) FieldPlace((int X, int Y) stone) => ((FieldX + stone.X * 4) * 8, (FieldY + stone.Y * 4) * 8);

    private static Storey CrumbleOwn(ulong seed, int floor, Storeys.Section q)
    {
        if ((floor - 1) % 10 + 1 != 6)
        {
            return null;
        }
        var r = new Rng(seed, floor, Rng.Purpose("field"));
        var s = new Storey { Look = q.Look, Name = "field", Trick = Trick.Crumble, IsRiddle = true };
        const int y0 = Storeys.Top + 4;
        s.Hall(8, y0, 48, 38, 6).Walls();
        s.Hole(28, y0, 8, 10, true).Hole(FieldX, FieldY - 2, Columns * 4, 32, true);
        s.StairsUp(q.B, Storeys.Top);
        s.StairsDown(q.A, Storeys.Top);
        s.Ledge();
        // from bank to bank, every stone once: longer in the later blocks
        bool right = q.A > q.B;
        int least = Math.Min(18, 9 + (floor - 1) / 10);
        for (int k = 0; k < 4000 && s.Answer.Count == 0; k++)
        {
            var way = new List<(int X, int Y)> { (right ? Columns - 1 : 0, r.Below(Rows)) };
            int length = least + r.Below(4);
            while (true)
            {
                var (x, y) = way[^1];
                if (way.Count >= least && x == (right ? 0 : Columns - 1))
                {
                    s.Answer.AddRange(way);
                    break;
                }
                var free = new List<(int X, int Y)>();
                foreach (var to in new[] { (X: x - 1, Y: y), (X: x + 1, Y: y), (X: x, Y: y - 1), (X: x, Y: y + 1) })
                {
                    if (to.X is >= 0 and < Columns && to.Y is >= 0 and < Rows && !way.Contains(to))
                    {
                        free.Add(to);
                    }
                }
                if (free.Count == 0 || way.Count > length + 3)
                {
                    break;
                }
                way.Add(r.Of(free));
            }
        }
        foreach (var (x, y) in s.Answer)
        {
            int tx = FieldX + x * 4, ty = FieldY + y * 4;
            s.Fill(tx, ty, 4, 4);
            s.Square(tx, ty, Enumerable.Range(0, 16).Select(k => (ty + k / 4) * N + tx + k % 4), 3);
        }
        foreach (int x in new[] { 10, 52 })
        {
            foreach (int y in new[] { y0 + 12, y0 + 28 })
            {
                s.Torches.Add((x, y));
                s.Put(x, y, 2, 2);
            }
        }
        foreach (int x in new[] { 14, 48 })
        {
            foreach (int y in new[] { y0 + 14, y0 + 21, y0 + 30 })
            {
                s.Foes.Add((x, y));
            }
        }
        s.Whole(out _);
        return s;
    }
}
