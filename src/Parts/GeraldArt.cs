using Triforge.Api;

namespace HyruleBelow;

/// Our own pixels for Gerald and the paper he leaves behind. He himself is the game's own Stalfos, taken as it runs.
internal static class GeraldArt
{
    private static uint C(int r, int g, int b) => GardenArt.C(r, g, b);
    private static readonly uint s_line = C(40, 24, 16), s_wood = C(168, 104, 48), s_light = C(216, 152, 80), s_paper = C(248, 240, 208), s_edge = C(200, 176, 128), s_ink = C(64, 40, 48), s_red = C(192, 48, 40);

    // his head is the upper twelve rows of him
    private const int HeadRows = 12;
    private static ModImage s_head, s_body;
    private static int s_top;

    /// His head, 16 x 12, and the rest of him under it. Null: the game has no picture.
    public static (ModImage Head, ModImage Body)? Him()
    {
        if (s_head == null && Game.Sprites[SpriteId.Stalfos].Pictures.Frame(0, 2)?.Image is { } all)
        {
            var px = all.GetPixels();
            s_top = Array.FindIndex(px, c => c >> 24 != 0) / all.Width;
            int last = Array.FindLastIndex(px, c => c >> 24 != 0) / all.Width;
            s_head = all.Crop(0, s_top, all.Width, HeadRows);
            s_body = all.Crop(0, s_top + HeadRows, all.Width, last + 1 - s_top - HeadRows);
        }
        return s_head == null ? null : (s_head, s_body);
    }

    /// All of him, for a portrait.
    public static ModImage Whole() => Him() is not { } him ? null : Kept("whole", () => new GardenArt.Pad(16, HeadRows + him.Body.Height).Put(him.Body, 0, HeadRows).Put(him.Head, 0, 0).Image());

    /// Two pictures of a broom, 18 x 18: swept to the left, and to the right.
    public static readonly ModImage[] Broom = [Sweep(false), Sweep(true)];

    private static ModImage Sweep(bool right)
    {
        var pad = new GardenArt.Pad(18, 18);
        for (int k = 0; k < 12; k++)
        {
            int x = 8 + (right ? k / 3 : -k / 3);
            pad.Box(x, k, 3, 1, s_line).Box(x + 1, k, 1, 1, s_light);
        }
        int at = right ? 9 : 2;
        pad.Box(at, 12, 7, 5, s_line);
        for (int k = 0; k < 5; k++)
        {
            pad.Box(at + 1 + k, 13, 1, 4, k % 2 == 0 ? C(232, 192, 88) : C(184, 136, 48));
        }
        return pad.Box(at + 1, 12, 5, 1, s_red).Image();
    }

    /// What is left of pots: the more, the higher (0 to 5).
    public static readonly ModImage[] Heap = Enumerable.Range(0, 6).Select(MakeHeap).ToArray();

    private static ModImage MakeHeap(int size)
    {
        var pad = new GardenArt.Pad(22, 14);
        var r = new Rng(3, size, 7);
        for (int k = 0; k < 5 + size * 5; k++)
        {
            int row = r.Below(3 + size * 2), half = 9 - row, x = 10 + r.Range(-half, half), y = 11 - row;
            pad.Box(x, y, 3, 3, s_line).Box(x, y, 2, 2, r.Chance(50) ? C(136, 168, 200) : C(88, 120, 160)).Box(x, y, 1, 1, C(208, 232, 248));
        }
        return pad.Image();
    }

    /// The hat of his holiday, and what a promotion hangs round one's neck.
    public static readonly ModImage Hat = new GardenArt.Pad(18, 7).Box(4, 0, 10, 5, s_line).Box(5, 1, 8, 3, C(240, 208, 112)).Box(5, 3, 8, 1, s_red).Box(0, 4, 18, 3, s_line).Box(1, 5, 16, 1, C(240, 208, 112)).Image();
    public static readonly ModImage Tie = new GardenArt.Pad(5, 9).Box(1, 0, 3, 2, s_line).Box(0, 2, 5, 6, s_line).Box(1, 8, 3, 1, s_line).Box(2, 0, 1, 2, s_red).Box(1, 2, 3, 6, s_red).Box(2, 3, 1, 1, C(248, 208, 72)).Box(2, 6, 1, 1, C(248, 208, 72)).Image();

