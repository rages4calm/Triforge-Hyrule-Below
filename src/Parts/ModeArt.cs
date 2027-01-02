using Triforge.Api;

namespace HyruleBelow;

/// The small signs of the ways to climb: the same one on a new file's page, on the lift's display and on the hero's page.
/// Our own drawings, 9 x 9 dots; the picture is 11 x 11 with its dark edge.
internal static class ModeArt
{
    public const int Size = 11, Inside = Size - 2;

    // 0xAABBGGRR
    private const uint Edge = Pixels.Ink, Dusk = 0xff504840;

    private static readonly Dictionary<(Mode, bool, int), ModImage> s_pictures = new();

    // '+' light, '#' the colour itself, '-' its shade, 'o' dark, 'w' something else on it, '.' free
    private static (uint Light, uint Main, uint Shade, uint Dark, uint Other, string[] Rows) Of(Mode mode) => mode switch
    {
        Mode.Puzzles => (0xff90f0a0, 0xff50c058, 0xff308038, Edge, Edge,
        [
            "+++.+++..",
            "+#...#-..",
            "+##.##-..",
            "+######++",
            "+#######-",
            "+######--",
            "+#####-..",
            "+#####-..",
            "-------..",
        ]),
        Mode.Hard => (0xfff8f8f8, 0xffd0dce0, 0xff90a0a8, Edge, 0xff3038e8,
        [
            "..+++++..",
            ".+######.",
            "+#######-",
            "+oo###oo-",
            "+ow###wo-",
            "+###o###-",
            ".-##o##-.",
            "..#####..",
            "..#o#o#..",
        ]),
        Mode.Walk => (0xfff8d090, 0xffe09040, 0xffa85820, Edge, 0xffe0f0f8,
        [
            ".wwwww...",
            ".wwwww...",
            "..+##-...",
            "..+##-...",
            "..+##-...",
            "..+###+..",
            ".+######+",
            ".+######-",
            ".wwwwwwww",
        ]),
        Mode.OneBreath => (0xfff8b0e8, 0xffe060c0, 0xff983880, Edge, 0xffffffff,
        [
            ".........",
            ".+++.###.",
            "+###w####",
            "+##ww###-",
            "+###w###-",
            ".###w##-.",
            "..#www-..",
            "...##-...",
            "....-....",
        ]),
        // (a leaf of a calendar)
        Mode.Day => (0xffe0f4f8, 0xff40b0f8, 0xff88a8b8, Edge, 0xff3838d8,
        [
            ".-.....-.",
            "wwwwwwwww",
            "wwwwwwwww",
            "+++++++++",
            "+-+-+-+-+",
            "++++++###",
            "+-+-+-###",
            "++++++###",
            "---------",
        ]),
        // (a stop watch)
        Mode.Rush => (0xffe8f4f8, 0xff4878f8, 0xff3048b0, Edge, 0xff3838d8,
        [
            "...###...",
            "....#..#.",
            "..#####..",
            ".#++w++#.",
            "#+++w+++#",
            "#+++www+-",
            "#+++++++-",
            ".#+++++-.",
            "..#---...",
        ]),
        // (a hammer)
        Mode.Landlord => (0xfff8b8d8, 0xffe078a8, 0xff984868, Edge, 0xff4878b0,
        [
            "++++++#..",
            "+#######.",
            "+#######-",
            "+######--",
            "-----....",
            "..ww.....",
            "..ww.....",
            "..ww.....",
            "..ww.....",
        ]),
        // (a letter with a seal)
        Mode.Guest => (0xfff0f0b0, 0xffc8c858, 0xff888830, Edge, 0xff3838d8,
        [
            ".........",
            "+++++++++",
            "+-#####-+",
            "+#-###-#-",
            "+##-w-##-",
            "+##www##-",
            "+###w###-",
            "+#######-",
            "---------",
        ]),
        _ => (0xffa0e8f8, 0xff50b8e8, 0xff306898, Edge, Edge,
        [
            ".++.#.#-.",
            ".+#####-.",
            ".-------.",
            "..+###-..",
            "..+#o#-..",
            "..+###-..",
            "..+#o#-..",
            "..+ooo-..",
            ".+#ooo#-.",
        ]),
    };

    /// The colour of its own, for its name.
    public static uint Color(Mode mode) => Of(mode).Main;

    /// With its dark edge. light: how bright, in hundredths.
    public static ModImage Picture(Mode mode, int light = 100) => Make(mode, true, light);

    /// Without the edge, 9 x 9: for a dark plate.
    public static ModImage Bare(Mode mode) => Make(mode, false, 100);

    private static ModImage Make(Mode mode, bool edge, int light)
    {
        if (s_pictures.TryGetValue((mode, edge, light), out var known))
        {
            return known;
        }
        var (bright, main, shade, dark, other, rows) = Of(mode);
        uint At(int x, int y) => (uint)x >= Inside || (uint)y >= Inside ? 0 : rows[y][x] switch { '+' => bright, '#' => main, '-' => shade, 'o' => dark, 'w' => other, _ => 0 };
        int around = edge ? 1 : 0, size = Inside + 2 * around;
        var px = new uint[size * size];
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % size - around, y = i / size - around;
            uint c = At(x, y);
            if (c == 0 && edge && (At(x - 1, y) | At(x + 1, y) | At(x, y - 1) | At(x, y + 1)) != 0)
            {
                c = Edge;
            }
            px[i] = c == 0 || c == Edge || light >= 100 ? c : Numbers.Mix(Dusk, c, light / 100f);
        }
        return s_pictures[(mode, edge, light)] = new ModImage(size, size, px);
    }
}
