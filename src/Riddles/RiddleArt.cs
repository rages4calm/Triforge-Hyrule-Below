using Triforge.Api;

namespace HyruleBelow;

/// The pictures of the riddles: slabs, legs, eyes, paper, drawn here; creatures come from the player's own game.
internal static class RiddleArt
{
    public static uint C(int rgb) => 0xff000000 | (uint)(rgb & 255) << 16 | (uint)(rgb & 0xff00) | (uint)(rgb >> 16 & 255);

    private static uint Mix(uint a, uint b, float part)
    {
        uint One(int s) => (uint)((a >> s & 255) * (1 - part) + (b >> s & 255) * part) << s;
        return 0xff000000 | One(0) | One(8) | One(16);
    }

    public static Pic Of(GardenArt.Pad pad) => new(pad.W, pad.H, pad.Px);

    public static Pic Plain(int w, int h, int rgb) => new(w, h, Enumerable.Repeat(C(rgb), w * h).ToArray());

    private static readonly Dictionary<(int, int, int, bool, string), Pic> s_slabs = new();

    /// A stone slab in a colour: raised, or pressed down; with a word on it.
    public static Pic Slab(int w, int h, int rgb, bool down = false, string word = null)
    {
        if (!s_slabs.TryGetValue((w, h, rgb, down, word), out var pic))
        {
            uint face = C(rgb), dark = Mix(face, C(0x100818), .72f), low = Mix(face, C(0x100818), down ? .1f : .34f), high = Mix(face, C(0xffffff), down ? 0 : .42f);
            var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, dark).Box(0, 1, w, h - 2, dark).Box(1, 1, w - 2, h - 2, low).Box(1, 1, w - 3, h - 3, high).Box(2, 2, w - 4, h - 4, down ? Mix(face, C(0x100818), .25f) : face);
            if (word != null)
            {
                var words = Numbers.Words(word, Numbers.White);
                pad.Put(words, (w - words.Width + 1) / 2, (h - words.Height) / 2 + (down ? 1 : 0));
            }
            s_slabs[(w, h, rgb, down, word)] = pic = Of(pad);
        }
        return pic;
    }

    // ---- creatures

    private static readonly Dictionary<(SpriteId, int, int, bool), Pic> s_looks = new();

    /// A creature of the player's own game. direction: 0 right, 1 left, 2 down, 3 up (as the game counts a soldier's).
    public static Pic Creature(SpriteId id, int frame = 0, int direction = 0, bool flip = false)
    {
        if (!s_looks.TryGetValue((id, frame, direction, flip), out var pic))
        {
            try
            {
                var image = Game.Sprites[id].Pictures.Frame(frame, direction).Image;
                if (flip)
                {
                    image = image.Crop(0, 0, image.Width, image.Height, flipX: true);
                }
                pic = new Pic(image.Width, image.Height, image.GetPixels());
            }
            catch (Exception e)
            {
                Tower.Say($"no picture of {id} {frame} {direction}: {e.Message}");
                pic = Slab(14, 16, 0x908878);
            }
            s_looks[(id, frame, direction, flip)] = pic;
        }
        return pic;
    }

    public static Pic Chicken(int beat, bool right) => Creature(SpriteId.Cucco, beat & 1, 0, right);

    private static readonly Dictionary<Pic, Pic> s_flat = new();

    /// The same lying on its side.
    public static Pic Lying(Pic pic)
    {
        if (!s_flat.TryGetValue(pic, out var flat))
        {
            var px = new uint[pic.Px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                px[i % pic.W * pic.H + pic.H - 1 - i / pic.W] = pic.Px[i];
            }
            s_flat[pic] = flat = new Pic(pic.H, pic.W, px);
        }
        return flat;
    }

    public static readonly Pic Shadow = Of(new GardenArt.Pad(14, 6).Round(7, 3, 7, 3, C(0x282420)));
    public static readonly Pic Feather = new(4, 2, [C(0xfafaff), C(0xfafaff), C(0xfafaff), C(0xfafaff), 0, C(0xc4bee2), C(0xc4bee2), 0]);

    // ---- the plate that runs: 18 x 16 with eyes, and its legs under it

    private static readonly uint s_line = C(0x201810), s_gold = C(0xf0b838), s_shine = C(0xfff0a8), s_brown = C(0x9c6420), s_white = C(0xffffff);

    public static readonly Pic[] Runner = [.. Enumerable.Range(0, 5).Select(MakeRunner)];   // 0 as if nothing were, 1 looks, 2 afraid, 3 tired, 4 caught

    private static Pic MakeRunner(int mood)
    {
        var pad = new GardenArt.Pad(18, 14).Box(1, 0, 16, 14, s_line).Box(0, 1, 18, 12, s_line).Box(1, 1, 16, 12, s_brown).Box(1, 1, 16, mood == 4 ? 11 : 9, s_gold).Box(2, 1, 14, 1, s_shine);
        switch (mood)
        {
            case 1:
                pad.Box(4, 4, 4, 4, s_white).Box(10, 4, 4, 4, s_white).Box(6, 5, 2, 2, s_line).Box(12, 5, 2, 2, s_line);
                break;
            case 2:
                pad.Box(3, 2, 5, 6, s_white).Box(10, 2, 5, 6, s_white).Box(5, 4, 1, 2, s_line).Box(12, 4, 1, 2, s_line).Box(7, 9, 4, 2, s_line);
                break;
            case 3:
                pad.Box(4, 5, 4, 1, s_line).Box(10, 5, 4, 1, s_line).Box(7, 8, 4, 3, s_line).Box(8, 9, 2, 2, C(0xe05048));
                break;
            case 4:
                pad.Box(4, 4, 1, 1, s_line).Box(6, 4, 1, 1, s_line).Box(5, 5, 1, 1, s_line).Box(4, 6, 1, 1, s_line).Box(6, 6, 1, 1, s_line)
                    .Box(11, 4, 1, 1, s_line).Box(13, 4, 1, 1, s_line).Box(12, 5, 1, 1, s_line).Box(11, 6, 1, 1, s_line).Box(13, 6, 1, 1, s_line).Box(6, 9, 6, 1, s_line);
                break;
        }
        return Of(pad);
    }

    public static readonly Pic[] Legs =
    [
        Of(new GardenArt.Pad(12, 6).Box(1, 0, 2, 5, s_line).Box(0, 4, 4, 2, C(0xc83028)).Box(9, 0, 2, 3, s_line).Box(8, 2, 4, 2, C(0xc83028))),
        Of(new GardenArt.Pad(12, 6).Box(1, 0, 2, 3, s_line).Box(0, 2, 4, 2, C(0xc83028)).Box(9, 0, 2, 5, s_line).Box(8, 4, 4, 2, C(0xc83028))),
    ];

    // ---- small things

    public static readonly Pic Fence = Of(new GardenArt.Pad(8, 16).Box(1, 0, 6, 16, s_line).Box(2, 1, 4, 14, C(0xa86830)).Box(2, 1, 1, 14, C(0xe0a060)).Box(0, 4, 8, 3, s_line).Box(0, 5, 8, 1, C(0xd89850)));
    public static readonly Pic Straw = Of(new GardenArt.Pad(80, 48).Box(0, 0, 80, 48, C(0xb89038)).Put(StrawLines(80, 48), 0, 0));

    private static ModImage StrawLines(int w, int h)
    {
        var pad = new GardenArt.Pad(w, h);
        for (int k = 0; k < 150; k++)
        {
            int x = (int)(k * 7919L * k % (w - 6)), y = (int)(k * 104729L % 1009 % h);
            pad.Box(x, y, 3 + k % 4, 1, k % 3 == 0 ? C(0xf0d070) : k % 3 == 1 ? C(0x8c6820) : C(0xd8b050));
        }
        return pad.Image();
    }

    /// A question's paper with its lines.
    public static Pic Paper(IReadOnlyList<string> lines, int least = 0)
    {
        var words = lines.Select(l => Ink(l)).ToList();
        int w = Math.Max(least, words.Max(p => p.Width) + 18), h = 11 * lines.Count + 12;
        var pad = new GardenArt.Pad(w, h).Box(1, 0, w - 2, h, s_line).Box(0, 1, w, h - 2, s_line).Box(1, 1, w - 2, h - 2, C(0xf0e4c0)).Box(1, h - 3, w - 2, 2, C(0xc8b080)).Box(3, 3, w - 6, 1, C(0xd8c898)).Box(3, h - 5, w - 6, 1, C(0xd8c898));
        for (int i = 0; i < lines.Count; i++)
        {
            pad.Put(words[i], w / 2 - words[i].Width / 2, 6 + 11 * i);
        }
        return Of(pad);
    }

    // letters without their edge, for paper
    private static ModImage Ink(string text)
    {
        var words = Numbers.Words(text, s_white);
        var pad = new GardenArt.Pad(words.Width, words.Height);
        var px = words.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            pad.Px[i] = px[i] == s_white ? C(0x4a2c14) : 0;
        }
        return pad.Image();
    }

    /// The middle of its head: a guard's sword sticks out to one side.
    public static int Middle(Pic pic)
    {
        int left = pic.W, right = 0;
        for (int i = 0; i < pic.W * Math.Min(7, pic.H); i++)
        {
            if (pic.Px[i] >> 24 != 0)
            {
                (left, right) = (Math.Min(left, i % pic.W), Math.Max(right, i % pic.W));
            }
        }
        return left > right ? pic.W / 2 : (left + right + 1) / 2;
    }

    public static readonly Pic[] Arrow = [MakeArrow(0xf8d840), MakeArrow(0xe84040)];

    private static Pic MakeArrow(int rgb)
    {
        var pad = new GardenArt.Pad(22, 18).Box(7, 0, 8, 9, s_line).Box(8, 1, 6, 9, C(rgb));
        for (int k = 0; k < 9; k++)
        {
            pad.Box(1 + k, 8 + k, 20 - 2 * k, 2, s_line);
        }
        for (int k = 0; k < 8; k++)
        {
            pad.Box(3 + k, 9 + k, 16 - 2 * k, 1, C(rgb));
        }
        return Of(pad);
    }

    /// He is looking.
    public static readonly Pic Eye = Of(new GardenArt.Pad(18, 12).Round(9, 6, 9, 6, s_line).Round(9, 6, 8, 5, s_white).Round(9, 6, 4, 4, C(0xd83030)).Box(8, 5, 2, 2, s_line));

    /// A face on a slab, 24 x 24: awake in the light, or asleep.
    public static readonly Pic Awake = Face(true), Asleep = Face(false);

    private static Pic Face(bool awake)
    {
        var slab = Slab(24, 24, awake ? 0xe8b030 : 0x38407c, !awake);
        var pad = new GardenArt.Pad(24, 24);
        slab.Px.CopyTo(pad.Px, 0);
        if (awake)
        {
            pad.Box(5, 7, 5, 6, s_line).Box(6, 8, 3, 4, s_white).Box(7, 9, 2, 2, s_line).Box(14, 7, 5, 6, s_line).Box(15, 8, 3, 4, s_white).Box(15, 9, 2, 2, s_line).Box(9, 16, 6, 2, s_line);
        }
        else
        {
            uint soft = C(0xa8b4f0);
            pad.Box(5, 11, 5, 1, soft).Box(5, 10, 1, 1, soft).Box(9, 10, 1, 1, soft).Box(14, 11, 5, 1, soft).Box(14, 10, 1, 1, soft).Box(18, 10, 1, 1, soft).Box(11, 15, 2, 2, soft);
        }
        return Of(pad);
    }

    /// The stone in the bed's way, 32 x 32 with its height.
    public static readonly Pic Pillar = Of(new GardenArt.Pad(28, 34).Box(1, 0, 26, 34, s_line).Box(0, 1, 28, 32, s_line).Box(1, 1, 26, 20, C(0xb0a894)).Box(1, 1, 26, 1, C(0xe8e0cc)).Box(4, 4, 20, 14, C(0x989078)).Box(4, 4, 20, 1, C(0x686050))
        .Box(1, 21, 26, 12, C(0x706854)).Box(1, 21, 26, 1, C(0x484030)).Box(3, 24, 22, 1, C(0x8c846c)).Box(3, 29, 22, 1, C(0x585040)));

    public static readonly Pic Mat = Of(new GardenArt.Pad(32, 32).Box(1, 1, 30, 30, s_line).Box(2, 2, 28, 28, C(0xb03038)).Box(4, 4, 24, 24, C(0xf0c860)).Box(5, 5, 22, 22, C(0x902030)).Put(Numbers.Words("BED", Numbers.Gold), 16 - Numbers.Words("BED", Numbers.Gold).Width / 2, 12));

    public static Pic BedWith(Pic sleeper)
    {
        var pad = new GardenArt.Pad(32, 40);
        GardenArt.Bed.Px.CopyTo(pad.Px, 0);
        // (without his sword: somebody has taken it away from him)
        int middle = Middle(sleeper), rows = Math.Min(sleeper.H, 15);
        var head = new GardenArt.Pad(16, rows);
        for (int i = 0; i < 16 * rows; i++)
        {
            int x = middle - 8 + i % 16;
            head.Px[i] = x >= 0 && x < sleeper.W ? sleeper.Px[i / 16 * sleeper.W + x] : 0;
        }
        pad.Put(head.Image(), 8, 8).Put(GardenArt.Blanket, 2, 21).Box(2, 34, 28, 5, C(0xa86830)).Box(3, 35, 26, 1, C(0xd89850));
        return Of(pad);
    }
}
