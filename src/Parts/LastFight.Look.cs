using Triforge.Api;

namespace HyruleBelow;

/// What is seen of the last fight: he himself, made from Link's own pictures; the way he will come; his crescents; the
/// sky, which gets lighter with every blow.
internal sealed partial class LastFight
{
    private const int Whole = 8;       // eighths of him

    private const uint Violet = 0xffe854a0, Pale = 0xffffb8e8, Deep = 0xff581828, Night = 0xff30101c;   // 0xAABBGGRR

    private sealed record Look(ModImage Image, int X, int Y);
    private sealed class Rest { public ActorPicture Look; public bool Flip; public float X, Y; public int Age; }
    private sealed class Mote { public float X, Y, Dx, Dy; public int Age, Life = 20; public bool Light; }

    private readonly Dictionary<(ulong, bool, int), Look> _dark = new();
    private readonly List<Rest> _rests = new();
    private readonly List<Mote> _motes = new();
    private readonly Dictionary<(int, int), ModImage> _crescents = new();
    private static ModImage s_dot, s_star, s_light, s_ring;

    private ActorPicture _now, _look;   // Link as he is seen now; what the other one shows
    private bool _flip;
    private float _sky;
    private (float Night, float Dusk, float Dark) _own;

    private void Show(ActorPicture look, bool flip) => (_look, _flip) = (look ?? _look, look == null ? _flip : flip);

    private void Burst(float x, float y, int count, float speed)
    {
        for (int k = 0; k < count; k++)
        {
            float way = _dice.NextSingle() * MathF.Tau, fast = speed * (.5f + _dice.NextSingle() * .7f);
            _motes.Add(new Mote { X = x, Y = y, Dx = MathF.Cos(way) * fast, Dy = MathF.Sin(way) * fast, Life = 12 + _dice.Next(10) });
        }
    }

    // Link's picture as the dark one; part: how many eighths of him are there
    private Look Dark(ActorPicture look, bool flip, int part)
    {
        if (look == null || part <= 0)
        {
            return null;
        }
        var image = look.Image;
        var px = image.GetPixels();
        ulong hash = 14695981039346656037;
        foreach (uint c in px)
        {
            hash = (hash ^ c) * 1099511628211;
        }
        hash = (hash ^ (uint)(image.Width << 20 ^ look.OffsetX << 10 ^ look.OffsetY)) * 1099511628211;
        if (_dark.TryGetValue((hash, flip, part), out var known))
        {
            return known;
        }
        if (flip)
        {
            image = image.Crop(0, 0, image.Width, image.Height, flipX: true);
        }
        int wide = image.Width + 2, tall = image.Height + 2;
        var dark = Shade(image.GetPixels(), image.Width, image.Height);
        for (int k = 0; k < dark.Length && part < Whole; k++)
        {
            int x = k % wide & 3, y = k / wide & 3;
            int at = ((x ^ y) & 1) << 3 | (y & 1) << 2 | ((x ^ y) & 2) << 0 | (y & 2) >> 1;   // (an even spread of 0-15)
            if (at >= part * 2)
            {
                dark[k] = 0;
            }
        }
        if (_dark.Count > 600)
        {
            _dark.Clear();
        }
        int left = flip ? 16 - look.OffsetX - image.Width : look.OffsetX;
        return _dark[(hash, flip, part)] = new Look(new ModImage(wide, tall, dark), left - 1, look.OffsetY - 1);
    }

