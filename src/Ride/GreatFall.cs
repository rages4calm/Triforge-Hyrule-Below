using Triforge.Api;

namespace HyruleBelow;

/// From the roof into the castle's front garden, all in our own picture: how he gets over the edge, who looks down after
/// him, the ride along the tower's wall with the lift's voice, the landing, his sword. The Opening gives it to Tower.Ride.
internal sealed class GreatFall : Trip
{
    /// How it begins. Asleep: with the quiet garden (the fall was seen before). Skipped: with the ride.
    public enum Start_ { Chickens, Shoved, Walked, Skipped, Asleep }

    private enum Act { Edge, After, Ride, Quiet, Landing }

    // ---- the script: how many frames each act takes. Everything inside an act counts from the act's own beginning, so
    // what comes later moves along when one of these is changed.
    private int Long(Act act) => act switch
    {
        Act.Edge => _how switch { Start_.Chickens => 78, Start_.Shoved => _walk + 236, _ => 104 },
        Act.After => _how switch { Start_.Chickens => 118, Start_.Shoved => 62, _ => 128 },
        Act.Ride => 540 + More,
        Act.Quiet => 78,
        _ => 236,
    };

    // the shove, counted from the moment he looks over the land at the edge
    private const int Comes = 14, Stands = 96, HeTurns = 120, Shove = 148, Waves = 156, Tips = 196;
    // he has walked over the edge himself
    private const int Notices = 24, Looks = 40, HandsUp = 58, Drops = 72;
    // the ride
    private const int GoingDown = 12, FarBelow = 112, Calm = 236;
    private int More => _last ? Math.Max(0, _names.Long + 150 - 540) : 0;   // (the last one takes as long as the names need)
    private int Knees => 410 + More;
    private int Bends => 462 + More;
    private int Enters => 380 + More;
    private int Leaves => 478 + More;
    // the landing
    private const int Ground = 66, Sits = 104, GetsUp = 146, SwordFalls = 164, SwordSticks = 178, Stairs = 192;

    private const int EdgeY = 413;   // his body's place when he stands at the south edge

    private readonly Wardrobe _looks;
    private readonly Chickens _chickens;
    private readonly List<(float Y, Action Draw)> _cast = new();
    private readonly (int X, int Y) _land = Yard.Landing;
    private readonly bool _last;             // after the last fight: by day, with the names, and nobody dark up there
    private readonly Names _names;

    private Start_ _how;
    private Act _act;
    private int _t = -1;
    private float _camX, _camY, _shift;      // the eye on the roof
    private float _x, _y;                    // where he stood when it began
    private float _edgeX, _figureX, _figureY;
    private int _walk;                       // frames to the edge
    private Facing _way;                     // how he looked
    private ActorPicture _first;
    private readonly LinkPlayer _whose = Game.Players.Current;   // it is about him; the others follow him down
    private List<Company.Fellow> _fellows = new();
    private (int X, int Y)[] _beside;
    private bool _entered, _over;
    private int _dip, _held, _bell, _bright;
    private SpriteFrame[] _birds;
    private ModImage _sword;

    public GreatFall(Start_ how, Wardrobe looks, Chickens chickens, bool last = false)
    {
        (_how, _looks, _chickens, _last) = (how, looks, chickens, last);
        _names = last ? new Names(Tower.Climb, how == Start_.Chickens) : null;
        Way = Way.Dive;
        _act = how == Start_.Asleep ? Act.Quiet : how == Start_.Skipped ? Act.Ride : Act.Edge;
        _dip = how is Start_.Asleep or Start_.Skipped ? 8 : 0;
    }

    public override void Start(Floor from)
    {
        From = from;
        To = Tower[0];
        Height = from.Number;
        Game.Actors.AreHeld = true;
        (_x, _y) = from.LinkAt;
        _way = Game.Link.Facing;
        _first = LinkPicture.Now(false);
        if (Crew.IsMany)
        {
            (_x, _y) = (_whose.X - from.ToWorldX(0), _whose.Y - from.ToWorldY(0));
            _way = _whose.Facing;
            _first = Crew.PictureOf(_whose);
            _fellows = Company.Fellows(from, _whose);
        }
        (_camX, _camY) = (Game.Camera.X - from.ToWorldX(0) + from.OffX, Game.Camera.Y - from.ToWorldY(0) + from.OffY);
        _shift = Machine.CameraShift();
        // to the edge, not through the chicken
        _edgeX = Math.Clamp(_x, 128, 368);
        if (_chickens != null && Math.Abs(_edgeX + 8 - _chickens.At.X) < 26)
        {
            _edgeX = _chickens.At.X - 8 - 30;
        }
        _walk = _how == Start_.Shoved ? (int)((Math.Abs(_edgeX - _x) + Math.Abs(EdgeY - _y)) / 1.5f) + 1 : 0;
        _figureX = Math.Clamp(_how == Start_.Shoved ? _edgeX : _x, 128, 368);
        if (_chickens != null && Math.Abs(_figureX + 8 - _chickens.At.X) < 26)
        {
            _figureX = _chickens.At.X - 8 - 30;
        }
        Begin();
    }

