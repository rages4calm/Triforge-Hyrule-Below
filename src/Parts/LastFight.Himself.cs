using Triforge.Api;

namespace HyruleBelow;

/// The third act: he walks by himself. He circles, takes a breath, comes, and is out of breath: then he can be struck. What
/// he does depends on the gifts Link has chosen: he has the same. A dash that Link lets pass near an edge is his own end.
internal sealed partial class LastFight
{
    private enum Mood { Circles, Winds, Dashes, Whirls, Jumps, Throws, Tired, Flies }

    private const int Around = 70;         // so far from Link he circles
    private const int DashFor = 24;
    private const float DashSpeed = 4.4f;
    private const int WhirlFor = 84, WhirlReach = 27;
    private const int JumpFor = 34, JumpReach = 42;

    private Mood _mood, _plan;
    private int _m, _beat, _next, _turn, _stuck, _again, _tired;
    private float _dx, _dy, _fromX, _fromY, _toX, _toY, _z;

    // now a blow counts
    private bool IsOpen => _mood is Mood.Tired or Mood.Winds;

    private static bool Has(string gift) => Tower.Part<Gifts>().Has(gift);

    private void BeginHimself()
    {
        _beams.Clear();
        _squares.RiseAll();
        Vanish(170);
        Feel(Mood.Circles);
        (_next, _turn, _again, _z) = (100, 1, 0, 0);
        for (int k = Alone; k < Wounds; k++)
        {
            LoseRim();   // (what had fallen before Link left)
        }
        Once("He has been to the same gift shops.");
    }

    private void Feel(Mood mood)
    {
        (_mood, _m, _z, _blade) = (mood, 0, 0, 0);
        if (mood == Mood.Circles && Crew.IsMany && _whoseFor > 60)
        {
            NextOne();
        }
    }

