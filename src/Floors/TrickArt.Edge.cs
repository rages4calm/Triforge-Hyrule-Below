using Triforge.Api;

namespace HyruleBelow;

// The wind's own pictures: streaks of sand, leaves, the sand behind a low wall, the weathercock on its compass, the ball of
// dry twigs. All drawn or worked out here.
internal static partial class TrickArt
{
    // (a cock on its rod, and the wind)
    private static readonly string[] s_windIcon =
    [
        "    rr    ",
        " y rwwo   ",
        " yyywk    ",
        "  yyyw    ",
        "   yy     ",
        " ##dd#### ",
        "    d     ",
        "ll  d lll ",
        "  lldl    ",
        "    d     ",
    ];

    private const uint SandLight = 0xffc0e4f4, Sand = 0xff90c4dc, SandDark = 0xff6498b4;   // 0xAABBGGRR
    private const uint DriftLight = 0xff88c0d0, DriftSand = 0xff68a4b8, DriftDark = 0xff4c8498;

    private static ModImage[] s_streaks, s_leaves;

    /// Three to the east, short to long, and three to the south.
    public static ModImage[] Streaks => s_streaks ??= Enumerable.Range(0, 6).Select(k =>
    {
        int long_ = 7 + k % 3 * 7;
        var px = new uint[long_ * 2];
        for (int i = 0; i < long_; i++)
        {
            // thin behind, bright at its head
            px[i] = i * 3 >= long_ || i % 2 == 0 ? i > long_ - 4 ? SandLight : Sand : 0;
            px[long_ + i] = i > long_ - 3 ? SandDark : 0;
        }
        if (k < 3)
        {
            return new ModImage(long_, 2, px);
        }
        var turned = new uint[long_ * 2];
        for (int i = 0; i < px.Length; i++)
        {
            turned[i % long_ * 2 + i / long_] = px[i];
        }
        return new ModImage(2, long_, turned);
    }).ToArray();

    /// Two kinds, four turns each.
    public static ModImage[] Leaves
    {
        get
        {
            if (s_leaves == null)
            {
                string[][] turns = [["....a.", "..aab.", ".abbc.", "abbc..", "ccc..."], ["......", "aaaab.", ".bbbbc", "......", "......"], ["aaa...", ".abba.", "..abbc", "...bbc", ".....c"], ["..a...", ".aab..", ".abb..", ".abc..", "..c..."]];
                uint[][] inks = [[0xff58b8d8, 0xff3088b0, 0xff205070], [0xff60b088, 0xff408058, 0xff284c38]];
                s_leaves = inks.SelectMany(ink => turns.Select(rows => new ModImage(6, 5, string.Concat(rows).Select(c => c == '.' ? 0u : ink[c - 'a']).ToArray()))).ToArray();
            }
            return s_leaves;
        }
    }

