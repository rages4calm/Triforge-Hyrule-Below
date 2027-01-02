namespace HyruleBelow;

/// What a floor's goal is made of. Pure logic, the same for the same tower. Places are tiles (left upper of 2 x 2).
internal sealed class GoalSetup
{
    public readonly List<(int X, int Y)> Lamps = new(), Plates = new(), Glass = new();
    /// The order in which the lamps want to be lit (lamp's gem k is the k-th in Lamps); null: any.
    public int[] Order;
    /// His echo repeats his steps.
    public bool Echo;
    /// A block to push: from here, to Target (a plate here, or on the floor below through a hole).
    public (int X, int Y)? Block;
    public (int X, int Y) Target;
    public bool Below;
    public (int X, int Y) Key;
    public bool Carried;
    /// The first lamp burns for ever, and the others take only the fire he carries over from it.
    public bool Fire;

    public bool Riddle => Order != null || Fire || Echo || Block != null;

    /// The goal of any floor by itself: never the same twice in a row.
    public static Goal For(ulong seed, int floor)
    {
        int step = (floor - 1) % 10 + 1;
        if (floor < 2 || floor > 99 || floor == 95 || step == 4)
        {
            return Goal.Open;
        }
        if (step is 5 or 10)
        {
            return step == 5 ? Goal.Captain : Goal.Boss;
        }
        var rng = new Rng(seed, floor, Rng.Purpose("goal"));
        if (TrickPlan.Of(seed, floor) == Trick.Flame)
        {
            return Goal.Lamps;
        }
        if (step == 6)
        {
            return rng.Chance(50) ? Goal.Lamps : Goal.Switch;   // (the riddle: Make may turn it round)
        }
        if (floor <= 3)
        {
            return (seed & 1) == 0 == (floor == 2) ? Goal.Foes : Goal.Switch;
        }
        if (Specials.Of(seed, floor) == Special.Stolen)
        {
            return For(seed, floor - 1) == Goal.Foes || For(seed, floor - 1) != Goal.Key && rng.Chance(40) ? Goal.Key : Goal.Foes;   // (lamps and plates would stand in somebody's garden)
        }
        Goal before = step == 1 ? Goal.Open : For(seed, floor - 1);
        Goal[] all = step == 7 ? [Goal.Foes, Goal.Key] : [Goal.Foes, Goal.Switch, Goal.Lamps, Goal.Key];   // (after a riddle: something else)
        return rng.Of(all.Where(g => g != before).ToArray());
    }

    /// What it puts there never stands in the way (climbs from version 0.11.1 on). In an older climb a goal stays as it was,
    /// unless it cannot be done: then it is made again.
    public static GoalSetup Make(Floor floor, Storey below, ref Goal goal, int riddle)
    {
        var s = floor.Storey;
        s.Whole(out _);
        int pockets = s.Pockets();
        if (Tower.Now.Climb.Rules < 4)
        {
            var (body, torches, wanted) = (s.Body.ToArray(), s.Torches.ToArray(), goal);
            var old = Make(floor, below, ref goal, riddle, null);
            if (old.CanBeDone(s, pockets))
            {
                return old;
            }
            s.Body.Clear();
            s.Body.UnionWith(body);
            s.Torches.Clear();
            s.Torches.AddRange(torches);
            goal = wanted;
        }
        return Make(floor, below, ref goal, riddle, (s.Rooms(), pockets));
    }

    // so many pieces the floor has for somebody a bit wider than he is, and so many places he cannot walk away from: nothing
    // may make them more. Null: only the stairs and the chests count.
    private (int Rooms, int Pockets)? _sure;

