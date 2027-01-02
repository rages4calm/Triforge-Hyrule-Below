using Triforge.Api;

namespace HyruleBelow;

/// Our own pixels for the tower's hand: the glove in its poses, the mark on the floor, a picture for each act, the chair.
internal static class HandArt
{
    public const int Open = 0, Points = 1, Pinch = 2, Thumb = 3;

    /// How high over its place the glove hangs: what it points at stays free.
    private const int High = 13;

    private const int W = 36, H = 40;

    private static readonly uint s_line = GardenArt.C(44, 28, 24), s_shade = GardenArt.C(196, 164, 132), s_mid = GardenArt.C(240, 222, 190), s_light = GardenArt.C(255, 250, 232), s_soft = GardenArt.C(150, 112, 88);
    private static readonly uint s_brass = GardenArt.C(232, 184, 72), s_shine = GardenArt.C(255, 232, 140), s_dull = GardenArt.C(152, 104, 40);

    private static readonly Dictionary<(int Pose, uint Color), ModImage> s_gloves = new();

    /// How the hand looks while it does this.
    public static int PoseOf(HandAct act) => act switch
    {
        HandAct.Pot or HandAct.Hen or HandAct.Foe or HandAct.Lamps or HandAct.Rope or HandAct.Light or HandAct.Gerald => Pinch,
        HandAct.Fairy or HandAct.Sign => Open,
        _ => Points,
    };

    // ---- the glove

