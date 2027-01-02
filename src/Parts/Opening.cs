using Triforge.Api;

namespace HyruleBelow;

/// The first minute of a new climb. The roof in night's last dark minute: the player has him, a chicken stands there, and
/// the lift's voice is polite. Three ways down: he hits the chicken, he waits too long, or he walks over the edge; all
/// lead into the GreatFall and the castle's front garden. Then the sword that lies there and the castle's door, up to
/// floor 1 and back. Start, or A held for a moment, leads to the next part; seen once, it begins with the garden.
internal sealed class Opening : Part
{
    // the roof's script, in frames since he stands there
    private const int Dark = 52;                     // black: the wardrobe takes its pictures
    private const int Light = 24;                    // so long the picture comes up
    private const int Free = Dark + 34;              // from here on the player has him
    private const int Welcome = Dark + 30, DoNot = Welcome + 96;
    private const int Patience = 720;                // 12 seconds on the open roof, then somebody loses his
    private const int Silence = 84;                  // nothing happens after the blow; then everything does

    private static readonly (int X, int Y) s_start = (238, 365), s_chicken = (281, 389);

    private const string Seen = "opening.seen", HasSword = "opening.sword";

    private readonly List<IDisposable> _listening = new();
    private Wardrobe _looks;
    private Chickens _chickens;
    private int _at, _calm, _held, _hitAt;
    private bool _garden;      // it begins in the garden
    private bool _leaving;
    private bool _mine;        // the stage is this scene's (the last morning has one too)
    private bool _taking;      // he holds up his sword
    private byte _sword;       // the sword he had before the scene
    private static ModImage s_sword;

    public override bool OnStage => true;

    /// Off: a new climb begins in the garden without any scene (the tests).
    public bool IsShown = true;

    /// The scene before this one is forgotten: the whole opening once more.
    public bool FromTheRoof;

    public override void Begin(bool resumed)
    {
        _listening.Add(Crew.Listen(Read));
        _listening.Add(Game.Events.Text.Showing.Subscribe(text =>
        {
            // (the game's text for this sword belongs to a shop: he gets it back without a word)
            text.Skip |= _taking;
            _taking = false;
        }));
        (_looks, _chickens, _leaving, _taking, _mine) = (null, null, false, false, false);
        _hitAt = -1;
    }

    public override void End()
    {
        foreach (var token in _listening)
        {
            token.Dispose();
        }
        _listening.Clear();
        if (_mine || _looks != null)
        {
            Game.Memory.INIDISP_copy = 15;
            Game.Link.Pose = null;
            ShowHud(true);
        }
        _chickens?.Remove();
        (_looks, _chickens) = (null, null);
    }

    /// A new climb begins with it. False: it is not shown.
    public bool Play()
    {
        if (!IsShown)
        {
            return false;
        }
        _garden = !FromTheRoof && Tower.Context.Settings.Get(Seen, false);
        (_at, _calm, _held) = (0, 0, 0);
        _sword = Game.Memory.link_sword_type;
        Game.Weather.Kind = WeatherKind.Clear;
        // it is an hour and a half after sunrise when he lies in the garden
        Game.Time.Minutes = Math.Floor(Game.Time.Minutes / 1440) * 1440 + (Game.Time.Sunrise + 1.5) * 60;
        ShowHud(false);
        Tower.Stage = _mine = true;
        var (x, y) = _garden ? Yard.Landing : s_start;
        Tower.Go(_garden ? 0 : 100, x, y);
        return true;
    }

    /// A scene has taken the display away and has not brought it back yet.
    internal static bool IsHudAway { get; private set; }

    /// All of the display, away and back (for a scene).
    internal static void ShowHud(bool shown)
    {
        IsHudAway = !shown;
        foreach (var part in Enum.GetValues<HudPart>())
        {
            if (!shown)
            {
                Game.Ui.Hud.SetPart(part, 0, 0, true);
            }
        }
        if (shown)
        {
            Game.Ui.Hud.ResetParts();
        }
        Tower.Part<Hud>().IsShown = shown;
    }

