using Triforge.Api;

namespace HyruleBelow;

/// His earlier selves: written down place by place in each frame, not button by button. So one walks exactly where he walked,
/// whoever stands in the way this time, and a plate that was held is held again.
internal sealed partial class Repeat
{
    private sealed class Track
    {
        public int Take, Player;
        public readonly List<long> Steps = new();
    }

    private readonly List<Track> _tracks = new();
    private readonly HashSet<int> _struck = new();   // who has had this blow already (self and foe)

    // ---- written down: his body's place, his picture's place, his pose, whether his sword cuts and where he looks

    private static long Pack(int x, int y, int px, int py, int pose, int step, int facing, bool cuts, bool spins, int looks) =>
        (long)(x & 1023) | (long)(y & 1023) << 10 | (long)(px & 1023) << 20 | (long)(py & 1023) << 30 | (long)(pose & 63) << 40 | (long)(step & 63) << 46 | (long)(facing & 3) << 52 | (cuts ? 1L << 54 : 0) | (spins ? 1L << 55 : 0) | (long)(looks & 3) << 56;

    // he was not on his feet then: in a hole, or without a heart. His last place is kept (for the way back), but nobody is there
    private const long Away = 1L << 58;

    private static bool IsAway(long step) => (step & Away) != 0;

    private static (int X, int Y) BodyOf(long step) => ((int)(step & 1023), (int)(step >> 10 & 1023));

    private static (int X, int Y) PictureOf(long step) => ((int)(step >> 20 & 1023), (int)(step >> 30 & 1023));

    private static long StepOf(Track track, int time) => track.Steps[Math.Clamp(time, 0, track.Steps.Count - 1)];

    private static (int X, int Y) PlaceOf(Track track, int time) => BodyOf(StepOf(track, time));

    private void Take(Floor floor)
    {
        if (Crew.IsMany)
        {
            foreach (var track in _tracks)
            {
                if (track.Take == _take && track.Steps.Count > 0 && !(track.Player <= Crew.Count && Crew.Stands(Crew.All[track.Player - 1])))
                {
                    while (track.Steps.Count <= _time)
                    {
                        track.Steps.Add(track.Steps[^1] & ~(3L << 54) | Away);
                    }
                }
            }
        }
        foreach (var player in Crew.Standing)
        {
            var track = _tracks.Find(t => t.Take == _take && t.Player == player.Number);
            if (track == null)
            {
                _tracks.Add(track = new Track { Take = _take, Player = player.Number });   // (he came in the middle of it)
            }
            player.Do(link =>
            {
                int x = link.X - floor.ToWorldX(0), y = link.Y - floor.ToWorldY(0);
                var shown = link.Shown;
                int px = shown.X - floor.ToWorldX(0), py = shown.Y - shown.Z - floor.ToWorldY(0);
                if (Math.Abs(px - x) > 24 || Math.Abs(py - y) > 40)
                {
                    (px, py) = (x, y);   // (not drawn yet)
                }
                bool spins = link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;
                long step = Pack(x, y, px, py, (int)shown.Pose, shown.Step, (int)shown.Facing, link.IsSwingingSword || spins, spins, (int)link.Facing);
                while (track.Steps.Count < _time)
                {
                    track.Steps.Add(track.Steps.Count > 0 ? track.Steps[^1] : step | Away);
                }
                track.Steps.Add(step);
            });
        }
    }

    // the time runs faster: he still stands there
    private void Same()
    {
        foreach (var track in _tracks)
        {
            if (track.Take == _take && track.Steps.Count > 0)
            {
                track.Steps.Add(track.Steps[^1] & ~(3L << 54));
            }
        }
    }

    // the earlier ones have all come to where they stay
    private bool Settled(int time) => _tracks.TrueForAll(t => t.Take == _take || t.Steps.Count == 0 || PlaceOf(t, time) == PlaceOf(t, int.MaxValue));

    // ---- what they do