    /// A finger: a line with round ends. What lies under it gets a dark edge, or a soft one where both are one piece.
    private static void Limb(uint[] px, float x0, float y0, float x1, float y1, float r0, float r1, bool edge = true, uint soft = 0)
    {
        float length = (x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0);
        for (int i = 0; i < px.Length; i++)
        {
            float x = i % W + .5f, y = i / W + .5f, t = length == 0 ? 0 : Math.Clamp(((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / length, 0, 1);
            float dx = x - x0 - (x1 - x0) * t, dy = y - y0 - (y1 - y0) * t, r = r0 + (r1 - r0) * t, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far <= r)
            {
                float lit = (dx * -.55f + dy * -.84f) / r;
                px[i] = lit > .42f ? s_light : lit < -.45f ? s_shade : s_mid;
            }
            else if (edge && far <= r + 1.05f)
            {
                px[i] = soft != 0 && px[i] != 0 && px[i] != s_line ? soft : s_line;
            }
        }
    }

    private static void Palm(GardenArt.Pad pad, float from, float to)
    {
        Limb(pad.Px, from, 16.5f, to, 16.5f, 6.6f, 6.6f, true, s_soft);
        pad.Box((int)from + 1, 14, 1, 5, s_shade).Box((int)((from + to) / 2), 14, 1, 5, s_shade).Box((int)to - 1, 14, 1, 5, s_shade);
    }

    private static void Button(GardenArt.Pad pad, int x, int y) => pad.Box(x, y, 3, 3, s_dull).Box(x, y, 2, 2, s_shine).Box(x + 1, y + 1, 1, 1, s_brass);

    private static ModImage Make(int pose, uint color)
    {
        var pad = new GardenArt.Pad(W, H);
        var px = pad.Px;
        uint lit = LandView.Mix(color, 0xffffffff, 128), dark = LandView.Mix(color, 0xff000000, 76);
        switch (pose)
        {
            case Open:
                Limb(px, 9.5f, 16.5f, 4.5f, 23.5f, 2.7f, 2.5f);
                Limb(px, 12.5f, 20, 9.5f, 32.5f, 2.6f, 2.5f);
                Limb(px, 17, 21, 16.5f, 35.5f, 2.6f, 2.5f);
                Limb(px, 21.5f, 21, 22.5f, 34.5f, 2.6f, 2.5f);
                Limb(px, 25.5f, 19, 28.5f, 29.5f, 2.5f, 2.4f);
                Palm(pad, 14.5f, 22.5f);
                break;
            case Points:
                Limb(px, 11.5f, 17.5f, 7.5f, 23.5f, 2.7f, 2.5f);
                Limb(px, 26.5f, 19, 26.5f, 23.5f, 2.5f, 2.5f);
                Limb(px, 22.5f, 20, 22.5f, 25.5f, 2.6f, 2.5f);
                Limb(px, 18.5f, 20, 18.5f, 26.5f, 2.6f, 2.5f);
                Limb(px, 14, 20, 13.5f, 35.5f, 2.8f, 2.5f);
                Palm(pad, 15.5f, 23.5f);
                break;
            case Pinch:
                Limb(px, 26.5f, 18, 31.5f, 25.5f, 2.5f, 2.4f);
                Limb(px, 23, 20, 27.5f, 29.5f, 2.6f, 2.5f);
                Limb(px, 19, 20, 22.5f, 27.5f, 2.7f, 2.6f);
                Limb(px, 22.5f, 27.5f, 18, 34.5f, 2.6f, 2.2f, true, s_mid);
                Limb(px, 12, 17.5f, 9.5f, 26, 2.8f, 2.7f);
                Limb(px, 9.5f, 26, 13, 34.5f, 2.7f, 2.3f, true, s_mid);
                Palm(pad, 15.5f, 23.5f);
                break;
            default:
                Limb(px, 16, 23.5f, 21, 24.5f, 7.4f, 7.4f);
                Limb(px, 14.5f, 19, 13, 7.5f, 3.3f, 3.1f);
                foreach (float y in new[] { 19.5f, 23.5f, 27.5f, 31 })
                {
                    Limb(px, 10.5f, y, 16.5f, y, 2.4f, 2.4f);
                }
                Limb(px, 15, 19, 14, 13, 3.2f, 3.2f, false);
                pad.Box(27, 17, 8, 16, s_line).Box(26, 18, 10, 14, s_line).Box(27, 18, 8, 14, color).Box(27, 18, 8, 2, lit).Box(27, 29, 8, 3, dark).Box(27, 20, 1, 9, lit);
                Button(pad, 30, 23);
                return pad.Image();
        }
        int at = pose == Open ? 10 : 11;
        pad.Box(at, 3, 17, 8, s_line).Box(at + 1, 2, 15, 10, s_line).Box(at + 1, 3, 15, 8, color).Box(at + 1, 3, 15, 2, lit).Box(at + 1, 9, 15, 2, dark).Box(at + 1, 5, 1, 4, lit).Box(at + 15, 5, 1, 4, dark);
        Button(pad, at + 7, 5);
        return pad.Image();
    }

    private static ModImage Of(int pose, uint color)
    {
        if (!s_gloves.TryGetValue((pose, color), out var glove))
        {
            s_gloves[(pose, color)] = glove = Make(pose, color);
        }
        return glove;
    }

    // (pictures are half transparent only with a style)
    private static readonly PictureStyle s_flat = new() { Stands = true, FootY = -600 }, s_through = new() { InFront = true, Priority = 3, Opacity = .4 };

    /// It lies on the floor: under everybody, and see-through where the picture is.
    public static void Flat(ModImage image, int x, int y, bool shines = false)
    {
        s_flat.Adds = shines;
        Game.Graphics.DrawWorld(image, 0, x, y, s_flat);
    }

    // over everybody; faint: one sees through it
    private static void Over(ModImage image, int x, int y, bool faint)
    {
        if (faint)
        {
            Game.Graphics.DrawWorld(image, 0, x, y, s_through);
        }
        else
        {
            Game.Graphics.DrawWorldInFront(image, 0, x, y, 3);
        }
    }

    // where its finger ends in the picture
    private static (int X, int Y) Tip(int pose) => pose switch { Open => (16, 39), Points => (13, 39), Pinch => (15, 37), _ => (16, 36) };

    /// The glove over its place, and its shadow there. since: frames since it has done something; holds: it has the act's thing in its fingers.
    public static void Glove(Floor floor, float x, float y, int pose, int since, uint color, HandAct act, bool holds)
    {
        int wx = floor.ToWorldX((int)x), wy = floor.ToWorldY((int)y);
        Flat(s_shadow, wx - s_shadow.Width / 2, wy - s_shadow.Height / 2);
        // down for a moment as it does something, and a slow up and down else
        int up = High + (since < 10 ? since < 4 ? -since * 2 : -8 + (since - 4) * 4 / 3 : (Tower.Now.Frame / 20 & 3) is 1 or 2 ? 1 : 0);
        var (tipX, tipY) = Tip(pose);
        int left = wx - tipX, top = wy - up - tipY;
        bool faint = Crew.Standing.Any(one => Under(one.X, one.Y, 16, 24)) || Game.Actors.Sprites.Any(s => s.Kind is ActorKind.Enemy or ActorKind.Boss && Under(s.X, s.Y - s.Z, 16, 18))
            || Tower.Now.Part<Hand>().GeraldTakes is { } at && Under(floor.ToWorldX(at.X), floor.ToWorldY(at.Y), at.Width, at.Height);
        if (holds && pose == Pinch || since < 4 && PoseOf(act) == Pinch)
        {
            Over(Icons[(int)act], wx - 8, wy - up - 3, faint);
        }
        Over(Of(pose, color), left, top, faint);

        bool Under(int ax, int ay, int w, int h) => ax < left + W - 3 && ax + w > left + 3 && ay < top + H && ay + h > top + 2;
    }

    private static readonly ModImage s_shadow = new(22, 12, Oval(22, 12, 0x58000000));

    /// A flat round spot, its outer ring half as strong.
    public static uint[] Oval(int w, int h, uint color)
    {
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            float dx = (i % w + .5f - w / 2f) / (w / 2f), dy = (i / w + .5f - h / 2f) / (h / 2f), far = dx * dx + dy * dy;
            px[i] = far > 1 ? 0 : far > .62f ? color & 0xffffff | (color >> 25) << 24 : color;
        }
        return px;
    }

