using Triforge.Api;

namespace HyruleBelow;

/// Arrghus: the giant jellyfish on dry land. First his ring of puffs turns around him, narrow and then wide, and is his
/// armour: a puff that is cut rolls over the edge. Bare, he leaps out of the picture and comes down where his shadow grows;
/// the squares under him crack, and while he sits there dizzy his eye is open: whoever stays too long falls with them. In
/// his last third he leaps three times in a row and slides over the platform like a wet ball.
/// Where he goes, his pictures (the game's own, twice as big) and his blows are ours.
internal sealed class ArrghusFight : BossFight
{
    private const int Puffs = 10, UntilBare = 8, OnHimself = 15;              // blows: one for each puff, the last two he throws away himself
    private const int LeastX = 130, MostX = 382, LeastY = 252, MostY = 446;   // where his foot may be: all of him over the platform
    private const float Hover = 20, Sky = 270;                                // how high he hangs; out of the picture
    private const int W = 36, H = 46;                                         // his sheet: 32 pixels of body, the threads below

    private static readonly int[] s_puff = [0x186, 0x188, 0x1a6, 0x1a6, 0x1a6, 0x1a6, 0x1a6, 0x188];
    private static readonly int[] s_swell = [1, 1, 1, 2, 2, 1, 1, 0, 0];      // his breathing, as in the game

    private enum Does { Sleeps, Ring, Sheds, Floats, Crouches, Rises, Hangs, Falls, Lands, Dizzy, Winds, Slides, Dies }

    private sealed class Shard { public ModImage Look; public float X, Y, Z, Dx, Dy, Dz, Deep; public int Age, Lasts = 400; public bool Keeps; }
    private sealed class Wet { public float X, Y; public int W, Age; }

    private readonly BossShots _shots = new();
    private readonly List<Shard> _shards = new();
    private readonly List<Wet> _wet = new();
    private readonly Random _dice = new();
    private readonly bool[] _gone = new bool[Puffs];
    private readonly (float X, float Y)[] _puffs = new (float, float)[Puffs];
    private Sprite _body;
    private Boss _boss;
    private Floor _floor;
    private BossArt _art;
    private BossBig _big;
    private Does _does;
    private Action<int, int> _ended;
    private float _x, _y, _z, _dx, _dy, _spin, _wide, _flat;                  // his foot in the room, how high; how much he is pressed flat (0: not, below 0: long)
    private int _age, _wounds, _near, _leaps, _turn, _clock, _cut, _hurt;

    public override int[] Floors => [60];
    public override string Name => "Arrghus";
    public override SpriteId Id => SpriteId.Arrghus;
    public override int Room => 6;
    public override (int X, int Y, int Subtype)[] Places => [(15, 20, 0)];
    public override int BlowsOn(int floor) => UntilBare + OnHimself;
    public override bool BreaksTheFloor => false;   // (he does it himself, with all of him)
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 60. The jellyfish is not from here either." : null;

