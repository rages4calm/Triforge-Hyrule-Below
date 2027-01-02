using Triforge.Api;

namespace HyruleBelow;

/// The end of the last fight, in our own picture. He is out of breath and kneels, the sun comes up, and in its light one sees
/// who he was all the time. He raises a hand and goes. While nobody sees the game's own Link the Wardrobe takes the pictures
/// for this and for the way down.
internal sealed class LastLight : Trip
{
    // the script, in frames
    private const int Kneels = 40, Dawn = 84, White = 236, Stands = 284, Raises = 330, Breaks = 384, Alone = 500, Over = 580;

    /// Where the chicken stands in the morning: the same place as in the night before the climb.
    public static readonly (int X, int Y) Hen = (281, 389);

    private sealed class Bit { public float X, Y, Dx, Dy; public uint Color; public int Starts; }

    private readonly float _x, _y;
    private readonly ActorPicture _last;
    private readonly bool _flip;
    private readonly Wardrobe _looks = new();
    private readonly List<Bit> _bits = new();
    private readonly Random _dice = new(100);
    private ActorPicture _first;
    private List<Company.Fellow> _fellows = new();
    private Chickens _chickens;
    private float _camX, _camY;
    private int _lx, _ly, _t, _held;
    private bool _skips;
    private readonly bool _again;   // he has won already: only the light, and nobody is there

    /// x, y: where he is, room pixels; look: what he shows (Link's own picture, flip: mirrored).
    public LastLight(float x, float y, ActorPicture look, bool flip)
    {
        (_x, _y, _last, _flip) = (x, y, look, flip);
        Way = Way.Door;
    }

    /// He comes back to a roof that is his.
    public LastLight()
    {
        (_again, _t) = (true, White - 60);
        Way = Way.Door;
    }

    public override void Start(Floor from)
    {
        From = To = from;
        Height = from.Number;
        Tower.Stage = true;
        Tower.Scene.Over.Clear();   // (the display of the floor and the level: its part rests now)
        Opening.ShowHud(false);
        Game.Actors.AreHeld = true;
        (_lx, _ly) = from.LinkAt;
        _first = LinkPicture.Now(false);
        _fellows = Company.Fellows(from, Game.Players.Current);
        (_camX, _camY) = (Game.Camera.X - from.ToWorldX(0) + from.OffX, Game.Camera.Y - from.ToWorldY(0) + from.OffY);
        // first what is seen first
        _looks.Want(BodyPose.Lifting, 0, 0, Facing.Down);
        _looks.Want(BodyPose.Walking, 0, 0, Facing.Down, Facing.Up, Facing.Left, Facing.Right);
        _looks.Want(BodyPose.HoldingUpOneHand, 0, 0, Facing.Down);
        Opening.Dress(_looks);
    }

    public override bool Step()
    {
        Frame++;
        _t++;
        _held = (Tower.HeldByAny & Buttons.A) != 0 ? _held + 1 : 0;
        _skips |= Frame > 20 && ((Tower.PressedByAny & Buttons.Start) != 0 || _held > 24);
        _looks.Work();
        if (_skips && _t < Over - 30 && _looks.IsReady)
        {
            Game.Sound.PlayAmbient(AmbientSound.Stop);
            if (_t < White)
            {
                Game.Sound.PlayMusic(MusicTrack.FairyFountain);
            }
            _t = Over - 30;
            _bits.Clear();
        }
        if (_again && _t > White + 112 && _t < Over - 30)
        {
            _t = Over - 30;
        }
        if (_t >= Over - 3 && !_looks.IsReady)
        {
            _t = Over - 4;
        }
        if (_t >= Alone - 40)
        {
            _chickens ??= new Chickens(To, Hen.X, Hen.Y);
            _chickens.Stand();
        }
        if (_t >= Over)
        {
            return false;   // (from this frame on the game's own room is seen again)
        }
        Machine.HideRoom();
        Sounds();
        if (_t == Over - 1)
        {
            Game.Link.Pose = null;
            Game.Link.Facing = Facing.Down;
            Machine.ShowSprites();   // (seen from the next frame on)
        }
        return true;
    }

