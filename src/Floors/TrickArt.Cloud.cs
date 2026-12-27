namespace HyruleBelow;

// Block 4: the bell on its post, the wooden landing, the flags, the riddle's lights. All drawn here, for every look of floor.
internal static partial class TrickArt
{
    // (the sign at the stairs: a cloud, and a bell over it)
    private static readonly string[] s_cloudIcon =
    [
        "    ##    ",
        "   #yy#   ",
        "  #ywyo#  ",
        "  #yyyo#  ",
        " ######## ",
        "    ##    ",
        "  ######  ",
        " #wwwwww# ",
        "#wwwlwwll#",
        " ######## ",
    ];

    /// The flags' colours: the four of the lamps' gems, and white for the dock at the stairs.
    public static readonly uint[] Flags = [.. GoalsArt.Gems, 0xfff4f8ff];

    private static readonly string[] s_post =
    [
        "       ##       ",
        "      #ww#      ",
        "   ##########   ",
        "  #lBBBBBBBBb#  ",
        "  #bbbbbbbbbb#  ",
        "   ###bBBb###   ",
        "      bBBb      ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "     #bBBb#     ",
        "    ##bBBb##    ",
        "   #lmmmmmmd#   ",
        "  #lmmmmmmmdd#  ",
        "  #mddddddddd#  ",
        "   ##########   ",
    ];

    // hanging straight, swung to one side; the other side is the mirror
    private static readonly string[][] s_bell =
    [
        [
            "     ##     ",
            "    #yy#    ",
            "   #ywyo#   ",
            "  #ywyyyo#  ",
            "  #ywyyyo#  ",
            "  #ywyyyo#  ",
            "  #ywyyyo#  ",
            " #ywyyyyyo# ",
            " #**********",
            "#yyyyyyyooo#",
            " ########## ",
            "     #o#    ",
            "      #     ",
        ],
        [
            "      ##    ",
            "     #yy#   ",
            "    #ywyo#  ",
            "   #ywyyo#  ",
            "  #ywyyyo#  ",
            "  #wyyyyo## ",
            " #ywyyyyoo# ",
            "#ywyyyyyo#  ",
            "#******oo#  ",
            " ###yyoo#   ",
            "    ####    ",
            "  #o#       ",
            "   #        ",
        ],
    ];

    private static readonly Dictionary<(int, int), Pic> s_bells = new();

