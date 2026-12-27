using Triforge.Api;

namespace HyruleBelow;

/// A boss's own picture, bigger: put together from the game's pieces and grown so that its lines stay as fine and round as
/// the game's own (every pixel is asked for its neighbours, nothing is stretched to coarse squares). Any size, so that he
/// can be pressed flat and drawn long. Made at run time from the player's own game.
internal sealed class BossBig(BossArt art)
{
    private const uint Shade = 0xff181018;

    private readonly Dictionary<int, (uint[] Px, int W, int H)> _grown = new();
    private readonly Dictionary<(int, int, int), ModImage> _known = new();
    private static readonly Dictionary<(int, int, uint), uint[]> s_spots = new();

    /// These pieces on a sheet of w x h, the last one in front, at the size toW x toH. key: one number for each different
    /// picture (the pieces are asked for only once).
    public ModImage Of(int key, int w, int h, Func<(int X, int Y, int Word)[]> pieces, int toW, int toH)
    {
        toW = Math.Max(2, toW & ~1);
        toH = Math.Max(2, toH & ~1);
        if (_known.TryGetValue((key, toW, toH), out var known))
        {
            return known;
        }
        if (!_grown.TryGetValue(key, out var from))
        {
            var px = new uint[w * h];
            foreach (var (x, y, word) in pieces())
            {
                var piece = art.Piece(word).GetPixels();
                for (int k = 0; k < 256; k++)
                {
                    int i = (y + k / 16) * w + x + k % 16;
                    if (piece[k] >> 24 != 0 && x + k % 16 < w && y + k / 16 < h)
                    {
                        px[i] = piece[k];
                    }
                }
            }
            from = _grown[key] = (Twice(Twice(px, w, h), w * 2, h * 2), w * 4, h * 4);
        }
        var to = new uint[toW * toH];
        for (int y = 0; y < toH; y++)
        {
            for (int x = 0; x < toW; x++)
            {
                to[y * toW + x] = from.Px[(y * 2 + 1) * from.H / (toH * 2) * from.W + (x * 2 + 1) * from.W / (toW * 2)];
            }
        }
        return _known[(key, toW, toH)] = new ModImage(toW, toH, to);
    }

    // twice as big: a corner takes its neighbours' colour where both of them are the same
    private static uint[] Twice(uint[] px, int w, int h)
    {
        var to = new uint[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                uint own = px[y * w + x];
                uint up = y > 0 ? px[(y - 1) * w + x] : 0, down = y < h - 1 ? px[(y + 1) * w + x] : 0;
                uint left = x > 0 ? px[y * w + x - 1] : 0, right = x < w - 1 ? px[y * w + x + 1] : 0;
                bool edge = up != down && left != right;
                int i = y * 2 * w * 2 + x * 2;
                to[i] = edge && left == up ? left : own;
                to[i + 1] = edge && up == right ? right : own;
                to[i + w * 2] = edge && left == down ? left : own;
                to[i + w * 2 + 1] = edge && down == right ? right : own;
            }
        }
        return to;
    }

    /// A round spot on the floor, its middle at this place, and only where there is floor: a shadow, something wet.
    public static void Spot(Floor floor, float x, float y, int width, int height, int seen, uint color = Shade)
    {
        width = Math.Max(4, width & ~1);
        height = Math.Max(2, height & ~1);
        if (!s_spots.TryGetValue((width, height, color), out var px))
        {
            px = new uint[width * height];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = (k % width + .5f) / width * 2 - 1, dy = (k / width + .5f) / height * 2 - 1;
                px[k] = dx * dx + dy * dy <= 1 ? color : 0;
            }
            s_spots[(width, height, color)] = px;
        }
        Lay(floor, px, width, height, (int)MathF.Round(x) - width / 2, (int)MathF.Round(y) - height / 2, seen, color != Shade);
    }

    /// A picture flat on the floor (left upper corner): what reaches over the edge or a hole is cut off;
    /// inside: it stops before the rim (ice and water lie on the stone, a shadow falls on the rim too).
    public static void Lay(Floor floor, uint[] px, int width, int height, int left, int top, int seen, bool inside = false)
    {
        var map = floor.Storey.M;
        bool Stone(int x, int y) => (uint)x < 512 && (uint)y < 512 && map[(y >> 3) * 64 + (x >> 3)] == Storey.Floor;
        bool Open(int x, int y) => (uint)x < 512 && (uint)y < 512 && map[(y >> 3) * 64 + (x >> 3)] is Storey.Air or Storey.Pit;
        bool On(int x, int y) => Stone(x, y) && !(inside && (Open(x, y + 8) || Open(x - 6, y) || Open(x + 6, y)));
        bool whole = true;
        for (int y = top; whole && y < top + height + 7; y += 8)
        {
            for (int x = left; whole && x < left + width + 7; x += 8)
            {
                whole = On(Math.Min(x, left + width - 1), Math.Min(y, top + height - 1));
            }
        }
        if (!whole)
        {
            px = (uint[])px.Clone();
            for (int k = 0; k < px.Length; k++)
            {
                if (px[k] != 0 && !On(left + k % width, top + k / width))
                {
                    px[k] = 0;
                }
            }
        }
        Tower.Now.View.Things.Add(new(px, width, height, left, top, 0, 1, 0, 0) { Seen = seen });
    }
}
