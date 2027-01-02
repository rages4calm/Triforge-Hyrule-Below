using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_BRAIN=hero (or another temper): a brain plays Link, with honest hearts and the level he has on that floor.
/// HB_ON=3,7,12: these floors one after the other, he comes by the stairs; else he goes on as long as he lives.
/// HB_LIMIT: frames for one floor (3600). At the end of each floor a line: how he left it, who hurt him.
/// HB_BRAINTELL=n: what he is at, every n frames. HB_BRAINSTEPS=from:to: every frame.
internal sealed class BrainTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new BrainTest());
#pragma warning restore CA2255

    private readonly SortedDictionary<string, int> _hurt = new();
    private readonly SortedDictionary<string, int> _did = new();
    private readonly List<string> _results = new();
    private Brain _brain;
    private int[] _floors = [];
    private int _at = -1, _since, _won, _wait;
    private bool _over;

    private static bool On => Lab.Has("BRAIN");

    public override void Begin(bool resumed)
    {
        if (On)
        {
            _floors = Lab.Text("ON").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
            Ways.Forget();
            Sight.Forget();
        }
    }

    private static void Fit(int number)
    {
        int block = (number - 1) / 10;
        Tower.Climb.Level = Math.Max(1, 1 + (int)(2.5f * block + .25f * ((number - 1) % 10)));
        int hearts = Lab.Number("BRAINHEARTS", 3 + block);
        Game.Memory.link_health_capacity = (byte)(hearts * 8);
        Game.Memory.link_health_current = (byte)(hearts * 8);
        Game.Memory.link_sword_type = (byte)(number > 82 ? 4 : number > 52 ? 3 : number > 22 ? 2 : 1);
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (!On)
        {
            return;
        }
        if (_floors.Length > 0 && (_at < 0 || floor.Number != _floors[_at]))
        {
            return;
        }
        _brain = new Brain(Enum.TryParse(Lab.Text("BRAIN"), true, out TemperKind kind) ? kind : TemperKind.Hero);
        _since = Tower.Frame;
        _over = false;
        _hurt.Clear();
        _did.Clear();
        Fit(floor.Number);
        Tower.Say($"BRAIN {_brain.Kind} on floor {floor.Number} ({floor.Storey.Name}, {floor.Storey.Trick}{(floor.Storey.IsRiddle ? " riddle" : "")}), goal {floor.Plan.Goal}, foes {string.Join(" ", floor.Plan.Foes.Select(f => (Bestiary.Of(f.Kind)?.Name ?? "?") + (f.Elite ? "*" : "")))}, {Game.Memory.link_health_capacity / 8} hearts, level {Tower.Climb.Level}");
    }

    public override void Leave(Floor floor, Way way)
    {
        if (On && _brain != null && !_over)
        {
            Done(floor, way == Way.Stairs && Math.Abs(floor.LinkAt.X - floor.Storey.Up.X * 8 - 8) < 20 ? "UP" : way.ToString());
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (On)
        {
            string who = blow.Attacker?.Name ?? "a shot";
            _hurt[who] = _hurt.GetValueOrDefault(who) + blow.Amount;
        }
    }

    private void Done(Floor floor, string how)
    {
        _over = true;
        _won += how == "UP" ? 1 : 0;
        string line = $"{floor.Number}: {how} after {Tower.Frame - _since} frames, hearts {Game.Memory.link_health_current}/{Game.Memory.link_health_capacity}, {_brain.Cuts} cuts, hurt by {string.Join(" ", _hurt.Select(h => $"{h.Key}:{h.Value}"))}, was at {string.Join(" ", _did.OrderByDescending(d => d.Value).Select(d => $"{d.Key}:{d.Value}"))}";
        _results.Add(line);
        Tower.Say("RESULT " + line);
        Robot.Keys = 0;
        _wait = 30;
    }

    public override void Frame(Floor floor)
    {
        if (!On || _brain == null || _over)
        {
            return;
        }
        Robot.Keys = (int)_brain.Think(Game.Players.Links[0], floor);
        _did[_brain.Now.ToString()] = _did.GetValueOrDefault(_brain.Now.ToString()) + 1;
        if (Lab.Number("BRAINTELL", 0) is > 0 and var every && Tower.Frame % every == 0)
        {
            Tower.Say($"  {Tower.Frame}: {_brain.Now} at {floor.LinkAt}, keys {(Buttons)Robot.Keys}, {_brain.Tell}, hearts {Game.Memory.link_health_current}, {string.Join(" ", Enumerable.Range(0, Sight.Count).Select(i => $"{Sight.All[i].Body.Name}#{Sight.All[i].Slot}@{Sight.All[i].CX:F0},{Sight.All[i].CY:F0}"))}");
        }
        if (Lab.List("BRAINSTEPS") is [[var from, var to], ..] && Tower.Frame >= from && Tower.Frame < to)
        {
            Tower.Say($"  STEP {Tower.Frame}: {_brain.Now} {floor.LinkAt} {Game.Link.Facing}, keys {(Buttons)Robot.Keys}, {Game.Link.State}, {_brain.Tell}");
        }
        if (Lab.List("BRAINMAP") is [[var when], ..] && Tower.Frame == when)   // HB_BRAINMAP=frame: the ground around him
        {
            int cx = floor.LinkAt.X >> 3, cy = floor.LinkAt.Y + 8 >> 3;
            for (int y = cy - 8; y < cy + 9; y++)
            {
                Tower.Say($"  {y,3} " + string.Concat(Enumerable.Range(cx - 14, 30).Select(x => x == cx && y == cy ? '@' : floor.Storey.At(x, y) switch { Storey.Floor => floor.StandTile(x, y) ? '.' : ',', Storey.Wall => '#', Storey.Pit => 'o', _ => ' ' }))
                    + "  " + string.Join(" ", Enumerable.Range(cx - 3, 8).Select(x => Ways.Cost(floor, Ways.State(floor), x, y) + ":" + _brain.FarAt(floor, x, y))));
            }
        }
        if (Tower.Frame - _since > Lab.Number("LIMIT", 3600) || _brain.GivesUp)
        {
            Done(floor, _brain.GivesUp ? "GAVE UP" : "TIME");
        }
    }

    public override void Always()
    {
        if (!On)
        {
            return;
        }
        if (!Tower.Playing)
        {
            Robot.Keys = !Tower.Riding && Tower.Frame % 50 < 3 ? (int)Buttons.A : 0;   // (a choice, a text)
        }
        if (_floors.Length == 0 || !(_over || _at < 0) || _wait-- > 0 || Tower.Riding || Tower.Here == null)
        {
            return;
        }
        if (++_at >= _floors.Length)
        {
            Tower.Say($"BRAIN {Lab.Text("BRAIN")}: {_won} of {_floors.Length} floors\n  " + string.Join("\n  ", _results));
            Robot.Finished = true;
            _at--;
            _wait = int.MaxValue;
            return;
        }
        _brain = null;
        _over = false;
        var next = Tower.Now[_floors[_at]];
        Tower.Go(next.Number, next.Entry.X, next.Entry.Y);
    }
}
