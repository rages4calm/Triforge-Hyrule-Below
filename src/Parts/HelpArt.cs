using Triforge.Api;

namespace HyruleBelow;

/// The small pictures that say how a boss is beaten, without a word: all drawn here, each with a dark edge, so that it is seen
/// on every floor.
internal static class HelpArt
{
    private static uint C(int r, int g, int b) => GardenArt.C(r, g, b);
    private static readonly uint s_line = C(26, 16, 34), s_white = C(255, 252, 240), s_gold = C(255, 212, 72), s_deep = C(214, 132, 32), s_steel = C(176, 196, 220), s_dark = C(92, 108, 140),
        s_red = C(224, 56, 48), s_green = C(88, 208, 96), s_leaf = C(40, 136, 72);

    // one letter for each colour
    private static ModImage Read(params string[] rows)
    {
        var px = new uint[rows[0].Length * rows.Length];
        for (int k = 0; k < px.Length; k++)
        {
            px[k] = rows[k / rows[0].Length][k % rows[0].Length] switch
            {
                '#' => s_line, 'w' => s_white, 'g' => s_gold, 'o' => s_deep, 's' => s_steel, 'd' => s_dark, 'r' => s_red, 'n' => s_green, 'l' => s_leaf, _ => 0u,
            };
        }
        return new ModImage(rows[0].Length, rows.Length, px);
    }

    /// Here: it points down, its tip is the middle of its last row.
    public static readonly ModImage Arrow = Read(
        "...#######...",
        "...#wwggo#...",
        "...#wwggo#...",
        "...#wwggo#...",
        "...#wwggo#...",
        "####wwggo####",
        "#wwwwwggggoo#",
        ".#wwwwgggoo#.",
        "..#wwwggoo#..",
        "...#wwgoo#...",
        "....#wgo#....",
        ".....#g#.....",
        "......#......");

    /// A sword, its tip up; it is turned about the middle of its grip.
    public static readonly ModImage Sword = Read(
        ".....#.....",
        "....#w#....",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        "...#wws#...",
        ".###wws###.",
        "#gggggggoo#",
        ".#########.",
        "....#r#....",
        "....#r#....",
        "....#r#....",
        "...#ggo#...",
        "....###....");

    /// Shut.
    public static readonly ModImage Lock = Read(
        "...######...",
        "..#wwwwww#..",
        ".#www##www#.",
        ".#ww#..#ww#.",
        ".#ww#..#ww#.",
        ".#ww#..#ww#.",
        "############",
        "#ggggggggoo#",
        "#gggg##ggoo#",
        "#ggg####goo#",
        "#gggg##ggoo#",
        "#gggg##goo##",
        "#ooooooooo#.",
        ".#########..");

    /// A left foot on its way up; the right one is the same turned over.
    public static readonly ModImage Foot = Read(
        "..###..",
        ".#www#.",
        "#wwwww#",
        "#wwwww#",
        "#wwwww#",
        ".#www#.",
        ".#####.",
        ".#www#.",
        ".#www#.",
        "..###..");

    /// A blow that did nothing.
    public static readonly ModImage Nothing = Read(
        ".##........##.",
        "#ww#......#ws#",
        "#www#....#wss#",
        ".#www#..#wss#.",
        "..#www##wss#..",
        "...#wwwwss#...",
        "....#wwss#....",
        "....#wwsd#....",
        "...#wwssdd#...",
        "..#wss##sdd#..",
        ".#wss#..#sdd#.",
        "#wss#....#sdd#",
        "#ss#......#dd#",
        ".##........##.");

    /// Yes, like that. (He is not wounded by it yet.)
    public static readonly ModImage Right = Read(
        "............##.",
        "...........#wn#",
        "..........#wnn#",
        ".........#wnn#.",
        ".##.....#wnn#..",
        "#wn#...#wnn#...",
        "#wnn#.#wnnl#...",
        ".#wnn#wnnl#....",
        "..#wnnnnl#.....",
        "...#wnnl#......",
        "....#nl#.......",
        ".....##........");

