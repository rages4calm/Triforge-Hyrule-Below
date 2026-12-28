using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_EDGES=n: the first n chests with an edge right behind the place before them. He comes to each of them nine times, a bit to the
/// side and a bit too low, turns up and presses A now and then. Does he open it or fall?
internal sealed class EdgeTest : Part
{
    private const int Each = 110;
    private List<(int Floor, int Chest)> _all;
    private int _t, _k = -1, _open, _fell, _none;
    private bool _down;
    private int _late;
    private readonly int[] _ways = new int[9];
    private readonly HashSet<(int, int)> _bad = new();

    public override void Always()
    {
        if (!Lab.Has("EDGES") || Tower.Frame < 40 && _all == null)
        {
            return;
        }
        _all ??= Find();
        if (_t % Each == 0 && _t > 0 && (!Tower.Playing || Game.Memory.player_near_pit_state != 0) && _late++ < 400)
        {
            Robot.Keys = 0;
            return;   // (a fall ends first)
        }
        _late = 0;
        if (_t++ % Each == 0)
        {
            Tell();
            if (++_k >= _all.Count * 9 && _all.Count > 0 || _all.Count == 0)
            {
                Tower.Say($"EDGES {_all.Count} chests, nine ways each: opened {_open}, fell {_fell}, neither {_none}; by way {string.Join(",", _ways)}; chests where one way failed: {_bad.Count}: {string.Join(" ", _bad.Take(12))}");
                Robot.Finished = true;
                return;
            }
            var (f, c) = _all[_k / 9];
            var floor = Tower[f];
            floor.Record.Taken = 0;
            Game.World.Rooms[floor.Room].ForgetState();
            var (x, y) = floor.Storey.Chests[c];
            _down = false;
            Tower.Go(f, x * 8 + (_k % 3 == 0 ? -2 : _k % 3 * 5 - 5), (y + 2) * 8 - 8 + _k / 3 % 3 * 5 + 2);
            foreach (var foe in Game.Actors.Sprites.Where(s => s.Exists && s.Kind == ActorKind.Enemy))
            {
                foe.Remove();
            }
        }
        int t = _t % Each;
        _down |= t > 20 && (Tower.Riding || (Tower.Here ?? Tower.Shown)?.Number != _all[_k / 9].Floor);
        Robot.Keys = t is < 24 or > 100 ? 0 : t < 26 ? (int)Buttons.Down : (int)(t % 14 < 4 ? Buttons.A : Buttons.Up);
    }

    private void Tell()
    {
        if (_k < 0)
        {
            return;
        }
        var (f, _) = _all[_k / 9];
        bool open = Tower[f].Record.Taken != 0;
        _open += open ? 1 : 0;
        _fell += !open && _down ? 1 : 0;
        _none += !open && !_down ? 1 : 0;
        _ways[_k % 9] += open ? 1 : 0;
        if (!open)
        {
            var at = (Tower.Here ?? Tower.Shown).LinkAt;
            var chest = Tower[f].Storey.Chests[_all[_k / 9].Chest];
            Tower.Say($"  floor {f}, way {_k % 9} (dx {(_k % 3 == 0 ? -2 : _k % 3 * 5 - 5)}, dy {_k / 3 % 3 * 5 - 6}): not opened, {(_down ? "FELL" : "there")}, Link at {at.X - chest.X * 8},{at.Y - chest.Y * 8 - 8} from the place before it, {Game.Link.State}, near a pit {Game.Memory.player_near_pit_state}");
            _bad.Add(_all[_k / 9]);
        }
    }

    private List<(int, int)> Find()
    {
        var all = new List<(int, int)>();
        for (int f = 1; f < 100 && all.Count < Lab.Number("EDGES", 0); f++)
        {
            var s = Tower[f].Storey;
            for (int c = 0; c < s.Chests.Count; c++)
            {
                var (x, y) = s.Chests[c];
                if (Enumerable.Range(0, 12).Any(k => s.At(x - 1 + k % 4, y + 2 + k / 4) is Storey.Air or Storey.Pit) != Lab.Has("SAFE"))   // HB_SAFE=1: the others, to compare
                {
                    all.Add((f, c));
                }
            }
        }
        return all;
    }
}