    // ---- the mark

    private static readonly Dictionary<(int, int, bool, uint, int), ModImage> s_marks = new();

    /// What is marked on the floor: where it comes down, in the hand's colour; grey and crossed out where it cannot be.
    public static void Mark(Floor floor, HandSpot spot, HandNo no, uint color)
    {
        if (spot.W == 0)
        {
            return;
        }
        bool can = spot.Is && no is HandNo.None or HandNo.Rest or HandNo.Purse;
        int beat = no == HandNo.None ? Tower.Now.Frame / 12 % 4 : 0;
        uint ink = !can ? GardenArt.C(150, 144, 152) : no == HandNo.None ? color : LandView.Mix(color, 0xff808080, 150);
        if (!s_marks.TryGetValue((spot.W, spot.H, spot.Round, ink, can ? beat : 9), out var mark))
        {
            s_marks[(spot.W, spot.H, spot.Round, ink, can ? beat : 9)] = mark = Mark(spot.W, spot.H, spot.Round, ink, can, beat);
        }
        Game.Graphics.DrawWorldStanding(mark, 0, floor.ToWorldX(spot.X) - 2, floor.ToWorldY(spot.Y) - 2, floor.ToWorldY(0) + 1);
    }

    private static ModImage Mark(int w, int h, bool round, uint ink, bool can, int beat)
    {
        var pad = new GardenArt.Pad(w + 4, h + 4);
        void Dot(int x, int y)
        {
            pad.Box(x - 1, y - 1, 4, 4, 0x90201018);
        }
        var dots = new List<(int X, int Y)>();
        if (round)
        {
            int steps = (w + h) * 2;
            for (int k = 0; k < steps; k++)
            {
                if ((k * 16 / steps + beat / 2) % 2 == 0)
                {
                    float turn = k * MathF.Tau / steps;
                    dots.Add(((int)(1 + w / 2f + (w / 2f - 1) * MathF.Cos(turn)), (int)(1 + h / 2f + (h / 2f - 1) * MathF.Sin(turn))));
                }
            }
        }
        else
        {
            int inset = beat switch { 1 or 3 => 1, 2 => 2, _ => 0 }, arm = Math.Min(w, h) / 4;
            for (int k = 0; k < arm; k++)
            {
                int l = 1 + inset, r = w + 1 - inset, b = h + 1 - inset;
                dots.AddRange([(l + k, l), (l, l + k), (r - k, l), (r, l + k), (l + k, b), (l, b - k), (r - k, b), (r, b - k)]);
            }
        }
        if (!can)
        {
            for (int k = -4; k <= 4; k++)
            {
                dots.Add((w / 2 + 1 + k, h / 2 + 1 + k));
                dots.Add((w / 2 + 1 - k, h / 2 + 1 + k));
            }
        }
        foreach (var (x, y) in dots)
        {
            Dot(x, y);
        }
        foreach (var (x, y) in dots)
        {
            pad.Box(x, y, 2, 2, ink);
        }
        return pad.Image();
    }

