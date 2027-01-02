using Triforge.Api;

namespace HyruleBelow;

/// What one sees in Gerald's own window: his place out there, a desk, a telephone, and he behind it. His head is the game's own
/// Stalfos, taken as it runs; the rest is drawn here. 176 x 132 dots, shown larger by whole steps.
internal static class GeraldCallsArt
{
    public const int Wide = 176, High = 132;
    private const int Room = 86;

    /// A moment of a call. Words: what stands below, as far as it is typed. Lifted: he has the receiver at his head.
    public readonly record struct Moment(string Words, bool Lifted, bool Rings, int Beat, bool Blinks, bool Looks);

    private static uint C(int r, int g, int b) => GardenArt.C(r, g, b);
    private static readonly uint s_line = C(24, 18, 32), s_wall = C(58, 62, 96), s_stripe = C(66, 71, 108), s_rail = C(104, 76, 56), s_railLight = C(148, 110, 76), s_low = C(76, 56, 46),
        s_desk = C(152, 98, 54), s_deskLight = C(196, 136, 78), s_deskDark = C(104, 64, 38), s_paper = C(246, 238, 210), s_edge = C(200, 180, 136), s_red = C(196, 52, 44), s_redLight = C(236, 104, 84), s_redDark = C(128, 28, 32),
        s_brass = C(224, 176, 80), s_cream = C(250, 244, 222), s_grey = C(150, 150, 170), s_night = C(20, 24, 52);

    private static GardenArt.Pad s_room;
    private static ModImage s_face, s_chest;

