using Triforge.Api;

namespace HyruleBelow;

/// Our own pixels for what makes a house of a tower: seen on the floors, and on the building page.
internal static class HouseArt
{
    private static uint C(int r, int g, int b) => GardenArt.C(r, g, b);

    private static readonly uint s_line = C(32, 20, 24), s_wood = C(168, 104, 48), s_light = C(216, 152, 80), s_deep = C(112, 64, 32), s_shade = C(72, 40, 32);

    /// The picture, and where it goes from the left upper corner of what it stands on. Null: nothing of ours.
    public static (GardenArt.Pad Pad, int X, int Y)? Of(Thing what) => what switch
    {
        Thing.Vending => (s_vending, 2, -4),
        Thing.Bed => (s_bed, 0, 2),
        Thing.Gerald => (s_desk, 0, 12),
        Thing.Bench => (s_bench, 0, -2),
        Thing.Plant => (s_plant, 0, -8),
        Thing.Sign => (s_sign, 0, -2),
        Thing.Jukebox => (s_jukebox, 4, -2),
        _ => null,
    };

    /// All of them into a picture of the floor (512 x 512), from the back to the front.
    public static void Furnish(BlueFloor floor, uint[] px)
    {
        foreach (var thing in floor.Things.Where(t => Of(t.What) != null).OrderBy(t => t.Y))
        {
            var (pad, dx, dy) = Of(thing.What).Value;
            var (x, y) = Blueprint.TileOf(thing);
            Put(px, 512, pad, x * 8 + dx, y * 8 + dy);
        }
    }

    public static void Put(uint[] px, int wide, GardenArt.Pad pad, int x, int y)
    {
        int high = px.Length / wide;
        for (int i = 0; i < pad.Px.Length; i++)
        {
            int ax = x + i % pad.W, ay = y + i / pad.W;
            if (pad.Px[i] != 0 && (uint)ax < wide && (uint)ay < high)
            {
                px[ay * wide + ax] = pad.Px[i];
            }
        }
    }

    // a red cupboard with a lit window: three rows of bottles, a slit for the rupees, a flap for what comes of it
    private static readonly GardenArt.Pad s_vending = MakeVending();

    private static GardenArt.Pad MakeVending()
    {
        uint red = C(184, 48, 56), bright = C(232, 96, 88), dark = C(120, 24, 48), glass = C(40, 48, 88), glow = C(88, 120, 176);
        uint[] drinks = [C(232, 72, 64), C(96, 208, 104), C(96, 152, 248)];
        var pad = new GardenArt.Pad(28, 36).Box(1, 0, 26, 36, s_line).Box(0, 1, 28, 34, s_line).Box(1, 1, 26, 33, red).Box(2, 1, 24, 1, bright).Box(1, 2, 1, 30, bright).Box(25, 2, 2, 32, dark).Box(1, 32, 26, 2, dark);
        pad.Box(3, 4, 16, 20, s_line).Box(4, 5, 14, 18, glass).Box(4, 5, 14, 1, glow).Box(4, 6, 1, 16, glow);
        for (int k = 0; k < 9; k++)
        {
            int x = 5 + k % 3 * 4, y = 7 + k / 3 * 6;
            uint drink = drinks[(k + k / 3) % 3];
            pad.Box(x + 1, y, 1, 1, C(216, 176, 112)).Box(x, y + 1, 3, 3, drink).Box(x, y + 1, 1, 2, C(255, 255, 255)).Box(x - 1, y + 4, 5, 1, s_line);
        }
        pad.Box(21, 6, 3, 7, s_line).Box(22, 7, 1, 1, C(96, 232, 120)).Box(22, 9, 1, 3, C(232, 184, 72));
        return pad.Box(21, 16, 3, 3, C(232, 184, 72)).Box(22, 17, 1, 1, s_line).Box(5, 26, 13, 5, s_line).Box(6, 27, 11, 1, C(120, 112, 136)).Box(6, 28, 11, 2, C(72, 64, 88)).Box(4, 34, 4, 2, s_line).Box(20, 34, 4, 2, s_line);
    }