    // ---- a picture for each act, 16 x 16; some of them are the thing itself

    private static uint Ink(char c) => c switch
    {
        '#' => s_line,
        'w' => GardenArt.C(255, 250, 232),
        'g' => GardenArt.C(196, 188, 180),
        'd' => GardenArt.C(112, 104, 112),
        'k' => GardenArt.C(20, 16, 28),
        'o' => GardenArt.C(232, 128, 72),
        'O' => GardenArt.C(184, 84, 40),
        'q' => GardenArt.C(255, 176, 120),
        'r' => GardenArt.C(224, 64, 72),
        'R' => GardenArt.C(152, 32, 56),
        'p' => GardenArt.C(255, 150, 160),
        'l' => GardenArt.C(96, 192, 80),
        'L' => GardenArt.C(48, 128, 64),
        'y' => GardenArt.C(255, 216, 96),
        'Y' => GardenArt.C(216, 152, 48),
        'b' => GardenArt.C(112, 168, 240),
        'c' => GardenArt.C(200, 232, 255),
        't' => GardenArt.C(216, 168, 96),
        'T' => GardenArt.C(168, 112, 56),
        'n' => GardenArt.C(112, 64, 32),
        'v' => s_mid,
        _ => 0,
    };

    /// A picture from rows of letters.
    public static ModImage Drawn(params string[] rows) => new(rows[0].Length, rows.Length, string.Concat(rows).Select(Ink).ToArray());

