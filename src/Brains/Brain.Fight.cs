using Triforge.Api;

namespace HyruleBelow;

// Foes and shots: whom he goes for, when he strikes, and the small steps out of the way.
internal sealed partial class Brain
{
    private int _target = -1;       // the slot of the foe he goes for
    private int _targetFor;         // for how long
    private int _avoid = -1, _avoidFor;
    private int _rest, _swing, _back;
    private int _want;              // where he would go if nothing came at him
    private int _dodge;             // the way he stepped aside last

    /// Blows he has dealt (at lamps, too).
    public int Cuts { get; private set; }

    /// The slot of the foe he goes for, -1: none.
    public int Target => _target;

    // is anything that hurts nearer than so many pixels?
    private bool Nearest(Floor floor, float reach, out int which)
    {
        which = -1;
        float least = reach;
        for (int i = 0; i < Sight.Count; i++)
        {
            ref var d = ref Sight.All[i];
            if (d.Asleep)
            {
                continue;
            }
            float dx = MathF.Max(0, MathF.Abs(d.CX - _x - 8) - d.W / 2), dy = MathF.Max(0, MathF.Abs(d.CY - _y - 12) - d.H / 2), far = MathF.Sqrt(dx * dx + dy * dy);
            if (d.Turns != 0)
            {
                far = MathF.Max(0, far - 60);
            }
            if (far < least)
            {
                (least, which) = (far, i);
            }
        }
        return which >= 0;
    }

    // do the stairs ask for it?
    private bool Must(Floor floor) => !floor.Record.Open && (floor.Plan.Goal is Goal.Foes or Goal.Captain or Goal.Boss
        || floor.Plan.Goal == Goal.Key && Tower.Part<Goals>().KeyPlace == null && !floor.Record.Notes.ContainsKey("goals.key"));

    private int? Fight(Floor floor)
    {
        _rest = Math.Max(0, _rest - 1);
        _avoidFor = Math.Max(0, _avoidFor - 1);
        if (Tower.Part<Captain>().RimPlace is { } rim && Temper.Courage >= .4f)
        {
            Now = Doing.Fights;
            return StrikeAt(floor, rim.X + 8, rim.Y + 8, true);
        }
        bool must = Must(floor);
        if (Tower.Part<Boss>().Fight is { } boss && Nearest(floor, 400, out _))
        {
            return AtBoss(floor, boss);
        }
        int at = Choose(floor, must);
        if (at < 0)
        {
            _target = -1;
            if (must && !floor.Record.Open && floor.Plan.Goal != Goal.Key)
            {
                // everybody is beaten, more come: he waits where he is, or nobody can be got at
                Now = Doing.Waits;
                return _age % 200 < 100 ? Step(floor, 0, Nearest(floor, 64, out _)) : null;
            }
            return null;
        }
        ref var foe = ref Sight.All[at];
        if (foe.Slot != _target)
        {
            (_target, _targetFor) = (foe.Slot, 0);
        }
        else if (++_targetFor > 700)
        {
            (_avoid, _avoidFor) = (_target, 500);   // (he does not get at it: others first)
            _targetFor = 0;
        }
        Now = Doing.Fights;
        float cx = foe.CX + foe.DX * 3, cy = foe.CY + foe.DY * 3;
        float dx = cx - _x - 8, dy = cy - _y - 16, far2 = dx * dx + dy * dy;
        if (foe.Asleep && far2 < 36 * 36)
        {
            return Step(floor, Toward((int)dx, (int)dy, 3), true);   // (a nudge: then it wakes)
        }
        if (foe.Live && Temper.Skill > .3f)
        {
            // he waits until it is over, near enough to strike then
            float keep = foe.Id == SpriteId.BallAndChainTrooper ? 80 : 36;
            if (far2 < keep * keep && !(far2 < 26 * 26 && foe.Id == SpriteId.BallAndChainTrooper))
            {
                Now = Doing.Dodges;
                return Step(floor, AwayFrom(floor, cx, cy), true);
            }
            if (far2 < (keep + 26) * (keep + 26))
            {
                return Step(floor, 0, true);
            }
        }
        return StrikeAt(floor, cx, cy, false);
    }

