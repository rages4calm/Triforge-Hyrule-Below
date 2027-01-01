namespace HyruleBelow;

/// The trick of a block of ten floors. TrickPlan puts it into a storey (pure logic), a part of its own runs it.
internal enum Trick
{
    None,

    /// 11-20: brittle stones. They fall a moment after he has stepped on them and come back by themselves (Parts/Crumble).
    Crumble,

    /// 21-30: a star swaps two sets of squares: what was floor is sky, what was sky is floor (Parts/Star).
    Star,

    /// 31-40: a bell calls a cloud, and the cloud carries him from one dock to another (Parts/Ferry).
    Cloud,

    /// 41-50: no outer walls, and a wind (Parts/Wind).
    Edge,

    /// 51-60: belts in the floor carry him, and foes, their way (Parts/Belts).
    Belts,

    /// 61-70: the lamps take only fire he carries to them from the one that burns (Parts/Goals).
    Flame,

    /// 71-80: sheets of ice (Parts/Ice).
    Ice,

    /// 81-90: blocks of two colours, and an orb he strikes: one colour is up, the other one down (Parts/Blocks).
    Blocks,
}

// What the block's trick has put into this storey. Nothing of it on a floor without one.
internal sealed partial class Storey
{
    public Trick Trick;

    /// The trick itself is the riddle that opens the stairs (Goal.Trick): the part that runs it counts in Floor.Plan.
    public bool IsRiddle;

    /// The side of the squares that come and go, in pixels: 32, or 16 for the brittle stones.
    public int Grain = 32;

    /// By tile: 0 firm; else it belongs to a square: 1 there at first, 2 missing at first (a star swaps these two),
    /// 3 brittle (when it falls it comes back by itself, so for a plan it is always there), 5 and 6 blocks (Storey.Blocks.cs).
    public readonly byte[] Kind = new byte[N * N];

    /// The tiles of the squares and those around them: the view draws them and not the game, because their picture changes.
    public readonly HashSet<int> Loose = new();

    /// Tiles of a square that touch a wall: when it falls they stay as the wall's foot, too narrow to stand on.
    public readonly HashSet<int> Ledges = new();

    /// The stars: left upper tiles (2 x 2).
    public readonly List<(int X, int Y)> Stars = new();

    /// The clouds: the places (left upper tile of his feet's box) where he gets on and off.
    public readonly List<((int X, int Y) From, (int X, int Y) To)> Ferries = new();

    /// The riddle's solution, for the robot and for a hint: what each entry is, the trick's part knows.
    public readonly List<(int X, int Y)> Answer = new();

    /// These tiles (inside one square of Grain pixels, its left upper corner in tiles) come and go together.
    public void Square(int x, int y, IEnumerable<int> tiles, byte set)
    {
        foreach (int t in tiles)
        {
            Kind[t] = set;
            Loose.Add(t);
            for (int k = 0; k < 9; k++)
            {
                int i = (t & 63) + k % 3 - 1, j = (t >> 6) + k / 3 - 1;
                if (At(i, j) == Wall)
                {
                    Ledges.Add(t);
                }
                else if (At(i, j) == Floor && !Body.Contains(j * N + i))
                {
                    Loose.Add(j * N + i);
                }
            }
        }
        Squares.Add((x * 8, y * 8));
        if (set == 2)
        {
            Gaps.Add((x * 8, y * 8));
        }
    }

    /// The tiles of the square with this left upper corner (pixels).
    public IEnumerable<int> TilesOf(int x, int y)
    {
        int n = Grain / 8;
        for (int k = 0; k < n * n; k++)
        {
            int t = (y / 8 + k / n) * N + x / 8 + k % n;
            if (Kind[t] != 0)
            {
                yield return t;
            }
        }
    }

    /// Every square as it is when he comes here: the ones a star brings are missing, all others are there.
    public void AsAtFirst()
    {
        FindOutside();
        foreach (var (x, y) in Squares)
        {
            foreach (int t in TilesOf(x, y))
            {
                Lay(t, Kind[t] == 2 ? Pit : Floor);
            }
        }
    }

