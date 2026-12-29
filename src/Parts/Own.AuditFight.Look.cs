using Triforge.Api;

namespace HyruleBelow;

/// How Count Taxula and his papers look. He himself and all that flies are drawings (OwnArt); what lies on the floor (the
/// receipt, the clock, the red line, the shadows of his copies) is written into one sheet as large as the platform.
internal sealed partial class AuditFight
{
    private const int SheetX = 96, SheetY = 208, Wide = 320, Tall = 256;
    private const uint Red = 0xff3038f0, DarkRed = 0xff28108c, Paper = 0xffecf8fc, Grey = 0xff98848c, Ink = 0xff341c1e, Brass = 0xff3894d0, Pale = 0xff90e8ff;   // 0xAABBGGRR

    private static readonly uint[] s_sheet = new uint[Wide * Tall];
    private static readonly bool[] s_floor = new bool[Wide / 8 * (Tall / 8)];
    private static readonly Dictionary<string, ModImage> s_papers = new();
    private static readonly SpriteId[] s_rupees = [SpriteId.GreenRupee, SpriteId.BlueRupee, SpriteId.RedRupee];

    private static OwnArt Man => OwnArt.Of("audit_count");
    private OwnArt Now => OwnArt.Of(Size switch { 0 => "audit_count", 1 => "audit_round", _ => "audit_fat" });
    private OwnArt NowBat => OwnArt.Of(Size == 2 ? "audit_bat_fat" : "audit_bat_round", 8);
    private static OwnArt Bat => OwnArt.Of("audit_bat");
    private static OwnArt Paperbat => OwnArt.Of("audit_bill");

    protected override void Paint(Floor floor)
    {
        int clock = Tower.Now.Frame;
        Array.Clear(s_sheet);
        for (int k = 0; k < s_floor.Length; k++)
        {
            s_floor[k] = FightTools.IsFloor(floor, SheetX + k % (Wide / 8) * 8, SheetY + k / (Wide / 8) * 8);
        }
        bool written = false;
        if (Dying)
        {
            End(floor, clock);
        }
        else
        {
            written |= Hand();
            written |= RedLines();
            written |= Receipt(floor, clock);
            written |= Target(clock);
            Himself(floor, clock, ref written);
            Strip(floor, Age, _does == Does.Reads ? 0 : _does == Does.Watches && Age < 40 ? 80 : -1);
        }
        if (written)
        {
            Tower.Now.View.Things.Add(new(s_sheet, Wide, Tall, SheetX, SheetY, 0, 1, 0, 0) { Soft = true });
        }
        Papers(floor, clock);
        Money(floor, clock);
    }

    // ---- he

    private void Himself(Floor floor, int clock, ref bool written)
    {
        bool white = Hurt > 19;
        switch (_does)
        {
            case Does.Stands:
                written |= Four(floor, clock);
                return;
            case Does.Goes:
                Man.Draw(floor, "gone", Age, X, Y, 0, _flip);
                return;
            case Does.Rises or Does.Hangs or Does.Falls:
                NowBat.Draw(floor, _does == Does.Rises ? "fly" : "drop", Age, X, Y, Z, foot: Y + 6);
                return;
            case Does.Comes when Age < ComesAt:
                Man.Draw(floor, "gone", Age, X, Y, 0, _flip);
                return;
            case Does.Comes:
                for (int k = 0; k < 5; k++)
                {
                    float way = Age * .2f + k * MathF.Tau / 5, wide = Math.Max(3, 22 - Math.Abs(Age - 31));
                    Bat.Draw(floor, "fly", Age * 2 + k * 5, X + wide * MathF.Cos(way), Y + wide * .5f * MathF.Sin(way), 14 + k * 9);
                }
                return;
            case Does.Darts:
                for (int k = 0; k < 6; k++)
                {
                    float back = k * 9 - 12, side = 7 * MathF.Sin(Age * .5f + k * 2);
                    Bat.Draw(floor, "fly", Age * 2 + k * 5, X - _dx * back - _dy * side, Y - _dy * back + _dx * side, 6 + k % 3 * 5);
                }
                return;
        }
        var (tag, age) = Hurt > 0 ? ("hurt", 24 - Hurt)
            : _filed > 0 ? ("file", 36 - _filed)
            : _guards > 0 && Size == 0 ? ("guard", 26 - _guards)
            : _does switch
            {
                Does.Reads => ("read", Age),
                Does.Watches when Age < 44 => ("point", Age),
                Does.Whips when Age < Rolled + 20 => ("whip", Age),
                Does.Sends when _sent < 4 || Age % Beat is >= 52 and < 78 => ("throw", Math.Max(0, Age % Beat - 36)),
                Does.Woe => ("woe", Age),
                Does.Takes when Age < 50 => ("point", Age),
                Does.Takes => ("take", Age),
                Does.Lands => ("land", Age),
                Does.Pants => ("tired", Age),
                Does.Aims => ("point", Age),
                _ => ("idle", clock),
            };
        Now.Draw(floor, tag, age, X, Y, 0, _flip && Size == 0, white);
    }

