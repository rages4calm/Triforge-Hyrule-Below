namespace HyruleBelow;

// Block 9: rows of blocks right across the way, orange ones and blue ones. One colour is up, the other one lies in the
// floor, and an orb changes that. The rows come in turns of colour, so that he needs an orb on both sides of a row: every
// piece of floor on which he could be shut in has one of its own.
internal static partial class TrickPlan
{
    // the rows on the way from stairs to stairs: how deep (in blocks), and the colour of the first one (5 up, 6 down, 0 by chance)
    private static (int[] Deep, byte First, int Chest) BlockRows(int step, Rng r) => step switch
    {
        1 => ([2], 5, 0),                                    // one row and an orb: that is how it works
        2 => ([2, 2], 0, 0),
        7 => (r.Chance(50) ? [3, 2] : [2, 3], 0, 40),
        8 => ([2, 1, 2], 5, 60),
        9 => ([2, 2, 2], 0, 60),
        _ => ([2, 2], 0, 60),                                // (the last block)
    };

    /// Puts the coloured blocks into an ordinary storey. False: they do not fit here.
    private static bool BlocksFit(Storey s, ulong seed, int floor)
    {
        int step = floor > 90 ? 0 : (floor - 1) % 10 + 1;
        var r = new Rng(seed, floor, Rng.Purpose("blocks"));
        var foes = s.Foes.ToArray();
        var cuts = new Cuts(s, r);
        string why = "no way";
        for (int turn = 0; turn < 16 && cuts.Way != null; turn++)
        {
            why = LayRows(s, r, step, turn, cuts);
            if (why == null)
            {
                s.SetBlocks(0);
                return true;
            }
            Clear(s);
            s.Foes.Clear();
            s.Foes.AddRange(foes);
        }
        Debug?.Invoke($"floor {floor} {s.Name}: blocks: {why}");
        return false;
    }

    // null: done; else what does not fit
    private static string LayRows(Storey s, Rng r, int step, int turn, Cuts cuts)
    {
        var (deep, first, chest) = BlockRows(step, r);
        if (turn >= 8 && deep.Length > 2)
        {
            deep = deep[..2];   // (not enough room for three)
        }
        var rows = new List<HashSet<int>>();
        foreach (int wanted in deep)
        {
            for (int d = wanted; d >= 1; d--)
            {
                var free = cuts.Of(d).Where(cut => cut.Count <= 64 && !rows.Exists(other => IsNear(cut, other)) && IsStraight(s, cut)).ToList();
                if (free.Count > 0)
                {
                    rows.Add(r.Of(free));
                    break;
                }
            }
        }
        if (rows.Count == 0 || rows.Count < Math.Min(2, deep.Length) && turn < 8)
        {
            return $"{rows.Count} rows of {deep.Length}";
        }
        rows = [.. rows.OrderBy(row => cuts.Way.FindIndex(p => Touches(p, row)))];
        if (first == 0)
        {
            first = (byte)(r.Chance(75) ? 5 : 6);   // (up: he has to do something at once)
        }
        if (rows.Count == 1)
        {
            first = 5;   // (a single row is up at first, or there would be nothing to do)
        }
        for (int k = 0; k < rows.Count; k++)
        {
            Lay(s, rows[k], (byte)(5 + (first - 5 + k) % 2));
        }
        if (r.Chance(chest) && turn < 9)
        {
            ShutTheChest(s, r, rows);
        }
        if (Orbs(s, r, cuts.Way, turn > 3) is { } none)
        {
            return none;
        }
        // nothing starts on a row or at an orb
        s.Foes.RemoveAll(f => !Inside(s, f.X - 1, f.Y - 1, 4, 4) || s.Orbs.Exists(o => Math.Abs(o.X - f.X) < 5 && Math.Abs(o.Y - f.Y) < 5));
        for (int k = 0; k < 300 && s.Foes.Count < 4; k++)
        {
            int x = r.Range(9, 53), y = r.Range(Storeys.Top + 14, 53);
            if (Inside(s, x - 1, y - 1, 4, 4) && s.Orbs.TrueForAll(o => Math.Abs(o.X - x) > 4 || Math.Abs(o.Y - y) > 4) && s.Foes.TrueForAll(f => Math.Abs(f.X - x) > 4 || Math.Abs(f.Y - y) > 4))
            {
                s.Foes.Add((x, y));
            }
        }
        if (s.Foes.Count < 3)
        {
            return "no foes";
        }
        // up without a strike? Then the rows are only decoration
        var idle = s.StepsByState(s.Down.X + 1, s.Down.Y + 6, false);
        if (idle[(s.Up.Y + 6) * N + s.Up.X + 1] >= 0)
        {
            return "no strike needed";
        }
        return !s.Whole(out _) ? "not whole" : !s.Roomy() ? "tight" : s.Pockets() > 0 ? "pockets" : null;
    }

    private static void Lay(Storey s, HashSet<int> row, byte kind)
    {
        foreach (var piece in PiecesOf(row))
        {
            s.AddField(piece.SelectMany(c => Enumerable.Range(0, 4).Select(k => (c / C * 2 + k / 2) * N + c % C * 2 + k % 2)), kind);
        }
    }

    private static List<HashSet<int>> PiecesOf(HashSet<int> stones)
    {
        var pieces = new List<HashSet<int>>();
        var left = stones.ToHashSet();
        while (left.Count > 0)
        {
            var piece = new HashSet<int>();
            var next = new Stack<int>([left.Min()]);
            while (next.TryPop(out int c))
            {
                if (left.Remove(c))
                {
                    piece.Add(c);
                    next.Push(c - C);
                    next.Push(c + C);
                    if (c % C > 0)
                    {
                        next.Push(c - 1);
                    }
                    if (c % C < C - 1)
                    {
                        next.Push(c + 1);
                    }
                }
            }
            pieces.Add(piece);
        }
        return pieces;
    }

