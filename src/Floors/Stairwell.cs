namespace HyruleBelow;

/// What stands behind the stairs: a bay of the outer wall with a stone roof, a stairwell seen from above. The wall's own
/// outline goes round it in one piece, and its colours are the wall's own, taken from the storey's finished picture.
/// Only a picture: the plan, its tiles and where Link can walk know nothing of it. Pure, on any thread.
internal sealed class Stairwell
{
    private const int Deep = 38, Beside = 12, Corner = 13, Course = 6, Brick = 12, Line = 4;

    private readonly Storey _storey;
    private readonly List<(int Left, int Right)> _bays = new();   // pixels, Right is outside

    public Stairwell(Storey s)
    {
        _storey = s;
        var stairs = new List<int>();
        if (s.HasUp)
        {
            stairs.Add(s.Up.X);
        }
        if (s.HasDown && !stairs.Contains(s.Down.X))
        {
            stairs.Add(s.Down.X);
        }
        foreach (int x in stairs)
        {
            if (Fits(x))   // (so far everywhere, and no two stairs are nearer than 72 pixels)
            {
                _bays.Add((x * 8 - Beside, x * 8 + 32 + Beside));
            }
        }
        foreach (var (left, right) in _bays)
        {
            for (int x = left >> 3; x <= right - 1 >> 3; x++)
            {
                if (!stairs.Exists(at => x >= at && x < at + 4))
                {
                    Wall.Add(Storeys.Top * Storey.N + x);
                }
                for (int y = Storeys.Top * 8 - Deep >> 3; y < Storeys.Top; y++)
                {
                    Roof.Add(y * Storey.N + x);
                }
            }
        }
    }

    /// From where to where (pixels, the second one is outside).
    public IReadOnlyList<(int Left, int Right)> Bays => _bays;

    /// The tiles of the wall beside the stairs where its outer line gives way to the bay.
    public HashSet<int> Wall { get; } = new();

    /// The tiles outside of the wall that the bay covers, wholly or in part.
    public HashSet<int> Roof { get; } = new();

    // a straight wall that far on both sides, and nothing but air behind it
    private bool Fits(int stairs)
    {
        for (int x = stairs * 8 - Beside >> 3; x <= stairs * 8 + 31 + Beside >> 3; x++)
        {
            int tile = Storeys.Top * Storey.N + x;
            if (_storey.At(x, Storeys.Top) != Storey.Wall || _storey.Slant.ContainsKey(tile) || _storey.Ends.ContainsKey(tile))
            {
                return false;
            }
            for (int y = 0; y < Storeys.Top; y++)
            {
                if (_storey.At(x, y) != Storey.Air)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public void Paint(uint[] px)
    {
        const int top = Storeys.Top * 8;
        foreach (var (left, right) in _bays)
        {
            // the wall from outside to inside, beside the stairs: its light edge (two lines), a dark line, a shade, stone; then a light one
            var wall = new uint[9];
            for (int k = 0; k < 9; k++)
            {
                wall[k] = px[(top + k) * 512 + left + 2];
            }
            for (int y = top - Deep; y < top + 8; y++)
            {
                for (int x = left; x < right; x++)
                {
                    if (y >= top && !Wall.Contains((y >> 3) * Storey.N + (x >> 3)))
                    {
                        continue;
                    }
                    if (Pixel(wall, x - left, right - 1 - x, y - (top - Deep), y - top, x, y) is not 0 and var color)
                    {
                        px[y * 512 + x] = color;
                    }
                }
            }
        }
    }

    // west, east, north: how far the pixel lies from the bay's three sides; wide: how far inside of the wall (below 0: behind it)
    private static uint Pixel(uint[] wall, int west, int east, int north, int inside, int x, int y)
    {
        int side = Math.Min(west, east), slant = (side + north - Corner) * 181 >> 8;
        if (slant < 0)
        {
            return 0;
        }
        int deep = Math.Min(Math.Min(side, north), slant);
        if (inside >= 0 && side < Line)
        {
            return wall[Math.Max(side, inside)];   // (the wall's line turns into the bay's)
        }
        if (inside >= Line || deep < Line)
        {
            return wall[inside >= Line ? inside : deep];
        }
        // the roof: courses of stone that rise to the middle, the sides to the north and the east in the shade
        const int shade = 4, stone = 5, light = 8;
        bool isSlant = slant < side && slant < north, isNorth = !isSlant && north < side;
        int course = (deep - Line) / Course, row = (deep - Line) % Course;
        int along = isSlant ? (west < east ? x - y : x + y) * 181 >> 8 : isNorth ? x : y;
        bool joint = row is > 0 and < Course - 1 && ((along + (course & 1) * (Brick / 2)) % Brick + Brick) % Brick == 0;
        uint color = wall[row == 0 ? light : row == Course - 1 || joint ? shade : stone];
        return Shade(color, east < west && !isNorth ? isSlant ? 200 : 212 : isNorth ? 232 : isSlant ? 244 : 256);
    }

    private static uint Shade(uint c, int part)
    {
        uint Part(int shift) => ((c >> shift & 255) * (uint)part >> 8) << shift;
        return c & 0xff000000 | Part(0) | Part(8) | Part(16);
    }
}
