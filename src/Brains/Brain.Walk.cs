using Triforge.Api;

namespace HyruleBelow;

// How he gets about: along the field of steps (Ways), some tiles ahead and not from tile to tile, slantwise first and then straight
// as thumbs do it; slowly and exactly at an edge, on a belt, on ice.
internal sealed partial class Brain
{
    private int _stuckFor;          // pressed on and did not move: exact steps for a while
    private int _wobX, _wobY;       // nobody hits the middle of a tile
    private int _held, _heldFor;    // the way he goes now, and for how long

    /// Keys for the next step to the nearest of _goals; 0: he is there, or there is no way (_noWay).
    private int Go(Floor floor, bool exact = false)
    {
        Look(floor);
        var way = Ways.To(floor, _goals, _blocks, Sight.Zones);
        int state = Ways.State(floor), x = _tx, y = _ty;
        if (OntoStar(floor, way, state, x, y) is { } onto)
        {
            return onto;
        }
        int far = way.At(state, x, y);
        if (far == Trail.Never)
        {
            return Nearby(floor, way, state);
        }
        _far = far;
        int by = way.By[state * Trail.All + y * 64 + x];
        if (far > 0 && by == Trail.Orb)
        {
            return StrikeOrb(floor, x, y);
        }
        if (far > 0 && by >= Trail.Bell)
        {
            return RingBell(floor, by - Trail.Bell);
        }
        if (far == 0)
        {
            return exact ? Toward(x * 8 - _x, y * 8 - _y - 8, 1) : 0;
        }
        bool careful = _stuckFor > 0 || Ways.IsEdge(floor, x, y) || floor.Storey.Stars.Count > 0 || floor.Storey.Kind[y * 64 + x] is Storey.Belt or Storey.Frozen;
        if (_hereFor > 12)
        {
            _stuckFor = 24;
        }
        _stuckFor = Math.Max(0, _stuckFor - 1);
        if (floor.Storey.Restless && Hurries(floor, way, state, x, y) is { } hurries)
        {
            return hurries;
        }
        // the next steps of the way
        int fromX = x, fromY = y, bestX = x, bestY = y;
        for (int i = 0; i < 14; i++)
        {
            if (!Next(way, floor, state, fromX, fromY, out int nx, out int ny))
            {
                break;
            }
            if (i == 0)
            {
                (bestX, bestY) = (nx, ny);
                careful |= Ways.IsEdge(floor, nx, ny);
            }
            if (careful)
            {
                break;
            }
            if (Ways.IsEdge(floor, nx, ny) || way.By[state * Trail.All + ny * 64 + nx] != Trail.OnFoot)
            {
                if (Clear(floor, state, x, y, nx, ny))
                {
                    (bestX, bestY) = (nx, ny);
                }
                break;
            }
            if (Clear(floor, state, x, y, nx, ny))
            {
                (bestX, bestY) = (nx, ny);
            }
            (fromX, fromY) = (nx, ny);
        }
        if (careful)
        {
            return Exact(floor, x, y, bestX, bestY);
        }
        int dx = bestX * 8 - _x, dy = bestY * 8 - _y - 8;
        if (Math.Abs(dx) + Math.Abs(dy) > 40)
        {
            dx += _wobX;
            dy += _wobY;
        }
        int keys = Toward(dx, dy, 3);
        // who walks goes on in his way for a few frames: no trembling between two ways
        if (keys != _held && _heldFor < 5 && _held != 0 && floor.Stand(_x + WayX(_held) * 8, _y + 8 + WayY(_held) * 8) && _still == 0)
        {
            keys = _held;
        }
        if (keys != _held)
        {
            (_held, _heldFor) = (keys, 0);
            if (_dice.Next(4) == 0)
            {
                (_wobX, _wobY) = (_dice.Next(-5, 6), _dice.Next(-5, 6));
            }
        }
        _heldFor++;
        return keys;
    }

