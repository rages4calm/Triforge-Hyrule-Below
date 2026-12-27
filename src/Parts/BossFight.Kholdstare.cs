using Triforge.Api;

namespace HyruleBelow;

/// Kholdstare without his shell: an eye in a cloud of frost that glides over the platform. He stands still and stares, and
/// ice falls out of the sky onto places that a growing shadow tells before; it bursts into splinters and leaves the floor
/// frozen for some seconds, and near an edge that is the danger. After a third of the blows he is two eyes that turn round
/// each other, after two thirds three small ones, a triangle that closes round Link; each of these takes its own three
/// blows. Then ice that falls on ice breaks the stone. (The ice itself: BossFight.KholdstareIce.cs.)
/// Where he goes, his pictures (the game's own, in three sizes) and his blows are ours.
internal sealed partial class KholdstareFight : BossFight
{
    private const int One = 6, Two = 5, Each = 3;                             // blows: until he is two, until he is three, for each of the three
    private const int LeastX = 132, MostX = 380, LeastY = 246, MostY = 424;   // where one of them may glide

    // how the eye lies in the cloud, by the sixteen ways it can look: the game's own places, tiles and mirrors
    private static readonly int[] s_eyeX = [8, 7, 4, 2, 0, -2, -4, -7, -8, -7, -4, -2, 0, 2, 4, 7];
    private static readonly int[] s_eyeY = [0, 2, 4, 7, 8, 7, 4, 2, 0, -2, -4, -7, -8, -7, -4, -2];
    private static readonly int[] s_eyeTile = [0xac, 0xac, 0xaa, 0x8c, 0x8c, 0x8c, 0xaa, 0xac, 0xac, 0xaa, 0xaa, 0x8c, 0x8c, 0x8c, 0xaa, 0xac];
    private static readonly int[] s_eyeMirror = [0x40, 0x40, 0x40, 0, 0, 0, 0, 0, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0xc0, 0xc0];

    private enum Does { Sleeps, Glides, Stares, Rushes, Splits, Turns, Dies }

    private sealed class Eye { public float X, Y, Size; public int Place, Left, Hurt, Look = 4; public bool Gone; }

    private readonly List<Eye> _eyes = new();
    private readonly Random _dice = new();
    private Sprite _body;
    private Boss _boss;
    private Floor _floor;
    private BossArt _art;
    private BossBig _big;
    private Eye _near;                                                        // the one the engine takes him to be: the nearest to Link
    private Does _does;
    private Action<int, int> _ended;
    private float _x, _y, _dx, _dy, _toX, _toY, _turn, _wide;                 // the middle of them all, where it goes, their figure
    private int _age, _clock, _wounds, _glides, _parts, _safe;

    public override int[] Floors => [80];
    public override string Name => "Kholdstare";
    public override SpriteId Id => SpriteId.Kholdstare;
    public override int Room => 222;
    public override (int X, int Y, int Subtype)[] Places => [(15, 20, 0)];
    public override int BlowsOn(int floor) => One + Two + 3 * Each;
    public override bool BreaksTheFloor => false;   // (the ice does it, at the end)
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 80. Somebody left the ice box open." : null;

