using Triforge.Api;

namespace HyruleBelow;

/// Floor 100: he who has walked the tower behind him since floor 52 is up there already. Fourteen blows in three acts, kept
/// in the floor's record. First he does what Link did a moment ago; then he is Link in a mirror, and only the holes can
/// take him; then he walks by himself and has the same gifts. There is no bar: every blow makes the sky lighter.
/// (The second act is in LastFight.Mirror.cs, the third in LastFight.Himself.cs, what is seen in LastFight.Look.cs.)
internal sealed partial class LastFight : Part
{
    public override bool OnlyInHundred => true;

    /// So many blows end it; from the first number on he is the mirror, from the second on himself.
    public const int All = 14, Mirrors = 5, Alone = 9;

    private enum Act { None, Waits, Meets, Echo, Mirror, Himself, Ends }

    private readonly record struct Mark(float X, float Y, ActorPicture Look, Facing Way, int Sword);

    /// He takes so many frames to form; till then he is only seen.
    private const int Forms = 24;

    private static readonly (int X, int Y) s_stand = (248, 352);     // where he waits: about here the first night began
    private static readonly int[] s_behind = [100, 90, 78, 64, 50];  // so many frames he is behind Link, blow by blow

    // on the first visit: he turns round, two lines, his sword
    private const int Turns = 24, First = 44, Second = 156, Draws = 286, Begins = 322;

    private readonly Body _type = new();
    private readonly Dice _dice = new();
    private readonly Mark[] _trail = new Mark[256];
    private readonly List<string> _said = new();

    private Floor _floor;
    private LastSquares _squares;
    private Sprite _body;
    private IDisposable _reading;
    private Act _act;
    private int _t, _clock, _n;     // frames in this act, here, and of the trail
    private float _x, _y;           // his body's left upper corner, room pixels
    private Facing _way;
    private int _blade;             // his cut, as Link.SwordFrames
    private int _away, _forming;    // he is gone for so many frames; he has been forming for so many
    private int _safe, _flash, _held, _clanks;
    private bool _still;            // Link may do nothing
    private bool _caught;           // he has the gift as well: one fall does not count
    // several Links: he is the shadow of one of them at a time. Whose (his place in the row), for how long, the first of his
    // marks on the trail, and what has been struck towards the next whole blow
    private int _whose, _whoseFor, _fresh, _part;

    private int Wounds => _floor.Record.Wounds;
    private readonly BlowSigns _signs = new();
    private int _dry, _told;       // frames without a blow that counted, in this act; how often the voice has helped

    /// His blows on Link are lighter, but not on the hard climb.
    public int Softened(int full) => _act == Act.None || Modes.IsHard ? full : Math.Max(1, (int)MathF.Round(full * .6f));

    // the way to beat this act, when it takes too long (sooner for whoever has lost here before)
    private void Help()
    {
        int help = BossTips.HelpOn(_floor);
        if (_act is not (Act.Echo or Act.Mirror or Act.Himself) || help == 0 || ++_dry < (help == 1 ? 2400 : help == 2 ? 1200 : 600) + _told * 1800 || _told > 2)
        {
            return;
        }
        _told++;
        Tower.Hint(_act switch
        {
            Act.Echo => "He does what you did a moment ago. Please keep moving, let him come, and strike.",
            Act.Mirror => "No blade hurts a mirror. Please walk so that HE steps into a hole.",
            _ => "Please dodge first. Strike him when he is out of breath.",
        });
    }

    /// It goes on, and he can be struck now.
    public bool CanBeStruck => _act is Act.Echo or Act.Mirror or Act.Himself && _away == 0 && _forming >= Forms && _safe == 0;

    /// What the tests want to know: the act, his place, is he solid, is he out of breath?
    public (string Act, float X, float Y, bool Solid, bool Tired) Now => (_act.ToString(), _x, _y, _away == 0 && _forming >= Forms, _act == Act.Himself && _mood == Mood.Tired);

    public LastSquares Squares => _squares;

    // what Link's blows land on
    private sealed class Body : ModSpriteType
    {
        public override string Id => "LastShadow";
        public override int Health => 200;
        public override int ContactDamage => 0;
        public override bool StaysOffScreen => true;
        public override HitBoxShape? HitBoxShape => Triforge.Api.HitBoxShape.Box16x16;