    // The floor that cannot make up its mind: onto squares only if they hold until he is over them, and off them in time.
    private int? Hurries(Floor floor, Trail way, int state, int x, int y)
    {
        var star = Tower.Part<Star>();
        int here = star.HoldsFor(x, y), fromX = x, fromY = y, steps = 0;
        bool over = false;
        for (int i = 0; i < 48 && Next(way, floor, state, fromX, fromY, out int nx, out int ny); i++)
        {
            (fromX, fromY) = (nx, ny);
            steps++;
            int holds = star.HoldsFor(nx, ny);
            if (holds == 999)
            {
                if (over || i == 0)
                {
                    return null;   // firm, or over in time
                }
                continue;
            }
            over = true;
            if (holds < steps * 6 + 14)
            {
                if (here == 999)
                {
                    Now = Doing.Waits;
                    return i > 1 ? null : 0;   // (up to the last firm tile he may go)
                }
                return Save(floor, star, x, y);
            }
        }
        return null;
    }

    // to the nearest place that stays
    private int? Save(Floor floor, Star star, int x, int y)
    {
        int least = int.MaxValue, dx = 0, dy = 0;
        for (int j = -7; j <= 7; j++)
        {
            for (int i = -7; i <= 7; i++)
            {
                int far = i * i + j * j;
                if (far < least && floor.StandTile(x + i, y + j) && star.HoldsFor(x + i, y + j) == 999)
                {
                    (least, dx, dy) = (far, i, j);
                }
            }
        }
        return least == int.MaxValue ? null : Toward(dx * 8, dy * 8, 1);
    }

    // His tile belongs to a star already, and the star has not felt him yet (the last pixels): wholly onto it, or off again, never to and fro.
    private int? OntoStar(Floor floor, Trail way, int state, int x, int y)
    {
        var s = floor.Storey;
        if (s.Stars.Count == 0 || Ways.States(floor) != 2 || Tower.Part<Star>().IsOn || !s.OnStar(x, y))
        {
            return null;
        }
        int on = way.At(1 - state, x, y), off = Trail.Never, ox = 0, oy = 0;
        for (int k = 0; k < 4; k++)
        {
            int i = x + (k == 2 ? -1 : k == 3 ? 1 : 0), j = y + (k == 0 ? -1 : k == 1 ? 1 : 0);
            if (!s.OnStar(i, j) && way.At(state, i, j) is var far && far != Trail.Never && (off == Trail.Never || far < off))
            {
                (off, ox, oy) = (far, i, j);
            }
        }
        if (on == Trail.Never && off == Trail.Never)
        {
            return null;
        }
        if (off == Trail.Never || on != Trail.Never && on <= off)
        {
            _far = on;
            foreach (var (sx, sy) in s.Stars)
            {
                if (Math.Abs(x - sx) <= 1 && Math.Abs(y - sy) <= 1)
                {
                    return Toward(sx * 8 - _x, sy * 8 - _y - 8, 1);
                }
            }
        }
        _far = off;
        return Exact(floor, x, y, ox, oy);
    }

    // somebody stands there, or something nobody has told him of: he has run against it, and goes round it for a while
    private readonly List<int> _blocks = new();
    private int _bump = -1, _bumpFor;

    private void Look(Floor floor)
    {
        if (_bumpFor > 0 && --_bumpFor == 0)
        {
            _bump = -1;
        }
        if (_hereFor > 34 && _bumpFor < 300)
        {
            int dx = WayX(_pressed), dy = dx != 0 ? 0 : WayY(_pressed);
            if (floor.StandTile(_tx + dx, _ty + dy))
            {
                (_bump, _bumpFor) = ((_ty + 2 * dy) * 64 + _tx + 2 * dx, 400);
                _stuckFor = 0;
                _hereFor = 0;
            }
        }
        _blocks.Clear();
        _blocks.AddRange(Sight.Blocks);
        if (_bump >= 0)
        {
            _blocks.Add(_bump);
        }
    }

    private bool IsInTheWay(int x, int y)
    {
        foreach (int block in _blocks)
        {
            if (Math.Abs(block % 64 - x) < 2 && Math.Abs(block / 64 - y) < 2)
            {
                return true;
            }
        }
        return false;
    }

    private static int Toward(int dx, int dy, int loose) => (dx > loose ? Right : dx < -loose ? Left : 0) | (dy > loose ? Down : dy < -loose ? Up : 0);

