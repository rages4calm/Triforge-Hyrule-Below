namespace HyruleBelow;

internal static partial class TrickArt
{
    // (0xAABBGGRR)
    private const uint IceBody = 0xfffce8c4, IceDeep = 0xfff0c890, IceLight = 0xffffffff, IceShade = 0xffb88850;

    private static uint Blend(uint a, uint b, int part)   // part of 256 of b
    {
        uint One(int shift) => (uint)(((int)(a >> shift & 255) * (256 - part) + (int)(b >> shift & 255) * part) >> 8) << shift;
        return a & 0xff000000 | One(0) | One(8) | One(16);
    }

    /// A glint on the ice, 7 x 7: small, large.
    public static readonly uint[][] Glint = [Star(1), Star(3)];

    private static uint[] Star(int arm)
    {
        var px = new uint[49];
        for (int k = -arm; k <= arm; k++)
        {
            px[24 + k] = px[24 + k * 7] = Math.Abs(k) == 3 ? 0xffffecc8 : IceLight;
        }
        return px;
    }

    /// The ice of a storey in its picture (512 wide): a pale sheen over the block's own floor, with one round outline for a
    /// whole sheet, however the tiles under it lie.
    public static void Ice(Storey s, uint[] px)
    {
        const int size = 512, reach = 13;
        var ice = new bool[Storey.N * Storey.N];
        bool any = false;
        for (int t = 0; t < ice.Length; t++)
        {
            if (s.Kind[t] != Storey.Frozen)
            {
                continue;
            }
            any = ice[t] = true;
        }
        if (!any)
        {
            return;
        }
        // how much of the floor around a pixel is ice (sums over rectangles): half of it is the outline. Where there is no
        // floor nothing counts, so a sheet lies flush at a wall and at an edge.
        int[] sum = new int[(size + 1) * (size + 1)], all = new int[(size + 1) * (size + 1)];
        for (int y = 0; y < size; y++)
        {
            int row = 0, rowAll = 0;
            for (int x = 0; x < size; x++)
            {
                int t = (y >> 3) * Storey.N + (x >> 3);
                row += ice[t] ? 1 : 0;
                rowAll += s.M[t] == Storey.Floor ? 1 : 0;
                int i = (y + 1) * (size + 1) + x + 1;
                sum[i] = sum[i - size - 1] + row;
                all[i] = all[i - size - 1] + rowAll;
            }
        }
        float Much(int x, int y)
        {
            int x0 = Math.Max(0, x - reach), x1 = Math.Min(size, x + reach + 1), y0 = Math.Max(0, y - reach), y1 = Math.Min(size, y + reach + 1);
            int Box(int[] of) => of[y1 * (size + 1) + x1] - of[y0 * (size + 1) + x1] - of[y1 * (size + 1) + x0] + of[y0 * (size + 1) + x0];
            int floor = Box(all);
            if (floor == 0)
            {
                return 0;
            }
            // (its outline is not drawn with a ruler)
            float wave = MathF.Sin(x * .11f + MathF.Sin(y * .07f) * 2) + MathF.Sin(y * .13f + MathF.Sin(x * .05f) * 2);
            return Box(sum) / (float)floor + wave * .03f;
        }
        for (int t = 0; t < ice.Length; t++)
        {
            if (!ice[t])
            {
                continue;
            }
            for (int k = 0; k < 64; k++)
            {
                int x = t % Storey.N * 8 + k % 8, y = t / Storey.N * 8 + k / 8, i = y * size + x;
                if (px[i] >> 24 == 0)
                {
                    continue;
                }
                float much = Much(x, y);
                if (much < .5f)
                {
                    continue;
                }
                bool rim = Much(x - 1, y) < .5f || Much(x + 1, y) < .5f || Much(x, y - 1) < .5f || Much(x, y + 1) < .5f;
                bool lit = Much(x - 3, y - 3) < much;       // the side the light comes from
                if (rim)
                {
                    px[i] = Blend(px[i], lit ? IceLight : IceShade, lit ? 210 : 190);
                    continue;
                }
                uint c = Blend(px[i], much > .97f ? IceBody : Blend(IceBody, IceDeep, 90), 128);
                bool inner = !(much > .62f);
                if (inner)
                {
                    c = Blend(c, lit ? IceLight : IceDeep, lit ? 96 : 110);
                }
                // long soft gleams, all in one direction
                int slope = x + y * 2 + (Grain(y >> 4, x >> 6) & 3), stripe = (slope % 176 + 176) % 176;
                int gleam = stripe < 14 ? 70 : stripe is >= 22 and < 27 ? 54 : 0;
                if (gleam > 0 && Grain((x - y) >> 5, slope / 176) % 5 < 3)
                {
                    c = Blend(c, IceLight, gleam);
                }
                px[i] = c;
            }
        }
        foreach (int t in Enumerable.Range(0, ice.Length).Where(t => ice[t] && Grain(t, 71) % 29 == 0))
        {
            Scratch(px, ice, t % Storey.N * 8 + 4, t / Storey.N * 8 + 4, Grain(t, 5));
        }
    }

    // a fine white line with a branch: skates, or frost
    private static void Scratch(uint[] px, bool[] ice, float x, float y, int seed)
    {
        float way = (seed & 63) / 64f * MathF.Tau;
        for (int step = 0; step < 8 + seed % 13; step++)
        {
            int i = (int)x, j = (int)y;
            if (i < 0 || j < 0 || i > 511 || j > 511 || !ice[(j >> 3) * Storey.N + (i >> 3)])
            {
                return;
            }
            px[j * 512 + i] = Blend(px[j * 512 + i], IceLight, 120);
            way += (Grain(seed, step >> 2) % 100 - 50) / 260f;
            x += MathF.Cos(way);
            y += MathF.Sin(way);
        }
    }
}
