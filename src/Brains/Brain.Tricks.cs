using Triforge.Api;

namespace HyruleBelow;

// The floors' tricks: stones that fall, clouds, the star's squares, the wind, the coloured blocks, belts and ice; and their riddles.
internal sealed partial class Brain
{
    private bool _backwards;        // the stones' answer from its other end
    private int _struckAt = -999;
    private int _bell = -1, _bellFor;

    private void BeginTricks()
    {
        _backwards = false;
        _struckAt = -999;
        _bell = -1;
        _bellFor = 0;
        _thinks = -1;
        _given = 0;
        _held2 = 0;
        _lost = 0;
    }

    private int Trick_(Floor floor)
    {
        if (floor.Storey.Puzzle != Puzzle.None)
        {
            var riddle = Tower.Part<Riddles>().Now;
            return riddle == null || riddle.Won > 0 || riddle.IsThrown ? 0 : riddle.Play((x, y, not) => Around(floor, x, y, not));
        }
        return floor.Storey.Trick switch
        {
            Trick.Crumble => Stones(floor),
            Trick.Star => Lights(floor),
            Trick.Cloud => Islands(floor),
            Trick.Edge => Ball(floor),
            _ => 0,
        };
    }

    // there is no way to where he wants to go: what the floor's trick has to do with it
    private int NoWay(Floor floor)
    {
        switch (floor.Storey.Trick)
        {
            case Trick.Crumble:
                // the stones that would lead there are gone for now: not on one of those that still hang
                if (floor.Storey.IsFirm(_tx, _ty))
                {
                    _noWay = false;
                    Now = Doing.Waits;
                    return 0;
                }
                int best = NearestSafe(floor, _x + 8, _y + 16);
                _noWay = false;
                return Toward(best % 64 * 8 - _x, best / 64 * 8 - _y - 8, 1);
            case Trick.Star:
                _noWay = !Tower.Part<Star>().IsStill ? false : _noWay;
                return 0;
            default:
                return 0;
        }
    }

    // every stone once, in the order of the answer
    private int Stones(Floor floor)
    {
        var answer = floor.Storey.Answer;
        var stones = Tower.Part<Crumble>();
        int n = answer.Count;
        bool fresh = stones.Walked == 0 && stones.Standing == null;
        if (fresh)
        {
            _backwards = _x < 248 == floor.Storey.Up.X < 32;   // (he is on the other side already: the same way from its end)
        }
        _goals.Clear();
        (int X, int Y) At(int k) => Crumble.Place(answer[_backwards ? n - 1 - k : k]);
        void To((int X, int Y) place) => _goals.Add((place.Y / 8 + 1) * 64 + place.X / 8 + 1);
        if (fresh)
        {
            To(At(0));
            return Go(floor, true);
        }
        for (int k = 0; k + 1 < n; k++)
        {
            if (stones.Standing == At(k))
            {
                To(At(k + 1));
                return Go(floor, true);
            }
        }
        // from the last one to the bank; or he waits there until they are all back
        var bank = _backwards ? floor.Storey.Down : floor.Storey.Up;
        _goals.Add((bank.Y + 7) * 64 + bank.X + 1);
        return Go(floor);
    }

    // to the nearest light that is still there
    private int Lights(Floor floor)
    {
        var star = Tower.Part<Star>();
        _goals.Clear();
        for (int k = 0; k < floor.Storey.StarLights.Count; k++)
        {
            if (star.IsThere(k))
            {
                _goals.Add(floor.Storey.StarLights[k].Y * 64 + floor.Storey.StarLights[k].X);
            }
        }
        return star.IsStill ? Walk(floor, true) : 0;
    }