    // four of him: the paper ones have a shadow, he has none
    private bool Four(Floor floor, int clock)
    {
        if (Age < Opens)
        {
            float t = Age / (float)Opens;
            t = t * t * (3 - 2 * t);
            foreach (var copy in _copies)
            {
                for (int k = 0; k < 2; k++)
                {
                    float swing = (1 - t) * 14 * MathF.Sin(Age * .3f + k * 3);
                    Bat.Draw(floor, "fly", Age * 2 + k * 6, copy.FromX + (copy.X - copy.FromX) * t + swing, copy.FromY + (copy.Y - copy.FromY) * t, 34 - 16 * k * (1 - t) + 8 * k, foot: 999);
                }
            }
            return false;
        }
        for (int k = 0; k < _copies.Count; k++)
        {
            var copy = _copies[k];
            if (copy.Gone)
            {
                continue;
            }
            bool leaves = Age > _lasts - 40 && Hits == 0;
            var (tag, age) = k == 0 && Hurt > 0 ? ("hurt", 24 - Hurt) : leaves ? ("point", Age - _lasts + 40) : ("idle", clock);
            if (k > 0)
            {
                Shade(tag, age, copy);
            }
            Man.Draw(floor, tag, age, copy.X, copy.Y, 0, copy.Flip, k == 0 && Hurt > 19);
        }
        return true;
    }

    // a long shadow to the right, as the lamps of the platform would throw it
    private static void Shade(string tag, int age, Copy copy)
    {
        var px = Man.Pixels(tag, age);
        int w = Man.Width, h = Man.Height;
        for (int down = 0; down < 30; down++)
        {
            int row = h - 3 - (int)(down * 2.7f);
            if (row < 0)
            {
                break;
            }
            for (int x = 0; x < w; x++)
            {
                if (px[row * w + (copy.Flip ? w - 1 - x : x)] >> 24 != 0)
                {
                    Dot(copy.X - w / 2f + x + down * 1.1f, copy.Y + down - 1, 0xac180c14);
                }
            }
        }
    }

    // where he will come down
    private bool Target(int clock)
    {
        if (_does is not (Does.Rises or Does.Hangs or Does.Falls))
        {
            return false;
        }
        var (wide, high) = Ring;
        bool sure = _does != Does.Rises;
        uint color = sure ? clock / 4 % 2 == 0 ? Red : 0xff6088ff : 0x803038f0;
        for (int k = 0; k < 240; k++)
        {
            float way = k * MathF.Tau / 240;
            if (sure || k % 20 < 12)
            {
                for (int thick = 0; thick < 3; thick++)
                {
                    Dot(X + (wide - thick) * MathF.Cos(way), Y + (high - thick) * MathF.Sin(way), color);
                }
            }
        }
        OwnArt.Of("audit_tax").Lie("mark", sure ? clock * 2 : 0, X, Y, sure ? 230 : 110);
        return true;
    }

