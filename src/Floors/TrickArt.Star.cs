namespace HyruleBelow;

// The star's floors (block 3): blue inlays with gold stars where the floor will go, their pale outline over the sky where
// floor will come, and the great star he steps on. All drawn here, over the block's own floor.
internal static partial class TrickArt
{
    private static readonly string[] s_starIcon =
        ["    yy    ", "    yy    ", "   #yy#   ", "yyyywyyyyy", " yywwwyyo ", "  yywyyo  ", "  yyyyoo  ", " yyyooooo ", " yyo  ooo ", " yo    oo "];

    // (0xAABBGGRR)
    private static uint Ink(int rgb) => 0xff000000 | (uint)(rgb & 255) << 16 | (uint)(rgb & 0xff00) | (uint)(rgb >> 16 & 255);

    private static readonly uint s_blue = Ink(0x3c78c8), s_line = Ink(0xb8dcf8), s_deep = Ink(0x182c58), s_gold = Ink(0xf8e098), s_bronze = Ink(0xc08838);

    // what a pixel of an inlay is
    private enum Part_ : byte { None, Face, Joint, Line, Light, Shade, Outline }

    /// A star of five points, its middle at 0, 0: 1 the lit half of a point, 2 the other half, 0 outside.
    private static int InStar(float x, float y, float radius)
    {
        float far = MathF.Sqrt(x * x + y * y), way = (MathF.Atan2(x, -y) / MathF.Tau + 1) % 1 * 5;
        float part = way - MathF.Floor(way), side = Math.Min(part, 1 - part) * 2;   // 0 at a point, 1 in the notch between two
        float a = side * MathF.PI / 5, notch = radius * .44f;
        float edge = radius * notch * MathF.Sin(MathF.PI / 5) / (radius * MathF.Sin(a) + notch * MathF.Sin(MathF.PI / 5 - a));
        return far > edge ? 0 : part < .5f ? 2 : 1;
    }

    private static readonly byte[] s_small = Stamp(24, 9.5f);