    // ---- one frame of the script

    public override bool Step()
    {
        Frame++;
        Skipping();
        if (_dip is < 8 or > 9)
        {
            _t++;
        }
        if (_t >= Long(_act))
        {
            if (_act == Act.Landing)
            {
                _over = true;
            }
            else
            {
                _act++;
                _t = 0;
                Begin();
            }
        }
        if (!_entered && (_act > Act.Ride || _act == Act.Ride && _t >= Enters))
        {
            Enter();
        }
        if (_entered && Tower.Shown == To)
        {
            Game.Actors.AreHeld = true;
            Game.Memory.link_x_coord = (ushort)To.ToWorldX(_land.X);
            Game.Memory.link_y_coord = (ushort)To.ToWorldY(_land.Y);
            var (cx, cy) = Machine.CameraFor(_land.X, _land.Y);
            Machine.SetCamera(To.ToWorldX(cx), To.ToWorldY(cy));
            Machine.OpenSides(To);
        }
        Machine.HideRoom();
        if (_over)
        {
            return false;
        }
        if (_act == Act.Landing && _t >= Long(Act.Landing) - 2)
        {
            Game.Link.Facing = Facing.Up;
            Machine.ShowSprites();   // (seen from the next frame on)
        }
        Sounds();
        return true;
    }

    // what begins with an act
    private void Begin()
    {
        var sound = Game.Sound;
        switch (_act)
        {
            case Act.Edge when _how == Start_.Chickens:
                sound.PlayEffect(SoundEffect.BigFlap);
                break;
            case Act.Ride:
                _camY = _how is Start_.Chickens or Start_.Walked ? Math.Max(_camY, 288) : _camY;   // (where the roof's end left the eye)
                Tower.Part<Voice>().Hush();
                sound.PlayMusic(_last ? MusicTrack.Credits : MusicTrack.HyruleCastle);   // (a shop's tune would be the one for a lift, but it is silent in a room: see Opening.Courtyard)
                LiftSign.Ring();
                (_bell, _bright) = (90, 9);
                break;
            case Act.Quiet:
                sound.FadeOutMusic();
                sound.PlayAmbient(AmbientSound.Stop);
                break;
        }
    }

    private void Sounds()
    {
        var sound = Game.Sound;
        int t = _t;
        if (_dip is 8 or 9)
        {
            return;
        }
        switch (_act)
        {
            case Act.Edge when _how == Start_.Chickens:
                if (t % 4 == 0 && t < 60)
                {
                    sound.PlayEffect(SoundEffect.Cucco);
                }
                if (t % 5 == 2 && t < 70)
                {
                    sound.PlayEffect(SoundEffect.WingFlap);
                }
                break;
            case Act.Edge when _how == Start_.Shoved:
                At(_walk + Shove, SoundEffect.EnemyHit);
                At(_walk + Shove + 2, SoundEffect.LinkHurt);
                At(_walk + Tips, SoundEffect.Fall);
                break;
            case Act.Edge:
                At(Drops, SoundEffect.Fall);
                break;
            case Act.After:
                At(_how == Start_.Chickens ? 84 : 40, SoundEffect.Cucco);
                break;
            case Act.Ride:
                Say(GoingDown, "Going down.");
                Say(FarBelow, _last ? "You know the way." : "Quite far below.");
                Say(Knees, _last ? "The knees, please." : "Please bend your knees.");
                break;
            case Act.Quiet:
                At(40, SoundEffect.Fall);
                At(58, SoundEffect.WingFlap);
                break;
            case Act.Landing:
                if (t == 0)
                {
                    sound.PlayEffect(SoundEffect.Explosion);
                    sound.PlayEffect(SoundEffect.Crash);
                    Game.Controls.Vibrate(.9f, .5f, 260);
                }
                At(12, SoundEffect.Thud);
                Say(Ground + 6, "Ground floor.");
                if (t == Ground)
                {
                    LiftSign.Ring();
                    _bright = 9;
                }
                if (_last)
                {
                    Say(SwordFalls, "Please come again.");
                    break;
                }
                At(SwordFalls, SoundEffect.Swish);
                At(SwordSticks, SoundEffect.Clank);
                Say(Stairs, "Please use the stairs.");
                break;
        }
        void At(int when, SoundEffect effect)
        {
            if (t == when)
            {
                sound.PlayEffect(effect);
            }
        }
        void Say(int when, string line)
        {
            if (t == when)
            {
                Tower.Announce(line);
            }
        }
    }