    // the receipt he reads from, with everything he has read so far
    private void Strip(Floor floor, int age, int later)
    {
        if (later < 0 || _printed.Count == 0 || Size > 0)
        {
            return;
        }
        int shown = Math.Min(24 + 8 * _printed.Count, (age + later) * 2);
        var paper = Written(["AUDIT", .. _printed], Math.Max(6, shown));
        int side = _flip ? -1 : 1;
        Game.Graphics.DrawWorldInFront(paper, 0, Machine.KeepIn(floor.ToWorldX((int)X + side * 52) - paper.Width / 2, paper.Width), floor.ToWorldY((int)Y - 70), 3);
    }

    // ---- on the floor

    private static void Dot(float x, float y, uint color)
    {
        int px = (int)x - SheetX, py = (int)y - SheetY;
        if ((uint)px < Wide && (uint)py < Tall && s_floor[py / 8 * (Wide / 8) + px / 8])
        {
            s_sheet[py * Wide + px] = color;
        }
    }

    private bool Hand()
    {
        if (_handAge == 0)
        {
            return false;
        }
        bool waits = _handAge < HandWaits;
        // the dial
        int drawn = Math.Min(360, _handAge * 9);
        for (int k = 0; k < drawn * 3; k++)
        {
            float way = k * MathF.Tau / 1080 - MathF.PI / 2;
            Dot(X + 100 * MathF.Cos(way), Y + 100 * MathF.Sin(way), 0xc0341c1e);
            Dot(X + 102 * MathF.Cos(way), Y + 102 * MathF.Sin(way), 0xb03894d0);
        }
        for (int hour = 0; hour < 12 && hour * 30 < drawn; hour++)
        {
            float way = hour * MathF.Tau / 12 - MathF.PI / 2, dx = MathF.Cos(way), dy = MathF.Sin(way);
            for (float far = hour % 3 == 0 ? 82 : 90; far < 98; far += .5f)
            {
                for (float side = -2; side <= 2; side += .5f)
                {
                    Dot(X + dx * far - dy * side, Y + dy * far + dx * side, 0xd0341c1e);
                }
            }
        }
        // what the hand has just passed, and the hand
        for (int late = waits ? 0 : 14; late > 0; late--)
        {
            float way = _hand - _handSign * late * .014f, dx = MathF.Cos(way), dy = MathF.Sin(way);
            for (float far = 16; far < 210; far += .8f)
            {
                Dot(X + dx * far, Y + dy * far, (uint)(84 - late * 5) << 24 | 0x3038f0);
            }
        }
        float hx = MathF.Cos(_hand), hy = MathF.Sin(_hand);
        bool pale = waits && _handAge / 6 % 2 == 0;
        for (float far = 12; far < 210; far += .5f)
        {
            float half = far is > 84 and < 104 ? 9 - (far - 84) * .33f : 3.6f;   // (an arrow's head at the hours)
            for (float side = -half; side <= half; side += .5f)
            {
                bool rim = Math.Abs(side) > half - 1.2f;
                Dot(X + hx * far - hy * side, Y + hy * far + hx * side, rim ? DarkRed : pale ? 0xff90a0ff : side < 0 ? 0xff6c78ff : Red);
            }
        }
        return true;
    }

