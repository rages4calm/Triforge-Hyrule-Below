using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_PROVE=n: n towers (from HB_SEED on) with everything that stands on their floors, as the climb makes them: can he get to
/// each lamp, plate, key, block, chest and to the stairs, from everywhere? Is there firm floor before every chest?
/// HB_MODE=3 with it: a hard climb. HB_TELL=n: so many of the bad floors by name.
internal static class Prove
{
    private const int N = Storey.N;
    private static readonly SortedDictionary<string, int> s_count = new(), s_bad = new();
    private static readonly SortedDictionary<string, List<string>> s_where = new();

    private static void Bad(string what, ulong seed, int floor)
    {
        s_bad[what] = s_bad.GetValueOrDefault(what) + 1;
        if (!s_where.TryGetValue(what, out var list))
        {
            s_where[what] = list = new();
        }
        list.Add($"{seed}/{floor}");
    }

    private static void Count(string what) => s_count[what] = s_count.GetValueOrDefault(what) + 1;

    public static void Run()
    {
        ulong first = ulong.Parse(Lab.Text("SEED", "1"));
        int towers = Lab.Number("PROVE", 10), rules = Lab.Number("RULES", Climb.NewestRules);
        var looks = Storeys.TenLooks.Split(',');
        var tower = Tower.Now;
        void Set(string name, object value) => typeof(Tower).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(tower, value);
        var floors = (Floor[])typeof(Tower).GetField("_floors", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(tower);
        for (int t = 0; t < towers; t++)
        {
            ulong seed = first + (ulong)t;
            var climb = new Climb { Seed = seed, Floor = 1, Rules = rules };
            climb.Notes["mode"] = Lab.Number("MODE", 0);
            TrickPlan.Old = rules < 2;
            typeof(Storey).GetProperty("FirmChests").SetValue(null, rules >= 3);
            typeof(Storey).GetProperty("SureChests")?.SetValue(null, rules >= 4);
            Specials.On = rules >= 5;
            LootPlaces.Forget();
            Array.Clear(floors);
            Set("Climb", climb);
            Set("Plans", new Plans(seed, looks, 1));
            for (int f = 1; f < 100; f++)
            {
                if (Lab.Number("ONLY", 0) is > 0 and var only && f != only)
                {
                    continue;
                }
                if (Enum.TryParse(Lab.Text("SPECIAL"), out Special kind) && Specials.Of(seed, f) != kind)
                {
                    continue;
                }
                var floor = tower[f];
                if (floor.Kind is FloorKind.Rooms or FloorKind.Treasure)
                {
                    One(floor, seed);
                    GeraldTest.Look(floor, seed, Count, Bad);
                    RivalTest.Look(floor, seed, Count, Bad);
                    TricksTest.Look(floor, seed, Count, Bad);
                }
            }
            tower.Plans.Stop();
        }
        Set("Climb", null);
        Set("Plans", null);
        Array.Clear(floors);
        Tower.Say($"PROVE {towers} towers from {first}, rules {rules}, mode {Lab.Number("MODE", 0)}: " + string.Join(", ", s_count.Select(k => $"{k.Key} {k.Value}")));
        foreach (var (what, count) in s_bad)
        {
            Tower.Say($"PROVE BAD {what}: {count}; floors {string.Join(" ", s_where[what].GroupBy(w => w.Split('/')[1]).OrderBy(g => int.Parse(g.Key)).Select(g => $"{g.Key}:{g.Count()}"))}");
            Tower.Say($"   {string.Join(" ", s_where[what].Take(Lab.Number("TELL", 12)))}");
        }
        Robot.Finished = true;
    }

    private static int Sum(object thing, int depth)
    {
        if (thing is null or string || thing.GetType().IsPrimitive || thing is Enum)
        {
            int own = 17;
            foreach (char c in thing?.ToString() ?? "-")
            {
                own = own * 31 + c;
            }
            return own;
        }
        int all = 7;
        if (thing is System.Collections.IEnumerable many)
        {
            foreach (object one in many)
            {
                all = all * 16777619 ^ Sum(one, depth + 1);
            }
            return all;
        }
        if (depth > 5 || thing is Storey or Floor)
        {
            return 3;
        }
        foreach (var field in thing.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Where(f => f.Name != "_sure").OrderBy(f => f.Name, StringComparer.Ordinal))
        {
            all = all * 16777619 ^ Sum(field.GetValue(thing), depth + 1);
        }
        return all;
    }

    private static void One(Floor floor, ulong seed)
    {
        var s = floor.Storey;
        int f = floor.Number;
        Count("floors");
        var m = Parts.All.OfType<Goals>().First().SetupOf(floor);
        if (Lab.Has("HASH"))   // HB_HASH=1: a number for every floor's riddle instead, to compare two builds
        {
            Tower.Say($"RIDDLE {seed}/{f} {(uint)Sum(m, 0)}");
            return;
        }
        if (m is { Fire: true })
        {
            // (he walks a pixel and a half in a frame; before 1.4.2 the straight line counted)
            int steps = m.FireWay(s), walk = steps * 16 / 3, line = m.Lamps.Max(l => Math.Abs(l.X - m.Lamps[0].X) + Math.Abs(l.Y - m.Lamps[0].Y));
            Count("fires");
            if (GoalSetup.Burns(line, f) < walk + 30)
            {
                Count("fires that went out in 1.4.1");
            }
            if (GoalSetup.Burns(steps, f) < walk * 3 / 2)
            {
                Bad("fire goes out", seed, f);
            }
        }
        var solid = new List<(int X, int Y)>();
        if (floor.Plan.Loot.Find(l => l.What == "captive") is { } cage)
        {
            solid.Add((cage.X / 8, cage.Y / 8));
            Count("cages");
        }
        foreach (var (x, y) in solid)
        {
            s.Put(x, y, 2, 2);
        }
        var far = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        bool At(int x, int y) => x is >= 0 and < N && y is >= 0 and < N && far[y * N + x] >= 0;
        // so near that a blow of his gets there
        bool Near(int x, int y)
        {
            for (int a = -1; a <= 1; a++)
            {
                for (int b = 1; b <= 3; b++)
                {
                    if (At(x + a, y + b) || At(x + a, y - b) || At(x + b, y + a) || At(x - b, y + a))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        bool Beside(int x, int y) => Enumerable.Range(-1, 3).Any(a => At(x + a, y + 2) || At(x + a, y - 2) || At(x + 2, y + a) || At(x - 2, y + a));
        if (s.HasUp && !At(s.Up.X + 1, s.Up.Y + 6))
        {
            Bad("stairs up", seed, f);
        }
        foreach (var (x, y) in s.Chests)
        {
            Count("chests");
            if (!At(x, y + 2))
            {
                Bad("chest cut off", seed, f);
            }
            Firm(s, x, y + 2, 2, "chest", seed, f);
            Moved(s, x, y);
        }
        foreach (var (x, y, what) in s.Finds)
        {
            Count(what + " chests");
            if (what == "great")
            {
                if (!At(x + 1, y + 3))
                {
                    Bad("great chest cut off", seed, f);
                }
                Firm(s, x + 1, y + 3, 2, "great chest", seed, f);
            }
            else
            {
                Firm(s, x, y + 2, 2, "drop chest", seed, f);
            }
        }
        foreach (var (x, y) in solid)
        {
            if (!At(x, y + 2))
            {
                Bad("cage cut off", seed, f);
            }
        }
        // who falls down here can land on every place to stand
        int pockets = 0;
        for (int i = 0; i < N * N; i++)
        {
            bool island = s.Catch is { } c && (i & 63) >= c.X - 1 && (i & 63) <= c.X + c.W && i >> 6 >= c.Y - 1 && i >> 6 <= c.Y + c.H;
            if (far[i] < 0 && !island && s.Stand(i & 63, i >> 6))
            {
                pockets++;
                var part = new List<(int X, int Y)> { (i & 63, i >> 6) };
                for (int k = 0; k < part.Count && part.Count < 20; k++)
                {
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        (int X, int Y) next = (part[k].X + dx, part[k].Y + dy);
                        if (s.Stand(next.X, next.Y) && !part.Contains(next))
                        {
                            part.Add(next);
                        }
                    }
                }
                if (part.Count > 14 && !(s.Catch is { } at && part.Any(p => p.X >= at.X && p.X < at.X + at.W && p.Y >= at.Y && p.Y < at.Y + at.H)))
                {
                    Bad("lands in a place cut off", seed, f);
                }
            }
        }
        if (pockets > 0)
        {
            Bad("places cut off", seed, f);
            if (Lab.Has("WHERE"))
            {
                var spots = Enumerable.Range(0, N * N).Where(i => far[i] < 0 && s.Stand(i & 63, i >> 6)).Select(i => $"{i & 63},{i >> 6}").ToArray();
                Tower.Say($"CUT {seed}/{f} {s.Name} {s.Trick}: {pockets} [{string.Join(" ", spots.Take(12))}] cage {string.Join(" ", solid)} catch {s.Catch} chests {string.Join(" ", s.Chests)} finds {string.Join(" ", s.Finds)} lamps {string.Join(" ", m?.Lamps ?? new())} down {s.Down} up {s.Up}");
            }
        }
        if (Trapped(s))
        {
            Bad("no way back", seed, f);
        }
        if (m == null)
        {
            return;
        }
        string kind = floor.Plan.Goal + (m.Order != null ? "+order" : m.Fire ? "+fire" : m.Below ? "+hole" : m.Echo ? "+echo" : m.Block != null ? "+block" : "");
        Count(kind);
        if (m.Lamps.Count > 0)
        {
            int cut = m.Lamps.Count(l => !Near(l.X, l.Y));
            if (cut > 0)
            {
                Bad(kind + ": lamp out of reach", seed, f);
            }
            else if (m.Lamps.Any(l => !Beside(l.X, l.Y)))
            {
                Bad(kind + ": lamp only over a gap", seed, f);
            }
        }
        if (floor.Plan.Goal == Goal.Key && !At(m.Key.X, m.Key.Y))
        {
            Bad("key out of reach", seed, f);
        }
        foreach (var (x, y) in m.Plates)
        {
            if (m.Block == null && !At(x, y))
            {
                Bad(kind + ": plate out of reach", seed, f);
            }
        }
        if (m.Block is { } b)
        {
            Block(s, m, b, kind, seed, f);
        }
    }

    // An unsafe chest: would it be safe one or two tiles further up (with everything else where it is)? Or a bit to the side, too?
    private static void Moved(Storey s, int x, int y)
    {
        bool Holds(int i, int j) => s.At(i, j) is Storey.Air or Storey.Pit || s.Rim.Contains(j * N + i) || s.Foot.Contains(j * N + i) || s.Kind[j * N + i] != 0;
        bool Safe(int cx, int cy) => !Enumerable.Range(0, 42).Any(k => Holds(cx - 2 + k % 6, cy - 1 + k / 6));
        bool Room(int cx, int cy)
        {
            foreach (int k in Enumerable.Range(0, 4))
            {
                s.Body.Remove((y + k / 2) * N + x + k % 2);
            }
            // bare floor for it and one tile above and beside it (or its old place), and the ways stay
            bool free = Enumerable.Range(0, 16).All(k => s.At(cx - 1 + k % 4, cy - 1 + k / 4) == Storey.Floor && !s.Body.Contains((cy - 1 + k / 4) * N + cx - 1 + k % 4));
            if (free)
            {
                int rooms = s.Rooms();
                s.Put(cx, cy, 2, 2);
                free = s.Rooms() <= rooms;
                foreach (int k in Enumerable.Range(0, 4))
                {
                    s.Body.Remove((cy + k / 2) * N + cx + k % 2);
                }
            }
            s.Put(x, y, 2, 2);
            return free;
        }
        if (Safe(x, y))
        {
            return;
        }
        Count("UNSAFE");
        int up = Enumerable.Range(1, 3).FirstOrDefault(n => Room(x, y - n) && Safe(x, y - n));
        if (up > 0)
        {
            Count($"up {up} is enough");
            return;
        }
        bool side = Enumerable.Range(0, 20).Any(k => Room(x + (k % 5) - 2, y - k / 5) && Safe(x + (k % 5) - 2, y - k / 5));
        Count(side ? "up and to the side" : "more is needed");
    }

    // the block on its way: he behind it, and in the end everything open to him
    private static void Block(Storey s, GoalSetup m, (int X, int Y) b, string kind, ulong seed, int f)
    {
        int dx = Math.Sign(m.Target.X - b.X) * 2, dy = Math.Sign(m.Target.Y - b.Y) * 2;
        int steps = Math.Max(Math.Abs(m.Target.X - b.X), Math.Abs(m.Target.Y - b.Y)) / 2;
        for (int k = 0; k < 4; k++)
        {
            s.Body.Remove((b.Y + k / 2) * N + b.X + k % 2);
        }
        for (int n = 0; n <= steps; n++)
        {
            var (x, y) = (b.X + n * dx, b.Y + n * dy);
            if (n == steps && m.Below)
            {
                break;   // (it has fallen)
            }
            var own = Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2).Where(t => !s.Body.Contains(t)).ToArray();
            s.Body.UnionWith(own);
            var far = s.Explore(x - dx, y - dy);
            bool At(int i, int j) => far[j * N + i] >= 0;
            if (n == 0 && s.Explore(s.Down.X + 1, s.Down.Y + 6)[(y - dy) * N + x - dx] < 0)
            {
                Bad(kind + ": not behind it", seed, f);
            }
            if (!At(s.Up.X + 1, s.Up.Y + 6) || !At(s.Down.X + 1, s.Down.Y + 6))
            {
                Bad(kind + (n == steps ? ": shuts the way at its end" : ": shuts the way as it goes"), seed, f);
                s.Body.ExceptWith(own);
                break;
            }
            if (n == steps && m.Plates.Any(p => p != m.Target && !At(p.X, p.Y)))
            {
                Bad(kind + ": other plate out of reach", seed, f);
            }
            s.Body.ExceptWith(own);
        }
        s.Put(b.X, b.Y, 2, 2);
    }

    // x, y: the tile he stands on before a chest (its left upper one, width of the lid 2)
    private static void Firm(Storey s, int x, int y, int wide, string what, ulong seed, int f)
    {
        (bool Hole, bool Loose) In(int x0, int x1, int y0, int y1)
        {
            bool hole = false, loose = false;
            for (int j = y0; j <= y1; j++)
            {
                for (int i = x0; i <= x1; i++)
                {
                    int t = j * N + i;
                    hole |= s.At(i, j) is Storey.Air or Storey.Pit || s.Rim.Contains(t) || s.Foot.Contains(t);
                    loose |= s.Kind[t] != 0;
                }
            }
            return (hole, loose);
        }
        var near = In(x - 1, x + wide, y, y + 1);
        var some = In(x - 1, x + wide, y, y + 2);
        var all = In(x - 2, x + wide + 1, y - 1, y + 3);
        if (near.Hole || near.Loose)
        {
            Bad(what + ": falls where he opens it" + (near.Hole ? "" : " (loose)"), seed, f);
        }
        else if (some.Hole || some.Loose)
        {
            Bad(what + ": edge right behind him" + (some.Hole ? "" : " (loose)"), seed, f);
        }
        else if (all.Hole || all.Loose)
        {
            Bad(what + ": edge within two tiles" + (all.Hole ? "" : " (loose)"), seed, f);
        }
    }

    // From every place he can get to, whichever way the squares are, back to the stairs down?
    private static bool Trapped(Storey s)
    {
        if (s.Stars.Count + s.Orbs.Count == 0 || s.Restless)
        {
            return false;
        }
        const int all = N * N;
        var to = new List<int>[2 * all];
        var seen = new bool[2 * all];
        var next = new Queue<int>();
        void Come(int from, int x, int y, int state)
        {
            int node = state * all + y * N + x;
            if (x is < 0 or > 62 || y is < 0 or > 62 || !s.StandIn(x, y, state))
            {
                return;
            }
            if (from >= 0)
            {
                (to[node] ??= new()).Add(from);
            }
            if (!seen[node])
            {
                seen[node] = true;
                next.Enqueue(node);
            }
        }
        Come(-1, s.Down.X + 1, s.Down.Y + 6, 0);
        while (next.TryDequeue(out int node))
        {
            int at = node % all, state = node / all, x = at % N, y = at / N;
            for (int k = 0; k < 4; k++)
            {
                int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                Come(node, i, j, s.OnStar(i, j) && !s.OnStar(x, y) ? 1 - state : state);
            }
            if (s.Orbs.Count > 0 && s.BesideOrb(x, y))
            {
                Come(node, x, y, 1 - state);
            }
            foreach (var (a, b) in s.Ferries)
            {
                if (a == (x, y))
                {
                    Come(node, b.X, b.Y, state);
                }
                if (b == (x, y))
                {
                    Come(node, a.X, a.Y, state);
                }
            }
        }
        var back = new bool[2 * all];
        for (int state = 0; state < 2; state++)
        {
            int home = state * all + (s.Down.Y + 6) * N + s.Down.X + 1;
            if (seen[home])
            {
                back[home] = true;
                next.Enqueue(home);
            }
        }
        while (next.TryDequeue(out int node))
        {
            foreach (int from in to[node] ?? [])
            {
                if (!back[from])
                {
                    back[from] = true;
                    next.Enqueue(from);
                }
            }
        }
        return Enumerable.Range(0, 2 * all).Any(n => seen[n] && !back[n]);
    }
}
