using Triforge.Api;

namespace HyruleBelow;

// What opens the stairs, and what else there is to do: hearts that lie about, chests, pots.
internal sealed partial class Brain
{
    private int _plate, _plateFor;
    private int _thinks;            // he looks at a riddle first
    private int _held2;             // a pot is over his head for so long

    // how much of the goal is done (for the patience)
    private static int Done(Floor floor)
    {
        var goals = Tower.Part<Goals>();
        if (goals.SetupOf(floor) is not { } set)
        {
            return 0;
        }
        int n = goals.KeyPlace != null ? 1 : 0;
        for (int i = 0; i < set.Lamps.Count; i++)
        {
            n += goals.IsLit(i) ? 1 : 0;
        }
        return n + (goals.BlockPlace is { } at && set.Block != null ? (int)(at.X + at.Y) / 16 : 0);
    }

    private int? Goal_(Floor floor)
    {
        if (floor.Record.Open || !Tower.Part<Goals>().IsShut(floor))
        {
            return null;
        }
        if (floor.Plan.Goal == Goal.Trick)
        {
            return Thinks(floor) ?? Trick_(floor);
        }
        var goals = Tower.Part<Goals>();
        if (goals.SetupOf(floor) is not { } set)
        {
            return null;
        }
        if (set.Riddle && Thinks(floor) is { } stands)
        {
            return stands;
        }
        switch (floor.Plan.Goal)
        {
            case Goal.Lamps:
                if (set.Fire && goals.Flame == 0)
                {
                    return StrikeAt(floor, set.Lamps[0].X * 8 + 8, set.Lamps[0].Y * 8 + 8, true);
                }
                int next = -1, least = int.MaxValue;
                for (int k = 0; k < set.Lamps.Count; k++)
                {
                    int i = set.Order != null ? set.Order[k] : k;
                    if (goals.IsLit(i))
                    {
                        continue;
                    }
                    int far = Math.Abs(set.Lamps[i].X - _tx) + Math.Abs(set.Lamps[i].Y - _ty);
                    if (set.Order != null)
                    {
                        next = i;
                        break;
                    }
                    if (far < least)
                    {
                        (least, next) = (far, i);
                    }
                }
                return next < 0 ? 0 : StrikeAt(floor, set.Lamps[next].X * 8 + 8, set.Lamps[next].Y * 8 + 8, true);
            case Goal.Key:
                if (goals.KeyPlace is not { } key)
                {
                    return floor.Record.Notes.ContainsKey("goals.key") ? null : 0;
                }
                _goals.Clear();
                _goals.Add((key.Y + 3) / 8 * 64 + (key.X + 3) / 8);
                _goals.Add(key.Y / 8 * 64 + key.X / 8);
                return Walk(floor);
            case Goal.Switch when set.Block is { } from && goals.BlockPlace is { } at && Math.Abs(at.X - set.Target.X * 8) + Math.Abs(at.Y - set.Target.Y * 8) > 2:
            {
                int dx = Math.Sign(set.Target.X - from.X), dy = Math.Sign(set.Target.Y - from.Y), bx = (int)at.X - dx * 16, by = (int)at.Y - dy * 16;
                int off = dx != 0 ? Math.Abs(_y + 8 - by) : Math.Abs(_x - bx), back = dx != 0 ? (bx - _x) * dx : (by - _y - 8) * dy;
                if (off <= 3 && back is >= -6 and <= 40)
                {
                    return KeysOf(dx, dy);
                }
                _goals.Clear();
                _goals.Add(by / 8 * 64 + bx / 8);
                return Walk(floor, true);
            }
            case Goal.Switch when set.Plates.Count > 1 && set.Echo:
            {
                bool well = Onto(floor, set.Plates[_plate]);
                int keys = Walk(floor, well);
                _plateFor += _plate == 1 || keys == 0 && !_noWay ? 1 : 0;
                if (_plateFor > (_plate == 0 ? 100 : 900))
                {
                    (_plate, _plateFor) = (1 - _plate, 0);
                }
                return keys;
            }
            case Goal.Switch when set.Plates.Count > 0:
                return Walk(floor, Onto(floor, set.Plates[^1]));
            default:
                return null;
        }
    }