    private bool RedLines()
    {
        foreach (var line in _lines)
        {
            bool waits = line.Age < LineWaits, on = !waits || line.Age / 6 % 2 == 0;
            for (int y = SheetY; y < SheetY + Tall; y++)
            {
                int off = Math.Abs(y - line.GapY);
                if (off < Gap)
                {
                    // the gap has a friendly edge
                    for (int x = -5; x <= 5 && off > Gap - 3; x++)
                    {
                        Dot(line.X + x, y, 0xff68e078);
                    }
                    continue;
                }
                for (int x = -9; x <= 9; x++)
                {
                    int far = Math.Abs(x);
                    uint color = far <= 1 ? 0 : far <= 4 ? on ? far == 3 ? 0xffb0b8ff : Red : 0x803038f0 : (uint)Math.Max(0, 90 - far * 9) << 24 | 0x3038f0;
                    if (color != 0)
                    {
                        Dot(line.X + x, y, color);
                    }
                }
                // minus, minus, minus
                if (y % 16 < 2)
                {
                    for (int x = 6; x < 13; x++)
                    {
                        Dot(line.X - Math.Sign(line.Dx) * x, y, Red);
                    }
                }
            }
        }
        return _lines.Count > 0;
    }

    private bool Receipt(Floor floor, int clock)
    {
        if (_does != Does.Whips || Reaches <= 0)
        {
            return false;
        }
        for (float along = 16; along < Reaches; along += .5f)
        {
            var (x, y) = OnTheReceipt(along, _whip);
            var (nx, ny) = OnTheReceipt(along + 1, _whip);
            float dx = nx - x, dy = ny - y, far = Math.Max(.01f, MathF.Sqrt(dx * dx + dy * dy));
            (dx, dy) = (dx / far, dy / far);
            int row = (int)along;
            float stamp = Math.Abs((along - FirstStamp + StampStep * 8) % StampStep);
            bool red = Math.Min(stamp, StampStep - stamp) < 7 && along > FirstStamp - 8 && Age > Unrolled - 10;
            for (float side = -8; side <= 8; side += .5f)
            {
                float off = Math.Abs(side);
                uint color = off > 7 ? Ink : red && off < 6 ? Age > Glows && Age / 5 % 2 == 0 ? Pale : Red : row % 6 < 1 && side > -5 && side < (row / 6 % 3 - 1) * 2 + 3 ? Grey : off > 6 ? 0xffc4ccd4 : Paper;
                Dot(x - dy * side, y + dx * side, color);
            }
        }
        if (Age is > Burning and < Rolled)
        {
            for (int k = 0; k < Stamps; k++)
            {
                var (x, y) = OnTheReceipt(FirstStamp + k * StampStep, _whip);
                if (FightTools.IsFloor(floor, x, y))
                {
                    OwnArt.Of("audit_fire").Draw(floor, "burn", clock + k * 7, x, y + 5);
                }
            }
        }
        return true;
    }

    // ---- what flies

    private void Papers(Floor floor, int clock)
    {
        if (_voidAge is > 0 and < 56)
        {
            foreach (var (x, y) in _voids)
            {
                OwnArt.Of("audit_void").Lie("mark", clock, x + 16, y + 16, 220);
            }
        }
        foreach (var bill in _bills)
        {
            BossArt.Shadow(floor, bill.X, bill.Y + 6, 16, 6);
            Paperbat.Draw(floor, "fly", bill.Age * 2, bill.X, bill.Y + 14, bill.Z, foot: bill.Y + 10);
        }
        foreach (var gift in _gifts)
        {
            if (gift.Age < Marked)
            {
                OwnArt.Of("audit_tax").Lie("mark", gift.Age, gift.X, gift.Y - 2, 120 + gift.Age * 2);
                float high = (Marked - gift.Age) * (Marked - gift.Age) * .16f;
                if (high < 190)
                {
                    OwnArt.Of("audit_gift", 3).Draw(floor, "fall", 0, gift.X, gift.Y + 6, high);
                }
                continue;
            }
            bool bursts = gift.Age >= Marked + 32;
            OwnArt.Of("audit_gift", 3).Draw(floor, bursts ? "burst" : "land", gift.Age - (bursts ? Marked + 32 : Marked), gift.X, gift.Y + 6);
        }
        foreach (var form in _forms)
        {
            BossArt.Shadow(floor, form.X, form.Y + 14, 34, 7);
            OwnArt.Of("audit_form").Over(floor, "fly", form.Age * 2, form.X, form.Y);
            // (nobody has struck the wrong one the last time: now it is marked as every teacher marks it)
            var sum = Sum($"{form.A}+{form.B}={form.Says}", form.IsWrong && _missed > 1);
            Game.Graphics.DrawWorldInFront(sum, 0, floor.ToWorldX((int)MathF.Round(form.X)) - sum.Width / 2, floor.ToWorldY((int)MathF.Round(form.Y)) - 2, 3);
        }
    }

