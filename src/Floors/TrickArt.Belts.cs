namespace HyruleBelow;

internal static partial class TrickArt
{
    private const int Tooth = 16;   // pixels from one chevron to the next

    /// How far the belts' picture goes until it is the same again.
    public const int BeltPeriod = Tooth;

    /// All belts of a storey in its picture (512 wide), in the floor's own colours: rails along the sides, a roller at each end.
    public static void Belts(Storey s, uint[] px)
    {
        if (s.Bands.Count == 0)
        {
            return;
        }
        long red = 0, green = 0, blue = 0, count = 0;
        foreach (var b in s.Bands)
        {
            for (int k = 0; k < b.W * b.H * 64; k++)
            {
                uint c = px[(b.Y * 8 + k / (b.W * 8)) * 512 + b.X * 8 + k % (b.W * 8)];
                red += c & 255;
                green += c >> 8 & 255;
                blue += c >> 16 & 255;
                count++;
            }
        }
        uint own = 0xff000000 | (uint)(blue / count) << 16 | (uint)(green / count) << 8 | (uint)(red / count);
        // bed, its dark slats, chevron, the chevron's lit edge; rail lit, rail, rail in the shade; joint
        s.BeltInk = [Darker(own, 146), Darker(own, 116), Lighter(own, 46), Lighter(own, 116), Lighter(own, 90), Darker(own, 226), Darker(own, 150), Darker(own, 66)];
        foreach (var b in s.Bands)
        {
            Frame(s, px, b);
        }
        Run(s, px, 0);
    }

    // the joint in the floor, the rails and the rollers: what does not move
    private static void Frame(Storey s, uint[] px, Storey.Band b)
    {
        var ink = s.BeltInk;
        int w = b.W * 8, h = b.H * 8;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int left = b.Flat ? y : x, right = (b.Flat ? h : w) - 1 - left, end = b.Flat ? Math.Min(x, w - 1 - x) : Math.Min(y, h - 1 - y);
                bool lit = b.Flat ? y < h / 2 : x < w / 2;
                int side = Math.Min(left, right);
                if (Math.Min(side, end) == 0)
                {
                    bool corner = side == 0 && end == 0;
                    if (!corner)
                    {
                        px[(b.Y * 8 + y) * 512 + b.X * 8 + x] = ink[7];
                    }
                }
                else if (side < 4)
                {
                    px[(b.Y * 8 + y) * 512 + b.X * 8 + x] = side == 1 ? ink[lit ? 4 : 5] : side == 2 ? ink[5] : ink[lit ? 7 : 6];
                }
                else if (end < 4)
                {
                    px[(b.Y * 8 + y) * 512 + b.X * 8 + x] = end == 1 ? ink[6] : end == 2 ? ink[4] : ink[7];
                }
            }
        }
    }

    /// Only the belts themselves, run on by so many pixels (0 to BeltPeriod - 1).
    public static void Run(Storey s, uint[] px, int phase)
    {
        if (s.BeltInk is not { } ink)
        {
            return;
        }
        foreach (var b in s.Bands)
        {
            int length = b.Long * 8, broad = b.Broad * 8;
            for (int across = 4; across < broad - 4; across++)
            {
                int off = Math.Abs(2 * across + 1 - broad) / 2;         // from the middle line
                bool arrow = off < Math.Min(11, broad / 2 - 5);
                for (int along = 4; along < length - 4; along++)
                {
                    int at = (along - phase + (arrow ? off : 0) + 8 * Tooth) % Tooth;
                    uint c = arrow ? at is >= 5 and < 11 ? at == 10 ? ink[3] : ink[2] : ink[0]
                        : at % 8 == 0 ? ink[1] : ink[0];
                    int x = b.Flat ? b.Way == 3 ? along : length - 1 - along : across, y = b.Flat ? across : b.Way == 1 ? along : length - 1 - along;
                    px[(b.Y * 8 + y) * 512 + b.X * 8 + x] = c;
                }
            }
        }
    }
}