    // a star with its dark outline as a stamp: 0 nothing, 1 light, 2 shade, 3 outline
    private static byte[] Stamp(int size, float radius)
    {
        var stamp = new byte[size * size];
        float c = (size - 1) / 2f;
        for (int i = 0; i < stamp.Length; i++)
        {
            stamp[i] = (byte)InStar(i % size - c, i / size - c - .8f, radius);
        }
        for (int i = 0; i < stamp.Length; i++)
        {
            int x = i % size, y = i / size;
            if (stamp[i] == 0 && (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1)))
            {
                stamp[i] = 3;
            }
        }
        return stamp;
        bool On(int x, int y) => (uint)x < size && (uint)y < size && stamp[y * size + x] is 1 or 2;
    }

    // the inlay of a panel at a pixel of the room. inside: which tiles of it can be seen as they are (not a rim)
    private static Part_ InlayAt((int X, int Y, int W, int H) box, Func<int, int, bool> inside, int x, int y)
    {
        if (!inside(x, y))
        {
            return Part_.None;
        }
        bool Within(int d) => inside(x - d, y) && inside(x + d, y) && inside(x, y - d) && inside(x, y + d) && inside(x - d, y - d) && inside(x + d, y - d) && inside(x - d, y + d) && inside(x + d, y + d);
        if (!Within(1))
        {
            return Part_.Joint;
        }
        if (Within(3) && !Within(4))
        {
            return Part_.Line;
        }
        // stars at even distances over what is seen of the panel
        if (box.W < 24 || box.H < 24 || box.W <= 32 && box.H <= 32)
        {
            return Part_.Face;
        }
        int nx = Math.Max(1, box.W / 32), ny = Math.Max(1, box.H / 32), px = x - box.X, py = y - box.Y;
        int cx = box.X + (2 * (px * nx / box.W) + 1) * box.W / (2 * nx), cy = box.Y + (2 * (py * ny / box.H) + 1) * box.H / (2 * ny);
        if (!inside(cx - 11, cy - 11) || !inside(cx + 10, cy - 11) || !inside(cx - 11, cy + 10) || !inside(cx + 10, cy + 10))
        {
            return Part_.Face;
        }
        int sx = x - cx + 12, sy = y - cy + 12;
        return (uint)sx >= 24 || (uint)sy >= 24 ? Part_.Face : s_small[sy * 24 + sx] switch { 1 => Part_.Light, 2 => Part_.Shade, 3 => Part_.Outline, _ => Part_.Face };
    }

    static partial void Swapped(Storey s, byte[] map, uint[] px, int x, int y)
    {
        var panel = s.PanelAt(s.TilesOf(x, y).First());
        bool Seen(int i, int j)
        {
            int tx = i >> 3, ty = j >> 3;
            if (i < 0 || j < 0 || !panel.Tiles.Contains(ty * Storey.N + tx))
            {
                return false;
            }
            for (int k = 0; k < 9; k++)
            {
                int nx = tx + k % 3 - 1, ny = ty + k / 3 - 1;
                if ((uint)nx >= Storey.N || (uint)ny >= Storey.N || map[ny * Storey.N + nx] is Storey.Air or Storey.Pit)
                {
                    return false;
                }
            }
            return true;
        }
        // what is seen of it, without a corner that reaches a little further
        Span<int> across = stackalloc int[64], along = stackalloc int[64];
        foreach (int tile in panel.Tiles)
        {
            if (Seen(tile % 64 * 8, tile / 64 * 8))
            {
                across[tile / 64]++;
                along[tile % 64]++;
            }
        }
        int wide = 0, tall = 0, left = 64, up = 64, right = -1, down = -1;
        for (int k = 0; k < 64; k++)
        {
            (wide, tall) = (Math.Max(wide, across[k]), Math.Max(tall, along[k]));
        }
        for (int k = 0; k < 64; k++)
        {
            (left, right) = along[k] > 0 && along[k] * 2 >= tall ? (Math.Min(left, k), k) : (left, right);
            (up, down) = across[k] > 0 && across[k] * 2 >= wide ? (Math.Min(up, k), k) : (up, down);
        }
        var box = (left * 8, up * 8, (right + 1 - left) * 8, (down + 1 - up) * 8);
        for (int j = y; j < y + s.Grain; j++)
        {
            for (int i = x; i < x + s.Grain; i++)
            {
                if (!panel.Tiles.Contains((j >> 3) * Storey.N + (i >> 3)))
                {
                    continue;   // (a smaller square at the end of a row)
                }
                ref uint c = ref px[j * 512 + i];
                if (c >> 24 == 0)
                {
                    continue;
                }
                c = InlayAt(box, Seen, i, j) switch
                {
                    Part_.None => c,
                    Part_.Joint => Darker(c, 120),
                    Part_.Line => LandView.Mix(c, s_line, 176) | 0xff000000,
                    Part_.Light => s_gold,
                    Part_.Shade => s_bronze,
                    Part_.Outline => s_deep,
                    _ => LandView.Mix(c, s_blue, 104) | 0xff000000,
                };
            }
        }
    }

    /// The outline of a panel that is not there now: its border and its stars, for the view to put pale over the sky.
    public static uint[] Outline(Storey.Panel panel)
    {
        var px = new uint[panel.W * panel.H];
        bool In(int i, int j) => i >= 0 && j >= 0 && panel.Tiles.Contains((j >> 3) * Storey.N + (i >> 3));
        for (int k = 0; k < px.Length; k++)
        {
            int x = panel.X + k % panel.W, y = panel.Y + k / panel.W;
            px[k] = InlayAt((panel.X, panel.Y, panel.W, panel.H), In, x, y) switch
            {
                Part_.Line => s_line,
                Part_.Light or Part_.Shade => s_gold,
                _ => 0,
            };
        }
        return px;
    }

    /// Only a panel's stars, in white: they twinkle before the floor goes by itself.
    public static uint[] Twinkle(Storey.Panel panel)
    {
        var px = new uint[panel.W * panel.H];
        bool In(int i, int j) => i >= 0 && j >= 0 && panel.Tiles.Contains((j >> 3) * Storey.N + (i >> 3));
        for (int k = 0; k < px.Length; k++)
        {
            px[k] = InlayAt((panel.X, panel.Y, panel.W, panel.H), In, panel.X + k % panel.W, panel.Y + k / panel.W) is Part_.Light or Part_.Shade or Part_.Line ? 0xffffffff : 0;
        }
        return px;
    }

    // ---- the great star

    /// The floor's stars in the picture of a storey: a round plate of dark blue with a gold rim, the star in it.
    public static void Stars(Storey s, uint[] px, HashSet<int> only = null)
    {
        foreach (var (sx, sy) in s.Stars)
        {
            for (int k = 0; k < 32 * 32; k++)
            {
                int x = k % 32, y = k / 32, i = (sy * 8 - 8 + y) * 512 + sx * 8 - 8 + x;
                float far = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                if (far > 15.8f || only != null && !only.Contains((sy * 8 - 8 + y >> 3) * Storey.N + (sx * 8 - 8 + x >> 3)) || px[i] >> 24 == 0)
                {
                    continue;
                }
                px[i] = far > 14.8f ? Darker(px[i], 110) : far > 13.2f ? x + y < 30 ? s_gold : s_bronze : far > 12.2f ? s_deep
                    : s_plate[k] switch { 1 => s_gold, 2 => s_bronze, 3 => Ink(0x101c40), _ => LandView.Mix(s_deep, s_blue, (int)(150 - far * 9)) | 0xff000000 };
            }
        }
    }

    private static readonly byte[] s_plate = Stamp(32, 11.5f);

    /// The star alone, lit up: white with a warm rim. Put over the plate, more or less of it.
    public static readonly uint[] StarLit = [.. s_plate.Select(p => p switch { 1 => 0xffffffff, 2 => Ink(0xfff0a8), _ => 0u })];

    /// A round soft light, in rings of a few pixels.
    public static uint[] Disc(int size, uint color)
    {
        var px = new uint[size * size];
        float c = (size - 1) / 2f;
        for (int k = 0; k < px.Length; k++)
        {
            float far = MathF.Sqrt((k % size - c) * (k % size - c) + (k / size - c) * (k / size - c));
            px[k] = far < size / 2f ? color : 0;
        }
        return px;
    }

    public static readonly uint[] Shine48 = Disc(48, Ink(0xffe890)), Shine36 = Disc(36, Ink(0xffe890)), Shade28 = Disc(28, Ink(0x101830));

    // ---- small lights

    private static Pic Of(uint core, params string[] rows)
    {
        int w = rows[0].Length;
        var px = new uint[w * rows.Length];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = rows[i / w][i % w] switch { 'w' => 0xffffffff, 'c' => core, 'd' => Darker(core, 170), '#' => Ink(0x201810), _ => 0 };
        }
        return new Pic(w, rows.Length, px);
    }

    /// Glints that rise from the star.
    public static readonly Pic[] Glints =
    [
        Of(s_gold, " c ", "cwc", " c "),
        Of(s_gold, "  c  ", "  w  ", "cwwwc", "  w  ", "  c  "),
        Of(s_gold, "c"),
    ];

    /// The light to fetch on the riddle's isles, two pictures that take turns.
    public static readonly Pic[] Lights =
    [
        Of(Ink(0xffd840), "     c     ", "     w     ", "    dwd    ", "   ccwcc   ", "  dcwwwcd  ", "cwwwwwwwwwc", "  dcwwwcd  ", "   ccwcc   ", "    dwd    ", "     w     ", "     c     "),
        Of(Ink(0xffc030), "           ", "     c     ", "    dwd    ", "  d cwc d  ", "   cwwwc   ", " cwwwwwwwc ", "   cwwwc   ", "  d cwc d  ", "    dwd    ", "     c     ", "           "),
    ];

    /// A soft round shadow under such a light.
    public static readonly uint[] LightPool = Disc(26, Ink(0xffe070));
}