    private int StrikeOrb(Floor floor, int x, int y)
    {
        foreach (var (ox, oy) in floor.Storey.Orbs)
        {
            if (Math.Abs(ox - x) > 2 || Math.Abs(oy - y) > 2)
            {
                continue;
            }
            int dx = x * 8 - _x, dy = y * 8 - _y - 8;
            if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
            {
                return Toward(dx, dy, 2);
            }
            var (face, key) = oy - y == 2 ? (Facing.Down, Down) : oy - y == -2 ? (Facing.Up, Up) : ox > x ? (Facing.Right, Right) : (Facing.Left, Left);
            return Beat(Tower.Part<Blocks>().IsStill, face, key);
        }
        return 0;
    }

    // turns to it and strikes, when it is time
    private int Beat(bool ready, Facing face, int key)
    {
        if (_facing != face)
        {
            return key;
        }
        if (!ready || _rest > 0)
        {
            _rest = Math.Max(0, _rest - 1);
            return 0;
        }
        _rest = 26;
        _swing = 7;
        _struckAt = Tower.Frame;
        return Sword;
    }

    // ---- clouds

    private static int Way_(float dx, float dy, float loose) => (dx > loose ? Right : dx < -loose ? Left : 0) | (dy > loose ? Down : dy < -loose ? Up : 0);

    // he stands on a cloud: in its middle until it has brought him, then off it. Null: he does not
    private int? Ride(Floor floor)
    {
        if (floor.Storey.Trick != Trick.Cloud || floor.Storey.Skyways.Count == 0)
        {
            return null;
        }
        var ferry = Tower.Part<Ferry>();
        if (ferry.Under is not { } under || under.Brought && floor.Stand(_x, _y + 8))
        {
            foreach (var way in floor.Storey.Skyways)
            {
                // on the bridge: on to the side where he has not been
                if (way.Stands && ferry.IsOpen(way) && !floor.StandTile(_tx, _ty) && _ty > Storeys.Top + 4)
                {
                    var to = _bell >= 0 && floor.Storey.Bells[_bell].End == 1 ? way.From : way.To;
                    return Way_(to.X * 8 - _x, to.Y * 8 - _y - 8, 2);
                }
            }
            return null;
        }
        _bell = -1;
        if (under.Brought)
        {
            return Way_(-under.Dock.Out.X, -under.Dock.Out.Y, .5f);
        }
        bool storms = false;
        foreach (var way in floor.Storey.Skyways)
        {
            storms |= way.Storms.Count > 0;
        }
        return Way_(under.X - _x - 8, under.Y - _y - 16, 4) | (storms && Tower.Frame % 24 < 3 ? Sword : 0);
    }

    // he stands where a bell leads on: strike it, go to the landing, step onto what comes
    private int RingBell(Floor floor, int k)
    {
        var ring = floor.Storey.Bells[k];
        var line = floor.Storey.Skyways[ring.Way];
        _bell = k;
        _bellFor = 400;
        if (Board(floor) is { } keys)
        {
            return keys;
        }
        for (int i = 0; i < 4; i++)
        {
            var (x, y) = Ways.BesideBell(ring, i);
            if (Math.Abs(_x - x * 8) < 6 && Math.Abs(_y + 8 - y * 8) < 6)
            {
                return i switch { 0 => Beat(true, Facing.Up, Up), 1 => Beat(true, Facing.Right, Right), 2 => Beat(true, Facing.Left, Left), _ => Beat(true, Facing.Down, Down) };
            }
        }
        return 0;
    }

    // a cloud has been called: to the landing, and onto it as soon as it lies there. Null: none comes
    private int? Board(Floor floor)
    {
        if (--_bellFor < 0)
        {
            _bell = -1;
            return null;
        }
        var ring = floor.Storey.Bells[_bell];
        var line = floor.Storey.Skyways[ring.Way];
        var dock = ring.End == 0 ? line.From : line.To;
        var ferry = Tower.Part<Ferry>();
        bool there = line.Stands ? ferry.IsOpen(line) : ferry.IsAt((dock.X, dock.Y));
        if (!line.Stands && (Tower.Frame - _struckAt > 400 || !there && !ferry.IsComing((dock.X, dock.Y))))
        {
            return null;
        }
        float fx = _x - dock.X * 8, fy = _y + 8 - dock.Y * 8, out_ = fx * dock.Out.X + fy * dock.Out.Y, off = MathF.Abs(fx * dock.Out.Y) + MathF.Abs(fy * dock.Out.X);
        if (out_ > -4 && off < 8)
        {
            return there ? Way_(dock.Out.X, dock.Out.Y, .5f) : 0;
        }
        _goals.Clear();
        _goals.Add(dock.Y * 64 + dock.X);
        return Go(floor, true);
    }