    private static GoalSetup Make(Floor floor, Storey below, ref Goal goal, int riddle, (int, int)? sure)
    {
        var s = floor.Storey;
        var r = floor.Random("goals");
        var m = new GoalSetup { _sure = sure };
        var far = Walk(s, (s.Down.X + 1, s.Down.Y + 6));
        if (s.IsRiddle)
        {
            goal = Goal.Trick;   // (the floor's own trick is the riddle)
            return m;
        }
        if (s.Yonder.Count > 0)
        {
            // (what opens the stairs is over there, where only a cloud goes)
            for (int i = 0; i < far.Length; i++)
            {
                far[i] = s.Yonder.Contains(i) ? far[i] : -1;
            }
            goal = goal == Goal.Foes && floor.Step == 2 ? Goal.Key : goal;
        }
        if (floor.Step == 6 || riddle > 0)
        {
            int first = riddle > 0 ? riddle - 1 : r.Below(3);
            for (int k = 0; k < 3; k++)
            {
                int what = (first + k) % 3;
                if (what == 0 && m.Lights(s, below, far, r))
                {
                    goal = Goal.Lamps;
                    return m;
                }
                if (what == 1 && m.Drop(s, below, far, r))
                {
                    goal = Goal.Switch;
                    return m;
                }
                if (what == 2 && m.Two(s, far, r))
                {
                    m.Echo = true;
                    goal = Goal.Switch;
                    return m;
                }
            }
            goal = Goal.Foes;
            return m;
        }
        if (s.Trick == Trick.Flame && m.TakeLamps(s, far, r, 3, floor.Number > 90 ? 5 : 4))
        {
            goal = Goal.Lamps;
            m.Fire = true;
            // (the one that burns is the nearest to the stairs he comes from)
            var first = m.Lamps.MinBy(l => Math.Abs(l.X - s.Down.X) + Math.Abs(l.Y - s.Down.Y));
            m.Lamps.Remove(first);
            m.Lamps.Insert(0, first);
            return m;
        }
        if (goal == Goal.Lamps && s.Restless)
        {
            goal = Goal.Key;   // (lamps would go out before he is across)
        }
        if (goal == Goal.Lamps && !m.TakeLamps(s, far, r, 2, 4))
        {
            goal = Goal.Switch;
        }
        if (goal == Goal.Switch)
        {
            if (floor.Number < 6 || !(r.Chance(50) || s.Winds.Count > 0 ? m.Two(s, far, r) && (m.Echo = true) : m.Push(s, far, r)) && !(m.Two(s, far, r) && (m.Echo = true)))
            {
                m.Plates.Clear();
                m.Plates.Add(Spot(s, far, r, 16));
            }
        }
        if (goal == Goal.Key)
        {
            m.Key = Spot(s, far, r, 18);
            m.Carried = r.Chance(60) && s.Yonder.Count == 0;
        }
        return m;
    }

    // ---- where he can get to, by all means the floor has

    private static int[] Walk(Storey s, (int X, int Y) from)
    {
        return s.Explore(from.X, from.Y);
    }

    /// Steps from the lamp that burns to the one with the longest way: on foot, round the holes and the walls.
    public int FireWay(Storey s)
    {
        s.Whole(out _);
        IEnumerable<(int X, int Y)> Beside((int X, int Y) lamp) => Enumerable.Range(0, 25).Select(k => (X: lamp.X - 2 + k % 5, Y: lamp.Y - 2 + k / 5)).Where(p => p.X is >= 0 and < 64 && p.Y is >= 0 and < 64 && s.Reached[p.Y * 64 + p.X]);
        int most = Lamps.Max(l => Math.Abs(l.X - Lamps[0].X) + Math.Abs(l.Y - Lamps[0].Y));
        int[] far = null;
        foreach (var (x, y) in Beside(Lamps[0]))
        {
            if (far != null && far[y * 64 + x] is >= 0 and < 8)
            {
                continue;   // (as good as the place before: only the lamp's other side may be a long way off)
            }
            far = Walk(s, (x, y));
            foreach (var lamp in Lamps.Skip(1))
            {
                most = Math.Max(most, Beside(lamp).Select(p => far[p.Y * 64 + p.X]).Where(steps => steps >= 0).DefaultIfEmpty(0).Min());
            }
        }
        return most;
    }

    /// So many frames the fire lasts for so many steps: nearly twice what a calm walk takes, and no less than six seconds.
    public static int Burns(int steps, int floor) => Math.Max(6 * 60, 150 + steps * 8 * 12 / 10) + (floor < 70 ? 120 : 0);

    private static bool NearStairs(Storey s, int x, int y) => y < Storeys.Top + 9 && (Math.Abs(x - s.Up.X - 1) < 6 || Math.Abs(x - s.Down.X - 1) < 6);

