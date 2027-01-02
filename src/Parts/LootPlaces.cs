namespace HyruleBelow;

/// Where the special chests stand, as pure logic: the great chest of the treasure floor, and the drop chest: an island in a
/// pit that only the right hole of the floor above reaches. The same tower always gives the same.
internal static class LootPlaces
{
    /// The drop of one block: the island on floor Low, the hole on floor Low + 1 (tiles). Low 0: this block has none.
    public readonly record struct Drop(int Low, int X, int Y, int W, int H, int HoleX, int HoleY, int HoleW, int HoleH);

    private const int N = Storey.N;
    private static readonly Dictionary<(ulong, int), Lazy<Drop>> s_drops = new();

    /// Another climb begins: its floors may be made by other rules.
    public static void Forget()
    {
        lock (s_drops)
        {
            s_drops.Clear();
        }
    }

    /// Called once for every new storey, before anybody reads it.
    public static Storey Furnish(Storey s, ulong seed, int number, string[] looks)
    {
        if (number is < 1 or > 99 || s.Name is "roof" or "arena")
        {
            return s;
        }
        if (number % 10 == 4)
        {
            Treasure(s);
            return s;
        }
        var drop = DropOf(seed, (number - 1) / 10, looks);
        if (drop.Low == number)
        {
            Island(s, drop);
            s.Catch = (drop.X, drop.Y, drop.W, drop.H);
            s.Finds.Add((drop.X + drop.W / 2 - 1, drop.Y + 1, "drop"));
            s.Put(drop.X + drop.W / 2 - 1, drop.Y + 1, 2, 2);
        }
        else if (drop.Low > 0 && drop.Low == number - 1)
        {
            Shaft(s, drop);
        }
        return s;
    }

    public static Drop DropOf(ulong seed, int block, string[] looks)
    {
        Lazy<Drop> drop;
        lock (s_drops)
        {
            if (!s_drops.TryGetValue((seed, block), out drop))
            {
                s_drops[(seed, block)] = drop = new(() => Find(seed, block, looks));
            }
        }
        return drop.Value;   // (looked for outside of the lock: the game asks each frame, and must not wait while another block's is being found)
    }

    private static Drop Find(ulong seed, int block, string[] looks)
    {
        var r = new Rng(seed, block, Rng.Purpose("drop chest"));
        int[] steps = [2, 6, 7, 8];
        int first = r.Below(4);
        foreach (var (w, h, hw, hh) in new[] { (8, 7, 6, 5), (6, Storey.SureChests ? 7 : 6, 4, 4) })
        {
            for (int k = 0; k < 4; k++)
            {
                int low = block * 10 + steps[(first + k) % 4];
                if (Puzzles.Of(seed, low).What != Puzzle.None || Specials.Owns(seed, low) || Specials.Owns(seed, low + 1))
                {
                    continue;
                }
                if (TrickPlan.Of(seed, low) == Trick.Edge || TrickPlan.Of(seed, low + 1) == Trick.Edge)
                {
                    continue;   // (platforms in the wind are laid out by hand: no hole more)
                }
                var under = Storeys.Make(seed, low, looks);
                var over = Storeys.Make(seed, low + 1, looks);
                var places = new List<Drop>();
                for (int y = Storeys.Top + 14; y < 54; y++)
                {
                    for (int x = 10; x < 50; x++)
                    {
                        var drop = new Drop(low, x, y, w, h, x + (w - hw) / 2, y + 1, hw, hh);
                        if (Free(under, x - 3, y - 3, w + 6, h + 6) && Free(over, drop.HoleX, drop.HoleY, hw, hh))
                        {
                            places.Add(drop);
                        }
                    }
                }
                for (int n = 0; n < 24 && places.Count > 0; n++)
                {
                    int at = r.Below(places.Count);
                    var drop = places[at];
                    places.RemoveAt(at);
                    if (Works(under, over, drop))
                    {
                        return drop;
                    }
                }
            }
        }
        return default;
    }

    /// Both floors stay whole, the hole can be reached, the island cannot be walked to, and whoever drops lands on it.
    private static bool Works(Storey under, Storey over, Drop drop)
    {
        var (m1, m2) = ((byte[])under.M.Clone(), (byte[])over.M.Clone());
        var (rooms1, rooms2) = (under.Rooms(), over.Rooms());
        Island(under, drop);
        var before = under.Catch;
        under.Catch = (drop.X, drop.Y, drop.W, drop.H);
        Shaft(over, drop);
        bool good = under.Whole(out _) && over.Whole(out _) && under.Roomy() && over.Roomy()
            && under.AreSure && over.AreSure && under.Rooms() <= rooms1 + 1 && over.Rooms() <= rooms2;   // (the island is a room of its own; no way gets narrow)
        if (good)
        {
            var above = Reach(over);
            var below = Reach(under);
            bool edge = false;
            for (int y = drop.HoleY - 2; y <= drop.HoleY + drop.HoleH; y++)
            {
                for (int x = drop.HoleX - 2; x <= drop.HoleX + drop.HoleW; x++)
                {
                    edge |= above[y * N + x];
                }
            }
            bool walked = false;
            for (int y = drop.Y; y < drop.Y + drop.H; y++)
            {
                for (int x = drop.X; x < drop.X + drop.W; x++)
                {
                    walked |= below[y * N + x];
                }
            }
            good = edge && !walked;
        }
        m1.CopyTo(under.M, 0);
        m2.CopyTo(over.M, 0);
        under.Catch = before;
        return good;
    }