    // Start, or A held for a moment: the next part, with a short dip into black
    private void Skipping()
    {
        _held = (Tower.HeldByAny & Buttons.A) != 0 ? _held + 1 : 0;
        if (_dip == 0 && ((Tower.PressedByAny & Buttons.Start) != 0 || _held > 24) && !(_act == Act.Landing && _t > Stairs - 12))
        {
            _dip = 1;
        }
        if (_dip == 0)
        {
            return;
        }
        if (_dip == 7)
        {
            Tower.Part<Voice>().Hush();
            (_act, _t) = _act < Act.Ride ? (Act.Ride, -1) : _act < Act.Landing ? (Act.Landing, -1) : (Act.Landing, Stairs - 2);
            if (_act == Act.Landing)
            {
                Game.Sound.FadeOutMusic();
                Game.Sound.PlayAmbient(AmbientSound.Stop);
            }
            if (_t < 0)
            {
                Begin();
            }
        }
        // it stays black until what comes next is there
        _dip = _dip == 8 && !IsReady ? 8 : _dip + 1;
        Game.Memory.INIDISP_copy = (byte)(_dip < 8 ? Math.Max(0, 15 - 2 * _dip) : Math.Clamp((_dip - 9) * 2, 0, 15));
        if (_dip > 17)
        {
            _dip = 0;
            Game.Memory.INIDISP_copy = 15;
        }
    }

    private bool IsReady => _act == Act.Ride
        ? Enumerable.Range(88, 13).All(f => Tower[f].HasPicture)
        : _entered && Tower.Shown == To && Game.World.IsPlaying;

    // the garden is entered while only our picture is seen; from here on everything counts for the climb
    private void Enter()
    {
        _entered = true;
        Tower.Stage = false;
        if (_last)
        {
            // the tower is won
            Tower.Climb.Notes["won"] = 1;
            From.Record.Open = true;
            Tower.SaveSoon();
        }
        if (Tower.Shown == To)
        {
            return;
        }
        Tower.Builder.Finish(To, true);
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Machine.WakeLink();
        Game.World.Rooms.Enter(To.Room, _land.X + 8 >> 4, _land.Y + 8 >> 4);
    }

    public override void Stop()
    {
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Crew.Each(link => link.Facing = Facing.Up);
        Game.Memory.INIDISP_copy = 15;
        Machine.ShowSprites();
    }

    // ---- what is seen

