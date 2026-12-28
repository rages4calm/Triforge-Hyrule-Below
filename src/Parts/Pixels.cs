using Triforge.Api;

namespace HyruleBelow;

/// Small letters and plates of our own, for the HUD: 3 x 5 for words, 5 x 7 for the lift's numbers.
internal static class Pixels
{
    public const uint Ink = 0xff181010, Rim = 0xff88b8d8, RimDark = 0xff385878, Amber = 0xff40b0f8, AmberDim = 0xff102038;

    private static readonly Dictionary<char, string> s_small = new()
    {
        ['F'] = "7 4 6 4 4", ['L'] = "4 4 4 4 7", ['O'] = "7 5 5 5 7", ['R'] = "6 5 6 5 5", ['V'] = "5 5 5 5 2",
        ['0'] = "7 5 5 5 7", ['1'] = "2 6 2 2 7", ['2'] = "7 1 7 4 7", ['3'] = "7 1 3 1 7", ['4'] = "5 5 7 1 1",
        ['5'] = "7 4 7 1 7", ['6'] = "7 4 7 5 7", ['7'] = "7 1 1 2 2", ['8'] = "7 5 7 5 7", ['9'] = "7 5 7 1 7",
    };

    private static readonly Dictionary<char, string> s_digits = new()
    {
        ['0'] = "14 17 17 17 17 17 14", ['1'] = "4 12 4 4 4 4 14", ['2'] = "14 17 1 6 8 16 31", ['3'] = "30 1 1 14 1 1 30",
        ['4'] = "2 6 10 18 31 2 2", ['5'] = "31 16 30 1 1 17 14", ['6'] = "14 16 16 30 17 17 14", ['7'] = "31 1 2 4 4 8 8",
        ['8'] = "14 17 17 14 17 17 14", ['9'] = "14 17 17 15 1 1 14", ['G'] = "14 17 16 23 17 17 14", ['B'] = "30 17 17 30 17 17 30",
    };

    /// Words of 3 x 5 letters, 4 pixels each.
    public static void Small(uint[] px, int width, string text, int x, int y, uint color) => Put(px, width, s_small, 3, text, x, y, color, 0, 999);

    /// Numbers of 5 x 7, 6 pixels each; only the rows from top to bottom (exclusive) are drawn.
    public static void Digits(uint[] px, int width, string text, int x, int y, uint color, int top = 0, int bottom = 999) => Put(px, width, s_digits, 5, text, x, y, color, top, bottom);

    private static void Put(uint[] px, int width, Dictionary<char, string> font, int wide, string text, int x, int y, uint color, int top, int bottom)
    {
        foreach (char letter in text)
        {
            if (font.TryGetValue(letter, out string shape))
            {
                string[] rows = shape.Split(' ');
                for (int r = 0; r < rows.Length; r++)
                {
                    int bits = int.Parse(rows[r]);
                    for (int c = 0; c < wide; c++)
                    {
                        if ((bits >> (wide - 1 - c) & 1) != 0 && y + r >= top && y + r < bottom)
                        {
                            px[(y + r) * width + x + c] = color;
                        }
                    }
                }
            }
            x += wide + 1;
        }
    }

    /// A dark plate with the thin light frame of the game's boxes, its corners cut.
    public static uint[] Plate(int width, int height, uint fill)
    {
        var px = new uint[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sideways = Math.Min(x, width - 1 - x), upright = Math.Min(y, height - 1 - y);
                if (sideways + upright == 0)
                {
                    continue;
                }
                int rim = Math.Min(sideways, upright);
                px[y * width + x] = rim == 0 ? Ink : rim == 1 ? (y < height / 2 ? Rim : RimDark) : fill;
            }
        }
        return px;
    }

    /// A picture blown up, each pixel a square.
    public static ModImage Bigger(ModImage from, int times)
    {
        var old = from.GetPixels();
        int w = from.Width * times, h = from.Height * times;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = old[i / w / times * from.Width + i % w / times];
        }
        return new ModImage(w, h, px);
    }

    /// One picture laid into another.
    public static void Lay(uint[] px, int width, ModImage picture, int x, int y)
    {
        var from = picture.GetPixels();
        int height = px.Length / width;
        for (int i = 0; i < from.Length; i++)
        {
            int px1 = x + i % picture.Width, py = y + i / picture.Width;
            if (from[i] >> 24 != 0 && px1 >= 0 && px1 < width && py >= 0 && py < height)
            {
                px[py * width + px1] = from[i];
            }
        }
    }
}