    /// The sand that lies in the lee of something (tiles): thick at its foot, thinner and thinner behind. Only on the floor,
    /// not over an edge. x, y: its left upper corner in room pixels.
    public static (Pic Pic, int X, int Y) Drift(Storey s, (int X, int Y) wind, (int X, int Y, int W, int H) of, bool snow)
    {
        var (light, sand, dark) = snow ? (0xfffffcf4, 0xfff0dccc, 0xffd8b8a0) : (DriftLight, DriftSand, DriftDark);
        const int far = 26;
        int across = wind.X != 0 ? of.H * 8 : of.W * 8, w = wind.X != 0 ? far : across, h = wind.X != 0 ? across : far;
        int left = wind.X > 0 ? (of.X + of.W) * 8 : wind.X < 0 ? of.X * 8 - far : of.X * 8, top = wind.Y > 0 ? (of.Y + of.H) * 8 : wind.Y < 0 ? of.Y * 8 - far : of.Y * 8;
        var px = new uint[w * h];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % w, y = k / w, gx = left + x, gy = top + y;
            bool floor = true;
            for (int n = 0; n < 9; n++)
            {
                floor &= s.At(gx + (n % 3 - 1) * 7 >> 3, gy + (n / 3 - 1) * 7 >> 3) == Storey.Floor;
            }
            int away = wind.X > 0 ? x : wind.X < 0 ? w - 1 - x : wind.Y > 0 ? y : h - 1 - y, side = wind.X != 0 ? y : x;
            float at = (side + .5f) / across;
            // round at both ends, a little crooked
            float reach = far * MathF.Pow(1 - MathF.Pow(MathF.Abs(2 * at - 1), 3), .6f) * (.82f + .18f * MathF.Sin(side * .37f + of.X));
            float thick = 1 - away / Math.Max(1, reach);
            if (!floor || thick <= 0 || s.IsBlocked(gx >> 3, gy >> 3))
            {
                continue;
            }
            bool lies = thick > .62f || thick > .36f && (gx + gy) % 2 == 0 || thick <= .36f && gx % 2 == 0 && gy % 2 == 0 && Grain(gx, gy) % 3 != 0;
            // ripples across the wind
            int wave = (away + (int)MathF.Round(MathF.Sin(side * .45f + of.Y) * 1.3f) + 30) % 5;
            px[k] = !lies ? 0 : wave == 0 && thick > .3f ? dark : wave == 1 && thick > .5f ? light : sand;
        }
        return (new Pic(w, h, px), left, top);
    }

    // ---- the riddle

    private static readonly Dictionary<(int, int), Pic> s_compass = new(), s_cocks = new();

    /// Round the weathercock's foot: a ring of stone with four arrows, the one of the wind shines. (0, 0): none does.
    public static Pic Compass((int X, int Y) way)
    {
        if (s_compass.TryGetValue(way, out var pic))
        {
            return pic;
        }
        const int size = 60;
        const uint line = 0xff383028, face = 0xff90a0a8, light = 0xffc8d4d8, dark = 0xff606c74, gold = 0xff30c8f8, bright = 0xffb0f4ff, dull = 0xff485058;
        var px = new uint[size * size];
        for (int k = 0; k < px.Length; k++)
        {
            float x = k % size - 29.5f, y = k / size - 29.5f, r = MathF.Sqrt(x * x + y * y);
            px[k] = r > 29.4f ? 0 : r > 28.2f ? line : r > 27 ? y < 0 ? light : dark : r > 16.6f ? Grain(k, 3) % 17 == 0 ? dark : face : r > 15.4f ? line : 0;
        }
        foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
        {
            bool on = way == (dx, dy);
            for (int a = 0; a < 7; a++)
            {
                for (int b = -6; b <= 6; b++)
                {
                    int half = 6 - a;
                    if (Math.Abs(b) > half)
                    {
                        continue;
                    }
                    int along = 19 + a, x = 29 + (dx >= 0 ? 1 : 0) * (dx != 0 ? 1 : 0) + dx * along + (dx == 0 ? b : 0), y = 29 + (dy > 0 ? 1 : 0) + dy * along + (dy == 0 ? b : 0);
                    bool rim = Math.Abs(b) == half || a == 0;
                    px[y * size + x] = rim ? line : on ? a < 3 ? gold : bright : dull;
                }
            }
        }
        return s_compass[way] = new Pic(size, size, px);
    }

    /// The weathercock, looking where the wind goes: 22 x 30, its foot in the middle below.
    public static Pic Cock((int X, int Y) way)
    {
        if (s_cocks.TryGetValue(way, out var pic))
        {
            return pic;
        }
        string[] side =
        [
            "                      ",
            "   ##         ##rr    ",
            "  #yy#       #rrrr#   ",
            " #yoy##      #yyyo#   ",
            " #oyoyy#    #yy#yw##  ",
            " #yoyoyy####yyyyo###  ",
            "  #yoyoyyyyyyyyyrr#   ",
            "  #oyoyyyyyyyyyo#r#   ",
            "   #oyyooyyyyyo# #    ",
            "    #oyyoooyyo#       ",
            "     ##oyyyo##        ",
            "       ##o##    ##    ",
            "  ##    #o#     #y##  ",
            " #yy#####d#######yyy# ",
            " #yy#oooodoooooooyyyy#",
            " #yy#####d#######yyy# ",
            "  ##    #l#     #y##  ",
            "        #l#     ##    ",
        ];
        string[] front =
        [
            "          rr          ",
            "         #rr#         ",
            "        #yrry#        ",
            "        #yyyy#        ",
            "       #k#yy#k#       ",
            "       #yywwyy#       ",
            "        #yooy#        ",
            "       ##yrry##       ",
            "      #yyyrryyy#      ",
            "     #yoyyyyyyoy#     ",
            "     #yoyyyyyyoy#     ",
            "     #yooyyyyooy#     ",
            "      #yooyyooy#      ",
            "       ##oooo##       ",
            "       #y#oo#y#       ",
            "       #yy##yy#       ",
            "        #yyyy#        ",
            "         #yy#         ",
        ];
        string[] back =
        [
            "          ##          ",
            "         #yy#         ",
            "        #yyyy#        ",
            "       #yy##yy#       ",
            "       #y#rr#y#       ",
            "        #rrrr#        ",
            "        #yrry#        ",
            "       ##yyyy##       ",
            "      #yyyyyyyy#      ",
            "     #yoyyooyyoy#     ",
            "     #yoyoyyoyoy#     ",
            "     #yooyooyooy#     ",
            "      #yoyooyoy#      ",
            "      #oyoyyoyo#      ",
            "       #oyooyo#       ",
            "        #oyyo#        ",
            "         ####         ",
            "         #ll#         ",
        ];
        string[] foot =
        [
            "         #lm#         ",
            "         #lm#         ",
            "         #lm#         ",
            "         #lm#         ",
            "        #llmd#        ",
            "       #lllmmd#       ",
            "      #llllmmmd#      ",
            "     #lllmmmmmdd#     ",
            "     #lmmmmmmddd#     ",
            "     #mmmmmddddk#     ",
            "      ##########      ",
        ];
        var head = way.X != 0 ? side : way.Y > 0 ? front : back;
        if (way.X < 0)
        {
            head = [.. head.Select(r => new string(r.PadRight(22).Reverse().ToArray()))];
        }
        return s_cocks[way] = GoalsArt.Of([.. head, .. foot]);
    }

    private static Pic s_basket, s_ballShade, s_plateShine;

    /// Where a ball comes from: a flat ring of straw, 22 x 18.
    public static Pic Basket
    {
        get
        {
            if (s_basket == null)
            {
                const uint line = 0xff183050, light = 0xff78c0e0, straw = 0xff4890b8, dark = 0xff2c6088, inside = 0xff1c3c58;
                var px = new uint[22 * 18];
                for (int k = 0; k < px.Length; k++)
                {
                    float x = (k % 22 - 10.5f) / 11f, y = (k / 22 - 8.5f) / 9f, r = MathF.Sqrt(x * x + y * y);
                    int turn = (int)((MathF.Atan2(y, x) + MathF.PI) * 7.5f);
                    px[k] = r > 1 ? 0 : r > .92f ? line : r > .62f ? turn % 3 == 0 ? dark : turn % 3 == 1 ? straw : light : r > .54f ? line : inside;
                }
                s_basket = new Pic(22, 18, px);
            }
            return s_basket;
        }
    }

    public static Pic BallShade
    {
        get
        {
            if (s_ballShade == null)
            {
                var px = new uint[18 * 12];
                for (int k = 0; k < px.Length; k++)
                {
                    int x = k % 18, y = k / 18;
                    float dx = (x - 8.5f) / 9, dy = (y - 5.5f) / 6;
                    px[k] = dx * dx + dy * dy < 1 && ((x + y) % 2 == 0 || dx * dx + dy * dy < .6f) ? 0xff203028 : 0;
                }
                s_ballShade = new Pic(18, 12, px);
            }
            return s_ballShade;
        }
    }

    /// Four bright corners round a plate: here.
    public static Pic PlateShine
    {
        get
        {
            if (s_plateShine == null)
            {
                var px = new uint[22 * 22];
                for (int k = 0; k < px.Length; k++)
                {
                    int x = k % 22, y = k / 22, a = Math.Min(x, 21 - x), b = Math.Min(y, 21 - y);
                    px[k] = a < 6 && b < 6 ? Math.Min(a, b) == 0 ? 0xffb0f4ff : Math.Min(a, b) == 1 ? 0xff30a8e0 : 0 : 0;
                }
                s_plateShine = new Pic(22, 22, px);
            }
            return s_plateShine;
        }
    }

    private const int Turns = 24;
    private static readonly Pic[] s_weeds = new Pic[2 * Turns];

    /// The ball of dry twigs, 22 x 22, after so many pixels of rolling (to the east or the south: more).
    public static Pic Tumbleweed(float rolled, bool east)
    {
        int turn = (int)MathF.Round(rolled / 11 / MathF.Tau * Turns) % Turns;
        turn = (turn + Turns) % Turns;
        return s_weeds[(east ? 0 : Turns) + turn] ??= Twigs(turn * MathF.Tau / Turns, east);
    }

    private static Pic Twigs(float turn, bool east)
    {
        const int size = 22;
        const float radius = 10.2f;
        const uint line = 0xff102038, back = 0xff244468;
        uint[] fore = [0xff386c98, 0xff5094c0, 0xff78bcdc];
        var px = new uint[size * size];
        var depth = new float[size * size];
        Array.Fill(depth, -99);
        // a dark, loose inside
        for (int k = 0; k < px.Length; k++)
        {
            float x = k % size - 10.5f, y = k / size - 10.5f, r = x * x + y * y;
            if (r < 74 && Grain(k % size, k / size) % 5 != 0)
            {
                px[k] = r < 40 ? line : back;
            }
        }
        var (sin, cos) = MathF.SinCos(turn);
        for (int n = 0; n < 15; n++)
        {
            // a bent twig: a piece of a circle round the ball, not quite through its middle
            float a = Grain(n, 11) % 628 / 100f, b = MathF.Acos(Grain(n, 17) % 200 / 100f - 1), off = (Grain(n, 23) % 100 - 50) / 90f, from = Grain(n, 31) % 628 / 100f;
            var pole = (X: MathF.Sin(b) * MathF.Cos(a), Y: MathF.Sin(b) * MathF.Sin(a), Z: MathF.Cos(b));
            var u = MathF.Abs(pole.Z) < .9f ? (X: pole.Y, Y: -pole.X, Z: 0f) : (X: 0f, Y: pole.Z, Z: -pole.Y);
            float len = MathF.Sqrt(u.X * u.X + u.Y * u.Y + u.Z * u.Z);
            u = (u.X / len, u.Y / len, u.Z / len);
            var v = (X: pole.Y * u.Z - pole.Z * u.Y, Y: pole.Z * u.X - pole.X * u.Z, Z: pole.X * u.Y - pole.Y * u.X);
            float ring = MathF.Sqrt(1 - off * off);
            for (float t = 0; t < 4.4f; t += .05f)
            {
                var (s, c) = MathF.SinCos(from + t);
                float x = (u.X * c + v.X * s) * ring + pole.X * off, y = (u.Y * c + v.Y * s) * ring + pole.Y * off, z = (u.Z * c + v.Z * s) * ring + pole.Z * off;
                (x, y, z) = east ? (x * cos + z * sin, y, z * cos - x * sin) : (x, y * cos + z * sin, z * cos - y * sin);
                int i = (int)MathF.Round(10.5f + x * radius), j = (int)MathF.Round(10.5f + y * radius), at = j * size + i;
                if (z <= depth[at])
                {
                    continue;
                }
                depth[at] = z;
                // light from above left
                float bright = z * .6f - y * .5f - x * .3f;
                px[at] = z < -.25f ? back : fore[bright > .55f ? 2 : bright > 0 ? 1 : 0];
            }
        }
        // a dark line round it
        var ringed = (uint[])px.Clone();
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % size, y = k / size;
            bool beside = x > 0 && px[k - 1] != 0 || x < size - 1 && px[k + 1] != 0 || y > 0 && px[k - size] != 0 || y < size - 1 && px[k + size] != 0;
            if (px[k] == 0 && beside)
            {
                ringed[k] = line;
            }
        }
        return new Pic(size, size, ringed);
    }
}
