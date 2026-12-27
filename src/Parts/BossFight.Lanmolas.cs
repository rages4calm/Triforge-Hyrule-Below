using Triforge.Api;

namespace HyruleBelow;

/// Lanmolas: three worms that live under the platform. A square cracks and rattles, one bursts out of it, flies in a bow
/// over the place where Link stands and goes through the floor again; the holes close after some seconds. Each has his own
/// share of the blows. Fewer of them are faster ones, and the last is angry: eight stones instead of four.
/// Where the game lets them fly is bound to one screen of 256 pixels; the way they go here, and their pictures, are ours.
internal sealed class LanmolasFight : BossFight
{
    private const int Share = 4;                 // blows each of them takes
    private const int Segments = 8;
    private const int EntryBack = 480;           // eight seconds, as the stones of this block
    private const int ExitBack = 170;
    private const int MostHoles = 5;             // more than that, and they go through whole stone
    private const float Gone = -84;              // so deep nobody is seen any more

    // the game's own tiles: a head and a tail's end in eight looks and their mirrors, dust, the earth that rises
    private static readonly byte[] s_head = [0xc4, 0xe2, 0xc2, 0xe0, 0xc0, 0xe0, 0xc2, 0xe2, 0xc4, 0xe2, 0xc2, 0xe0, 0xc0, 0xe0, 0xc2, 0xe2];
    private static readonly byte[] s_tail = [0xcc, 0xe4, 0xca, 0xe6, 0xc8, 0xe6, 0xca, 0xe4, 0xcc, 0xe4, 0xca, 0xe6, 0xc8, 0xe6, 0xca, 0xe4];
    private static readonly byte[] s_mirror = [0xc0, 0xc0, 0xc0, 0xc0, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40];
    private static readonly int[] s_earth = [0x31ce, 0x71ce, 0x31ec, 0x71ec, 0x31ee, 0x71ee];

    private static readonly (int X, int Y)[] s_beside = [(32, 0), (-32, 0), (0, 32), (0, -32)];

    private enum Does { Waits, Warns, Flies, Dives, Dies, Dead }

    private sealed class Worm
    {
        public Sprite Body;
        public int Number, Left, Age, Wait, Lasts;
        public Does Does;
        public (int X, int Y) From, To;          // the squares he comes out of and goes into
        public float X, Y, Z, BendX, BendY;      // his head: left upper corner of 16 x 16
        public readonly List<(float X, float Y, float Z)> Trail = new();
        public Action<int, int> Gone;
        public int Parts = Segments;             // so many are left while he dies
    }

    private sealed class Dust { public float X, Y; public int Age; }

    private readonly List<Worm> _worms = new();
    private readonly List<Dust> _dust = new();
    private readonly BossShots _shots = new();
    private readonly Random _dice = new();
    private ModImage[] _stones;
    private BossArt _art;
    private Boss _boss;
    private int _ready;                          // frames since Link stands on the platform

    public override int[] Floors => [20];
    public override string Name => "Lanmolas";
    public override SpriteId Id => SpriteId.Lanmolas;
    public override int Room => 51;
    public override (int X, int Y, int Subtype)[] Places => [(12, 20, 0), (16, 20, 0), (20, 20, 0)];
    public override int BlowsOn(int floor) => 3 * Share;
    public override bool BreaksTheFloor => false;   // (they do it themselves)
    public override string Greeting(Floor floor) => "Mind the floor. It has worms.";