    private void Himself(int lx, int ly)
    {
        if (_away > 0)
        {
            _forming = 0;
            if (--_away == 0)
            {
                (_x, _y) = PlaceFor(lx, ly);
                Feel(Mood.Circles);
            }
            return;
        }
        _m++;
        _beat++;
        if (_forming < Forms)
        {
            if (_forming++ == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.PoofIn);
            }
            Face(lx, ly);
            Walk(false);
            return;
        }
        switch (_mood)
        {
            case Mood.Circles: Circles(lx, ly); break;
            case Mood.Winds: Winds(lx, ly); break;
            case Mood.Dashes: Dashes(lx, ly); break;
            case Mood.Whirls: Whirls(lx, ly); break;
            case Mood.Jumps: Jumps(lx, ly); break;
            case Mood.Throws: Throws(lx, ly); break;
            case Mood.Tired: Tires(); break;
            case Mood.Flies: Flies(); break;
        }
    }

    // round Link, looking at him
    private void Circles(int lx, int ly)
    {
        float way = MathF.Atan2(_y - ly, _x - lx) + _turn * .34f;
        float dx = lx + MathF.Cos(way) * Around - _x, dy = ly + MathF.Sin(way) * Around * .85f - _y, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        float speed = Math.Min(far, 1.5f + .08f * (Wounds - Alone));
        if (!Step(dx / far * speed, dy / far * speed) && ++_stuck > 3)
        {
            (_turn, _stuck) = (-_turn, 0);
        }
        Face(lx, ly);
        Walk(true);
        if (IsOverHole)
        {
            Lost();   // (it fell away under him)
        }
        else if (--_next <= 0)
        {
            Choose();
        }
    }

    private void Choose()
    {
        var can = new List<Mood> { Mood.Dashes };
        if (Has("beam"))
        {
            can.Add(Mood.Throws);
        }
        if (Has("spin"))
        {
            can.Add(Mood.Whirls);
        }
        if (Has("wide"))
        {
            can.Add(Mood.Jumps);
        }
        var plan = can[_dice.Next(can.Count)];
        // (not the same three times)
        _plan = plan == _plan && can.Count > 1 ? can[(can.IndexOf(plan) + 1 + _dice.Next(can.Count - 1)) % can.Count] : plan;
        _again = _plan == Mood.Dashes && Has("dash") ? 1 : 0;
        Feel(Mood.Winds);
        Game.Sound.PlayEffect(_plan == Mood.Whirls ? SoundEffect.SwordCharged : SoundEffect.SwordShine);
    }

    // he takes a breath: Link sees what comes, and may be quicker
    private void Winds(int lx, int ly)
    {
        int long_ = _plan switch { Mood.Dashes => 26, Mood.Whirls => 28, Mood.Jumps => 20, _ => 22 };
        if (_m < long_ - 5)
        {
            Face(lx, ly);
        }
        Cut(.1f);
        var (wx, wy) = Of(_way);
        if (_m % 3 == 0)
        {
            Burst(_x + 8 + wx * 14, _y + 12 + wy * 14, 2, 1.2f);
        }
        if (_m < long_)
        {
            return;
        }
        Feel(_plan);
        float dx = lx - _x, dy = ly - _y, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        (_dx, _dy) = (dx / far, dy / far);
        switch (_plan)
        {
            case Mood.Dashes:
                Game.Sound.PlayEffect(SoundEffect.Swish);
                break;
            case Mood.Jumps:
                (_fromX, _fromY) = (_x, _y);
                (_toX, _toY) = _floor.NearestStand(lx, Math.Max(ly, 212));
                Game.Sound.PlayEffect(SoundEffect.Throw);
                break;
        }
    }

    // straight on, whatever there is under him
    private void Dashes(int lx, int ly)
    {
        (_x, _y) = (_x + _dx * DashSpeed, _y + _dy * DashSpeed);
        _way = Math.Abs(_dx) > Math.Abs(_dy) ? _dx < 0 ? Facing.Left : Facing.Right : _dy < 0 ? Facing.Up : Facing.Down;
        Cut(.55f);
        _blade = 4;
        if (_m % 3 == 0)
        {
            _rests.Add(new Rest { Look = _look, Flip = _flip, X = _x, Y = _y, Age = 9 });
        }
        TouchAll(lx, ly, Has("push") ? 58 : 34, Has("push"));
        bool wall = !_floor.Stand((int)_x, (int)_y) && !IsNearHole;
        if (_m < DashFor && !wall)
        {
            return;
        }
        _blade = 0;
        if (wall)
        {
            // into the wall
            (_x, _y) = (_x - _dx * DashSpeed, _y - _dy * DashSpeed);
            Game.Sound.PlayEffect(SoundEffect.Thud);
            Crooked.Heavy("his shadow, into the wall");
            (_again, _tired) = (0, 78);
            Feel(Mood.Tired);
        }
        else if (IsOverHole)
        {
            Lost();
        }
        else if (_again-- > 0)
        {
            Feel(Mood.Winds);
            _m = 10;
        }
        else
        {
            _tired = 54;
            Feel(Mood.Tired);
        }
    }

    // round and round, slowly after him
    private void Whirls(int lx, int ly)
    {
        float dx = lx - _x, dy = ly - _y, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        if (far > 6)
        {
            Step(dx / far * 1.3f, dy / far * 1.3f);
        }
        _way = (_m / 3 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right };
        Cut(.55f);
        float turn = _m * .5f;
        for (int k = 0; k < 2; k++)
        {
            _motes.Add(new Mote { X = _x + 8 + MathF.Cos(turn + k * MathF.PI) * WhirlReach, Y = _y + 13 + MathF.Sin(turn + k * MathF.PI) * WhirlReach * .8f, Life = 11 });
        }
        if (_m % 13 == 1)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordSwing2);
        }
        if (Crew.IsMany)
        {
            Crew.Each(_ => HarmNear(WhirlReach, 1, 34));
        }
        else if (far < WhirlReach)
        {
            Harm(_x, _y, 34, false);
        }
        if (_m >= WhirlFor)
        {
            _tired = 80;   // (he is dizzy)
            Feel(Mood.Tired);
        }
    }

    // high up, and down where Link was
    private void Jumps(int lx, int ly)
    {
        float t = Math.Min(1, _m / (float)JumpFor);
        (_x, _y) = (_fromX + (_toX - _fromX) * t, _fromY + (_toY - _fromY) * t);
        _way = Facing.Down;
        Cut(t < .8f ? .1f : .6f);
        _z = 44 * MathF.Sin(MathF.PI * t);
        if (t < 1)
        {
            return;
        }
        for (int k = 0; k < 18; k++)
        {
            float way = k * MathF.Tau / 18;
            _motes.Add(new Mote { X = _x + 8 + MathF.Cos(way) * 12, Y = _y + 16 + MathF.Sin(way) * 9, Dx = MathF.Cos(way) * 2.6f, Dy = MathF.Sin(way) * 2, Life = 14 });
        }
        Game.Sound.PlayEffect(SoundEffect.Quake);
        Crooked.Heavy("his shadow, from above");
        Game.Controls.Vibrate(.5f, .3f, 120);
        Crew.Each(_ => HarmNear(JumpReach, 1.4f, 34));
        if (IsOverHole)
        {
            Lost();
            return;
        }
        if (LastSquares.At(_x + 8, _y + 18) is { } slab)
        {
            _squares.Crack(slab.C, slab.R, 420);
        }
        _tired = 50;
        Feel(Mood.Tired);
    }

    // three crescents
    private void Throws(int lx, int ly)
    {
        Cut(Math.Min(.9f, _m / 10f));
        if (_m == 4)
        {
            for (int k = -1; k <= 1; k++)
            {
                float way = MathF.Atan2(_dy, _dx) + k * .34f;
                Throw(_x + 8 + MathF.Cos(way) * 14, _y + 14 + MathF.Sin(way) * 14, MathF.Cos(way) * 2.7f, MathF.Sin(way) * 2.7f);
            }
        }
        if (_m > 14)
        {
            _tired = 50;
            Feel(Mood.Tired);
        }
    }

    // out of breath
    private void Tires()
    {
        Walk(false);
        if (_m % 9 == 4)
        {
            _motes.Add(new Mote { X = _x + (_m / 9 % 2 == 0 ? 1 : 15), Y = _y + 2, Dx = _m / 9 % 2 == 0 ? -.5f : .5f, Dy = -.6f, Life = 16, Light = true });
        }
        // (nobody rests where nothing is)
        if (IsOverHole)
        {
            Lost();
        }
        else if (_m > (Modes.IsHard ? _tired : _tired * 13 / 10))
        {
            _next = 46 + _dice.Next(50) - 5 * (Wounds - Alone);
            Feel(Mood.Circles);
        }
    }

    // thrown back by a blow, and over the edge if that is where it goes
    private void Flies()
    {
        (_x, _y) = (_x + _dx * 3.1f, _y + _dy * 3.1f);
        _z = 9 * MathF.Sin(MathF.PI * Math.Min(1, _m / 13f));
        Walk(false);
        bool wall = !_floor.Stand((int)_x, (int)_y) && !IsNearHole;
        if (wall)
        {
            (_x, _y) = (_x - _dx * 3.1f, _y - _dy * 3.1f);
        }
        if (_m < 13 && !wall)
        {
            return;
        }
        if (IsOverHole)
        {
            Lost();
            return;
        }
        (_x, _y) = _floor.Stand((int)_x, (int)_y) ? (_x, _y) : _floor.NearestStand((int)_x, (int)_y);
        _next = 34;
        Feel(Mood.Circles);
    }

    // sword on sword: he springs back, and will answer soon
    private void Parry()
    {
        Clank(true);
        if (_mood != Mood.Circles)
        {
            return;
        }
        var (lx, ly) = _floor.LinkAt;
        float dx = _x - lx, dy = _y - ly, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        for (int k = 0; k < 12; k++)
        {
            Step(dx / far, dy / far);
        }
        _next = Math.Min(_next, 18);
    }

    // a blow of Link's has counted
    private void Thrown()
    {
        var (lx, ly) = _floor.LinkAt;
        float dx = _x - lx, dy = _y - ly, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        (_dx, _dy) = (dx / far, dy / far);
        Feel(Mood.Flies);
    }

    private void Lost()
    {
        bool lasts = _caught || !Has("catch");
        Fall();
        if (lasts && _act == Act.Himself)
        {
            _away = 110;
        }
    }

    // a piece of the roof's rim falls for good, not where they stand
    private void LoseRim()
    {
        var rim = from c in Enumerable.Range(0, LastSquares.Columns)
                  from r in Enumerable.Range(0, LastSquares.Rows)
                  where _squares.MayFall(c, r) && _squares.IsThere(c, r) && !_squares.IsCracking(c, r) && !IsUnderAny(c, r)
                  where Math.Abs(c - 4) > 1 || r > 1   // (the way to the hall stays)
                  orderby Math.Max(Math.Abs(c - 4) * .8f, Math.Abs(r - 3)) + _dice.NextSingle() * .5f descending
                  select (c, r);
        foreach (var (c, r) in rim.Take(3).ToArray())
        {
            _squares.Crack(c, r);
        }
    }

    // ---- his feet and his face

    private bool Step(float dx, float dy)
    {
        bool x = Free(_x + dx, _y), y = Free(x ? _x + dx : _x, _y + dy);
        _x += x ? dx : 0;
        _y += y ? dy : 0;
        return x && y;
        bool Free(float toX, float toY) => toY >= 212 && _floor.Stand((int)toX, (int)toY);
    }

    // some of what is under his feet is open
    private bool IsNearHole
    {
        get
        {
            for (int k = 0; k < 9; k++)
            {
                if (Foes.IsOpen(_floor, (int)_x + k % 3 * 8, (int)_y + 8 + k / 3 * 8))
                {
                    return true;
                }
            }
            return false;
        }
    }

    private void Face(int lx, int ly)
    {
        float dx = lx - _x, dy = ly - _y;
        _way = Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? Facing.Left : Facing.Right : dy < 0 ? Facing.Up : Facing.Down;
    }

    private void Stand(string way)
    {
        _way = Enum.Parse<Facing>(way);
        Walk(false);
    }

    private void Walk(bool moves)
    {
        var (look, flip) = Tower.Part<Gifts>().Find("walk", _way.ToString(), moves ? _beat % 24 / 24f : 0);
        Show(look, flip);
    }

    private void Cut(float part)
    {
        var (look, flip) = Tower.Part<Gifts>().Find("cut", _way.ToString(), part);
        Show(look, flip);
    }

    // where he comes back: some way from Link, on firm ground
    private (float X, float Y) PlaceFor(int lx, int ly)
    {
        int from = _dice.Next(16);
        for (int k = 0; k < 16; k++)
        {
            float way = (from + k) * MathF.Tau / 16, x = lx + MathF.Cos(way) * 88, y = ly + MathF.Sin(way) * 76;
            if (y >= 216 && _floor.Stand((int)x, (int)y) && LastSquares.At(x + 8, y + 18) is { } slab && !_squares.IsCracking(slab.C, slab.R))
            {
                return (x, y);
            }
        }
        return _floor.NearestStand(248, 336);
    }
}
