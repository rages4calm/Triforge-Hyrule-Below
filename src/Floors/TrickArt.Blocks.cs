namespace HyruleBelow;

// The coloured blocks (block 9) in the picture of a storey, and the orb. The colours are mixed with the floor's own, so that
// they sit in it: a row lies in a stone frame, and what rises shows its front and throws a shadow.
internal static partial class TrickArt
{
    private const int Tall = 7;   // how high a block stands, in pixels

    private static readonly uint s_orange = Ink(0xf08028), s_azure = Ink(0x3c74e0);

    /// The colour that is up in this state, bright.
    public static uint BlockLight(int state) => state == 0 ? Ink(0xffb050) : Ink(0x78b8ff);

    /// All rows and orbs as he finds them.
    public static void BlocksAtFirst(Storey s, uint[] px)
    {
        foreach (var field in s.Fields)
        {
            field.Under = Take(px, field.Box);
        }
        foreach (var field in s.Fields)
        {
            Blocks(s, px, field, field.IsUp(0) ? 1 : 0);
        }
        for (int k = 0; k < s.Orbs.Count; k++)
        {
            Foot(s, px, s.Orbs[k]);
            PaintOrb(px, s.Orbs[k], 0);
        }
    }

    // the floor of a row and one tile round it
    private static uint[] Take(uint[] px, (int X, int Y, int W, int H) box)
    {
        int w = box.W * 8 + 16, h = box.H * 8 + 16;
        var under = new uint[w * h];
        for (int j = 0; j < h; j++)
        {
            Array.Copy(px, (box.Y * 8 - 8 + j) * 512 + box.X * 8 - 8, under, j * w, w);
        }
        return under;
    }

    /// One row as it is while it goes up or down: up 0 in the floor, 1 all the way up.
    public static void Blocks(Storey s, uint[] px, Storey.Field field, float up)
    {
        int x0 = field.Box.X * 8, y0 = field.Box.Y * 8, w = field.Box.W * 8, h = field.Box.H * 8, wide = w + 16;
        uint own = Mean(field.Under, wide, w, h);
        // (a dark floor has darker blocks, but one can always tell the two colours)
        int bright = (int)(own & 255) + (int)(own >> 8 & 255) + (int)(own >> 16 & 255), light = Math.Clamp(150 + bright / 4, 176, 256);
        uint pure = Darker(LandView.Mix(field.Kind == 5 ? s_orange : s_azure, own, 40) | 0xff000000, light);
        uint low = LandView.Mix(Darker(pure, 150), Darker(own, 170), 60) | 0xff000000;
        int sheen = (int)(320 * up * (1 - up));
        uint face = Lighter(LandView.Mix(low, pure, (int)(256 * up)) | 0xff000000, sheen);
        uint edge = Darker(own, 96), lip = Lighter(own, 60);
        int rise = (int)MathF.Round(Tall * up), iw = w - 4, ih = h - 4;
        int across = Math.Max(1, (iw + 8) / 16), along = Math.Max(1, (ih + 8) / 16);
        bool Mine(int i, int j) => (uint)i < 512 && (uint)j < 512 && s.Loose.Contains((j >> 3) * Storey.N + (i >> 3)) && px[j * 512 + i] >> 24 != 0;

        for (int j = -8; j < h + 8; j++)
        {
            for (int i = -8; i < w + 8; i++)
            {
                if (!Mine(x0 + i, y0 + j))
                {
                    continue;
                }
                uint floor = field.Under[(j + 8) * wide + i + 8], c;
                int u = i - 2, v = j - 2 + rise;
                bool inside = i >= 0 && j >= 0 && i < w && j < h;
                if (u >= 0 && u < iw && v >= 0 && v < ih)
                {
                    c = Top(u, v);
                    if (v < 2 && up < .5f || u < 1 && up < .5f)
                    {
                        c = Darker(c, 150);   // (sunk a little into its frame)
                    }
                }
                else if (u >= 0 && u < iw && v >= ih && v < ih + rise)
                {
                    int cut = u - (u * across / iw * iw + across - 1) / across;
                    c = Darker(face, v == ih ? 196 : cut == 0 || v == ih + rise - 1 ? 84 : 132);
                }
                else if (inside)
                {
                    c = i == 0 || j == 0 || i == w - 1 || j == h - 1 ? edge : lip;
                }
                else if (up > .3f && j >= h && j < h + 3 && i >= 1 && i < w + 2 || up > .3f && i >= w && i < w + 2 && j >= 3 && j < h)
                {
                    c = Darker(floor, j >= h + 2 ? 210 : 164);
                }
                else
                {
                    c = floor;
                }
                px[(y0 + j) * 512 + x0 + i] = c;
            }
        }

        // the blocks of the row: a bevel, and in each a mark, so that the colour is not all there is to tell them apart
        uint Top(int u, int v)
        {
            int a = u * across / iw, b = v * along / ih, left = (a * iw + across - 1) / across, top = (b * ih + along - 1) / along;
            int cw = ((a + 1) * iw + across - 1) / across - left, ch = ((b + 1) * ih + along - 1) / along - top;
            int p = u - left, q = v - top, east = cw - 1 - p, south = ch - 1 - q;
            if (east == 0 || south == 0)
            {
                return Darker(face, 112);
            }
            if (p == 0 || q == 0)
            {
                return Lighter(face, 40 + (int)(70 * up));
            }
            float mx = Math.Abs(p - (cw - 2) / 2f), my = Math.Abs(q - (ch - 2) / 2f);
            float far = field.Kind == 5 ? mx + my : Math.Max(mx, my) * 1.25f;   // (a diamond, a square)
            return far <= 2.6f ? Lighter(face, 60 + (int)(50 * up)) : far <= 4.2f ? Darker(face, 176) : Grain(x0 + u, y0 + v) % 29 == 0 ? Darker(face, 232) : face;
        }
    }