    // a place he can reach, some way off, with a bit of floor around it
    private static (int X, int Y) Spot(Storey s, int[] far, Rng r, int least)
    {
        for (; ; least -= 4)
        {
            var all = Enumerable.Range(0, 4096).Where(i => far[i] >= least && !NearStairs(s, i & 63, i >> 6) && Roomy(s, i & 63, i >> 6) || least < -8 && far[i] >= 0 && s.IsFirm(i & 63, i >> 6)).ToList();
            if (all.Count > 0)
            {
                int i = r.Of(all);
                return (i & 63, i >> 6);
            }
            if (least < -12)
            {
                return (s.Down.X + 1, s.Down.Y + 6);
            }
        }
    }

    // (and nothing stands where a stone may fall or a star's square may go)
    private static bool Roomy(Storey s, int x, int y) => s.IsFirm(x, y) && !s.IsLanding(x, y) && s.Stand(x - 1, y - 1) && s.Stand(x + 1, y - 1) && s.Stand(x - 1, y + 1) && s.Stand(x + 1, y + 1);

    // ---- can it be done?

    // so near to a lamp that he can strike it: beside it, or with a little gap between them (the sword is long)
    private static bool IsBy(bool[] reached, (int X, int Y) lamp, int far)
    {
        bool At(int x, int y) => (uint)x < 64 && (uint)y < 64 && reached[y * 64 + x];
        for (int k = 2; k <= far; k++)
        {
            for (int a = -1; a <= 1; a++)
            {
                if (At(lamp.X + a, lamp.Y + k) || At(lamp.X + a, lamp.Y - k) || At(lamp.X + k, lamp.Y + a) || At(lamp.X - k, lamp.Y + a))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private bool CanBeDone(Storey s, int pockets)
    {
        if (!s.Whole(out _) || s.Pockets() > pockets || !Lamps.TrueForAll(l => IsBy(s.Reached, l, 3)))
        {
            return false;
        }
        return Block is not { } home || LeavesTheWay(s, home, Target, true, pockets) && (Below || At(s, home, Target)[Plates[1].Y * 64 + Plates[1].X] >= 0);
    }

    // the ways of the floor while its block is there and not at home
    private static int[] At(Storey s, (int X, int Y) home, (int X, int Y) block, (int X, int Y)? from = null)
    {
        for (int k = 0; k < 4; k++)
        {
            s.Body.Remove((home.Y + k / 2) * 64 + home.X + k % 2);
        }
        s.Put(block.X, block.Y, 2, 2);
        var far = Walk(s, from ?? (s.Down.X + 1, s.Down.Y + 6));
        for (int k = 0; k < 4; k++)
        {
            s.Body.Remove((block.Y + k / 2) * 64 + block.X + k % 2);
        }
        s.Put(home.X, home.Y, 2, 2);
        return far;
    }

    // he stands behind the block: wherever he pushes it on its way (or only at the end of it), both stairs are open to him
    private bool LeavesTheWay(Storey s, (int X, int Y) home, (int X, int Y) target, bool onlyTheEnd, int pockets)
    {
        int dx = Math.Sign(target.X - home.X) * 2, dy = Math.Sign(target.Y - home.Y) * 2;
        for (var at = (home.X + dx, home.Y + dy); ; at = (at.Item1 + dx, at.Item2 + dy))
        {
            bool end = at == target;
            if (end && Below)
            {
                return true;   // (it has fallen)
            }
            if (end || !onlyTheEnd)
            {
                var far = At(s, home, at, (at.Item1 - dx, at.Item2 - dy));
                if (far[(s.Down.Y + 6) * 64 + s.Down.X + 1] < 0 || far[(s.Up.Y + 6) * 64 + s.Up.X + 1] < 0
                    || end && Enumerable.Range(0, 4096).Count(i => far[i] < 0 && s.Stand(i & 63, i >> 6) && !Touches(i, at) && !Touches(i, home)) > pockets)
                {
                    return false;
                }
            }
            if (end)
            {
                return true;
            }
        }

        static bool Touches(int i, (int X, int Y) block) => Math.Abs((i & 63) - block.X) < 2 && Math.Abs((i >> 6) - block.Y) < 2;
    }

    // ---- lamps: the storey's own torches, so far as he can reach them, and more where there are too few

    private bool TakeLamps(Storey s, int[] far, Rng r, int least, int most)
    {
        bool Near(int x, int y) => Far(x, y + 2) || Far(x, y - 2) || Far(x - 2, y) || Far(x + 2, y);
        bool Far(int x, int y) => (uint)x < 64 && (uint)y < 64 && far[y * 64 + x] >= 0;
        var torches = s.Torches.Where(t => Near(t.X, t.Y)).ToList();
        while (torches.Count > most)
        {
            torches.RemoveAt(r.Below(torches.Count));
        }
        var more = new List<(int X, int Y)>();
        for (int k = 0; k < 40 && torches.Count + more.Count < least; k++)
        {
            var (x, y) = Spot(s, far, r, 10);
            if (torches.Concat(more).All(t => Math.Abs(t.X - x) + Math.Abs(t.Y - y) > 6) && Bar(s, x, y))
            {
                if (_sure != null && !torches.Concat(more).Append((x, y)).All(t => IsBy(s.Reached, t, 2)))
                {
                    Unbar(s, x, y);   // (it would shut off another one)
                    continue;
                }
                more.Add((x, y));
            }
        }
        if (torches.Count + more.Count < least)
        {
            if (_sure != null)
            {
                more.ForEach(l => Unbar(s, l.X, l.Y));
            }
            return false;
        }
        s.Torches.RemoveAll(torches.Contains);
        Lamps.AddRange(torches);
        Lamps.AddRange(more);
        return true;
    }

    // something solid here, if every way stays open
    private bool Bar(Storey s, int x, int y)
    {
        s.Put(x, y, 2, 2);
        if (s.Whole(out int reach) && reach > 60 && (_sure is not { } most || s.Pockets() <= most.Pockets && s.Rooms() <= most.Rooms))
        {
            return true;
        }
        Unbar(s, x, y);
        return false;
    }

    private static void Unbar(Storey s, int x, int y)
    {
        for (int k = 0; k < 4; k++)
        {
            s.Body.Remove((y + k / 2) * 64 + x + k % 2);
        }
    }

    // ---- the riddles

    // the order of the lamps shines on the floor below, seen through a hole
    private bool Lights(Storey s, Storey below, int[] far, Rng r)
    {
        bool Good(int x, int y)
        {
            for (int k = 0; k < 16; k++)
            {
                if (s.At(x - 1 + k % 4, y - 1 + k / 4) != Storey.Pit)
                {
                    return false;
                }
            }
            return below.Stand(x, y);
        }
        var holes = Enumerable.Range(0, 4096).Where(i => i >> 6 > Storeys.Top + 4 && Good(i & 63, i >> 6)).ToList();
        for (int n = 4; n >= 3 && Glass.Count == 0; n--)
        {
            foreach (var (dx, dy, wide) in ((int, int, int)[])[(3, 0, 9), (0, 3, 9), (3, 3, 2)])
            {
                (int X, int Y) At(int i, int k) => ((i & 63) + (wide == 2 ? k % 2 * dx : k * dx), (i >> 6) + (wide == 2 ? k / 2 * dy : k * dy));
                var fit = holes.Where(i => Enumerable.Range(0, n).All(k => At(i, k) is var (x, y) && x < 62 && y < 62 && Good(x, y))).ToList();
                if (fit.Count > 0)
                {
                    int i = fit[fit.Count / 2];
                    Glass.AddRange(Enumerable.Range(0, n).Select(k => At(i, k)));
                    break;
                }
            }
        }
        if (Glass.Count == 0 || !TakeLamps(s, far, r, Glass.Count, Glass.Count))
        {
            Glass.Clear();
            return false;
        }
        Order = [.. Enumerable.Range(0, Glass.Count)];
        do
        {
            for (int k = Order.Length - 1; k > 0; k--)
            {
                int j = r.Below(k + 1);
                (Order[k], Order[j]) = (Order[j], Order[k]);
            }
        }
        while (Enumerable.Range(0, Order.Length).All(k => Order[k] == k));
        return true;
    }

    private static readonly (int X, int Y)[] s_ways = [(0, -2), (0, 2), (-2, 0), (2, 0)];

    // a block that falls through a hole onto the plate below it
    private bool Drop(Storey s, Storey below, int[] far, Rng r)
    {
        Below = true;
        bool Air(int x, int y) => s.At(x, y) == Storey.Pit && s.At(x + 1, y) == Storey.Pit && s.At(x, y + 1) == Storey.Pit && s.At(x + 1, y + 1) == Storey.Pit;
        if (!Lane(s, far, r, (x, y) => Air(x, y) && below.Stand(x, y)))
        {
            Below = false;
            return false;
        }
        return true;
    }

    // a block for one plate, he himself for the other
    private bool Push(Storey s, int[] far, Rng r)
    {
        if (!Lane(s, far, r, (x, y) => far[y * 64 + x] >= 0 && Roomy(s, x, y)))
        {
            return false;
        }
        var open = Walk(s, (s.Down.X + 1, s.Down.Y + 6));
        if (_sure != null)
        {
            // (he gets to the other plate also when the block lies on this one)
            var late = At(s, Block.Value, Target);
            open = Enumerable.Range(0, 4096).Select(i => late[i] < 0 ? -1 : open[i]).ToArray();
        }
        for (int k = 0; k < 40; k++)
        {
            var spot = Spot(s, open, r, 12);
            if (Math.Abs(spot.X - Target.X) + Math.Abs(spot.Y - Target.Y) > 7)
            {
                Plates.Add(Target);
                Plates.Add(spot);
                return true;
            }
        }
        if (_sure != null)
        {
            Unbar(s, Block.Value.X, Block.Value.Y);
        }
        Block = null;
        return false;
    }

    // a straight way for a block of two to four pushes, with room to stand behind it
    private bool Lane(Storey s, int[] far, Rng r, Func<int, int, bool> end)
    {
        var found = new List<(int X, int Y, int TX, int TY)>();
        for (int y = Storeys.Top + 6; y < 60; y++)
        {
            for (int x = 4; x < 60; x++)
            {
                foreach (var (dx, dy) in s_ways)
                {
                    if (!end(x, y))
                    {
                        continue;
                    }
                    for (int n = 2; n <= 4; n++)
                    {
                        int hx = x - n * dx, hy = y - n * dy;
                        bool ok = hx is > 3 and < 60 && hy is > 3 and < 60 && !NearStairs(s, hx, hy);
                        for (int k = 1; ok && k <= n + 1; k++)
                        {
                            int i = (y - k * dy) * 64 + x - k * dx;
                            ok = i is >= 0 and < 4096 && far[i] >= 0 && s.IsFirm(i & 63, i >> 6);
                        }
                        if (ok && s.Stand(hx, hy) && Roomy(s, hx, hy))
                        {
                            found.Add((hx, hy, x, y));
                        }
                    }
                }
            }
        }
        for (int k = 0; k < 30 && found.Count > 0; k++)
        {
            var (hx, hy, tx, ty) = r.Of(found);
            if (Bar(s, hx, hy))
            {
                var now = Walk(s, (s.Down.X + 1, s.Down.Y + 6));
                int bx = hx - Math.Sign(tx - hx) * 2, by = hy - Math.Sign(ty - hy) * 2;
                if (now[by * 64 + bx] >= 0 && (_sure is not { } most || LeavesTheWay(s, (hx, hy), (tx, ty), false, most.Pockets)))
                {
                    Block = (hx, hy);
                    Target = (tx, ty);
                    return true;
                }
                Unbar(s, hx, hy);
            }
        }
        return false;
    }

    // two plates his echo and he can hold together: at most four seconds of way between them
    private bool Two(Storey s, int[] far, Rng r)
    {
        Plates.Clear();
        for (int k = 0; k < 60; k++)
        {
            var a = Spot(s, far, r, 12);
            var way = Walk(s, a);
            var all = Enumerable.Range(0, 4096).Where(i => way[i] is >= 10 and <= 26 && !NearStairs(s, i & 63, i >> 6) && Roomy(s, i & 63, i >> 6)).ToList();
            if (all.Count > 0)
            {
                int i = r.Of(all);
                Plates.Add(a);
                Plates.Add((i & 63, i >> 6));
                return true;
            }
        }
        return false;
    }
}
