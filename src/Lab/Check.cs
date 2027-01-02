using System.Diagnostics;

namespace HyruleBelow.Lab;

/// HB_CHECK=n: n towers of 100 floors as pure logic: is every floor whole, do its stairs lie over those below?
internal static class Check
{
    public static void Run()
    {
        TrickPlan.Old = Lab.Number("RULES", Climb.NewestRules) < 2;
        Storey.FirmChests = Lab.Number("RULES", Climb.NewestRules) >= 3;
        Storey.SureChests = Lab.Number("RULES", Climb.NewestRules) >= 4;
        Specials.On = Lab.Number("RULES", Climb.NewestRules) >= 5;
        TrickPlan.Debug = Lab.Has("WHY") ? Tower.Say : null;
        ulong first = ulong.Parse(Lab.Text("SEED", "1"));
        int towers = Lab.Number("CHECK", 10), bad = 0, floors = 0, most = 0;
        var looks = Storeys.TenLooks.Split(',');
        // HB_PRINT=1: a number for every floor instead, to compare two builds (HB_RULES=1: a climb from before 0.10)
        if (Lab.Has("PRINT"))
        {
            for (int t = 0; t < towers; t++)
            {
                var line = new System.Text.StringBuilder();
                for (int f = 1; f <= 100; f++)
                {
                    var s = LootPlaces.Furnish(Storeys.Make(first + (ulong)t, f, looks), first + (ulong)t, f, looks);
                    uint h = 17;
                    void Add(int v) => h = h * 16777619 ^ (uint)v;
                    for (int i = 0; i < 4096; i++)
                    {
                        Add((int)s.At(i & 63, i >> 6));
                    }
                    foreach (var (x, y) in s.Torches.Select(k => (k.X, k.Y)).Concat(s.Pots.Select(k => (k.X, k.Y))).Concat(s.Chests.Select(k => (k.X, k.Y))).Concat(s.Foes.Select(k => (k.X, k.Y))))
                    {
                        Add(x * 64 + y);
                    }
                    line.Append(' ').Append(f).Append(':').Append(s.Name).Append('/').Append(s.Trick).Append('/').Append(h.ToString("X8"));
                }
                Tower.Say($"PRINT {first + (ulong)t}{line}");
            }
            return;
        }
        var kinds = new Dictionary<string, int>();
        var lost = new Dictionary<string, int>();
        var tight = new Dictionary<string, int>();
        var tricks = new Dictionary<string, int>();
        int normal = 0;
        var alone = new HashSet<string>();   // the shapes of the floors without a boss or a captain
        var watch = Stopwatch.StartNew();
        for (int t = 0; t < towers; t++)
        {
            Storey below = null;
            for (int f = 1; f <= 100; f++)
            {
                var storey = LootPlaces.Furnish(Storeys.Make(first + (ulong)t, f, looks), first + (ulong)t, f, looks);
                floors++;
                most = Math.Max(most, storey.Tries);
                kinds[storey.Name] = kinds.GetValueOrDefault(storey.Name) + 1;
                if (!storey.Whole(out _))
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): not whole");
                }
                if (below != null && below.Up.X != storey.Down.X)
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f}: stairs {storey.Down.X} over {below.Up.X}");
                }
                if (Specials.Of(first + (ulong)t, f) is Special.Repeat && storey.Again == null || Specials.Of(first + (ulong)t, f) is Special.Stolen && storey.Stolen == null)
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): not the special storey it should be");
                }
                // a floor tile beside a hole is an edge: nothing may stand on it
                foreach (var (what, x, y) in storey.Torches.Select(k => ("torch", k.X, k.Y)).Concat(storey.Pots.Select(k => ("pot", k.X, k.Y)))
                    .Concat(storey.Chests.Select(k => ("chest", k.X, k.Y))).Concat(storey.Foes.Select(k => ("foe", k.X, k.Y)))
                    .Concat(storey.Pieces.Where(k => k.Family == 1 && k.Id == 0x39).SelectMany(k => new[] { ("column", k.X, k.Y), ("column", k.X, k.Y + 2) })))
                {
                    if (Enumerable.Range(0, 16).Any(k => storey.At(x - 1 + k % 4, y - 1 + k / 4) is Storey.Air or Storey.Pit))
                    {
                        bad++;
                        Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): a {what} at {x},{y} is cut");
                    }
                }
                if (f % 10 is not (0 or 4 or 5) && (below?.Name == storey.Name || storey.Foes.Count < 3 && storey.Again == null))
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): twice in a row, or {storey.Foes.Count} foes ({Specials.Of(first + (ulong)t, f)}, {Puzzles.Of(first + (ulong)t, f).What}, {storey.Trick})");
                }
                // the way between the stairs with a tile to spare, or he has to squeeze through
                if (!storey.Roomy())
                {
                    tight[storey.Name] = tight.GetValueOrDefault(storey.Name) + 1;
                    Tower.Say($"TIGHT tower {first + (ulong)t} floor {f} ({storey.Name}), before its loot: {!Storeys.Make(first + (ulong)t, f, looks).Roomy()}, finds {string.Join(" ", storey.Finds)}");
                }
                // who falls down here must be able to go on from wherever he lands
                if (storey.Pockets() > 0)
                {
                    lost[storey.Name] = lost.GetValueOrDefault(storey.Name) + 1;
                }
                if (storey.Orbs.Count > 0)
                {
                    Blocks(storey, first + (ulong)t, f);
                }
                if (storey.Trick != Trick.None)
                {
                    bool there = storey.Squares.Count + storey.Ferries.Count + storey.Stars.Count + storey.Winds.Count + storey.Bells.Count + storey.Orbs.Count + storey.Bands.Count + storey.Kind.Count(k => k == Storey.Frozen) > 0 || storey.Trick == Trick.Flame;
                    string trick = storey.Trick + (!there ? " MISSING" : storey.IsRiddle ? " riddle" : "");
                    tricks[trick] = tricks.GetValueOrDefault(trick) + 1;
                    if (!there)
                    {
                        Tower.Say($"MISSING tower {first + (ulong)t} floor {f} ({storey.Name}): {storey.Trick}");
                    }
                }
                if (storey.Tries > 30)
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f}: card {Storeys.Card(first + (ulong)t, f)} never fits");
                }
                if (f % 10 is not (0 or 5))
                {
                    normal++;
                    alone.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(storey.M)));
                }
                below = storey;
            }
        }
        Tower.Say($"SHAPES: {alone.Count} different ones on {normal} floors without a boss or captain");
        Tower.Say($"CHECK: {floors} floors, {bad} bad, most tries {most}, mean {watch.Elapsed.TotalMilliseconds / floors:F2} ms; {string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"))}");
        Tower.Say($"CHECK: floors with a place he cannot walk away from: {string.Join(", ", lost.Select(k => $"{k.Key} {k.Value}"))}");
        Tower.Say($"CHECK: only a tight way between the stairs: {string.Join(", ", tight.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value} of {kinds[k.Key]}"))}");
        Tower.Say($"CHECK: tricks: {string.Join(", ", tricks.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"))}");
        if (s_fields.Count > 0)
        {
            Tower.Say($"BLOCKS: {s_strikes.Values.Sum()} floors, {s_traps} with a trap; strikes to the stairs: {string.Join(", ", s_strikes.Select(k => $"{k.Key}: {k.Value}"))}; orbs: {string.Join(", ", s_orbs.Select(k => $"{k.Key}: {k.Value}"))}; pieces of rows: {string.Join(", ", s_fields.Select(k => $"{k.Key}: {k.Value}"))}; tries: {string.Join(", ", s_tries.Select(k => $"{k.Key}: {k.Value}"))}");
        }
        Robot.Finished = true;
    }

    private static readonly SortedDictionary<int, int> s_strikes = new(), s_orbs = new(), s_fields = new(), s_tries = new();
    private static int s_traps;

    // The coloured blocks, counted once more in a way of its own: from every place, whichever colour is up, to the stairs up,
    // the stairs down and every chest? And how many strikes does the way up need at least?
    private static void Blocks(Storey s, ulong seed, int floor)
    {
        const int n = 4096;
        // (backwards from each goal: the last step first)
        int[] Back(int x, int y)
        {
            var strikes = new int[2 * n];
            Array.Fill(strikes, 99);
            var next = new LinkedList<int>();
            void Come(int i, int j, int state, int count, bool first)
            {
                if (i is >= 0 and < 63 && j is >= 0 and < 63 && s.StandIn(i, j, state) && count < strikes[state * n + j * 64 + i])
                {
                    strikes[state * n + j * 64 + i] = count;
                    if (first)
                    {
                        next.AddFirst(state * n + j * 64 + i);
                    }
                    else
                    {
                        next.AddLast(state * n + j * 64 + i);
                    }
                }
            }
            Come(x, y, 0, 0, true);
            Come(x, y, 1, 0, true);
            while (next.First is { } head)
            {
                next.RemoveFirst();
                int at = head.Value % n, state = head.Value / n, i = at % 64, j = at / 64, count = strikes[head.Value];
                Come(i - 1, j, state, count, true);
                Come(i + 1, j, state, count, true);
                Come(i, j - 1, state, count, true);
                Come(i, j + 1, state, count, true);
                if (s.BesideOrb(i, j))
                {
                    Come(i, j, 1 - state, count + 1, false);
                }
            }
            return strikes;
        }
        var goals = new List<(string What, int X, int Y)> { ("stairs up", s.Up.X + 1, s.Up.Y + 6), ("stairs down", s.Down.X + 1, s.Down.Y + 6) };
        goals.AddRange(s.Chests.Select(c => ("chest", c.X, c.Y + 2)));
        bool trap = false;
        foreach (var (what, x, y) in goals)
        {
            var strikes = Back(x, y);
            for (int k = 0; k < 2 * n && !trap; k++)
            {
                int i = k % n % 64, j = k % n / 64;
                bool island = s.Catch is { } c && i >= c.X - 1 && i <= c.X + c.W && j >= c.Y - 1 && j <= c.Y + c.H;
                if (strikes[k] == 99 && !island && s.StandIn(i, j, k / n))
                {
                    trap = true;
                    Tower.Say($"TRAP tower {seed} floor {floor} ({s.Name}): from {i},{j} in state {k / n} no way to the {what}");
                }
            }
            if (what == "stairs up")
            {
                int up = strikes[(s.Down.Y + 6) * 64 + s.Down.X + 1];
                s_strikes[up] = s_strikes.GetValueOrDefault(up) + 1;
            }
        }
        s_traps += trap ? 1 : 0;
        s_orbs[s.Orbs.Count] = s_orbs.GetValueOrDefault(s.Orbs.Count) + 1;
        s_fields[s.Fields.Count] = s_fields.GetValueOrDefault(s.Fields.Count) + 1;
        s_tries[s.Tries] = s_tries.GetValueOrDefault(s.Tries) + 1;
    }
}

