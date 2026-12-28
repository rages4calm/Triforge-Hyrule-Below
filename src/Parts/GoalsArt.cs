using Triforge.Api;

namespace HyruleBelow;

/// A small picture of our own: for the room (ModImage) and for the view from above (its pixels).
internal sealed class Pic
{
    public readonly ModImage Image;
    public readonly uint[] Px;
    public readonly int W, H;

    public Pic(int w, int h, uint[] px)
    {
        (W, H, Px) = (w, h, px);
        Image = new ModImage(w, h, px);
    }
}

/// The pictures of the goals, all drawn by hand here: grille, sign, lamps, plates, block, key.
internal static class GoalsArt
{
    private static uint C(int rgb) => 0xff000000 | (uint)(rgb & 255) << 16 | (uint)(rgb & 0xff00) | (uint)(rgb >> 16 & 255);

    private static readonly Dictionary<char, uint> s_ink = new()
    {
        ['#'] = C(0x181410), ['d'] = C(0x4a4038), ['m'] = C(0x7c7064), ['l'] = C(0xb4a894), ['w'] = C(0xf8f0d8),
        ['b'] = C(0x5c3818), ['B'] = C(0x90602c), ['y'] = C(0xf8c838), ['o'] = C(0xe87820), ['r'] = C(0xc83028),
        ['g'] = C(0x48a048), ['G'] = C(0x2c6838), ['v'] = C(0x7048b8), ['k'] = C(0x302820),
    };

    /// The four gems of lamps that want an order.
    public static readonly uint[] Gems = [C(0xe84040), C(0x48a0f8), C(0x58c850), C(0xf8d840)];

    public static Pic Of(params string[] rows) => Of(rows, 0);

