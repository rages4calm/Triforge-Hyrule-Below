using Triforge.Api;

namespace HyruleBelow;

/// Pictures for the floor he plays several times: marks, plates, bars, the clock, his earlier selves. All drawn here.
internal static class RepeatArt
{
    private static uint C(int r, int g, int b) => 0xff000000 | (uint)b << 16 | (uint)g << 8 | (uint)r;

    private static readonly uint s_line = C(24, 20, 28), s_stone = C(120, 116, 128), s_dark = C(72, 68, 84), s_light = C(190, 186, 196);

    /// Each take has a colour: its mark on the floor, its self, whatever he holds.
    public static readonly uint[] Colors = [C(96, 176, 255), C(255, 150, 96), C(120, 232, 148)];

    public static uint Of(int take) => Colors[take % Colors.Length];

    // ---- a little man inlaid into the floor: he begins here

    private static readonly string[] s_man =
    [
        "  ####  ",
        " #oooo# ",
        " #oooo# ",
        "  #oo#  ",
        " #oooo# ",
        "#oooooo#",
        "#oooooo#",
        " #oooo# ",
        " #o##o# ",
        " #o##o# ",
        " ##  ## ",
    ];

    private static readonly Dictionary<(int, int, int), Pic> s_marks = new();

    /// 20 x 20. state: 0 not yet his turn, 1 he begins here, 2 somebody already did. beat: 0 or 1.
    public static Pic Mark(int take, int state, int beat)
    {
        if (!s_marks.TryGetValue((take, state, beat), out var pic))
        {
            uint own = Of(take), dim = Numbers.Mix(own, s_dark, .62f);
            var pad = new GardenArt.Pad(20, 20).Round(10, 10, 10, 10, s_line).Round(10, 10, 9, 9, state == 0 ? s_dark : Numbers.Mix(own, s_line, state == 1 && beat == 0 ? .1f : .35f))
                .Round(10, 10, 7.4f, 7.4f, s_line).Round(10, 10, 6.8f, 6.8f, C(52, 48, 62));
            for (int y = 0; y < s_man.Length; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    if (s_man[y][x] == 'o')
                    {
                        pad.Box(6 + x, 5 + y, 1, 1, state == 0 ? dim : state == 1 ? beat == 0 ? Numbers.Mix(own, 0xffffffff, .4f) : own : Numbers.Mix(own, 0xffffffff, .15f));
                    }
                }
            }
            s_marks[(take, state, beat)] = pic = new Pic(20, 20, pad.Px);
        }
        return pic;
    }

    // ---- plates: a little man on them too, and the colour of whoever holds it round him

    private static readonly Dictionary<(int, bool), Pic> s_plates = new();

    /// 20 x 20. holder: the take of whoever stands on it, -1: nobody; lever: bars somewhere hang on it.
    public static Pic Plate(int holder, bool lever)
    {
        if (!s_plates.TryGetValue((holder, lever), out var pic))
        {
            bool down = holder >= 0;
            uint brass = C(216, 164, 64), shine = C(252, 224, 136), wood = C(132, 88, 32), own = down ? Of(holder) : 0;
            var pad = new GardenArt.Pad(20, 20).Box(1, 0, 18, 20, s_line).Box(0, 1, 20, 18, s_line);
            if (down)
            {
                pad.Box(1, 1, 18, 18, s_dark).Box(2, 2, 16, 16, own).Box(3, 3, 14, 14, s_line).Box(4, 4, 12, 12, wood);
            }
            else
            {
                pad.Box(1, 1, 18, 17, s_light).Box(2, 2, 17, 16, s_stone).Box(1, 17, 18, 2, s_dark).Box(3, 3, 14, 13, s_line).Box(4, 4, 12, 11, brass).Box(4, 4, 12, 1, shine).Box(4, 4, 1, 11, shine).Box(4, 14, 12, 1, wood);
            }
            for (int y = 0; y < s_man.Length; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    if (s_man[y][x] == 'o' && y is > 0 and < 11)
                    {
                        pad.Box(6 + x, (down ? 5 : 4) + y, 1, 1, down ? Numbers.Mix(own, 0xffffffff, .35f) : lever ? C(40, 104, 72) : C(112, 68, 20));
                    }
                }
            }
            if (lever)
            {
                // four green studs: the same as on the bars
                foreach (var (x, y) in new[] { (1, 1), (17, 1), (1, 17), (17, 17) })
                {
                    pad.Box(x - 1, y - 1, 4, 4, s_line).Box(x, y, 2, 2, Stud).Box(x, y, 1, 1, C(200, 255, 216));
                }
            }
            s_plates[(holder, lever)] = pic = new Pic(20, 20, pad.Px);
        }
        return pic;
    }

    private static readonly uint Stud = C(72, 208, 120);

    // ---- bars right across a way

    /// How high they stand over the floor.
    public const int BarsHigh = 12;

    private static readonly Dictionary<(int, int, int), Pic> s_bars = new();

    /// wide, deep: in tiles; up: 0 (only their sockets are left) to BarsHigh. Its first BarsHigh rows are over the ground.
    public static Pic Bars(int wide, int deep, int up)
    {
        if (s_bars.TryGetValue((wide, deep, up), out var known))
        {
            return known;
        }
        int w = wide * 8, h = deep * 8 + BarsHigh;
        var pad = new GardenArt.Pad(w, h);
        void Post(int x, int foot)
        {
            pad.Box(x - 1, foot - 1, 5, 3, s_line).Box(x, foot, 3, 1, s_dark);
            if (up <= 0)
            {
                return;
            }
            pad.Box(x - 1, foot - up, 5, up + 1, s_line).Box(x, foot - up, 1, up, s_light).Box(x + 1, foot - up, 1, up, s_stone).Box(x + 2, foot - up, 1, up, s_dark);
            pad.Box(x, foot - up - 2, 3, 2, s_line).Box(x + 1, foot - up - 1, 1, 1, s_light);
        }
        if (wide > deep)
        {
            // from left to right: posts side by side and a rail with green studs
            int foot = BarsHigh + deep * 8 - 5;
            pad.Box(0, foot - 1, w, 4, s_line).Box(0, foot, w, 2, s_dark).Box(0, foot, w, 1, s_stone);
            for (int x = 2; x < w - 2; x += 6)
            {
                Post(x, foot);
            }
            if (up > 5)
            {
                int rail = foot - up + 3;
                pad.Box(0, rail - 1, w, 4, s_line).Box(0, rail, w, 2, s_stone).Box(0, rail, w, 1, s_light);
                for (int x = 5; x < w - 3; x += 12)
                {
                    pad.Box(x - 1, rail - 1, 4, 4, s_line).Box(x, rail, 2, 2, Stud).Box(x, rail, 1, 1, C(200, 255, 216));
                }
            }
        }
        else
        {
            // from the back to the front: one behind the other
            int x = w / 2 - 2;
            pad.Box(x - 2, BarsHigh, 7, deep * 8, s_line).Box(x - 1, BarsHigh, 5, deep * 8, s_dark).Box(x - 1, BarsHigh, 1, deep * 8, s_stone);
            for (int y = BarsHigh + 3; y < h; y += 7)
            {
                Post(x, y);
                if (up > 5 && y / 7 % 2 == 0)
                {
                    pad.Box(x - 1, y - up + 2, 5, 4, s_line).Box(x, y - up + 3, 3, 2, Stud).Box(x, y - up + 3, 1, 1, C(200, 255, 216));
                }
            }
        }
        return s_bars[(wide, deep, up)] = new Pic(w, h, pad.Px);
    }

    // ---- the clock, for the picture's lower left corner

    public const int ClockWidth = 61, ClockHeight = 19;
    private static readonly Dictionary<(int, int, int, bool), ModImage> s_clocks = new();

    /// left: frames of the take that are left; take: which one it is, of so many.
    public static ModImage Clock(int left, int take, int takes, bool hurries)
    {
        int second = (left + 59) / 60, pie = left * 24 / Again.Length;
        if (s_clocks.TryGetValue((second * 32 + pie, take, takes, hurries), out var known))
        {
            return known;
        }
        if (s_clocks.Count > 200)
        {
            s_clocks.Clear();
        }
        var px = Pixels.Plate(ClockWidth, ClockHeight, 0xff281810);
        uint own = Of(take);
        for (int y = -7; y <= 7; y++)
        {
            for (int x = -7; x <= 7; x++)
            {
                int far = x * x + y * y;
                if (far > 50)
                {
                    continue;
                }
                // (what is left of the half minute: from the hand round to twelve)
                float part = MathF.Atan2(-x, y) / MathF.Tau + .5f;
                px[(9 + y) * ClockWidth + 11 + x] = far > 36 ? Pixels.Rim : (1 - part) * 24 <= pie && pie > 0 ? own : 0xff402818;
            }
        }
        string text = second.ToString();
        Pixels.Digits(px, ClockWidth, text, 34 - text.Length * 6, 6, left < 300 ? Numbers.Red : hurries ? Numbers.White : Pixels.Amber);
        for (int k = 0; k < takes; k++)
        {
            int x = ClockWidth - 5 - (takes - k) * 7;
            for (int i = 0; i < 36; i++)
            {
                int a = i % 6, b = i / 6;
                bool rim = a is 0 or 5 || b is 0 or 5;
                if (a is 0 or 5 && b is 0 or 5)
                {
                    continue;
                }
                px[(7 + b) * ClockWidth + x + a] = rim ? Pixels.Ink : k <= take ? k == take ? Numbers.Mix(Of(k), 0xffffffff, .45f) : Of(k) : 0xff402818;
            }
        }
        return s_clocks[(second * 32 + pie, take, takes, hurries)] = new ModImage(ClockWidth, ClockHeight, px);
    }

    // ---- his earlier selves

    /// One of his pictures in a take's colour, with a thin light round it; its place from his own.
    public sealed record Look(ModImage Image, int X, int Y, PictureStyle Style, PictureStyle Faint);

    private static readonly LinkLook s_link = new() { ShowsSword = true, ShowsShield = true };
    private static readonly Dictionary<(ActorPicture, int), Look> s_looks = new();

    public static Look Self(int take, BodyPose pose, int step, Facing facing)
    {
        if (s_link.Picture(pose, step, facing) is not { } picture)
        {
            return null;
        }
        if (s_looks.TryGetValue((picture, take), out var known))
        {
            return known;
        }
        if (s_looks.Count > 400)
        {
            s_looks.Clear();
        }
        var image = picture.Image;
        int w = image.Width, h = image.Height, wide = w + 2;
        var px = image.GetPixels();
        var to = new uint[wide * (h + 2)];
        uint own = Of(take), deep = Numbers.Mix(own, C(16, 16, 48), .78f), rim = Numbers.Mix(own, 0xffffffff, .45f);
        bool On(int x, int y) => (uint)x < w && (uint)y < h && px[y * w + x] >> 24 != 0;
        for (int y = -1; y <= h; y++)
        {
            for (int x = -1; x <= w; x++)
            {
                int i = (y + 1) * wide + x + 1;
                if (On(x, y))
                {
                    uint c = px[y * w + x];
                    float light = ((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29) / 65280f;
                    uint tint = light < .5f ? Numbers.Mix(deep, own, light * 2) : Numbers.Mix(own, 0xffffffff, (light - .5f) * 1.5f);
                    to[i] = Numbers.Mix(tint, c, .32f);   // (a little of his own colours: one still sees his face)
                }
                else if (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1))
                {
                    to[i] = rim;
                }
            }
        }
        int foot = 25 - picture.OffsetY;
        return s_looks[(picture, take)] = new Look(new ModImage(wide, h + 2, to), picture.OffsetX - 1, picture.OffsetY - 1,
            new PictureStyle { Opacity = .84, Stands = true, FootY = foot }, new PictureStyle { Opacity = .34, Stands = true, FootY = foot });
    }

    private static readonly Dictionary<(int, uint), ModImage> s_numbers = new();

    /// The take's number, for over a self's head.
    /// own: the colour of the player whose self it is; 0: there is only one.
    public static ModImage Number(int take, uint own = 0)
    {
        if (!s_numbers.TryGetValue((take, own), out var image))
        {
            var px = new uint[7 * 9];
            for (int k = 0; k < 9; k++)
            {
                if (k != 4)
                {
                    Pixels.Small(px, 7, (take + 1).ToString(), 2 + k % 3 - 1, 2 + k / 3 - 1, s_line);
                }
            }
            Pixels.Small(px, 7, (take + 1).ToString(), 2, 2, own != 0 ? own : Numbers.Mix(Of(take), 0xffffffff, .3f));
            s_numbers[(take, own)] = image = new ModImage(7, 9, px);
        }
        return image;
    }

    // ---- what one self throws at another

    private static readonly string[] s_boot =
    [
        "            ",
        "  ######    ",
        "  #wwww#    ",
        "  #boob#    ",
        "  #boob#    ",
        "  #boob###  ",
        "  #boooobb# ",
        "  #boooooob#",
        "  #bbbbbbbb#",
        "  ##########",
        "            ",
        "            ",
    ];

    /// A boot, 12 x 12, in four turns.
    public static readonly ModImage[] Boots = [.. Enumerable.Range(0, 4).Select(Boot)];

    private static ModImage Boot(int turn)
    {
        var px = new uint[144];
        for (int i = 0; i < 144; i++)
        {
            int x = i % 12, y = i / 12;
            var (a, b) = turn switch { 0 => (x, y), 1 => (y, 11 - x), 2 => (11 - x, 11 - y), _ => (11 - y, x) };
            px[i] = s_boot[b][a] switch { '#' => s_line, 'w' => C(248, 236, 208), 'b' => C(112, 64, 32), 'o' => C(176, 108, 56), _ => 0 };
        }
        return new ModImage(12, 12, px);
    }

    /// Where it will come down: a ring that closes. age: 0 to 1.
    public static ModImage Target(float age)
    {
        int step = Math.Clamp((int)(age * 7), 0, 7);
        if (!s_targets.TryGetValue(step, out var image))
        {
            var px = new uint[28 * 20];
            float r = 13 - step;
            for (int i = 0; i < px.Length; i++)
            {
                float dx = i % 28 + .5f - 14, dy = (i / 28 + .5f - 10) * 1.4f, far = MathF.Sqrt(dx * dx + dy * dy);
                px[i] = MathF.Abs(far - r) < 1.1f ? C(255, 88, 72) : far < r - 1 && far > r - 2.4f ? C(96, 16, 24) : far < 1.6f ? C(255, 88, 72) : 0;
            }
            s_targets[step] = image = new ModImage(28, 20, px);
        }
        return image;
    }

    private static readonly Dictionary<int, ModImage> s_targets = new();

    /// The round shadow under whatever flies.
    public static readonly ModImage Shade = new GardenArt.Pad(10, 5).Round(5, 2.5f, 5, 2.5f, C(28, 24, 36)).Image();
}