        public override void OnSpawn(Sprite sprite)
        {
            sprite.NotAnEnemy = true;
            sprite.FallsInPits = false;
        }

        public override void Update(Sprite sprite)
        {
            if (Tower.Now.Part<LastFight>().CanBeStruck)
            {
                sprite.CheckHitByLink();
            }
        }
    }

    public override void Load() => Tower.Context.RegisterSprite(_type);

    public override void Begin(bool resumed)
    {
        Forget();
        _reading = Crew.Listen((input, _, _) =>
        {
            if (_still)
            {
                input.Held = Buttons.None;
            }
        });
    }

    public override void End()
    {
        _reading?.Dispose();
        _reading = null;
        Forget();
    }

    public override void Leave(Floor floor, Way way) => Forget();

    private void Forget()
    {
        if (_act != Act.None)
        {
            Game.Sound.PlayAmbient(AmbientSound.Stop);
        }
        if (_body is { Exists: true })
        {
            _body.Remove();
        }
        (_act, _still, _body, _floor, _squares) = (Act.None, false, null, null, null);
        _beams.Clear();
        _motes.Clear();
        _rests.Clear();
        _signs.Clear();
    }

    public override void Arrive(Floor floor, Way way)
    {
        Forget();
        if (floor.Number != 100 || floor.Record.Open || floor.Record.Wounds >= All || floor.Platform == null || Tower.Stage)
        {
            return;
        }
        (_floor, _squares, _act) = (floor, new LastSquares(floor), Act.Waits);
        (_t, _clock, _n, _away, _blade, _safe, _flash, _held, _clanks) = (0, 0, 0, 0, 0, 0, 0, 0, 0);
        (_x, _y, _way, _forming, _caught) = (s_stand.X, s_stand.Y, Facing.Down, Forms, false);
        (_whose, _whoseFor, _fresh, _part) = (0, 0, int.MinValue, 0);
        _said.Clear();
        _sky = 0;
        _own = (Tower.View.Night, Tower.View.Dusk, Tower.View.Dark);
        Tower.Part<Tunes>().Silence = true;
        Game.Sound.PlayAmbient(AmbientSound.Wind);
        _type.Spawn(floor.ToWorldX(s_stand.X), floor.ToWorldY(s_stand.Y), body => _body = body);
    }

    public override void Frame(Floor floor)
    {
        if (_act == Act.None || floor != _floor)
        {
            return;
        }
        if (Crew.IsMany)
        {
            FollowOne(floor);
        }
        else
        {
            Goes(floor);
        }
    }

    private void FollowOne(Floor floor)
    {
        _whoseFor++;
        if (!Fits(_whose) && NextOne())
        {
            // the one he followed lies there, or has left the roof: he takes shape again behind another one
            if (_act == Act.Echo)
            {
                Fade(Behind + 2);
            }
            else if (_act == Act.Mirror)
            {
                Afresh();
            }
        }
        Crew.As(_whose < Crew.Count && Crew.Stands(Crew.All[_whose]) ? Crew.All[_whose] : Crew.First, () => Goes(floor));
        if (_whoseFor < 70 && _act is Act.Echo or Act.Mirror or Act.Himself && _whose < Crew.Count)
        {
            FightCrew.Mark(Crew.All[_whose], _whoseFor);
        }
    }

    private bool Fits(int place) => place < Crew.Count && Crew.Stands(Crew.All[place]) && Crew.All[place].Y - _floor.ToWorldY(0) >= 212;

    /// Another one's turn to have him behind him. False: there is no other.
    private bool NextOne()
    {
        for (int k = 1; k < Crew.Count; k++)
        {
            int next = (_whose + k) % Crew.Count;
            if (Fits(next))
            {
                (_whose, _whoseFor, _fresh) = (next, 0, _n);
                return true;
            }
        }
        return false;
    }