    /// One tile of a square falls or comes back, on the map alone. (Floor.Tile tells the game.)
    public void Lay(int t, byte cell)
    {
        if (!Ledges.Contains(t))
        {
            M[t] = cell == Pit && _outside.Contains(t) ? Air : cell;
            return;
        }
        if (cell == Floor)
        {
            Rim.Remove(t);
        }
        else
        {
            Rim.Add(t);
        }
        // the wall's own foot beside it carries nobody either
        for (int k = 0; k < 9; k++)
        {
            int i = (t & 63) + k % 3 - 1, j = (t >> 6) + k / 3 - 1;
            if (At(i, j) != Wall)
            {
                continue;
            }
            bool foot = false;
            for (int n = 0; n < 9 && !foot; n++)
            {
                foot = Rim.Contains((j + n / 3 - 1) * N + i + n % 3 - 1);
            }
            if (foot)
            {
                Foot.Add(j * N + i);
            }
            else
            {
                Foot.Remove(j * N + i);
            }
        }
    }

    /// Nothing under his feet comes or goes here (a place for a plate, a lamp, a key).
    public bool IsFirm(int x, int y)
    {
        for (int k = 0; k < 4; k++)
        {
            int i = x + (k & 1), j = y + (k >> 1);
            if (i is < 0 or >= N || j is < 0 or >= N || Kind[j * N + i] != 0)
            {
                return false;
            }
        }
        return true;
    }

    /// His feet's box at this tile is on a star.
    public bool OnStar(int x, int y)
    {
        foreach (var (sx, sy) in Stars)
        {
            if (Math.Abs(x - sx) <= 1 && Math.Abs(y - sy) <= 1)
            {
                return true;
            }
        }
        return false;
    }

    // could he stand here while the star's squares are so (0: as at first, 1: swapped)?
    public bool StandIn(int x, int y, int state)
    {
        for (int k = 0; k < 4; k++)
        {
            int i = x + (k & 1), j = y + (k >> 1), t = j * N + i;
            if (i is < 0 or >= N || j is < 0 or >= N || Body.Contains(t) || Solid.Contains(t))
            {
                return false;
            }
            bool there = Kind[t] switch { 0 => M[t] == Floor && !Rim.Contains(t), 1 => state != 1, 2 => state != 0, 5 => state == 1, 6 => state == 0, _ => true };   // (2: on a restless floor both are there for a moment)
            if (!there)
            {
                return false;
            }
        }
        return true;
    }

    /// Steps from a place to every place he can get to by all means this floor has: on foot, over a star, with a cloud.
    /// -1: never. For plans: every square counts as it can be, not as it is now.
    public int[] Explore(int fromX, int fromY) => Flood([(fromX, fromY)], false);

    // roomy: for a body of three by three tiles (its left upper tile), so that nobody has to squeeze through
    private int[] Flood(IEnumerable<(int X, int Y)> from, bool roomy)
    {
        const int all = N * N, ride = 40;
        var far = new int[all];
        Array.Fill(far, -1);
        int states = Restless ? 3 : Stars.Count + Orbs.Count > 0 ? 2 : 1, wide = roomy ? 2 : 1;
        bool Fits(int x, int y, int state)
        {
            for (int k = 0; k < wide * wide; k++)
            {
                if (!StandIn(x + k % wide, y + k / wide, state))
                {
                    return false;
                }
            }
            return true;
        }
        bool Star(int x, int y)
        {
            bool on = false;
            for (int k = 0; k < wide * wide && states == 2; k++)
            {
                on |= OnStar(x + k % wide, y + k / wide);
            }
            return on;
        }
        var steps = new int[all * states];
        Array.Fill(steps, -1);
        var next = new Queue<int>();
        void Come(int x, int y, int state, int step)
        {
            if (x is >= 0 and < N && y is >= 0 and < N && steps[state * all + y * N + x] < 0 && Fits(x, y, state))
            {
                steps[state * all + y * N + x] = step;
                next.Enqueue(state * all + y * N + x);
            }
        }
        foreach (var (x, y) in from)
        {
            Come(x, y, 0, 0);
        }
        while (next.TryDequeue(out int node))
        {
            int at = node % all, state = node / all, x = at % N, y = at / N, step = steps[node];
            far[at] = far[at] < 0 ? step : Math.Min(far[at], step);
            for (int k = 0; k < 4; k++)
            {
                int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                // (the squares swap at the moment his feet come onto the star: it lies on firm ground, so he stands in both)
                Come(i, j, states == 2 && Star(i, j) && !Star(x, y) ? 1 - state : state, step + 1);
            }
            for (int k = 0; k < wide * wide && Orbs.Count > 0; k++)
            {
                if (BesideOrb(x + k % wide, y + k / wide))
                {
                    Come(x, y, 1 - state, step + 5);   // (he strikes it)
                    break;
                }
            }
            for (int k = 0; k < 3 && states == 3; k++)
            {
                Come(x, y, k, step + 6);   // (he waits for the next change)
            }
            foreach (var (a, b) in Ferries)
            {
                foreach (var (dock, other) in new[] { (a, b), (b, a) })
                {
                    if (dock.X - x is < 0 or > 1 || dock.Y - y is < 0 or > 1 || !roomy && dock != (x, y))
                    {
                        continue;
                    }
                    for (int k = 0; k < wide * wide; k++)
                    {
                        Come(other.X - k % wide, other.Y - k / wide, state, step + ride);
                    }
                }
            }
        }
        return far;
    }

