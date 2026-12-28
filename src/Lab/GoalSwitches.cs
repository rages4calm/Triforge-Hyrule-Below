using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_GOAL=Foes|Switch|Lamps|Key: this goal on every floor of rooms. HB_RIDDLE=1..3: order below, block through the hole,
/// echo. HB_OPEN=1 (always with HB_ROBOT): all stairs are open. HB_GOALS=1: what each floor wants, in the log.
/// HB_PUT=frame:x:y,...: Link stands there (the visit goes on). HB_ORB=frame,...: the first orb is struck, wherever he is (frame:1: with every
/// foe set on a row that rises);
/// HB_ORBTELL=n: every n frames who is in a block that is up.
/// HB_HINT1=s, HB_HINT2=s: seconds until the hints. HB_KNOCK=0..2: once he may, Link knocks and gives this answer. HB_STRAY=frame: a foe is put
/// out of reach. HB_FAIL=frame: the part Goals fails.
/// HB_PATIENCE=n: after so many frames the stairs open by themselves. HB_GOALALL=1: all goals of the tower, checked.
internal sealed class GoalSwitches : Part
{
    public GoalSwitches()
    {
        var goals = Parts.All.OfType<Goals>().First();
        goals.Riddle = Lab.Number("RIDDLE", 0);
        OddOnes.KeepsBody = !Lab.Has("NOBODY");   // (HB_NOBODY=1: does Triforge itself get a resized hit box right?)
        goals.Patience = Lab.Number("PATIENCE", goals.Patience);
        Parts.All.OfType<Knock>().First().FirstHint = Lab.Number("HINT1", 90);
        Parts.All.OfType<Knock>().First().SecondHint = Lab.Number("HINT2", 180);
        goals.All = Enum.TryParse(Lab.Text("GOAL"), out Goal goal) ? goal : null;
    }

    public override void Plan(Floor floor)
    {
        if (Lab.Has("ROBOT") && floor.Kind != FloorKind.Boss || Lab.Has("OPEN"))
        {
            floor.Record.Open = true;
        }
    }

    private int _knocks, _stray = -1;
    private readonly HashSet<int> _told = new();