    private int Islands(Floor floor)
    {
        int got = floor.Record.Notes.GetValueOrDefault("cloud.lights");
        _goals.Clear();
        for (int k = 0; k < floor.Storey.Lights.Count; k++)
        {
            if ((got >> k & 1) == 0)
            {
                _goals.Add(floor.Storey.Lights[k].Y * 64 + floor.Storey.Lights[k].X);
            }
        }
        return Go(floor, true);
    }

    // ---- the wind

    // which gust comes next, and from which side he has to strike the weathercock for it
    private int Ball(Floor floor)
    {
        var wind = Tower.Part<Wind>();
        var s = floor.Storey;
        if (wind.BallCell is not { } ball)
        {
            // (he must not stand in the ball's way: a few steps aside, as anybody would)
            var (called, age) = wind.Called;
            return age is > 4 and < 34 ? called.X != 0 ? Down : Right : 0;
        }
        if (ball != _ballAt)
        {
            (_ballAt, _gust) = (ball, NextGust(s, wind, ball));
        }
        if (_gust == default)
        {
            return 0;
        }
        int x = s.Cock.X - 2 * _gust.X, y = s.Cock.Y - 2 * _gust.Y;
        if (Math.Abs(_x - x * 8) > 4 || Math.Abs(_y + 8 - y * 8) > 4)
        {
            _goals.Clear();
            _goals.Add(y * 64 + x);
            return Go(floor, true);
        }
        return Beat(true, _gust.X > 0 ? Facing.Right : _gust.X < 0 ? Facing.Left : _gust.Y > 0 ? Facing.Down : Facing.Up, KeysOf(_gust.X, _gust.Y));
    }

    private (int X, int Y) _ballAt = (-1, -1), _gust;

    private static (int X, int Y) NextGust(Storey s, Wind wind, (int X, int Y) ball)
    {
        for (int k = 0; k < s.Plates.Count; k++)
        {
            if (!wind.IsDone(k) && TrickPlan.NextWind(s, ball, s.Plates[k]) is { } way)
            {
                return way;
            }
        }
        // from here it never comes there: over an edge with it
        foreach (var at in TrickPlan.Rolls(s, ball).OrderBy(p => p.Value.Step).Select(p => p.Key))
        {
            foreach (var over in s.Winds)
            {
                if (!s.Roll(at, over).Rests)
                {
                    return at == ball ? over : TrickPlan.NextWind(s, ball, at) ?? default;
                }
            }
        }
        return default;
    }

    // before a gust, and while it blows: to a calm place, or to one with floor enough behind him. Null: on with whatever it was
    private int? Gust(Floor floor)
    {
        if (floor.Storey.Winds.Count == 0 || floor.Storey.IsRiddle || Temper.Care == 0)
        {
            return null;
        }
        var wind = Tower.Part<Wind>();
        if (wind.Until > 80)
        {
            return null;
        }
        if (IsSafe(floor, wind, _tx, _ty))
        {
            return wind.Until < 30 && wind.IsCalm(_x + 8, _y + 16) && floor.Storey.IsOutside(_x + 8 >> 3, _y + 16 >> 3) ? 0 : null;
        }
        _goals.Clear();
        for (int t = 0; t < 4096; t++)
        {
            if (floor.StandTile(t & 63, t >> 6) && !Ways.IsEdge(floor, t & 63, t >> 6) && IsSafe(floor, wind, t & 63, t >> 6))
            {
                _goals.Add(t);
            }
        }
        int keys = Go(floor);
        _noWay = false;
        return keys;
    }