    /// Can he get from the stairs down to the stairs up without the squares of the trick (all of them missing)?
    public bool IsAvoidable()
    {
        bool Firm(int x, int y) => Stand(x, y) && IsFirm(x, y);
        var seen = new HashSet<int>();
        var next = new Queue<(int X, int Y)>();
        void Come(int x, int y)
        {
            if (Firm(x, y) && seen.Add(y * N + x))
            {
                next.Enqueue((x, y));
            }
        }
        Come(Down.X + 1, Down.Y + 6);
        while (next.TryDequeue(out var at))
        {
            Come(at.X - 1, at.Y);
            Come(at.X + 1, at.Y);
            Come(at.X, at.Y - 1);
            Come(at.X, at.Y + 1);
        }
        return seen.Contains((Up.Y + 6) * N + Up.X + 1);
    }
}

/// Which floor has which trick, and how much of it. Pure logic; each trick's plan is in a file of its own (TrickPlan.*.cs).
internal static partial class TrickPlan
{
    /// The trick of a floor. The treasure floor and the boss have none; the last block remembers them all.
    public static Trick Of(ulong seed, int floor)
    {
        int block = (floor - 1) / 10, step = (floor - 1) % 10 + 1;
        if (floor is < 11 or > 99 or 95 || step is 4 or 10 || Puzzles.Of(seed, floor).What != Puzzle.None || Specials.Owns(seed, floor))
        {
            return Trick.None;
        }
        return block switch
        {
            1 => Trick.Crumble,
            2 => Trick.Star,
            3 => Trick.Cloud,
            4 => Trick.Edge,
            >= 5 when Old => Order(seed, block)[step],
            >= 5 => Mixed(seed, block)[step],
            _ => Trick.None,
        };
    }

    /// A climb that began before version 0.10 (Climb.Rules 1): its floors from 51 on stay as they were. Set as a climb begins.
    public static bool Old { get; set; }

    /// 51 to 90: a trick of the block's own on five floors, one of the first four on the 3rd, the 5th and the 6th (its riddle).
    /// 91 to 99: all eight, each once.
    private static Trick[] Mixed(ulong seed, int block)
    {
        var old = Order(seed, block);
        var r = new Rng(seed, block, Rng.Purpose("mixed"));
        var order = new Trick[11];
        if (block < 9)
        {
            foreach (int step in new[] { 1, 2, 7, 8, 9 })
            {
                order[step] = Trick.Edge + block - 4;
            }
            order[6] = old[6];
            var others = Shuffled(r, [1, 2, 3, 4]).Where(t => t != (int)old[6]).ToArray();
            (order[3], order[5]) = ((Trick)others[0], (Trick)others[1]);
            return order;
        }
        // (the captain's place and the riddle are for the first four)
        var first = Shuffled(r, [1, 2, 3, 4]).Where(t => t != (int)old[6]).ToArray();
        var late = Shuffled(r, [5, 6, 7, 8]);
        order[6] = old[6];
        (order[1], order[2], order[3], order[7], order[8], order[9]) = ((Trick)late[0], (Trick)first[1], (Trick)late[1], (Trick)late[2], (Trick)first[2], (Trick)late[3]);
        return order;
    }

