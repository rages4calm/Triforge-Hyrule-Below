using Triforge.Api;

namespace HyruleBelow;

/// The names that ride along in the last fall: they come up from below on both sides of him, as he passes them.
internal sealed class Names
{
    private sealed class One { public uint[] Px; public int W, H, X, At; public float Y; }

    // from the picture's middle to a column's: beside the tower, where the picture is wide enough
    private static int Side => 76 + Math.Min(38, Game.Graphics.View.Current.Sides / 2);
    private const int First = 96, Apart = 98;  // frames
    private const float Speed = 1.12f;       // pixels a frame

    private readonly List<One> _all = new();

    /// The frame in which the last one is out of the picture.
    public int Long => First + _all.Max(o => o.At) + (int)(270 / Speed);

    public Names(Climb climb, bool hit)
    {
        int at = 0;
        long seconds = climb.Frames / 60;
        Add("HYRULE BELOW");
        Add("made by", "Crono");
        Add("runs on Triforge", "by Lejiww");
        Add("open floors, ideas", "Beardmo");
        Add("the shadow", "you");
        Add("the chicken", "herself");
        Add("floors", "100");
        Add("falls", climb.Falls == 0 ? "none?!" : climb.Falls.ToString());
        Add("foes beaten", climb.Foes.ToString());
        Add("time", $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}");
        Add(hit ? "One chicken" : "No chicken", "was harmed.");
        Add("Thank you", "for climbing.");

        void Add(string small, string large = null)
        {
            int middle = at / Apart % 2 == 0 ? -Side : Side, y = 0;
            foreach (var picture in large == null ? new[] { Picture(small, Numbers.Gold, 1) } : new[] { Picture(small, 0xffe8d8c8, 1), Picture(large, 0xffffffff, 1) })
            {
                _all.Add(new One { Px = picture.GetPixels(), W = picture.Width, H = picture.Height, X = middle - picture.Width / 2, Y = y, At = at });
                y += 15;
            }
            at += Apart;
        }
    }

    /// t: frames of the ride.
    public void Draw(TowerView view, int t)
    {
        foreach (var one in _all)
        {
            float y = 126 - (t - First - one.At) * Speed + one.Y;
            if (y is > -140 and < 128 && t >= First + one.At)
            {
                view.Things.Add(new(one.Px, one.W, one.H, view.CamX + one.X, view.CamY + MathF.Round(y), 0, 1, 0, 0));
            }
        }
    }

    /// The game's letters with a dark rim, readable on everything.
    public static ModImage Picture(string text, uint color, int size)
    {
        var words = Game.Texts.Picture(text, color);
        words = size > 1 ? Pixels.Bigger(words, size) : words;
        int w = words.Width, h = words.Height, wide = w + 2;
        var from = words.GetPixels();
        var px = new uint[wide * (h + 2)];
        bool On(int x, int y) => (uint)x < w && (uint)y < h && from[y * w + x] >> 24 != 0;
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % wide - 1, y = k / wide - 1;
            if (On(x, y))
            {
                px[k] = from[y * w + x];
                continue;
            }
            for (int n = 0; n < 9 && px[k] == 0; n++)
            {
                px[k] = On(x + n % 3 - 1, y + n / 3 - 1) ? 0xff181010 : 0;
            }
        }
        return new ModImage(wide, h + 2, px);
    }
}
