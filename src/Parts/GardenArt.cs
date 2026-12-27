using Triforge.Api;

namespace HyruleBelow;

/// Our own pixels for what stands in a garden.
internal static class GardenArt
{
    public static uint C(int r, int g, int b) => 0xff000000 | (uint)(b << 16 | g << 8 | r);

    private static readonly uint Line = C(40, 24, 16), Wood = C(168, 104, 48), Light = C(216, 152, 80), Deep = C(112, 64, 32);
    private static readonly uint Brass = C(232, 184, 72), Shine = C(255, 240, 168), Dull = C(152, 104, 40);

    public sealed class Pad(int w, int h)
    {
        public readonly int W = w, H = h;
        public readonly uint[] Px = new uint[w * h];

        public Pad Box(int x, int y, int bw, int bh, uint color)
        {
            for (int j = Math.Max(0, y); j < Math.Min(H, y + bh); j++)
            {
                for (int i = Math.Max(0, x); i < Math.Min(W, x + bw); i++)
                {
                    Px[j * W + i] = color;
                }
            }
            return this;
        }

        public Pad Round(float cx, float cy, float rx, float ry, uint color)
        {
            for (int i = 0; i < Px.Length; i++)
            {
                float dx = (i % W + .5f - cx) / rx, dy = (i / W + .5f - cy) / ry;
                if (dx * dx + dy * dy <= 1)
                {
                    Px[i] = color;
                }
            }
            return this;
        }

        public Pad Put(ModImage image, int x, int y)
        {
            var from = image.GetPixels();
            for (int i = 0; i < from.Length; i++)
            {
                int px = x + i % image.Width, py = y + i / image.Width;
                if (from[i] >> 24 != 0 && (uint)px < W && (uint)py < H)
                {
                    Px[py * W + px] = from[i];
                }
            }
            return this;
        }

        public ModImage Image() => new(W, H, Px);
    }

    // 32 x 40: headboard, pillow, blanket
    public static readonly Pad Bed = new Pad(32, 40).Box(1, 0, 30, 40, Line).Box(2, 1, 28, 8, Wood).Box(3, 2, 26, 1, Light).Box(2, 7, 28, 2, Deep)
        .Box(2, 9, 28, 25, C(232, 232, 248)).Box(2, 9, 28, 1, C(168, 168, 208)).Box(7, 11, 18, 8, C(160, 160, 200)).Box(8, 11, 16, 7, C(255, 255, 255)).Box(9, 16, 14, 1, C(208, 208, 236))
        .Box(2, 34, 28, 5, Wood).Box(3, 35, 26, 1, Light).Box(2, 38, 28, 1, Deep).Put(new ModImage(28, 15, BlanketPixels(28, 15)), 2, 20);

    /// What lies over him while he sleeps.
    public static readonly ModImage Blanket = new(28, 15, BlanketPixels(28, 15));

