using Triforge.Api;

namespace HyruleBelow;

/// Blind, the thief who hates light. It is night, and in the dark nothing hurts him: one sees his eyes and a violet line.
/// Six lamps stand on the platform. One that is struck flares up; is he in its ring of light, he stands there with both
/// hands over his eyes, and the sword counts. So he goes from lamp to lamp and blows them out, and between two of them he
/// glares (a beam that cuts a square off the rim) or spits fire. With every third of his blows he loses a head, which goes
/// on without him. His pictures are the game's, put together here; what he does is ours. (Light and look: BossFight.BlindArt.cs.)
internal sealed partial class BlindFight : BossFight
{
    private const int Third = 8;                      // blows until a head comes off
    private const int AtOnce = 4;                     // so many while he is blinded, then he tears himself away
    private const int BlindFor = 190;
    private const int Reach = 92;                     // of a lamp's light
    private const int DarkFor = 420;                  // so long a lamp cannot be lit again
    private const int Left = 128, Right = 384, Top = 246, Bottom = 446;   // where his feet may be

    private enum Does { Waits, Glides, Leans, Aims, Glares, Spits, Blinded, Sheds, Dies }

    private sealed class Lamp
    {
        public float X, Y;                            // its middle on the floor
        public int Off, Flare;                        // frames until it burns again; frames since it was struck
        public bool Ready => Off == 0 && Flare == 0;
    }

    private sealed class Head { public float Turn, X, Y, Z; public int Age, Wait, Look, Dazed; }

    // the platform's own four at its corners, and two of ours inside
    private static readonly (int X, int Y)[] s_ours = [(192, 328), (304, 328)];

    private readonly List<Lamp> _lamps = new();
    private readonly List<Head> _heads = new();
    private readonly FightMotes _motes = new();
    private readonly BossShots _shots = new();
    private readonly Dice _dice = new();
    private Floor _floor;
    private Boss _boss;
    private Sprite _body;
    private BossArt _art;
    private Action<int, int> _gone;
    private Does _does;
    private Lamp _aim;                                // the lamp he is on his way to
    private float _x, _y, _fromX, _fromY, _toX, _toY, _bend, _way;   // his feet; _way: where he glares to
    private int _age, _lasts, _turn, _left, _all, _hits, _again;
    private bool _then;                               // after this way: lean over the lamp (else an attack)

    public override int[] Floors => [70];
    public override string Name => "Blind";
    public override SpriteId Id => SpriteId.Blind;
    public override int Room => 172;
    public override (int X, int Y, int Subtype)[] Places => [(15, 20, 0)];
    public override int BlowsOn(int floor) => 3 * Third;
    public override bool BreaksTheFloor => false;     // (his glance does it)
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Please switch off the lights when you leave." : null;