    /// The last blocks mix the four: each of them on two floors, never the same twice running, and the riddle on the 6th is
    /// another one in each block.
    private static Trick[] Order(ulong seed, int block)
    {
        var riddles = Shuffled(new Rng(seed, 5, Rng.Purpose("riddles")), [1, 2, 3, 4]);
        var r = new Rng(seed, block, Rng.Purpose("tricks"));
        int riddle = riddles[(block - 5) % 4];
        int[] steps = [1, 2, 3, 5, 6, 7, 8, 9];
        while (true)
        {
            var all = Shuffled(r, [1, 1, 2, 2, 3, 3, 4, 4]);
            if (all[4] == riddle && Enumerable.Range(1, 7).All(k => all[k] != all[k - 1]))
            {
                var order = new Trick[11];
                for (int k = 0; k < 8; k++)
                {
                    order[steps[k]] = (Trick)all[k];
                }
                return order;
            }
        }
    }

    private static int[] Shuffled(Rng r, int[] of)
    {
        for (int k = of.Length - 1; k > 0; k--)
        {
            int other = r.Below(k + 1);
            (of[k], of[other]) = (of[other], of[k]);
        }
        return of;
    }

    /// A storey of the trick's own for this floor (its riddle on the 6th, a showpiece); null: one of the ordinary plans.
    /// q: the block's outline; the stairs up are at q.B, the stairs down at q.A.
    public static Storey Own(ulong seed, int floor, Storeys.Section q)
    {
        if (Puzzles.Own(seed, floor, q) is { } riddle)
        {
            return riddle;
        }
        if (Specials.Own(seed, floor, q) is { } special)
        {
            return special;
        }
        return Of(seed, floor) switch
        {
            Trick.Crumble => CrumbleOwn(seed, floor, q),
            Trick.Star => StarOwn(seed, floor, q),
            Trick.Cloud => CloudOwn(seed, floor, q),
            Trick.Edge => EdgeOwn(seed, floor, q),
            _ => null,
        };
    }

    /// Puts the trick into an ordinary storey that is whole. False: it does not fit here, another one please.
    public static bool Fit(Storey s, ulong seed, int floor)
    {
        bool good = Of(seed, floor) switch
        {
            Trick.Crumble => CrumbleFit(s, seed, floor),
            Trick.Star => StarFit(s, seed, floor),
            Trick.Cloud => CloudFit(s, seed, floor),
            Trick.Edge => EdgeFit(s, seed, floor),
            Trick.Belts => BeltsFit(s, seed, floor),
            Trick.Ice => IceFit(s, seed, floor),
            Trick.Blocks => BlocksFit(s, seed, floor),
            _ => true,
        };
        s.AsAtFirst();
        return good;
    }

    /// The captain's platform on a 5th floor: the trick may use it too.
    public static void Arena(Storey s, ulong seed, int floor)
    {
        switch (Of(seed, floor))
        {
            case Trick.Crumble: CrumbleArena(s, seed, floor); break;
            case Trick.Star: StarArena(s, seed, floor); break;
            case Trick.Cloud: CloudArena(s, seed, floor); break;
            case Trick.Edge: EdgeArena(s, seed, floor); break;
        }
        s.AsAtFirst();
    }

    /// May this tile come and go? A bare piece of floor with nothing beside it, not before the stairs or a chest.
    public static bool IsBare(Storey s, int x, int y)
    {
        int t = y * Storey.N + x;
        if (s.At(x, y) != Storey.Floor || s.Rim.Contains(t) || s.Kind[t] != 0)
        {
            return false;
        }
        for (int k = 0; k < 9; k++)
        {
            int n = t + (k / 3 - 1) * Storey.N + k % 3 - 1;
            if (n is < 0 or >= Storey.N * Storey.N || s.Body.Contains(n) || s.Solid.Contains(n) || s.Seam.ContainsKey(n))
            {
                return false;
            }
        }
        bool Near((int X, int Y) stairs) => y < stairs.Y + 10 && x > stairs.X - 3 && x < stairs.X + 6;
        if (Near(s.Down) || s.HasUp && Near(s.Up))
        {
            return false;
        }
        return !s.IsByAChest(x, y);
    }
}
