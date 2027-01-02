namespace HyruleBelow;

/// Which foes stand where on a floor. Pure logic: the same tower gives the same foes. The Foes part calls Make once for
/// each floor and puts the result into its plan.
///
/// A block of ten floors: 1 the trick alone, 2 use it, 3 trick and foes, 4 treasure (nobody), 5 the captain (nobody
/// else), 6 a riddle, 7 the trick turned on the foes, 8 the brave floor, 9 everything at once, 10 the boss.
internal static class FoePlan
{
    private const int N = 64;

    /// Link arrives at the stairs: nobody stands closer than this (tiles of 8 pixels, along the way he has to walk).
    public const int Quiet = 14;

    /// ... and nobody who has him in a straight free line closer than this.
    public const int QuietLine = 20;

    /// Never more than this move at once.
    public const int MostMoving = 10;

    // how many (least and most) and how many kinds at once, block by block (design, section 7)
    private static readonly (int Least, int Most)[] s_number = [(3, 6), (3, 6), (5, 8), (5, 8), (5, 8), (6, 9), (6, 9), (7, 10), (7, 10), (7, 10)];
    private static readonly (int Least, int Most)[] s_kinds = [(1, 2), (1, 2), (2, 3), (2, 3), (2, 3), (3, 3), (3, 3), (3, 4), (3, 4), (3, 4)];

    // the ten steps: how many between least and most, how many kinds, and how dangerous they may be (0: the mildest of
    // the block, 1: all)
    private static readonly float[] s_crowd = [0, 0.2f, 0.5f, 0, 0, 0.2f, 0.6f, 1, 1, 0];
    private static readonly float[] s_variety = [0, 0, 0.5f, 0, 0, 0.5f, 1, 1, 1, 0];
    private static readonly float[] s_danger = [0.15f, 0.3f, 0.6f, 0, 0, 0.45f, 0.75f, 1, 1, 0];

    /// Floors where foes stand at all. (Their captains and bosses are parts of their own.)
    public static bool HasFoes(int floor) => floor is > 0 and < 100 && floor != 95 && Step(floor) is not (4 or 5 or 10);

    public static int Step(int floor) => (floor - 1) % 10 + 1;
    public static int Block(int floor) => (floor - 1) / 10;

    public static int Number(int floor)
    {
        if (!HasFoes(floor))
        {
            return 0;
        }
        return Between(s_number[Block(floor)], s_crowd[Step(floor) - 1]);
    }

    private static int Between((int Least, int Most) range, float part) => range.Least + (int)((range.Most - range.Least) * part + 0.5f);

    public static List<PlannedFoe> Make(Storey storey, int floor, ulong seed, bool brave = false)
    {
        var plan = new List<PlannedFoe>();
        if (!HasFoes(floor) || storey is { IsRiddle: true, Trick: Trick.Star } or { Again.Foes: false })   // (on the riddle's isles is no room for a fight; alone with his earlier selves he has enough to do)
        {
            return plan;
        }
        var chance = new Rng(seed, floor, Rng.Purpose("foes"));
        var ground = new Ground(storey);
        var wanted = Choose(storey, floor, seed, chance, brave);
        // the ones that need the most room first
        foreach (var (kind, elite) in wanted.OrderByDescending(w => w.Kind.Room).ThenByDescending(w => w.Kind.Danger))
        {
            // where the floor itself is the danger: five at most, and two that fly
            if (storey.Restless && (plan.Count >= (brave ? 6 : 5) || kind.Gait == FoeGait.Slides || kind.Gait == FoeGait.Flies && plan.Count(p => Bestiary.Of(p.Kind).Gait == FoeGait.Flies) >= 2))
            {
                continue;
            }
            if (ground.Place(kind, Step(floor), chance) is { } at)
            {
                plan.Add(new PlannedFoe { Kind = (int)kind.Id, X = at.X * 8, Y = at.Y * 8, Elite = elite });
            }
        }
        if (storey.Again == null)
        {
            OddOnes.Choose(plan, storey, floor, seed);   // (nobody says goodbye three times)
        }
        return plan;
    }

