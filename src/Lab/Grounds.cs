using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_GROUND=1: Link is put on every belt of the floor (60 frames without a button, 60 against it) and onto the ice (he runs,
/// then lets go): how far he was carried, in the log. HB_GROUND=2: only says where the foes on belts are, every 20 frames;
/// 3: how fast he is, every 5 frames.
internal sealed class Grounds : Part
{
    private int _at, _which;
    private (int X, int Y) _from;
    private List<(int X, int Y, int Way)> _places;

    public override void Arrive(Floor floor, Way way)
    {
        _places = null;
        (_at, _which) = (0, 0);
        if (Lab.Has("GROUND"))
        {
            Tower.Say($"GROUND floor {floor.Number} {floor.Storey.Name}: haste {floor.Storey.Haste}, {string.Join("; ", floor.Storey.Bands)}, ice {floor.Storey.Kind.Count(k => k == Storey.Frozen)}");
        }
    }

    public override void Frame(Floor floor)
    {
        if (Lab.Text("GROUND") == "2" && Tower.Frame % 20 == 0)
        {
            foreach (var foe in Game.Actors.Sprites.Where(f => f.Kind == ActorKind.Enemy))
            {
                int x = foe.X - floor.ToWorldX(0), y = foe.Y - floor.ToWorldY(0);
                if (floor.Storey.Runs.TryGetValue((y + 10 >> 3) * 64 + (x + 8 >> 3), out int runs))
                {
                    Tower.Say($"GROUND {Tower.Frame}: foe {foe.Slot} {foe.GameType} {foe.State} at {x},{y}, belt {"NSWE"[runs]}");
                }
            }
        }
        if (Lab.Text("GROUND") == "3" && Tower.Frame % 5 == 0)
        {
            var m = Game.Memory;
            Tower.Say($"GROUND {Tower.Frame}: he {floor.LinkAt} {Game.Link.State} belt {m.link_on_conveyor_belt} ice {m.link_flag_moving} speed {m.swimcoll_var7[1]},{m.swimcoll_var7[0]} pit {m.player_near_pit_state}");
        }
        if (Lab.Text("GROUND") != "1" || Tower.Frame < 60)
        {
            return;
        }
        var s = floor.Storey;
        _places ??= s.Bands.Select(b => (b.X * 8 + b.W * 4 - 8, b.Y * 8 + b.H * 4 - 16, b.Way))
            .Concat(Enumerable.Range(0, 4096).Where(t => Enumerable.Range(0, 64).All(k => t + k / 8 * 64 + k % 8 < 4096 && s.Kind[t + k / 8 * 64 + k % 8] == Storey.Frozen)).Where((_, n) => n % 40 == 0).SelectMany(t => new[] { (t % 64 * 8 + 24, t / 64 * 8 + 16, 4), (t % 64 * 8 + 24, t / 64 * 8 + 16, 5) })).ToList();
        if (_which >= _places.Count)
        {
            return;
        }
        var (px, py, way) = _places[_which];
        var (lx, ly) = floor.LinkAt;
        int[] against = [32, 16, 128, 64, 128, 32];
        if (_at == 0)
        {
            Game.Link.X = floor.ToWorldX(px);
            Game.Link.Y = floor.ToWorldY(py);
        }
        else if (_at is 1 or 61 or 21 or 121)
        {
            if (_at is 61 or 121 || _at == 21 && way >= 4)
            {
                Tower.Say($"GROUND {(way < 4 ? $"belt {_which} {"NSWE"[way]}" : $"ice {(way == 4 ? "east" : "south")}")} {(_at == 61 ? way < 4 ? "60 frames still" : "40 frames after he let go" : _at == 21 ? "20 frames running" : "60 frames against it")}: {lx - _from.X},{ly - _from.Y} from {_from} on {Tower.Frame}");
            }
            if (_at != 21 || way >= 4)
            {
                _from = (lx, ly);
            }
        }
        Robot.Keys = way < 4 ? _at > 60 ? against[way] : 0 : _at is > 0 and < 21 ? against[way] : 0;
        if (++_at > (way < 4 ? 121 : 61))
        {
            _at = 0;
            _which++;
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (Lab.Has("GROUND"))
        {
            Tower.Say($"GROUND he leaves floor {floor.Number} by {way} at {floor.LinkAt}, test {_which} frame {_at}");
        }
    }
}