    /// The bell on its post, 16 x 26. swing: -1, 0, 1; color: the band round it and the pennant say where its cloud goes (-1: gold).
    public static Pic Bell(int swing, int color)
    {
        if (s_bells.TryGetValue((swing, color), out var known))
        {
            return known;
        }
        const int w = 24, h = 32;
        var px = new uint[w * h];
        void Lay(Pic pic, int x0, int y0, bool turned)
        {
            for (int k = 0; k < pic.Px.Length; k++)
            {
                int x = k % pic.W, y = k / pic.W;
                if (pic.Px[k] != 0)
                {
                    px[(y0 + y) * w + x0 + (turned ? pic.W - 1 - x : x)] = pic.Px[k];
                }
            }
        }
        uint band = color < 0 ? 0xff2868c0 : Flags[color];
        Lay(GoalsArt.Of(s_post), 4, 6, false);
        Lay(GoalsArt.Of(s_bell[swing == 0 ? 0 : 1], band), 6 + swing * 2, 11, swing > 0);
        if (color >= 0)
        {
            // a pennant over it
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 10 - Math.Abs(y - 3) * 2; x++)
                {
                    bool edge = y is 0 or 7 || x >= 8 - Math.Abs(y - 3) * 2;
                    px[y * w + 12 + x] = edge ? 0xff101418 : y < 3 ? Lighter(band, 80) : band;
                }
                px[y * w + 11] = 0xff101418;
            }
        }
        return s_bells[(swing, color)] = new Pic(w, h, px);
    }

    private static readonly Dictionary<(int, int), Pic> s_docks = new();

    /// Planks over the edge: four tiles wide, two tiles of floor and a hand's breadth of air. way: where the sky is.
    public static Pic Landing(int way, int color)
    {
        if (s_docks.TryGetValue((way, color), out var known))
        {
            return known;
        }
        const int wide = 34, deep = 22;   // along the edge, and across it (0: on the floor)
        const uint dark = 0xff10141c, joint = 0xff183048, wood = 0xff2c6090, light = 0xff4c88b8, nail = 0xff8098a8;
        var px = new uint[wide * deep];
        for (int d = 0; d < deep; d++)
        {
            for (int a = 0; a < wide; a++)
            {
                int plank = d / 5, line = d % 5;
                bool side = a is 0 or wide - 1 || a == (plank % 2 == 0 ? 1 : wide - 2);
                uint c = side && a is not (0 or wide - 1) ? dark : side ? 0 : d == 0 || d == deep - 1 ? dark : line == 4 ? joint : line == 0 ? light : Grain(a / 5, d) % 5 == 0 ? Darker(wood, 226) : wood;
                if (a is 4 or 29 && line == 2 && c != dark)
                {
                    c = nail;
                }
                // the flag's colour as a stripe right across the last plank
                if (color >= 0 && plank == 2 && line < 4 && !side)
                {
                    c = line == 0 ? Lighter(Flags[color], 70) : Flags[color];
                }
                px[d * wide + a] = c;
            }
        }
        bool across = way is 1 or 3;
        int w = across ? deep : wide, h = across ? wide : deep;
        var turned = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                turned[y * w + x] = way switch { 0 => px[(deep - 1 - y) * wide + x], 2 => px[y * wide + x], 1 => px[x * wide + y], _ => px[(deep - 1 - x) * wide + y] };
            }
        }
        return s_docks[(way, color)] = new Pic(w, h, turned);
    }

    /// A flag on its mast, 16 x 30, waving (step 0 to 3).
    public static Pic Flag(int color, int step)
    {
        if (s_flags.TryGetValue((color, step), out var known))
        {
            return known;
        }
        const int w = 18, h = 30;
        var px = new uint[w * h];
        for (int y = 1; y < h; y++)
        {
            px[y * w] = px[y * w + 3] = 0xff101418;
            px[y * w + 1] = 0xff58a0c8;
            px[y * w + 2] = 0xff2c6090;
        }
        px[1] = px[2] = 0xff101418;
        for (int x = 0; x < 14; x++)
        {
            int up = (int)MathF.Round(1.6f * MathF.Sin(x * .55f - step * MathF.PI / 2) * Math.Min(1, x / 5f));
            for (int y = 0; y < 11; y++)
            {
                bool edge = y is 0 or 10 || x == 13;
                int light = up > 0 ? 1 : up < 0 ? -1 : 0;
                px[(3 + y + up) * w + 4 + x] = edge ? 0xff101418 : light > 0 ? Lighter(Flags[color], 70) : light < 0 ? Darker(Flags[color], 208) : Flags[color];
            }
        }
        return s_flags[(color, step)] = new Pic(w, h, px);
    }

    private static readonly Dictionary<(int, int), Pic> s_flags = new();

    /// What a thundercloud lets go of.
    public static readonly Pic[] Bolts =
    [
        GoalsArt.Of("     yyy  ", "    ywy   ", "   ywy    ", "  ywwyyy  ", "  yyywwy  ", "    ywy   ", "   ywy    ", "   wy     ", "  yy      ", "  y       "),
        GoalsArt.Of("  yyy     ", "   ywy    ", "    ywy   ", "  yyywwy  ", "  ywwyyy  ", "   ywy    ", "    ywy   ", "     yw   ", "      yy  ", "       y  "),
    ];

    /// A light to fetch: a bright drop in a ring of rays (step 0, 1).
    public static readonly Pic[] Lights = [Shining(0), Shining(1)];

    private static Pic Shining(int step)
    {
        const int n = 22;
        var px = new uint[n * n];
        for (int k = 0; k < n * n; k++)
        {
            float x = k % n - (n - 1) / 2f, y = k / n - (n - 1) / 2f, far = MathF.Sqrt(x * x + y * y), way = MathF.Atan2(y, x) * 8 / MathF.Tau;
            float ray = MathF.Abs(way - MathF.Round(way));
            px[k] = far < 3 ? 0xffffffff : far < 5.2f ? 0xffb0f8ff : far < 6.4f ? 0xff40c8f8 : far < 7.2f ? 0xff1878c0
                : ray < .10f && far < (((int)MathF.Round(way) & 1) == step ? 11 : 9) && far > 8 ? 0xff90f0ff : 0;
        }
        return new Pic(n, n, px);
    }
}
