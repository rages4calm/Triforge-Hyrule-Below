using Triforge.Api;

namespace HyruleBelow;

/// Vitreous: one big eye. First he sits in his slime and looks at Link, and the sword only makes a squelch. Small eyes climb
/// out of the slime and hop at Link; one that is struck flies away in the direction of the blow: into the big one, and that
/// is a blow for him. Lightning comes down in lanes that are marked before. When half of his blows is done the slime
/// runs off over the edges, and he hops at Link himself: each landing shakes a square of the rim loose for good, and after
/// some hops he has to rest. Now the sword counts. At last he also rolls.
/// He is drawn by our own code (BossFight.VitreousArt.cs): the game's one cannot look everywhere and cannot roll.
internal sealed partial class VitreousFight : BossFight
{
    private const int Sits = 10;                       // blows he takes in his slime
    private const int Free = 12;                       // and those afterwards
    private const int PoolX = 256, PoolY = 344;       // the slime's middle
    private const float PoolWide = 64, PoolHigh = 42;
    private const int Lane = 20;                      // half of a lane's width
    private const int Marked = 66, Burns = 30;        // so long a lane is marked, so long it burns
    private const int MostGone = 20;                  // squares of the rim he takes at most

    private enum Does { Waits, Sits, Drains, Rests, Bends, Jumps, Winds, Rolls, Dies }
    private enum Small { Climbs, Rests, Hops, Flies, Falls }

    private sealed class Eye
    {
        public Small Does;
        public float X, Y, Z, FromX, FromY, ToX, ToY, Dx, Dy, Deep;
        public int Age, Lasts, Hops;
        public readonly Ball Ball = new(8);
    }

    private readonly List<Eye> _eyes = new();
    private readonly List<int> _lanes = new();
    private readonly FightMotes _motes = new();
    private readonly Dice _dice = new();
    private readonly Ball _ball = new(27);
    private Boss _boss;
    private Sprite _body;
    private Action<int, int> _gone;
    private Does _does;
    private float _x, _y, _z, _fromX, _fromY, _toX, _toY, _dx, _dy;   // his foot on the floor
    private int _age, _lasts, _all, _left, _hits, _hop, _next, _bolt, _until, _squelch, _hurt, _taken;
    private bool _burned, _rolled;
    private (int X, int Y) _was;

    public override int[] Floors => [90];
    public override string Name => "Vitreous";
    public override SpriteId Id => SpriteId.Vitreous;
    public override int Room => 144;
    public override (int X, int Y, int Subtype)[] Places => [(15, 20, 0)];
    public override int BlowsOn(int floor) => Sits + Free;
    public override bool BreaksTheFloor => false;     // (he does it himself)
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 90. Somebody has an eye on you." : null;

    // (the game puts thirteen small eyes round him: ours are others)
    public override bool IsHis(Sprite foe) => foe.GameType == Id;