    private void Money(Floor floor, int clock)
    {
        foreach (var coin in _coins)
        {
            if (Game.Sprites[s_rupees[coin.Kind]].Pictures.Frame(0) is not { } look)
            {
                continue;
            }
            // (it blinks before he takes it back)
            if (!coin.Back && _does == Does.Pants && _lasts - Age < 40 && clock / 4 % 2 == 0)
            {
                continue;
            }
            if (!coin.Back)
            {
                BossArt.Shadow(floor, coin.X, coin.Y + 1, 9, 4);
            }
            Game.Graphics.DrawWorldStanding(look.Image, 0, floor.ToWorldX((int)coin.X - look.Image.Width / 2), floor.ToWorldY((int)(coin.Y - coin.Z) - look.Image.Height + 2), floor.ToWorldY((int)coin.Y + (coin.Back ? 40 : 0)));
        }
    }

    // ---- his end

    private void End(Floor floor, int clock)
    {
        var loop = OwnArt.Of("audit_loop", 4);
        if (Age is >= 44 and < 184)
        {
            var (tag, age) = Age < 64 ? ("open", Age - 44) : Age < 168 ? ("stay", Age) : ("shut", Age - 168);
            loop.Draw(floor, tag, age, _loopX, _loopY, foot: _loopY - 8);
        }
        if (Age < 80)
        {
            Man.Draw(floor, "woe", Age, X, Y, 0, _flip, Age < 5);
            _flip = _loopX < X;
        }
        else if (Age < 166)
        {
            Man.Draw(floor, "sucked", Math.Max(0, Age - 140), X, Y, Z, _flip, foot: _loopY + 4);
        }
        if (Age is >= 76 and < 116)
        {
            // his case goes before him
            float t = (Age - 76) / 40f;
            OwnArt.Of("audit_case").Draw(floor, "shut", 0, _fromX + (_loopX - _fromX) * t * t, _fromY + (_loopY - _fromY) * t, 40 * MathF.Sin(t * 2.6f), foot: _loopY + 6);
        }
        if (Age is > 6 and < 90)
        {
            var paper = Written(["AUDIT", .. _printed, "TOTAL 0"], (Age - 6) * 2);
            Game.Graphics.DrawWorldInFront(paper, 0, Machine.KeepIn(floor.ToWorldX((int)_fromX + (_loopX < _fromX ? 58 : -58)) - paper.Width / 2, paper.Width), floor.ToWorldY((int)_fromY - 70), 3);
        }
        if (Age >= 168)
        {
            // the refund comes down like a leaf
            float t = Math.Min(1, (Age - 168) / 62f);
            var (lx, ly) = FightTools.Feet(floor);
            OwnArt.Of("audit_slip").Over(floor, "fall", Age * 2, lx + (1 - t) * 34 * MathF.Sin(t * 11), ly - 122 + 92 * t);
        }
    }

