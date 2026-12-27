namespace HyruleBelow.Lab;

/// HB_GOAL=Foes|Switch|Lamps|Key: this goal on every floor of rooms. HB_RIDDLE=1..3: order below, block through the hole,
/// echo. HB_OPEN=1 (always with HB_ROBOT): all stairs are open. HB_GOALS=1: what each floor wants, in the log.
internal sealed class GoalSwitches : Part
{
    public GoalSwitches()
    {
        var goals = Parts.All.OfType<Goals>().First();
        goals.Riddle = Lab.Number("RIDDLE", 0);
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
        if (Lab.Has("GOALS") && floor.Record.Open && _told.Add(floor.Number))
        {
            Tower.Say($"GOAL floor {floor.Number} OPEN at frame {Tower.Frame}: {floor.Plan.Goal}");
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (!Lab.Has("GOALS"))
        {
            return;
        }
        var m = Parts.All.OfType<Goals>().First().SetupOf(floor);
        string List(IEnumerable<(int X, int Y)> all) => string.Join(" ", all.Select(p => $"{p.X * 8}:{p.Y * 8}"));
        Tower.Say($"GOAL floor {floor.Number} {floor.Storey.Name}: {floor.Plan.Goal} open {floor.Record.Open} up {floor.Storey.Up.X * 8} at {floor.LinkAt}" + (m == null ? "" : $" lamps {List(m.Lamps)} order {string.Join("", m.Order ?? [])} glass {List(m.Glass)} plates {List(m.Plates)} echo {m.Echo} block {m.Block?.X * 8}:{m.Block?.Y * 8} to {m.Target.X * 8}:{m.Target.Y * 8} below {m.Below} key {m.Key.X * 8}:{m.Key.Y * 8}"));
    }
}