    // As on the floors below him (Shadow.Dark), but one sees who it is: his face, his arms, and a light on his blade.
    internal static uint[] Shade(uint[] px, int w, int h)
    {
        int wide = w + 2;
        var dark = new uint[wide * (h + 2)];
        bool On(int x, int y) => (uint)x < w && (uint)y < h && px[y * w + x] >> 24 != 0;
        for (int y = -1; y <= h; y++)
        {
            for (int x = -1; x <= w; x++)
            {
                int i = (y + 1) * wide + x + 1;
                if (On(x, y))
                {
                    uint c = px[y * w + x];
                    int light = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8);
                    dark[i] = light > 205 ? LandView.Rgb(214, 176, 255)
                        : light < 48 ? LandView.Rgb(12, 4, 26) : LandView.Rgb(24 + light * 58 / 256, 10 + light * 30 / 256, 46 + light * 96 / 256);
                }
                else if (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1))
                {
                    dark[i] = LandView.Rgb(146, 82, 228);
                }
            }
        }
        return dark;
    }

    private void Draw(ActorPicture look, bool flip, float x, float y, float z, int part)
    {
        if (Dark(look, flip, part) is { } dark)
        {
            Game.Graphics.DrawWorldStanding(dark.Image, 0, _floor.ToWorldX((int)MathF.Round(x)) + dark.X, _floor.ToWorldY((int)MathF.Round(y - z)) + dark.Y, _floor.ToWorldY((int)y + 17));
        }
    }

    // on the ground: under everybody
    private void Lay(ModImage image, float x, float y)
    {
        Game.Graphics.DrawWorldStanding(image, 0, _floor.ToWorldX((int)MathF.Round(x) - image.Width / 2), _floor.ToWorldY((int)MathF.Round(y) - image.Height / 2), _floor.ToWorldY(0));
    }

    public override void Always()
    {
        if (_act == Act.None || Tower.Here != _floor || Tower.Riding)
        {
            return;
        }
        Sky();
        Ground();
        for (int k = _rests.Count - 1; k >= 0; k--)
        {
            var rest = _rests[k];
            if (Tower.Playing)
            {
                rest.Age++;
            }
            int part = Whole - rest.Age / 3;
            if (part <= 0)
            {
                _rests.RemoveAt(k);
                continue;
            }
            Draw(rest.Look, rest.Flip, rest.X, rest.Y, 0, part);
        }
        if (_away == 0 && _look != null && _forming > 0)
        {
            int part = _forming >= Forms ? Whole : _forming == 1 ? 1 + _clock / 6 % 2 : 1 + _forming * 6 / Forms;
            bool blinks = _safe > 14 && _safe / 2 % 2 == 0;   // (just struck)
            Draw(_look, _flip, _x + (_act == Act.Himself && _mood == Mood.Winds ? _clock / 2 % 2 : 0), _y, _z, blinks ? 3 : part);
        }
        foreach (var beam in _beams)
        {
            var image = Crescent(beam.Dx, beam.Dy, beam.Age / 3 % 2);
            Game.Graphics.DrawWorldInFront(image, 0, _floor.ToWorldX((int)beam.X - image.Width / 2), _floor.ToWorldY((int)beam.Y - image.Height / 2), 2);
        }
        for (int k = _motes.Count - 1; k >= 0; k--)
        {
            var mote = _motes[k];
            if (Tower.Playing)
            {
                mote.Age++;
                (mote.X, mote.Y) = (mote.X + mote.Dx, mote.Y + mote.Dy);
                (mote.Dx, mote.Dy) = (mote.Dx * .93f, mote.Dy * .93f);
            }
            if (mote.Age >= mote.Life)
            {
                _motes.RemoveAt(k);
                continue;
            }
            var image = mote.Light ? LightDot : mote.Age < mote.Life / 2 ? Star : Dot;
            Game.Graphics.DrawWorldInFront(image, 0, _floor.ToWorldX((int)mote.X - image.Width / 2), _floor.ToWorldY((int)mote.Y - image.Height / 2), 2);
        }
    }

    // what one has to know: where he will come along, where the mirror is, where he will land
    private void Ground()
    {
        if (_act == Act.Echo)
        {
            int behind = s_behind[Math.Min(Wounds, s_behind.Length - 1)];
            const int apart = 14;
            for (int k = behind - 1 - (apart - 1 - _clock % apart); k > 8; k -= apart)
            {
                var mark = _trail[_n - 1 - k & 255];
                if (mark.Look != null && k > _away - 8)
                {
                    Lay(k > behind / 2 ? Star : Dot, mark.X + 8, mark.Y + 20);
                }
            }
        }
        else if (_act == Act.Mirror && Tower.Playing && _clock % 4 == 0)
        {
            _motes.Add(new Mote { X = 256, Y = 214 + _dice.Next(232), Dy = -.35f, Life = 26 });
        }
        else if (_act == Act.Himself && _mood == Mood.Jumps && _m < JumpFor && _m / 3 % 3 != 2)
        {
            Lay(Ring, _toX + 8, _toY + 17);
        }
    }

    private void Sky()
    {
        _sky = Math.Min(1, _sky + 1 / 140f);
        float share = Wounds / (float)All, soft = Scene.Smooth(_sky), flash = _flash / 16f;
        float night = (1 - share * .94f) * (1 - .6f * flash), dusk = .8f * Scene.Smooth((Wounds - 5) / 8f) + .25f * flash;
        Tower.Part<Outside>().Instead = (_own.Night + (night - _own.Night) * soft, _own.Dusk + (Math.Min(1, dusk) - _own.Dusk) * soft, _own.Dark * (1 - soft));
    }

    // ---- small pictures

    private static ModImage Dot => s_dot ??= Paint(3, ".v.", "vvv", ".v.");

    private static ModImage Star => s_star ??= Paint(5, "..v..", ".vpv.", "vpwpv", ".vpv.", "..v..");

    private static ModImage LightDot => s_light ??= Paint(3, ".p.", "pwp", ".p.");

    private static ModImage Paint(int wide, params string[] rows) => new(wide, rows.Length, string.Concat(rows).Select(c => c switch { 'v' => Violet, 'p' => Pale, 'w' => 0xffffffff, 'd' => Deep, _ => 0u }).ToArray());

    // the edge of his landing
    private static ModImage Ring
    {
        get
        {
            if (s_ring == null)
            {
                const int w = JumpReach * 2 + 2, h = (int)(JumpReach * 1.7f) + 2;
                var px = new uint[w * h];
                for (int k = 0; k < px.Length; k++)
                {
                    float x = (k % w - w / 2f + .5f) / JumpReach, y = (k / w - h / 2f + .5f) / (JumpReach * .85f), far = MathF.Sqrt(x * x + y * y);
                    px[k] = far is > .95f and < 1 ? Pale : far is > .89f and <= .95f ? Violet : far < .89f && (k % w + k / w) % 4 == 0 && k / w % 2 == 0 ? Deep : 0;
                }
                s_ring = new ModImage(w, h, px);
            }
            return s_ring;
        }
    }

    // a sickle that flies that way
    private ModImage Crescent(float dx, float dy, int beat)
    {
        int way = (int)MathF.Round(MathF.Atan2(dy, dx) / MathF.Tau * 16) & 15;
        if (_crescents.TryGetValue((way, beat), out var known))
        {
            return known;
        }
        const int size = 23;
        const float mid = size / 2f;
        float a = way * MathF.Tau / 16, cos = MathF.Cos(a), sin = MathF.Sin(a);
        var px = new uint[size * size];
        for (int k = 0; k < px.Length; k++)
        {
            float x = k % size + .5f - mid, y = k / size + .5f - mid, u = x * cos + y * sin, v = -x * sin + y * cos;
            // (between a circle and the same one further back)
            float outer = MathF.Sqrt((u + 5) * (u + 5) + v * v), inner = MathF.Sqrt((u + 10.5f) * (u + 10.5f) + v * v);
            if (outer < 10.5f && inner > 11.5f)
            {
                px[k] = outer > 9.2f ? beat == 0 ? Pale : 0xffffffff : outer > 7.6f ? Violet : beat == 0 ? Deep : Night;
            }
        }
        return _crescents[(way, beat)] = new ModImage(size, size, px);
    }
}