    private int PartsAt(int wounds) => wounds < One ? 1 : wounds < One + Two ? 2 : 3;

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
        _parts = PartsAt(_wounds);
        (_x, _y, _toX, _toY, _wide, _does) = (256, 330, 256, 330, _parts == 1 ? 0 : 60, Does.Sleeps);
        Game.Sprites[Id].HurtLike = Bestiary.PlainNumbers;
        _body.Health = 100;
        _body.SwordClinks = _body.Invincible = false;
        _body.HasShadow = false;
        _body.Behavior = Behavior.From(_ => Act(floor));
        Divide();
        foreach (var eye in _eyes)
        {
            (eye.X, eye.Y) = PlaceOf(eye);
        }
        Move(floor);
    }

    public override void End()
    {
        Game.Sprites[Id].HurtLike = Id;
        Thaw();
        _eyes.Clear();
        (_body, _boss, _floor, _near, _ended) = (null, null, null, null, null);
        (_dx, _dy, _turn, _age, _clock, _glides, _safe) = (0, 0, 0, 0, 0, 0, 0);
    }

    // as many eyes as he has now; all come out of the one that was hit
    private void Divide()
    {
        var from = _near;
        _eyes.Clear();
        int left = BlowsOn(0) - _wounds;
        for (int k = 0; k < _parts; k++)
        {
            var eye = new Eye { X = from?.X ?? _x, Y = from?.Y ?? _y, Place = k, Size = _parts switch { 1 => 68, 2 => 52, _ => 38 } };
            if (_parts == 3)
            {
                eye.Left = Math.Min(Each, left);
                left -= eye.Left;
                eye.Gone = eye.Left == 0;
            }
            _eyes.Add(eye);
        }
        _near = _eyes.First(e => !e.Gone);
    }

    private int Living => _eyes.Count(e => !e.Gone);
    private bool IsLast => _parts == 3 && Living == 1;
    private bool IsAlone => _parts == 1 || IsLast;

    public override int Count(Floor floor, Sprite foe, DamageArgs blow)
    {
        if (_does is Does.Sleeps or Does.Splits or Does.Dies || _near is not { Gone: false })
        {
            return 0;
        }
        // (one blow never goes over the line where he divides)
        int most = _parts switch { 1 => One - _wounds, 2 => One + Two - _wounds, _ => _near.Left };
        return Math.Min(base.Count(floor, foe, blow), most);
    }

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        int took = BlowsOn(floor.Number) - left - _wounds;
        _wounds += took;
        _near.Hurt = 20;
        Sparkle(_near.X, _near.Y, 8);
        // (he glides off a little, away from the sword)
        var (lx, ly) = Feet(floor);
        float dx = _near.X - lx, dy = _near.Y - ly, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        (_dx, _dy) = (_dx * .4f + 1.7f * dx / far, _dy * .4f + 1.7f * dy / far);
        if (_parts == 3)
        {
            _near.Left -= took;
            if (_near.Left <= 0)
            {
                _near.Gone = true;
                Burst(_near.X, _near.Y, 16);
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                Tower.Say($"floor {floor.Number}: an eye bursts, {Living} are left");
                if (IsLast && _eyes.Find(e => !e.Gone) is { } last)
                {
                    // (alone there is no figure: it goes its own way, and fast)
                    (_x, _y, _dx, _dy, _wide, _near) = (last.X, last.Y, 0, 0, 0, last);
                    Do(Does.Stares);
                }
            }
        }
        else if (PartsAt(_wounds) > _parts)
        {
            _parts++;
            Do(Does.Splits);
            Game.Sound.PlayEffect(SoundEffect.MagicSplit);
        }
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        Engine.FixExplosions();
        _ended = gone;
        _body.Untouchable = _body.IgnoresProjectiles = true;
        _falls.Clear();
        _shots.Clear();
        foreach (var eye in _eyes.Where(e => e != _near))
        {
            eye.Gone = true;
        }
        Do(Does.Dies);
        Game.Sound.PlayEffect(SoundEffect.IceRod);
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
        _safe = Math.Max(0, _safe - 1);
        MoveIce(floor);
        var (lx, ly) = Feet(floor);
        bool isOut = floor.LinkAt.Y > 194;
        switch (_does)
        {
            case Does.Sleeps when isOut && _age > 40:
                Next(floor, lx, ly);
                break;
            case Does.Glides:
                Steer(_toX, _toY, _parts == 2 ? 1.25f : IsLast ? 2 : 1.5f, .035f);
                if (_age > 170 || _age > 40 && Far(_x, _y, _toX, _toY) < 26)
                {
                    Next(floor, lx, ly);
                }
                break;
            case Does.Stares:
                (_dx, _dy) = (_dx * .93f, _dy * .93f);
                if (_age == 16)
                {
                    Call(floor, lx, ly);
                }
                if (_age > (_parts == 1 ? 104 : IsLast ? 70 : 80))
                {
                    Next(floor, lx, ly);
                }
                break;
            case Does.Rushes:
                Rush(lx, ly);
                break;
            case Does.Turns:
                Turn(floor, lx, ly, isOut);
                break;
            case Does.Splits:
                Split();
                break;
            case Does.Dies:
                Freeze(floor);
                return;
        }
        _x = Math.Clamp(_x + _dx, LeastX, MostX);
        _y = Math.Clamp(_y + _dy, LeastY, MostY);
        MoveEyes(lx, ly);
        Move(floor);
        Touch(floor);
    }

    private void Steer(float x, float y, float speed, float soft)
    {
        float far = Math.Max(1, Far(_x, _y, x, y)), fast = speed * Math.Min(1, far / 40);
        _dx += ((x - _x) / far * fast - _dx) * soft;
        _dy += ((y - _y) / far * fast - _dy) * soft;
    }

    // glide, glide, stare; now and then straight at Link
    private void Next(Floor floor, float lx, float ly)
    {
        if (_parts == 3 && !IsLast)
        {
            Do(Does.Turns);
            return;
        }
        if (floor.LinkAt.Y <= 194)
        {
            (_toX, _toY) = (256, 340);   // (Link is in the hall: he waits in the middle)
            Do(Does.Glides);
            return;
        }
        _glides++;
        if (_glides % 5 == 4 && IsAlone)
        {
            Do(Does.Rushes);
            Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
            return;
        }
        if (_glides % 5 is 2 or 0 || _parts == 2 && _glides % 2 == 0)
        {
            Do(Does.Stares);
            return;
        }
        // past Link to the other side, never to where he stands
        float way = MathF.Atan2(ly - _y, lx - _x) + (_dice.NextSingle() - .5f) * 1.5f, far = Far(_x, _y, lx, ly) + 60 + 50 * _dice.NextSingle();
        _toX = Math.Clamp(_x + far * MathF.Cos(way), LeastX, MostX);
        _toY = Math.Clamp(_y + far * MathF.Sin(way), LeastY, MostY);
        if (Far(_x, _y, _toX, _toY) < 60)
        {
            (_toX, _toY) = (512 - _x, 670 - _y);
        }
        Do(Does.Glides);
    }

    // he draws back and shivers, then he comes
    private void Rush(float lx, float ly)
    {
        if (_age < 40)
        {
            float far = Math.Max(1, Far(_x, _y, lx, ly));
            (_dx, _dy) = (-.5f * (lx - _x) / far, -.5f * (ly - _y) / far);
        }
        else if (_age == 40)
        {
            float far = Math.Max(1, Far(_x, _y, lx, ly));
            (_dx, _dy) = (3.4f * (lx - _x) / far, 3.4f * (ly - _y) / far);
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        else if (_age > 74)
        {
            (_dx, _dy) = (_dx * .93f, _dy * .93f);
        }
        if (_age > 118)
        {
            Do(Does.Stares);
        }
    }

    // ---- two and three

    private const int Opens = 190, Shivers = 44, Closes = 150;   // the triangle's time

    private bool Warns => _does == Does.Rushes && _age < 40 || _does == Does.Turns && _age % (Opens + Shivers + Closes) is >= Opens and < Opens + Shivers;

    // the triangle: wide, with ice falling into it, then it closes round the place where Link is
    private void Turn(Floor floor, float lx, float ly, bool isOut)
    {
        int t = _age % (Opens + Shivers + Closes), living = Living;
        float quick = 1 + .22f * (3 - living);
        if (t < Opens)
        {
            _wide += ((living == 3 ? 104 : 80) - _wide) * .04f;
            Steer(isOut ? lx : 256, isOut ? ly - 6 : 330, .8f * quick, .04f);
            if (isOut && (t == 40 || t == 120))
            {
                Call(floor, lx, ly);
            }
        }
        else if (t < Opens + Shivers)
        {
            _wide += ((living == 3 ? 112 : 88) - _wide) * .1f;
            (_dx, _dy) = (_dx * .85f, _dy * .85f);
            if (t == Opens)
            {
                Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
            }
        }
        else
        {
            float s = (t - Opens - Shivers) / (float)Closes;
            _wide = (living == 3 ? 112 : 88) - (living == 3 ? 84 : 58) * MathF.Pow(MathF.Sin(MathF.PI * s), .8f);
            (_dx, _dy) = (_dx * .9f, _dy * .9f);
        }
        _turn += (t < Opens ? .017f : t < Opens + Shivers ? .006f : .034f) * quick;
    }

    // he trembles, then they fly apart
    private void Split()
    {
        (_dx, _dy) = (_dx * .9f, _dy * .9f);
        if (_age % 5 == 0)
        {
            Sparkle(_near.X, _near.Y, 3);
        }
        if (_age != 46)
        {
            if (_age > 100)
            {
                Do(_parts == 3 && !IsLast ? Does.Turns : Does.Glides);
            }
            return;
        }
        (_x, _y) = (_near.X, _near.Y);
        Burst(_x, _y, 22);
        Divide();
        _wide = 20;
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        if (_parts == 2)
        {
            Tower.Now.Announce("Two of them now. The bill stays the same.");
        }
    }

    // where one of them belongs in the figure
    private (float X, float Y) PlaceOf(Eye eye)
    {
        if (IsAlone)
        {
            return (_x, _y);
        }
        float turn = _turn + eye.Place * MathF.Tau / _parts;
        return (_x + _wide * MathF.Cos(turn), _y + _wide * .82f * MathF.Sin(turn));
    }

    private void MoveEyes(float lx, float ly)
    {
        if (_parts == 2 && _does is not Does.Splits)
        {
            // (they swing out and in, and turn faster when they are near each other)
            _wide += (62 + 26 * MathF.Sin(_clock * .021f) - _wide) * .05f;
            _turn += 1.5f / Math.Max(30, _wide);
        }
        else if (_does == Does.Splits && _age > 46)
        {
            _wide += ((_parts == 2 ? 62 : 112) - _wide) * .06f;
            _turn += .02f;
        }
        foreach (var eye in _eyes)
        {
            var (x, y) = PlaceOf(eye);
            float soft = IsAlone ? 1 : .16f;
            eye.X += (x - eye.X) * soft;
            eye.Y += (y - eye.Y) * soft;
            eye.Hurt = Math.Max(0, eye.Hurt - 1);
            int look = (int)MathF.Round(MathF.Atan2(ly - 6 - eye.Y, lx - eye.X) / MathF.Tau * 16) & 15;
            // (the look follows step by step, as in the game)
            int off = (look - eye.Look + 24) % 16 - 8;
            if (_clock % 3 == 0 && off != 0)
            {
                eye.Look = eye.Look + Math.Sign(off) & 15;
            }
            if (!eye.Gone && (_clock + eye.Place) % 3 == 0)
            {
                Mist(eye.X + (_dice.NextSingle() - .5f) * eye.Size * .8f, eye.Y + (_dice.NextSingle() - .2f) * eye.Size * .6f, eye.Size * (.2f + .2f * _dice.NextSingle()));
            }
        }
    }

    // ---- his end: he freezes himself, stands there as a block of ice, and falls to pieces

    private void Freeze(Floor floor)
    {
        const int lasts = 128;
        _near.Hurt = 0;
        if (_age == 1)
        {
            Thaw();
        }
        if (_age is 40 or 64 or 84 or 100)
        {
            Sparkle(_near.X, _near.Y, 7);
            Game.Sound.PlayEffect(SoundEffect.Tink);
        }
        if (_age < lasts)
        {
            Move(floor);
            return;
        }
        Burst(_near.X, _near.Y, 40);
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        Game.Sound.PlayEffect(SoundEffect.BossDefeated);
        var (x, y) = (_near.X, _near.Y);
        _near.Gone = true;
        var ended = _ended;
        _ended = null;
        _body.Remove();
        _body = null;
        ended?.Invoke((int)x, (int)y + 10);
    }

    // what is left of him still flies when he is gone
    public override void Frame(Floor floor, bool dying)
    {
        if (_body == null && _boss != null)
        {
            MoveIce(floor);
        }
    }

    // ---- where the engine takes him to be, and what is touched

    private void Move(Floor floor)
    {
        var (lx, ly) = Feet(floor);
        // (a sword's blow counts some frames after it struck: until then it stays with the same one)
        if (_does != Does.Dies && (_near.Gone || _body.HitFlash == 0))
        {
            _near = _eyes.Where(e => !e.Gone).MinBy(e => Far(e.X, e.Y, lx, ly - 6)) ?? _near;
        }
        _body.HitBoxShape = _parts == 1 ? HitBoxShape.Box48x48 : HitBoxShape.Box32x40B;
        _body.X = floor.ToWorldX((int)_near.X - 8);
        _body.Y = floor.ToWorldY((int)_near.Y - (_parts == 1 ? 8 : 12));
        _body.Z = 0;
        _body.RecoilTimer = 0;
        _body.Untouchable = _body.IgnoresProjectiles = _does is Does.Sleeps or Does.Splits or Does.Dies;
    }

    private void Touch(Floor floor)
    {
        if (_does is Does.Sleeps or Does.Splits)
        {
            return;
        }
        _body.CheckHitByLink();
        foreach (var eye in _eyes)
        {
            float reach = eye.Size * .27f;
            if (!eye.Gone && eye.Hurt == 0 && BossArt.Meets(floor, eye.X, eye.Y, reach, reach))
            {
                BossArt.Strike(_body, floor, eye.X, eye.Y);
                return;
            }
        }
    }

    // ---- his look

    public override void Draw(Floor floor)
    {
        if (_big == null || _boss == null)
        {
            return;
        }
        DrawIce(floor);
        if (_body is not { Exists: true } || _body.Health == 0 && _does != Does.Dies)
        {
            return;
        }
        foreach (var eye in _eyes)
        {
            if (!eye.Gone)
            {
                DrawEye(floor, eye);
            }
        }
    }

    private void DrawEye(Floor floor, Eye eye)
    {
        bool ends = _does == Does.Dies;
        float shake = Warns || _does == Does.Splits && _age < 46 || ends && _age > 60 ? _age / 2 % 2 * 2 - 1 : 0, bob = ends ? 0 : 2.5f * MathF.Sin(_clock * .07f + eye.Place * 2);
        int breath = ends ? 0 : _clock / 10 % 4, size = (int)eye.Size;
        // blue as his ice; red in the eye when he is about to come; hit: his colours go round
        int cloud = eye.Hurt > 0 ? (eye.Hurt >> 1 & 3) switch { 0 => 2, 1 => 6, 2 => 1, _ => 4 } : 2, iris = Warns && _age / 4 % 2 == 0 ? 1 : cloud == 2 ? 2 : cloud;
        int tile = breath < 2 ? 0x80 : 0x84, near = breath is 1 or 2 ? 1 : 0;
        (int, int, int)[] Cloud()
        {
            int word = 0x100 | cloud << 9 | tile;
            return [(near, near, word), (16 - near, near, word + 2), (near, 16 - near, word + 0x20), (16 - near, 16 - near, word + 0x22)];
        }
        var look = _big.Of(1000 + cloud * 8 + breath, 32, 32, Cloud, size, size);
        float x = eye.X + shake, y = eye.Y + bob;
        int foot = floor.ToWorldY((int)(eye.Y + eye.Size * .4f));
        BossBig.Spot(floor, eye.X, eye.Y + eye.Size * .5f + 7, (int)(eye.Size * .8f), (int)(eye.Size * .3f), 90);
        Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)MathF.Round(x - look.Width / 2f)), floor.ToWorldY((int)MathF.Round(y - look.Height / 2f)), foot);
        int eyeWord = (s_eyeMirror[eye.Look] | 1) << 8 | iris << 9 | s_eyeTile[eye.Look];
        var ball = _big.Of(eyeWord, 16, 16, () => [(0, 0, eyeWord)], size / 2, size / 2);
        float grown = eye.Size / 32;
        if (ends)
        {
            DrawBlock(floor, x, y, eye.Size, foot + 1, false);
        }
        Game.Graphics.DrawWorldStanding(ball, 0, floor.ToWorldX((int)MathF.Round(x + s_eyeX[eye.Look] * grown * .8f - ball.Width / 2f)), floor.ToWorldY((int)MathF.Round(y + s_eyeY[eye.Look] * grown * .8f - ball.Height / 2f)), ends ? foot + 2 : foot);
        if (ends)
        {
            DrawBlock(floor, x, y, eye.Size, foot + 3, true);
        }
    }

    private static (int X, int Y) Feet(Floor floor) => (floor.LinkAt.X + 8, floor.LinkAt.Y + 16);

    private static float Far(float x, float y, float toX, float toY) => MathF.Sqrt((x - toX) * (x - toX) + (y - toY) * (y - toY));

    // ---- for the robot

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor) => _eyes.Where(e => !e.Gone).Select(e => ((int)e.X - 8, (int)e.Y - 8));

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_body == null || _does == Does.Sleeps || floor.LinkAt.Y < 210)
        {
            return (256, 400);   // (out of the hall)
        }
        // (at the side of him that is turned to Link)
        var (lx, ly) = Feet(floor);
        float far = Math.Max(1, Far(_near.X, _near.Y, lx, ly)), at = _near.Size * .24f / far;
        return _does == Does.Splits || Warns ? null : ((int)(_near.X + (lx - _near.X) * at), (int)(_near.Y + 4 + (ly - _near.Y) * at));
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_body == null || floor.LinkAt.Y < 210)
        {
            yield break;
        }
        foreach (var fall in _falls)
        {
            yield return ((int)fall.X, (int)fall.Y, 30);
        }
        foreach (var eye in _eyes.Where(e => !e.Gone))
        {
            yield return ((int)(eye.X + 8 * _dx), (int)(eye.Y + 8 * _dy), (int)(eye.Size * .27f) + (_does == Does.Rushes ? 40 : 14));
        }
        foreach (var shot in _shots.Dangers)
        {
            yield return shot;
        }
    }
}