    private bool IsAngry => _left <= Third;

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        (_floor, _boss) = (floor, boss);
        _art ??= BossArt.Of(Id);
        _body = Game.Actors.Sprites.FirstOrDefault(IsHis);
        if (_body == null)
        {
            return;
        }
        _all = BlowsOn(floor.Number);
        _left = _all - floor.Record.Wounds;
        foreach (var (x, y) in floor.Storey.Torches)
        {
            _lamps.Add(new Lamp { X = x * 8 + 8, Y = y * 8 + 10 });
        }
        foreach (var (x, y) in s_ours)
        {
            _lamps.Add(new Lamp { X = x + 8, Y = y + 10 });
        }
        Furniture(true);
        MakeLamp(floor);
        for (int k = 0; k < Math.Min(2, floor.Record.Wounds / Third); k++)
        {
            _heads.Add(new Head { Turn = k * MathF.PI, X = 256, Y = 330, Z = 26, Age = 200, Wait = 90 + 60 * k });
        }
        (_x, _y, _does, _age) = (256, 340, Does.Waits, 0);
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
        Tower.Now.View.Gloom = default;
        if (_floor != null)
        {
            Furniture(false);
        }
        _lamps.Clear();
        _heads.Clear();
        _motes.Clear();
        _shots.Clear();
        (_floor, _boss, _body, _gone, _aim) = (null, null, null, null, null);
        (_turn, _hits, _again, _night, _lit, _over) = (0, 0, 0, 0, 0, 0);
    }

    // our two lamps are as solid as the others while he lives
    private void Furniture(bool there)
    {
        foreach (var (x, y) in s_ours)
        {
            for (int k = 0; k < 4; k++)
            {
                int tile = (y / 8 + k / 2) * 64 + x / 8 + k % 2;
                if (there)
                {
                    _floor.Storey.Body.Add(tile);
                }
                else if (!_floor.Storey.Body.Remove(tile))
                {
                    continue;
                }
                _floor.Tile(tile, there ? TileBehavior.Solid : TileBehavior.Floor);
            }
        }
        _floor.Restand();
    }

    // ---- his blows

    public override int Count(Floor floor, Sprite foe, DamageArgs blow) => _does != Does.Blinded ? 0 : Math.Min(1, base.Count(floor, foe, blow));

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        _left = left;
        _hits++;
        for (int k = 0; k < 6; k++)
        {
            _motes.Add(_x, _y, 24, 2.4f * (_dice.NextSingle() - .5f), 1.6f * (_dice.NextSingle() - .5f), .6f, 18, 3, 0xffffffff, Violet);
        }
        if (left % Third == 0)
        {
            Do(Does.Sheds, 120);
            Game.Sound.PlayEffect(SoundEffect.BossHit);
            if (left == 2 * Third)
            {
                Tower.Now.Announce("Do not worry. He has a spare head.");
            }
        }
        else if (_hits >= AtOnce)
        {
            Away(floor);
        }
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        _gone = gone;
        Do(Does.Dies, 170);
        _shots.Clear();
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
        _shots.Move(floor);
        if (_does != Does.Dies)
        {
            Lamps(floor);
            Heads(floor);
        }
        var (lx, ly) = FightTools.Feet(floor);
        switch (_does)
        {
            case Does.Waits when ly > 236 && _age > 40:
                Game.Sound.PlayEffect(SoundEffect.AgahnimSpell);
                Next(floor);
                break;
            case Does.Glides:
                Glide(floor);
                break;
            case Does.Leans:
                Lean();
                break;
            case Does.Aims:
                if (_age < _lasts - 18)
                {
                    _way = MathF.Atan2(ly - 6 - (_y - 24), lx - _x);
                }
                if (_age >= _lasts)
                {
                    Do(Does.Glares, 26);
                    Game.Sound.PlayEffect(SoundEffect.Zap);
                    CutRim(floor);
                }
                break;
            case Does.Glares:
                Glare(floor);
                break;
            case Does.Spits:
                Spit(floor);
                break;
            case Does.Blinded when _age >= _lasts:
                Away(floor);
                break;
            case Does.Sheds:
                Shed(floor);
                break;
            case Does.Dies:
                Fall(floor);
                return;
        }
        Move(floor);
        bool open = _does == Does.Blinded;
        _body.Untouchable = _body.IgnoresProjectiles = !open;
        if (open)
        {
            _body.CheckHitByLink();
        }
        else if (_does is not (Does.Waits or Does.Sheds) && BossArt.Meets(floor, _x, _y - 6, 9, 5))
        {
            BossArt.Strike(_body, floor, _x, _y - 6);
        }
    }

    // to a lamp that burns, then an attack, and so on; is every lamp out, only attacks
    private void Next(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        _then = _turn++ % 2 == 0;
        _aim = null;
        if (_then)
        {
            _aim = _lamps.Where(l => l.Ready).OrderBy(l => Math.Abs(FightTools.Far(l.X, l.Y, lx, ly) - 110) + 70 * _dice.NextSingle() + (FightTools.Far(l.X, l.Y, _x, _y) < 50 ? 60 : 0)).FirstOrDefault();
        }
        if (_aim != null)
        {
            // on the side where Link is not: the way to the lamp is free
            var (x, y) = new[] { (25f, 4f), (-25f, 4f), (25f, 20f), (-25f, 20f), (0f, -17f), (0f, 27f) }.Select(o => (X: _aim.X + o.Item1, Y: _aim.Y + o.Item2))
                .Where(at => at.X is >= Left - 16 and <= Right + 16 && at.Y is >= Top and <= Bottom + 6).OrderByDescending(at => FightTools.Far(at.X, at.Y, lx, ly)).First();
            Go(x, y);
            return;
        }
        // a place from where he sees Link, not too near
        _then = false;
        (float X, float Y) best = (256, 330);
        float most = float.MinValue;
        for (int k = 0; k < 14; k++)
        {
            float x = _dice.Next(Left, Right), y = _dice.Next(Top, Bottom);
            float worth = -Math.Abs(FightTools.Far(x, y, lx, ly) - 112) - .3f * FightTools.Far(x, y, _x, _y) - (_lamps.Exists(l => Math.Abs(l.X - x) < 30 && Math.Abs(l.Y - y) < 30) ? 80 : 0);
            if (worth > most)
            {
                (most, best) = (worth, (x, y));
            }
        }
        Go(best.X, best.Y);
    }

    private void Go(float x, float y)
    {
        (_fromX, _fromY, _toX, _toY) = (_x, _y, Math.Clamp(x, Left - 16, Right + 16), Math.Clamp(y, Top, Bottom + 6));
        float far = FightTools.Far(_fromX, _fromY, _toX, _toY);
        _bend = Math.Min(30, far * .2f) * (_dice.Next(2) * 2 - 1);
        Do(Does.Glides, (int)Math.Clamp(far / (IsAngry ? 2.1f : 1.5f), 24, 150));
    }

    // free again: into the dark, far from Link
    private void Away(Floor floor)
    {
        var (lx, _) = FightTools.Feet(floor);
        _hits = 0;
        _turn = 1;   // (an attack comes first)
        Game.Sound.PlayEffect(SoundEffect.Swish);
        _then = false;
        Go(lx < 256 ? _dice.Next(300, Right) : _dice.Next(Left, 212), _dice.Next(Top, Bottom));
        _lasts = Math.Min(_lasts, 60);
    }

    private void Glide(Floor floor)
    {
        float t = Scene.Smooth(Math.Min(1, _age / (float)_lasts)), bow = 4 * t * (1 - t) * _bend, far = Math.Max(1, FightTools.Far(_fromX, _fromY, _toX, _toY));
        _x = Math.Clamp(_fromX + (_toX - _fromX) * t - (_toY - _fromY) / far * bow, Left - 16, Right + 16);
        _y = Math.Clamp(_fromY + (_toY - _fromY) * t + (_toX - _fromX) / far * bow, Top, Bottom + 6);
        if (_age < _lasts || floor.LinkAt.Y < 200)   // (he does not attack into the hall)
        {
            return;
        }
        if (_then && _aim is { Ready: true })
        {
            Do(Does.Leans, IsAngry ? 50 : 66);
            return;
        }
        if (_then)
        {
            Next(floor);   // (that one is out already)
            return;
        }
        if (_turn % 4 == 2)
        {
            Aim();
        }
        else
        {
            Do(Does.Spits, IsAngry ? 96 : 74);
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
        }
    }

    private void Aim()
    {
        Do(Does.Aims, IsAngry ? 50 : 62);
        Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
    }

    // over a lamp he takes a deep breath: the flame bends to him. Then it is out
    private void Lean()
    {
        if (_aim is not { Ready: true })
        {
            Next(_floor);
            return;
        }
        if (_age % 3 == 0 && _age < _lasts - 8)
        {
            float dx = _x - _aim.X, dy = _y - 26 - (_aim.Y - 8);
            _motes.Add(_aim.X + _dice.Next(-3, 4), _aim.Y, 8, dx / 20, 0, -dy / 34, 20, 3, 0xff80e0ff, 0xff3080f8);
        }
        if (_age >= _lasts)
        {
            Game.Sound.PlayEffect(SoundEffect.BigFlap);
            _aim.Off = DarkFor + 60;
            Smoke(_aim, 8);
            Next(_floor);
        }
    }

    // ---- the lamps

    private void Lamps(Floor floor)
    {
        foreach (var lamp in _lamps)
        {
            if (lamp.Off > 0 && --lamp.Off == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Flame);
            }
            if (lamp.Off > 0 && lamp.Off % 14 == 0)
            {
                Smoke(lamp, 1);
            }
            if (lamp.Ready && _does != Does.Waits && FightTools.IsCut(floor, lamp.X, lamp.Y))
            {
                lamp.Flare = 1;
                Game.Sound.PlayEffect(SoundEffect.FireRod);
                Tower.Say($"floor {floor.Number}: a lamp flares at {lamp.X},{lamp.Y}; Blind is {FightTools.Far(lamp.X, lamp.Y, _x, _y):F0} away ({_does})");
            }
            if (lamp.Flare == 0)
            {
                continue;
            }
            lamp.Flare++;
            if (lamp.Flare % 2 == 0 && lamp.Flare < 60)
            {
                _motes.Add(lamp.X + _dice.Next(-5, 6), lamp.Y, 12, .8f * (_dice.NextSingle() - .5f), 0, .8f + _dice.NextSingle(), 26, 5, 0xffa0f0ff, 0xff3080f8);
            }
            // the ring reaches him: he sees nothing any more
            if (lamp.Flare < 30 && _does is not (Does.Waits or Does.Blinded or Does.Sheds) && FightTools.Far(lamp.X, lamp.Y, _x, _y) < Radius(lamp))
            {
                _hits = 0;
                _again = 0;
                Do(Does.Blinded, BlindFor);
                Game.Sound.PlayEffect(SoundEffect.EnemyHitBig);
                Tower.Say($"floor {floor.Number}: he is blinded");
            }
            // the light stays as long as he stands in it
            if (lamp.Flare > (_does == Does.Blinded && FightTools.Far(lamp.X, lamp.Y, _x, _y) < Reach ? BlindFor + 30 : 70))
            {
                (lamp.Flare, lamp.Off) = (0, DarkFor);
                Smoke(lamp, 6);
            }
        }
    }

    // how far its light reaches now
    private static float Radius(Lamp lamp) => Reach * Math.Min(1, 1 - MathF.Pow(1 - Math.Min(1, lamp.Flare / 20f), 2));

    private void Smoke(Lamp lamp, int count)
    {
        for (int k = 0; k < count; k++)
        {
            _motes.Add(lamp.X + _dice.Next(-3, 4), lamp.Y, 8, .3f * (_dice.NextSingle() - .5f), 0, .35f + .3f * _dice.NextSingle(), 46, 4, 0xff90848c, 0xff584c58);
        }
    }

    // ---- his glance

    // the beam from his eyes, and how far it is from there
    private (float X, float Y) Eyes => (_x + 2 * MathF.Cos(_way), _y - 26);

    private void Glare(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        if (_age is > 1 and < 22 && Game.Link.Blinking == 0 && Beside(lx + 8, ly + 14) < 11)
        {
            Game.Link.Damage(8);   // (how much it is, Foes says)
        }
        if (_age < _lasts)
        {
            return;
        }
        // in his anger he looks twice
        if (IsAngry && _again == 0)
        {
            _again = 1;
            Do(Does.Aims, 38);
            return;
        }
        _again = 0;
        Next(floor);
    }

    // how far a place is from the beam
    private float Beside(float x, float y)
    {
        var (ex, ey) = Eyes;
        float along = (x - ex) * MathF.Cos(_way) + (y - ey) * MathF.Sin(_way);
        return along < 0 ? 999 : Math.Abs((x - ex) * MathF.Sin(_way) - (y - ey) * MathF.Cos(_way));
    }

    // where the beam leaves the platform, a square of the rim goes; it comes back after a while
    private void CutRim(Floor floor)
    {
        var (x, y) = Eyes;
        (int X, int Y)? last = null;
        for (int k = 0; k < 90; k++)
        {
            (x, y) = (x + 4 * MathF.Cos(_way), y + 4 * MathF.Sin(_way));
            if (FightTools.IsFloor(floor, x, y) && y > 212)
            {
                last = (96 + (int)(x - 96) / 32 * 32, 208 + (int)(y - 208) / 32 * 32);
            }
            else if (last != null)
            {
                break;
            }
        }
        if (last is { } at && _boss.MayOpen(at.X, at.Y) && !s_ours.Any(o => o.X + 16 > at.X && o.X < at.X + 32 && o.Y + 16 > at.Y && o.Y < at.Y + 32))
        {
            _boss.Open(at.X, at.Y, 54, 900);
        }
    }

    // ---- his fire

    private void Spit(Floor floor)
    {
        int first = 40, each = 28;
        if (_age == first || IsAngry && _age == first + each)
        {
            var (lx, ly) = FightTools.Feet(floor);
            float way = MathF.Atan2(ly - 8 - _y + 14, lx - _x);
            for (int k = -1; k <= 1; k++)
            {
                _shots.Add(Fire(), _x, _y - 10, 12, 1.5f * MathF.Cos(way + k * .4f), 1.5f * MathF.Sin(way + k * .4f), 0, 190, false);
            }
            Game.Sound.PlayEffect(SoundEffect.EnemyFireball);
        }
        if (_age >= _lasts)
        {
            Next(floor);
        }
    }

    // ---- his heads

    private void Shed(Floor floor)
    {
        if (_age == 22)
        {
            _heads.Add(new Head { X = _x, Y = _y, Z = 40, Turn = MathF.Atan2(_y - 330, _x - 256), Wait = 150 });
            Game.Sound.PlayEffect(SoundEffect.Pop);
        }
        if (_age == 86)
        {
            Game.Sound.PlayEffect(SoundEffect.Pop);
        }
        if (_age >= _lasts)
        {
            Away(floor);
        }
    }

    // a wide circle over the platform; now and then a small fire at Link. A cut makes one dizzy for a while
    private void Heads(Floor floor)
    {
        foreach (var head in _heads)
        {
            head.Age++;
            head.Dazed = Math.Max(0, head.Dazed - 1);
            if (head.Age % (head.Dazed > 0 ? 2 : 5) == 0)
            {
                head.Look = head.Look + 1 & 15;
            }
            head.Turn = head != _heads[0] ? _heads[0].Turn + MathF.PI : head.Turn + (head.Dazed > 0 ? 0 : .0125f);   // (one opposite the other)
            float x = 256 + 112 * MathF.Cos(head.Turn), y = 336 + 78 * MathF.Sin(head.Turn), soft = Math.Min(1, head.Age / 90f) * .08f;
            head.X += (x - head.X) * soft;
            head.Y += (y - head.Y) * soft;
            head.Z += ((head.Dazed > 0 ? 4 : 20 + 5 * MathF.Sin(head.Age * .06f)) - head.Z) * .06f;
            if (head.Age < 90)
            {
                continue;
            }
            if (head.Dazed == 0 && FightTools.IsCut(floor, head.X, head.Y - 6, 34, 16))
            {
                head.Dazed = 200;
                head.Wait = 260;
                Game.Sound.PlayEffect(SoundEffect.EnemyHit);
            }
            if (head.Dazed > 0)
            {
                continue;
            }
            if (--head.Wait <= 0 && floor.LinkAt.Y > 214)
            {
                head.Wait = 170 + _dice.Next(80);
                var (lx, ly) = FightTools.Feet(floor);
                float far = Math.Max(1, FightTools.Far(lx, ly, head.X, head.Y));
                _shots.Add(Fire(), head.X, head.Y, 14, 1.25f * (lx - head.X) / far, 1.25f * (ly - 6 - head.Y) / far, 0, 210, false);
                Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
            }
            if (Game.Link.Blinking == 0 && BossArt.Meets(floor, head.X, head.Y, 5, 4))
            {
                Game.Link.Damage(4);
            }
        }
    }

    // ---- his end: every lamp there is goes up, and there is no dark left for him

    private void Fall(Floor floor)
    {
        for (int k = 0; k < _lamps.Count; k++)
        {
            var lamp = _lamps[k];
            if (_age == 14 + k * 9)
            {
                (lamp.Off, lamp.Flare) = (0, 1);
                Game.Sound.PlayEffect(SoundEffect.Flame);
            }
            else if (lamp.Flare > 0)
            {
                lamp.Flare = Math.Min(40, lamp.Flare + 1);
            }
        }
        _body.HitFlash = 16;
        if (_age > 40 && _age % 9 == 0 && _age < _lasts - 14)
        {
            if (_heads.Count > 0 && _age % 27 == 0)
            {
                var head = _heads[0];
                BossArt.Explode(_body, floor, head.X - 8, head.Y - head.Z - 8);
                _heads.RemoveAt(0);
            }
            else
            {
                BossArt.Explode(_body, floor, _x - 8 + _dice.Next(-20, 21), _y - 26 + _dice.Next(-16, 20));
            }
        }
        if (_age < _lasts)
        {
            Move(floor);
            return;
        }
        for (int k = 0; k < 26; k++)
        {
            float turn = k * 2.4f, fast = .6f + k % 5 * .4f;
            _motes.Add(_x, _y, 20, fast * MathF.Cos(turn), fast * .7f * MathF.Sin(turn), .7f, 44, 5, k % 3 == 0 ? 0xffffffff : 0xffe8d8f0, Violet);
        }
        var gone = _gone;
        _gone = null;
        _heads.Clear();
        _body.Remove();
        _body = null;
        _over = 1;
        Furniture(false);
        foreach (var lamp in _lamps.Skip(_lamps.Count - s_ours.Length))
        {
            Smoke(lamp, 14);   // (ours are gone with him: the garden needs the place)
        }
        gone?.Invoke((int)_x, (int)_y - 8);
    }

    // where the engine takes him to be
    private void Move(Floor floor)
    {
        _body.X = floor.ToWorldX((int)MathF.Round(_x) - 8);
        _body.Y = floor.ToWorldY((int)MathF.Round(_y) - 24);
        _body.Z = 0;
        _body.RecoilTimer = 0;
    }

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        if (_body != null)
        {
            yield return ((int)_x - 8, (int)_y - 14);
        }
    }

    // ---- for the robot

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_body == null || _does is Does.Waits)
        {
            return (256, 300);
        }
        if (_does == Does.Blinded)
        {
            return ((int)_x, (int)_y - 14);
        }
        // the lamp that would reach him (on his way to one: that one, when he is there)
        var near = _lamps.Where(l => l.Ready && FightTools.Far(l.X, l.Y, _x, _y) < Reach - 10).OrderBy(l => FightTools.Far(l.X, l.Y, floor.LinkAt.X + 8, floor.LinkAt.Y + 16)).FirstOrDefault();
        if (near != null && _does != Does.Sheds && (_does != Does.Glides || _then || _age > _lasts - 20))
        {
            return ((int)near.X, (int)near.Y);
        }
        // else he waits a little beside the next one
        var lamp = _does == Does.Glides && _then && _aim != null ? _aim : _lamps.Where(l => l.Ready).OrderBy(l => FightTools.Far(l.X, l.Y, floor.LinkAt.X + 8, floor.LinkAt.Y + 16)).FirstOrDefault();
        return lamp == null ? null : ((int)lamp.X + (lamp.X < 256 ? 66 : -66), (int)lamp.Y + (lamp.Y < 300 ? 30 : -14));
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_body == null)
        {
            yield break;
        }
        if (_does != Does.Blinded)
        {
            yield return ((int)_x, (int)_y - 8, 26);
        }
        if (_does == Does.Glares || _does == Does.Aims && _age > _lasts - 24)
        {
            var (lx, ly) = floor.LinkAt;
            var (ex, ey) = Eyes;
            float along = Math.Max(0, (lx + 8 - ex) * MathF.Cos(_way) + (ly + 14 - ey) * MathF.Sin(_way));
            yield return ((int)(ex + along * MathF.Cos(_way)), (int)(ey + along * MathF.Sin(_way)), 24);
        }
        foreach (var head in _heads)
        {
            yield return ((int)head.X, (int)head.Y, 24);
        }
        foreach (var shot in _shots.Dangers)
        {
            yield return shot;
        }
    }
}
