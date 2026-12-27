namespace HyruleBelow;

/// How the squares of a trick look: drawn over the block's own floor, so they fit every look. Pure, on any thread.
internal static partial class TrickArt
{
    // (0xAABBGGRR)
    private static uint Darker(uint c, int part) => c & 0xff000000 | Part(c, 0, part) | Part(c, 8, part) | Part(c, 16, part);

    private static uint Part(uint c, int shift, int part) => ((c >> shift & 255) * (uint)part >> 8) << shift;

    private static uint Lighter(uint c, int part)
    {
        uint Up(int shift) => (c >> shift & 255) + ((255 - (c >> shift & 255)) * (uint)part >> 8) << shift;
        return c & 0xff000000 | Up(0) | Up(8) | Up(16);
    }

    private static int Grain(int x, int y)
    {
        uint h = unchecked((uint)(x * 374761393 + y * 668265263));
        h = unchecked((h ^ h >> 13) * 1274126177);
        return (int)(h ^ h >> 16) & 0x7fffffff;
    }

    /// A square of a trick in the picture of a storey (512 wide), if it is there: x, y its left upper corner in pixels.
    public static void Dress(Storey s, byte[] map, uint[] px, int x, int y)
    {
        int first = s.TilesOf(x, y).FirstOrDefault(-1);
        if (first < 0 || map[first] != Storey.Floor || s.Ledges.Contains(first) && s.Rim.Contains(first))
        {
            return;
        }
        switch (s.Kind[first])
        {
            case 1 or 2: Swapped(s, px, x, y, s.Kind[first]); break;
            case 3: Brittle(s, map, px, x, y, 0); break;
            case 4: Joint(s, map, px, x, y); break;
        }
    }

    static partial void Swapped(Storey s, uint[] px, int x, int y, byte set);

    /// The picture on the sign for this trick's riddle: ten lines of ten letters, the inks of GoalsArt. null: the crumbling field's.
    public static string[] IconOf(Trick trick) => trick switch { Trick.Star => s_starIcon, Trick.Cloud => s_cloudIcon, Trick.Edge => s_windIcon, _ => null };

    // ---- brittle stones (block 2)

    /// A stone that will not hold: a slab of its own in the floor's colour, one edge in the light and one in the shade,
    /// an open joint round it and a thin crack. more 1, 2: he has stepped on it. Its scalloped rim over a hole stays.
    public static void Brittle(Storey s, byte[] map, uint[] px, int x, int y, int more)
    {
        int size = s.Grain, seed = Grain(x + 7 * more, y + 3);
        bool Slab(int i, int j)
        {
            int tx = i >> 3, ty = j >> 3;
            if (s.At(tx, ty) != Storey.Floor || s.Kind[ty * Storey.N + tx] is not (3 or 4))
            {
                return false;
            }
            for (int k = 0; k < 9; k++)
            {
                int nx = tx + k % 3 - 1, ny = ty + k / 3 - 1;
                if (nx is < 0 or >= Storey.N || ny is < 0 or >= Storey.N || map[ny * Storey.N + nx] is Storey.Air or Storey.Pit)
                {
                    return false;
                }
            }
            return true;
        }
        bool Mine(int i, int j) => i >= x && j >= y && i < x + size && j < y + size && Slab(i, j);
        if (more == 0)
        {
            // the floor's own colour here
            long red = 0, green = 0, blue = 0, count = 0;
            for (int k = 0; k < size * size; k++)
            {
                int i = x + k % size, j = y + k / size;
                if (Mine(i, j))
                {
                    uint c = px[j * 512 + i];
                    red += c & 255;
                    green += c >> 8 & 255;
                    blue += c >> 16 & 255;
                    count++;
                }
            }
            if (count == 0)
            {
                return;
            }
            uint own = 0xff000000 | (uint)(blue / count) << 16 | (uint)(green / count) << 8 | (uint)(red / count);
            uint face = Lighter(own, 18 + seed % 12), light = Lighter(own, 74), shade = Darker(own, 186), joint = Darker(own, 92);
            for (int j = y; j < y + size; j++)
            {
                for (int i = x; i < x + size; i++)
                {
                    if (!Mine(i, j))
                    {
                        continue;
                    }
                    bool west = !Mine(i - 1, j), north = !Mine(i, j - 1), east = !Mine(i + 1, j), south = !Mine(i, j + 1);
                    // (between two slabs one joint is enough: the right one's and the lower one's edge has none)
                    int a = west ? Slab(i - 1, j) ? 1 : 0 : !Mine(i - 2, j) && !Slab(i - 2, j) ? 1 : 2;
                    int b = north ? Slab(i, j - 1) ? 1 : 0 : !Mine(i, j - 2) && !Slab(i, j - 2) ? 1 : 2;
                    int c = east ? 0 : !Mine(i + 2, j) ? 1 : 2, d = south ? 0 : !Mine(i, j + 2) ? 1 : 2;
                    bool corner = (a == 1 || c == 1) && (b == 1 || d == 1);
                    px[j * 512 + i] = a == 0 || b == 0 || c == 0 || d == 0 || corner && Grain(i, j) % 3 != 0 ? joint
                        : a == 1 || b == 1 ? light : c == 1 || d == 1 ? shade
                        : Grain(i, j) % 23 == 0 ? Darker(face, 226) : face;
                }
            }
        }
        int cracks = size >= 32 ? 2 + more * 2 : 1 + more;
        for (int k = 0; k < cracks; k++)
        {
            Crack(px, Mine, x + size / 2 + (seed >> k * 3 & 7) - 3, y + size / 2 + (seed >> k * 3 + 5 & 7) - 3, seed + k * 977, size, more);
        }
    }

    // a crooked dark line from a place to the edge, light on its lower side
    private static void Crack(uint[] px, Func<int, int, bool> mine, float x, float y, int seed, int size, int more)
    {
        float way = (seed & 63) / 64f * MathF.Tau;
        for (int step = 0; step < size; step++)
        {
            int i = (int)x, j = (int)y;
            if (!mine(i, j))
            {
                return;
            }
            px[j * 512 + i] = Darker(px[j * 512 + i], more > 0 ? 70 : 128);
            if (mine(i, j + 1) && step % 3 != 2)
            {
                px[(j + 1) * 512 + i] = Lighter(px[(j + 1) * 512 + i], 46);
            }
            way += (Grain(seed + step / 3, step / 3 * 7) % 100 - 50) / 110f;
            x += MathF.Cos(way);
            y += MathF.Sin(way);
        }
    }

    private static Triforge.Api.ModImage s_shine;

    /// A pale frame round a big stone: here next.
    public static Triforge.Api.ModImage Shine
    {
        get
        {
            if (s_shine == null)
            {
                var px = new uint[32 * 32];
                for (int i = 0; i < px.Length; i++)
                {
                    int x = i % 32, y = i / 32, edge = Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y));
                    px[i] = edge == 2 ? 0xffe8fcff : edge is 1 or 3 && (x + y) % 2 == 0 ? 0xffb8f0ff : 0;
                }
                s_shine = new Triforge.Api.ModImage(32, 32, px);
            }
            return s_shine;
        }
    }
}