    public override void Look(Scene scene)
    {
        _cast.Clear();
        switch (_act)
        {
            case Act.Edge or Act.After:
                Roof(scene);
                break;
            case Act.Ride:
                Ride(scene);
                break;
            default:
                Garden(scene);
                break;
        }
        _cast.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var (_, draw) in _cast)
        {
            draw();
        }
        Late?.Invoke();
        Late = null;
        // the story's hour: night's last minute on the roof, sunrise on the way, morning below
        float h = Height;
        float dusk = h > 97 ? (h - 97) / 3 * .4f : Math.Max(.12f * (1 - h / 40), 1 - Math.Abs(h - 62) / 17);
        Tower.Part<Outside>().Instead = _last ? (0, .45f * Scene.Smooth((h - 30) / 60), 0) : (1 - Scene.Smooth((92 - h) / 26), Math.Clamp(dusk, 0, 1), 0);
        if (_bright > 0)
        {
            _bright--;
        }
    }

    private Action Late;   // drawn over all of them

    private void Roof(Scene scene)
    {
        var view = scene.View;
        bool edge = _act == Act.Edge;
        int t = Math.Max(0, _t), all = edge ? t : Long(Act.Edge) + t;   // frames since the roof's end began
        Height = 100;
        float eyeX = _camX, eyeY = _camY;
        if (_how == Start_.Shoved)
        {
            var (cx, cy) = Machine.CameraFor((int)_edgeX, EdgeY);
            float go = Scene.Smooth(all / (float)(_walk + 20));
            (eyeX, eyeY) = (_camX + (cx - _camX) * go, _camY + (cy - _camY) * go);
            if (go >= 1)
            {
                (_camX, _camY) = (cx, cy);
            }
        }
        else
        {
            // so far down that the edge is well in the picture
            eyeY += (Math.Max(_camY, 288) - _camY) * Scene.Smooth(all / 60f);
        }
        scene.Camera(eyeX, eyeY);
        view.Moving = true;
        (view.Lift, view.Fade) = (0, 1);
        scene.Floors(100, 100, false);
        float top = eyeY - 24;
        Follow(view, all, top);

        if (_how == Start_.Chickens)
        {
            float front = Chickens.Front(top, all), feet = _y + 23;
            // somebody stands there when they are through
            if (front > 330 + 80 && !_last)
            {
                int walk = Math.Max(0, all - Long(Act.Edge) - 20);
                Figure(view, _figureX, Math.Min(EdgeY, 314 + walk * 1.5f), walk > 0 && 314 + walk * 1.5f < EdgeY, walk);
            }
            _cast.Add((9999, () => _chickens.DrawAll(view, top, all, eyeY + 250)));
            Late = () =>
            {
                _chickens.DrawOne(view);
                // he goes along in front of them, over the edge and down
                float gone = front - feet + 20;
                if (gone < 0)
                {
                    Person(view, all < 3 ? _first : _looks[BodyPose.Walking, 0, _way], _x, _y);
                }
                else
                {
                    float y = _y + gone * 1.08f, after = Math.Max(0, (y - 432) / 7.8f);
                    y = Math.Min(y, 432 + 10 * 7.8f);
                    Falling(view, _x + 5 * MathF.Sin(all * .5f), y, after, all);
                }
                if (all > 30)
                {
                    Chickens.DrawFeathers(view, all - 30, view.CamX - 213, view.CamY - 120);
                }
            };
            return;
        }
        if (_chickens != null && !(_last && _how == Start_.Shoved && all >= _walk))   // (then it comes itself)
        {
            _cast.Add((_chickens.At.Y, () => _chickens.DrawOne(view)));
        }
        if (_how == Start_.Shoved)
        {
            Shoved(view, all);
        }
        else
        {
            Walked(view, all);
        }
    }

    // the others look after him, and then they go the same way
    private void Follow(TowerView view, int all, float top)
    {
        foreach (var one in _fellows)
        {
            int goes = (_how == Start_.Shoved ? _walk + Tips + 8 : Drops + 12) + 15 * one.Number;
            float gone = _how == Start_.Chickens ? Chickens.Front(top, all) - (one.Y + 23) + 20 : Math.Max(0, all - goes) * 2.7f;
            float y = one.Y + gone * (_how == Start_.Chickens ? 1.08f : 1);
            if (y < EdgeY + 19)
            {
                var facing = _how == Start_.Chickens && all > 6 ? Facing.Up : gone > 0 || _how == Start_.Chickens ? Facing.Down : Math.Abs(_x - one.X) > 12 ? _x < one.X ? Facing.Left : Facing.Right : Facing.Down;
                _cast.Add((y + 23, () => Person(view, all < 3 ? one.First : _looks[BodyPose.Walking, gone > 0 ? 1 + all / 3 % 8 : 0, facing], one.X, y, who: one.One, own: all < 3)));
            }
            else
            {
                float after = (y - EdgeY - 19) / (_how == Start_.Chickens ? 7.8f : 2.7f);
                _cast.Add((9000, () => Falling(view, one.X + 4 * MathF.Sin(all * .5f + one.Number), Math.Min(y, EdgeY + 90), after, all + 9 * one.Number, one.One)));
            }
        }
    }

    // he looks at the land; somebody comes; he turns round
    private void Shoved(TowerView view, int all)
    {
        int t = all - _walk;
        if (t < 0)
        {
            // first sideways, then down to the edge
            float way = all * 1.5f, side = Math.Abs(_edgeX - _x), x = way < side ? _x + Math.Sign(_edgeX - _x) * way : _edgeX, y = way < side ? _y : Math.Min(EdgeY, _y + way - side);
            var facing = way < side ? _edgeX < _x ? Facing.Left : Facing.Right : Facing.Down;
            Person(view, all < 2 ? _first : _looks[BodyPose.Walking, 1 + all / 4 % 8, facing], x, y);
            return;
        }
        if (_last)
        {
            // this time it is the chicken that has waited long enough
            var (hx, hy) = _chickens.At;
            float near = Scene.Smooth((t - Comes) / (float)(Stands - Comes)), jump = t is >= Shove - 8 and < Shove + 8 ? 7 * MathF.Sin((t - Shove + 8) * MathF.PI / 16) : 0;
            float px = hx + (_edgeX + 8 - hx) * near, py = hy + (EdgeY - 4 - hy) * near + (t >= Shove - 8 ? Math.Min(8, (t - Shove + 8) * .7f) : 0);
            _cast.Add((py, () => _chickens.DrawAt(view, px, py, near is > 0 and < 1 || t is >= Shove - 8 and < Shove + 20 ? t : 0, jump, px < _edgeX + 6)));
        }
        // the dark one: out of the hall behind him, without a sound
        float from = _camY - 30, to = EdgeY - 27, at = Math.Min(to, from + Math.Max(0, t - Comes) * (to - from) / (Stands - Comes));
        bool walks = t >= Comes && at < to;
        if (_last)
        {
        }
        else if (t is >= Shove - 6 and < Shove + 16)
        {
            float push = t < Shove ? 0 : Math.Min(6, (t - Shove) * 2);
            _cast.Add((at + 23, () => Person(view, _looks[BodyPose.Pushing, Math.Clamp((t - Shove + 6) / 3, 0, 2), Facing.Down], _edgeX, at + push, dark: true)));
        }
        else if (t >= Comes)
        {
            Figure(view, _edgeX, t > Shove ? Math.Min(EdgeY, at + 6 + Math.Max(0, t - Tips - 10) * .8f) : at, walks || t > Tips + 10 && t < Tips + 36, t);
        }
        // he
        if (t < HeTurns)
        {
            bool head = t is > Stands + 12;
            _cast.Add((EdgeY + 23, () => Person(view, head ? _looks[BodyPose.Walking, 0, Facing.Left] : _looks[BodyPose.Walking, 0, Facing.Down], _edgeX, EdgeY)));
        }
        else if (t < Shove)
        {
            _cast.Add((EdgeY + 23, () => Person(view, _looks[BodyPose.Walking, 0, Facing.Up], _edgeX, EdgeY)));
        }
        else if (t < Waves)
        {
            _cast.Add((EdgeY + 23, () => Person(view, _looks[BodyPose.Recoiling, 0, Facing.Up], _edgeX, EdgeY + (t - Shove) * 1.6f)));
        }
        else if (t < Tips)
        {
            // his heels over the edge: he rows with his arms, forward, back, forward, and back
            float lean = 2.2f * MathF.Sin((t - Waves) * .42f) + (t - Waves) * .06f;
            var look = (t / 4 & 1) == 0 ? _looks[BodyPose.Carrying, 0, Facing.Up] : _looks[BodyPose.Walking, 1 + t / 4 % 8, Facing.Up];
            _cast.Add((EdgeY + 40, () => Person(view, look, _edgeX + MathF.Sin(t * .9f), EdgeY + 13 + lean)));
        }
        else
        {
            _cast.Add((EdgeY + 60, () => Falling(view, _edgeX, EdgeY + 18 + Math.Min(8, (t - Tips) * 1.2f), t - Tips, t)));
        }
    }

    // he has walked out into the air: he stands there until he notices
    private void Walked(TowerView view, int all)
    {
        if (all < Drops)
        {
            var look = all < 3 ? _first : all < Notices ? _looks[BodyPose.Walking, 0, _way] : all < Looks ? _looks[BodyPose.Walking, 0, Facing.Down] : all < HandsUp ? _looks[BodyPose.Walking, 0, all < Looks + 9 ? Facing.Left : Facing.Right] : _looks[BodyPose.HoldingUpBothHands, 0, Facing.Down];
            _cast.Add((_y + 23, () => Person(view, look, _x, _y, shadow: all < 3)));
        }
        else
        {
            _cast.Add((_y + 23, () => Falling(view, _x, _y, all - Drops, all)));
        }
        int late = all - Long(Act.Edge) + 8;
        if (late >= 0 && !_last)
        {
            float from = _camY - 30, at = Math.Min(EdgeY, from + late * 1.9f);
            Figure(view, _figureX, at, at < EdgeY, late);
        }
    }

    // over the edge and down: smaller and smaller, behind the roof where that is over him. t: frames since nothing holds him
    private void Falling(TowerView view, float x, float y, float t, int beat, LinkPlayer who = null)
    {
        float z = .62f * t * t;
        if (z > 5000)
        {
            return;
        }
        var look = t < 16 ? _looks[BodyPose.FallingIntoHole, 0, Facing.Down] : _looks[BodyPose.Walking, 1 + beat / 3 % 8, (beat / 5 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right }];
        Person(view, look, x, y, z, shadow: false, who: who);
    }

    // the dark one with no face; at the edge it looks down after him
    private void Figure(TowerView view, float x, float y, bool walks, int beat, float z = 0, int seen = 256)
    {
        var look = _looks[BodyPose.Walking, walks ? 1 + beat / 5 % 8 : 0, Facing.Down];
        _cast.Add((y + 23, () => Person(view, look, x, y, z, dark: true, seen: seen)));
    }

    // one of his pictures; x, y: his body's left upper corner in pixels of the tower
    private void Person(TowerView view, ActorPicture look, float x, float y, float z = 0, float size = 1, bool shadow = true, bool dark = false, int seen = 256, LinkPlayer who = null, bool own = false)
    {
        if (look == null)
        {
            return;
        }
        if (shadow && !own && look != _first && _looks.Shadow is { } under)
        {
            view.Things.Add(new(under.Image.GetPixels(), under.Image.Width, under.Image.Height, x + under.OffsetX, y + under.OffsetY, z, size, 0, 0) { Seen = seen });
        }
        var image = !Crew.IsMany || own || look == _first ? look.Image : Company.Dressed(look.Image, who ?? _whose);   // (the pictures are of the one the game follows)
        int edge = dark ? 1 : 0;
        view.Things.Add(new(dark ? Shadow.Dark(image) : image.GetPixels(), image.Width + 2 * edge, image.Height + 2 * edge,
            x + 8 + (look.OffsetX - edge - 8) * size, y + 12 + (look.OffsetY - edge - 12) * size, z, size, 0, 0) { Seen = seen, Behind = z > 0 });
    }

    // ---- the ride: the eye goes over the edge after him and down along the wall

    private void Ride(Scene scene)
    {
        var view = scene.View;
        int t = Math.Max(0, _t), long_ = Long(Act.Ride);
        float a = .22f * 540 / long_, b = .16f * 540 / long_, k = 1 / (1 - a / 2 - b / 2), s = t / (float)long_, beat = t / 540f;
        float fell = s < a ? k * s * s / (2 * a) : s < 1 - b ? k * (s - a / 2) : 1 - k * (1 - s) * (1 - s) / (2 * b);
        float h = Height = Math.Max(0, 100 * (1 - fell));
        scene.Eye(h);
        float edge = Scene.Smooth(t / 54f), home = Scene.Smooth((t - long_ + 108) / 108f), calm = 1 - Scene.Smooth((t - long_ + 243) / 216f);
        view.Vp += (Scene.VanishBeside - view.Vp) * edge;
        scene.Land.TowerY += (Scene.LowTowerY - scene.Land.TowerY) * edge;
        var (cx, cy) = Machine.CameraFor(_land.X, _land.Y);
        float x = _camX + (128 - _camX) * edge + 34 * MathF.Sin(beat * 5) * calm, y = _camY + (467 - _camY) * edge;
        _shift += (scene.Shift - _shift) * .14f;
        scene.Camera(x + (cx + To.OffX - x) * home, y + (cy + To.OffY - y) * home);
        view.CamX += _shift - scene.Shift;
        int up = Math.Max(1, (int)MathF.Ceiling(h - .001f));
        scene.Between(h, up);
        scene.Floors(h, up, true);

        // the one who stayed up there
        int seen = (int)(view.Fade * 256);
        if (up == 100 && seen > 0)
        {
            if (_how != Start_.Skipped && !_last)
            {
                Figure(view, _figureX, EdgeY, false, 0, -view.Lift, seen);
            }
            _cast.Add((0, () => _chickens?.DrawOne(view, -view.Lift, seen)));
        }
        Guests(scene, h);

        // he: first far below, then beside us, at the end behind us
        float near = Scene.Smooth((t - 16) / 62f), behind = Math.Max(0, (t - Leaves) / 24f);
        if (t > 16 && behind < 1.3f)
        {
            float lx = view.CamX - 8 + 7 * MathF.Sin(beat * 9) * calm, ly = view.CamY - 13 + 5 * MathF.Sin(beat * 13) * calm + (1 - near) * 128 - behind * behind * 190;
            float size = LinkPicture.InTheAir * (.3f + .7f * near) * (1 + behind * .9f);
            _cast.Add((1, () => Person(view, InTheLift(t), lx, ly, 0, size, shadow: false)));
        }
        foreach (var one in _fellows)
        {
            int n = one.Number, late = t - 7 * (n + 1);
            float near_ = Scene.Smooth((late - 16) / 62f), behind_ = Math.Max(0, (late - Leaves) / 24f), side = n == 0 ? -25 : n == 1 ? 25 : 0;
            if (late > 16 && behind_ < 1.3f)
            {
                float lx = view.CamX - 8 + side + 6 * MathF.Sin(beat * 8 + n) * calm, ly = view.CamY - 13 + (n == 2 ? -24 : 3) + 5 * MathF.Sin(beat * 11 + n * 2) * calm + (1 - near_) * 128 - behind_ * behind_ * 190;
                float size = LinkPicture.InTheAir * (.3f + .7f * near_) * (1 + behind_ * .9f);
                _cast.Add((0, () => Person(view, InTheLift(t < Calm ? t + 11 * (n + 1) : Math.Max(Calm, late)), lx, ly, 0, size, shadow: false, who: one.One)));
            }
        }

        // the display and its bell
        int floor = Math.Max(1, (int)MathF.Ceiling(h - .02f));
        if (floor <= _bell && _bell > 0 && _dip == 0)
        {
            LiftSign.Ring();
            (_bell, _bright) = (_bell - 10, 9);
            if (floor is > 40 and <= 50)
            {
                Tower.Announce("Halfway.");
            }
        }
        LiftSign.Draw(floor, true, _bright > 0, 8 - (int)(34 * (1 - Scene.Smooth(t / 14f))));
        _names?.Draw(view, t);
    }

    // in the air he turns over and over; after a while he sees that it is a lift, and stands as one stands in a lift
    private ActorPicture InTheLift(int t)
    {
        if (t < Calm)
        {
            return _looks[BodyPose.Walking, 1 + t / 5 % 8, (t / 7 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right }];
        }
        if (t >= Bends)
        {
            return _looks[BodyPose.Lifting, 0, Facing.Down];
        }
        int c = t - Calm;
        return _looks[BodyPose.Walking, 0, c is >= 26 and < 50 or >= 128 and < 146 ? Facing.Left : c is >= 62 and < 88 ? Facing.Right : Facing.Down];
    }

    /// Who gets in on the way: the seller hangs under his umbrella and is passed by (floor 84; the Umbrella part goes on with
    /// him), a soldier rides from 62 to 48, a chicken from 40 to 26. They look straight ahead, as one does in a lift.
    private void Guests(Scene scene, float h)
    {
        var view = scene.View;
        void Put(ModImage look, float dx, float dy)
        {
            if (look != null)
            {
                _cast.Add((2, () => view.Things.Add(new(look.GetPixels(), look.Width, look.Height, view.CamX + dx - look.Width / 2, view.CamY + dy - look.Height, 0, 1, 0, 0))));
            }
        }
        // (they step in from the side, and out again)
        void Rides(ModImage look, float from, float to, int side)
        {
            float t = (from - h) / (from - to);
            if (t is > 0 and < 1)
            {
                float away = 1 - Scene.Smooth(t / .16f) + Scene.Smooth((t - .84f) / .16f);
                Put(look, side * ((_fellows.Count > 0 ? 56 : 30) + 190 * away), 12 + 3 * MathF.Sin(_t * .13f + side));
            }
        }
        if (h is < 90 and > 74)
        {
            float t = (90 - h) / 16, x = 62, y = 150 - 300 * t;
            if (Tower.Climb == null || !Umbrella.Has)
            {
                Put(Extras.Umbrella, x, y - 1);
            }
            Put(Extras.Look(SpriteId.BottleVendor, 0, 0, true), x, y + 12);
        }
        Rides(Extras.Look(SpriteId.GreenSwordSoldier), 62, 48, -1);
        Rides(Extras.Look(SpriteId.Cucco, h is < 34 and > 31 ? _t / 4 % 2 : 0), 40, 26, 1);
    }

    // ---- the garden: nothing happens, and then he comes

    private void Garden(Scene scene)
    {
        var view = scene.View;
        int t = Math.Max(0, _t);
        bool down = _act == Act.Landing;
        Height = 0;
        scene.Eye(0);
        var (cx, cy) = Machine.CameraFor(_land.X, _land.Y);
        float shake = down && t < 26 ? 6 * MathF.Pow(1 - t / 26f, 1.4f) : 0;
        scene.Camera(cx + To.OffX + MathF.Round(shake * MathF.Sin(t * 2.3f)), cy + To.OffY + MathF.Round(shake * MathF.Cos(t * 3.1f)));
        view.Moving = true;
        (view.Lift, view.Fade) = (0, 1);
        scene.Floors(0, 0, false);
        float x = _land.X + To.OffX, y = _land.Y + To.OffY;
        Birds(view, down ? Long(Act.Quiet) + t : t, x, y);
        if (!down)
        {
            // his shadow grows, and there he is
            int left = Long(Act.Quiet) - t;
            if (left < 34)
            {
                float size = .3f + .7f * (1 - left / 34f);
                _cast.Add((y, () => Ground_(view, x, y, size)));
            }
            if (left <= 9)
            {
                float far = left / 9f;
                _cast.Add((y + 1, () => Person(view, _looks[BodyPose.FallingIntoHole, 0, Facing.Down], x, y - far * 150, 0, 1 + far * 1.8f, shadow: false)));
            }
            LiftSign.Draw(1, true, false);
            return;
        }
        Land(view, t, x, y);
        float bounce = t < 14 ? 7 * MathF.Sin(t * MathF.PI / 14) : t < 22 ? 2 * MathF.Sin((t - 14) * MathF.PI / 8) : 0;
        var look = t < Sits ? _looks[BodyPose.Dying, 5, Facing.Down] : t < GetsUp ? _looks[BodyPose.InBed, 1, Facing.Down] : _looks[BodyPose.Walking, 0, Facing.Up];
        if (t is >= SwordSticks and < SwordSticks + 12)
        {
            bounce = 6 * MathF.Sin((t - SwordSticks) * MathF.PI / 12);   // (he jumps)
        }
        _cast.Add((y + 23, () => { Ground_(view, x, y, 1); Person(view, look, x, y - bounce, shadow: false); }));
        if (_last && t >= Sits - 20)
        {
            var words = LastMorning.TheEndPicture;
            int seen = Math.Min(256, (t - Sits + 20) * 12);
            _cast.Add((9999, () => view.Things.Add(new(words.GetPixels(), words.Width, words.Height, view.CamX - words.Width / 2, view.CamY - 112 + 40, 0, 1, 0, 0) { Seen = seen })));
        }
        if (t >= SwordFalls && !_last)
        {
            float far = Math.Max(0, (SwordSticks - t) / (float)(SwordSticks - SwordFalls));
            int wobble = t is > SwordSticks and < SwordSticks + 14 ? (t / 2 & 1) * 2 - 1 : 0;
            _sword ??= Opening.SwordPicture();
            _cast.Add((Yard.Sword.Y + To.OffY, () => view.Things.Add(new(_sword.GetPixels(), _sword.Width, _sword.Height, Yard.Sword.X + To.OffX - _sword.Width / 2 + wobble, Yard.Sword.Y + To.OffY - _sword.Height - far * 190, 0, 1, 0, 0))));
        }
        LiftSign.Draw(t < Ground ? 1 : 0, true, _bright > 0, 8 - (int)(36 * Scene.Smooth((t - Long(Act.Landing) + 20) / 16f)));
    }

    // the others come down beside him, one after the other
    private void Land(TowerView view, int t, float x, float y)
    {
        if (_fellows.Count == 0)
        {
            return;
        }
        _beside ??= Company.Beside(To, _land.X, _land.Y);
        foreach (var one in _fellows)
        {
            int n = one.Number, at = t - 9 * (n + 1);
            float ox = x + _beside[n].X, oy = y + _beside[n].Y;
            if (at == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
            if (at < 0)
            {
                float far = Math.Min(1, -at / 9f);
                _cast.Add((oy, () => Ground_(view, ox, oy, 1 - .6f * far)));
                _cast.Add((oy + 1, () => Person(view, _looks[BodyPose.FallingIntoHole, 0, Facing.Down], ox, oy - far * 150, 0, 1 + far * 1.8f, shadow: false, who: one.One)));
                continue;
            }
            float bounce = at < 14 ? 6 * MathF.Sin(at * MathF.PI / 14) : 0;
            int up = t - 7 * (n + 1);
            var look = up < Sits ? _looks[BodyPose.Dying, 5, Facing.Down] : up < GetsUp ? _looks[BodyPose.InBed, 1, Facing.Down] : _looks[BodyPose.Walking, 0, Facing.Up];
            _cast.Add((oy + 23, () => { Ground_(view, ox, oy, 1); Person(view, look, ox, oy - bounce, shadow: false, who: one.One); }));
        }
    }

    private void Ground_(TowerView view, float x, float y, float size)
    {
        if (_looks.Shadow is { } under)
        {
            view.Things.Add(new(under.Image.GetPixels(), under.Image.Width, under.Image.Height, x + 8 + (under.OffsetX - 8) * size, y + 21 + (under.OffsetY - 21) * size, 0, size, 0, 0));
        }
    }

    // two of the game's birds on the path; they hear him coming
    private void Birds(TowerView view, int t, float x, float y)
    {
        _birds ??= Enumerable.Range(0, 3).Select(n => Game.Sprites[SpriteId.LostWoodsBird].Pictures.Frame(n)).Where(f => f != null).ToArray();
        if (_birds.Length == 0)
        {
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            int up = t - 56 - i * 5;
            var picture = _birds[up < 0 ? 0 : 1 % _birds.Length + up / 4 % Math.Max(1, _birds.Length - 1)].Image;
            float bx = x + (i == 0 ? 34 : -30), by = y + (i == 0 ? 4 : 18) - (up < 0 && (t / 11 + i * 3) % 5 == 0 ? 2 : 0);
            if (up > 0)
            {
                (bx, by) = (bx + (i == 0 ? 1.7f : -1.9f) * up, by - up * 1.6f - up * up * .03f);
            }
            if (up > 90)
            {
                continue;
            }
            var px = i == 0 && up >= 0 ? picture.Crop(0, 0, picture.Width, picture.Height, flipX: true).GetPixels() : picture.GetPixels();
            _cast.Add((up < 0 ? by + 10 : 9000, () => view.Things.Add(new(px, picture.Width, picture.Height, bx, by, 0, 1, 0, 0))));
        }
    }

    // ---- over the finished picture: the dust of the landing, in the colour of the path

    public override void Paint(Scene scene)
    {
        if (_act != Act.Landing || _t is < 0 or > 40)
        {
            return;
        }
        float x = _land.X + 8 - (scene.View.CamX - 128) + To.OffX, y = _land.Y + 20 + To.OffY - (scene.View.CamY - 112);
        for (int i = 0; i < 26; i++)
        {
            float way = i * MathF.Tau / 26, speed = 1 + .22f * MathF.Sin(i * 5.3f), far = 6 + 46 * (1 - MathF.Exp(-_t / 11f)) * speed;
            Puff(scene, x + MathF.Cos(way) * far * 1.25f, y + MathF.Sin(way) * far * .6f - _t * .15f, 7 * speed * (1 - _t / 40f), .62f * (1 - _t / 40f));
        }
    }

    private static void Puff(Scene scene, float x, float y, float r, float strong)
    {
        for (int j = (int)(y - r); j <= y + r; j++)
        {
            for (int i = (int)(x - r); i <= x + r; i++)
            {
                int at = (j - Scene.Top) * Scene.Width + i - Scene.Left;
                if ((i - x) * (i - x) + (j - y) * (j - y) <= r * r && i >= Scene.Left && i < Scene.Left + Scene.Width && j >= Scene.Top && j < Scene.Top + Scene.Height)
                {
                    scene.Pixels[at] = LandView.Mix(scene.Pixels[at], 0xffd4ecdc, (int)(strong * 256)) | 0xff000000;
                }
            }
        }
    }
}