    // onto a plate: beside a hole not onto its middle but onto the side where it is firm. False: there is none, so do not step about on it
    private bool Onto(Floor floor, (int X, int Y) plate)
    {
        _goals.Clear();
        for (int near = 0; near <= 2 && _goals.Count == 0; near++)
        {
            for (int k = 0; k < 9; k++)
            {
                int dx = k % 3 - 1, dy = k / 3 - 1;
                if (Math.Abs(dx) + Math.Abs(dy) == near && floor.StandTile(plate.X + dx, plate.Y + dy) && !Ways.IsEdge(floor, plate.X + dx, plate.Y + dy))
                {
                    _goals.Add((plate.Y + dy) * 64 + plate.X + dx);
                }
            }
        }
        if (_goals.Count > 0)
        {
            return true;
        }
        _goals.Add(plate.Y * 64 + plate.X);
        return false;
    }

    // walks, and steps aside for what comes near
    private int Walk(Floor floor, bool exact = false)
    {
        int keys = Go(floor, exact);
        return Step(floor, keys, Nearest(floor, 56, out _));
    }

    // not everybody sees at once how it is done
    private int? Thinks(Floor floor)
    {
        if (_thinks < 0)
        {
            _thinks = _dice.Next(100) < Temper.Wits ? 30 : 160 + _dice.Next(200);
        }
        if (_thinks == 0 || Nearest(floor, 60, out _))
        {
            return null;
        }
        _thinks--;
        return _thinks % 60 == 30 ? _dice.Next(2) == 0 ? Left : Right : 0;
    }

    // ---- by the way

    private int? Errand(Floor floor)
    {
        if (Heart(floor) is { } heart)
        {
            Now = Doing.Heart;
            return heart;
        }
        if (_held2 > 0)
        {
            return Throw();
        }
        if (Wished(floor) is { } wish)
        {
            Now = Doing.House;
            return wish;
        }
        if (Chest(floor) is { } chest)
        {
            Now = Doing.Chest;
            return chest;
        }
        if (Pot(floor) is { } pot)
        {
            Now = Doing.Pot;
            return pot;
        }
        return null;
    }

    // a machine, a bench, the desk: he stands before it and looks at it; what comes of it is not his matter
    private int? Wished(Floor floor)
    {
        bool there = IsAtWish;
        IsAtWish = false;
        if (Wish < 0)
        {
            return null;
        }
        if (floor.Blue is not { } built || Wish >= built.Things.Count || Solids.Of(built.Things[Wish]) is not { } size || _progress > 1300)
        {
            Wish = -1;
            return null;
        }
        var (x, y) = Blueprint.TileOf(built.Things[Wish]);
        _goals.Clear();
        int tx = x + size.W / 2 - 1, ty = y + size.H;
        if ((there || _facing == Facing.Up) && Math.Abs(_x - tx * 8) < 7 && Math.Abs(_y + 8 - ty * 8) < 9)
        {
            IsAtWish = true;   // (near enough: a step to and fro would never end)
            return _facing == Facing.Up ? 0 : Up;
        }
        _goals.Add(ty * 64 + tx);
        int keys = Go(floor, true);
        if (_noWay)
        {
            (_noWay, Wish) = (false, -1);
            return null;
        }
        if (keys != 0 || _far != 0)
        {
            return Step(floor, keys, Nearest(floor, 56, out _));
        }
        IsAtWish = _facing == Facing.Up;
        return IsAtWish ? 0 : Up;
    }

    // something good lies there and is not far (the collector: wherever it lies)
    private int? Heart(Floor floor)
    {
        if (Temper.Courage < .2f && _hearts > 12)
        {
            return null;
        }
        float reach = Kind == TemperKind.Collector ? 260 : _hearts < 20 ? 160 : 60;
        int best = -1;
        for (int i = 0; i < Sight.FindCount; i++)
        {
            var (x, y, _, age) = Sight.Finds[i];
            float far = MathF.Abs(x - _x) + MathF.Abs(y - _y - 8);
            if (age > 12 && far < reach && floor.StandTile((int)x + 4 >> 3, (int)y + 4 >> 3))
            {
                (reach, best) = (far, i);
            }
        }
        if (best < 0)
        {
            return null;
        }
        _goals.Clear();
        _goals.Add(((int)Sight.Finds[best].Y + 4 >> 3) * 64 + ((int)Sight.Finds[best].X + 4 >> 3));
        int keys = Walk(floor, true);
        if (_noWay)
        {
            _noWay = false;
            return null;
        }
        return keys;
    }