    private bool InSlime => _does is Does.Waits or Does.Sits && _left > Free;
    private bool IsAngry => _left * 3 <= _all;

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        _boss = boss;
        _body = Game.Actors.Sprites.FirstOrDefault(IsHis);
        if (_body == null)
        {
            return;
        }
        foreach (var other in Game.Actors.Sprites.Where(s => s.Exists && s.GameType == SpriteId.VitreousEye).ToArray())
        {
            other.Remove();
        }
        _all = BlowsOn(floor.Number);
        _left = _all - floor.Record.Wounds;
        (_x, _y, _does) = (PoolX, PoolY + (_left > Free ? 4 : 0), Does.Waits);
        (_next, _until) = (60, 330);
        foreach (var ball in _peeping)
        {
            ball.Look(0, .4f, .8f, 9);
        }
        _body.Health = 100;
        _body.HitBoxShape = (HitBoxShape)2;           // (16 x 16)
        Game.Sprites[Id].HurtLike = Bestiary.PlainNumbers;
        _body.SwordClinks = false;
        _body.Invincible = false;
        _body.Behavior = FightTools.Turns(() => Act(floor));
        Move(floor);
    }

    public override void End()
    {
        Game.Sprites[Id].HurtLike = Id;
        _eyes.Clear();
        _lanes.Clear();
        _motes.Clear();
        _drops.Clear();
        (_boss, _body, _gone) = (null, null, null);
        (_age, _z, _hits, _hop, _bolt, _squelch, _hurt, _taken, _spilled) = (0, 0, 0, 0, 0, 0, 0, 0, 0);
        _rolled = false;
        _ball.Look(0, 0, 1, 9);
    }

    // ---- his blows

    public override int Count(Floor floor, Sprite foe, DamageArgs blow) => _does is Does.Rests or Does.Bends && _hits < 2 ? Math.Min(1, base.Count(floor, foe, blow)) : 0;

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        _left = left;
        _hits++;
        Hurt();
        if (_hits >= 2)
        {
            _lasts = Math.Min(_lasts, _age + 14);     // (he does not wait to be hit again)
        }
    }

    private void Hurt()
    {
        _hurt = 26;
        Splash(_x, _y, 22, 12);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        _gone = gone;
        Do(Does.Dies, 150);
        _lanes.Clear();
        _z = 0;
        _body.Untouchable = _body.IgnoresProjectiles = true;
    }

    private void Do(Does what, int lasts) => (_does, _age, _lasts) = (what, 0, lasts);

    // ---- what he does (in the engine's own turn of him)

    private void Act(Floor floor)
    {
        if (Tower.Now.Here != floor || _boss == null || _body is not { Exists: true })
        {
            return;
        }
        _age++;
        _hurt = Math.Max(0, _hurt - 1);
        _squelch = Math.Max(0, _squelch - 1);
        var (lx, ly) = FightTools.Feet(floor);
        Eyes(floor);
        if (_body == null || _does == Does.Dies)
        {
            Fall(floor);
            return;
        }
        if (_does is not (Does.Rolls or Does.Winds))
        {
            float dx = lx - _x, dy = ly - _y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), side = Math.Min(1, far / 50) * .8f;
            // (tired he sees double)
            bool dizzy = _does == Does.Rests && _lasts > 60;
            _ball.Look(dizzy ? .5f * MathF.Cos(_age * .16f) : dx / far * side, dizzy ? .4f * MathF.Sin(_age * .16f) : dy / far * side, .62f, .09f);
        }
        switch (_does)
        {
            case Does.Waits when ly > 230 && _age > 40:
                if (_left > Free)
                {
                    Do(Does.Sits, 0);
                }
                else
                {
                    Do(Does.Rests, 30);
                }
                break;
            case Does.Sits:
                Sit(floor);
                break;
            case Does.Drains when _age >= _lasts:
                Do(Does.Rests, 20);
                break;
            case Does.Rests when _age >= _lasts:
                Rest(floor);
                break;
            case Does.Bends when _age >= _lasts:
                Jump(floor);
                break;
            case Does.Jumps:
                Fly(floor);
                break;
            case Does.Winds:
                Wind(floor);
                break;
            case Does.Rolls:
                Roll(floor);
                break;
        }
        Move(floor);
        Touch(floor);
    }

    // in his slime: small eyes, and now and then the lightning
    private void Sit(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        if (_left <= Free)
        {
            Do(Does.Drains, 130);
            _lanes.Clear();
            foreach (var eye in _eyes.Where(e => e.Does == Small.Climbs).ToArray())
            {
                _eyes.Remove(eye);
            }
            Game.Sound.PlayEffect(SoundEffect.WaterDrain);
            Tower.Now.Announce("Please excuse the mess.");
            return;
        }
        if (ly < 200)
        {
            return;
        }
        if (--_next <= 0 && _eyes.Count < 3)
        {
            _next = _left > Free + Sits / 2 ? 190 : 150;
            float way = MathF.Atan2(ly - PoolY, lx - PoolX) + (_dice.NextSingle() - .5f) * 3.4f;
            _eyes.Add(new Eye { X = PoolX + (PoolWide + 3) * MathF.Cos(way), Y = PoolY + (PoolHigh + 6) * MathF.Sin(way), Lasts = 40 });
            Game.Sound.PlayEffect(SoundEffect.SwampWade);
        }
        if (_bolt == 0 && --_until <= 0)
        {
            // one lane where Link is, two beside it
            _bolt = 1;
            _burned = false;
            _lanes.Add(Math.Clamp(lx, 96 + Lane, 416 - Lane));
            for (int k = 0; k < 40 && _lanes.Count < (_left > Free + Sits / 2 ? 3 : 4); k++)
            {
                int x = _dice.Next(96 + Lane, 416 - Lane);
                if (_lanes.TrueForAll(l => Math.Abs(l - x) > 2 * Lane + 32))
                {
                    _lanes.Add(x);
                }
            }
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
        }
        if (_bolt == 0)
        {
            return;
        }
        _bolt++;
        if (_bolt == Marked)
        {
            Game.Sound.PlayEffect(SoundEffect.Thunder);
            Game.Sound.PlayEffect(SoundEffect.Zap);
            Tower.Now.Part<Outside>().Strike(Tower.Now.View.CamX, Tower.Now.View.CamY + 200);
        }
        if (_bolt > Marked + 2 && _bolt < Marked + Burns - 8 && !_burned && Game.Link.Blinking == 0 && _lanes.Exists(l => Math.Abs(l - lx) < Lane + 3) && ly > 208)
        {
            _burned = true;
            Game.Link.Damage(8);   // (how much it is, Foes says)
        }
        if (_bolt >= Marked + Burns)
        {
            _lanes.Clear();
            _bolt = 0;
            _until = 250 + _dice.Next(120);
        }
    }

    // ---- free

    private void Rest(Floor floor)
    {
        // is Link in the hall, he goes back to the middle and waits there: the door stays free
        if (floor.LinkAt.Y < 206 && FightTools.Far(_x, _y, PoolX, PoolY) < 60)
        {
            return;
        }
        if (_lasts > 60)
        {
            (_hop, _rolled) = (0, false);   // (rested)
        }
        _hits = 0;
        if (IsAngry && !_rolled && _hop == 2)
        {
            _rolled = true;
            Do(Does.Winds, 36);
            Game.Sound.PlayEffect(SoundEffect.Spin);
            return;
        }
        Do(Does.Bends, IsAngry ? 14 : 20);
    }

    private void Jump(Floor floor)
    {
        var (lx, ly) = floor.LinkAt.Y < 206 ? (PoolX, PoolY) : FightTools.Feet(floor);
        float far = Math.Max(1, FightTools.Far(lx, ly, _x, _y)), way = Math.Min(far, 150) / far;
        (_fromX, _fromY) = (_x, _y);
        (_toX, _toY) = Carried(floor, _x + (lx - _x) * way, _y + (ly - _y) * way);
        Do(Does.Jumps, IsAngry ? 42 : 54);
        Splash(_x, _y, 4, 6);
        Game.Sound.PlayEffect(SoundEffect.BigFlap);
    }

    // the nearest place that carries him with all of his foot
    private static (float X, float Y) Carried(Floor floor, float x, float y)
    {
        (x, y) = (Math.Clamp(x, 116, 396), Math.Clamp(y, Math.Abs(x - 256) < 70 ? 270 : 240, 448));
        for (int k = 0; k < 60 && !Carries(floor, x, y); k++)
        {
            float dx = PoolX - x, dy = PoolY - y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            (x, y) = (x + 4 * dx / far, y + 4 * dy / far);
        }
        return (x, y);
    }

    private static bool Carries(Floor floor, float x, float y) =>
        FightTools.IsFloor(floor, x - 20, y - 6) && FightTools.IsFloor(floor, x + 20, y - 6) && FightTools.IsFloor(floor, x - 20, y + 6) && FightTools.IsFloor(floor, x + 20, y + 6) && y > 226;

    private void Fly(Floor floor)
    {
        float t = Math.Min(1, _age / (float)_lasts);
        (_x, _y, _z) = (_fromX + (_toX - _fromX) * t, _fromY + (_toY - _fromY) * t, 4 * 66 * t * (1 - t));
        if (t < 1)
        {
            return;
        }
        _z = 0;
        _hop++;
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Splash(_x, _y, 4, 8);
        for (int k = 0; k < 8; k++)
        {
            float turn = k * MathF.Tau / 8 + .3f;
            _motes.Add(_x + 18 * MathF.Cos(turn), _y + 8 * MathF.Sin(turn), 2, 1.2f * MathF.Cos(turn), .8f * MathF.Sin(turn), 1.5f, 40, 4, 0xff8c8896, 0xff403c48, true);
        }
        if (_taken < MostGone)
        {
            Shake();
        }
        if (BossArt.Meets(floor, _x, _y - 4, 17, 9))
        {
            BossArt.Strike(_body, floor, _x, _y - 4);
        }
        Do(Does.Rests, _hop >= 3 ? IsAngry ? 88 : 100 : 12);
    }

    // the nearest square of the outermost row: the platform gets smaller, but it gets no holes
    private void Shake()
    {
        var row = new List<(int X, int Y)>();
        for (int k = 0; k < 80; k++)
        {
            int x = 96 + k % 10 * 32, y = 208 + k / 10 * 32;
            if (x is 96 or 384 || y is 208 or 432)
            {
                row.Add((x, y));
            }
        }
        foreach (var (x, y) in row.Where(s => _boss.IsThere(s.X, s.Y)).OrderBy(s => FightTools.Far(s.X + 16, s.Y + 16, _x, _y)))
        {
            if (_boss.CrackRim(x + 16, y + 16, 1, 46, 8) > 0)
            {
                _taken++;
                return;
            }
        }
    }

    // he turns on the spot, faster and faster; then he comes
    private void Wind(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        if (_age < _lasts - 12)
        {
            float far = Math.Max(1, FightTools.Far(lx, ly, _x, _y));
            (_dx, _dy) = ((lx - _x) / far, (ly - _y) / far);
        }
        _ball.Roll(_dx, _dy, _age * .012f);
        if (_age % 5 == 0)
        {
            _motes.Add(_x - 14 * _dx, _y - 8 * _dy, 2, -1.4f * _dx, -1.2f * _dy, .8f, 22, 4, 0xffa0d8b0, 0xff508060);
        }
        if (_age >= _lasts)
        {
            Do(Does.Rolls, 64);
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
    }

    private void Roll(Floor floor)
    {
        float speed = 3.1f * Math.Min(1, (_lasts + 12 - _age) / 26f);
        float nx = _x + _dx * speed, ny = _y + _dy * speed;
        // at an edge he turns back: he is heavy, not silly
        if (!Carries(floor, nx, _y))
        {
            (_dx, nx) = (-_dx, _x);
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        if (!Carries(floor, nx, ny))
        {
            (_dy, ny) = (-_dy, _y);
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        (_x, _y) = (nx, ny);
        _ball.Roll(_dx, _dy, speed / 27);
        if (_age % 4 == 0)
        {
            _motes.Add(_x, _y + 2, 1, .3f * (_dice.NextSingle() - .5f), 0, .3f, 26, 5, 0xff70b888, 0xff386848);
        }
        if (_age >= _lasts)
        {
            Do(Does.Rests, 12);
        }
    }

    private void Touch(Floor floor)
    {
        bool open = _does is Does.Rests or Does.Bends;
        _body.Untouchable = _body.IgnoresProjectiles = !open;
        if (open)
        {
            _body.CheckHitByLink();
            if (_body == null)
            {
                return;
            }
        }
        else if (_squelch == 0 && _does is Does.Sits or Does.Waits or Does.Drains && FightTools.IsCut(floor, _x, _y - 8, 50, 30))
        {
            // the sword does not go in
            _squelch = 22;
            Game.Sound.PlayEffect(SoundEffect.SwampWade);
            var (lx, ly) = FightTools.Feet(floor);
            Splash((_x + lx) / 2, (_y + ly) / 2, 6, 5);
            Push(floor, 22);
        }
        // (while he sees double he does nobody any harm)
        if (_z < 16 && _does != Does.Drains && !(_does == Does.Rests && _lasts > 60) && _hurt == 0 && BossArt.Meets(floor, _x, _y - 5, _does == Does.Rolls ? 18 : 15, 7))
        {
            BossArt.Strike(_body, floor, _x, _y - 5);
        }
        Wade(floor);
    }

    // away from him, without a wound and never over an edge
    private void Push(Floor floor, int speed)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = lx + 8 - _x, dy = ly + 16 - _y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        var m = Game.Memory;
        if (m.link_incapacitated_timer > 0 || Game.Link.State != LinkState.Ground)
        {
            return;
        }
        var (vx, vy) = Foes.UpToTheEdge(floor, lx, ly + 8, (int)(speed * dx / far), (int)(speed * dy / far));
        m.link_incapacitated_timer = 10;
        m.link_auxiliary_state = 1;
        (Game.Link.VelocityX, Game.Link.VelocityY, Game.Link.VelocityZ) = (vx, vy, 10);
    }

    // through the slime he comes on half as fast
    private void Wade(Floor floor)
    {
        var at = floor.LinkAt;
        float dx = (at.X + 8 - PoolX) / PoolWide, dy = (at.Y + 18 - PoolY) / PoolHigh;
        bool still = _was == at || Math.Abs(at.X - _was.X) + Math.Abs(at.Y - _was.Y) > 5;
        if (InSlime && dx * dx + dy * dy < 1 && !still && _age % 2 == 0 && Game.Memory.link_incapacitated_timer == 0 && Game.Link.State == LinkState.Ground)
        {
            (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(_was.X), floor.ToWorldY(_was.Y));
            if (_age % 16 == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.SwampWade);
                Splash(_was.X + 8, _was.Y + 20, 2, 4);
            }
            return;
        }
        _was = at;
    }

    // ---- the small eyes

    private void Eyes(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        for (int k = _eyes.Count - 1; k >= 0; k--)
        {
            var eye = _eyes[k];
            eye.Age++;
            if (eye.Does is not (Small.Flies or Small.Falls))
            {
                float dx = lx - eye.X, dy = ly - eye.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                eye.Ball.Look(.7f * dx / far, .7f * dy / far, .6f, .12f);
                if (_does == Does.Dies || _does == Does.Drains && _age > 60)
                {
                    // (without the slime they are nothing)
                    Splash(eye.X, eye.Y, 4, 6);
                    Game.Sound.PlayEffect(SoundEffect.Pop);
                    _eyes.RemoveAt(k);
                    continue;
                }
                if (eye.Does != Small.Climbs && FightTools.IsCut(floor, eye.X, eye.Y - 4, 36, 18))
                {
                    Knock(floor, eye);
                }
                else if (eye.Does != Small.Climbs && eye.Z < 10 && Game.Link.Blinking == 0 && BossArt.Meets(floor, eye.X, eye.Y - 3, 4, 3))
                {
                    Game.Link.Damage(4);
                }
            }
            switch (eye.Does)
            {
                case Small.Climbs when eye.Age >= eye.Lasts:
                    (eye.Does, eye.Age, eye.Lasts) = (Small.Rests, 0, 18);
                    break;
                case Small.Rests when eye.Age >= eye.Lasts:
                    Hop(floor, eye, lx, ly);
                    break;
                case Small.Hops:
                    float t = Math.Min(1, eye.Age / (float)eye.Lasts);
                    (eye.X, eye.Y, eye.Z) = (eye.FromX + (eye.ToX - eye.FromX) * t, eye.FromY + (eye.ToY - eye.FromY) * t, 4 * 17 * t * (1 - t));
                    if (t >= 1)
                    {
                        (eye.Does, eye.Age, eye.Lasts) = (Small.Rests, 0, 14 + _dice.Next(12));
                    }
                    break;
                case Small.Flies:
                    Hurl(floor, eye);
                    break;
                case Small.Falls:
                    (eye.X, eye.Y) = (eye.X + eye.Dx * .5f, eye.Y + eye.Dy * .5f);
                    eye.Deep += 1 + eye.Deep * .06f;
                    break;
            }
            if (eye.Deep > 170 || eye.Age > 1500)
            {
                _eyes.Remove(eye);
            }
            if (_body == null || _does == Does.Dies && _age == 0)
            {
                return;
            }
        }
    }

    // not straight at him: in a bow, so that Link can get behind it
    private void Hop(Floor floor, Eye eye, int lx, int ly)
    {
        float way = MathF.Atan2(ly - eye.Y, lx - eye.X), far = Math.Min(30, FightTools.Far(lx, ly, eye.X, eye.Y));
        way += (eye.Hops++ % 2 == 0 ? .75f : -.35f) * (eye.Lasts % 2 == 0 ? 1 : -1);
        (eye.FromX, eye.FromY) = (eye.X, eye.Y);
        (float x, float y) = (eye.X + far * MathF.Cos(way), eye.Y + far * MathF.Sin(way));
        if (!FightTools.IsFloor(floor, x - 5, y) || !FightTools.IsFloor(floor, x + 5, y + 3) || y < 216 || InPool(x, y, 1))
        {
            float turn = MathF.Atan2(eye.Y - PoolY, eye.X - PoolX) + .5f * MathF.Sign(MathF.Sin(MathF.Atan2(ly - PoolY, lx - PoolX) - MathF.Atan2(eye.Y - PoolY, eye.X - PoolX)));
            (x, y) = (PoolX + (PoolWide + 22) * MathF.Cos(turn), PoolY + (PoolHigh + 22) * MathF.Sin(turn));
        }
        (eye.ToX, eye.ToY) = (x, y);
        (eye.Does, eye.Age, eye.Lasts) = (Small.Hops, 0, 26);
        if (eye.Hops % 2 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Blip);
        }
    }

    private static bool InPool(float x, float y, float size) => (x - PoolX) * (x - PoolX) / (PoolWide * PoolWide) + (y - PoolY) * (y - PoolY) / (PoolHigh * PoolHigh) < size;

    // struck: it flies where the blow went; about in his direction it finds him
    private void Knock(Floor floor, Eye eye)
    {
        var (lx, ly) = FightTools.Feet(floor);
        float way = MathF.Atan2(eye.Y - ly + 4, eye.X - lx), to = MathF.Atan2(_y - eye.Y, _x - eye.X);
        if (_does == Does.Sits && Math.Abs(MathF.IEEERemainder(to - way, MathF.Tau)) < .8f)
        {
            way = to;
        }
        (eye.Dx, eye.Dy, eye.Does, eye.Age) = (4.4f * MathF.Cos(way), 4.4f * MathF.Sin(way), Small.Flies, 0);
        Splash(eye.X, eye.Y, 5, 5);
        Game.Sound.PlayEffect(SoundEffect.EnemyHit);
    }

    private void Hurl(Floor floor, Eye eye)
    {
        (eye.X, eye.Y) = (eye.X + eye.Dx, eye.Y + eye.Dy);
        eye.Z += (9 - eye.Z) * .3f;
        eye.Ball.Roll(eye.Dx / 4.4f, eye.Dy / 4.4f, .5f);
        if (_does is Does.Sits && Math.Abs(eye.X - _x) < 26 && Math.Abs(eye.Y - _y) < 20)
        {
            _eyes.Remove(eye);
            if (_hurt > 0)
            {
                return;
            }
            Hurt();
            _left = _all - floor.Record.Wounds - 1;
            _boss.Wound(_body, 1, "one of his own");
            return;
        }
        if (!FightTools.IsFloor(floor, eye.X, eye.Y))
        {
            // over the edge it is gone (at the hall's wall it bursts)
            bool wall = eye.Y < 212;
            Game.Sound.PlayEffect(wall ? SoundEffect.Pop : SoundEffect.Fall);
            Splash(eye.X, eye.Y, 6, wall ? 8 : 0);
            (eye.Does, eye.Deep) = (Small.Falls, wall ? 999 : 1);
        }
        else if (eye.Age > 60)
        {
            (eye.Does, eye.Age, eye.Lasts) = (Small.Rests, 0, 30);
        }
    }

    // ---- his end

    private void Fall(Floor floor)
    {
        if (_body == null)
        {
            return;
        }
        _body.HitFlash = 16;
        _ball.Roll(MathF.Cos(_age * .3f), MathF.Sin(_age * .23f), .16f);
        if (_age % 8 == 0 && _age < _lasts - 12)
        {
            BossArt.Explode(_body, floor, _x - 8 + _dice.Next(-22, 23), _y - 28 + _dice.Next(-20, 22));
            Splash(_x, _y, 20, 4);
        }
        Move(floor);
        if (_age < _lasts)
        {
            return;
        }
        for (int k = 0; k < 44; k++)
        {
            float turn = k * 2.4f, fast = .5f + k % 6 * .42f;
            _motes.Add(_x, _y, 22, fast * MathF.Cos(turn), fast * .7f * MathF.Sin(turn), 1 + k % 5 * .5f, 80, 4 + k % 4, k % 4 == 0 ? 0xffffffff : 0xff90d870, 0xff508830, true);
        }
        Game.Sound.PlayEffect(SoundEffect.BigSplash);
        var gone = _gone;
        _gone = null;
        _body.Remove();
        _body = null;
        gone?.Invoke((int)_x, (int)_y);
    }

    // where the engine takes him to be
    private void Move(Floor floor)
    {
        _body.X = floor.ToWorldX((int)MathF.Round(_x) - 8);
        _body.Y = floor.ToWorldY((int)MathF.Round(_y) - 16);
        _body.Z = 0;
        _body.RecoilTimer = 0;
    }

    // under him no square goes, and none where he will come down
    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        if (_body == null)
        {
            yield break;
        }
        yield return ((int)_x - 20, (int)_y - 10);
        yield return ((int)_x + 4, (int)_y - 10);
        if (InSlime)
        {
            yield break;
        }
        if (_does == Does.Jumps)
        {
            yield return ((int)_toX - 20, (int)_toY - 10);
            yield return ((int)_toX + 4, (int)_toY - 10);
        }
    }

    // ---- for the robot

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_body == null || _does is Does.Waits)
        {
            return (256, 426);
        }
        var (lx, ly) = FightTools.Feet(floor);
        if (ly < 236 && !InSlime)
        {
            return (_x < 256 ? 330 : 180, 330);
        }
        if (_does == Does.Sits)
        {
            var eye = _eyes.Where(e => e.Does is Small.Rests or Small.Hops).OrderBy(e => FightTools.Far(e.X, e.Y, lx, ly)).FirstOrDefault();
            if (eye == null)
            {
                return (256 + 100 * Math.Sign(lx - 256 + .5f), 420);
            }
            float way = MathF.Atan2(eye.Y - ly, eye.X - lx), to = MathF.Atan2(_y - eye.Y, _x - eye.X);
            bool behind = Math.Abs(MathF.IEEERemainder(to - way, MathF.Tau)) < .7f;
            // (from the wrong side: round it first)
            return behind ? ((int)eye.X, (int)eye.Y - 4) : ((int)(eye.X - 58 * MathF.Cos(to)), (int)(eye.Y - 58 * MathF.Sin(to)));
        }
        if (_does is Does.Rests && _lasts > 60 && _hits < 2)
        {
            return ((int)_x, (int)_y - 8);
        }
        // else away from where he comes down, but never into a corner
        var (hx, hy) = _does == Does.Jumps ? (_toX, _toY) : (_x, _y);
        return new[] { (178, 300), (256, 300), (334, 300), (178, 380), (256, 384), (334, 380) }
            .OrderBy(p => FightTools.Far(p.Item1, p.Item2, lx, ly) + 3 * Math.Max(0, 110 - FightTools.Far(p.Item1, p.Item2, hx, hy))).First();
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_body == null)
        {
            yield break;
        }
        foreach (int lane in _lanes)
        {
            yield return (lane, floor.LinkAt.Y + 16, Lane + 12);
        }
        if (_does == Does.Jumps)
        {
            yield return ((int)_toX, (int)_toY, 31);
        }
        else if (_does is not (Does.Rests or Does.Bends))
        {
            yield return ((int)_x, (int)_y - 6, _does is Does.Rolls or Does.Winds ? 50 : 34);
        }
    }
}