    private bool IsAngry => _wounds >= UntilBare + OnHimself * 2 / 3;
    private bool IsBare => _wounds >= UntilBare;

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        _boss = boss;
        _floor = floor;
        _art ??= BossArt.Of(Id);
        _big ??= _art == null ? null : new BossBig(_art);
        _body = Game.Actors.Sprites.FirstOrDefault(IsHis);
        if (_body == null)
        {
            return;
        }
        _wounds = floor.Record.Wounds;
        for (int k = 0; k < Puffs; k++)
        {
            // (those that are left stand evenly round him)
            _gone[k] = IsBare || k * 7 % Puffs < _wounds;
        }
        (_x, _y, _z, _wide, _does) = (256, 330, Hover, 50, Does.Sleeps);
        Game.Sprites[Id].HurtLike = Bestiary.PlainNumbers;
        _body.Health = 100;
        _body.SwordClinks = _body.Invincible = false;
        _body.Behavior = Behavior.From(_ => Act(floor));
        MovePuffs();
        Move(floor);
    }

    public override void End()
    {
        Game.Sprites[Id].HurtLike = Id;
        _shots.Clear();
        _shards.Clear();
        _wet.Clear();
        (_body, _boss, _floor, _ended) = (null, null, null, null);
        (_dx, _dy, _spin, _flat, _age, _near, _leaps, _turn, _clock, _cut, _hurt) = (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    }

    public override int Count(Floor floor, Sprite foe, DamageArgs blow)
    {
        if (_does == Does.Ring && _cut == 0)
        {
            int whole = Math.Min(base.Count(floor, foe, blow), UntilBare - _wounds);
            for (int k = 0; k < whole; k++)
            {
                Throw(floor, k == 0 && !_gone[_near] ? _near : Nearest(floor.LinkAt.X + 8, floor.LinkAt.Y + 12));
            }
            _cut = whole > 0 ? 12 : 0;
            return whole;
        }
        return _does == Does.Dizzy ? base.Count(floor, foe, blow) : 0;
    }

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        _wounds = BlowsOn(floor.Number) - left;
        _hurt = 18;
        if (_does == Does.Ring && IsBare)
        {
            Do(Does.Sheds);
        }
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        Engine.FixExplosions();
        _ended = gone;
        _shots.Clear();
        _body.Untouchable = _body.IgnoresProjectiles = true;
        Do(Does.Dies);
    }

    private void Do(Does what) => (_does, _age) = (what, 0);

    // ---- what he does (in the engine's own turn of him: it stands still when the game does)

    private void Act(Floor floor)
    {
        if (Tower.Now.Here != floor || _boss == null || _body is not { Exists: true })
        {
            return;
        }
        _age++;
        _clock++;
        _cut = Math.Max(0, _cut - 1);
        _hurt = _does == Does.Dies ? _age : Math.Max(0, _hurt - 1);
        _shots.Move(floor);
        MoveShards(floor);
        _wet.RemoveAll(w => ++w.Age > 150);
        var (lx, ly) = Feet(floor);
        bool isOut = floor.LinkAt.Y > 194;
        switch (_does)
        {
            case Does.Sleeps when isOut && _age > 30:
                Do(IsBare ? Does.Floats : Does.Ring);
                break;
            case Does.Ring:
                Ring(lx, ly);
                break;
            case Does.Sheds:
                Shed(floor);
                break;
            case Does.Floats:
                // he hangs over the floor again: what cracked under him falls
                _z += (Hover - _z) * .08f;
                Drift(lx, ly, .35f);
                if (_age > (IsAngry ? 46 : 64) && isOut)
                {
                    _leaps = IsAngry ? 3 : 1;
                    Do(IsAngry && _turn++ % 2 == 1 ? Does.Winds : Does.Crouches);
                    Game.Sound.PlayEffect(_does == Does.Winds ? SoundEffect.Rattle : SoundEffect.Swish);
                }
                break;
            case Does.Crouches:
                // down and flat, then up
                _z = Math.Max(0, _z - 2);
                _flat = Math.Min(.34f, _age * .02f);
                if (_age >= (_leaps < 3 && IsAngry ? 14 : 30))
                {
                    Do(Does.Rises);
                    _wet.Add(new Wet { X = _x, Y = _y, W = 60 });
                    Game.Sound.PlayEffect(SoundEffect.Channel2Sound33);
                }
                break;
            case Does.Rises:
                _flat = -.24f;
                _z += 8.5f;
                if (_z >= Sky)
                {
                    Do(Does.Hangs);
                }
                break;
            case Does.Hangs:
                Hang(lx, ly);
                break;
            case Does.Falls:
                _z = Sky * (1 - _age * _age / 196f);
                if (_age >= 14)
                {
                    Land(floor);
                }
                break;
            case Does.Lands:
                _flat = .4f * MathF.Cos(_age * .42f) * MathF.Exp(-_age * .07f);
                if (_age >= 16)
                {
                    Do(_leaps > 0 ? Does.Crouches : Does.Dizzy);
                }
                break;
            case Does.Dizzy:
                _flat = .1f + .05f * MathF.Sin(_age * .12f);
                if (_age >= DizzyFor)
                {
                    Do(Does.Floats);
                }
                break;
            case Does.Winds:
                Wind(lx, ly);
                break;
            case Does.Slides:
                Slide(floor);
                break;
            case Does.Dies:
                End(floor);
                return;
        }
        if (_does is Does.Ring or Does.Floats or Does.Sheds or Does.Sleeps)
        {
            _flat *= .8f;
        }
        MovePuffs();
        Move(floor);
        Touch(floor);
    }

    private int DizzyFor => IsAngry ? 118 : 138;

    // slowly after Link
    private void Drift(float lx, float ly, float speed)
    {
        float dx = lx - _x, dy = ly + 10 - _y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        if (far > 40)
        {
            _dx += (speed * dx / far - _dx) * .04f;
            _dy += (speed * dy / far - _dy) * .04f;
        }
        _x = Math.Clamp(_x + _dx, LeastX, MostX);
        _y = Math.Clamp(_y + _dy, LeastY, MostY);
    }

    // ---- the ring

    private const int Narrow = 170, Shakes = 46, WideFor = 210;   // the ring's time: near him, the warning, out and back

    private bool Warns => _does == Does.Ring && _age % (Narrow + Shakes + WideFor) is >= Narrow and < Narrow + Shakes;

    private void Ring(float lx, float ly)
    {
        int t = _age % (Narrow + Shakes + WideFor), lost = _gone.Count(g => g);
        _z = Hover + 3 * MathF.Sin(_clock * .06f);
        float speed = .022f + .0022f * lost;
        if (t < Narrow)
        {
            _wide += (50 - _wide) * .05f;
            Drift(lx, ly, .5f + .03f * lost);
        }
        else if (t < Narrow + Shakes)
        {
            // they draw in and shiver: now away from him, or right through a gap
            _wide += (42 - _wide) * .1f;
            speed *= .3f;
            if (t % 12 == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Rattle);
            }
        }
        else
        {
            float s = (t - Narrow - Shakes) / (float)WideFor;
            _wide = 46 + 78 * MathF.Pow(MathF.Sin(MathF.PI * s), .7f);
            speed *= 1.5f;
            if (t == Narrow + Shakes)
            {
                Game.Sound.PlayEffect(SoundEffect.Spin);
            }
        }
        _spin += speed;
    }

    private void MovePuffs()
    {
        for (int k = 0; k < Puffs; k++)
        {
            float turn = _spin + k * MathF.Tau / Puffs, shake = Warns ? _age / 2 % 2 * 2 - 1 : 0;
            // (every second one a little further out: two rows, as in the game)
            float wide = _wide + (k % 2 == 0 ? 0 : 5) + 3 * MathF.Sin(_clock * .09f + k);
            _puffs[k] = (_x + shake + wide * MathF.Cos(turn), _y - 14 + wide * .86f * MathF.Sin(turn));
        }
    }

    private int Nearest(float x, float y)
    {
        int best = 0;
        float least = float.MaxValue;
        for (int k = 0; k < Puffs; k++)
        {
            float dx = _puffs[k].X - x, dy = _puffs[k].Y - y, far = dx * dx + dy * dy;
            if (!_gone[k] && far < least)
            {
                (least, best) = (far, k);
            }
        }
        return best;
    }

    // a puff that is cut: away from Link it flies, bounces, rolls over the edge and falls to the land
    private void Throw(Floor floor, int k)
    {
        if (_gone[k])
        {
            return;
        }
        _gone[k] = true;
        var (x, y) = _puffs[k];
        var (lx, ly) = Feet(floor);
        float dx = x - lx, dy = y - ly + 8, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        float side = (_dice.NextSingle() - .5f) * 1.2f;
        Fling(k, dx / far - side * dy / far, dy / far + side * dx / far, 2.7f);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
        Tower.Say($"floor {floor.Number}: puff {k} is cut, {_gone.Count(g => !g)} are left");
    }

    private void Fling(int k, float dx, float dy, float fast)
    {
        if (_art != null)
        {
            _shards.Add(new Shard { Look = PuffLook(k), X = _puffs[k].X, Y = _puffs[k].Y, Z = 8, Dx = dx * fast, Dy = dy * fast, Dz = 2.4f, Keeps = true });
        }
    }

    // nearly bare: he shakes off the rest himself
    private void Shed(Floor floor)
    {
        _z = Hover + 2 * MathF.Sin(_age * .9f);
        if (_age == 26)
        {
            for (int k = 0; k < Puffs; k++)
            {
                if (!_gone[k])
                {
                    _gone[k] = true;
                    Fling(k, (_puffs[k].X - _x) / 50, (_puffs[k].Y - _y + 14) / 50, 2.4f);
                }
            }
            Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
            Tower.Now.Announce("He is bare now. Please look at his eye only.");
        }
        if (_age > 70)
        {
            Do(Does.Floats);
        }
    }

    // ---- his leaps

    private int Follows => IsAngry ? _leaps == 3 ? 40 : 22 : 52;
    private int Stands => IsAngry ? 24 : 30;   // so long the shadow stands still before he comes

    private void Hang(float lx, float ly)
    {
        _flat = -.24f;
        if (_age < Follows)
        {
            // the shadow goes where Link goes, a little behind him
            if (_age % 4 == 1)
            {
                (_dx, _dy) = Firm(_floor, lx, ly + 8);
            }
            _x += (_dx - _x) * .14f;
            _y += (_dy - _y) * .14f;
        }
        if (_age == Follows)
        {
            Game.Sound.PlayEffect(SoundEffect.Fall);
        }
        if (_age >= Follows + Stands)
        {
            Do(Does.Falls);
        }
    }

    // the nearest place where he sits on stone and not over a hole
    private static (float X, float Y) Firm(Floor floor, float x, float y)
    {
        var best = (X: Math.Clamp(x, LeastX, MostX), Y: Math.Clamp(y, LeastY, MostY));
        if (IsFirm(floor, best.X, best.Y))
        {
            return best;
        }
        float least = float.MaxValue;
        for (int k = 0; k < 32 * 25; k++)
        {
            float px = LeastX + k % 32 * 8, py = LeastY + k / 32 * 8, far = (px - x) * (px - x) + (py - y) * (py - y);
            if (far < least && py <= MostY && IsFirm(floor, px, py))
            {
                (least, best) = (far, (px, py));
            }
        }
        return best;
    }

    private static bool IsFirm(Floor floor, float x, float y)
    {
        bool On(float px, float py) => floor.Storey.M[((int)py >> 3) * 64 + ((int)px >> 3)] == Storey.Floor;
        return On(x - 22, y - 8) && On(x + 22, y - 8) && On(x, y - 16) && On(x, y);
    }

    private void Land(Floor floor)
    {
        _z = 0;
        (_dx, _dy) = (0, 0);
        _leaps--;
        Do(Does.Lands);
        Game.Sound.PlayEffect(SoundEffect.Crash);
        _wet.Add(new Wet { X = _x, Y = _y, W = 84 });
        if (BossArt.Meets(floor, _x, _y - 10, 30, 20))
        {
            BossArt.Strike(_body, floor, _x, _y - 10);
        }
        var stones = BossArt.Stones(floor);
        for (int k = 0; k < 10; k++)
        {
            float turn = k * MathF.Tau / 10;
            _shards.Add(new Shard { Look = k % 2 == 0 ? stones[k % 4] : Drop(3 + k % 3), X = _x + 26 * MathF.Cos(turn), Y = _y - 6 + 16 * MathF.Sin(turn), Dx = 1.4f * MathF.Cos(turn), Dy = .9f * MathF.Sin(turn), Dz = 1.6f + k % 3 * .5f, Lasts = 70 });
        }
        if (IsAngry)
        {
            // water flies from him, all round
            for (int k = 0; k < 8; k++)
            {
                float turn = (k + .5f) * MathF.Tau / 8;
                _shots.Add([Drop(9)], _x + 22 * MathF.Cos(turn), _y - 6 + 16 * MathF.Sin(turn), 4, 1.5f * MathF.Cos(turn), 1.5f * MathF.Sin(turn), 1.6f, 130, true);
            }
        }
        // the squares under him: they hold as long as he sits on them
        int most = IsAngry && _leaps > 0 ? 2 : 4, lasts = _leaps > 0 ? 54 : DizzyFor + 48, count = 0;
        float Far((int X, int Y) s) => MathF.Sqrt((s.X + 16 - _x) * (s.X + 16 - _x) + (s.Y + 16 - _y + 6) * (s.Y + 16 - _y + 6));
        var near = Squares().Where(s => Far(s) < 50).OrderBy(Far).ToArray();
        // (near an edge the outer ones have to go first, or a narrow strip would be left: so more than one round)
        for (int round = 0; round < 3; round++)
        {
            foreach (var (x, y) in near)
            {
                if (count < most && _boss.MayOpen(x, y))
                {
                    _boss.Open(x, y, lasts, 330);
                    count++;
                }
            }
        }
        Tower.Say($"floor {floor.Number}: he comes down at {(int)_x},{(int)_y}: {count} squares crack");
    }

    private static IEnumerable<(int X, int Y)> Squares()
    {
        for (int k = 0; k < 80; k++)
        {
            yield return (96 + k % 10 * 32, 208 + k / 10 * 32);
        }
    }

    // ---- the wet ball

    // down on the floor, a little back, and he trembles
    private void Wind(float lx, float ly)
    {
        _z = Math.Max(0, _z - 1.5f);
        _flat = .16f + .1f * MathF.Sin(_age * .7f);
        float dx = lx - _x, dy = ly - _y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        if (_age < 40)
        {
            _x = Math.Clamp(_x - .3f * dx / far, LeastX, MostX);
            _y = Math.Clamp(_y - .3f * dy / far, LeastY, MostY);
        }
        if (_age >= 54)
        {
            // (never straight along an edge: from side to side it would go for ever)
            float turn = MathF.Atan2(dy, dx);
            turn += MathF.Abs(MathF.Sin(turn * 2)) < .35f ? .3f : 0;
            (_dx, _dy) = (3.3f * MathF.Cos(turn), 3.3f * MathF.Sin(turn));
            Do(Does.Slides);
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
    }

    private void Slide(Floor floor)
    {
        _x += _dx;
        _y += _dy;
        bool side = _x < LeastX - 6 && _dx < 0 || _x > MostX + 6 && _dx > 0, end = _y < LeastY - 6 && _dy < 0 || _y > MostY + 6 && _dy > 0;
        if (side)
        {
            _dx = -_dx;
        }
        if (end)
        {
            _dy = -_dy;
        }
        if (side || end)
        {
            _flat = .3f;
            Game.Sound.PlayEffect(SoundEffect.Bonk);
        }
        // over a hole he skips
        int tile = ((int)_y - 8 >> 3) * 64 + ((int)_x >> 3);
        _z = floor.Storey.M[tile] == Storey.Floor ? Math.Max(0, _z - 1.2f) : Math.Min(14, _z + 3);
        _flat += (.12f - _flat) * .12f;
        (_dx, _dy) = (_dx * .9965f, _dy * .9965f);
        if (_age % 5 == 0 && _z == 0)
        {
            _wet.Add(new Wet { X = _x, Y = _y, W = 44 + _dice.Next(14) });
        }
        if (_age % 16 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.SmallSplash);
        }
        // (he does not come to rest over nothing)
        if (_age >= 230 && _z == 0 && IsFirm(floor, _x, _y))
        {
            (_dx, _dy) = (0, 0);
            Do(Does.Dizzy);
        }
    }

    // ---- his end

    // he swells, and bursts like a drop of water
    private void End(Floor floor)
    {
        const int lasts = 130;
        _z += (10 - _z) * .1f;
        _body.HitFlash = 16;
        _flat = .06f * MathF.Sin(_age * .8f);
        if (_age % 9 == 0 && _age < 84)
        {
            BossArt.Explode(_body, floor, _x - 8 + _dice.Next(-26, 27), _y - 34 + _dice.Next(-22, 23));
        }
        if (_age == 90)
        {
            Game.Sound.PlayEffect(SoundEffect.Whirlpool);
        }
        if (_age >= lasts)
        {
            for (int k = 0; k < 34; k++)
            {
                float turn = k * 2.4f, fast = .8f + k % 6 * .4f;
                _shards.Add(new Shard { Look = k % 5 == 0 && _art != null ? PuffLook(k) : Drop(3 + k % 5 * 2), X = _x, Y = _y - 6, Z = 26, Dx = fast * MathF.Cos(turn), Dy = fast * .7f * MathF.Sin(turn), Dz = 1.4f + k % 4 * .7f, Lasts = 90 });
            }
            _wet.Add(new Wet { X = _x, Y = _y - 4, W = 110 });
            Game.Sound.PlayEffect(SoundEffect.BigSplash);
            var ended = _ended;
            _ended = null;
            _body.Remove();
            _body = null;
            ended?.Invoke((int)_x, (int)_y - 4);
            return;
        }
        Move(floor);
    }

    // what is left of him still falls when he is gone
    public override void Frame(Floor floor, bool dying)
    {
        if (_body == null)
        {
            MoveShards(floor);
            _wet.RemoveAll(w => ++w.Age > 150);
        }
    }

    // ---- where the engine takes him to be, and what is touched

    // in the ring the puff that is nearest to Link; else his eye
    private void Move(Floor floor)
    {
        if (_does == Does.Ring)
        {
            if (_body.HitFlash == 0 || _gone[_near])
            {
                _near = Nearest(floor.LinkAt.X + 8, floor.LinkAt.Y + 12);
            }
            _body.HitBoxShape = HitBoxShape.Box20x21;
            _body.X = floor.ToWorldX((int)_puffs[_near].X - 8);
            _body.Y = floor.ToWorldY((int)_puffs[_near].Y - 10);
            _body.Z = 0;
        }
        else
        {
            _body.HitBoxShape = HitBoxShape.Box48x48;
            _body.X = floor.ToWorldX((int)_x - 8);
            _body.Y = floor.ToWorldY((int)_y - 34);
            _body.Z = _does == Does.Dizzy ? 0 : 255;
        }
        _body.RecoilTimer = 0;
        _body.IgnoresProjectiles = _body.Untouchable = _does is not (Does.Ring or Does.Dizzy);
    }

    private void Touch(Floor floor)
    {
        if (_does == Does.Dizzy || _does == Does.Ring && _cut == 0)
        {
            _body.CheckHitByLink();
        }
        if (_does == Does.Ring)
        {
            for (int k = 0; k < Puffs; k++)
            {
                if (!_gone[k] && BossArt.Meets(floor, _puffs[k].X, _puffs[k].Y, 5, 4))
                {
                    BossArt.Strike(_body, floor, _puffs[k].X, _puffs[k].Y);
                    return;
                }
            }
        }
        if (_does is not (Does.Dizzy or Does.Sleeps or Does.Sheds) && _z <= Hover + 6 && BossArt.Meets(floor, _x, _y - 16, 24, 14))
        {
            BossArt.Strike(_body, floor, _x, _y - 16);
        }
    }

    private void MoveShards(Floor floor)
    {
        foreach (var shard in _shards)
        {
            shard.Age++;
            shard.X += shard.Dx;
            shard.Y += shard.Dy;
            if (shard.Deep > 0)
            {
                shard.Deep += 1 + shard.Deep * .06f;
                continue;
            }
            shard.Z += shard.Dz;
            shard.Dz -= .15f;
            if (shard.Z > 0)
            {
                continue;
            }
            int tile = ((int)shard.Y + 4 >> 3) * 64 + ((int)shard.X >> 3);
            if ((uint)tile > 4095 || floor.Storey.M[tile] is not Storey.Floor)
            {
                // over the edge; against the hall's wall it bounces back
                if ((uint)tile <= 4095 && floor.Storey.M[tile] is not (Storey.Air or Storey.Pit))
                {
                    (shard.Z, shard.Dy) = (0, Math.Abs(shard.Dy));
                    continue;
                }
                shard.Deep = 1;
                continue;
            }
            shard.Z = 0;
            shard.Dz = shard.Dz < -1 ? -shard.Dz * .6f : 0;
            if (!shard.Keeps)
            {
                (shard.Dx, shard.Dy) = (shard.Dx * .6f, shard.Dy * .6f);
            }
        }
        _shards.RemoveAll(s => s.Deep > 170 || s.Age > s.Lasts);
    }

    // ---- his look

    private const uint Water = 0xffd8a860;   // 0xAABBGGRR
    private static readonly Dictionary<int, ModImage> s_drops = new();

    // a drop of water: dark rim, a light in it
    private static ModImage Drop(int size)
    {
        if (!s_drops.TryGetValue(size, out var drop))
        {
            var px = new uint[size * size];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = (k % size + .5f) / size * 2 - 1, dy = (k / size + .5f) / size * 2 - 1, far = dx * dx + dy * dy;
                float lx = dx + .35f, ly = dy + .35f;
                px[k] = far > 1.05f ? 0 : lx * lx + ly * ly < .12f ? 0xffffffff : far > .6f && size > 4 ? 0xff7c3c20 : dy > .2f ? 0xffc08040 : 0xfff0c070;
            }
            drop = s_drops[size] = new ModImage(size, size, px);
        }
        return drop;
    }

    private ModImage PuffLook(int k) => _big.Of(100 + s_puff[_clock / 7 + k & 7], 16, 16, () => [(0, 0, 0x0c00 | s_puff[_clock / 7 + k & 7])], 22, 22);

    public override void Draw(Floor floor)
    {
        if (_big == null || _body == null && _shards.Count == 0 && _wet.Count == 0)
        {
            return;
        }
        foreach (var wet in _wet)
        {
            BossBig.Spot(floor, wet.X, wet.Y - 2, wet.W, wet.W * 5 / 12, Math.Min(54, (150 - wet.Age) * 54 / 90), Water);
        }
        foreach (var shard in _shards)
        {
            float x = shard.X - shard.Look.Width / 2f, y = shard.Y + 4 - shard.Look.Height;
            if (shard.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(shard.Look.GetPixels(), shard.Look.Width, shard.Look.Height, x, y, shard.Deep, 1, Math.Min(180, (int)shard.Deep), 0xffb0a090));
            }
            else if (shard.Age < shard.Lasts - 30 || (shard.Age & 2) != 0)
            {
                BossBig.Spot(floor, shard.X, shard.Y + 3, shard.Look.Width, shard.Look.Width / 2, 90);
                Game.Graphics.DrawWorldStanding(shard.Look, 0, floor.ToWorldX((int)x), floor.ToWorldY((int)(y - shard.Z)), floor.ToWorldY((int)shard.Y + 6));
            }
        }
        _shots.Draw(floor);
        if (_body is not { Exists: true } || _body.Health == 0 && _does != Does.Dies)
        {
            return;
        }
        DrawShadow(floor);
        if (_does is Does.Sleeps or Does.Ring or Does.Sheds)
        {
            for (int k = 0; k < Puffs; k++)
            {
                if (_gone[k])
                {
                    continue;
                }
                var (x, y) = _puffs[k];
                float up = 5 + 2 * MathF.Sin(_clock * .1f + k * 2);
                int look = s_puff[_clock / 7 + k & 7];
                // (they pale as they shiver: they are about to come)
                bool pale = Warns && _age / 5 % 2 == 0;
                int word = pale ? 0x0400 : 0x0c00;
                var puff = _big.Of((pale ? 700 : 100) + look, 16, 16, () => [(0, 0, word | look)], 22, 22);
                BossBig.Spot(floor, x, y + 9, 18, 8, 90);
                Game.Graphics.DrawWorldStanding(puff, 0, floor.ToWorldX((int)MathF.Round(x) - 11), floor.ToWorldY((int)MathF.Round(y - up) - 12), floor.ToWorldY((int)y + 11));
            }
        }
        if (_z < Sky - 6)
        {
            DrawHim(floor);
        }
    }

    // where he is, or will come down: small and pale when he is high up, big and dark just before
    private void DrawShadow(Floor floor)
    {
        if (_does is Does.Hangs or Does.Falls or Does.Rises)
        {
            float t = _does switch { Does.Hangs => .25f + .6f * _age / (Follows + Stands), Does.Falls => .85f + .15f * _age / 14, _ => Math.Clamp(1 - _z / Sky, .25f, 1) };
            bool stands = _does == Does.Falls || _does == Does.Hangs && _age >= Follows;
            BossBig.Spot(floor, _x, _y - 4, (int)(76 * t), (int)(34 * t), (int)(60 + 90 * t));
            if (stands && _age / 4 % 2 == 0)
            {
                BossBig.Spot(floor, _x, _y - 4, (int)(76 * t) - 14, (int)(34 * t) - 8, 90, 0xff2838b0);   // (a red heart in it: it stands still now)
            }
            return;
        }
        BossBig.Spot(floor, _x, _y - 3, (int)(66 - _z * .5f), (int)(26 - _z * .2f), 110);
    }

    private void DrawHim(Floor floor)
    {
        int swell = s_swell[_clock / 5 % 9], threads = _z > 6 && _does != Does.Slides ? _clock / 8 % 2 + 1 : 0;
        int hit = _hurt > 0 ? _hurt >> 1 & 3 : 0;
        int colors = hit switch { 0 => IsAngry && _does != Does.Dies ? 1 : 6, 1 => 2, 2 => 4, _ => 1 };
        int key = 1000 + colors * 16 + swell * 3 + threads;
        (int X, int Y, int Word)[] Pieces()
        {
            int word = 0x100 | colors << 9, left = 0x80 + swell * 2, low = 0xa0 + swell * 2;
            var all = new List<(int, int, int)>();
            if (threads > 0)
            {
                all.Add((10, 28, word | 0xa8 | (threads == 2 ? 0x4000 : 0)));
            }
            all.AddRange([(2, 0, word | left), (18, 0, word | left | 0x4000), (2, 16, word | low), (18, 16, word | low | 0x4000)]);
            return all.ToArray();
        }
        float big = _does == Does.Dies && _age > 90 ? 2 + (_age - 90) * .022f : 2;
        int w = (int)(W * big * (1 + _flat)), h = (int)(H * big * (1 - _flat * .8f));
        var look = _big.Of(key, W, H, Pieces, w, h);
        w = look.Width;
        h = look.Height;
        float shake = _does == Does.Dies || _does == Does.Sheds ? _age / 2 % 2 * 2 - 1 : 0;
        // (32 of the sheet's lines are his body: its foot is what stands on the floor)
        float top = _y - _z - h * 31f / H, foot = _does == Does.Dies ? _y - 60 : _z > 60 ? _y + 40 : _y;
        Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)MathF.Round(_x + shake - w / 2f)), floor.ToWorldY((int)MathF.Round(top)), floor.ToWorldY((int)foot));
        if (_does == Does.Dizzy)
        {
            // stars go round his head
            for (int k = 0; k < 3; k++)
            {
                float turn = _age * .09f + k * MathF.Tau / 3;
                var star = Star(k == _age / 6 % 3);
                Game.Graphics.DrawWorldStanding(star, 0, floor.ToWorldX((int)(_x + 26 * MathF.Cos(turn)) - 3), floor.ToWorldY((int)(top - 2 + 7 * MathF.Sin(turn)) - 3), floor.ToWorldY((int)_y + (MathF.Sin(turn) > 0 ? 1 : -1)));
            }
        }
    }

    private static readonly ModImage[] s_stars = new ModImage[2];

    private static ModImage Star(bool light)
    {
        ref var star = ref s_stars[light ? 1 : 0];
        if (star == null)
        {
            var px = new uint[7 * 7];
            string[] rows = ["...o...", "..oxo..", "ooxxxoo", "oxxxxxo", ".oxxxo.", ".oxoxo.", ".oo.oo."];
            for (int k = 0; k < 49; k++)
            {
                px[k] = rows[k / 7][k % 7] switch { 'o' => 0xff104878, 'x' => light ? 0xffffffff : 0xff50d8f8, _ => 0 };
            }
            star = new ModImage(7, 7, px);
        }
        return star;
    }

    private static (int X, int Y) Feet(Floor floor) => (floor.LinkAt.X + 8, floor.LinkAt.Y + 16);

    // ---- for the robot

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor) => _body == null ? [] : [((int)_x - 8, (int)_y - 16)];

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_body == null || _does == Does.Sleeps || floor.LinkAt.Y < 210)
        {
            return (256, 400);   // (out of the hall)
        }
        if (_does == Does.Ring)
        {
            return _age % (Narrow + Shakes + WideFor) < Narrow || _wide > 90 ? ((int)_puffs[_near].X, (int)_puffs[_near].Y) : null;
        }
        return _does == Does.Dizzy && _age < DizzyFor - 12 ? ((int)_x, (int)_y - 16) : null;
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_body == null || _does == Does.Dizzy && _age < DizzyFor - 12 || floor.LinkAt.Y < 210)
        {
            yield break;
        }
        yield return _does switch
        {
            Does.Ring => ((int)_x, (int)_y - 14, _wide > 60 || Warns ? 74 : 40),
            Does.Slides => ((int)(_x + 14 * _dx), (int)(_y + 14 * _dy) - 10, 64),
            _ => ((int)_x, (int)_y - 10, 72),
        };
        if (_does == Does.Ring)
        {
            for (int k = 0; k < Puffs; k++)
            {
                if (!_gone[k])
                {
                    yield return ((int)_puffs[k].X, (int)_puffs[k].Y, 22);
                }
            }
        }
        foreach (var shot in _shots.Dangers)
        {
            yield return shot;
        }
    }
}