    public override void Frame(Floor floor)
    {
        Pots(floor);
        if (Lab.Has("KNOCK") && Tower.Frame > 90 && (Knock.IsOffered(floor) || Tower.Part<PerkCards>().PassesFor(floor) > 0) && Tower.Part<Goals>().IsShut(floor))
        {
            if (++_knocks == 1)
            {
                (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(floor.Storey.Up.X * 8 + 8), floor.ToWorldY(92));
            }
            int t = _knocks - 40, n = Lab.Number("KNOCK", 0);
            Robot.Keys = t is >= 0 and < 4 || t is >= 160 and < 164 ? (int)Buttons.A : t >= 40 && t < 40 + n * 20 && t % 20 < 4 ? (int)Buttons.Down : 0;
        }
        if (Tower.Frame >= Lab.Number("STRAY", int.MaxValue) && Tower.Part<Goals>().Wanted().FirstOrDefault() is { } lost)
        {
            var reach = LootPlaces.Reach(floor.Storey);
            // the wall tile that is farthest from every place he can get to
            int Far(int t) => Enumerable.Range(0, 4096).Where(q => reach[q]).Min(q => Math.Max(Math.Abs((q & 63) - (t & 63)), Math.Abs((q >> 6) - (t >> 6))));
            _stray = _stray >= 0 ? _stray : Enumerable.Range(0, 4096).Where(t => floor.Storey.At(t & 63, t >> 6) is Storey.Wall).MaxBy(Far);
            if (Tower.Frame % 600 == 0)
            {
                Tower.Say($"STRAY {lost.Name} in the wall at ({_stray & 63}, {_stray >> 6}), {Far(_stray)} tiles away");
            }
            (lost.X, lost.Y) = (floor.ToWorldX((_stray & 63) * 8), floor.ToWorldY((_stray >> 6) * 8));
        }
        if (Tower.Frame == Lab.Number("FAIL", -1))
        {
            Parts.Failed(Tower.Part<Goals>(), "Test", new Exception("made by HB_FAIL"));
        }
        foreach (var put in Lab.List("PUT"))
        {
            if (put[0] == Tower.Frame)
            {
                Game.Link.X = floor.ToWorldX(put[1]);
                Game.Link.Y = floor.ToWorldY(put[2]);
            }
        }
        foreach (var orb in Lab.List("ORB"))
        {
            if (orb[0] == Tower.Frame && floor.Storey.Orbs.Count > 0)
            {
                if (orb.Length > 1)   // (with everybody on the blocks that come up now)
                {
                    var up = floor.Storey.Fields.Find(q => !q.IsUp(Tower.Part<Blocks>().State));
                    int at = 0;
                    foreach (var foe in Game.Actors.Sprites.Where(q => q.State == SpriteState.Active && q.ModType == null))
                    {
                        foe.X = floor.ToWorldX((up.Box.X + at++ * 2 % up.Box.W) * 8);
                        foe.Y = floor.ToWorldY(up.Box.Y * 8);
                    }
                    Tower.Say($"ORB: {at} foes on the row at {up.Box}");
                }
                Tower.Part<Blocks>().Swap(floor, 0);
                Tower.Say($"ORB {Tower.Frame}: state {Tower.Part<Blocks>().State}, he {floor.LinkAt}");
            }
        }
        if (Lab.Has("ORBTELL") && Tower.Frame % Math.Max(1, Lab.Number("ORBTELL", 10)) == 0 && floor.Storey.Orbs.Count > 0)
        {
            bool In(int x, int y) => (uint)(y * 64 + x) < 4096 && floor.Storey.Kind[y * 64 + x] is (5 or 6) && floor.Storey.Blocked.Contains(y * 64 + x);
            var (ox, oy) = floor.LinkAt;
            if (_told.Add(-floor.Number))
            {
                Tower.Say($"ORBS of floor {floor.Number}: orbs {string.Join(" ", floor.Storey.Orbs)}; rows {string.Join(" ", floor.Storey.Fields.Select(q => (q.Kind == 5 ? "orange" : "blue") + q.Box))}");
            }
            Tower.Say($"ORBS {Tower.Frame}: state {Tower.Part<Blocks>().State}, he {ox},{oy} in a block {In(ox + 8 >> 3, oy + 16 >> 3)}; in blocks: " + string.Join(" ", Game.Actors.Sprites.Where(q => q.Exists && q.ModType == null && In(q.X - floor.ToWorldX(0) + 8 >> 3, q.Y - floor.ToWorldY(0) + 10 >> 3)).Select(q => $"{q.Name}#{q.Slot} {q.X - floor.ToWorldX(0)},{q.Y - floor.ToWorldY(0)}")));
        }
        if (Lab.Has("ONLY") && Tower.Frame == Lab.Number("ONLY", 0))
        {
            string kinds = Lab.Text("FOES");   // HB_ONLY=frame: all others than HB_FOES go
            foreach (var foe in Game.Actors.Sprites.Where(s => s.Kind == ActorKind.Enemy && !kinds.Contains(((int)s.GameType).ToString("X2"))).ToList())
            {
                foe.Remove();
            }
        }
        if (Lab.Has("GOALS") && Tower.Frame % 300 == 0)
        {
            Tower.Say($"FOES {Tower.Frame} he {floor.LinkAt} stands {floor.Stand(floor.LinkAt.X, floor.LinkAt.Y)} z {Game.Link.Z}: " + string.Join(", ", Game.Actors.Sprites.Where(s => s.Kind == ActorKind.Enemy).Select(s => $"{s.Slot}:{(int)s.GameType:X2} {s.State} ai {s.AiState} at {s.X - floor.ToWorldX(0)},{s.Y - floor.ToWorldY(0)} life {s.Health}")));
        }
        if (Lab.Has("GOALS") && floor.Record.Open && _told.Add(floor.Number))
        {
            Tower.Say($"GOAL floor {floor.Number} OPEN at frame {Tower.Frame}: {floor.Plan.Goal}");
        }
    }

    private static byte Byte(int at) => ((byte[])Type.GetType("Triforge.ZeldaGame.Ram, Triforge.Game").GetField("g_ram", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).GetValue(null))[at];