    public static readonly ModImage[] Icons =
    [
        // a square that gives way
        Drawn(
            "................",
            ".##############.",
            ".#gggggggggggd#.",
            ".#gw#ggggg#ggd#.",
            ".#ggg#ggg#gggd#.",
            ".#gggg###ggggd#.",
            ".#ggg#kkk#gggd#.",
            ".#gg#kkkkk#ggd#.",
            ".#gg#kkkkk##gd#.",
            ".#g#kkkkkkk#gd#.",
            ".#gg#kkkkk#ggd#.",
            ".#ggg#####g#gd#.",
            ".#gg#gggggggdd#.",
            ".#dddddddddddd#.",
            ".##############.",
            "................"),
        // pot
        Drawn(
            "......#.##......",
            ".....#r#pr#.....",
            "....#rpr#rr#....",
            ".....#r#L##.....",
            "......#L#l##....",
            "...##.#L#ll#....",
            "..#ll##L##......",
            "...###L#........",
            "..##########....",
            "..#qoooooOO#....",
            "..##########....",
            "...#qoooOO#.....",
            "...#qoooOO#.....",
            "....#qooO#......",
            "....#qooO#......",
            "....######......"),
        // a cog
        Drawn(
            "................",
            "......####......",
            "..###.#yY#.###..",
            "..#yY##yY##yY#..",
            "..#YyyyyyyyyY#..",
            "...#yyYYYYyy#...",
            ".###yY####Yy###.",
            ".#yyY#....#YyY#.",
            ".#YyY#....#YyY#.",
            ".###yY####Yy###.",
            "...#yyYYYYyy#...",
            "..#yyyyyyyyyY#..",
            "..#YY##yY##YY#..",
            "..###.#YY#.###..",
            "......####......",
            "................"),
        // hen
        Drawn(
            "................",
            "........##......",
            ".......#rr#.....",
            "......#rr##.....",
            "......####w#....",
            ".....#wwwww#....",
            ".....#wkwww#....",
            "...##ywwwww#....",
            "...#yY#wwwww#.#.",
            "....##rwwwww##w#",
            ".....#r#wwggwww#",
            "......##wgwwgw#.",
            ".......#wwggw#..",
            "........#####...",
            ".........Y.Y....",
            "........YY.YY..."),
        // foe
        Drawn(
            "................",
            ".##..........##.",
            ".#r#........#r#.",
            ".#rr########rr#.",
            "..#rrrrrrrrrR#..",
            "..#rrrrrrrrrR#..",
            ".#rrwwrrrrwwrR#.",
            ".#rrw#wrrw#wrR#.",
            ".#rrrwwrrwwrrR#.",
            ".#rrrrrrrrrrrR#.",
            ".#rr########rR#.",
            "..#rw#w##w#wR#..",
            "..#rr######rR#..",
            "...#RRRRRRRR#...",
            "....########....",
            "................"),
        // a candle that is out
        Drawn(
            "......d.........",
            ".....d..d.......",
            "......d..d......",
            ".....d..d.......",
            "......#.d.......",
            ".....#k#........",
            ".....#k#........",
            "....######......",
            "...#wwwwgd#.....",
            "...#wwwwgd#.....",
            "...#wwwwgd#.....",
            "...#wwwwgd#.....",
            ".##############.",
            ".#yyyyyyyyyyYY#.",
            "..##YYYYYYYY##..",
            "....########...."),
        // door
        Drawn(
            ".##############.",
            ".#gggggggggggd#.",
            ".#g##########d#.",
            ".#g#tnttnttn#d#.",
            ".#g#tnttnttn#d#.",
            ".#g##########d#.",
            ".#g#tnttnttn#d#.",
            ".#g#tnttnttn#d#.",
            ".#g#tnttntyn#d#.",
            ".#g#tnttnYyn#d#.",
            ".#g##########d#.",
            ".#g#tnttnttn#d#.",
            ".#g#tnttnttn#d#.",
            ".#g#tnttnttn#d#.",
            ".#g##########d#.",
            ".###........###."),
        // his bell
        Drawn(
            ".......##.......",
            "......#yy#......",
            "......#yY#......",
            ".....######.....",
            "....#wyyyyY#....",
            "...#wyyyyyyY#...",
            "...#wyyyyyyY#...",
            "...#yyyyyyyY#...",
            "...#yyyyyyyY#...",
            "..#wyyyyyyyyY#..",
            "..#yyyyyyyyYY#..",
            ".##############.",
            ".#YYYYYYYYYYYY#.",
            ".##############.",
            "......#dd#......",
            ".......##......."),
        // rope
        Drawn(
            "................",
            "....########....",
            "..##ttTttTtt##..",
            ".#tTt######Ttt#.",
            ".#tt#kkkkkk#tT#.",
            ".#TttTttTttTtt#.",
            ".#n##########n#.",
            ".#tTttTttTttTt#.",
            ".#nT########nn#.",
            ".#ttTttTttTttT#.",
            ".#n##########n#.",
            ".#tTttTttTttTt##",
            "..##TTTTTTTT##t#",
            "....########.#t#",
            "..............#.",
            "................"),
        // fairy
        Drawn(
            "................",
            ".##.........##..",
            "#cc##.....##cc#.",
            "#cccc#.#.#cccc#.",
            "#ccbcc###ccbcc#.",
            ".#cbbc#y#cbbc#..",
            "..#cc#yyy#cc#...",
            "...##w#w#w##....",
            ".....#www#......",
            "..###ppppp###...",
            ".#cc#ppppp#cc#..",
            ".#cbc#ppp#cbc#..",
            "..#cc#ppp#cc#...",
            "...###w#w###....",
            ".....#w#w#......",
            "......#.#......."),
        // sign
        Drawn(
            "................",
            ".##############.",
            ".#tttttttttttT#.",
            ".#t#########tT#.",
            ".#tttttttttttT#.",
            ".#t######tttTT#.",
            ".#tttttttttttT#.",
            ".#t########ttT#.",
            ".#TTTTTTTTTTTT#.",
            ".##############.",
            "......#tT#......",
            "......#tT#......",
            "......#tT#......",
            "......#tT#......",
            "....L#LtT#L.....",
            ".....######....."),
        // light
        Drawn(
            "......####......",
            ".....#....#.....",
            ".....#....#.....",
            "....########....",
            "...#YyyyyyYY#...",
            "....########....",
            "....#ywwwyY#....",
            "....#ywrwyY#....",
            "....#wryrwY#....",
            "....#wryrwY#....",
            "....#ywrwyY#....",
            "....#yyyyyY#....",
            "....########....",
            "...#YyyyyyYY#...",
            "...##########...",
            "................"),
    ];