    // the garden's bed, a little longer, with a lamp's shelf behind its head
    private static readonly GardenArt.Pad s_bed = new GardenArt.Pad(32, 46).Box(0, 0, 32, 8, s_line).Box(1, 1, 30, 5, s_wood).Box(1, 1, 30, 1, s_light).Box(1, 5, 30, 1, s_deep)
        .Box(3, 2, 5, 3, s_line).Box(4, 1, 3, 3, C(248, 224, 136)).Box(24, 2, 5, 3, C(200, 72, 64)).Box(24, 3, 5, 1, C(248, 240, 208)).Put(GardenArt.Bed.Image(), 0, 6);

    // Gerald's table, with the paper on it he has never read
    private static readonly GardenArt.Pad s_desk = new GardenArt.Pad(32, 20).Box(0, 0, 32, 20, s_line).Box(1, 1, 30, 9, s_wood).Box(1, 1, 30, 1, s_light).Box(1, 9, 30, 1, s_deep).Box(1, 11, 30, 7, s_deep).Box(2, 11, 28, 1, s_wood)
        .Box(12, 11, 1, 7, s_line).Box(19, 11, 1, 7, s_line).Box(15, 14, 2, 1, s_light).Box(6, 14, 2, 1, s_light).Box(24, 14, 2, 1, s_light)
        .Box(3, 3, 9, 6, s_line).Box(4, 2, 8, 6, C(248, 240, 208)).Box(5, 4, 5, 1, C(144, 120, 112)).Box(5, 6, 4, 1, C(144, 120, 112))
        .Box(21, 2, 7, 6, s_line).Box(22, 2, 5, 5, C(232, 232, 248)).Box(23, 3, 3, 1, C(120, 72, 48)).Box(28, 4, 1, 2, C(232, 232, 248))
        .Box(15, 4, 3, 3, C(232, 184, 72)).Box(16, 3, 1, 1, C(255, 240, 168));

    private static readonly GardenArt.Pad s_bench = new GardenArt.Pad(32, 18).Box(1, 0, 30, 6, s_line).Box(2, 1, 28, 2, s_light).Box(2, 3, 28, 2, s_wood).Box(3, 6, 3, 3, s_shade).Box(26, 6, 3, 3, s_shade)
        .Box(0, 8, 32, 7, s_line).Box(1, 9, 30, 2, s_light).Box(1, 11, 30, 1, s_deep).Box(1, 12, 30, 2, s_wood).Box(3, 15, 3, 3, s_line).Box(26, 15, 3, 3, s_line);

    private static readonly GardenArt.Pad s_plant = MakePlant();

    private static GardenArt.Pad MakePlant()
    {
        uint leaf = C(64, 152, 72), bright = C(136, 208, 104), deep = C(32, 88, 64);
        var pad = new GardenArt.Pad(16, 24);
        foreach (var (x, y, rx, ry) in new[] { (4f, 6f, 4f, 4f), (12f, 6f, 4f, 4f), (8f, 4.5f, 4.5f, 4.5f), (3.5f, 11f, 3.5f, 3.5f), (12.5f, 11f, 3.5f, 3.5f), (8f, 11f, 5f, 4f) })
        {
            pad.Round(x, y, rx, ry, deep);
        }
        foreach (var (x, y, rx, ry) in new[] { (4f, 5.5f, 2.6f, 2.8f), (12f, 5.5f, 2.6f, 2.8f), (8f, 4f, 3.2f, 3.2f), (3.5f, 10.5f, 2.2f, 2.2f), (12.5f, 10.5f, 2.2f, 2.2f), (8f, 10f, 3.4f, 2.6f) })
        {
            pad.Round(x, y, rx, ry, leaf);
        }
        foreach (var (x, y) in new[] { (3, 4), (11, 4), (7, 2), (8, 2), (7, 8), (2, 9), (11, 9) })
        {
            pad.Box(x, y, 2, 1, bright);
        }
        return pad.Box(2, 14, 12, 4, s_line).Box(3, 15, 10, 2, C(216, 120, 72)).Box(3, 15, 10, 1, C(240, 168, 112)).Box(3, 18, 10, 5, s_line).Box(4, 18, 8, 4, C(184, 88, 56)).Box(4, 18, 1, 4, C(216, 120, 72)).Box(4, 23, 8, 1, s_line);
    }