    private int Living => _worms.Count(w => w.Left > 0);

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        _boss = boss;
        _art ??= BossArt.Of(Id);
        _stones = BossArt.Stones(floor);
        // who has how many wounds; when that is not known (the tests), one after the other
        var notes = floor.Record.Notes;
        int all = floor.Record.Wounds;
        if (Enumerable.Range(0, 3).Sum(k => notes.GetValueOrDefault("lanmolas." + k)) != all)
        {
            for (int k = 0; k < 3; k++)
            {
                notes["lanmolas." + k] = Math.Clamp(all - k * Share, 0, Share);
            }
        }
        int number = 0;
        foreach (var body in Game.Actors.Sprites.Where(IsHis).OrderBy(s => s.Slot).Take(3).ToArray())
        {
            var worm = new Worm { Body = body, Number = number, Left = Share - notes.GetValueOrDefault("lanmolas." + number), Wait = 20 + 90 * number };
            number++;
            if (worm.Left <= 0)
            {
                body.Remove();
                continue;
            }
            Hide(worm);
            body.Health = 100;
            body.Behavior = Behavior.From(_ => Act(floor, worm));
            _worms.Add(worm);
        }
    }

    public override void End()
    {
        _worms.Clear();
        _dust.Clear();
        _shots.Clear();
        _boss = null;
        _ready = 0;
    }

    // ---- his blows

    public override int Count(Floor floor, Sprite foe, DamageArgs blow)
    {
        if (_worms.Find(w => w.Body == foe) is not { Left: > 0, Does: Does.Flies or Does.Dives } worm)
        {
            return 0;
        }
        int whole = Math.Min(worm.Left, base.Count(floor, foe, blow));
        worm.Left -= whole;
        floor.Record.Notes["lanmolas." + worm.Number] = Share - worm.Left;
        return whole;
    }

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        if (_worms.Find(w => w.Body == foe) is { Left: 0 } worm)
        {
            blow.Cancel = true;
            Dies(worm, null);
            _boss.CrackRim(floor.LinkAt.X + 8, floor.LinkAt.Y + 60, 2);
            Tower.Say($"floor {floor.Number}: worm {worm.Number} is beaten, {Living} are left");
        }
        else if (left % 3 == 0)
        {
            _boss.CrackRim(floor.LinkAt.X + 8, floor.LinkAt.Y + 60, 1);
        }
    }

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        if (_worms.Find(w => w.Body == foe) is { } worm)
        {
            Dies(worm, gone);
            // (the last blow of all is the last one's; whoever is left all the same goes with him)
            foreach (var other in _worms.Where(w => w != worm && w.Does != Does.Dead))
            {
                other.Left = 0;
                other.Does = Does.Dead;
                other.Body.Remove();
            }
        }
        else
        {
            base.Die(floor, foe, gone);
        }
    }

    private void Dies(Worm worm, Action<int, int> gone)
    {
        Engine.FixExplosions();
        worm.Does = Does.Dies;
        worm.Age = 0;
        worm.Gone = gone;
        Hide(worm);
        // (he may have been half in the floor: what is seen of him is what bursts)
        worm.Z = Math.Max(worm.Z, 0);
    }

    // nobody can touch him
    private static void Hide(Worm worm)
    {
        worm.Body.Untouchable = worm.Body.IgnoresProjectiles = true;
        worm.Body.Z = 255;
    }

    // ---- what they do (inside the engine's own turn of each: it stands still when the game does)

    private void Act(Floor floor, Worm worm)
    {
        if (Tower.Now.Here != floor || _boss == null)
        {
            return;
        }
        if (worm.Body == _worms.FirstOrDefault(w => w.Does != Does.Dead)?.Body)
        {
            _ready = floor.LinkAt.Y > 194 ? _ready + 1 : _ready;
            _shots.Move(floor);
            _dust.RemoveAll(d => ++d.Age > 27);
        }
        worm.Age = _ready > 30 ? worm.Age + 1 : 0;
        switch (worm.Does)
        {
            case Does.Waits when worm.Age > worm.Wait && !_boss.IsDying:
                Warn(floor, worm);
                break;
            case Does.Warns when worm.Age >= worm.Lasts:
                Burst(floor, worm);
                break;
            case Does.Flies:
                Fly(floor, worm);
                break;
            case Does.Dives:
                Dive(floor, worm);
                break;
            case Does.Dies:
                Fall(floor, worm);
                break;
        }
    }

    // the square he comes out of: near Link, never under him, and the platform holds without it
    private void Warn(Floor floor, Worm worm)
    {
        var (lx, ly) = Feet(floor);
        (int X, int Y)? best = null;
        float most = float.MinValue;
        foreach (var (x, y) in Squares())
        {
            float far = Far(x + 16, y + 16, lx, ly);
            if (far is < 52 or > 170 || !_boss.MayOpen(x, y) || _worms.Exists(w => w != worm && w.Does is Does.Warns or Does.Flies && (w.From == (x, y) || w.To == (x, y))))
            {
                continue;
            }
            float worth = -Math.Abs(far - 84) - 25 * Holes(x, y) + 40 * _dice.NextSingle();
            if (worth > most)
            {
                (most, best) = (worth, (x, y));
            }
        }
        if (best is not { } at)
        {
            worm.Age = worm.Wait - 20;   // (too many holes now: a moment later)
            return;
        }
        worm.From = at;
        worm.Lasts = Living switch { 3 => 74, 2 => 64, _ => 54 };
        worm.Does = Does.Warns;
        worm.Age = 0;
        (worm.X, worm.Y, worm.Z) = (at.X + 8, at.Y + 8, -30);
        _boss.Open(at.X, at.Y, worm.Lasts, EntryBack);
        Game.Sound.PlayEffect(SoundEffect.Quake);
    }

    private void Burst(Floor floor, Worm worm)
    {
        var (lx, ly) = Feet(floor);
        int fx = worm.From.X + 16, fy = worm.From.Y + 16;
        // he goes down again beyond Link: his way leads over him, or close by
        (int X, int Y) best = worm.From;
        float most = float.MinValue;
        foreach (var (x, y) in Squares())
        {
            float far = Far(x + 16, y + 16, fx, fy);
            if (far is < 88 or > 230 || !_boss.IsThere(x, y))
            {
                continue;
            }
            float ux = (x + 16 - fx) / far, uy = (y + 16 - fy) / far;
            float along = (lx - fx) * ux + (ly - fy) * uy, beside = Math.Abs((lx - fx) * uy - (ly - fy) * ux);
            float worth = -Math.Abs(beside - 12) - (along < 20 ? 60 : 0) - Math.Abs(far - along - 56) * .6f + 26 * _dice.NextSingle() + (_boss.MayOpen(x, y) ? 40 : 0);
            if (worth > most)
            {
                (most, best) = (worth, (x, y));
            }
        }
        worm.To = best;
        float way = Math.Max(1, Far(best.X + 16, best.Y + 16, fx, fy)), speed = Living switch { 3 => 1.1f, 2 => 1.25f, _ => 1.4f };
        float bend = (_dice.Next(2) * 2 - 1) * (14 + 14 * _dice.NextSingle());
        worm.BendX = -(best.Y + 16 - fy) / way * bend;
        worm.BendY = (best.X + 16 - fx) / way * bend;
        worm.Does = Does.Flies;
        worm.Age = 0;
        worm.Lasts = (int)Math.Max(50, way / speed);
        worm.Trail.Clear();
        worm.Body.Untouchable = worm.Body.IgnoresProjectiles = false;
        if (Squares().Count(s => !_boss.IsThere(s.X, s.Y)) < MostHoles && _boss.MayOpen(best.X, best.Y))
        {
            _boss.Open(best.X, best.Y, worm.Lasts + 2, ExitBack);
        }
        _dust.Add(new Dust { X = fx - 8, Y = fy - 8 });
        Game.Sound.PlayEffect(SoundEffect.Crash);
        int count = Living == 1 ? 8 : 4;
        for (int k = 0; k < count; k++)
        {
            float turn = MathF.PI / 4 + k * MathF.Tau / count;
            _shots.Add([_stones[k % _stones.Length]], fx, fy, 4, 1.7f * MathF.Cos(turn), 1.7f * MathF.Sin(turn), 1.5f, 150, true);
        }
    }

    private void Fly(Floor floor, Worm worm)
    {
        float t = Math.Min(1, worm.Age / (float)worm.Lasts), bow = 4 * t * (1 - t);
        worm.X = worm.From.X + 8 + (worm.To.X - worm.From.X) * t + worm.BendX * bow;
        worm.Y = worm.From.Y + 8 + (worm.To.Y - worm.From.Y) * t + worm.BendY * bow;
        worm.Z = -20 + 50 * MathF.Pow(Math.Max(0, MathF.Sin(MathF.PI * t)), .55f) + 5 * MathF.Sin(t * 4 * MathF.PI);
        Follow(floor, worm);
        if (t >= 1)
        {
            worm.Does = Does.Dives;
            worm.Age = 0;
            _dust.Add(new Dust { X = worm.X, Y = worm.Y });
            Game.Sound.PlayEffect(SoundEffect.Land);
        }
    }

    private void Dive(Floor floor, Worm worm)
    {
        worm.Z -= Living switch { 3 => 1.6f, 2 => 2, _ => 2.4f };
        Follow(floor, worm);
        if (Part(worm, Segments - 1).Z < Gone)
        {
            worm.Does = Does.Waits;
            worm.Age = 0;
            worm.Wait = (Living switch { 3 => 50, 2 => 34, _ => 16 }) + _dice.Next(24);
            worm.Trail.Clear();
            Hide(worm);
        }
    }

    // the head is where he is hit and hits; the rest follows its way
    private void Follow(Floor floor, Worm worm)
    {
        worm.Trail.Add((worm.X, worm.Y, worm.Z));
        if (worm.Trail.Count > 200)
        {
            worm.Trail.RemoveAt(0);
        }
        var body = worm.Body;
        body.X = floor.ToWorldX((int)MathF.Round(worm.X));
        body.Y = floor.ToWorldY((int)MathF.Round(worm.Y));
        body.Z = worm.Z < 0 ? 255 : (int)worm.Z;
        body.RecoilTimer = 0;
        if (worm.Z >= 0)
        {
            int stunned = Game.Memory.link_incapacitated_timer;
            body.CheckContactWithLink();
            if (Game.Memory.link_incapacitated_timer > stunned && Game.Memory.link_auxiliary_state == 1)
            {
                // half as far as others throw him: here is a hole on every side
                Game.Link.VelocityX /= 2;
                Game.Link.VelocityY /= 2;
            }
        }
    }

    // he hangs in the air, and his parts burst one after the other from the tail on
    private void Fall(Floor floor, Worm worm)
    {
        worm.Body.HitFlash = 20;
        if (worm.Age % 8 == 0)
        {
            for (int k = worm.Parts - 1; k >= 0; k--)
            {
                var (x, y, z) = Part(worm, k);
                worm.Parts = k;
                if (z >= 0 || k == 0)
                {
                    BossArt.Explode(worm.Body, floor, x, y - Math.Max(0, z));
                    break;
                }
            }
        }
        if (worm.Parts == 0 && worm.Age % 8 == 7)
        {
            worm.Does = Does.Dead;
            int x = (int)worm.X + 8, y = (int)worm.Y + 8;
            var gone = worm.Gone;
            if (Living > 0 || gone == null)
            {
                worm.Body.Remove();
            }
            gone?.Invoke(x, y);
        }
    }

    // a part of him, 0 the head, each 8 pixels of the way behind the one before
    private static (float X, float Y, float Z) Part(Worm worm, int number)
    {
        float left = number * 8;
        for (int k = worm.Trail.Count - 1; k > 0; k--)
        {
            var (a, b) = (worm.Trail[k], worm.Trail[k - 1]);
            float dx = b.X - a.X, dy = b.Y - b.Z - a.Y + a.Z, far = Math.Max(.01f, MathF.Sqrt(dx * dx + dy * dy));
            if (left <= far)
            {
                float t = left / far;
                return (a.X + dx * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
            }
            left -= far;
        }
        // (he is not all out of the hole yet)
        return worm.Trail.Count == 0 ? (worm.X, worm.Y, Gone) : (worm.Trail[0].X, worm.Trail[0].Y, worm.Trail[0].Z - left);
    }

    // ---- his look

    public override void Draw(Floor floor)
    {
        if (_art == null)
        {
            return;
        }
        foreach (var worm in _worms)
        {
            if (worm.Does == Does.Warns)
            {
                int look = s_earth[Math.Clamp(worm.Age * s_earth.Length / worm.Lasts, 0, 5)];
                _art.Draw(floor, look, worm.From.X + 8, worm.From.Y + 8, worm.From.Y + 8);
            }
            else if (worm.Does is Does.Flies or Does.Dives or Does.Dies && worm.Trail.Count > 0)
            {
                DrawWorm(floor, worm);
            }
        }
        foreach (var dust in _dust)
        {
            // two halves that fly apart
            int step = Math.Min(3, dust.Age / 7), wide = step switch { 0 => 8, 1 => 10, 2 => 16, _ => 24 };
            bool big = step < 3;
            int word = big ? step < 2 ? 0x31e8 : 0x31ea : 0x31ea;
            _art.Draw(floor, word, dust.X - wide, dust.Y - (step == 3 ? -3 : 1), dust.Y + 18, big);
            _art.Draw(floor, word | 0x4000, dust.X + wide + (big ? 0 : 8), dust.Y - (step == 3 ? -3 : 1), dust.Y + 18, big);
        }
        _shots.Draw(floor);
    }

    private void DrawWorm(Floor floor, Worm worm)
    {
        int colors = worm.Body.Exists ? worm.Body.OamFlags & 0xf : 0xd;
        if (worm.Body.Exists && worm.Body.HitFlash > 0)
        {
            colors ^= worm.Body.HitFlash * 2 & 0xe;
        }
        // from the tail to the head: who is drawn later is in front
        var before = Part(worm, worm.Parts);
        for (int k = worm.Parts - 1; k >= 0; k--)
        {
            var part = Part(worm, k);
            float dx = part.X - before.X, dy = part.Y - part.Z - before.Y + before.Z;
            int way = (int)MathF.Round(MathF.Atan2(dy, dx) / MathF.Tau * 16) & 15;
            before = part;
            int word = (s_mirror[way] | 0x30 | colors) << 8 | (k == 0 ? s_head[way] : k == Segments - 1 ? s_tail[way] : 0xc6);
            if (part.Z < -1)
            {
                if (part.Z > Gone)
                {
                    _art.Below(word, part.X, part.Y, -part.Z);
                }
                continue;
            }
            BossArt.Shadow(floor, part.X + 8, part.Y + 13, 14, 7, 54);
            _art.Draw(floor, word, part.X, part.Y - part.Z, Math.Max(part.Y, worm.Y) + 16);
        }
    }

    // ---- places

    private static IEnumerable<(int X, int Y)> Squares()
    {
        // (not the row before the hall: there he would hang in its wall)
        for (int k = 10; k < 80; k++)
        {
            yield return (96 + k % 10 * 32, 208 + k / 10 * 32);
        }
    }

    // so many open squares beside this one
    private int Holes(int x, int y) => s_beside.Count(d => !_boss.IsThere(x + d.X, y + d.Y));

    private static (int X, int Y) Feet(Floor floor) => (floor.LinkAt.X + 8, floor.LinkAt.Y + 16);

    private static float Far(float x, float y, float toX, float toY) => MathF.Sqrt((x - toX) * (x - toX) + (y - toY) * (y - toY));

    // under who is on the floor or coming out of it no square of the rim goes
    public override IEnumerable<(int X, int Y)> Bodies(Floor floor) => _worms.Where(w => w.Does is Does.Flies or Does.Dives && w.Z < 10).Select(w => ((int)w.X, (int)w.Y));

    // ---- for the robot

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_ready < 30)
        {
            return (256, 330);
        }
        var (lx, ly) = Feet(floor);
        var near = _worms.Where(w => w.Does == Does.Flies && w.Z >= 0 && Far(w.X + 8, w.Y - w.Z + 8, lx, ly) < 70).OrderBy(w => Far(w.X + 8, w.Y - w.Z + 8, lx, ly)).FirstOrDefault();
        // (in a corner, or in the hall, none of them comes near him: back to the middle)
        return near == null ? Far(lx, ly, 256, 330) > 70 ? (256, 330) : null : ((int)near.X + 8, (int)(near.Y - near.Z) + 8);
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        foreach (var worm in _worms)
        {
            if (worm.Does == Does.Warns)
            {
                yield return (worm.From.X + 16, worm.From.Y + 16, 42);
            }
            if (worm.Does == Does.Flies)
            {
                yield return (worm.To.X + 16, worm.To.Y + 16, 34);
                yield return ((int)worm.X + 8, (int)(worm.Y - worm.Z) + 8, 22);
            }
        }
        foreach (var shot in _shots.Dangers)
        {
            yield return shot;
        }
    }
}