    // ---- letters: small ones for the receipt (3 x 5), larger ones for the sums (5 x 7)

    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:";
    private static readonly int[] s_small =
    [
        0b010101111101101, 0b110101110101110, 0b011100100100011, 0b110101101101110, 0b111100110100111, 0b111100110100100, 0b011100101101011, 0b101101111101101, 0b111010010010111, 0b001001001101010,
        0b101101110101101, 0b100100100100111, 0b101111111101101, 0b110101101101101, 0b010101101101010, 0b110101110100100, 0b010101101110011, 0b110101110101101, 0b011100010001110, 0b111010010010010,
        0b101101101101111, 0b101101101101010, 0b101101111111101, 0b101101010101101, 0b101101010010010, 0b111001010100111,
        0b111101101101111, 0b010110010010111, 0b110001010100111, 0b110001010001110, 0b101101111001001, 0b111100110001110, 0b011100111101111, 0b111001010010010, 0b111101111101111, 0b111101111001110,
        0b000010000010000,
    ];
    private static readonly string[] s_large =
    [
        ".###.#...##...##...##...##...#.###.", "..#...##....#....#....#....#...###.", ".###.#...#....#...#...#...#...#####", "####.....#....#.###.....#....#####.", "...#...##..#.#.#..#.#####...#....#.", "######....####.....#....##...#.###.", ".###.#....####.#...##...##...#.###.", "#####....#...#...#...#....#....#...", ".###.#...##...#.###.#...##...#.###.", ".###.#...##...#.####....#....#.###.",
    ];

    // the receipt as far as it has run out
    private static ModImage Written(IReadOnlyList<string> lines, int most)
    {
        const int w = 58, tall = 84;   // (empty below: so it is in front of him)
        int h = Math.Min(Math.Min(most, 10 + 8 * lines.Count), tall);
        string key = h + string.Join("|", lines);
        if (s_papers.TryGetValue(key, out var known))
        {
            return known;
        }
        if (s_papers.Count > 400)
        {
            s_papers.Clear();
        }
        var px = new uint[w * tall];
        for (int k = 0; k < w * h; k++)
        {
            int x = k % w, y = k / w;
            bool torn = y >= h - 3 && (x + (h - y)) % 6 < 3 - (h - y) + 1;   // (the edge where it was torn off)
            px[k] = torn ? 0 : x is 0 or w - 1 || y == 0 ? Ink : x == w - 2 ? 0xffc4ccd4 : Paper;
        }
        for (int line = 0; line < lines.Count; line++)
        {
            int cut = lines[line].LastIndexOf(' ');
            string name = cut < 0 ? lines[line] : lines[line][..cut], number = cut < 0 ? "" : lines[line][(cut + 1)..];
            uint color = line == 0 ? Ink : line == lines.Count - 1 ? Red : Grey;
            Small(name, line == 0 ? (w - name.Length * 4) / 2 : 4, color);
            Small(number, w - 4 - number.Length * 4, color);

            void Small(string text, int x0, uint ink)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    int bits = Letters.IndexOf(text[i]) is >= 0 and var at ? s_small[at] : 0;
                    for (int b = 0; b < 15; b++)
                    {
                        int y = 4 + line * 8 + b / 3;
                        if ((bits >> 14 - b & 1) != 0 && y < h - 3)
                        {
                            px[y * w + x0 + i * 4 + b % 3] = ink;
                        }
                    }
                }
            }
        }
        return s_papers[key] = new ModImage(w, tall, px);
    }

    private static ModImage Sum(string text, bool marked)
    {
        string key = (marked ? "~" : "") + text;
        if (s_papers.TryGetValue(key, out var known))
        {
            return known;
        }
        int w = text.Length * 7;
        const int h = 24;   // (empty below: among our pictures the one with the lower edge is in front)
        var px = new uint[w * h];
        for (int i = 0; i < text.Length; i++)
        {
            string look = text[i] switch { '+' => ".......#....#..#####..#....#.......", '=' => "..........#####.....#####..........", _ => s_large[text[i] - '0'] };
            for (int b = 0; b < 35; b++)
            {
                if (look[b] == '#')
                {
                    px[b / 5 * w + i * 7 + 1 + b % 5] = Ink;
                }
            }
        }
        for (int x = 0; marked && x < w; x++)
        {
            px[(8 + (x / 2 % 2 == 0 ? 0 : 1)) * w + x] = Red;
            px[(9 + (x / 2 % 2 == 0 ? 0 : 1)) * w + x] = Red;
        }
        return s_papers[key] = new ModImage(w, h, px);
    }
}