    private static readonly GardenArt.Pad s_sign = new GardenArt.Pad(16, 18).Box(0, 0, 16, 11, s_line).Box(1, 1, 14, 9, s_wood).Box(1, 1, 14, 1, s_light).Box(1, 9, 14, 1, s_deep)
        .Box(3, 3, 9, 1, s_shade).Box(3, 5, 10, 1, s_shade).Box(3, 7, 6, 1, s_shade).Box(6, 11, 4, 7, s_line).Box(7, 11, 2, 6, s_wood).Box(4, 16, 8, 2, s_line).Box(5, 16, 6, 1, C(120, 104, 96));

    private static readonly GardenArt.Pad s_jukebox = new GardenArt.Pad(24, 34).Put(Jukebox.Look(-1), 0, 0);

    // ---- the flag on the roof

    /// How a flag of 30 x 18 hangs in the wind now: five pictures of it. cloth: its colour (0xAABBGGRR).
    public static ModImage[] Flag(uint cloth) => s_flags.TryGetValue(cloth, out var flags) ? flags : s_flags[cloth] = [.. Enumerable.Range(0, 8).Select(k => MakeFlag(cloth, k))];

    private static readonly Dictionary<uint, ModImage[]> s_flags = new();

    private static ModImage MakeFlag(uint cloth, int step)
    {
        const int w = 32, h = 24;
        var pad = new GardenArt.Pad(w, h);
        uint light = Numbers.Mix(cloth, 0xffffffff, .35f), dark = Numbers.Mix(cloth, 0xff201018, .4f), gold = C(248, 216, 104);
        for (int x = 0; x < 30; x++)
        {
            float turn = x * .36f - step * MathF.Tau / 8, lift = MathF.Sin(turn) * Math.Min(1, x / 9f) * 1.8f;
            int top = 3 + (int)MathF.Round(lift), high = 16 - x / 12;
            uint color = MathF.Cos(turn) > .45f ? light : MathF.Cos(turn) < -.45f ? dark : cloth;
            pad.Box(x, top - 1, 1, high + 2, s_line);
            pad.Box(x, top, 1, high, color);
            // a tower in gold: three battlements and a wall
            int k = x - 9;
            if (k is >= 0 and < 11)
            {
                bool tooth = k % 4 < 3;
                pad.Box(x, top + (tooth ? 2 : 4), 1, tooth ? 4 : 2, gold);
                if (k is >= 1 and < 10)
                {
                    pad.Box(x, top + 6, 1, 7, gold).Box(x, top + 9, 1, k is 4 or 5 or 6 ? 4 : 0, dark);
                }
            }
        }
        return pad.Box(29, 2, 1, 18, 0).Image();
    }

    /// The pole, 7 x 60, and the stone it stands in.
    public static readonly ModImage Pole = new GardenArt.Pad(18, 66).Box(7, 4, 4, 56, s_line).Box(8, 4, 2, 56, C(216, 208, 224)).Box(9, 4, 1, 56, C(144, 136, 168)).Round(9, 3, 3, 3, s_line).Round(9, 3, 2, 2, C(248, 216, 104))
        .Box(1, 57, 16, 9, s_line).Box(2, 58, 14, 3, C(184, 176, 192)).Box(2, 61, 14, 4, C(120, 112, 136)).Box(2, 58, 14, 1, C(224, 216, 232)).Image();

    /// Five stars to give; on: this one is given. 15 x 14.
    public static readonly ModImage StarOn = Star(C(248, 208, 72), C(255, 248, 184), C(184, 120, 32)), StarOff = Star(C(88, 72, 88), C(112, 96, 112), C(64, 48, 64));

    private static ModImage Star(uint fill, uint shine, uint shade)
    {
        string[] rows = [".......#.......", "......#+#......", "......#+#......", ".....#+*-#.....", "######+*-######", "#++++++**----*#", ".#++******--*#.", "..#+******-*#..", "...#+****-*#...", "..#+*****--*#..", "..#+**###--*#..", ".#+*##...##-*#.", ".###.......###.", "..............."];
        var px = new uint[15 * rows.Length];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = rows[i / 15][i % 15] switch { '#' => s_line, '+' => shine, '*' => fill, '-' => shade, _ => 0 };
        }
        return new ModImage(15, rows.Length, px);
    }
}
