using Triforge.Api;

namespace HyruleBelow;

/// What a stolen piece leaves behind: a neat hole in the land with earth walls, a fence of little poles and a board. And the label on the
/// goods. All drawn here.
internal static class StolenArt
{
    private const int Edge = 64;   // so much of the land round the hole is drawn again

    // 5 x 7 letters, only the ones the board needs
    private static readonly Dictionary<char, string> s_letters = new()
    {
        ['B'] = "####.#...##...#####.#...##...#####.", ['A'] = ".###.#...##...#######...##...##...#", ['C'] = ".#####....#....#....#....#.....####",
        ['K'] = "#...##..#.#.#..##...#.#..#..#.#...#", ['S'] = ".#####....#.....###.....#....#####.", ['O'] = ".###.#...##...##...##...##...#.###.", ['N'] = "#...###..##.#.##..###...##...##...#",
    };

    /// Digs the place out of the land as it is seen from above.
    public static void Dig(LandView land, StolenPlace place)
    {
        var (hx, hy, hw, hh) = place.Hole;
        int left = (hx - Edge) / 64 * 64, top = (hy - Edge) / 64 * 64, w = (hx + hw + Edge + 63) / 64 * 64 - left, h = (hy + hh + Edge + 63) / 64 * 64 - top;
        left = Math.Max(0, left);
        top = Math.Max(0, top);
        w = Math.Min(w, LandView.Side - left);
        h = Math.Min(h, LandView.Side - top);
        var from = (place.Dark ? land.DarkMips : land.LightMips)[0];
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            Array.Copy(from, (top + y) * LandView.Side + left, px, y * w, w);
        }
        Hole(px, w, h, hx - left, hy - top, hw, hh, place.Dark);
        land.Change(place.Dark, left, top, w, h, px);
    }

    private static void Hole(uint[] px, int w, int h, int x0, int y0, int hw, int hh, bool dark)
    {
        const int Back = 62, Side = 20;   // the walls' height in the picture: the far one is seen best
        uint C(int r, int g, int b) => dark ? LandView.Rgb(r * 9 / 10, g * 8 / 10, b) : LandView.Rgb(r, g, b);
        void Box(int x, int y, int bw, int bh, uint color)
        {
            for (int j = Math.Max(0, y); j < Math.Min(h, y + bh); j++)
            {
                for (int i = Math.Max(0, x); i < Math.Min(w, x + bw); i++)
                {
                    px[j * w + i] = color;
                }
            }
        }
        int Noise(int x, int y) => (int)((uint)(x * 73856093 ^ y * 19349663) * 2654435761u >> 26);   // 0..63
        uint line = C(26, 18, 14);

        // a worn rim, then the walls in layers, then the ground
        for (int y = -10; y < hh + 10; y++)
        {
            for (int x = -10; x < hw + 10; x++)
            {
                int px0 = x0 + x, py0 = y0 + y;
                if ((uint)px0 >= (uint)w || (uint)py0 >= (uint)h)
                {
                    continue;
                }
                int at = py0 * w + px0, n = Noise(px0 / 4, py0 / 4);
                if (x < 0 || y < 0 || x >= hw || y >= hh)
                {
                    int off = Math.Max(Math.Max(-x, x - hw + 1), Math.Max(-y, y - hh + 1));
                    px[at] = off <= 3 ? line : off <= 6 + n / 16 ? C(150, 108, 64) : px[at];
                    continue;
                }
                int deep = Math.Min(y, Back), side = Math.Min(x, hw - 1 - x);
                uint color;
                if (y < Back && side >= Side * y / Back)
                {
                    int layer = (y + (Noise(px0 / 24, 3) & 7)) / 12;
                    color = y < 7 ? C(74, 50, 28) : (layer % 4) switch { 0 => C(150, 100, 58), 1 => C(132, 84, 48), 2 => C(112, 72, 44), _ => C(124, 90, 62) };
                    color = n > 56 ? C(176, 140, 100) : n < 6 ? C(92, 60, 36) : color;
                    color = LandView.Mix(color, 0xff000000, y * 90 / Back);
                }
                else if (side < Side)
                {
                    color = x < hw / 2 ? C(70, 44, 28) : C(104, 68, 42);
                    color = n > 54 ? C(124, 90, 60) : color;
                }
                else
                {
                    // the ground: darker under the walls, with a puddle where it has rained in
                    color = n > 58 ? C(106, 80, 58) : n < 8 ? C(52, 36, 28) : C(68, 48, 36);
                    int near = Math.Min(Math.Min(y - Back, 2 * (side - Side)), 40);
                    color = LandView.Mix(color, 0xff000000, (40 - near) * 3);
                    float dx = (x - hw * .26f) / 46, dy = (y - hh * .78f) / 20;
                    color = dx * dx + dy * dy < 1 ? dx * dx + dy * dy < .7f ? C(84, 120, 168) : C(44, 60, 92) : color;
                }
                px[at] = color;
            }
        }

        // poles round it, red and white, with a rope
        void Pole(int x, int y)
        {
            Box(x - 6, y - 22, 12, 24, line);
            Box(x - 4, y - 20, 8, 7, LandView.Rgb(216, 48, 40));
            Box(x - 4, y - 13, 8, 7, LandView.Rgb(248, 248, 240));
            Box(x - 4, y - 6, 8, 6, LandView.Rgb(216, 48, 40));
        }
        const int Out = 18;
        for (int k = 0; k < 2; k++)
        {
            Box(x0 - Out, y0 - Out - 14 + k * (hh + 2 * Out + 6), hw + 2 * Out, 3, LandView.Rgb(240, 232, 208));
            Box(x0 - Out - 1 + k * (hw + 2 * Out), y0 - Out - 14, 3, hh + 2 * Out, LandView.Rgb(240, 232, 208));
        }
        int across = Math.Max(2, hw / 64), down = Math.Max(2, hh / 64);
        for (int j = 0; j <= down; j++)
        {
            for (int i = 0; i <= across; i++)
            {
                if (i == 0 || j == 0 || i == across || j == down)
                {
                    Pole(x0 - Out + i * (hw + 2 * Out) / across, y0 - Out + j * (hh + 2 * Out + 6) / down);
                }
            }
        }

        // the board
        const int Dot = 6, Wide = 4 * 6 * Dot + 20, High = 2 * 8 * Dot + 20;
        int bx = x0 + (hw - Wide) / 2 + 24, by = y0 + Back + (hh - Back - High) / 2 - 16;
        Box(bx + 24, by + High, 10, 26, line);
        Box(bx + Wide - 34, by + High, 10, 26, line);
        Box(bx + 8, by + 8, Wide, High, LandView.Rgb(24, 16, 12));
        Box(bx, by, Wide, High, line);
        Box(bx + 4, by + 4, Wide - 8, High - 8, LandView.Rgb(250, 244, 222));
        string[] words = ["BACK", "SOON"];
        for (int k = 0; k < 8; k++)
        {
            string letter = s_letters[words[k / 4][k % 4]];
            for (int i = 0; i < 35; i++)
            {
                if (letter[i] == '#')
                {
                    Box(bx + 13 + (k % 4 * 6 + i % 5) * Dot, by + 13 + (k / 4 * 8 + i / 5) * Dot, Dot, Dot, LandView.Rgb(176, 28, 28));
                }
            }
        }
    }

    /// The label on its stick, 16 x 22: paper, a string, a red stamp.
    public static readonly ModImage Label = MakeLabel();

    private static ModImage MakeLabel()
    {
        uint line = GardenArt.C(40, 28, 20), wood = GardenArt.C(150, 104, 60), paper = GardenArt.C(248, 240, 216), ink = GardenArt.C(96, 84, 76), stamp = GardenArt.C(200, 48, 48);
        return new GardenArt.Pad(16, 22).Box(6, 12, 4, 10, line).Box(7, 12, 2, 9, wood)
            .Box(1, 0, 14, 13, line).Box(0, 1, 16, 11, line).Box(1, 1, 14, 11, paper)
            .Box(3, 3, 8, 1, ink).Box(3, 5, 10, 1, ink).Box(3, 7, 5, 1, ink).Box(10, 7, 3, 3, stamp).Image();
    }

    /// Something shines in the grass: 4 steps.
    public static readonly ModImage[] Glint = [Shine(0), Shine(1), Shine(2), Shine(1)];

    private static ModImage Shine(int size)
    {
        uint white = GardenArt.C(255, 255, 240), gold = GardenArt.C(248, 216, 112);
        var pad = new GardenArt.Pad(9, 9).Box(4 - size, 4, 1 + 2 * size, 1, gold).Box(4, 4 - size, 1, 1 + 2 * size, gold).Box(4, 4, 1, 1, white);
        return size < 2 ? pad.Image() : pad.Box(3, 4, 3, 1, white).Box(4, 3, 1, 3, white).Image();
    }
}