    /// The kinds of a floor, one entry for each foe.
    public static List<(FoeKind Kind, bool Elite)> Choose(Storey storey, int floor, ulong seed, Rng chance, bool brave = false)
    {
        int block = Block(floor), step = Step(floor), number = Number(floor) + (brave ? 2 : 0);
        int kinds = Between(s_kinds[block], s_variety[step - 1]);

        // the block's own order of its kinds: from floor to floor the next ones come, so two floors are never alike
        var order = new Rng(seed, block, Rng.Purpose("foes of the block"));
        var pool = Shuffled(Bestiary.Kinds.Where(k => storey.Stolen is { } piece ? piece.Place.Foes.Contains(k.Id) : k.Blocks.Contains(block)), order);   // (on a piece of Hyrule: who lives there)
        var fighters = pool.Where(k => k.Role != FoeRole.Trap).ToList();
        int mildest = fighters.Min(k => k.Danger), worst = fighters.Max(k => k.Danger);
        float limit = mildest + (worst - mildest) * s_danger[step - 1] + 0.5f;

        // the first kind is a small one or a flyer: it fills the floor; the others are what makes it hard
        var small = fighters.Where(k => k.Role is FoeRole.Small or FoeRole.Flyer && k.Danger <= limit && !(k.Role == FoeRole.Flyer && storey is { IsRiddle: true, Lights.Count: > 0 })).ToList();   // (no flyers where he has to find his way by cloud)
        var hard = fighters.Where(k => k.Role is FoeRole.Soldier or FoeRole.Shooter or FoeRole.Big && k.Danger <= limit).ToList();
        var chosen = new List<FoeKind>();
        if (small.Count > 0)
        {
            chosen.Add(small[(step + chance.Below(2)) % small.Count]);
        }
        for (int k = 0; k < hard.Count && chosen.Count < kinds; k++)
        {
            var next = hard[(step * 2 + k) % hard.Count];
            // two shooters or two big ones on one floor are one too many
            if (chosen.All(c => c.Id != next.Id && (next.Role == FoeRole.Soldier || c.Role != next.Role)))
            {
                chosen.Add(next);
            }
        }
        for (int k = 0; k < small.Count && chosen.Count < kinds; k++)
        {
            if (!chosen.Contains(small[k]))
            {
                chosen.Add(small[k]);
            }
        }
        // too few mild ones in this block: then the next mildest
        foreach (var k in fighters.OrderBy(k => k.Danger))
        {
            if (chosen.Count >= Math.Max(1, s_kinds[block].Least))
            {
                break;
            }
            if (!chosen.Contains(k))
            {
                chosen.Add(k);
            }
        }

        // how many of each
        int bigs = block < 6 ? 1 : 2, shooters = 1 + (block + 1) / 3 + (step >= 8 ? 1 : 0), soldiers = 2 + block / 2 + (step >= 7 ? 1 : 0);
        var counts = chosen.ToDictionary(k => k, _ => 1);
        int Most(FoeKind k) => k.Role switch { FoeRole.Big => bigs, FoeRole.Shooter => shooters, FoeRole.Soldier => soldiers, _ => number };
        for (int left = number - chosen.Count, turn = 0; left > 0 && turn < 200; turn++)
        {
            // small ones come in groups: every second new one is of the first kind
            var k = turn % 2 == 0 ? chosen[0] : chosen[chance.Below(chosen.Count)];
            if (counts[k] < Most(k))
            {
                counts[k]++;
                left--;
            }
            else if (chosen.All(c => counts[c] >= Most(c)))
            {
                break;
            }
        }
        var foes = chosen.SelectMany(k => Enumerable.Repeat(k, counts[k])).Select(k => (Kind: k, Elite: false)).ToList();

        // one strong one, from the second block on: always on the brave floor and on the last one before the boss
        if (block >= 1 && (step >= 8 || step is 3 or 7 && chance.Chance(50)))
        {
            int at = foes.FindIndex(f => f.Kind == foes.MaxBy(g => g.Kind.Danger + (g.Kind.Role is FoeRole.Soldier or FoeRole.Shooter ? 20 : 0)).Kind);
            foes[at] = (foes[at].Kind, true);
        }

        // a hard climb: one more of them
        if (brave && block >= 1 && step >= 3 && foes.FindIndex(f => !f.Elite && f.Kind.Role is FoeRole.Soldier or FoeRole.Shooter or FoeRole.Big) is >= 0 and var other && !foes[other].Elite)
        {
            foes[other] = (foes[other].Kind, true);
        }

        // a trap or two
        var traps = pool.Where(k => k.Role == FoeRole.Trap).ToList();
        bool run = storey.Trick == Trick.Crumble && step == 8 || storey.Winds.Count > 1;   // (nothing gets in his way where he must not stop, nor in the way of the wind's ball; and a beam on top of two winds is no fun on a narrow path)
        if (traps.Count > 0 && step is not (1 or 7) && !run && chance.Chance(step >= 8 ? 80 : 45))
        {
            var trap = traps[(step + chance.Below(2)) % traps.Count];
            int pieces = trap.Room >= 5 || step < 8 ? 1 : 2;
            for (int k = 0; k < pieces && (!trap.Moves || foes.Count(f => f.Kind.Moves) < MostMoving); k++)
            {
                foes.Add((trap, false));
            }
        }
        return foes;
    }

