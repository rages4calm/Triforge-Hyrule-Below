using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_GOAL=Foes|Switch|Lamps|Key: this goal on every floor of rooms. HB_RIDDLE=1..3: order below, block through the hole,
/// echo. HB_OPEN=1 (always with HB_ROBOT): all stairs are open. HB_GOALS=1: what each floor wants, in the log.
/// HB_PUT=frame:x:y,...: Link stands there (the visit goes on).
/// HB_PATIENCE=n: after so many frames the stairs open by themselves. HB_GOALALL=1: all goals of the tower, checked.
internal sealed class GoalSwitches : Part
{
    public GoalSwitches()
    {
        var goals = Parts.All.OfType<Goals>().First();
        goals.Riddle = Lab.Number("RIDDLE", 0);
        goals.Patience = Lab.Number("PATIENCE", goals.Patience);
        goals.All = Enum.TryParse(Lab.Text("GOAL"), out Goal goal) ? goal : null;
    }

    public override void Plan(Floor floor)
    {
        if (Lab.Has("ROBOT") && floor.Kind != FloorKind.Boss || Lab.Has("OPEN"))
        {
            floor.Record.Open = true;
        }
    }

    private readonly HashSet<int> _told = new();

    public override void Frame(Floor floor)
    {
        foreach (var put in Lab.List("PUT"))
        {
            if (put[0] == Tower.Frame)
            {
                Game.Link.X = floor.ToWorldX(put[1]);
                Game.Link.Y = floor.ToWorldY(put[2]);
            }
        }
        if (Lab.Has("GOALS") && floor.Record.Open && _told.Add(floor.Number))
        {
            Tower.Say($"GOAL floor {floor.Number} OPEN at frame {Tower.Frame}: {floor.Plan.Goal}");
        }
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