    /// Wait.
    public static readonly ModImage Glass = Read(
        "###########",
        "#ggggggggo#",
        "###########",
        ".#w.....s#.",
        ".#woooo.s#.",
        ".##woo.s##.",
        "..##o.s##..",
        "...##o##...",
        "..#w.o.s#..",
        ".#w..o..s#.",
        ".#w.ooo.s#.",
        ".#woooo#s#.",
        "###########",
        "#ggggggggo#",
        "###########");

    /// One spot of a way through the air.
    public static readonly ModImage Spot = Read(
        ".##.",
        "#ww#",
        "#wg#",
        ".##.");

    /// This way: it points up.
    public static readonly ModImage Chevron = Read(
        "......#......",
        ".....#w#.....",
        "....#www#....",
        "...#wwwgg#...",
        "..#wwwgggg#..",
        ".#wwwg#gggg#.",
        "#wwwg#.#gggg#",
        "#wwg#...#ggg#",
        "#wg#.....#gg#",
        "###.......###");

    /// A place to stand on, flat on the floor.
    public static readonly ModImage Ring = Hoop(34, 18);

    private static ModImage Hoop(int w, int h)
    {
        var px = new uint[w * h];
        for (int k = 0; k < px.Length; k++)
        {
            float dx = (k % w + .5f - w / 2f) / (w / 2f), dy = (k / w + .5f - h / 2f) / (h / 2f), far = MathF.Sqrt(dx * dx + dy * dy);
            px[k] = far is > 1 or < .58f ? 0 : far is > .93f or < .66f ? s_line : k / w < h / 2 ? s_white : s_gold;
        }
        return new ModImage(w, h, px);
    }

    /// The way of a cut from its beginning (up) to its end (right), about the middle: brighter towards the end.
    public static readonly ModImage Slash = Sweep();

    private static ModImage Sweep()
    {
        const int size = 48;
        var px = new uint[size * size];
        for (int k = 0; k < px.Length; k++)
        {
            float dx = k % size + .5f - size / 2f, dy = k / size + .5f - size / 2f, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dx, -dy) / (MathF.PI / 2);
            if (turn is > 0 and < 1 && far < 23 && far > 23 - 9 * turn)
            {
                px[k] = (uint)(220 * turn) << 24 | s_white & 0xffffff;
            }
        }
        return new ModImage(size, size, px);
    }

    /// A blow that counted: three pictures of one star that goes out.
    public static readonly ModImage[] Star = [Rays(11, .30f), Rays(19, .24f), Rays(25, .13f)];

    private static ModImage Rays(int size, float thick)
    {
        var px = new uint[size * size];
        bool In(float x, float y, float more)
        {
            float far = MathF.Sqrt(x * x + y * y), turn = MathF.Atan2(y, x) * 4 / MathF.PI, off = MathF.Abs(turn - MathF.Round(turn)) * far * .8f, reach = (MathF.Round(turn) % 2 == 0 ? 1 : .72f) * (size / 2f - 1);
            return far <= reach + more && off <= thick * (reach - far) + more;
        }
        for (int k = 0; k < px.Length; k++)
        {
            float x = k % size - size / 2, y = k / size - size / 2;
            px[k] = In(x, y, 0) ? x * x + y * y < size ? s_white : s_gold : In(x, y, 1) ? s_line : 0;
        }
        return new ModImage(size, size, px);
    }

    private static readonly Dictionary<int, ModImage> s_numbers = new();

    /// A number in a golden circle, for the steps of a page.
    public static ModImage Number(int number)
    {
        if (!s_numbers.TryGetValue(number, out var picture))
        {
            var digit = Numbers.Words(number.ToString(), s_white);
            s_numbers[number] = picture = new GardenArt.Pad(13, 13).Round(6.5f, 6.5f, 6.5f, 6.5f, s_line).Round(6.5f, 6.5f, 5.5f, 5.5f, s_red).Put(digit, 7 - digit.Width / 2, 7 - digit.Height / 2).Image();
        }
        return picture;
    }
}