    /// Words on a board on a stick. The stick is 9 long.
    public static ModImage Board(params string[] rows) => Kept("board" + string.Join("|", rows), () =>
    {
        var words = rows.Select(row => Ink(row)).ToArray();
        int w = words.Max(p => p.Width) + 8, h = rows.Length * 12 + 6;
        var pad = new GardenArt.Pad(w, h + 9).Box(w / 2 - 2, h, 4, 9, s_line).Box(w / 2 - 1, h, 2, 8, s_wood).Box(0, 0, w, h, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        for (int k = 0; k < rows.Length; k++)
        {
            pad.Put(words[k], w / 2 - words[k].Width / 2, 1 + k * 12);
        }
        return pad.Image();
    });

    /// A picture in a golden frame on an easel, 36 x 44; its plate says who.
    public static ModImage Portrait(ModImage of, string key) => Kept("portrait" + key, () =>
    {
        uint gold = C(232, 184, 72), dull = C(152, 104, 40);
        var pad = new GardenArt.Pad(36, 46).Box(5, 36, 4, 10, s_line).Box(6, 36, 2, 9, s_wood).Box(27, 36, 4, 10, s_line).Box(28, 36, 2, 9, s_wood).Box(0, 0, 36, 40, s_line).Box(1, 1, 34, 38, gold).Box(3, 3, 30, 34, dull)
            .Box(4, 4, 28, 28, C(64, 88, 136)).Box(4, 4, 28, 10, C(88, 120, 176));
        if (of != null)
        {
            var inside = new GardenArt.Pad(28, 28);
            inside.Put(of, 14 - of.Width / 2, 28 - Math.Min(28, of.Height));
            pad.Put(inside.Image(), 4, 4);
        }
        return pad.Box(9, 32, 18, 6, gold).Box(11, 34, 14, 1, s_line).Box(12, 36, 12, 1, dull).Image();
    });

    /// The one pot nobody has to feel bad about: 20 x 22, with a bow.
    public static readonly ModImage GiftPot = MakePot();

    private static ModImage MakePot()
    {
        uint blue = C(88, 128, 184), light = C(152, 192, 232), deep = C(48, 72, 128);
        return new GardenArt.Pad(20, 22).Round(10, 14, 9, 8, s_line).Round(10, 14, 8, 7, blue).Round(8, 12, 5, 4, light).Round(9, 13, 5, 4, blue).Box(5, 19, 10, 1, deep)
            .Box(4, 4, 12, 4, s_line).Box(5, 5, 10, 2, light).Box(9, 7, 3, 14, s_red).Box(1, 12, 18, 3, s_red).Box(1, 14, 18, 1, C(136, 24, 32))
            .Round(6, 4, 4, 3, s_line).Round(14, 4, 4, 3, s_line).Round(6, 4, 3, 2, s_red).Round(14, 4, 3, 2, s_red).Box(8, 2, 4, 5, s_line).Box(9, 3, 2, 3, C(248, 120, 104)).Image();
    }

    /// A shard in the air.
    public static readonly ModImage Shard = new GardenArt.Pad(4, 4).Box(0, 0, 4, 3, s_line).Box(0, 0, 3, 2, C(136, 168, 200)).Box(0, 0, 1, 1, C(208, 232, 248)).Image();

    /// A complaint as it lies on the floor, 14 x 12.
    public static readonly ModImage Note = new GardenArt.Pad(14, 12).Box(1, 0, 12, 12, s_line).Box(2, 1, 10, 10, s_paper).Box(9, 1, 3, 3, s_edge).Box(4, 3, 4, 1, s_ink).Box(4, 5, 6, 1, s_ink).Box(4, 7, 5, 1, s_ink).Box(2, 10, 10, 1, s_edge).Image();

    /// What somebody says, in one to three rows, with a small tail. White, because it is only air.
    public static ModImage Bubble(string text, bool below, int tail = 0, int wide = 150) => Kept((below ? "under" : "bubble") + (tail == 0 ? "" : tail) + (wide == 150 ? "" : wide) + text, () =>
    {
        var rows = Rows(text, wide);
        var words = rows.Select(row => Ink(row)).ToArray();
        int w = words.Max(p => p.Width) + 12, h = rows.Count * 13 + 7;
        uint white = C(252, 252, 252);
        int top = below ? 5 : 0;
        var pad = new GardenArt.Pad(w, h + 5).Box(1, top, w - 2, h, s_line).Box(0, top + 1, w, h - 2, s_line).Box(1, top + 1, w - 2, h - 2, white);
        for (int k = 0; k < 5; k++)
        {
            int y = below ? 5 - k : h - 1 + k;
            pad.Box(w / 2 + tail - 5 + k, y, 10 - 2 * k, 1, s_line).Box(w / 2 + tail - 4 + k, y, Math.Max(0, 8 - 2 * k), 1, white);
        }
        for (int k = 0; k < words.Length; k++)
        {
            pad.Put(words[k], w / 2 - words[k].Width / 2, top + 2 + k * 13);
        }
        return pad.Image();
    });

    /// A complaint to be read: who it is from stands at the right.
    public static ModImage Letter(string text, string from, string foot) => Kept("letter" + text, () =>
    {
        var rows = Rows(text, 186);
        const int w = 214;
        int h = 52 + rows.Count * 15;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        pad.Put(Ink("To the management", s_red), 12, 5).Box(12, 21, w - 24, 1, s_edge);
        var count = Ink(foot, C(160, 128, 96));
        pad.Put(count, w - 12 - count.Width, 5);
        for (int k = 0; k < rows.Count; k++)
        {
            pad.Put(Ink(rows[k]), 12, 25 + k * 15);
        }
        var name = Ink(from, C(88, 64, 136));
        return pad.Put(name, w - 14 - name.Width, h - 22).Image();
    });

    /// A form of the house: what it is, about whom, and what to do.
    public static ModImage Slip(string title, string count, string about, string text, string foot) => Kept("slip" + title + count + about + text + foot, () =>
    {
        var rows = Rows(text, 190);
        const int w = 214;
        int h = 64 + rows.Count * 15;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        var number = Ink(count, C(160, 128, 96));
        pad.Put(Ink(title, s_red), 12, 4).Put(number, w - 12 - number.Width, 4).Put(Ink(about, C(88, 64, 136)), 12, 19).Box(12, 35, w - 24, 1, s_edge);
        for (int k = 0; k < rows.Count; k++)
        {
            pad.Put(Ink(rows[k]), 12, 39 + k * 15);
        }
        var keys = Ink(foot, C(40, 120, 56));
        return pad.Put(keys, w - 12 - keys.Width, h - 20).Image();
    });

    /// He asks something: the answers one below the other, a red mark at the chosen one.
    public static ModImage Asks(string who, string what, IReadOnlyList<string> answers, int at) => Kept("asks" + at + what + answers[1], () =>
    {
        const int w = 176;
        int h = 46 + answers.Count * 16;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        pad.Put(Ink(who, C(88, 64, 136)), 12, 5).Put(Ink(what), 12, 20).Box(12, 36, w - 24, 1, s_edge);
        for (int k = 0; k < answers.Count; k++)
        {
            int y = 40 + k * 16;
            if (k == at)
            {
                pad.Box(12, y + 5, 2, 7, s_red).Box(14, y + 6, 2, 5, s_red).Box(16, y + 7, 2, 3, s_red);
            }
            pad.Put(Ink(answers[k], k == at ? s_red : s_ink), 24, y);
        }
        return pad.Image();
    });

    /// He would like something, and nobody is held up by it: a nod is a yes, a shake of the head a no; so far he has done each.
    public static ModImage Wish(string what, string yes, string no, int nods, int shakes) => Kept("wish" + nods + "/" + shakes + what, () =>
    {
        var rows = Rows(what, 186);
        const int w = 214;
        int h = 40 + rows.Count * 14;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        for (int k = 0; k < rows.Count; k++)
        {
            pad.Put(Ink(rows[k]), 12, 3 + k * 14);
        }
        int y = 6 + rows.Count * 14;
        pad.Box(12, y, w - 24, 1, s_edge).Put(Ink(yes), 12, y + 1).Put(Ink(no), 12, y + 15);
        for (int k = 0; k < 4; k++)
        {
            pad.Box(w - 46 + k * 9, y + 6, 7, 7, s_line).Box(w - 45 + k * 9, y + 7, 5, 5, k < nods ? C(88, 168, 72) : s_edge).Box(w - 46 + k * 9, y + 20, 7, 7, s_line).Box(w - 45 + k * 9, y + 21, 5, 5, k < shakes ? s_red : s_edge);
        }
        return pad.Image();
    });

    /// What he thinks of a fight: the grade is a red stamp.
    public static ModImage Review(string grade, string facts, string text, string foot)
    {
        var rows = Rows(text, 132);
        const int w = 152;
        int h = 60 + rows.Count * 13;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, s_edge).Box(2, 2, w - 4, h - 4, s_paper);
        pad.Put(Ink("Your fight", s_red), 9, 5).Put(Ink(facts), 9, 21).Box(9, 36, w - 18, 1, s_edge);
        var stamp = Ink(grade, s_red);
        pad.Box(w - 29, 5, 20, 19, s_red).Box(w - 27, 7, 16, 15, s_paper).Put(stamp, w - 19 - stamp.Width / 2, 7);
        for (int k = 0; k < rows.Count; k++)
        {
            pad.Put(Ink(rows[k]), 9, 38 + k * 13);
        }
        var name = Ink("-Gerald", C(88, 64, 136));
        return pad.Put(Ink(foot, C(40, 120, 56)), 9, h - 19).Put(name, w - 10 - name.Width, h - 19).Image();
    }

    // the game's letters without their dark edge, as if they were written
    internal static ModImage Ink(string text) => Ink(text, s_ink);

    internal static ModImage Ink(string text, uint color)
    {
        var words = Letters.Picture(text, 0xffffffff);
        return new ModImage(words.Width, words.Height, words.GetPixels().Select(c => c == 0xffffffff ? color : 0).ToArray());
    }

    public static List<string> Rows(string text, int widest)
    {
        var rows = new List<string>();
        string row = "";
        foreach (string word in text.Split(' '))
        {
            string longer = row == "" ? word : row + " " + word;
            if (row != "" && Letters.Picture(longer).Width > widest)
            {
                rows.Add(row);
                longer = word;
            }
            row = longer;
        }
        rows.Add(row);
        return rows;
    }

    private static readonly Dictionary<string, ModImage> s_kept = new();

    private static ModImage Kept(string key, Func<ModImage> make)
    {
        if (!s_kept.TryGetValue(key, out var image))
        {
            s_kept[key] = image = make();
        }
        return image;
    }
}