    private static uint[] BlanketPixels(int w, int h)
    {
        var pad = new Pad(w, h).Box(0, 0, w, h, C(72, 120, 200)).Box(0, 0, w, 3, C(240, 240, 255)).Box(0, 3, w, 1, C(40, 72, 144)).Box(0, 4, 1, h, C(40, 72, 144)).Box(w - 1, 4, 1, h, C(40, 72, 144));
        for (int y = 5; y < h; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int u = (x + y) % 8, v = (x - y + 64) % 8;
                if (u == 0 || v == 0)
                {
                    pad.Px[y * w + x] = C(120, 168, 232);
                }
            }
        }
        return pad.Px;
    }

    // 104 x 34: the shop's rug
    public static readonly Pad Rug = MakeRug();

    private static Pad MakeRug()
    {
        var rug = new Pad(104, 34).Box(0, 1, 104, 32, Line).Box(1, 2, 102, 30, C(176, 48, 56)).Box(3, 4, 98, 26, C(240, 200, 96)).Box(4, 5, 96, 24, C(144, 32, 48));
        for (int k = 0; k < 3; k++)
        {
            rug.Round(20 + k * 32, 13, 12, 7, C(192, 72, 72)).Round(20 + k * 32, 13, 10, 5.4f, C(168, 48, 56));
        }
        for (int y = 2; y < 32; y += 3)
        {
            rug.Box(0, y, 1, 1, C(240, 224, 176)).Box(103, y, 1, 1, C(240, 224, 176));
        }
        return rug;
    }

    // 32 x 32: the lift's plate
    public static readonly Pad Plate = MakePlate();

    private static Pad MakePlate()
    {
        var plate = new Pad(32, 32).Round(16, 17, 16, 14.5f, Line).Round(16, 16, 15, 13.5f, Dull).Round(16, 15.5f, 14.4f, 12.6f, Brass).Round(16, 16, 11, 9.4f, Dull).Round(16, 16.4f, 10.2f, 8.6f, C(72, 80, 112));
        for (int k = 0; k < 5; k++)
        {
            plate.Box(15 - k, 10 + k, 2 + 2 * k, 1, Shine).Box(15 - k, 22 - k, 2 + 2 * k, 1, Brass);
        }
        return plate;
    }

    /// The lift's arch with its display, 36 x 44; its foot is the plate's back.
    public static ModImage Arch(string display, bool cage)
    {
        var arch = new Pad(36, cage ? 58 : 44);
        int foot = arch.H;
        foreach (int x in new[] { 1, 31 })
        {
            arch.Box(x, 8, 4, foot - 8, Line).Box(x + 1, 8, 2, foot - 9, Brass).Box(x + 1, 8, 1, foot - 9, Shine);
        }
        arch.Box(4, 0, 28, 1, Line).Box(2, 1, 32, 14, Line).Box(3, 2, 30, 12, Brass).Box(3, 2, 30, 1, Shine).Box(3, 13, 30, 1, Dull).Box(6, 3, 24, 10, C(24, 16, 32));
        var words = Numbers.Words(display, C(255, 144, 64));
        return arch.Put(words, 18 - words.Width / 2, 8 - words.Height / 2).Image();
    }

    /// A purse full of rupees.
    public static readonly ModImage Purse = new Pad(16, 16).Round(8, 10, 7, 6, Line).Round(8, 10, 6, 5, Wood).Round(7, 9, 3.6f, 3, Light).Box(5, 2, 6, 3, Line).Box(6, 2, 4, 3, Wood)
        .Box(4, 5, 8, 1, Line).Box(5, 5, 6, 1, Shine).Box(7, 9, 2, 4, C(64, 200, 96)).Box(7, 9, 1, 3, C(176, 255, 184)).Image();

    /// Words on a small dark plate.
    public static ModImage Sign(string text, uint color)
    {
        if (!s_signs.TryGetValue((text, color), out var sign))
        {
            var words = Numbers.Words(text, color);
            s_signs[(text, color)] = sign = new Pad(words.Width + 8, words.Height + 6).Box(1, 0, words.Width + 6, words.Height + 6, Line).Box(0, 1, words.Width + 8, words.Height + 4, Line)
                .Box(1, 1, words.Width + 6, words.Height + 4, C(48, 32, 40)).Put(words, 4, 3).Image();
        }
        return sign;
    }

    private static readonly Dictionary<(string, uint), ModImage> s_signs = new();

    /// A list to choose from.
    public static ModImage List(string title, IReadOnlyList<string> lines, int at)
    {
        int width = Math.Max(120, lines.Append(title).Max(line => Numbers.Words(line, Numbers.White).Width) + 32);
        int first = Math.Clamp(at - 2, 0, Math.Max(0, lines.Count - 6)), count = Math.Min(6, lines.Count);
        int height = 34 + count * 13;
        var list = new Pad(width, height).Box(1, 0, width - 2, height, Line).Box(0, 1, width, height - 2, Line).Box(1, 1, width - 2, height - 2, Brass).Box(2, 2, width - 4, height - 4, Dull).Box(3, 3, width - 6, height - 6, C(28, 20, 40));
        var head = Numbers.Words(title, Numbers.Gold);
        list.Put(head, width / 2 - head.Width / 2, 8).Box(10, 21, width - 20, 1, Dull);
        for (int k = 0; k < count; k++)
        {
            int y = 27 + k * 13;
            bool on = first + k == at;
            if (on)
            {
                list.Box(8, y - 2, width - 16, 12, C(88, 56, 40));
            }
            list.Put(Numbers.Words(lines[first + k], on ? C(255, 144, 64) : Numbers.White), 16, y);
        }
        return list.Image();
    }
}