    // off the floor's own places (pushed against something): to the nearest one from which a way leads on
    private int Nearby(Floor floor, Trail way, int state)
    {
        int least = int.MaxValue, px = 0, py = 0, reach = floor.Storey.Orbs.Count > 0 ? 1 : 3;
        for (int j = -reach; j <= reach; j++)
        {
            for (int i = -reach; i <= reach; i++)
            {
                if (way.At(state, _tx + i, _ty + j) != Trail.Never)
                {
                    int dx = (_tx + i) * 8 - _x, dy = (_ty + j) * 8 - _y - 8, far = dx * dx + dy * dy;
                    if (far < least)
                    {
                        (least, px, py) = (far, dx, dy);
                    }
                }
            }
        }
        if (least == int.MaxValue)
        {
            _noWay = true;
            return NoWay(floor);
        }
        return Toward(px, py, 0);
    }

    // the neighbour from which it is less far
    private static bool Next(Trail way, Floor floor, int state, int x, int y, out int nx, out int ny)
    {
        int far = way.At(state, x, y);
        (nx, ny) = (x, y);
        if (far <= 0 || way.By[state * Trail.All + y * 64 + x] != Trail.OnFoot)
        {
            return false;
        }
        bool stars = Ways.States(floor) == 2 && floor.Storey.Stars.Count > 0, on = stars && floor.Storey.OnStar(x, y);
        int least = int.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            int i = x + (k == 2 ? -1 : k == 3 ? 1 : 0), j = y + (k == 0 ? -1 : k == 1 ? 1 : 0);
            int then = stars && !on && floor.Storey.OnStar(i, j) ? 1 - state : state;
            int next = way.At(then, i, j);
            if (next < Trail.Never && next + Ways.Cost(floor, then, i, j) + Ways.More(i, j, Sight.Zones) is var all && all < least)
            {
                (least, nx, ny) = (all, i, j);
            }
        }
        return nx != x || ny != y;
    }

    // can he go slantwise and then straight to there, over firm ground all the way?
    private bool Clear(Floor floor, int state, int x, int y, int toX, int toY)
    {
        while (x != toX || y != toY)
        {
            int dx = Math.Sign(toX - x), dy = Math.Sign(toY - y);
            if (dx != 0 && dy != 0 && (Ways.Cost(floor, state, x + dx, y) is 0 or > 9 || Ways.Cost(floor, state, x, y + dy) is 0 or > 9))
            {
                return false;
            }
            x += dx;
            y += dy;
            if (Ways.Cost(floor, state, x, y) is 0 or > 9 && (x != toX || y != toY) || IsInTheWay(x, y))
            {
                return false;
            }
        }
        return true;
    }

    // one tile, first onto its line
    private int Exact(Floor floor, int x, int y, int nx, int ny)
    {
        int ox = _x - x * 8, oy = _y + 8 - y * 8, loose = Ways.IsEdge(floor, x, y) || Ways.IsEdge(floor, nx, ny) ? 0 : 2;
        int key = nx > x ? Right : nx < x ? Left : ny > y ? Down : ny < y ? Up : 0;
        if (key == 0)
        {
            return 0;
        }
        key = nx != x ? oy > loose ? Up : oy < -loose ? Down : key : ox > loose ? Left : ox < -loose ? Right : key;
        _held = 0;
        return floor.Storey.Kind[y * 64 + x] == Storey.Frozen ? OnIce(key) : key;
    }

    /// On ice he goes on sliding: what to press so that he comes to run the way he wants to (across that way he brakes).
    private static int OnIce(int keys)
    {
        var m = Game.Memory;
        if (m.link_flag_moving == 0)
        {
            return keys;
        }
        if ((keys & (Up | Down)) == 0 && m.swimcoll_var7[0] > 0x50)
        {
            keys |= m.swimcoll_var11[0] == 1 ? Up : Down;
        }
        if ((keys & (Left | Right)) == 0 && m.swimcoll_var7[1] > 0x50)
        {
            keys |= m.swimcoll_var11[1] == 1 ? Left : Right;
        }
        return keys;
    }

    private int Stairs(Floor floor)
    {
        if (floor.Number == 0)
        {
            // (the castle's door: up the path, and straight in)
            if (Math.Abs(_x - Yard.Door.X) < 5 && _y < Yard.Door.Y + 30)
            {
                return Up | (_x < Yard.Door.X - 1 ? Right : _x > Yard.Door.X + 1 ? Left : 0);
            }
            _goals.Clear();
            _goals.Add((Yard.Door.Y + 24 >> 3) * 64 + (Yard.Door.X >> 3));
            return Go(floor);
        }
        if (floor.Storey.Puzzle != Puzzle.None && _y > 140)
        {
            return Around(floor, floor.Storey.Up.X * 8 + 16, 146, null);
        }
        int goal = (floor.Storey.Up.X + 1) * 8;
        if (Math.Abs(_x - goal) <= 2 && _y + 8 <= (Storeys.Top + 5) * 8 + 10)
        {
            return Up | (_x < goal - 1 ? Right : _x > goal + 1 ? Left : 0);
        }
        _goals.Clear();
        _goals.Add((Storeys.Top + 5) * 64 + floor.Storey.Up.X + 1);
        int keys = Go(floor);
        if (_far == 0 && keys == 0 && !_noWay)
        {
            return _x < goal ? Right : _x > goal ? Left : Up;
        }
        return Step(floor, keys, Nearest(floor, 56, out _));
    }

    // somebody with time walks to where there is something to see: an edge with air behind it, once on a floor
    private int _view = -1, _viewFor;

    // the top: to the flag first, then from one side to the other, as long as they let him
    private int Roof(Floor floor)
    {
        if (_view == -1 && _wonders == 0)
        {
            _wonders = 1;
            (_view, _viewFor) = ((GuestTower.PoleY + 24 + Seat * 8 >> 3) * 64 + (GuestTower.PoleX - 12 + Seat * 8 >> 3), 50);
        }
        else if (_view == -2)
        {
            _view = -1;
        }
        _progress = 0;
        return View(floor, true) ?? 0;
    }

    private int? View(Floor floor, bool always = false)
    {
        if (_view == -2 || Temper.Looks < 50 && !always)
        {
            return null;
        }
        if (_view == -1)
        {
            _view = -2;
            if (always || _dice.Next(100) < (Kind == TemperKind.Tourist ? 85 : 40))
            {
                // one of a few places taken by chance: three tiles from open air, and firm
                for (int n = 0; n < 60 && _view < 0; n++)
                {
                    int x = 2 + _dice.Next(58), y = 2 + _dice.Next(58);
                    if (floor.Number == 0)
                    {
                        (x, y) = (22 + x / 4, 22 + y / 2);   // (the lawn: from the way he takes anyhow)
                    }
                    bool air = floor.Storey.At(x + 5, y) == Storey.Air || floor.Storey.At(x - 4, y) == Storey.Air || floor.Storey.At(x, y + 5) is Storey.Air or Storey.Pit || floor.Storey.At(x, y - 4) is Storey.Air or Storey.Pit;
                    if (air && Ways.Cost(floor, Ways.State(floor), x, y) == 1)
                    {
                        _view = y * 64 + x;
                        _viewFor = 60 + _dice.Next(Temper.Looks * 2);
                    }
                }
            }
            if (_view < 0)
            {
                return null;
            }
        }
        _goals.Clear();
        _goals.Add(_view);
        int keys = Go(floor);
        if (_noWay || _progress > 700)
        {
            _noWay = false;
            _view = -2;
            return null;
        }
        if (keys == 0)
        {
            int x = _view % 64, y = _view / 64;
            _pause = _viewFor;
            _gaze = floor.Storey.At(x + 5, y) == Storey.Air ? 3 : floor.Storey.At(x - 4, y) == Storey.Air ? 2 : floor.Storey.At(x, y + 5) is Storey.Air or Storey.Pit ? 4 : 1;
            _view = -2;
            return 0;
        }
        return Step(floor, keys, Nearest(floor, 56, out _));
    }
}
