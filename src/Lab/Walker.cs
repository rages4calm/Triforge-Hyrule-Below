using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_ROBOT=1: walks to every staircase; HB_FALLS=n: jumps into a hole once on every n-th floor; HB_TOP=n: finished there.
internal sealed class Walker : Part
{
    public override bool OnStage => true;

    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right;

    private readonly HashSet<int> _fell = new();
    private Floor _aim;
    private int[] _way;
    private bool _toPit;
    private int _hold, _away, _awayFor, _since;

    public override void Always()
    {
        if (Lab.Text("ROBOT") != "1")
        {
            return;
        }
        Robot.Keys = 0;
        var m = Game.Memory;
        m.link_health_current = m.link_health_capacity;   // (it does not fight)
        if (ReplayTest.Again)   // (the recording's buttons count now)
        {
            return;
        }
        if (Tower.Blue != null && Tower.Part<Gifts>().IsOffering)
        {
            Robot.Keys = Tower.Frame % 20 < 4 ? (int)Buttons.A : 0;
        }
        else if (Tower.Playing)
        {
            Walk(Tower.Here);
        }
        else if (Tower.Frame - _since > 9000)
        {
            Tower.Say($"QUIET for long: height {Tower.Height}, module {m.main_module_index} {m.submodule_index}/{m.subsubmodule_index}");
            Robot.Finished = true;
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        _aim = null;
        if (floor.Number >= Lab.Number("TOP", Lab.Has("ROBOT") && Tower.Blue != null ? Tower.Blue.Roof : 1000))
        {
            Robot.Finished = true;
        }
    }

    private void Walk(Floor floor)
    {
        var storey = floor.Storey;
        var (lx, ly) = floor.LinkAt;
        ly += 8;   // his feet's box
        if (_aim != floor || _way == null)
        {
            Aim(floor, lx, ly);
        }
        if (floor.Number == 0)   // (below the door, with HB_AT=240:248:190: straight up and in)
        {
            Robot.Keys = Up;
            return;
        }
        if (Tower.Frame - _since > Lab.Number("LIMIT", 3000))
        {
            Tower.Say($"STUCK on floor {floor.Number} ({storey.Name}) at {lx},{ly}, aim {(_toPit ? "a pit" : "the stairs")}");
            Robot.Finished = true;
            return;
        }
        if (!_toPit && Game.Memory.link_player_handler_state == 1 && (Game.Memory.tiledetect_pit_tile & 15) != 0)
        {
            FromTheEdge(storey, lx, ly);
        }
        if (_awayFor > 0)
        {
            _awayFor--;
            Robot.Keys = _away;
            return;
        }
        if (storey.Trick == Trick.Blocks && !_toPit && (ly > (Storeys.Top + 7) * 8 || Math.Abs(lx - storey.Up.X * 8 - 8) > 12))
        {
            // (blocks go up and down: the way as it is now, and where there is none to the orb that opens it)
            (int, int)[] stairs = [(storey.Up.X + 1, Storeys.Top + 5)];
            Robot.Keys = WalkTo(floor, stairs, lx, ly) is not 0 and var keys ? keys : Guides.ToOrb(floor, stairs, places => WalkTo(floor, places, lx, ly)) ?? 0;
            return;
        }
        Robot.Keys = Paths.OnIce(Next(floor, lx, ly));
    }

    private int WalkTo(Floor floor, IReadOnlyList<(int X, int Y)> places, int lx, int ly)
    {
        _way = Paths.To(floor, places);
        for (int k = 0; k < 9; k++)   // (a step beside it counts, the other side of a row of blocks does not)
        {
            int x = (lx + 4) / 8 + k % 3 - 1, y = (ly + 4) / 8 + k / 3 - 1;
            if (x is >= 0 and < 64 && y is >= 0 and < 64 && _way[y * 64 + x] >= 0)
            {
                return Next(floor, lx, ly);
            }
        }
        return 0;
    }

    private void Aim(Floor floor, int lx, int ly)
    {
        _aim = floor;
        _awayFor = _hold = 0;
        _since = Tower.Frame;
        int every = Lab.Number("FALLS", 0);
        _toPit = every > 0 && floor.Number > 1 && floor.Number % every == 0 && !_fell.Contains(floor.Number);
        if (_toPit)
        {
            var edges = new List<(int, int)>();
            for (int i = 0; i < 4096; i++)
            {
                if (floor.StandTile(i & 63, i >> 6) && PitBeside(floor.Storey, i & 63, i >> 6) != 0)
                {
                    edges.Add((i & 63, i >> 6));
                }
            }
            _way = Paths.To(floor, edges);
            _toPit = Near(_way, lx, ly) >= 0;
        }
        if (!_toPit)
        {
            _way = Paths.To(floor, [(floor.Storey.Up.X + 1, Storeys.Top + 5)]);
        }
    }

    // a pit pulls him in: straight away from it for a moment
    private void FromTheEdge(Storey storey, int lx, int ly)
    {
        int ax = 0, ay = 0;
        for (int j = (ly - 4) / 8; j <= (ly + 19) / 8; j++)
        {
            for (int i = (lx - 4) / 8; i <= (lx + 19) / 8; i++)
            {
                if (storey.At(i, j) is Storey.Pit or Storey.Air || storey.Rim.Contains(j * 64 + i) || storey.Foot.Contains(j * 64 + i))
                {
                    ax += Math.Sign(lx + 8 - (i * 8 + 4));
                    ay += Math.Sign(ly + 8 - (j * 8 + 4));
                }
            }
        }
        _away = (ax > 0 ? Right : ax < 0 ? Left : 0) | (ay > 0 ? Down : ay < 0 ? Up : 0);
        _awayFor = _away != 0 ? 6 : 0;
    }

    private int Next(Floor floor, int lx, int ly)
    {
        var storey = floor.Storey;
        int x = (lx + 4) / 8, y = (ly + 4) / 8, ox = lx - x * 8, oy = ly - y * 8, far = At(x, y), goal = (storey.Up.X + 1) * 8;
        if (!_toPit && Math.Abs(lx - goal) <= 2 && ly <= (Storeys.Top + 5) * 8 + 10)
        {
            return Up | (lx < goal - 1 ? Right : lx > goal + 1 ? Left : 0);
        }
        if (!_toPit && far == 0)
        {
            return lx < goal ? Right : lx > goal ? Left : Up;
        }
        if (_toPit && far == 0)
        {
            _fell.Add(floor.Number);
            return _hold = PitBeside(storey, x, y);
        }
        if (_toPit && _hold != 0)
        {
            if (Tower.Frame - _since > 1500)
            {
                (_hold, _way, _aim) = (0, null, null);
            }
            return _hold;
        }
        if (far < 0)
        {
            // off the known places: to the nearest one
            for (int k = 0; k < 25 && far < 0; k++)
            {
                int nx = x + k % 5 - 2, ny = y + k / 5 - 2;
                if (At(nx, ny) >= 0)
                {
                    far = At(nx, ny);
                    (x, y) = (nx, ny);
                }
            }
            return (lx < x * 8 ? Right : lx > x * 8 ? Left : 0) | (ly < y * 8 ? Down : ly > y * 8 ? Up : 0);
        }
        foreach (var (p, q, key) in new[] { (x, y - 1, Up), (x, y + 1, Down), (x - 1, y, Left), (x + 1, y, Right) }.OrderBy(k => At(k.Item1, k.Item2)))   // (the best one, not along an edge)
        {
            if (At(p, q) is >= 0 and var next && next < far)
            {
                int loose = Paths.IsEdge(storey, x, y) || Paths.IsEdge(storey, p, q) ? 0 : 2;
                return p != x ? oy > loose ? Up : oy < -loose ? Down : key : ox > loose ? Left : ox < -loose ? Right : key;
            }
        }
        return 0;
        int At(int p, int q) => p is < 0 or > 62 || q is < 0 or > 62 ? -1 : _way[q * 64 + p];
    }

    private static int Near(int[] way, int lx, int ly)
    {
        int cx = (lx + 4) / 8, cy = (ly + 4) / 8, best = -1;
        for (int k = 0; k < 49; k++)
        {
            int x = cx + k % 7 - 3, y = cy + k / 7 - 3;
            if (x is >= 0 and < 64 && y is >= 0 and < 64 && way[y * 64 + x] is >= 0 and var far && (best < 0 || far < best))
            {
                best = far;
            }
        }
        return best;
    }

    private static int PitBeside(Storey storey, int x, int y)
    {
        return IsPit(x + 2, y) ? Right : IsPit(x - 3, y) ? Left : IsPit(x, y + 2) ? Down : IsPit(x, y - 3) ? Up : 0;
        bool IsPit(int i, int j)
        {
            for (int k = 0; k < 9; k++)
            {
                if (storey.At(i + k % 3, j + k / 3) is not (Storey.Pit or Storey.Air))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