    // a picture so many times as large
    private static ModImage Larger(ModImage of, int times)
    {
        var from = of.GetPixels();
        int w = of.Width * times;
        var px = new uint[w * of.Height * times];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = from[i / w / times * of.Width + i % w / times];
        }
        return new ModImage(w, of.Height * times, px);
    }

    // the place itself never changes: wall, window to the night, his notice board, his broom
    private static GardenArt.Pad Place()
    {
        if (s_room != null)
        {
            return s_room;
        }
        var pad = new GardenArt.Pad(Wide, Room).Box(0, 0, Wide, Room, s_wall);
        for (int x = 4; x < Wide; x += 12)
        {
            pad.Box(x, 0, 5, 58, s_stripe);
        }
        pad.Box(0, 56, Wide, 1, s_line).Box(0, 57, Wide, 4, s_rail).Box(0, 57, Wide, 1, s_railLight).Box(0, 61, Wide, Room, s_low);
        for (int x = 10; x < Wide; x += 22)
        {
            pad.Box(x, 62, 1, 30, s_line);
        }
        // a window with the tower in it, far away
        pad.Box(9, 8, 38, 36, s_line).Box(10, 9, 36, 34, s_rail).Box(10, 9, 36, 1, s_railLight).Box(12, 11, 32, 30, s_night);
        foreach (var (x, y) in new[] { (15, 14), (21, 19), (39, 13), (41, 24), (17, 27), (36, 18), (14, 34) })
        {
            pad.Box(x, y, 1, 1, s_cream);
        }
        for (int k = 0; k < 5; k++)
        {
            pad.Box(27 - k / 2, 16 + k * 5, 5 + k / 2 * 2, 5, k % 2 == 0 ? C(92, 88, 132) : C(78, 74, 118)).Box(28, 18 + k * 5, 1, 1, s_brass).Box(30, 18 + k * 5, 1, 1, k % 2 == 0 ? s_brass : s_night);
        }
        pad.Box(27, 11, 2, 30, s_rail).Box(12, 25, 32, 1, s_rail);
        pad.Px[16 * Wide + 29] = s_brass;
        // the board: he is the employee of the month. There is one employee.
        pad.Box(126, 7, 42, 31, s_line).Box(127, 8, 40, 29, s_railLight).Box(129, 10, 36, 25, C(188, 148, 98));
        pad.Box(132, 12, 13, 16, s_paper).Box(132, 27, 13, 1, s_edge).Box(138, 11, 2, 2, s_red).Box(134, 15, 9, 1, s_grey).Box(134, 18, 7, 1, s_grey).Box(134, 21, 8, 1, s_grey).Box(134, 24, 4, 1, s_red);
        pad.Box(149, 14, 12, 11, C(160, 200, 224)).Box(149, 24, 12, 1, C(112, 152, 184)).Box(154, 13, 2, 2, s_brass).Box(151, 17, 8, 1, s_night).Box(151, 20, 5, 1, s_night);
        // his broom has the day off
        pad.Box(112, 20, 2, 44, s_line).Box(113, 20, 2, 44, s_deskLight).Box(108, 60, 12, 4, s_line).Box(109, 61, 10, 12, s_brass).Box(108, 72, 12, 1, s_line);
        for (int x = 110; x < 119; x += 3)
        {
            pad.Box(x, 63, 1, 9, C(168, 120, 48));
        }
        return s_room = pad;
    }

    private static void Phone(GardenArt.Pad pad, int x, int y, bool lifted, int shake)
    {
        x += shake;
        pad.Box(x + 3, y + 8, 26, 14, s_line).Box(x + 1, y + 15, 30, 8, s_line).Box(x + 4, y + 9, 24, 12, s_red).Box(x + 2, y + 16, 28, 6, s_red).Box(x + 4, y + 9, 24, 1, s_redLight).Box(x + 2, y + 21, 28, 1, s_redDark);
        pad.Round(x + 16, y + 15, 6.5f, 6, s_line).Round(x + 16, y + 15, 5.5f, 5, s_cream).Round(x + 16, y + 15, 2, 2, s_redDark);
        foreach (var (dx, dy) in new[] { (12, 13), (15, 11), (18, 12), (20, 15), (18, 18), (13, 18) })
        {
            pad.Box(x + dx, y + dy, 1, 1, s_line);
        }
        pad.Box(x + 7, y + 5, 3, 5, s_line).Box(x + 22, y + 5, 3, 5, s_line);
        if (!lifted)
        {
            Receiver(pad, x, y - (shake != 0 ? 2 : 0));
        }
    }

    private static void Receiver(GardenArt.Pad pad, int x, int y) => pad.Box(x + 1, y + 1, 9, 7, s_line).Box(x + 22, y + 1, 9, 7, s_line).Box(x + 4, y, 24, 5, s_line)
        .Box(x + 2, y + 2, 7, 5, s_red).Box(x + 23, y + 2, 7, 5, s_red).Box(x + 5, y + 1, 22, 3, s_red).Box(x + 4, y + 1, 24, 1, s_redLight).Box(x + 2, y + 6, 7, 1, s_redDark).Box(x + 23, y + 6, 7, 1, s_redDark);

    /// All of it: rows of 176 dots.
    public static uint[] Draw(Moment now)
    {
        var pad = new GardenArt.Pad(Wide, High);
        Array.Copy(Place().Px, pad.Px, Wide * Room);
        if (s_face == null && GeraldArt.Him() is { } him)
        {
            (s_face, s_chest) = (Larger(him.Head, 3), Larger(him.Body, 3));
        }
        const int x = 62;
        int y = 12 + (now.Lifted && now.Beat % 2 == 1 ? 1 : 0), tilt = now.Lifted ? 2 : 0;
        if (s_face != null)
        {
            pad.Put(s_chest, x, 47).Put(s_face, x + tilt, y);
            // he is on duty: a tie, and the hat of the house
            pad.Box(x + 20, 50, 8, 4, s_line).Box(x + 21, 51, 6, 2, s_redLight).Box(x + 21, 54, 6, 14, s_line).Box(x + 22, 54, 4, 13, s_red).Box(x + 22, 54, 1, 13, s_redLight);
            pad.Box(x + 10 + tilt, y - 7, 28, 10, s_line).Box(x + 11 + tilt, y - 6, 26, 9, C(56, 72, 136)).Box(x + 11 + tilt, y - 6, 26, 1, C(104, 124, 192)).Box(x + 11 + tilt, y - 1, 26, 2, s_brass)
                .Box(x + 6 + tilt, y + 2, 36, 3, s_line).Box(x + 7 + tilt, y + 3, 34, 1, C(104, 124, 192)).Box(x + 22 + tilt, y - 5, 4, 3, s_brass);
        }
        // the desk, and what is on it
        pad.Box(0, 68, Wide, 1, s_line).Box(0, 69, Wide, 6, s_desk).Box(0, 69, Wide, 1, s_deskLight).Box(0, 75, Wide, 1, s_line).Box(0, 76, Wide, Room - 76, s_deskDark).Box(0, 76, Wide, 1, s_desk);
        pad.Box(14, 60, 22, 9, s_line).Box(15, 61, 20, 7, s_paper).Box(15, 64, 20, 1, s_edge).Box(15, 67, 20, 1, s_edge).Box(18, 57, 20, 4, s_line).Box(19, 58, 18, 3, s_cream);
        pad.Box(42, 61, 8, 8, s_line).Box(43, 62, 6, 6, s_cream).Box(50, 63, 3, 4, s_line).Box(50, 64, 2, 2, s_wall).Box(43, 62, 6, 1, C(96, 60, 40));
        for (int k = 0; k < 2; k++)
        {
            pad.Box(45 + k * 2 + now.Beat % 2, 57 - k * 3, 1, 3, s_grey);
        }
        // the one pot he likes: glued twice, and far from everybody's sword
        pad.Box(160, 68, 14, 1, s_deskDark).Round(167, 62, 7, 6, s_line).Round(167, 62, 6, 5, C(88, 128, 184)).Round(165, 60, 2.5f, 2, C(152, 192, 232)).Box(162, 54, 10, 4, s_line).Box(163, 55, 8, 2, C(120, 160, 208))
            .Box(168, 58, 1, 3, s_cream).Box(169, 61, 1, 3, s_cream).Box(168, 64, 1, 2, s_cream);
        Phone(pad, 122, 48, now.Lifted, now.Rings ? now.Beat % 2 * 2 - 1 : 0);
        if (now.Lifted)
        {
            // the receiver stands at the side of his head, its cord hangs down to the desk
            int rx = x + 46, ry = y + 4;
            pad.Box(rx + 1, ry + 6, 5, 20, s_line).Box(rx - 3, ry, 9, 8, s_line).Box(rx - 3, ry + 23, 9, 8, s_line).Box(rx + 2, ry + 2, 3, 27, s_red).Box(rx - 2, ry + 1, 7, 6, s_red).Box(rx - 2, ry + 24, 7, 6, s_red)
                .Box(rx + 4, ry + 2, 1, 27, s_redLight).Box(rx - 2, ry + 6, 7, 1, s_redDark).Box(rx - 2, ry + 29, 7, 1, s_redDark);
            // (three knuckles)
            pad.Box(rx - 1, ry + 12, 7, 9, s_line).Box(rx, ry + 13, 6, 2, s_cream).Box(rx, ry + 16, 6, 2, s_cream).Box(rx, ry + 19, 6, 1, s_cream);
            for (int k = 0; k < 16; k++)
            {
                int cx = rx + 4 + k * (125 - rx - 4) / 15, cy = ry + 31 + (int)(9 * MathF.Sin(k / 15f * MathF.PI)) + (64 - ry - 31) * k / 15;
                pad.Box(cx, cy, 2, 2, k % 2 == 0 ? s_line : s_redDark);
            }
        }
        if (now.Rings)
        {
            for (int k = 0; k < 3; k++)
            {
                int far = 3 + k * 4 + now.Beat % 2 * 2;
                pad.Box(120 - far, 46 - k * 3, 3, 1, s_brass).Box(120 - far, 47 - k * 3, 1, 3, s_brass).Box(153 + far, 46 - k * 3, 3, 1, s_brass).Box(155 + far, 47 - k * 3, 1, 3, s_brass);
            }
        }
        if (now.Blinks && s_face != null)
        {
            pad.Box(x + 27 + tilt, y + 24, 9, 6, C(181, 148, 255));   // (he is seen from the side: one eye)
        }
        // below: what he says
        pad.Box(0, Room, Wide, High - Room, s_line).Box(0, Room, Wide, 1, s_brass);
        int row = 0;
        foreach (string line in GeraldArt.Rows(now.Words ?? "", Wide - 16))
        {
            if (line != "" && row < 3)
            {
                pad.Put(Letters.Picture(line, s_cream), 8, Room + 2 + row++ * 13);
            }
        }
        return pad.Px;
    }

    /// The same for a window of that size: as large as it fits by a whole number, in the middle, dark around it.
    public static uint[] Fit(uint[] px, int width, int height)
    {
        int times = Math.Max(1, Math.Min(width / Wide, height / High)), left = (width - Wide * times) / 2, top = (height - High * times) / 2;
        var all = new uint[width * height];
        for (int y = 0; y < height; y++)
        {
            int py = y - top;
            for (int x = 0; x < width; x++)
            {
                int pxl = x - left;
                all[y * width + x] = pxl >= 0 && py >= 0 && pxl < Wide * times && py < High * times ? px[py / times * Wide + pxl / times] : s_line;
            }
        }
        return all;
    }

    /// He looks round the right edge of the picture: his head, twice as large and turned to us, with the hat.
    public static ModImage Peeks()
    {
        if (s_peek == null && GeraldArt.Him() is { } him)
        {
            var head = Larger(him.Head, 2);
            var from = head.GetPixels();
            for (int y = 0; y < head.Height; y++)
            {
                Array.Reverse(from, y * head.Width, head.Width);
            }
            s_peek = new GardenArt.Pad(head.Width, head.Height + 6).Put(new ModImage(head.Width, head.Height, from), 0, 6)
                .Box(7, 0, 19, 7, s_line).Box(8, 1, 17, 5, C(56, 72, 136)).Box(8, 1, 17, 1, C(104, 124, 192)).Box(8, 4, 17, 1, s_brass).Box(4, 6, 25, 3, s_line).Box(5, 7, 23, 1, C(104, 124, 192)).Image();
        }
        return s_peek;
    }

    private static ModImage s_peek;

    /// His fingers at the edge, 8 x 20.
    public static readonly ModImage Fingers = new GardenArt.Pad(10, 20).Box(0, 0, 10, 6, s_line).Box(1, 1, 9, 4, s_cream).Box(0, 7, 10, 6, s_line).Box(1, 8, 9, 4, s_cream).Box(0, 14, 10, 6, s_line).Box(1, 15, 9, 4, s_cream)
        .Box(5, 1, 1, 4, s_edge).Box(5, 8, 1, 4, s_edge).Box(5, 15, 1, 4, s_edge).Image();
}