    // the one he goes for: near, got at, not somebody else's already
    private int Choose(Floor floor, bool must)
    {
        float reach = must ? 9999 : floor.Record.Open && Temper.Courage < .9f ? 44 * Temper.Courage + 12 : Temper.Courage >= .9f ? 9999 : 130 * Temper.Courage;
        if (_hearts <= 8 && !must)
        {
            reach *= .3f;
        }
        if (Temper.Courage >= .9f && _progress > 1500 && !must)
        {
            reach = 40;   // (enough: on with him)
        }
        int best = -1;
        float least = float.MaxValue;
        for (int i = 0; i < Sight.Count; i++)
        {
            ref var d = ref Sight.All[i];
            if (!d.Foe || d.Slot == _avoid && _avoidFor > 0 || d.Asleep && !must)
            {
                continue;
            }
            float dx = d.CX - _x - 8, dy = d.CY - _y - 16, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far > reach)
            {
                continue;
            }
            far += d.Slot == _target ? -36 : (d.Slot + Seat & 3) * 9;
            if (far < least)
            {
                (least, best) = (far, i);
            }
        }
        return best;
    }

    private int AtBoss(Floor floor, BossFight fight)
    {
        Now = Doing.Fights;
        int lx = _x + 8, ly = _y + 16;
        if (ly < 226)
        {
            // (the hall before the stairs: nobody begins until somebody comes out of it)
            _goals.Clear();
            _goals.Add(31 * 64 + (Math.Clamp(lx, 190, 320) >> 3));
            return Go(floor);
        }
        // every now and then it dawns on him what the trick is: the clever see it at once
        if (_age % 240 == 1)
        {
            _understands |= _dice.Next(100) < Temper.Wits;
        }
        // (a boss knows only the Link the game has in its hand: for the asking, that is he)
        if (Crew.IsMany)
        {
            _me.Do(_asks ??= _ => Asks());
        }
        else
        {
            Asks();
        }
        _asked++;
        if (_wish is { Strikes: { } open })
        {
            return StrikeFrom((int)open.X - lx, (int)open.Y - ly + 4);   // (he stands where he should)
        }
        if (_wish is { } place && (_aim == null || Far2(place.X - lx, place.Y - ly) > 30 * 30))
        {
            // (several who know it do not all stand on one spot; but now and then each of them does)
            return Steer(floor, place.X + (_age % 500 < 250 && Seat > 0 ? (Seat & 1) * 22 * ((Seat & 2) - 1) : 0), place.Y);
        }
        if (_aim is { } at)
        {
            bool there = Math.Max(Math.Abs(at.X - lx), Math.Abs(at.Y - ly)) < 31 && Math.Min(Math.Abs(at.X - lx), Math.Abs(at.Y - ly)) < 13;
            return there ? StrikeAt(floor, at.X, at.Y, false) : Steer(floor, at.X + (Math.Abs(lx - at.X) > Math.Abs(ly - at.Y) ? lx < at.X ? -24 : 24 : 0), at.Y + (Math.Abs(lx - at.X) > Math.Abs(ly - at.Y) ? 0 : ly < at.Y ? -24 : 24));
        }
        // nothing to strike at: he keeps to the middle, and never stands quite still
        return Steer(floor, 226 + Seat * 20 + (_age / 90 % 3 - 1) * 14, 350 + (_age / 130 % 3 - 1) * 12);
    }

    private LinkPlayer _me;
    private Action<PlayerCharacter> _asks;
    private (float X, float Y, (float X, float Y)? Strikes)? _wish;
    private (int X, int Y)? _aim;
    private readonly List<(int X, int Y, int Near)> _dangers = new();
    private int _asked;

    private void Asks()
    {
        if (Tower.Here is not { } floor || Tower.Part<Boss>().Fight is not { } fight)
        {
            return;
        }
        _aim = fight.Target(floor);
        _wish = _understands ? WishOf(fight, floor) : fight is DiscoFight disco && disco.Stands(floor, true) is var (wrongX, wrongY) ? (wrongX, wrongY, null) : null;
        if (_wish == null && _understands && fight is IWished)
        {
            _wish = (_x + 8, _y + 16, null);   // (he knows that he should stand still now)
        }
        if (_asked % 3 == 0)
        {
            _dangers.Clear();
            _dangers.AddRange(fight.Dangers(floor));
        }
    }

    private static float Far2(float x, float y) => x * x + y * y;

    // on a boss's platform: the best of the eight ways to a place, only over floor, and round what hurts. How well he sees
    // that is his skill
    private int Steer(Floor floor, float toX, float toY)
    {
        int lx = _x + 8, ly = _y + 16;
        float care = 1 + 2.4f * Temper.Skill, best = float.MaxValue;
        bool near = false;
        foreach (var (x, y, r) in _dangers)
        {
            near |= Far2(lx - x, ly - y) < r * r;
        }
        if (near)
        {
            Now = Doing.Dodges;
        }
        else if (Far2(toX - lx, toY - ly) < 20)
        {
            return 0;
        }
        int keys = 0;
        for (int k = near ? 0 : 1; k < 9; k++)
        {
            var (dx, dy) = k == 0 ? (0, 0) : s_eight[k - 1];
            if (k > 0 && (!FightTools.IsFloor(floor, lx + dx * 12 - 7, ly + dy * 12 - 6) || !FightTools.IsFloor(floor, lx + dx * 12 + 7, ly + dy * 12 - 6) || !FightTools.IsFloor(floor, lx + dx * 12 - 7, ly + dy * 12 + 5)
                || !FightTools.IsFloor(floor, lx + dx * 12 + 7, ly + dy * 12 + 5) || !floor.Stand(_x + dx * 5, _y + 8 + dy * 5)))
            {
                continue;
            }
            float x = lx + dx * 12, y = ly + dy * 12, cost = MathF.Sqrt(Far2(x - toX, y - toY));
            foreach (var (hx, hy, r) in _dangers)
            {
                cost += Math.Max(0, r - MathF.Sqrt(Far2(x - hx, y - hy))) * care;
            }
            if (cost < best)
            {
                (best, keys) = (cost, KeysOf(dx, dy));
            }
        }
        return keys;
    }

    private bool _understands;

    private int StrikeFrom(int dx, int dy)
    {
        var (face, key) = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? (Facing.Right, Right) : (Facing.Left, Left) : dy > 0 ? (Facing.Down, Down) : (Facing.Up, Up);
        if (_facing != face)
        {
            return key;
        }
        if (_rest > 0)
        {
            return 0;
        }
        _rest = 15 + (int)((1 - Temper.Skill) * 16);
        _swing = 7;
        Cuts++;
        return Sword;
    }

    private static (float X, float Y, (float X, float Y)? Strikes)? WishOf(BossFight fight, Floor floor) => fight switch
    {
        ITaught taught => taught.Wish(floor),
        IWished wished => wished.Wish(floor) is { } wish ? (wish.X, wish.Y, wish.Strikes) : null,
        VacuumFight vacuum => vacuum.Wish(floor),
        DiscoFight disco => disco.Stands(floor) is var (x, y) ? (x, y, null) : null,
        _ => null,
    };

    /// Goes to where his sword gets to this place, turns to it and strikes. still: it does not strike back (a lamp).
    private int StrikeAt(Floor floor, float fx, float fy, bool still)
    {
        int dx = (int)MathF.Round(fx) - _x - 8, dy = (int)MathF.Round(fy) - _y - 16;
        bool side = Math.Abs(dx) > Math.Abs(dy);
        int far = side ? Math.Abs(dx) : Math.Abs(dy), off = Math.Abs(side ? dy : dx);
        var face = side ? dx > 0 ? Facing.Right : Facing.Left : dy > 0 ? Facing.Down : Facing.Up;
        int key = side ? dx > 0 ? Right : Left : dy > 0 ? Down : Up;
        if (far < 31 && off < 12 && (!IsBrittle(floor, _tx, _ty) || _rest == 0 && Tower.Part<Crumble>().HoldsFor(_tx, _ty) > 34))   // (on stones that will not hold he strikes in passing)
        {
            if (_rest == 0)
            {
                if (_facing != face)
                {
                    return key;   // (a sword and a direction in the same frame do not turn him)
                }
                _rest = 13 + (int)((1 - Temper.Skill) * 20) + _dice.Next(5);
                _swing = 7;
                _back = !still && Temper.Skill > .5f ? 8 : 0;
                Cuts++;
                return Sword;
            }
            if (still)
            {
                return 0;
            }
            if (_back > 0)
            {
                _back--;
                return Step(floor, AwayFrom(floor, fx, fy), true);
            }
            return Step(floor, far > 25 ? key : 0, true);
        }
        _goals.Clear();
        for (int k = 0; k < 4; k++)
        {
            var (ox, oy) = k switch { 0 => (-22, 0), 1 => (22, 0), 2 => (0, -22), _ => (0, 22) };
            for (int n = 0; n < 4; n++)
            {
                int x = ((int)fx + ox - 8 >> 3) + (n & 1), y = ((int)fy + oy - 8 >> 3) + (n >> 1);
                if (floor.StandTile(x, y) && !Ways.IsEdge(floor, x, y) && !IsBrittle(floor, x, y))
                {
                    _goals.Add(y * 64 + x);
                }
            }
        }
        if (_goals.Count == 0)
        {
            _goals.Add(NearestSafe(floor, (int)fx, (int)fy));
        }
        int keys = Go(floor);
        if (_noWay)
        {
            _noWay = false;
            if (!still)
            {
                (_avoid, _avoidFor) = (_target, 240);
            }
            else
            {
                _noWay = true;
            }
            return 0;
        }
        if (keys == 0 && _far == 0)
        {
            keys = off >= 12 && far < 40 ? side ? dy > 0 ? Down : Up : dx > 0 ? Right : Left : 0;   // (there, but not in line yet)
            if (keys != 0 && !floor.Stand(_x + WayX(keys) * 4, _y + 8 + WayY(keys) * 4))
            {
                keys = 0;
            }
        }
        return Step(floor, keys, !still || Nearest(floor, 56, out _));
    }

    private static bool IsBrittle(Floor floor, int x, int y) => floor.Storey.Trick == Trick.Crumble && !floor.Storey.IsRiddle && !floor.Storey.IsFirm(x, y);

    private static int NearestSafe(Floor floor, int fx, int fy)
    {
        int least = int.MaxValue, best = 40 * 64 + 31;
        for (int t = 0; t < 4096; t++)
        {
            int x = t % 64, y = t / 64, dx = x * 8 + 8 - fx, dy = y * 8 + 8 - fy, far = dx * dx + dy * dy;
            if (far < least && floor.StandTile(x, y) && !Ways.IsEdge(floor, x, y) && !IsBrittle(floor, x, y))
            {
                (least, best) = (far, t);
            }
        }
        return best;
    }

    // one of the eight ways that leads farthest off, on firm ground
    private int AwayFrom(Floor floor, float fx, float fy)
    {
        int best = 0;
        float most = -1;
        for (int k = 0; k < 8; k++)
        {
            var (dx, dy) = s_eight[k];
            int x = _x + dx * 14, y = _y + 8 + dy * 14;
            if (!floor.Stand(x, y) || Ways.IsEdge(floor, x + 4 >> 3, y + 4 >> 3))
            {
                continue;
            }
            float far = (x + 8 - fx) * (x + 8 - fx) + (y + 8 - fy) * (y + 8 - fy);
            if (far > most)
            {
                (most, best) = (far, KeysOf(dx, dy));
            }
        }
        return best;
    }

    /// He wants to go that way (0: to stand); what comes near may turn it into a step aside.
    private int Step(Floor floor, int want, bool near)
    {
        _want = want;
        if (IsBrittle(floor, _tx, _ty) && (want & (Sword | Act)) == 0)
        {
            // stones that will not hold: no stop here, and soon no dance. On, and if he wanted to stand, to firm ground
            if (want != 0 && Tower.Part<Crumble>().HoldsFor(_tx, _ty) < 26)
            {
                return want;
            }
            if (want == 0)
            {
                _goals.Clear();
                _goals.Add(NearestSafe(floor, _x + 8, _y + 16));
                want = Go(floor);
            }
        }
        if (floor.Storey.Restless && (want & (Sword | Act)) == 0)
        {
            var star = Tower.Part<Star>();
            if (star.HoldsFor(_tx, _ty) < 34 && (want == 0 || star.HoldsFor(_x + WayX(want) * 10 + 4 >> 3, _y + 12 + WayY(want) * 10 >> 3) < 34))
            {
                return Save(floor, star, _tx, _ty) ?? want;   // (it goes under his feet, and his next step does not help)
            }
            if (FallsSoon(floor, want, 30))
            {
                want = 0;   // (those squares go in a moment: what stays is better, whoever comes)
            }
        }
        if (!near || Temper.Skill < .05f || (want & (Sword | Act)) != 0)
        {
            return want;
        }
        int wx = WayX(want), wy = WayY(want);
        float wl = wx != 0 && wy != 0 ? .7071f : 1;
        float least = float.MaxValue, mine = float.MaxValue;
        int best = want;
        for (int k = 0; k < 9; k++)
        {
            var (dx, dy) = k == 8 ? (0, 0) : s_eight[k];
            int keys = KeysOf(dx, dy), free = 0;
            bool edge = false;
            for (int d = 8; k < 8 && d <= 24 && floor.Stand(_x + dx * d, _y + 8 + dy * d); d += 8)
            {
                free = d;
                edge |= d <= 16 && Ways.IsEdge(floor, _x + dx * d + 4 >> 3, _y + 12 + dy * d >> 3);
            }
            if (k < 8 && keys != want && (free == 0 || floor.Storey.Restless && FallsSoon(floor, keys, 44)))
            {
                continue;
            }
            float l = dx != 0 && dy != 0 ? .7071f : 1;
            float cost = k == 8 ? want == 0 ? 0 : 7 : want == 0 ? 5 : 7 * (1 - (dx * wx + dy * wy) * l * wl);
            cost += edge && keys != want ? 9 * Math.Min(1, Temper.Care + .2f) : 0;
            cost -= keys == _dodge && keys != want ? 1.5f : 0;
            cost += Hurts(dx * l, dy * l, free / l, Faces(dx, dy)) * (.35f + Temper.Skill);
            if (keys == want)
            {
                mine = cost;
            }
            if (cost < least)
            {
                (least, best) = (cost, keys);
            }
        }
        if (best == want || mine - least < 1)
        {
            _dodge = 0;
            return want;
        }
        _dodge = best;
        if (Now != Doing.Fights)
        {
            Now = Doing.Dodges;
        }
        return best;
    }

    // on the floor that cannot make up its mind: that way the ground goes within so many frames, and here it stays longer
    private bool FallsSoon(Floor floor, int keys, int within)
    {
        if (keys == 0)
        {
            return false;
        }
        var star = Tower.Part<Star>();
        int there = star.HoldsFor(_x + WayX(keys) * 10 + 4 >> 3, _y + 12 + WayY(keys) * 10 >> 3);
        return there < within && star.HoldsFor(_tx, _ty) > there;
    }

    // where he looks when he goes that way
    private Facing Faces(int dx, int dy) =>
        dx == 0 && dy == 0 || dx > 0 && _facing == Facing.Right || dx < 0 && _facing == Facing.Left || dy > 0 && _facing == Facing.Down || dy < 0 && _facing == Facing.Up ? _facing
        : dy != 0 ? dy > 0 ? Facing.Down : Facing.Up : dx > 0 ? Facing.Right : Facing.Left;

    // what it costs to go that way for half a second, by all that flies and runs there (and goes on as it does)
    private float Hurts(float dx, float dy, float free, Facing face)
    {
        float cost = 0;
        for (int i = 0; i < Sight.Count; i++)
        {
            ref var d = ref Sight.All[i];
            if (d.Age < Temper.React || d.Asleep || MathF.Abs(d.CX - _x - 8) > 110 || MathF.Abs(d.CY - _y - 12) > 110)
            {
                continue;
            }
            if (d.Turns != 0)
            {
                for (int t = 4; t <= 32; t += 4)
                {
                    float go = MathF.Min(1.5f * t, free), a = (d.Angle + d.Turns * t) * (MathF.PI / 256), sin = MathF.Sin(a), cos = MathF.Cos(a);
                    for (int ball = 16; ball <= 64; ball += 16)
                    {
                        float ox = d.X + sin * ball - _x - dx * go, oy = d.Y + cos * ball - _y - dy * go - 4, gap = MathF.Max(MathF.Abs(ox) - 12, MathF.Abs(oy) - 8);
                        if (gap < 4)
                        {
                            cost += MathF.Min(4 - gap, 8) * (36 - t) * .09f;
                        }
                    }
                }
                continue;
            }
            if (d.Stops && Temper.Skill > .4f && _swing == 0 && face == (MathF.Abs(d.DX) > MathF.Abs(d.DY) ? d.DX > 0 ? Facing.Left : Facing.Right : d.DY > 0 ? Facing.Up : Facing.Down))
            {
                continue;   // (his shield is held against it)
            }
            float margin = d.Shot ? 3 : d.Live ? 16 : d.Trap ? 6 : 8;
            for (int t = d.Shot ? 1 : 4; t <= 28; t += d.Shot ? 3 : 4)
            {
                float go = MathF.Min(1.5f * t, free), x = _x + 4 + dx * go, y = _y + 8 + dy * go, ox = d.X + d.DX * t, oy = d.Y + d.DY * t;
                float gap = MathF.Max(MathF.Max(ox - x - 8, x - ox - d.W), MathF.Max(oy - y - 8, y - oy - d.H));
                if (gap < margin)
                {
                    cost += MathF.Min(margin - gap, 12) * (32 - t) * (d.Shot ? .12f : .07f);
                }
            }
        }
        return cost;
    }
}
