namespace HyruleBelow;

// Block 8: sheets of ice. A few large ones with round corners, across the way from stairs to stairs. The higher he is the more
// of the floor they cover and the nearer they come to the edges; but where a way is narrow the ground always holds.
internal static partial class TrickPlan
{
    private static bool IceFit(Storey s, ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1;
        var r = new Rng(seed, floor, Rng.Purpose("ice") - 977 * s.Foes.Count - s.Pots.Count);
        // how much of the free ground (percent), and how many tiles it keeps from an edge
        var (much, keep) = step switch { 1 => (38, 3), 2 => (48, 2), 7 => (52, 2), 8 => (74, 0), _ => (62, 0) };
        var free = Quiet(s, 2, true);
        // up to the slanted walls too: a sheet does not end in steps before them
        foreach (int t in Enumerable.Range(0, N * N).Where(t => !free[t] && s.M[t] == Storey.Floor && !s.Rim.Contains(t) && IsAtSlant(s, t)).ToArray())
        {
            free[t] = Enumerable.Range(0, 25).Any(k => free[Math.Clamp(t / N + k / 5 - 2, 0, N - 1) * N + Math.Clamp(t % N + k % 5 - 2, 0, N - 1)]);
        }
        // wide places: somewhere in a square of 8 x 8 tiles of floor
        var wide = new bool[N * N];
        for (int y = 0; y + 8 <= N; y++)
        {
            for (int x = 0; x + 8 <= N; x++)
            {
                if (s.Inside(x, y, 8, 8))
                {
                    for (int k = 0; k < 64; k++)
                    {
                        wide[(y + k / 8) * N + x + k % 8] = true;
                    }
                }
            }
        }
        int ground = 0;
        for (int t = 0; t < N * N; t++)
        {
            int near = 9;   // to the next edge
            for (int k = 0; k < 49 && free[t]; k++)
            {
                int dx = k % 7 - 3, dy = k / 7 - 3;
                if (s.At(t % N + dx, t / N + dy) is Storey.Pit or Storey.Air)
                {
                    near = Math.Min(near, Math.Max(Math.Abs(dx), Math.Abs(dy)));
                }
            }
            free[t] &= near > keep && (near > 3 || wide[t]);
            ground += free[t] ? 1 : 0;
        }
        var way = Way(s.Stand, (s.Down.X + 1, s.Down.Y + 6), (s.Up.X + 1, s.Up.Y + 6), 9999);
        if (way == null || ground < 120)
        {
            Debug?.Invoke($"floor {floor} {s.Name}: only {ground} tiles for ice");
            return false;
        }
        var places = Enumerable.Range(0, N * N).Where(t => free[t]).ToList();
        var along = Along(way, 4);
        var onWay = places.Where(t => along[t]).ToList();
        for (int turn = 0; turn < 3; turn++, much = much * 4 / 5)
        {
            if (Freeze(s, r, free, places, onWay, ground * much / 100))
            {
                return true;
            }
            Debug?.Invoke($"floor {floor} {s.Name}: {s.Kind.Count(k => k == Storey.Frozen)} of {ground} tiles, {onWay.Count(t => s.Kind[t] == Storey.Frozen)} near the way of {onWay.Count}, firm {Footing(s)}");
            Array.Clear(s.Kind);
        }
        return false;
    }

    private static bool IsAtSlant(Storey s, int t) => Enumerable.Range(0, 9).Any(k => s.Seam.ContainsKey(t + (k / 3 - 1) * N + k % 3 - 1)) && !Enumerable.Range(0, 25).Any(k => s.Body.Contains(t + (k / 5 - 2) * N + k % 5 - 2));

    // round sheets, first where he comes along, until so many tiles are covered
    private static bool Freeze(Storey s, Rng r, bool[] free, List<int> places, List<int> onWay, int most)
    {
        var ice = new bool[N * N];
        int covered = 0;
        for (int k = 0; k < 14 && covered < most; k++)
        {
            int at = k % 2 == 0 && onWay.Count > 0 ? r.Of(onWay) : r.Of(places);
            float cx = at % N + .5f, cy = at / N + .5f, a = r.Range(6, 12), b = r.Range(5, 10);
            for (int t = 0; t < N * N; t++)
            {
                float dx = Math.Abs(t % N + .5f - cx) / a, dy = Math.Abs(t / N + .5f - cy) / b;
                if (free[t] && !ice[t] && dx * dx * dx + dy * dy * dy < 1)
                {
                    ice[t] = true;
                    covered++;
                }
            }
        }
        // round it: a tile becomes what most of the floor around it is, again and again
        for (int again = 0; again < 5; again++)
        {
            var before = (bool[])ice.Clone();
            foreach (int t in places)
            {
                int mine = 0, all = 0;
                for (int k = 0; k < 49; k++)
                {
                    int i = t % N + k % 7 - 3, j = t / N + k / 7 - 3;
                    if (s.At(i, j) == Storey.Floor)
                    {
                        all++;
                        mine += before[j * N + i] ? 1 : 0;
                    }
                }
                ice[t] = mine * 2 > all || before[t] && mine * 2 == all;
            }
        }
        // nothing thin: every tile of it belongs to a square of 4 x 4; and what is small is no sheet
        ice = Thick(ice, 4);
        var seen = new bool[N * N];
        covered = 0;
        for (int t = 0; t < N * N; t++)
        {
            if (!ice[t] || seen[t])
            {
                continue;
            }
            var sheet = new List<int>();
            var next = new Stack<int>([t]);
            seen[t] = true;
            while (next.TryPop(out int n))
            {
                sheet.Add(n);
                foreach (int m in new[] { n - 1, n + 1, n - N, n + N })
                {
                    if (m is >= 0 and < N * N && ice[m] && !seen[m])
                    {
                        seen[m] = true;
                        next.Push(m);
                    }
                }
            }
            if (sheet.Count < 24)
            {
                continue;
            }
            covered += sheet.Count;
            foreach (int n in sheet)
            {
                s.Kind[n] = Storey.Frozen;
            }
        }
        int crossed = onWay.Count(t => s.Kind[t] == Storey.Frozen);
        return covered >= most / 2 && crossed >= Math.Min(40, onWay.Count / 3) && crossed > 0 && Footing(s) >= 40;
    }

    // what is left when everything narrower than a square of that side is taken away
    private static bool[] Thick(bool[] from, int side)
    {
        var thick = new bool[N * N];
        for (int y = 0; y + side <= N; y++)
        {
            for (int x = 0; x + side <= N; x++)
            {
                bool all = true;
                for (int k = 0; k < side * side && all; k++)
                {
                    all = from[(y + k / side) * N + x + k % side];
                }
                for (int k = 0; k < side * side && all; k++)
                {
                    thick[(y + k / side) * N + x + k % side] = true;
                }
            }
        }
        return thick;
    }
}