    private void Act(Floor floor, Again again)
    {
        foreach (var track in _tracks)
        {
            if (track.Take >= _take || track.Steps.Count == 0)
            {
                continue;
            }
            long step = StepOf(track, _time);
            if (IsAway(step))
            {
                continue;
            }
            var (x, y) = BodyOf(step);
            bool cuts = (step >> 54 & 1) != 0, angry = again.Grudge && track.Take == 0 && track.Player == 1 && _take >= 2;
            if (angry && PlaceOf(track, int.MaxValue) == (x, y))
            {
                Grudge(floor, x, y);
                cuts = _slap is > 3 and < 12;
                if (cuts)
                {
                    Cut(floor, track, x, y, _faces, false);
                }
            }
            else if (cuts)
            {
                Cut(floor, track, x, y, (int)(step >> 56 & 3), (step >> 55 & 1) != 0);
            }
            if (!cuts)
            {
                int key = KeyOf(track) * 64;
                _struck.RemoveWhere(s => s >= key && s < key + 64);
            }
            Aside(floor, x, y);
        }
    }

    private static int KeyOf(Track track) => track.Take * 8 + track.Player;

    private bool _own;   // the blow comes from a self: half a heart, and never the last one

    // his sword, as it was: it hits whoever is there now
    private void Cut(Floor floor, Track track, int x, int y, int facing, bool spins)
    {
        int cx = x + 8, cy = y + 16, key = KeyOf(track) * 64;
        bool Hits(int tx, int ty, int half)
        {
            float dx = tx - cx, dy = ty - cy;
            if (spins)
            {
                return dx * dx + dy * dy < (30 + half) * (30 + half);
            }
            return (Facing)facing switch
            {
                Facing.Up => dy < 2 && dy > -26 - half && Math.Abs(dx) < 11 + half,
                Facing.Down => dy > -2 && dy < 26 + half && Math.Abs(dx) < 11 + half,
                Facing.Left => dx < 2 && dx > -26 - half && Math.Abs(dy) < 11 + half,
                _ => dx > -2 && dx < 26 + half && Math.Abs(dy) < 11 + half,
            };
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.Kind == ActorKind.Enemy && foe.ModType == null && foe.Slot < 16 && foe.State is SpriteState.Active or SpriteState.Stunned && !_struck.Contains(key + foe.Slot)
                && Hits(foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 10, 6) && Bestiary.Of(foe.GameType) is not { Role: FoeRole.Trap })
            {
                _struck.Add(key + foe.Slot);
                Blows.Strike(foe, 1);
            }
        }
        foreach (var player in Crew.Standing)
        {
            if (!_struck.Contains(key + 32 + player.Number) && Hits(player.X - floor.ToWorldX(0) + 8, player.Y - floor.ToWorldY(0) + 16, 4))
            {
                _struck.Add(key + 32 + player.Number);
                Hurts(player);
            }
        }
    }

    private void Hurts(LinkPlayer player)
    {
        player.Do(link =>
        {
            if (link.Blinking == 0 && link.State == LinkState.Ground)
            {
                _own = true;
                link.Damage(4);
            }
        });
    }

    public override void Hurt(DamageArgs blow)
    {
        if (_phase == Phase.Back || _hurries)
        {
            blow.Cancel = true;
            return;
        }
        if (!_own || blow.Attacker != null)
        {
            return;
        }
        _own = false;
        blow.Amount = 4;
        if (Game.Link.Health <= 4)
        {
            blow.Cancel = true;   // (nobody faints of himself)
        }
    }

    // Two cannot stand in one place: whoever is there now gives way, only to where he can stand.
    private static void Aside(Floor floor, int x, int y)
    {
        foreach (var player in Crew.Standing)
        {
            int lx = player.X - floor.ToWorldX(0), ly = player.Y - floor.ToWorldY(0), dx = lx - x, dy = ly - y;
            if (Math.Abs(dx) >= 13 || Math.Abs(dy) >= 11 || !IsOnGround(player))
            {
                continue;
            }
            int sx = dx >= 0 ? 1 : -1, sy = dy >= 0 ? 1 : -1;
            bool across = 13 - Math.Abs(dx) <= 11 - Math.Abs(dy);
            var (nx, ny) = across ? (lx + sx, ly) : (lx, ly + sy);
            if (!floor.Stand(nx, ny + 8))
            {
                (nx, ny) = across ? (lx, ly + sy) : (lx + sx, ly);
                if (!floor.Stand(nx, ny + 8))
                {
                    continue;   // (then they share it)
                }
            }
            player.Do(link => (link.X, link.Y) = (floor.ToWorldX(nx), floor.ToWorldY(ny)));
        }
    }

    // ---- the first one does not like the third one (83)

    private static readonly string[] s_grudge =
    [
        "Not him again.", "I was here first.", "He copies everything I do.", "This is MY plate.", "Look at him. Who walks like that?", "I have a second boot, you know.",
    ];

    private int _anger, _slap, _faces, _thrown, _aimX, _aimY, _flight, _flown;
    private float _bootX, _bootY;
    private readonly List<(int X, int Y, int Turn)> _boots = new();

    private void Calm()
    {
        (_anger, _slap, _thrown, _flight, _flown) = (0, 0, 0, 0, 0);
        _boots.Clear();
    }

    private void Grudge(Floor floor, int x, int y)
    {
        var who = Crew.Nearest(floor.ToWorldX(x), floor.ToWorldY(y));
        if (who == null)
        {
            return;
        }
        int lx = who.X - floor.ToWorldX(0), ly = who.Y - floor.ToWorldY(0), dx = lx - x, dy = ly - y;
        _slap = Math.Max(0, _slap - 1);
        if (_slap == 0)
        {
            _faces = (int)(Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? Facing.Right : Facing.Left : dy > 0 ? Facing.Down : Facing.Up);
        }
        // the boot in the air
        if (_flight > 0 && ++_flown >= _flight)
        {
            _flight = 0;
            _boots.Add((_aimX, _aimY, _thrown & 3));
            if (_boots.Count > 6)
            {
                _boots.RemoveAt(0);
            }
            Game.Sound.PlayEffect(SoundEffect.Thud);
            foreach (var player in Crew.Standing)
            {
                if (Math.Abs(player.X - floor.ToWorldX(_aimX) + 2) < 14 && Math.Abs(player.Y - floor.ToWorldY(_aimY) + 10) < 13)
                {
                    Hurts(player);
                }
            }
        }
        if (Math.Abs(dx) < 27 && Math.Abs(dy) < 27)
        {
            if (_slap == 0 && _anger % 50 == 20)
            {
                _slap = 14;
                Game.Sound.PlayEffect(SoundEffect.SwordSwing1);
            }
            _anger++;
            return;
        }
        int beat = ++_anger % 120;
        if (beat == 30)
        {
            if (_thrown % 2 == 0)
            {
                Tower.Part<OddOnes>().SayAt(s_grudge[_thrown / 2 % s_grudge.Length], floor.ToWorldX(x) + 8, floor.ToWorldY(y) - 8, 110);
            }
        }
        if (beat == 60 && _flight == 0)
        {
            (_bootX, _bootY) = (x + 2, y - 10);
            (_aimX, _aimY) = (lx + 2, ly + 10);
            _flight = 34 + (Math.Abs(dx) + Math.Abs(dy)) / 8;
            (_flown, _thrown) = (0, _thrown + 1);
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
    }

    // ---- how they look

    private void ShowSelves(Floor floor, Again again)
    {
        bool back = _phase == Phase.Back;
        int ends = _phase == Phase.Done ? _gone : 0;
        foreach (var (x, y, turn) in _boots)
        {
            Game.Graphics.DrawWorldStanding(RepeatArt.Boots[turn], 0, floor.ToWorldX(x), floor.ToWorldY(y), floor.ToWorldY(y));
        }
        foreach (var track in _tracks)
        {
            if (track.Steps.Count == 0 || track.Take == _take && !back && _phase != Phase.Done || _phase == Phase.Done && (track.Take == _take || ends > 110 && ends / 3 % 2 == 0))
            {
                continue;   // (that one is he himself; and at the end they go out like lamps)
            }
            long step = StepOf(track, _time);
            if (IsAway(step))
            {
                continue;
            }
            var (x, y) = PictureOf(step);
            var (pose, at, facing) = ((BodyPose)(step >> 40 & 63), (int)(step >> 46 & 63), (Facing)(step >> 52 & 3));
            if (!back && again.Grudge && track.Take == 0 && _take >= 2 && _anger > 0 && _phase == Phase.Runs)
            {
                facing = (Facing)_faces;
                int beat = _anger % 120;
                (pose, at) = _slap > 0 ? (BodyPose.SwingingSword, (14 - _slap) * PlayerCharacter.StepsOf(BodyPose.SwingingSword) / 14)
                    : beat is > 38 and < 60 ? (BodyPose.Carrying, 0) : beat is >= 60 and < 74 ? (BodyPose.Throwing, 0) : (BodyPose.Walking, 0);
                if (beat is > 38 and < 60 && _flight == 0 && _slap == 0)
                {
                    Game.Graphics.DrawWorldStanding(RepeatArt.Boots[0], 0, floor.ToWorldX(x + 2), floor.ToWorldY(y - 9), floor.ToWorldY(y + 27));
                }
            }
            if (RepeatArt.Self(track.Take, pose, at, facing) is not { } look)
            {
                continue;
            }
            Game.Graphics.DrawWorld(look.Image, 0, floor.ToWorldX(x + look.X), floor.ToWorldY(y + look.Y), look.Style);
            if (back && _age % 2 == 0 && StepOf(track, _time + 24) is var late && PictureOf(late) is var (hx, hy) && Math.Abs(hx - x) + Math.Abs(hy - y) > 6)
            {
                // (it runs backwards: a trail of where he was)
                Game.Graphics.DrawWorld(look.Image, 0, floor.ToWorldX(hx + look.X), floor.ToWorldY(hy + look.Y), look.Faint);
            }
            else if (!back)
            {
                Game.Graphics.DrawWorldInFront(RepeatArt.Number(track.Take, Crew.IsMany && track.Player <= Crew.Count ? Crew.ColorOf(Crew.All[track.Player - 1]) : 0), 0, floor.ToWorldX(x + 5), floor.ToWorldY(y - 9), 2);
            }
        }
        if (_flight > 0)
        {
            float part = _flown / (float)_flight, bx = _bootX + (_aimX - _bootX) * part, by = _bootY + (_aimY - _bootY) * part, high = MathF.Sin(part * MathF.PI) * (26 + _flight * .4f);
            Game.Graphics.DrawWorldStanding(RepeatArt.Target(part), 0, floor.ToWorldX(_aimX - 8), floor.ToWorldY(_aimY - 4), floor.ToWorldY(_aimY - 12));
            Game.Graphics.DrawWorldStanding(RepeatArt.Shade, 0, floor.ToWorldX((int)bx + 1), floor.ToWorldY((int)by + 9), floor.ToWorldY((int)by));
            Game.Graphics.DrawWorldInFront(RepeatArt.Boots[_flown / 5 & 3], 0, floor.ToWorldX((int)bx), floor.ToWorldY((int)(by - high)), 2);
        }
        Sparks(floor);
    }

    // a little light where somebody begins

    private readonly List<(float X, float Y, float Dx, float Dy, int Age, int Take)> _sparks = new();

    private void Burst(Floor floor, int x, int y, int take)
    {
        for (int k = 0; k < 14; k++)
        {
            float way = k * MathF.Tau / 14;
            _sparks.Add((x, y, MathF.Cos(way) * 1.5f, MathF.Sin(way) * 1.1f, 0, take));
        }
    }

    private void Sparks(Floor floor)
    {
        for (int k = _sparks.Count - 1; k >= 0; k--)
        {
            var (x, y, dx, dy, age, take) = _sparks[k];
            if (age > 22)
            {
                _sparks.RemoveAt(k);
                continue;
            }
            _sparks[k] = (x + dx, y + dy, dx * .93f, dy * .93f, age + 1, take);
            Game.Graphics.DrawWorldInFront(Spark(take, age / 8), 0, floor.ToWorldX((int)x - 2), floor.ToWorldY((int)y - 2), 2);
        }
    }

    private static readonly Dictionary<int, ModImage> s_sparks = new();

    private static ModImage Spark(int take, int age)
    {
        if (!s_sparks.TryGetValue(take * 4 + age, out var image))
        {
            uint own = RepeatArt.Of(take);
            s_sparks[take * 4 + age] = image = age == 0 ? new GardenArt.Pad(4, 4).Box(1, 0, 2, 4, own).Box(0, 1, 4, 2, own).Box(1, 1, 2, 2, 0xffffffff).Image()
                : age == 1 ? new GardenArt.Pad(4, 4).Box(1, 1, 2, 2, 0xffffffff).Box(1, 2, 2, 1, own).Image() : new GardenArt.Pad(4, 4).Box(1, 1, 2, 2, own).Image();
        }
        return image;
    }
}
