using Triforge.Api;

namespace HyruleBelow;

/// The pictures of the floors without light: the candlesticks, the candle on Link's hat, eyes. All of them drawn here.
internal static class LightsOutArt
{
    private static uint C(int rgb) => 0xff000000 | (uint)(rgb & 255) << 16 | (uint)(rgb & 0xff00) | (uint)(rgb >> 16 & 255);

    private static readonly Dictionary<char, uint> s_ink = new()
    {
        ['#'] = C(0x181018), ['g'] = C(0xd8a048), ['G'] = C(0x906028), ['d'] = C(0x583818), ['w'] = C(0xf8f0d8), ['W'] = C(0xc8b898), ['k'] = C(0x302830),
        ['y'] = C(0xfff8b0), ['o'] = C(0xf8a030), ['r'] = C(0xe05018), ['e'] = C(0xffe060), ['E'] = C(0xf05028), ['s'] = C(0x8890a8),
    };

    private static Pic Of(params string[] rows)
    {
        int w = rows[0].Length;
        var px = new uint[w * rows.Length];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = s_ink.GetValueOrDefault(rows[i / w][i % w]);
        }
        return new Pic(w, rows.Length, px);
    }

    /// Three candles on an iron foot; its foot stands on the last two rows of tiles.
    public static readonly Pic Stand = Of(
        ".......kk.......",
        ".......ww.......",
        "..kk...wW...kk..",
        "..ww...wW...ww..",
        "..wW...wW...wW..",
        "..wW...wW...wW..",
        ".#gG#.#gG#.#gG#.",
        ".#gG#..##..#gG#.",
        ".#dg##.gG.##gd#.",
        "..#dggggGGGGd#..",
        "...##ddgGdd##...",
        ".....##gG##.....",
        "......#gG#......",
        "......#gG#......",
        "......#gG#......",
        ".....##gG##.....",
        "...##ggGGGG##...",
        "..#gggGGGGGGG#..",
        "..#dddddddddd#..",
        "...##########...");

    /// Where its three flames stand (the tip of each wick); the middle one burns longest.
    public static readonly (int X, int Y)[] Wicks = [(8, 1), (3, 3), (13, 3)];

    public static readonly Pic[] Flames =
    [
        Of("..y..", ".yo..", ".yyo.", "oyyo.", ".ryr."),
        Of("..y..", "..oy.", ".oyy.", ".oyyo", ".ryr."),
        Of(".....", "..y..", ".oyo.", ".oyo.", "..r.."),
    ];

    /// What is on his hat.
    public static readonly Pic Candle = Of(
        ".kk.",
        ".ww.",
        ".wW.",
        ".wW.",
        "gwWG",
        ".GG.");

    /// A pair of eyes in the dark: open, half shut, looking to a side.
    public static readonly Pic[] Eyes =
    [
        Of("EE...EE", "EeE.EeE", "EEE.EEE", ".E...E."),
        Of(".......", "EE...EE", "EeE.EeE", "......."),
        Of(".......", ".......", "EEE.EEE", "......."),
    ];
}
