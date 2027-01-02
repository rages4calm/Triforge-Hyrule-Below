namespace HyruleBelow;

// Grass indoors: a bed in the floor. Its edge is worn, as if people walk along it, and here and there something grows.
internal static partial class StoreyDraw
{
    private const uint Deep = 0xff2f6e33, Blade = 0xff6cbc62, Petal = 0xfff0f0f8, Heart = 0xff50c8f0;   // (0xAABBGGRR)

    // the same pixel is always the same: no dice, no clock
    private static uint Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return h ^ h >> 16;
    }

    private static uint Bed(bool[] lawn, int i, uint floor)
    {
        int x = i & 511, y = i >> 9;
        bool Grows(int px, int py) => (uint)px < 512 && (uint)py < 512 && lawn[(py >> 3) * 64 + (px >> 3)];
        // how far the bed's edge is (4: far enough); corners are round
        int far = 4;
        for (int k = 1; k <= 3 && far == 4; k++)
        {
            if (!Grows(x - k, y) || !Grows(x + k, y) || !Grows(x, y - k) || !Grows(x, y + k) || k < 3 && (!Grows(x - k, y - k) || !Grows(x + k, y - k) || !Grows(x - k, y + k) || !Grows(x + k, y + k)))
            {
                far = k;
            }
        }
        int worn = (int)(Hash(x / 3, y / 3) % 3);
        bool south = !Grows(x, y + 4);
        if (far <= worn && far < 3)
        {
            return far == worn && south ? Dim(floor) : floor;
        }
        if (far - worn == 1 || far == 1)
        {
            return Deep;
        }
        // tufts, and a flower now and then, each in a cell of 16
        int cx = x >> 4, cy = y >> 4;
        uint what = Hash(cx + 71, cy + 13);
        int dx = (x & 15) - 4 - (int)(what >> 8 & 7), dy = (y & 15) - 5 - (int)(what >> 12 & 5);
        if (what % 5 < 3)
        {
            // three blades
            if (dy is >= 0 and < 4 && (dx == 0 && dy < 4 || dx == -2 && dy is 1 or 2 || dx == 2 && dy is 1 or 2 || dx == -1 && dy == 3 || dx == 1 && dy == 3))
            {
                return dy == 3 ? Deep : Blade;
            }
        }
        else if (what % 5 == 3 && Math.Abs(dx) + Math.Abs(dy - 1) <= 1)
        {
            return dx == 0 && dy == 1 ? Heart : Petal;
        }
        return Grass;
    }

    private static uint Dim(uint c) => c & 0xff000000 | (c >> 1 & 0x7f7f7f) + (c >> 2 & 0x3f3f3f);
}