    public static Pic Of(string[] rows, uint gem)
    {
        int w = rows.Max(r => r.Length);
        var px = new uint[w * rows.Length];
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                px[y * w + x] = c == '*' ? gem == 0 ? s_ink['m'] : gem : s_ink.GetValueOrDefault(c);
            }
        }
        return new Pic(w, rows.Length, px);
    }

    private static readonly string[] s_lamp =
    [
        "                ",
        "                ",
        "                ",
        "                ",
        "   ##########   ",
        "  #llwwwwwlll#  ",
        " #lkkkkkkkkkkm# ",
        " #lmkkkkkkkkmd# ",
        "  #lmmmmmmmdd#  ",
        "   #lm****md#   ",
        "   #lm****md#   ",
        "    #lm**md#    ",
        "    #lmmmmd#    ",
        "   #llmmmmdd#   ",
        "  #lmmmmmmddd#  ",
        "  ############  ",
    ];

    public static readonly Pic[] Lamps = [Of(s_lamp), Of(s_lamp, Gems[0]), Of(s_lamp, Gems[1]), Of(s_lamp, Gems[2]), Of(s_lamp, Gems[3])];

    public static readonly Pic[] Flames =
    [
        Of("    r     ", "    rr    ", "   roo    ", "   rooor  ", "  rooyor  ", "  royyoor ", " rooywyor ", " royywyor ", " royywwyor", "  oyywyor ", "   ooyoo  "),
        Of("      r   ", "    rr    ", "    oor   ", "  r oor   ", "  rooyor  ", " rooyyor  ", " royyyoor ", " roywwyor ", "royywwyor ", " royywyo  ", "  ooyoo   "),
        Of("          ", "          ", "          ", "          ", "    r     ", "    ro    ", "   roor   ", "   royor  ", "  royyor  ", "  oywyor  ", "   ooo    "),
    ];

    /// Glass in the floor below: dark, and shining.
    public static readonly Pic[] Glass = [.. Gems.Select(g => Glassy(g, false))], Shining = [.. Gems.Select(g => Glassy(g, true))];

    private static Pic Glassy(uint gem, bool on)
    {
        int n = on ? 24 : 16;
        var px = new uint[n * n];
        float c = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float far = MathF.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (far < 5.6f)
                {
                    px[y * n + x] = on ? LandView.Mix(gem, 0xffffffff, (int)(200 * Math.Max(0, 1 - far / 5.6f))) | 0xff000000 : LandView.Mix(gem, s_ink['#'], 170) | 0xff000000;
                }
                else if (far < 7.6f)
                {
                    px[y * n + x] = on ? gem : s_ink['l'];
                }
                else if (on && far < 11.5f && (x + y) % 2 == 0)
                {
                    px[y * n + x] = gem;
                }
            }
        }
        return new Pic(n, n, px);
    }

    public static readonly Pic PlateUp = Of(
        " ############## ", "#wwwwwwwwwwwwwl#", "#wlllllllllllmd#", "#wl##########md#", "#wl#yyyyyyyyomd#", "#wl#yooooooobmd#", "#wl#yooooooobmd#", "#wl#yooooooobmd#",
        "#wl#yooooooobmd#", "#wl#yooooooobmd#", "#wl#yooooooobmd#", "#wl#obbbbbbbbmd#", "#wlmmmmmmmmmmmd#", "#lddddddddddddd#", "#dddddddddddddd#", " ############## ");

    public static readonly Pic PlateDown = Of(
        "                ", " ############## ", "#mmmmmmmmmmmmmd#", "#m############d#", "#m#bbbbbbbbbb#d#", "#m#bBBBBBBBBb#d#", "#m#bBBBBBBBBb#d#", "#m#bBBBBBBBBb#d#",
        "#m#bBBBBBBBBb#d#", "#m#bBBBBBBBBb#d#", "#m#bBBBBBBBBb#d#", "#m#bbbbbbbbbb#d#", "#m############d#", "#ddddddddddddddd", " ############## ", "                ");

    public static readonly Pic Block = Of(
        " ############## ", "#wwwwwwwwwwwwwl#", "#wllllllllllllm#", "#wlmmmmmmmmmmlm#", "#wlmddddddddwlm#", "#wlmdyyyyyydwlm#", "#wlmdyooooodwlm#", "#wlmdyooooodwlm#",
        "#wlmddddddddwlm#", "#wlmwwwwwwwwwlm#", "#wllllllllllllm#", "#lmmmmmmmmmmmmd#", "#mddddddddddddd#", "#mddddddddddddd#", "#dkkkkkkkkkkkkk#", " ############## ");

    public static readonly Pic Key = Of(
        "  #####  ", " #yywyo# ", " #y###o# ", " #y# #o# ", " #y###o# ", " #oyyoo# ", "  ##y##  ", "   #y#   ", "   #y### ", "   #yyo# ", "   #y### ", "   #yyo# ", "   ##### ");

    private static readonly Dictionary<Goal, string[]> s_icons = new()
    {
        [Goal.Foes] = ["  ######  ", " #wwwwww# ", "#wwwwwwww#", "#w##ww##w#", "#w#rww#rw#", "#wwwwwwww#", " #ww##ww# ", "  #wwww#  ", "  #w#w##  ", "   ####   "],
        [Goal.Switch] = ["          ", "    ##    ", "    ww    ", "    ww    ", "  wwwwww  ", "   wwww   ", "    ww    ", " ######## ", " #yyyyyo# ", " ######## "],
        [Goal.Lamps] = ["    r     ", "    or    ", "   ooo    ", "   oyor   ", "  oywyo   ", "   oyo    ", " ######## ", " #llllmm# ", "  #lmmd#  ", "   ####   "],
        [Goal.Key] = ["  ####    ", " #yyyo#   ", " #y##o#   ", " #y##o####", " #yooyyyyy", "  ######y#", "     #oo# ", "      ##  ", "          ", "          "],
        [Goal.Captain] = ["  ##  ##  ", " #yy##yy# ", "#ywyyyyoo#", "#yyyyyyoo#", " #dddddd# ", " #dr##rd# ", " #dddddd# ", "  #d##d#  ", "   ####   ", "          "],
        [Goal.Boss] = ["#   ##   #", "#o #yy# o#", "#yo#yy#oy#", "#yyyyyyyo#", "#yryyyyro#", "#yyyyyyoo#", " ######## ", "#ww#ww#ww#", " #  ##  # ", "          "],
        // (a cracked stone and two feet: the crumbling field. The other tricks have their own, see TrickArt.IconOf)
        [Goal.Trick] = ["  ##  ##  ", " #ww##ww# ", " #ww##ww# ", "  ##  ##  ", " ######## ", "#lllkllmm#", "#llkllmmd#", "#lklmkmmd#", "#mmddkddd#", " ######## "],
    };
    private static readonly string[] s_blockIcon = ["          ", " ######## ", " #wwwwwm# ", " #wllldm# ", " #wldddm# ", " #mmmmmd# ", " ######## ", "    ww    ", "  wwwwww  ", "   wwww   "];
    private static readonly string[] s_questionIcon = ["  #####   ", " #yyyyy#  ", "#yy###yy# ", " ##  #yy# ", "    #yy#  ", "   #yy#   ", "   #yy#   ", "    ##    ", "   #yy#   ", "    ##    "];
    private static readonly string[] s_echoIcon = ["  ####    ", " #vvvv#ww ", " #v##v#ww#", " #vvvv#www", "  #vv##ww ", " #vvvv#ww ", "  ####    ", " ######## ", " #yyyyyo# ", " ######## "];

    /// The sign at the wall: what to do as a picture, and a light for each thing to be done. gems: the lights' own colours.
    public static Pic Sign(Goal goal, Trick trick, bool block, bool echo, int count, int done, bool gems)
    {
        const int w = 28, h = 18;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool corner = x is 0 or w - 1 && y is 0 or h - 1;
                px[y * w + x] = corner ? 0 : x is 0 or w - 1 || y is 0 or h - 1 ? s_ink['#'] : y == 1 || x == 1 ? s_ink['l'] : y == h - 2 || x == w - 2 ? s_ink['b'] : x is 2 or w - 3 || y is 2 or h - 3 ? s_ink['B'] : s_ink['d'];
            }
        }
        var icon = Of(echo ? s_echoIcon : block ? s_blockIcon : goal == Goal.Trick && trick == Trick.None ? s_questionIcon : goal == Goal.Trick && TrickArt.IconOf(trick) is { } own ? own : s_icons[goal]);
        for (int i = 0; i < 100; i++)
        {
            if (icon.Px[i] != 0)
            {
                px[(4 + i / 10) * w + 4 + i % 10] = icon.Px[i];
            }
        }
        int rows = count > 4 ? 3 : 2;
        count = Math.Min(count, 6);
        for (int k = 0; k < count; k++)
        {
            int x = count <= 2 ? 18 : 16 + k % 2 * 5, y = count == 1 ? 7 : count == 2 ? 4 + k * 6 : 4 + k / 2 * (rows == 3 ? 4 : 6);
            for (int i = 0; i < 12; i++)
            {
                if (rows == 3 && i > 8)
                {
                    break;   // (three rows: only three lines each)
                }
                bool on = k < done;
                uint ink = on ? gems ? Gems[k] : s_ink['g'] : s_ink['#'];
                px[(y + i / 3) * w + x + i % 3] = on && i == 0 ? s_ink['w'] : ink;
            }
        }
        return new Pic(w, h, px);
    }

    public const int GateSteps = 10;

    /// The grille, 24 x 18, from shut (0) to gone up into the wall (GateSteps - 1).
    public static readonly Pic[] Gate = [.. Enumerable.Range(0, GateSteps).Select(GateAt)];

    private static Pic GateAt(int step)
    {
        const int w = 24, h = 18;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            int from = y + step * 2;
            for (int x = 0; x < w && from < h; x++)
            {
                int bar = (x + 1) % 6;   // four bars, 4 wide with their dark edges
                bool rung = from is 4 or 5 or 11 or 12;
                char c = bar == 0 ? '#' : bar == 1 ? 'l' : bar == 2 ? 'm' : bar == 3 ? '#' : rung ? from is 4 or 11 ? 'm' : 'd' : from is 6 or 13 ? '#' : ' ';
                if (rung && bar is 1 or 2 && from is 4 or 11)
                {
                    c = 'w';
                }
                if (from == h - 1)
                {
                    c = bar is 1 or 2 ? '#' : ' ';   // the points
                }
                if (from == h - 2 && c is 'l' or 'm')
                {
                    c = 'l';
                }
                px[y * w + x] = c == ' ' ? 0 : s_ink[c];
            }
        }
        return new Pic(w, h, px);
    }

    /// Link's picture as his own echo: violet, light.
    public static Pic Echo(ModImage image)
    {
        var px = image.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            uint c = px[i];
            if (c >> 24 != 0)
            {
                int light = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8);
                px[i] = LandView.Rgb(40 + light * 130 / 256, 24 + light * 110 / 256, 96 + light * 150 / 256) | 0xff000000;
            }
        }
        return new Pic(image.Width, image.Height, px);
    }
}