    private static List<FoeKind> Shuffled(IEnumerable<FoeKind> kinds, Rng order)
    {
        // a heavy weight comes early more often
        return kinds.Select(k => (Kind: k, Key: order.Below(1000) * 10 / k.Weight)).OrderBy(k => k.Key).ThenBy(k => k.Kind.Id).Select(k => k.Kind).ToList();
    }

    // ---- where

    /// A floor's map as the foes need it.
    private sealed class Ground
    {
        private readonly Storey _storey;
        private readonly bool[] _stand = new bool[N * N];   // here a body of two by two tiles stands (its left upper tile)
        private readonly int[] _way;         // steps from the stairs, -1: he never gets there
        private readonly int[] _hole = new int[N * N];   // tiles to the nearest hole
        private readonly List<(int X, int Y)> _taken = new();
        private readonly int _startX, _startY;

        public Ground(Storey storey)
        {
            _storey = storey;
            for (int i = 0; i < N * N; i++)
            {
                _stand[i] = storey.Stand(i % N, i / N);
            }
            // on a star's floor squares come and go, blocks rise: nobody starts on one (on brittle stones they may)
            for (int t = 0; t < N * N; t++)
            {
                if (storey.Kind[t] is not (1 or 2 or 5 or 6) || storey.IsTrap && storey.Kind[t] == 1)   // (or the star is his weapon there)
                {
                    continue;
                }
                for (int k = 0; k < 4; k++)
                {
                    int i = (t & 63) - (k & 1), j = (t >> 6) - (k >> 1);
                    if ((uint)i < N && (uint)j < N)
                    {
                        _stand[j * N + i] = false;
                    }
                }
            }
            _startX = storey.Down.X + 1;
            _startY = storey.Down.Y + 7;
            _way = Steps(storey, _startX, _startY);
            Holes();
        }

        public (int X, int Y)? Place(FoeKind kind, int step, Rng chance)
        {
            // on a narrow floor a second time, closer to each other
            return Place(kind, step, chance, kind.Room, 0) ?? (kind.Room < 5 ? Place(kind, step, chance, 0, 1) : null);
        }

        private (int X, int Y)? Place(FoeKind kind, int step, Rng chance, int room, int closer)
        {
            (int X, int Y)? best = null;
            float most = float.MinValue;
            for (int y = 2; y < N - 3; y++)
            {
                for (int x = 2; x < N - 3; x++)
                {
                    if (!Fits(kind, x, y, room, closer))
                    {
                        continue;
                    }
                    float worth = Worth(kind, step, x, y) + 9 * chance.Part();
                    if (worth > most)
                    {
                        most = worth;
                        best = (x, y);
                    }
                }
            }
            if (best is { } at)
            {
                _taken.Add(at);
            }
            return best;
        }

        private bool Fits(FoeKind kind, int x, int y, int room, int closer)
        {
            int way = _way[y * N + x];
            if (way < Quiet || !Clear(x, y, room))
            {
                return false;
            }
            if (way < 2 * QuietLine && InLine(x, y))
            {
                return false;
            }
            if (kind.Role == FoeRole.Trap && kind.Moves && ReachesBrittle(x, y))
            {
                return false;   // (he cannot wait on stones that fall, so nothing may push him about there)
            }
            int apart = kind.Room >= 5 ? 9 : closer > 0 || kind.Role is FoeRole.Small or FoeRole.Flyer ? 4 : 6;
            foreach (var (tx, ty) in _taken)
            {
                if (Math.Abs(tx - x) < apart && Math.Abs(ty - y) < apart)
                {
                    return false;
                }
            }
            return true;
        }