    // on the roof he can walk and strike, nothing else: no menu, no lifting the chicken
    private void Read(InputArgs input, Buttons pressed, int who)
    {
        if (Tower.Stage && _mine)
        {
            const Buttons his = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right | Buttons.B;
            input.Held &= _at >= Free && _hitAt < 0 && !_leaving ? his : Buttons.None;
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (Tower.Stage)
        {
            if (!_mine)
            {
                return;
            }
            (_at, _calm, _hitAt, _leaving) = (0, 0, -1, false);
            Dress(_looks = new Wardrobe());
            if (floor.Number == 100)
            {
                Tower.Builder.WantAll();
                OpenAir(floor);
                _chickens = new Chickens(floor, s_chicken.X, s_chicken.Y);
                Game.Memory.link_sword_type = 1;
                Game.Sound.FadeOutMusic();
                Game.Sound.PlayAmbient(AmbientSound.Wind);
            }
            return;
        }
        if (way == Way.Dive && _looks != null)
        {
            // he is down: the scene is over
            Tower.Context.Settings.Set(Seen, true);
            Game.Memory.link_sword_type = 0;
            Tower.Builder.WantNear();
            ShowHud(true);
            (_looks, _chickens, _mine) = (null, null, false);
        }
    }

    /// Every picture of him that the GreatFall needs.
    internal static void Dress(Wardrobe looks)
    {
        looks.Want(BodyPose.Walking, 0, 8, Facing.Down, Facing.Up, Facing.Left, Facing.Right);
        looks.Want(BodyPose.FallingIntoHole, 0, 0, Facing.Down);
        looks.Want(BodyPose.Dying, 5, 5, Facing.Down);
        looks.Want(BodyPose.InBed, 1, 1, Facing.Down);
        looks.Want(BodyPose.Lifting, 0, 0, Facing.Down);
        looks.Want(BodyPose.HoldingUpBothHands, 0, 0, Facing.Down);
        looks.Want(BodyPose.Carrying, 0, 0, Facing.Up);
        looks.Want(BodyPose.Recoiling, 0, 0, Facing.Up);
        looks.Want(BodyPose.Pushing, 0, 2, Facing.Down);
    }

    /// Past the edge there is air he can walk on, until he notices; the stairs down are shut.
    internal static void OpenAir(Floor floor)
    {
        for (int tile = 0; tile < 4096; tile++)
        {
            if (floor.KindFor(tile) == TileBehavior.Pit)
            {
                Machine.SetTileKind(tile, 0);
            }
        }
        var (x, y) = floor.Storey.Down;
        for (int i = 0; i < 20; i++)
        {
            Machine.SetTileKind((y - 1 + i / 4) * 64 + x + i % 4, 1);
        }
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (Tower.Stage && _mine && _chickens != null && _chickens.Is(target))
        {
            _chickens.Hit(blow);
            if (_hitAt < 0)
            {
                _hitAt = _at;
            }
        }
    }

    public override void Frame(Floor floor)
    {
        if (Tower.Stage)
        {
            if (_mine)
            {
                Stage(floor);
            }
        }
        else if (floor.Number == 0)
        {
            Courtyard(floor);
        }
        else if (floor.Number == 1)
        {
            BackDown(floor);
        }
    }

    // ---- the roof

    private void Stage(Floor floor)
    {
        _at++;
        if (_at < Dark || !_looks.IsReady)
        {
            _looks.Work();
            _at = _looks.IsReady ? _at : Math.Min(_at, Dark - 6);
            if (_looks.IsReady)
            {
                Game.Link.Pose = null;
                Game.Link.Facing = Facing.Down;
            }
        }
        Game.Memory.INIDISP_copy = (byte)Math.Clamp((_at - Dark) * 15 / Light, 0, 15);
        if (_garden)
        {
            if (_looks.IsReady && _at >= Dark - 6)
            {
                Leave(GreatFall.Start_.Asleep);
            }
            return;
        }
        _chickens.Stand();
        // the story's hour: night's last minute, the first grey far away
        Tower.Part<Outside>().Instead = (1, .4f, 0);
        if (_at % 20 == 0 && Game.Sound.LastMusic != MusicTrack.None && _at < 200)
        {
            Game.Sound.FadeOutMusic();   // (the room has a tune of its own)
        }
        if (_at == Welcome)
        {
            Tower.Announce("Welcome to floor 100.");
        }
        if (_at == DoNot)
        {
            Tower.Announce("Please do not hit the chicken.");
        }
        if (_at < Dark || _leaving)
        {
            return;
        }
        _held = (Tower.HeldByAny & Buttons.A) != 0 ? _held + 1 : 0;
        var (x, y) = floor.LinkAt;
        var walks = Crew.IsMany && _hitAt < 0 ? Company.OverTheEdge(floor) : null;   // (who of them has walked out into the air)
        _calm += y > 208 && _hitAt < 0 ? 1 : 0;
        if ((Tower.PressedByAny & Buttons.Start) != 0 || _held > 24)
        {
            Leave(GreatFall.Start_.Skipped);
        }
        else if (_hitAt >= 0)
        {
            if (_at > _hitAt + Silence)
            {
                Leave(GreatFall.Start_.Chickens);
            }
        }
        else if (Crew.IsMany ? walks != null : InTheAir(floor, x, y))
        {
            Crew.As(walks, () => Leave(GreatFall.Start_.Walked));
        }
        else if (_calm > Patience)
        {
            Leave(GreatFall.Start_.Shoved);
        }
    }

    private void Leave(GreatFall.Start_ how)
    {
        _leaving = Tower.Ride(new GreatFall(how, _looks, _chickens));
    }

    /// Both his feet are well past the edge.
    internal static bool InTheAir(Floor floor, int x, int y)
    {
        bool Air(int px, int py) => (uint)px > 511 || (uint)py > 511 || floor.Level.Foot[py * 512 + px] == 0;
        return Air(x + 1, y + 12) && Air(x + 14, y + 12) && Air(x + 1, y + 23) && Air(x + 14, y + 23);
    }

    // ---- the garden: his sword, and the door

    private bool Taken => Tower.Climb.Notes.ContainsKey(HasSword) || !IsShown;

    public override void Always()
    {
        if (!Tower.Stage && Tower.Here is { Number: 0 } floor && !Taken)
        {
            var sword = SwordPicture();
            Game.Graphics.DrawWorldStanding(sword, 0, floor.ToWorldX(Yard.Sword.X - sword.Width / 2), floor.ToWorldY(Yard.Sword.Y - sword.Height), floor.ToWorldY(Yard.Sword.Y));
            int glint = Tower.Frame % 110;
            if (glint < 16)
            {
                Game.Graphics.DrawWorldInFront(Numbers.Spark(glint * 2), 0, floor.ToWorldX(Yard.Sword.X - 3), floor.ToWorldY(Yard.Sword.Y - 14 + glint / 2), 3);
            }
        }
    }

    private void Courtyard(Floor floor)
    {
        // (the tunes of the land outside are silent in a room: the game has only the songs for indoors at hand there)
        Tower.Part<Tunes>().Instead = MusicTrack.HyruleCastle;
        Crew.Each(Courtyard_, floor);
    }

    private void Courtyard_(Floor floor)
    {
        if (Tower.Riding)
        {
            return;   // (another one of them is at the door already)
        }
        var (x, y) = floor.LinkAt;
        if (!Taken && Math.Abs(x + 8 - Yard.Sword.X) < 16 && y + 23 > Yard.Sword.Y - 10 && y + 23 < Yard.Sword.Y + 20 && Game.Link.Receive(ReceiptId.FightersSword))
        {
            Tower.Climb.Notes[HasSword] = 1;
            _taking = true;
            Tower.SaveSoon();
            return;
        }
        if (Math.Abs(x - Yard.Door.X) > 24 || y > Yard.Door.Y - 4)
        {
            return;
        }
        if (!Taken)
        {
            // not without it
            Game.Link.Y = floor.ToWorldY(Yard.Door.Y);
            return;
        }
        if (Game.Link.Facing == Facing.Up)
        {
            Game.Sound.PlayEffect(SoundEffect.StairsUpStart);
            Tower.Ride(new Journey(1, Way.Door) { Tumble = false, Frames = 78, SlowStart = .36f, SlowEnd = .30f, Each = j => Through(j, x, y, true) });
        }
    }

    // the stairs down of floor 1 lead out of the castle's door
    private void BackDown(Floor floor) => Crew.Each(BackDown_, floor);

    private void BackDown_(Floor floor)
    {
        var (x, y) = floor.LinkAt;
        int left = floor.Storey.Down.X * 8;
        if (x > left - 6 && x < left + 22 && y < 66 && Game.Link.Facing == Facing.Up && !Tower.Riding)
        {
            Game.Sound.PlayEffect(SoundEffect.StairsDownStart);
            Tower.Ride(new Journey(0, Way.Door) { Tumble = false, Frames = 78, SlowStart = .36f, SlowEnd = .30f, Place = (Yard.Door.X, Yard.Door.Y + 18), Each = j => Through(j, x, y, false) });
        }
    }

    // he walks into the dark, is not seen for a while, and walks out of it on the other side
    private static void Through(Journey way, int x, int y, bool up)
    {
        const int steps = 24;
        int t = way.Frame, left = way.Length - t;
        var view = Tower.View;
        float low = way.Height * view.F * .22f, high = -view.Lift;   // how deep the garden and the floor above it lie
        var place = way.Place ?? way.To.Entry;
        if (t <= steps)
        {
            Game.Link.Pose = BodyPose.Walking;
            (Game.Link.PoseStep, Game.Link.Facing) = (1 + t / 4 % 8, Facing.Up);
            var (fx, fy) = Away(Game.Players.Current, 8);
            Put(x + way.From.OffX + fx, y + way.From.OffY - t * .7f + fy, up ? low : high, t / (float)steps);
        }
        foreach (var (number, _, one) in Company.Others)
        {
            // one after the other, from where they stood; out again close behind him
            int late = 9 * (number + 1);
            if (left > steps && t - late <= steps)
            {
                Game.Link.Pose = BodyPose.Walking;
                var (ox, oy) = Away(one, late);
                float walk = Math.Max(0, t - late);
                Put(x + way.From.OffX + ox, y + way.From.OffY + oy - walk * .7f, up ? low : high, walk / steps, one);
            }
            else if (left <= steps)
            {
                float behind = Math.Min(1, Math.Max(0, left) / 12f);
                Put(place.X + way.To.OffX, place.Y + way.To.OffY - Math.Max(0, left) * .9f - 9 * (number + 1) * behind, up ? high : low, Math.Max(0, left) / (float)steps, one);
            }
        }
        (float X, float Y) Away(LinkPlayer who, int frames)
        {
            var (sx, sy) = Company.Stood(who, way.From, x, y);
            float away = 1 - Scene.Smooth(t / (float)frames);
            return ((sx - x) * away, (sy - y) * away);
        }
        if (t > steps && left <= steps)
        {
            Game.Link.Pose = BodyPose.Walking;
            (Game.Link.PoseStep, Game.Link.Facing) = (left > 2 ? 1 + t / 4 % 8 : 0, Facing.Down);
            left = Math.Max(0, left);
            Put(place.X + way.To.OffX, place.Y + way.To.OffY - left * .9f, up ? high : low, left / (float)steps);
        }
        if (t == way.Length / 2)
        {
            Game.Sound.PlayEffect(up ? SoundEffect.StairsUp : SoundEffect.StairsDown);
        }
        void Put(float px, float py, float z, float dark, LinkPlayer who = null)
        {
            if (LinkPicture.Now(false) is { } look)
            {
                look = who == null ? look : Company.Dressed(look, who);
                view.Things.Add(new(look.Image.GetPixels(), look.Image.Width, look.Image.Height, px + look.OffsetX, py + look.OffsetY, z, 1, (int)(Math.Clamp(dark, 0, 1) * 256), 0xff201008) { Seen = 256 - (int)(Math.Clamp(dark * 2 - 1, 0, 1) * 256) });
            }
        }
    }

    /// The game's own picture of the sword, its point down, a little of it in the ground.
    public static ModImage SwordPicture()
    {
        if (s_sword != null)
        {
            return s_sword;
        }
        var icon = Game.Items.ReceiptIcon(ReceiptId.FightersSword);
        var from = icon.GetPixels();
        int w = icon.Width, h = icon.Height - 3;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = from[(icon.Height - 1 - i / w) * w + i % w];
        }
        return s_sword = new ModImage(w, h, px);
    }
}