    /// Pieces of a pot.
    public static readonly ModImage[] Shards =
    [
        Drawn("###..", "#qo#.", ".#OO#", "..##."),
        Drawn(".##.", "#oO#", "#OO#", ".##."),
        Drawn("..##", ".#q#", "#oO#", "###."),
        Drawn(".#.", "#r#", "#L#", ".#."),
    ];

    /// The glove as a small sign.
    public static readonly ModImage Small = Drawn(
            "................",
            "....########....",
            "....#rrrrrr#....",
            "....#rryyrr#....",
            "....########....",
            "...#wwwwwwwv#...",
            "..#wwwwwwwwvv#..",
            ".#wwwwwvwvwvv#..",
            "#vwwwwwvwvwvv#..",
            "#vvwwwwwwwvvv#..",
            ".##vwwwvvvvv#...",
            "...#wwv#####....",
            "...#wwv#........",
            "...#wvv#........",
            "....###.........",
            "................");

    /// The cog over a machine, turning.
    public static readonly ModImage[] Cogs = [Icons[(int)HandAct.Machine], Turned(Icons[(int)HandAct.Machine])];

    // an eighth of a turn
    private static ModImage Turned(ModImage image)
    {
        var from = image.GetPixels();
        var px = new uint[from.Length];
        for (int i = 0; i < px.Length; i++)
        {
            float x = i % image.Width - 7.5f, y = i / image.Width - 7.5f;
            int fx = (int)MathF.Round((x + y) * .7071f + 7.5f), fy = (int)MathF.Round((y - x) * .7071f + 7.5f);
            px[i] = (uint)fx < (uint)image.Width && (uint)fy < (uint)image.Height ? from[fy * image.Width + fx] : 0;
        }
        return new ModImage(image.Width, image.Height, px);
    }

    /// Two pieces of a rope.
    public static readonly ModImage[] Strand = [Drawn(".##.", "#tt#", "#tT#", ".##."), Drawn(".##.", "#tT#", "#TT#", ".##.")];

    /// What a lantern throws on the floor around it, in three sizes, for its flame is never still.
    public static readonly ModImage[] Glow = [.. Enumerable.Range(0, 3).Select(k => Light(88, 64, 40 + k, 28 + k))];