    private static void Island(Storey s, Drop d)
    {
        for (int y = d.Y - 2; y < d.Y + d.H + 2; y++)
        {
            for (int x = d.X - 2; x < d.X + d.W + 2; x++)
            {
                bool land = x >= d.X && x < d.X + d.W && y >= d.Y && y < d.Y + d.H;
                s.M[y * N + x] = land ? Storey.Floor : Storey.Pit;
            }
        }
        Trim(s, d.X - 3, d.Y - 3, d.W + 6, d.H + 6);
        NoFoes(s, d.X - 3, d.Y - 3, d.W + 6, d.H + 6);
    }

    private static void Shaft(Storey s, Drop d)
    {
        s.Hole(d.HoleX, d.HoleY, d.HoleW, d.HoleH);
        Trim(s, d.HoleX - 1, d.HoleY - 1, d.HoleW + 2, d.HoleH + 2);
        NoFoes(s, d.HoleX - 1, d.HoleY - 1, d.HoleW + 2, d.HoleH + 2);
    }

    // what a new hole leaves of the floor beside it and nobody could stand on (narrower than two tiles) falls too
    private static void Trim(Storey s, int x0, int y0, int w, int h)
    {
        bool Floor(int x, int y) => s.At(x, y) == Storey.Floor;
        for (int again = 0; again < 3; again++)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    if (!Floor(x, y) || s.Rim.Contains(y * N + x))
                    {
                        continue;
                    }
                    bool block = false;
                    for (int k = 0; k < 4 && !block; k++)
                    {
                        int i = x - (k & 1), j = y - (k >> 1);
                        block = Floor(i, j) && Floor(i + 1, j) && Floor(i, j + 1) && Floor(i + 1, j + 1);
                    }
                    if (!block)
                    {
                        s.M[y * N + x] = Storey.Pit;
                    }
                }
            }
        }
    }

    private static void NoFoes(Storey s, int x, int y, int w, int h)
    {
        s.Foes.RemoveAll(f => f.X + 2 > x && f.X < x + w && f.Y + 2 > y && f.Y < y + h);
    }

    // floor or pit, nothing on it, and no wall right beside it
    private static bool Free(Storey s, int x, int y, int w, int h)
    {
        for (int j = y - 1; j <= y + h; j++)
        {
            for (int i = x - 1; i <= x + w; i++)
            {
                int t = j * N + i;
                if (i < 1 || j < 1 || i > 62 || j > 62 || s.M[t] is Storey.Wall or Storey.Air || s.Rim.Contains(t) || s.Body.Contains(t) || s.Solid.Contains(t) || s.Loose.Contains(t) || s.Kind[t] != 0)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // ---- the treasure floor

    private static void Treasure(Storey s)
    {
        s.Foes.Clear();   // no danger here
        var places = new List<(int X, int Y)>();
        for (int y = Storeys.Top + 6; y < 54; y++)
        {
            for (int x = 9; x < 52; x++)
            {
                if (Bare(s, x - 1, y - 1, 6, 7) && (!Storey.SureChests || s.IsSure(x + 1, y + 1)))
                {
                    places.Add((x, y));
                }
            }
        }
        // as near to the middle as it goes
        places.Sort((a, b) => Far(a).CompareTo(Far(b)));
        int Far((int X, int Y) p) => Math.Abs(p.X - 30) * 3 + Math.Abs(p.Y - 28);
        // (and nobody has to squeeze past it, if there is such a place)
        foreach (var (x, y, wide) in places.Select(p => (p.X, p.Y, true)).Concat(places.Select(p => (p.X, p.Y, false))))
        {
            s.Put(x, y, 4, 3);
            if (s.Whole(out _) && Reach(s)[(y + 3) * N + x + 1] && (!wide || s.Roomy()))
            {
                s.Finds.Add((x, y, "great"));
                foreach (int side in new[] { x - 4, x + 6 })
                {
                    if (s.Chests.Count < 3 && Bare(s, side - 1, y, 4, 5) && (!Storey.SureChests || s.IsSure(side, y + 1)))
                    {
                        s.Chests.Add((side, y + 1));
                        s.Put(side, y + 1, 2, 2);
                        if (!s.Whole(out _) || wide && !s.Roomy())
                        {
                            s.Chests.RemoveAt(s.Chests.Count - 1);
                            Unput(s, side, y + 1, 2, 2);
                        }
                    }
                }
                return;
            }
            Unput(s, x, y, 4, 3);
        }
    }

    private static void Unput(Storey s, int x, int y, int w, int h)
    {
        for (int j = y; j < y + h; j++)
        {
            for (int i = x; i < x + w; i++)
            {
                s.Body.Remove(j * N + i);
            }
        }
    }

    private static bool Bare(Storey s, int x, int y, int w, int h)
    {
        for (int j = y; j < y + h; j++)
        {
            for (int i = x; i < x + w; i++)
            {
                int t = j * N + i;
                if (i < 0 || j < 0 || i > 63 || j > 63 || s.M[t] != Storey.Floor || s.Rim.Contains(t) || s.Body.Contains(t) || s.Solid.Contains(t))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// Every place he can get to from the stairs down, by all means the floor has.
    public static bool[] Reach(Storey s)
    {
        return Array.ConvertAll(s.Explore(s.Down.X + 1, s.Down.Y + 6), steps => steps >= 0);
    }
}
