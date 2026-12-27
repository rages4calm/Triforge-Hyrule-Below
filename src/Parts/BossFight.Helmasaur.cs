using Triforge.Api;

namespace HyruleBelow;

/// The Helmasaur King: a big beast on a small platform among the clouds. His mask bursts as Link steps out to him; the green
/// jewel on his forehead is his weak place. He sweeps with his tail and spits fire, and after every third blow he stamps
/// a piece of the platform's rim away. His way of going, his pictures and his blows are ours: the engine keeps all of them
/// within 256 pixels, and on this wide floor he would come apart.
internal sealed class HelmasaurFight : BossFight
{
    private const int Tail = 16;
    private const int MostX = 340, LeastX = 172, HomeY = 296;   // his middle: beside him there is room for Link, and his tail keeps out of the hall's wall

    // ---- the game's own pieces: place from his middle, flags and tile
    private static readonly (int X, int Y, int Word)[] s_trunk =
    [
        (-24, -32, 0x0b80), (-8, -32, 0x0b82), (8, -32, 0x4b82), (24, -32, 0x4b80), (-24, -16, 0x0b84), (-8, -16, 0x0b86), (8, -16, 0x4b86),
        (24, -16, 0x4b84), (-24, 0, 0x0b88), (-8, 0, 0x0b8a), (8, 0, 0x4b8a), (24, 0, 0x4b88), (-24, 16, 0x0b8c), (-8, 16, 0x0b8e),
        (8, 16, 0x4b8e), (24, 16, 0x4b8c), (-8, 32, 0x0ba0), (8, 32, 0x4ba0), (0, -40, 0x0bac),
    ];
    private static readonly (int X, int Y, int Word)[] s_mask =
    [
        (-16, -5, 0x0dae), (0, -5, 0x0dc0), (16, -5, 0x4dae), (-16, 11, 0x0dc2), (0, 11, 0x0dc4), (16, 11, 0x4dc2), (-8, 27, 0x0dc6), (8, 27, 0x4dc6),
    ];
    private static readonly (int X, int Y, int Char, int Mirror)[] s_legs = [(-28, -28, 0xa2, 0), (-28, 4, 0xa6, 0), (28, -28, 0xa2, 0x40), (28, 4, 0xa6, 0x40)];
    private static readonly int[] s_eye = [0xce, 0xcf, 0xde, 0xde, 0xde, 0xde, 0xcf, 0xce];
    // how the pieces of the mask fly: sideways, over the floor, up
    private static readonly (int X, int Y, int Z)[] s_burst = [(-22, -4, 32), (-4, -2, 40), (20, -3, 36), (-18, 6, 37), (4, 8, 39), (24, 7, 34), (-6, 14, 30), (8, 16, 33)];

    private enum Does { Sleeps, Wakes, Walks, Waves, Sweeps, Opens, Goes, Lifts, Stamps, Dies }

    private sealed class Shard { public ModImage Look; public float X, Y, Z, Dx, Dy, Dz, Deep; public int Age, Lasts = 150; }

    private readonly BossShots _shots = new();
    private readonly List<Shard> _shards = new();
    private readonly Random _dice = new();
    private readonly (float X, float Y)[] _tail = new (float, float)[Tail];
    private Sprite _body;
    private Boss _boss;
    private BossArt _art;
    private Does _does;
    private Action<int, int> _gone;
    private float _x, _y, _toX, _swing, _whip, _reach, _step, _lift;   // his middle in the room; the tail's angle, its blow, its length
    private int _age, _lasts, _left, _all, _side, _stamped, _rest, _stamps;
    private bool _masked;

    public override int[] Floors => [40];
    public override string Name => "Helmasaur King";
    public override SpriteId Id => SpriteId.HelmasaurKing;
    public override int Room => 90;
    public override (int X, int Y, int Subtype)[] Places => [(15, 17, 0)];
    public override int BlowsOn(int floor) => 21;
    public override bool BreaksTheFloor => false;   // (he does it himself, with his foot)
    public override string Greeting(Floor floor) => "Big one. He is heavier than he thinks.";