    private static uint Mean(uint[] px, int wide, int w, int h)
    {
        long red = 0, green = 0, blue = 0, count = 0;
        for (int j = 8; j < h + 8; j++)
        {
            for (int i = 8; i < w + 8; i++)
            {
                uint c = px[j * wide + i];
                red += c & 255;
                green += c >> 8 & 255;
                blue += c >> 16 & 255;
                count++;
            }
        }
        return 0xff000000 | (uint)(blue / count) << 16 | (uint)(green / count) << 8 | (uint)(red / count);
    }

    // ---- the orb

    public const int OrbWide = 16, OrbHigh = 24;

    /// The place of an orb's picture (room pixels), for its left upper tile.
    public static (int X, int Y) OrbAt((int X, int Y) orb) => (orb.X * 8, orb.Y * 8 - 9);

    private static readonly Pic[] s_orbs = [Orb(0, false), Orb(1, false), Orb(0, true), Orb(1, true)];

    /// lit: it has just been struck.
    public static Pic OrbOf(int state, bool lit) => s_orbs[state + (lit ? 2 : 0)];

    // a glass ball on a small stone foot; it has the colour of the blocks that are up
    private static Pic Orb(int state, bool lit)
    {
        var px = new uint[OrbWide * OrbHigh];
        uint core = state == 0 ? Ink(0xf88020) : Ink(0x3878f0), light = BlockLight(state), dark = state == 0 ? Ink(0x702008) : Ink(0x101c68);
        uint line = Ink(0x201c24), stone = Ink(0x9c948c), pale = Ink(0xd4ccbc), shade = Ink(0x5c5450);
        // the foot: a cup, a neck, a plate
        int[] half = [6, 6, 5, 3, 3, 4, 6, 7, 7];
        for (int k = 0; k < half.Length; k++)
        {
            int y = OrbHigh - half.Length + k;
            for (int x = 8 - half[k]; x < 8 + half[k]; x++)
            {
                bool rim = x == 8 - half[k] || x == 7 + half[k] || k == half.Length - 1;
                px[y * OrbWide + x] = rim ? line : x < 6 ? k is 0 or 6 ? pale : stone : x > 9 ? shade : k is 0 or 6 ? pale : stone;
            }
        }
        for (int y = 0; y < 17; y++)
        {
            for (int x = 0; x < OrbWide; x++)
            {
                float dx = x - 7.5f, dy = y - 8f, far = MathF.Sqrt(dx * dx + dy * dy);
                if (far > 7.7f)
                {
                    continue;
                }
                float gleam = MathF.Sqrt((dx + 2.4f) * (dx + 2.4f) + (dy + 2.8f) * (dy + 2.8f)), glow = MathF.Sqrt((dx - 2) * (dx - 2) + (dy - 3) * (dy - 3));
                uint c = far > 6.8f ? line : gleam < 1.5f ? 0xffffffff : gleam < 2.6f ? Lighter(light, 120)
                    : glow < 2.6f ? light : LandView.Mix(core, dark, (int)Math.Clamp((far - 2.5f) * 42, 0, 170)) | 0xff000000;
                px[y * OrbWide + x] = lit && far <= 6.8f ? LandView.Mix(c, 0xffffffff, 170) | 0xff000000 : c;
            }
        }
        return new Pic(OrbWide, OrbHigh, px);
    }

    // its shadow on the floor
    private static void Foot(Storey s, uint[] px, (int X, int Y) orb)
    {
        for (int j = -2; j < 14; j++)
        {
            for (int i = -14; i < 14; i++)
            {
                int x = orb.X * 8 + 9 + i, y = orb.Y * 8 + 8 + j;
                float far = i * i / 121f + (j - 4) * (j - 4) / 30f;
                if (far < 1 && s.Loose.Contains((y >> 3) * Storey.N + (x >> 3)) && px[y * 512 + x] >> 24 != 0)
                {
                    px[y * 512 + x] = Darker(px[y * 512 + x], far < .6f ? 150 : 200);
                }
            }
        }
    }

    /// An orb in the picture of the storey: that is how it is seen from the floors above and on the stairs.
    public static void PaintOrb(uint[] px, (int X, int Y) orb, int state)
    {
        var pic = OrbOf(state, false);
        var (x, y) = OrbAt(orb);
        for (int k = 0; k < pic.Px.Length; k++)
        {
            int i = (y + k / pic.W) * 512 + x + k % pic.W;
            if (pic.Px[k] != 0 && px[i] >> 24 != 0)
            {
                px[i] = pic.Px[k];
            }
        }
    }

    /// Its light on the floor, and the sparks of a strike.
    public static readonly uint[][] OrbShine = [Disc(44, BlockLight(0)), Disc(44, BlockLight(1))], OrbShineMid = [Disc(35, BlockLight(0)), Disc(35, BlockLight(1))], OrbShineNear = [Disc(26, BlockLight(0)), Disc(26, BlockLight(1))];
    public static readonly Pic[] OrbSparks = [Of(BlockLight(0), " c ", "cwc", " c "), Of(BlockLight(1), " c ", "cwc", " c ")];
}