    private void Goes(Floor floor)
    {
        _t++;
        _clock++;
        _now = LinkPicture.Now(true) ?? _now;
        if (_now == null)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        _trail[_n++ & 255] = new Mark(lx, ly, _now, Game.Link.Facing, Game.Link.SwordFrames);
        _squares.Frame();
        Help();
        _signs.Draw(floor);
        _safe = Math.Max(0, _safe - 1);
        _flash = Math.Max(0, _flash - 1);
        switch (_act)
        {
            case Act.Waits: Waits(lx, ly); break;
            case Act.Meets: Meets(); break;
            case Act.Echo: Echo(lx, ly); break;
            case Act.Mirror: Mirror(lx, ly); break;
            case Act.Himself: Himself(lx, ly); break;
            case Act.Ends: Ends(); break;
        }
        if (_act == Act.None)
        {
            return;
        }
        Beams();
        if (_body is { Exists: true })
        {
            _body.X = floor.ToWorldX((int)_x);
            _body.Y = floor.ToWorldY((int)_y + 5);
        }
    }

    private void Go(Act act)
    {
        (_act, _t, _dry, _told) = (act, 0, 0, 0);
        Tower.Say($"floor 100: {act}, {Wounds} of {All}");
    }

    private void Once(string line)
    {
        if (!_said.Contains(line))
        {
            _said.Add(line);
            Tower.Announce(line);
        }
    }

    // ---- before it

    // he looks over the land; who comes near makes him turn round, or who waits too long
    private void Waits(int lx, int ly)
    {
        Stand("Down");
        if (Crew.IsMany ? Crew.Is(Comes) : Comes())
        {
            Go(Act.Meets);
            _still = Wounds == 0;
        }
    }

    private bool Comes()
    {
        var (lx, ly) = _floor.LinkAt;
        int dx = lx - s_stand.X, dy = ly - s_stand.Y;
        return ly > 214 && (dx * dx + dy * dy < 62 * 62 || _t > 900);
    }