    private static bool IsChestShut(Floor floor, int i)
    {
        int first = floor.Plan.Loot.FindIndex(l => l.What.StartsWith("chest."));
        return first >= 0 && (floor.Record.Taken >> first + i & 1) == 0;
    }

    private int? Chest(Floor floor)
    {
        for (int i = 0; i < Math.Min(8, floor.Storey.Chests.Count); i++)
        {
            if ((_skip >> i & 1) != 0 || !IsChestShut(floor, i))
            {
                continue;
            }
            if (IsTaken(1 + i))
            {
                continue;
            }
            var (x, y) = floor.Storey.Chests[i];
            if (Press(floor, x, y, true) is { } keys)
            {
                Claim(1 + i);
                return keys;
            }
            _skip |= 1u << i;
        }
        return null;
    }

    // from below (or: any side) with A. Null: he does not get there
    private int? Press(Floor floor, int x, int y, bool below)
    {
        _goals.Clear();
        _goals.Add((y + 2) * 64 + x);
        if (!below)
        {
            _goals.Add(y * 64 + x - 2);
            _goals.Add(y * 64 + x + 2);
            _goals.Add((y - 2) * 64 + x);
        }
        int keys = Go(floor, true);
        if (_noWay || _progress > 1300)
        {
            _noWay = false;
            return null;
        }
        if (keys != 0 || _far != 0)
        {
            return Step(floor, keys, Nearest(floor, 56, out _));
        }
        var (face, key) = _ty > y ? (Facing.Up, Up) : _ty < y ? (Facing.Down, Down) : _tx < x ? (Facing.Right, Right) : (Facing.Left, Left);
        return _facing != face || _still > 40 && _age % 20 < 8 ? key : _age % 16 < 3 ? Act : 0;
    }

    private static bool IsPotThere(int x, int y) => Game.Memory.Get_dung_bg2_attr_table(y * 64 + x) is >= 0x70 and < 0x80;

    private int? Pot(Floor floor)
    {
        if (!Ground(floor))
        {
            return null;
        }
        int best = -1, least = int.MaxValue, most = Math.Min(24, floor.Storey.Pots.Count);
        bool hurt = _hearts <= 12 && Temper.Skill > .3f;   // (a pot may hold a heart)
        for (int i = 0; i < most; i++)
        {
            var (x, y) = floor.Storey.Pots[i];
            int far = Math.Abs(x - _tx) + Math.Abs(y - _ty);
            if (((_skip >> 8 + i & 1) == 0 || hurt && far < 24) && (_given >> i & 1) == 0 && far < least && IsPotThere(x, y) && !IsTaken(9 + i))
            {
                (best, least) = (i, far);
            }
        }
        if (best < 0)
        {
            return null;
        }
        var (px, py) = floor.Storey.Pots[best];
        if (Press(floor, px, py, false) is not { } keys)
        {
            _given |= 1u << best;
            return null;
        }
        Claim(9 + best);
        if (keys == Act)
        {
            _held2 = 40;
        }
        return keys;
    }

    private uint _given;

    private void Claim(int what) => Sight.Claims[Seat & 3] = (what, Tower.Frame);

    private bool IsTaken(int what)
    {
        for (int k = 0; k < Sight.Claims.Length; k++)
        {
            if (k != (Seat & 3) && Sight.Claims[k].What == what && Tower.Frame - Sight.Claims[k].When is >= 0 and < 20)
            {
                return true;
            }
        }
        return false;
    }

    private static bool Ground(Floor floor) => floor.Storey.Pots.Count > 0;

    private int Throw()
    {
        _held2--;
        return _held2 is 2 or 1 ? Act : 0;
    }
}