    private bool IsAngry => _left * 3 <= _all;

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        _boss = boss;
        _art ??= BossArt.Of(Id);
        _body = Game.Actors.Sprites.FirstOrDefault(IsHis);
        if (_body == null)
        {
            return;
        }
        _all = BlowsOn(floor.Number);
        _left = _all - floor.Record.Wounds;
        _masked = floor.Record.Wounds == 0;
        _stamps = floor.Record.Wounds / 3;
        (_x, _y, _does, _age, _reach, _rest) = (256, HomeY, Does.Sleeps, 0, 48, 60);
        _toX = _x;
        _body.Health = 31;   // (his mask is gone for the engine too)
        _body.HitBoxShape = (HitBoxShape)2;   // (16 x 16: the jewel, and see Move)
        Game.Sprites[Id].HurtLike = Bestiary.PlainNumbers;   // (the first sword does nothing to him in the game)
        _body.SwordClinks = false;
        _body.VarC = 3;   // (what the engine asks before a sword hurts him: no mask any more)
        _body.Behavior = Behavior.From(_ => Act(floor));
        Move(floor);
    }

    public override void End()
    {
        Game.Sprites[Id].HurtLike = Id;
        _shots.Clear();
        _shards.Clear();
        _body = null;
        _boss = null;
        _gone = null;
        _whip = _swing = _lift = _step = 0;
        _stamped = 0;
    }

    public override int Count(Floor floor, Sprite foe, DamageArgs blow) => _masked || _does is Does.Sleeps or Does.Wakes or Does.Dies ? 0 : base.Count(floor, foe, blow);

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        _left = left;
        _rest -= 25;   // (he does not wait to be hit again)
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        Engine.FixExplosions();
        _gone = gone;
        Do(Does.Dies, 150);
        _shots.Clear();
        _body.Untouchable = _body.IgnoresProjectiles = true;
    }

    private void Do(Does what, int lasts) => (_does, _age, _lasts) = (what, 0, lasts);

    // ---- what he does (in the engine's own turn of him: it stands still when the game does)

    private void Act(Floor floor)
    {
        if (Tower.Now.Here != floor || _boss == null || _body is not { Exists: true })
        {
            return;
        }
        _age++;
        _rest--;
        _shots.Move(floor);
        MoveShards(floor);
        bool isOut = floor.LinkAt.Y > 194;
        float quick = IsAngry ? 1.5f : 1;
        _swing += (_does == Does.Waves ? .11f : .035f) * quick;
        switch (_does)
        {
            case Does.Sleeps when isOut && _age > 20:
                Do(Does.Wakes, _masked ? 70 : 24);
                break;
            case Does.Wakes:
                Wake();
                break;
            case Does.Walks:
                Walk(floor, quick);
                break;
            case Does.Waves when _age >= _lasts:
                Do(Does.Sweeps, IsAngry ? 78 : 92);
                Game.Sound.PlayEffect(SoundEffect.SwordBeam);
                break;
            case Does.Sweeps:
                Sweep(floor);
                break;
            case Does.Opens:
                Spit(floor);
                break;
            case Does.Goes:
                Go(quick * 1.3f);
                break;
            case Does.Lifts:
                _lift = Math.Min(12, _lift + .4f);
                if (_age >= _lasts)
                {
                    Do(Does.Stamps, 30);
                }
                break;
            case Does.Stamps:
                Stamp(floor);
                break;
            case Does.Dies:
                Fall(floor);
                return;
        }
        Move(floor);
        Touch(floor);
    }

    // he shakes his head, and the mask flies to pieces
    private void Wake()
    {
        if (_masked && _age % 16 == 1 && _age < 60)
        {
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
        if (_masked && _age == 60)
        {
            _masked = false;
            for (int k = 0; k < s_mask.Length; k++)
            {
                var (x, y, word) = s_mask[k];
                var (dx, dy, dz) = s_burst[k];
                if (_art != null)
                {
                    _shards.Add(new Shard { Look = _art.Piece(word), X = _x + x, Y = _y + y + 22, Z = 22, Dx = dx / 16f, Dy = dy / 16f, Dz = dz / 14f });
                }
            }
            Game.Sound.PlayEffect(SoundEffect.Crash);
        }
        if (_age >= _lasts)
        {
            _rest = 50;
            Do(Does.Walks, 0);
        }
    }

    // to the side Link is on, and forward and back a little
    private void Walk(Floor floor, float quick)
    {
        var (lx, ly) = Feet(floor);
        // three blows: first of all he stamps
        if (_all - _left >= (_stamps + 1) * 3)
        {
            _stamps++;
            _side = _stamped == 0 ? _x < 256 ? -1 : 1 : -_stamped;   // (one side after the other)
            _stamped = _side;
            _toX = _side < 0 ? LeastX : MostX;
            Do(Does.Goes, 260);
            return;
        }
        // (he does not walk over who stands beside him)
        if (ly < _y + 34 && Math.Abs(lx - _x) < 70)
        {
            _toX = _x;
        }
        else if (_age % 50 == 1)
        {
            _toX = Math.Clamp(lx + _dice.Next(-40, 41), LeastX, MostX);
        }
        float speed = .55f * quick;
        if (Math.Abs(_toX - _x) > 1)
        {
            _x += Math.Clamp(_toX - _x, -speed, speed);
            _step += speed;
        }
        _y = HomeY + 10 * MathF.Sin(_age * .02f * quick);
        if (_rest > 0)
        {
            return;
        }
        // near him the tail, further away fire
        float far = MathF.Sqrt((lx - _x) * (lx - _x) + (ly - _y - 20) * (ly - _y - 20));
        bool tail = far < 84 ? _dice.Next(10) < 7 : far < 120 && _dice.Next(10) < 3;
        if (tail)
        {
            Do(Does.Waves, IsAngry ? 26 : 36);
            Game.Sound.PlayEffect(SoundEffect.Quake);
        }
        else
        {
            Do(Does.Opens, IsAngry ? 110 : 84);
        }
    }

    // the tail is longer than he is: round his side it comes, over the floor before him to the other side, and back
    private void Sweep(Floor floor)
    {
        float t = _age / (float)_lasts;
        var (lx, _) = Feet(floor);
        if (_age == 1)
        {
            _side = lx < _x ? -1 : 1;
        }
        // up it is short; it grows as it comes down beside him
        float turn = 3.7f * MathF.Pow(MathF.Sin(MathF.PI * t), .8f);
        _whip = _side * Math.Max(.01f, turn);
        _reach = 48 + 68 * Math.Clamp((turn - .9f) / 1.3f, 0, 1);
        for (int k = 0; k < Tail; k += 2)
        {
            if (turn > .9f && BossArt.Meets(floor, _tail[k].X + 8, _tail[k].Y + 8, 7, 6))
            {
                BossArt.Strike(_body, floor, _tail[k].X + 8, _tail[k].Y + 8);
                break;
            }
        }
        if (_age >= _lasts)
        {
            (_reach, _whip) = (48, 0);
            _rest = IsAngry ? 75 : 115;   // (tired from it: now is the time)
            Do(Does.Walks, 0);
        }
    }

    // the mouth goes open, a glow in it, then the ball comes to where Link is now
    private void Spit(Floor floor)
    {
        int at = 46, more = IsAngry ? 26 : 999;
        if (_age == at || IsAngry && (_age == at + more || _age == at + 2 * more))
        {
            var (lx, ly) = Feet(floor);
            float dx = lx - _x, dy = ly - 6 - (_y + 36), far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            // before his mouth: he does not spit backwards
            if (dy < far * .25f)
            {
                (dx, dy) = (Math.Sign(dx) * far * .97f, far * .25f);
            }
            float speed = IsAngry ? 1.9f : 1.5f;
            int count = IsAngry ? 1 : 3;
            for (int k = 0; k < count; k++)
            {
                float turn = MathF.Atan2(dy, dx) + (k - (count - 1) / 2f) * .42f;
                _shots.Add(Fire(), _x, _y + 34, 5, speed * MathF.Cos(turn), speed * MathF.Sin(turn), 0, 170, false);
            }
            Game.Sound.PlayEffect(SoundEffect.FireRod);
        }
        if (_age >= _lasts)
        {
            _rest = IsAngry ? 50 : 80;
            Do(Does.Walks, 0);
        }
    }

    private ModImage[] Fire() => _art == null ? [Numbers.Bar(8, 8, Numbers.Red, 8)] : [_art.Piece(0x33cc), _art.Piece(0x73cc)];

    // to the rim on his side
    private void Go(float quick)
    {
        float speed = .8f * quick;
        _x += Math.Clamp(_toX - _x, -speed, speed);
        _y += Math.Clamp(HomeY + 8 - _y, -.5f, .5f);
        _step += speed;
        if (Math.Abs(_toX - _x) < 1 || _age >= _lasts)
        {
            Do(Does.Lifts, IsAngry ? 34 : 46);
            Game.Sound.PlayEffect(SoundEffect.Quake);
        }
    }

    private void Stamp(Floor floor)
    {
        if (_age == 1)
        {
            _lift = 0;
            Game.Sound.PlayEffect(SoundEffect.Crash);
            // (the engine's own quake would tear the picture of the tower apart: stones jump instead)
            var stones = BossArt.Stones(floor);
            for (int k = 0; k < 10; k++)
            {
                float turn = k * MathF.Tau / 10;
                _shards.Add(new Shard { Look = stones[k % 4], X = _x + _side * 30 - 4, Y = _y + 26, Dx = 1.3f * MathF.Cos(turn), Dy = .8f * MathF.Sin(turn), Dz = 1.7f + k % 3 * .4f, Lasts = 80 });
            }
            int gone = _boss.CrackRim((int)_x + _side * 64, (int)_y + 28, IsAngry ? 4 : 3, 44, 104);
            Tower.Say($"floor {floor.Number}: he stamps at {(int)_x},{(int)_y}: {gone} squares of the rim crack");
        }
        if (_age >= _lasts)
        {
            _rest = 40;
            Do(Does.Walks, 0);
        }
    }

    // he does not die at once: explosions all over him, the tail first
    private void Fall(Floor floor)
    {
        _body.HitFlash = 16;
        _whip = _lift = 0;
        _reach = Math.Max(10, _reach - .3f);
        if (_age % 7 == 0 && _age < _lasts - 10)
        {
            bool tail = _age < 50;
            var at = _tail[Math.Min(Tail - 1, _age / 7 * 2)];
            BossArt.Explode(_body, floor, tail ? at.X : _x - 8 + _dice.Next(-28, 29), tail ? at.Y : _y - 6 + _dice.Next(-30, 34));
        }
        if (_age >= _lasts)
        {
            // the balls of his tail and his fire fly apart (his body does not: it would be tiles)
            for (int k = 0; k < 18 && _art != null; k++)
            {
                float turn = k * 2.4f, fast = .7f + k % 5 * .35f;
                _shards.Add(new Shard { Look = _art.Piece(k % 3 == 0 ? 0x33cc : 0x0bac), X = _x - 8, Y = _y + 16, Z = 24, Dx = fast * MathF.Cos(turn), Dy = fast * .7f * MathF.Sin(turn), Dz = 1.4f + k % 4 * .5f, Lasts = 64 });
            }
            var gone = _gone;
            _gone = null;
            _body.Remove();
            _body = null;
            gone?.Invoke((int)_x, (int)_y + 8);
            return;
        }
        Move(floor);
    }

    // what is left of him still falls when he is gone
    public override void Frame(Floor floor, bool dying)
    {
        if (_body == null && _shards.Count > 0)
        {
            MoveShards(floor);
        }
    }

    // where the engine takes him to be: his forehead
    private void Move(Floor floor)
    {
        _body.X = floor.ToWorldX((int)MathF.Round(_x) - 8);
        _body.Y = floor.ToWorldY((int)MathF.Round(_y) + 12);
        _body.Z = 0;
        _body.RecoilTimer = 0;
        // the tail: from behind his head up, each part a little further round than the one before
        float calm = .75f * MathF.Sin(_swing);
        for (int k = 0; k < Tail; k++)
        {
            float part = 1 - k / (float)Tail, turn = (_whip == 0 ? calm : _whip) * (_whip == 0 ? part : MathF.Pow(part, .6f)), reach = _reach * part;
            // (0 is up; behind his head it begins)
            _tail[k] = (_x - 8 + reach * MathF.Sin(turn), _y - 40 - reach * MathF.Cos(turn) * .9f);
        }
    }

    // the jewel is what is hit; all of him is hard to run into
    private void Touch(Floor floor)
    {
        if (_does is Does.Sleeps or Does.Wakes)
        {
            return;
        }
        _body.CheckHitByLink();
        if (_does != Does.Sweeps && (BossArt.Meets(floor, _x, _y - 8, 30, 24) || BossArt.Meets(floor, _x, _y + 19, 9, 6)))
        {
            BossArt.Strike(_body, floor, _x, _y);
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
            shard.Dz -= .13f;
            if (shard.Z > 0)
            {
                continue;
            }
            int tile = (int)(shard.Y + 14) / 8 * 64 + (int)(shard.X + 8) / 8;
            if ((uint)tile > 4095 || floor.Storey.M[tile] != Storey.Floor)
            {
                shard.Deep = 1;
                continue;
            }
            shard.Z = 0;
            shard.Dz = shard.Dz < -1 ? -shard.Dz * .5f : 0;
            (shard.Dx, shard.Dy) = (shard.Dx * .6f, shard.Dy * .6f);
        }
        _shards.RemoveAll(s => s.Deep > 170 || s.Age > s.Lasts);
    }

    // ---- his look

    public override void Draw(Floor floor)
    {
        if (_art == null || _body == null && _shards.Count == 0)
        {
            return;
        }
        foreach (var shard in _shards)
        {
            if (shard.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(shard.Look.GetPixels(), shard.Look.Width, shard.Look.Height, shard.X, shard.Y, shard.Deep, 1, Math.Min(180, (int)shard.Deep), 0xffb0a090));
            }
            else if (shard.Age < shard.Lasts - 30 || (shard.Age & 2) != 0)   // (it fades as the game's own things do)
            {
                BossArt.Shadow(floor, shard.X + 8, shard.Y + 14, 14, 6);
                Game.Graphics.DrawWorldStanding(shard.Look, 0, floor.ToWorldX((int)shard.X), floor.ToWorldY((int)(shard.Y - shard.Z)), floor.ToWorldY((int)shard.Y + 14));
            }
        }
        _shots.Draw(floor);
        if (_body is not { Exists: true } || _body.Health == 0 && _does != Does.Dies)
        {
            return;
        }
        // hit: his colours go round, as the game does it; dying: every other moment
        int hit = _body.HitFlash > 0 ? (_body.HitFlash & 7) << 9 : 0;
        float shake = _does is Does.Wakes && _masked || _does is Does.Dies or Does.Lifts ? _age / 2 % 2 * 2 - 1 : 0;
        float x = _x - 8 + shake, y = _y, foot = _does == Does.Dies ? _y - 90 : _y + 46;   // (dying: behind the explosions)
        BossArt.Shadow(floor, _x, _y + 34, 84, 30, 90);
        void Put(float px, float py, int word, bool big = true) => _art.Draw(floor, word ^ hit, px, py, foot, big);
        // from the back to the front: legs, trunk, mouth, mask, eyes, tail
        for (int k = 0; k < s_legs.Length; k++)
        {
            var (lx, ly, tile, mirror) = s_legs[k];
            int phase = (int)(_step * 2 + k * 8) & 31, up = phase < 8 ? phase : phase < 24 ? 8 : 32 - phase;
            float ground = ly + up - (k == (_side < 0 ? 1 : 3) ? _lift : 0);
            Put(x + lx, y + ground, (mirror | 0x0b) << 8 | tile);
            Put(x + lx, y + ground + 16, (mirror | 0x0b) << 8 | tile + 2);
        }
        if (_does == Does.Opens)
        {
            float open = Math.Min(10, Math.Min(_age / 3f, (_lasts - _age) / 3f));
            Put(x, y + 0x13 + open, 0x0baa);
        }
        foreach (var (px, py, word) in s_trunk)
        {
            Put(x + px, y + py, word);
        }
        if (_does == Does.Opens && _age is > 16 and < 46)
        {
            _art.Draw(floor, (_age & 4) != 0 ? 0x33cc : 0x73cc, x, y + 28, foot);
        }
        if (_masked)
        {
            foreach (var (px, py, word) in s_mask)
            {
                Put(x + px, y + py, word);
            }
        }
        int look = s_eye[Tower.Now.Frame >> 2 & 7];
        _art.Draw(floor, 0x3b00 | look, x - 3, y + 0x14, foot, false);
        _art.Draw(floor, 0x7b00 | look, x + 11, y + 0x14, foot, false);
        for (int k = Tail - 1; k >= 0; k--)
        {
            Put(_tail[k].X + shake, _tail[k].Y, 0x0b00 | (k == 0 ? 0xe4 : 0xac));
        }
    }

    private static (int X, int Y) Feet(Floor floor) => (floor.LinkAt.X + 8, floor.LinkAt.Y + 16);

    // under his feet no square goes
    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        if (_body == null)
        {
            yield break;
        }
        for (int k = 0; k < 9; k++)
        {
            yield return ((int)_x - 36 + k % 3 * 28, (int)_y - 16 + k / 3 * 24);
        }
    }

    // ---- for the robot

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_body == null || _does is Does.Sleeps or Does.Wakes)
        {
            return (256, 384);
        }
        if (_does is Does.Sweeps or Does.Waves)
        {
            return null;
        }
        // before him first, then at the jewel
        var (lx, ly) = Feet(floor);
        int side = Math.Sign(lx - _x), off = (int)Math.Abs(lx - _x);
        return off <= 11 ? ((int)_x, (int)_y + 16) : ly < _y + 44 ? ((int)_x + side * 60, (int)_y + 96) : ((int)_x - side * 38, ly);
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_body == null)
        {
            yield break;
        }
        yield return ((int)_x, (int)_y - 26, _does is Does.Waves or Does.Sweeps ? 114 : 44);
        foreach (var shot in _shots.Dangers)
        {
            yield return shot;
        }
    }
}