    private void Meets()
    {
        bool before = Wounds > 0;
        int t = before ? _t + (_t < 20 ? Turns - 4 : Draws - 20) : _t;
        _held = (Tower.HeldByAny & Buttons.A) != 0 ? _held + 1 : 0;
        if (!before && t > 8 && t < Draws - 1 && ((Tower.PressedByAny & Buttons.Start) != 0 || _held > 24))
        {
            Tower.Part<Voice>().Hush();
            _t = t = Draws - 1;
        }
        if (t == First)
        {
            Tower.Announce("Welcome to floor 100.");
        }
        if (t == Second)
        {
            Tower.Announce("Somebody is already here.");
        }
        if (t == Draws)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordShine);
        }
        if (t < Turns)
        {
            Stand("Down");
        }
        else if (t < Turns + 9)
        {
            Stand("Left");
        }
        else if (t < Draws)
        {
            Stand("Up");
        }
        else
        {
            _way = Facing.Up;
            var (look, flip) = Tower.Part<Gifts>().Find("cut", "Up", Math.Min(.6f, (t - Draws) / 16f));
            Show(look, flip);
        }
        if (t < Begins)
        {
            return;
        }
        _still = false;
        Tower.Part<Tunes>().Silence = false;
        Tower.Part<Tunes>().Instead = MusicTrack.GanonFight;
        Next();
        if (_act == Act.Echo)
        {
            Vanish(s_behind[0]);
        }
    }

    // the act that belongs to his wounds
    private void Next()
    {
        Go(Wounds >= All ? Act.Ends : Wounds >= Alone ? Act.Himself : Wounds >= Mirrors ? Act.Mirror : Act.Echo);
        switch (_act)
        {
            case Act.Mirror: BeginMirror(); break;
            case Act.Himself: BeginHimself(); break;
            case Act.Ends: BeginEnd(); break;
        }
    }

    // ---- the first act: he does what Link did

    private void Echo(int lx, int ly)
    {
        if (_away > 0)
        {
            _away--;
            _forming = 0;
            return;
        }
        if (_forming++ == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.PoofIn);
        }
        int behind = Behind;
        var mark = _trail[_n - 1 - behind & 255];
        if (mark.Look == null)
        {
            return;
        }
        (_x, _y, _way, _blade) = (mark.X, mark.Y, mark.Way, mark.Sword);
        Show(mark.Look, false);
        if (_forming < Forms)
        {
            return;
        }
        if (IsOverHole)
        {
            Fall();   // (he does what Link did. The floor does not.)
            return;
        }
        if (TouchAll(lx, ly))
        {
            int stood = 0;
            for (int k = 1; k < 60 && _trail[_n - 1 - k & 255] is var old && old.X == lx && old.Y == ly; k++)
            {
                stood = k;
            }
            if (stood > 30)
            {
                Once("Please do not stand still.");
            }
        }
    }

    // ---- for all of them

    private bool IsOverHole => Foes.IsOpen(_floor, (int)_x + 8, (int)_y + 19);

    // he is gone, and comes back after so many frames
    private void Vanish(int frames)
    {
        if (Crew.IsMany && NextOne() && _act == Act.Echo)
        {
            frames = Math.Max(frames, Behind + 2);   // (till then the trail is another one's)
        }
        Fade(frames);
    }

    // so many frames he is behind Link now
    private int Behind => s_behind[Math.Min(Wounds, s_behind.Length - 1)];

    private void Fade(int frames)
    {
        if (_look != null && _away == 0)
        {
            _rests.Add(new Rest { Look = _look, Flip = _flip, X = _x, Y = _y });
        }
        (_away, _forming, _blade) = (frames, 0, 0);
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (target.ModType != _type)
        {
            return;
        }
        blow.Cancel = true;
        if (!CanBeStruck)
        {
            return;
        }
        if (_act == Act.Mirror)
        {
            Clank(true);
            if (++_clanks == 4)
            {
                Once("A mirror cannot be cut. A floor can.");
            }
            return;
        }
        if (_act == Act.Himself && !IsOpen)
        {
            Parry();
            return;
        }
        if (Blows.Whole(blow) > 0 && Crew.IsMany && FightCrew.Whole(ref _part, 1) == 0)
        {
            Grazed();
        }
        else if (Blows.Whole(blow) > 0)
        {
            Wounded(Blows.Of(blow).ToString());
            if (_act == Act.Himself && _away == 0)
            {
                Thrown();
            }
        }
    }

    // sword on sword
    private void Clank(bool vain = false)
    {
        _safe = 14;
        if (vain)
        {
            _signs.Nothing(_x + 8, _y + 6);
        }
        else
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
        }
        var (lx, ly) = _floor.LinkAt;
        Burst((_x + lx) / 2 + 8, (_y + ly) / 2 + 12, 6, 1.5f);
    }

    // several Links: a part of a blow. He stays where he is, and out of breath a little longer
    private void Grazed()
    {
        (_flash, _safe, _dry) = (8, 24, 0);
        _tired += 30;
        _signs.Counted(_x + 8, _y + 8, true);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
        Game.Controls.Vibrate(.3f, .3f, 90);
        Burst(_x + 8, _y + 12, 7, 1.8f);
    }

    /// One blow more, by a sword or by a hole.
    private void Wounded(string how)
    {
        int wounds = ++_floor.Record.Wounds;
        Tower.Say($"floor 100: blow {wounds} of {All} ({how})");
        Tower.SaveSoon();
        (_flash, _safe) = (16, 40);
        (_dry, _told) = (0, 0);
        _signs.Counted(_x + 8, _y + 8, true);
        Game.Sound.PlayEffect(wounds == All ? SoundEffect.BossDefeated : SoundEffect.BossHit);
        Game.Controls.Vibrate(.5f, .4f, 140);
        Burst(_x + 8, _y + 12, 12, 2.2f);
        if (wounds is Mirrors or Alone or All)
        {
            if (wounds != All)
            {
                Vanish(999);
            }
            Next();
            return;
        }
        if (_act == Act.Echo)
        {
            // where he was hit the floor cracks, and once more where Link came along
            var mark = _trail[_n - 1 - s_behind[wounds] / 2 & 255];
            foreach (var at in new[] { LastSquares.At(_x + 8, _y + 18), LastSquares.At(mark.X + 8, mark.Y + 18) })
            {
                if (at is { } slab)
                {
                    _squares.Crack(slab.C, slab.R, 900);
                }
            }
            Vanish(s_behind[wounds] / 2 + 20);
        }
        else if (_act == Act.Himself)
        {
            LoseRim();
        }
    }

    /// Nothing carries him any more.
    private void Fall()
    {
        Game.Sound.PlayEffect(SoundEffect.Fall);
        if (!_caught && Tower.Part<Gifts>().Has("catch"))
        {
            // he has the same gift
            _caught = true;
            Tower.Part<Numbers>().Show("NOT TODAY", 0xffe878b8, _floor.ToWorldX((int)_x + 8), _floor.ToWorldY((int)_y - 14));
            Burst(_x + 8, _y + 12, 10, 1.6f);
            Game.Sound.PlayEffect(SoundEffect.Fairy);
            Vanish(50);
            return;
        }
        if (Dark(_look, _flip, Whole) is { } dark)
        {
            Tower.Part<Foes>().ShowFall(dark.Image, 99, (int)_x, (int)_y + 4, 2);
        }
        _away = Math.Max(_away, 1);   // (he falls, nothing of him is left here)
        _rests.Clear();
        Wounded("a hole");
    }

    // his body or his sword on Link; true: he was hurt
    private bool Touch(int lx, int ly, int push = 26, bool far = false)
    {
        float dx = lx - _x, dy = ly - _y;
        bool touched = Math.Abs(dx) < 12 && Math.Abs(dy) < 13;
        if (!touched && _blade is > 0 and < 9)
        {
            var (wx, wy) = Of(_way);
            touched = Math.Abs(dx - wx * 18) < 14 && Math.Abs(dy - wy * 18) < 14;
        }
        return touched && Harm(_x, _y, push, far);
    }

    // the same for each of them; true: the one he is after was hurt
    private bool TouchAll(int lx, int ly, int push = 26, bool far = false) => Crew.IsMany ? TouchMany(push, far) : Touch(lx, ly, push, far);

    private bool TouchMany(int push, bool far)
    {
        var he = Game.Players.Current;
        bool hurt = false;
        Crew.Each(_ =>
        {
            var (x, y) = _floor.LinkAt;
            hurt |= Touch(x, y, push, far) && he.IsCurrent;
        });
        return hurt;
    }

    /// Link is struck if he is so near to him (flat: how much a step up or down counts more than one aside).
    private void HarmNear(float reach, float flat, int push)
    {
        var (lx, ly) = _floor.LinkAt;
        float dx = lx - _x, dy = ly - _y;
        if (dx * dx + dy * dy * flat < reach * reach)
        {
            Harm(_x, _y, push, false);
        }
    }

    /// Link is struck from there. far: he may be knocked over an edge.
    private bool Harm(float fromX, float fromY, int push, bool far)
    {
        var link = Game.Link;
        var m = Game.Memory;
        if (link.Blinking > 0 || m.link_incapacitated_timer > 0 || link.State != LinkState.Ground || m.player_near_pit_state != 0)
        {
            return false;
        }
        var (lx, ly) = _floor.LinkAt;
        float dx = lx - fromX, dy = ly - fromY, long_ = MathF.Sqrt(dx * dx + dy * dy);
        (dx, dy) = long_ < 1 ? (0, 1) : (dx / long_, dy / long_);
        var (vx, vy) = ((int)(dx * push), (int)(dy * push));
        if (!far)
        {
            (vx, vy) = Foes.UpToTheEdge(_floor, lx, ly + 8, vx, vy);
        }
        link.Damage(8);   // (how much it is on this floor, Foes says)
        m.link_incapacitated_timer = 14;
        m.link_auxiliary_state = 1;
        m.countdown_for_blink = 58;
        (link.VelocityX, link.VelocityY, link.VelocityZ) = (vx, vy, 16);
        Game.Sound.PlayEffect(SoundEffect.LinkHurt);
        Crooked.Heavy("his shadow");
        return true;
    }

    private static (int X, int Y) Of(Facing way) => way switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };

    // is this place in Link's cut?
    private bool IsCut(float x, float y)
    {
        int sword = Game.Link.SwordFrames;
        var (lx, ly) = _floor.LinkAt;
        float dx = x - lx - 8, dy = y - ly - 14;
        if (sword >= 0x80)
        {
            return dx * dx + dy * dy < 36 * 36;
        }
        var (wx, wy) = Of(Game.Link.Facing);
        return sword is > 0 and < 9 && dx * wx + dy * wy is > -6 and < 36 && Math.Abs(dx * wy + dy * wx) < 19;
    }

    // ---- what flies: a dark crescent, his answer to the sword's beam

    private sealed class Beam { public float X, Y, Dx, Dy; public int Age; }

    private readonly List<Beam> _beams = new();

    private void Throw(float x, float y, float dx, float dy)
    {
        _beams.Add(new Beam { X = x, Y = y, Dx = dx, Dy = dy });
        Game.Sound.PlayEffect(SoundEffect.SwordBeam);
    }

    private bool Meets(Beam beam)
    {
        var (lx, ly) = _floor.LinkAt;
        return Math.Abs(beam.X - lx - 8) < 10 && Math.Abs(beam.Y - ly - 14) < 11 && Harm(beam.X - beam.Dx * 8 - 8, beam.Y - beam.Dy * 8 - 14, 26, false);
    }

    private void Beams()
    {
        for (int k = _beams.Count - 1; k >= 0; k--)
        {
            var beam = _beams[k];
            beam.Age++;
            beam.X += beam.Dx;
            beam.Y += beam.Dy;
            bool gone = beam.Age > 130 || beam.X is < 70 or > 442 || beam.Y is < 130 or > 480;
            if (Crew.IsMany ? Crew.Is(IsCut, beam.X, beam.Y) : IsCut(beam.X, beam.Y))
            {
                gone = true;
                Game.Sound.PlayEffect(SoundEffect.Clank);
                Burst(beam.X, beam.Y, 7, 1.7f);
            }
            else if (Crew.IsMany ? Crew.Is(Meets, beam) : Meets(beam))
            {
                gone = true;
                Burst(beam.X, beam.Y, 7, 1.7f);
            }
            if (gone)
            {
                _beams.RemoveAt(k);
            }
        }
    }

    // ---- the end of it

    private void BeginEnd()
    {
        _still = true;
        _beams.Clear();
        _squares.RiseAll();
        Tower.Part<Tunes>().Silence = true;
        // the last blow has thrown him back: he comes to his knees a few steps from Link, on the side that has room for it
        var (lx, ly) = _floor.LinkAt;
        float best = float.MaxValue;
        (_fromX, _fromY, _toX, _toY) = (_x, _y, _x, _y);
        for (int k = 0; k < 16; k++)
        {
            float a = k * MathF.Tau / 16, x = lx + 46 * MathF.Cos(a), y = ly + 40 * MathF.Sin(a);
            var stand = _floor.NearestStand((int)x, (int)y);
            float off = Math.Abs(stand.X - x) + Math.Abs(stand.Y - y), way = MathF.Sqrt((x - _x) * (x - _x) + (y - _y) * (y - _y));
            // (not where the chicken will be)
            float hen = MathF.Abs(x + 8 - LastLight.Hen.X) + MathF.Abs(y + 20 - LastLight.Hen.Y) < 40 ? 60 : 0;
            if (off * 4 + way + hen < best)
            {
                (best, _toX, _toY) = (off * 4 + way + hen, stand.X, stand.Y);
            }
        }
        (_away, _forming, _blade) = (0, Forms, 0);
    }

    private void Ends()
    {
        Stand("Down");
        float far = Scene.Smooth(_t / 20f);
        (_x, _y, _z) = (_fromX + (_toX - _fromX) * far, _fromY + (_toY - _fromY) * far, _t < 20 ? 10 * MathF.Sin(_t * MathF.PI / 20) : 0);
        if (_t > 40 && _squares.IsCalm && Game.Link.State == LinkState.Ground && Game.Memory.link_incapacitated_timer == 0 && Game.Memory.player_near_pit_state == 0)
        {
            if (BossRush.Is)
            {
                var (x, y) = (_x, _y);
                Forget();
                Tower.Part<BossRush>().Finish((int)x, (int)y);
                return;
            }
            Tower.Ride(new LastLight(_x, _y, _look, _flip));   // (Leave is next: all of this is put away)
        }
    }
}