    private static ModImage Light(int w, int h, float rx, float ry)
    {
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            float dx = (i % w + .5f - w / 2f) / rx, dy = (i / w + .5f - h / 2f) / ry, far = dx * dx + dy * dy;
            px[i] = far > 1 ? 0 : (far > .55f ? 22u : far > .2f ? 38u : 54u) << 24 | 0x60c8ff;
        }
        return new ModImage(w, h, px);
    }

    // ---- the landlord's chair: its back behind him, the seat's front and the arms before him

    public const int SeatY = 22;   // where the front begins under the back's upper edge

    private static readonly uint s_red = GardenArt.C(168, 52, 64), s_pink = GardenArt.C(216, 96, 96), s_wine = GardenArt.C(112, 28, 48), s_wood = GardenArt.C(168, 112, 56), s_pale = GardenArt.C(224, 176, 104), s_deep = GardenArt.C(112, 64, 32);

    public static readonly ModImage ChairBack = MakeBack(), ChairFront = MakeFront();

    private static ModImage MakeBack()
    {
        var pad = new GardenArt.Pad(34, 44);
        pad.Round(17, 12, 14, 11, s_line).Box(3, 12, 28, 28, s_line).Round(17, 12, 13, 10, s_wood).Box(4, 12, 26, 27, s_wood).Round(17, 11.5f, 12, 9, s_pale).Box(5, 11, 1, 26, s_pale)
            .Round(17, 12.5f, 11.6f, 9, s_wood).Box(6, 12, 22, 27, s_wood).Round(17, 13.5f, 11, 9, s_line).Box(6, 13, 22, 26, s_line).Round(17, 13.5f, 10, 8, s_red).Box(7, 13, 20, 26, s_red)
            .Round(15.5f, 12, 7, 5, s_pink).Round(17, 14.5f, 8.6f, 6.6f, s_red).Box(7, 14, 1, 20, s_pink).Box(25, 13, 2, 26, s_wine);
        for (int y = 12; y < 34; y++)
        {
            for (int x = 8; x < 26; x++)
            {
                if (((x - 17 + y - 13 + 100) % 10 == 0 || (x - 17 - y + 13 + 100) % 10 == 0) && (pad.Px[y * 34 + x] == s_red || pad.Px[y * 34 + x] == s_pink))
                {
                    pad.Px[y * 34 + x] = s_wine;
                }
            }
        }
        foreach (var (x, y) in new[] { (16, 12), (11, 17), (21, 17), (16, 22), (11, 27), (21, 27) })
        {
            pad.Box(x, y, 2, 2, s_dull).Box(x, y, 1, 1, s_shine);
        }
        // on top a small house, in brass
        for (int k = 0; k < 6; k++)
        {
            pad.Box(16 - k, k, 2 + 2 * k, 1, s_line);
        }
        for (int k = 0; k < 4; k++)
        {
            pad.Box(16 - k, 1 + k, 2 + 2 * k, 1, k < 3 ? s_shine : s_dull);
        }
        return pad.Box(12, 5, 10, 5, s_line).Box(13, 5, 8, 4, s_shine).Box(13, 8, 8, 1, s_dull).Box(16, 6, 2, 3, s_line).Image();
    }

    private static ModImage MakeFront()
    {
        var pad = new GardenArt.Pad(34, 24);
        pad.Box(6, 6, 22, 12, s_line).Box(7, 7, 20, 5, s_red).Box(7, 7, 20, 1, s_pink).Box(7, 11, 20, 1, s_wine).Box(7, 13, 20, 4, s_wood).Box(7, 13, 20, 1, s_pale);
        for (int x = 8; x < 27; x += 3)
        {
            pad.Box(x, 12, 1, 1, s_shine);
        }
        foreach (int x in new[] { 1, 26 })
        {
            pad.Round(x + 3.5f, 4.5f, 3.5f, 4, s_line).Box(x, 5, 7, 15, s_line).Round(x + 3.5f, 4.5f, 2.5f, 3, s_red).Box(x + 1, 5, 5, 7, s_red).Round(x + 3, 3.8f, 1.8f, 1.3f, s_pink)
                .Box(x + 1, 5, 1, 7, s_pink).Box(x + 5, 5, 1, 7, s_wine).Box(x + 1, 12, 5, 7, s_wood).Box(x + 1, 12, 1, 7, s_pale).Box(x + 5, 12, 1, 7, s_deep).Box(x + 3, 4, 1, 1, s_shine)
                .Box(x + 1, 20, 5, 2, s_line).Box(x + 2, 20, 3, 1, s_deep);
        }
        return pad.Image();
    }
}