    private void Sounds()
    {
        var sound = Game.Sound;
        switch (_t)
        {
            case Kneels: sound.PlayEffect(SoundEffect.Thud); break;
            case Kneels + 12: sound.PlayEffect(SoundEffect.Clank); break;
            case Dawn: sound.PlayAmbient(AmbientSound.Stop); break;
            case White - 40: sound.PlayEffect(SoundEffect.MagicRefill); break;
            case White: sound.PlayMusic(MusicTrack.FairyFountain); break;
            case Breaks: sound.PlayEffect(SoundEffect.Fairy); break;
        }
    }

    public override void Stop()
    {
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Crew.Each(link => link.Facing = Facing.Down);
        Game.Memory.INIDISP_copy = 15;
        Machine.ShowSprites();
        Tower.Part<LastMorning>().Comes(_looks, _chickens ?? new Chickens(To, Hen.X, Hen.Y));
    }

    // ---- what is seen

    // how much of him is himself again: 0 the dark one, 1 Link
    private float Clear => Scene.Smooth((_t - 150) / 90f);

    public override void Look(Scene scene)
    {
        var view = scene.View;
        scene.Camera(_camX, _camY);
        view.Moving = true;
        (view.Lift, view.Fade) = (0, 1);
        scene.Floors(100, 100, false);
        float day = Scene.Smooth((_t - Dawn) / 150f);
        Tower.Part<Outside>().Instead = (.06f * (1 - day), .8f - .35f * Scene.Smooth((_t - White) / 200f), 0);

        var cast = new List<(float Y, Action Draw)> { (_ly, () => Link(view, _lx, _ly, _first, null)) };
        foreach (var one in _fellows)
        {
            cast.Add((one.Y, () => Link(view, one.X, one.Y, one.First, one.One)));
        }
        if (_t < Breaks && !_again)
        {
            cast.Add((_y, () => He(view)));
        }
        if (_t >= White)
        {
            _chickens ??= new Chickens(To, Hen.X, Hen.Y);
            cast.Add((Hen.Y - 23, () => _chickens.DrawOne(view)));
        }
        foreach (var (_, draw) in cast.OrderBy(c => c.Y))
        {
            draw();
        }
    }

    private void Link(TowerView view, int _lx, int _ly, ActorPicture _first, LinkPlayer who)
    {
        // he looks at the other one, and in the end over the land
        float dx = _x - _lx, dy = _y - _ly;
        var way = _t > Alone || _again ? Facing.Down : Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? Facing.Left : Facing.Right : dy < 0 ? Facing.Up : Facing.Down;
        var look = _t > 24 && _looks.IsReady ? _looks[BodyPose.Walking, 0, way] : _first;
        if (look == null)
        {
            return;
        }
        look = who != null && look != _first ? Company.Dressed(look, who) : look;
        if (look != _first && _looks.Shadow is { } under)
        {
            view.Things.Add(new(under.Image.GetPixels(), under.Image.Width, under.Image.Height, _lx + under.OffsetX, _ly + under.OffsetY, 0, 1, 0, 0));
        }
        view.Things.Add(new(look.Image.GetPixels(), look.Image.Width, look.Image.Height, _lx + look.OffsetX, _ly + look.OffsetY, 0, 1, 0, 0));
    }

    private (ActorPicture Look, bool Flip) HisLook()
    {
        var look = _t < Kneels ? null : _t < Stands ? _looks[BodyPose.Lifting, 0, Facing.Down] : _t < Raises ? _looks[BodyPose.Walking, 0, Facing.Down] : _looks[BodyPose.HoldingUpOneHand, 0, Facing.Down];
        return look == null ? (_last, _flip) : (look, false);
    }