        private float Worth(FoeKind kind, int step, int x, int y)
        {
            float worth = 0;
            int hole = Math.Min(_hole[y * N + x], 12);
            foreach (var (tx, ty) in _taken)
            {
                // spread over the floor
                worth -= 24f / Math.Max(4, Math.Abs(tx - x) + Math.Abs(ty - y));
            }
            if (kind.Gait == FoeGait.Flies)
            {
                worth -= hole;                       // they live over the holes
            }
            else if (_storey.IsTrap && kind.CanFall)
            {
                worth += _storey.Kind[y * N + x] == 1 ? 30 : 0;
            }
            else if (step == 7 && kind.CanFall)
            {
                worth -= Math.Abs(hole - 3) * 0.8f;  // here the holes are his weapon
            }
            else
            {
                worth += Math.Min(hole, 5) * 0.5f;
            }
            if (kind.Role == FoeRole.Shooter)
            {
                worth += Math.Min(View(x, y), 24) * 0.4f;
            }
            if (kind.Role is FoeRole.Big or FoeRole.Trap)
            {
                worth += Math.Min(_way[y * N + x], 40) * 0.1f;
            }
            return worth;
        }

        // brittle stones close by, or further off in one line with it: along that it comes for him
        private bool ReachesBrittle(int x, int y)
        {
            const int near = 8, far = 16;
            for (int t = 0; t < N * N; t++)
            {
                int dx = Math.Abs((t & 63) - x), dy = Math.Abs((t >> 6) - y);
                if (_storey.Kind[t] == 3 && (dx <= near && dy <= near || dx <= far && dy <= 2 || dy <= far && dx <= 2))
                {
                    return true;
                }
            }
            return false;
        }

        private bool Stand(int x, int y) => (uint)x < N && (uint)y < N && _stand[y * N + x];

        // a body could stand anywhere up to so many tiles beside this place
        private bool Clear(int x, int y, int room)
        {
            for (int j = y - room; j <= y + room; j++)
            {
                for (int i = x - room; i <= x + room; i++)
                {
                    if (!Stand(i, j))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private bool Open(int x, int y) => (uint)x < N && (uint)y < N && _storey.M[y * N + x] != Storey.Wall;

        // a straight line between it and the place where he arrives, with nothing between them
        private bool InLine(int x, int y)
        {
            int dx = x - _startX, dy = y - _startY;
            if (Math.Abs(dx) > 1 && Math.Abs(dy) > 1)
            {
                return false;
            }
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (steps > QuietLine)
            {
                return false;
            }
            for (int k = 1; k < steps; k++)
            {
                if (!Open(_startX + dx * k / steps, _startY + dy * k / steps))
                {
                    return false;
                }
            }
            return true;
        }

        // the longest free line over floor and holes in one of the four directions
        private int View(int x, int y)
        {
            int most = 0;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int k = 0;
                while (k < N && Open(x + dx * (k + 1), y + dy * (k + 1)) && _storey.At(x + dx * (k + 1), y + dy * (k + 1)) != Storey.Air)
                {
                    k++;
                }
                most = Math.Max(most, k);
            }
            return most;
        }

        // steps from a place by all means the floor has, for a body of two by two tiles
        private static int[] Steps(Storey storey, int fromX, int fromY)
        {
            for (int k = 0; k < 9; k++)
            {
                // (the stairs' own foot may be a little beside it)
                int x = fromX + (k + 1) % 3 - 1, y = fromY + (k / 3 + 1) % 3 - 1;
                if (storey.Stand(x, y))
                {
                    return storey.Explore(x, y);
                }
            }
            var none = new int[N * N];
            Array.Fill(none, -1);
            return none;
        }

        private void Holes()
        {
            Array.Fill(_hole, 99);
            var next = new Queue<int>();
            for (int i = 0; i < N * N; i++)
            {
                if (_storey.M[i] == Storey.Pit)
                {
                    _hole[i] = 0;
                    next.Enqueue(i);
                }
            }
            while (next.TryDequeue(out int i))
            {
                foreach (int d in new[] { 1, -1, N, -N })
                {
                    int j = i + d;
                    if ((uint)j < N * N && _hole[j] == 99)
                    {
                        _hole[j] = _hole[i] + 1;
                        next.Enqueue(j);
                    }
                }
            }
        }
    }
}