    private static bool IsSafe(Floor floor, Wind wind, int x, int y)
    {
        if (wind.IsCalm(x * 8 + 8, y * 8 + 8))
        {
            return true;
        }
        var way = wind.Direction;
        for (int d = 1; d <= 7; d++)
        {
            if (floor.Storey.At(x + (way.X > 0 ? 1 : 0) + way.X * d, y + (way.Y > 0 ? 1 : 0) + way.Y * d) is Storey.Air or Storey.Pit)
            {
                return false;
            }
        }
        return true;
    }

    // ---- round what a riddle has put in the way (the middle of his feet, room pixels)

    private int Around(Floor floor, float tx, float ty, Func<int, int, bool> not)
    {
        int cx = _x + 8, cy = _y + 16;
        if (Math.Abs(cx - tx) < 9 && Math.Abs(cy - ty) < 9)
        {
            return Way_(tx - cx, ty - cy, 2);
        }
        const int n = 64;
        int gx = ((int)tx - 4) / 8, gy = ((int)ty - 4) / 8, best = -1, least = int.MaxValue;
        bool Free(int i, int j) => floor.StandTile(i, j) && !IsTaken(i, j) && (not == null || !not(i * 8 + 8, j * 8 + 8));
        Array.Fill(s_round, -1);
        for (int k = 0; k < n * n; k++)
        {
            int d = Math.Abs(k % n - gx) + Math.Abs(k / n - gy);
            if (d < least && Free(k % n, k / n))
            {
                (best, least) = (k, d);
            }
        }
        if (best < 0)
        {
            return 0;
        }
        int head = 0, tail = 0;
        s_round[best] = 0;
        s_open[tail++] = best;
        while (head < tail)
        {
            int t = s_open[head++];
            for (int k = 0; k < 4; k++)
            {
                int u = t + (k == 0 ? -1 : k == 1 ? 1 : k == 2 ? -n : n);
                if ((uint)u < n * n && s_round[u] < 0 && Free(u % n, u / n))
                {
                    s_round[u] = s_round[t] + 1;
                    s_open[tail++] = u;
                }
            }
        }
        int at = _ty * n + _tx;
        if (s_round[at] == 0)
        {
            return Way_(tx - cx, ty - cy, 2);
        }
        if (s_round[at] < 0)
        {
            int near = at;
            least = int.MaxValue;
            for (int k = 0; k < n * n; k++)
            {
                int d = Math.Abs(k % n - _tx) + Math.Abs(k / n - _ty);
                if (s_round[k] >= 0 && d < least)
                {
                    (near, least) = (k, d);
                }
            }
            return Way_(near % n * 8 - _x, near / n * 8 - _y - 8, 1);
        }
        int step = at;
        for (int k = 0; k < 4; k++)
        {
            int u = at + (k == 0 ? -n : k == 1 ? n : k == 2 ? -1 : 1);
            if ((uint)u < n * n && s_round[u] >= 0 && s_round[u] < s_round[step])
            {
                step = u;
            }
        }
        int dx = step % n - _tx, dy = step / n - _ty, ox = _x - _tx * 8, oy = _y + 8 - _ty * 8;
        return dx != 0 ? Math.Abs(oy) > 2 ? Way_(0, -oy, 2) : Way_(dx * 8, 0, 1) : Math.Abs(ox) > 2 ? Way_(-ox, 0, 2) : Way_(0, dy * 8, 1);
    }

    private static readonly int[] s_round = new int[4096], s_open = new int[4096];

    // what a riddle has put there
    private static bool IsTaken(int i, int j)
    {
        for (int k = 0; k < 4; k++)
        {
            if (Game.Memory.Get_dung_bg2_attr_table((j + k / 2) * 64 + i + k % 2) == (byte)TileBehavior.Solid)
            {
                return true;
            }
        }
        return false;
    }
}