    // whole blocks in clean rectangles, and enough of each is seen where it ends at a hole
    private static bool IsStraight(Storey s, HashSet<int> stones)
    {
        if (stones.Any(c => Enumerable.Range(0, 4).Any(k => s.At(c % C * 2 + k % 2, c / C * 2 + k / 2) != Storey.Floor)))
        {
            return false;
        }
        foreach (var piece in PiecesOf(stones))
        {
            int x = piece.Min(c => c % C), y = piece.Min(c => c / C), w = piece.Max(c => c % C) + 1 - x, h = piece.Max(c => c / C) + 1 - y;
            if (w * h != piece.Count)
            {
                return false;
            }
            var seen = Enumerable.Range(0, w * h * 4).Select(k => (X: x * 2 + k % (w * 2), Y: y * 2 + k / (w * 2))).Where(t => !s.BesideAHole(t.Y * N + t.X)).ToList();
            if (seen.Count == 0)
            {
                return false;
            }
            int sw = seen.Max(t => t.X) + 1 - seen.Min(t => t.X), sh = seen.Max(t => t.Y) + 1 - seen.Min(t => t.Y);
            if (sw < 2 || sh < 2 || seen.Count != sw * sh)
            {
                return false;
            }
        }
        return true;
    }

    // closer than six tiles: no room for an orb and a fight between them
    private static bool IsNear(HashSet<int> a, HashSet<int> b) => a.Any(c => b.Any(o => Math.Abs(c % C - o % C) <= 3 && Math.Abs(c / C - o / C) <= 3));

    // one more row, away from the way up, that keeps a chest from him in one of the two states
    private static void ShutTheChest(Storey s, Rng r, List<HashSet<int>> rows)
    {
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
        var good = new List<HashSet<int>>();
        for (int k = 0; k < 4 * C && s.Chests.Count > 0; k++)
        {
            foreach (var strip in StripsAt(k % (2 * C) < C, k % C, 1 + k / (2 * C), ground))
            {
                if (strip.Count <= 24 && !strip.Any(c => holds[c]) && !rows.Exists(row => IsNear(row, strip)) && IsStraight(s, strip) && ShutsAChest(s, strip))
                {
                    good.Add(strip);
                }
            }
        }
        if (good.Count > 0)
        {
            Lay(s, r.Of(good), (byte)(5 + r.Below(2)));
        }
    }

    // without these stones a chest is on a piece of floor of its own, with some room on it
    private static bool ShutsAChest(Storey s, HashSet<int> strip)
    {
        foreach (var (cx, cy) in s.Chests)
        {
            var seen = new HashSet<int>();
            var next = new Stack<int>([(cy + 2) * N + cx]);
            while (next.TryPop(out int t))
            {
                if (t is >= 0 and < N * N && s.Stand(t % N, t / N) && !Touches((t % N, t / N), strip) && seen.Add(t))
                {
                    next.Push(t - 1);
                    next.Push(t + 1);
                    next.Push(t - N);
                    next.Push(t + N);
                }
            }
            if (seen.Count > 50 && !seen.Contains((s.Down.Y + 6) * N + s.Down.X + 1) && !seen.Contains((s.Up.Y + 6) * N + s.Up.X + 1))
            {
                return true;
            }
        }
        return false;
    }

    // an orb on every piece of floor on which he could be shut in; null: done, else what does not fit
    private static string Orbs(Storey s, Rng r, List<(int X, int Y)> way, bool tight)
    {
        bool Firm(int t) => s.Stand(t % N, t / N) && s.IsFirm(t % N, t / N);
        var seen = new bool[N * N];
        var pieces = new List<HashSet<int>>();
        foreach (int start in way.Select(p => p.Y * N + p.X).Concat(Enumerable.Range(0, N * N)))   // (from the stairs down on)
        {
            if (seen[start] || !Firm(start))
            {
                continue;
            }
            var piece = new HashSet<int>();
            var next = new Stack<int>([start]);
            while (next.TryPop(out int t))
            {
                if (t is >= 0 and < N * N && !seen[t] && Firm(t))
                {
                    seen[t] = true;
                    piece.Add(t);
                    next.Push(t - 1);
                    next.Push(t + 1);
                    next.Push(t - N);
                    next.Push(t + N);
                }
            }
            pieces.Add(piece);
        }
        foreach (var piece in pieces)
        {
            var steps = s.StepsByState(s.Down.X + 1, s.Down.Y + 6);
            int any = piece.First();
            if (steps[any] >= 0 && steps[N * N + any] >= 0)
            {
                continue;
            }
            var edge = s.Fields.SelectMany(f => f.Tiles).Where(t => Enumerable.Range(0, 25).Any(k => piece.Contains(t + (k / 5 - 2) * N + k % 5 - 2))).Select(t => (t % N, t / N)).ToList();
            if (edge.Count == 0)
            {
                return "a piece without a row";
            }
            if (Place(s, r, piece.ToList(), edge, way, false, tight) is not { } orb)
            {
                return "no place for an orb";
            }
            s.AddOrb(orb.X, orb.Y);
        }
        return s.Orbs.Count == 0 ? "no orb" : s.Orbs.Count > 6 ? "too many orbs" : null;
    }
}