    // HB_POTPLAN=seeds: where the old choice of a floor tile took one that is empty for the game, or found none
    private static void PotPlan(int seeds)
    {
        var bad = new List<string>();
        int pots = 0, empty = 0, none = 0;
        for (int seed = 1; seed <= seeds; seed++)
        {
            for (int number = 1; number < 100; number++)
            {
                if (number % 5 == 0 || number % 10 == 4)
                {
                    continue;
                }
                var s = LootPlaces.Furnish(Storeys.Make((ulong)seed, number, Storeys.TenLooks.Split(',')), (ulong)seed, number, Storeys.TenLooks.Split(','));
                foreach (var (x, y) in s.Pots)
                {
                    pots++;
                    int e = 0, no = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int at = OldLike(s, x + k % 2, y + k / 2);
                        e += at >= 0 && StoreyDraw.Own(s, at) ? 1 : 0;
                        no += at < 0 ? 1 : 0;
                    }
                    empty += e > 0 ? 1 : 0;
                    none += no > 0 ? 1 : 0;
                    if (e + no > 0 && bad.Count < 400)
                    {
                        bad.Add($"{seed}:{number}:{x * 8},{y * 8}:{(e > 0 ? "E" : "N")}");
                    }
                }
            }
        }
        Tower.Say($"POTPLAN {pots} pots, {empty} empty, {none} none; floors " + string.Join(" ", bad.GroupBy(b => b.Split(':')[1] + b[^1]).Select(g => g.Key + "x" + g.Count())));
        Tower.Say("POTPLAN " + string.Join(" ", bad.TakeLast(6)));
    }

    private static int OldLike(Storey s, int x, int y)
    {
        for (int t = (y & 3) * 64 + (x & 3); t < 4096; t += (t & 63) + 4 < 64 ? 4 : 256 - (t & 60))
        {
            bool bare = (t & 63) is > 0 and < 63 && t is > 64 and < 4032;
            for (int k = 0; k < 9 && bare; k++)
            {
                int n = t + (k / 3 - 1) * 64 + k % 3 - 1;
                bare = s.M[n] == Storey.Floor && !s.Body.Contains(n) && !s.Rim.Contains(n) && !s.Lawn.Contains(n);
            }
            if (bare)
            {
                return t;
            }
        }
        return -1;
    }

    // HB_POTS=1: one pot after the other, 100 frames each: he stands below it, lifts it and throws it (HB_HOLD presses)
    private void Pots(Floor floor)
    {
        if (Lab.Has("POTPLAN") && Tower.Frame == 60)
        {
            PotPlan(Lab.Number("POTPLAN", 1));
        }
        int turn = Tower.Frame - 200;
        if (Lab.Has("POTS") && turn > 0 && turn % 100 == 60 && turn / 100 < floor.Storey.Pots.Count)
        {
            var (px, py) = floor.Storey.Pots[turn / 100];
            var under = Enumerable.Range(0, 4).Select(k => Game.Memory.Get_dung_bg2((py + k / 2) * 64 + px + k % 2)).ToList();
            Tower.Say($"UNDER pot {turn / 100}: {string.Join(" ", under.Select(w => w.ToString("X4")))}{(under.Contains(Machine.NoTile) ? " BLACK" : "")}");
        }
        if (!Lab.Has("POTS") || turn < 0 || turn % 100 != 0 || turn / 100 >= floor.Storey.Pots.Count)
        {
            return;
        }
        var (x, y) = floor.Storey.Pots[turn / 100];
        Game.Link.X = floor.ToWorldX(x * 8);
        Game.Link.Y = floor.ToWorldY(y * 8 + 9);
        Tower.Say($"POT {turn / 100} at {x * 8},{y * 8} pack {Byte(0xAA4)} dark {Byte(0xFFF)} set {Byte(0xAA3)} in {Byte(0x1B)} type {string.Join("/", Game.Actors.Sprites.Where(q => (int)q.GameType == 0xEC).Select(q => q.Slot))}");
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (Lab.Has("ROBOT") && floor.Kind == FloorKind.Boss)
        {
            Parts.All.OfType<Goals>().First().Unshut(floor);   // (Record.Open would make it a garden)
        }
        if (Lab.Has("GOALALL") && _told.Add(-1))
        {
            Everything();
        }
        if (!Lab.Has("GOALS"))
        {
            return;
        }
        var m = Parts.All.OfType<Goals>().First().SetupOf(floor);
        string List(IEnumerable<(int X, int Y)> all) => string.Join(" ", all.Select(p => $"{p.X * 8}:{p.Y * 8}"));
        Tower.Say($"GOAL floor {floor.Number} {floor.Storey.Name}: {floor.Plan.Goal} open {floor.Record.Open} up {floor.Storey.Up.X * 8} at {floor.LinkAt}" + (m == null ? "" : $" lamps {List(m.Lamps)} order {string.Join("", m.Order ?? [])} glass {List(m.Glass)} plates {List(m.Plates)} echo {m.Echo} block {m.Block?.X * 8}:{m.Block?.Y * 8} to {m.Target.X * 8}:{m.Target.Y * 8} below {m.Below} key {m.Key.X * 8}:{m.Key.Y * 8}"));
    }

    // HB_GOALALL=1: the goals of all hundred floors of this tower, checked on paper
    private static void Everything()
    {
        var goals = Parts.All.OfType<Goals>().First();
        var kinds = new SortedDictionary<string, int>();
        string line = "";
        int twice = 0, broken = 0;
        double worst = 0;
        Goal before = Goal.Open;
        for (int n = 1; n <= 100; n++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var floor = Tower[n];
            worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
            var goal = floor.Plan.Goal;
            twice += goal == before && goal != Goal.Open ? 1 : 0;
            before = goal;
            var m = goals.SetupOf(floor);
            string kind = goal + (m == null ? "" : m.Order != null ? "+order" : m.Below ? "+hole" : m.Echo ? "+echo" : m.Block != null ? "+block" : "");
            kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
            line += n <= 11 ? $" {n}:{kind}" : "";
            bool bad = m != null && !floor.Storey.Whole(out _) || goal == Goal.Lamps && m.Lamps.Count < 2 || goal == Goal.Switch && m.Plates.Count == 0 && !m.Below;
            broken += bad ? 1 : 0;
            if (bad)
            {
                Tower.Say($"GOAL BROKEN floor {n} {floor.Storey.Name} {kind}");
            }
        }
        Tower.Say($"GOALALL seed {Tower.Climb.Seed}:{line} | {string.Join(" ", kinds.Select(k => k.Key + " " + k.Value))} | twice {twice}, broken {broken}, slowest {worst:F1} ms");
    }
}