/// HB_MAP=floor: the storey's plan as text in the log. . air, # wall, _ hole, blank floor, o body (pot, lamp, stairs), + solid,
/// - too narrow to stand, 1 2 3 the squares of a trick, 5 6 blocks (orange, blue), O an orb, * a star, @ a cloud's dock, F a foe.
internal static class MapText
{
    public static void Say(Floor floor)
    {
        var s = floor.Storey;
        Tower.Say($"MAP floor {floor.Number} {s.Name} {s.Trick}{(s.IsRiddle ? " riddle" : "")}: down {s.Down}, up {s.Up}, stars {string.Join(" ", s.Stars)}, ferries {string.Join(" ", s.Ferries)}, answer {string.Join(" ", s.Answer)}");
        for (int y = 6; y < 60; y++)
        {
            Tower.Say($"{y,2} " + string.Concat(Enumerable.Range(4, 56).Select(x =>
            {
                int t = y * 64 + x;
                return s.Ferries.Any(f => f.From == (x, y) || f.To == (x, y)) ? '@' : s.Orbs.Any(k => x >= k.X && x < k.X + 2 && y >= k.Y && y < k.Y + 2) ? 'O' : s.Stars.Any(k => x >= k.X && x < k.X + 2 && y >= k.Y && y < k.Y + 2) ? '*'
                    : s.Foes.Contains((x, y)) ? 'F' : s.Kind[t] != 0 ? (char)('0' + s.Kind[t]) : s.Body.Contains(t) ? 'o' : s.Solid.Contains(t) ? '+' : s.Rim.Contains(t) ? '-' : ".*#_"[s.M[t]] is var c && c == '*' ? ' ' : c;
            })));
        }
    }
}
