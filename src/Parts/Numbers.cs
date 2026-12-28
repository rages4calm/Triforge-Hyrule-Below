using Triforge.Api;

namespace HyruleBelow;

/// The number of every blow, the foes' life bars, the sparks.
internal sealed class Numbers : Part
{
    public const uint Gold = 0xff48c8f8, White = 0xfff8f8f8, Red = 0xff5060f8, Green = 0xff68e078;   // 0xAABBGGRR

    private sealed class Number { public ModImage Text; public float X, Y; public int Age; }

    private static readonly Dictionary<(string, uint), ModImage> s_words = new();
    private static readonly Dictionary<int, ModImage> s_sparks = new();
    private static readonly Dictionary<(int, int, uint, int), ModImage> s_bars = new();

    private readonly List<Number> _numbers = new();

    public override void Begin(bool resumed)
    {
        _numbers.Clear();
        Blows.Landed -= Landed;
        Blows.Landed += Landed;
    }

    public override void End()
    {
        Blows.Landed -= Landed;
        _numbers.Clear();
    }

    // how much a blow takes is Blows' own; here it is only shown
    private void Landed(Sprite foe, int number, bool great)
    {
        Show(great ? number + "!" : number.ToString(), great ? Gold : White, foe.X + 8, foe.Y - 8);
    }

    /// A small text that rises from a place of the world and goes; x is its middle.
    public void Show(string text, uint color, int x, int y)
    {
        if (!Options.Numbers)
        {
            return;
        }
        var picture = Words(text, color);
        _numbers.Add(new Number { Text = picture, X = x - picture.Width / 2, Y = y });
    }

    public override void Always()
    {
        if (Tower.Riding)
        {
            _numbers.Clear();
            return;
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            if (Options.Numbers && foe.Exists && foe.IsAlive && foe.Kind == ActorKind.Enemy && Blows.HasLife(foe) && Blows.Left(foe) is > 0 and < 1 and var left)
            {
                Game.Graphics.DrawWorldInFront(Bar(18, Math.Max(1, (int)(left * 16)), Red, 4), 0, foe.X - 1, foe.Y - 7, 3);
            }
        }
        foreach (var number in _numbers)
        {
            number.Age++;
            float t = Math.Min(1, number.Age / 8f);
            float up = 9 * (1 - (1 - t) * (1 - t)) + Math.Max(0, number.Age - 22) * .5f;
            Game.Graphics.DrawWorldInFront(number.Text, 0, (int)number.X, (int)(number.Y - up), 3);
        }
        _numbers.RemoveAll(number => number.Age > 40);
    }

    // (the game's letters have no percent sign: an empty place, where ours goes)
    private static ModImage Percent(ModImage picture, string text, uint color)
    {
        if (!text.Contains('%'))
        {
            return picture;
        }
        var px = (uint[])picture.GetPixels().Clone();
        string[] rows = ["11...1", "11..1.", "...1..", "..1...", ".1..11", "1...11"];
        for (int i = text.IndexOf('%'); i >= 0; i = text.IndexOf('%', i + 1))
        {
            for (int k = 0; k < 36; k++)
            {
                if (rows[k / 6][k % 6] == '1')
                {
                    px[(k / 6 + 1) * picture.Width + i * 8 + k % 6] = color;
                }
            }
        }
        return new ModImage(picture.Width, picture.Height, px);
    }

    /// The game's own small letters as a picture.
    public static ModImage Words(string text, uint color)
    {
        if (!s_words.TryGetValue((text, color), out var picture))
        {
            s_words[(text, color)] = picture = Percent(ModImage.Text(text, color, false), text, color);
        }
        return picture;
    }

    /// A little star of 5 x 5 pixels, twinkling by its age.
    public static ModImage Spark(int age)
    {
        int k = age / 4 % 3;
        if (s_sparks.TryGetValue(k, out var known))
        {
            return known;
        }
        const uint tip = 0xff2080c8;
        var px = new uint[25];
        px[12] = 0xffffffff;
        if (k != 1)
        {
            px[11] = px[13] = px[7] = px[17] = Gold;
        }
        if (k == 2)
        {
            px[10] = px[14] = px[2] = px[22] = tip;
        }
        return s_sparks[k] = new ModImage(5, 5, px);
    }

    /// A bar with a dark edge, filled up to "full" pixels.
    public static ModImage Bar(int width, int full, uint color, int height)
    {
        var key = (width, full, color, height);
        if (s_bars.TryGetValue(key, out var known))
        {
            return known;
        }
        var px = new uint[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool edge = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                px[y * width + x] = edge ? 0xff181010 : x > full ? 0xff402828 : y == 1 ? Mix(color, White, .45f) : color;
            }
        }
        return s_bars[key] = new ModImage(width, height, px);
    }

    public static uint Mix(uint a, uint b, float t)
    {
        uint mixed = 0xff000000;
        for (int k = 0; k < 24; k += 8)
        {
            mixed |= (uint)((a >> k & 255) * (1 - t) + (b >> k & 255) * t) << k;
        }
        return mixed;
    }
}