    private void He(TowerView view)
    {
        var (look, flip) = HisLook();
        if (look == null)
        {
            return;
        }
        var image = flip ? look.Image.Crop(0, 0, look.Image.Width, look.Image.Height, flipX: true) : look.Image;
        float left = _x + (flip ? 16 - look.OffsetX - image.Width : look.OffsetX), top = _y + look.OffsetY, clear = Clear;
        if (clear > 0 && _looks.Shadow is { } under)
        {
            view.Things.Add(new(under.Image.GetPixels(), under.Image.Width, under.Image.Height, _x + under.OffsetX, _y + under.OffsetY, 0, 1, 0, 0) { Seen = (int)(256 * clear) });
        }
        if (clear < 1)
        {
            view.Things.Add(new(LastFight.Shade(image.GetPixels(), image.Width, image.Height), image.Width + 2, image.Height + 2, left - 1, top - 1, 0, 1, 0, 0) { Seen = clear > .5f ? (int)(512 * (1 - clear)) : 256 });
        }
        if (clear > 0)
        {
            view.Things.Add(new(image.GetPixels(), image.Width, image.Height, left, top, 0, 1, 0, 0) { Seen = (int)(256 * clear) });
        }
        if (_t == Breaks - 1)
        {
            Break(image, left, top);
        }
    }

    // every pixel of him goes its own way, from his feet up
    private void Break(ModImage image, float left, float top)
    {
        _bits.Clear();
        var px = image.GetPixels();
        for (int k = 0; k < px.Length; k++)
        {
            if (px[k] >> 24 != 0)
            {
                int u = k % image.Width, v = k / image.Width;
                _bits.Add(new Bit
                {
                    X = left + u, Y = top + v, Color = px[k], Starts = Breaks + (image.Height - v) * 5 / 4 + _dice.Next(16),
                    Dx = (_dice.NextSingle() - .5f) * .5f, Dy = -.4f - _dice.NextSingle() * .9f,
                });
            }
        }
    }

    // ---- over the finished picture: the light

    public override void Paint(Scene scene)
    {
        var px = scene.Pixels;
        float x0 = scene.View.CamX - 128, y0 = scene.View.CamY - 112;
        foreach (var bit in _bits)
        {
            int age = _t - bit.Starts;
            float gone = age / 64f;
            if (gone >= 1)
            {
                continue;
            }
            if (age > 0)
            {
                (bit.X, bit.Y) = (bit.X + bit.Dx + .35f * MathF.Sin((age + bit.Starts * 7) * .13f), bit.Y + bit.Dy * Math.Min(1, age / 18f));
            }
            int i = (int)MathF.Round(bit.X - x0) - Scene.Left, j = (int)MathF.Round(bit.Y - y0) - Scene.Top;
            if ((uint)i < Scene.Width && (uint)j < Scene.Height)
            {
                uint color = LandView.Mix(bit.Color, 0xffd8f8ff, (int)(256 * Math.Clamp(age / 14f, 0, 1)));
                ref uint to = ref px[j * Scene.Width + i];
                to = LandView.Mix(to, color, age <= 0 ? 256 : (int)(256 * (1 - gone * gone))) | 0xff000000;
            }
        }
        // the sun comes up on the right
        float all = _t < White ? Scene.Smooth((_t - Dawn) / (float)(White - Dawn)) : 1 - Scene.Smooth((_t - White - 6) / 110f);
        if (all <= .004f)
        {
            return;
        }
        int wide = Math.Min(Scene.Width, 832), from = (Scene.Width - wide) / 2;   // (a wider picture is for those who stand far apart, not for this)
        for (int i = 0; i < Scene.Width; i++)
        {
            float near = Math.Clamp((i - from) / (float)wide, 0, 1), much = Math.Min(1, all * (.42f + .95f * near * near) + (all > .8f ? (all - .8f) * 2.6f : 0));
            int part = (int)(256 * much);
            uint light = LandView.Mix(0xff90d0ff, 0xffe8fcff, (int)(256 * all));   // (gold, then nearly white)
            for (int j = 0; j < Scene.Height; j++)
            {
                ref uint to = ref px[j * Scene.Width + i];
                to = LandView.Mix(to, light, part) | 0xff000000;
            }
        }
    }
}
