using Triforge.Api;

namespace HyruleBelow;

/// The small moving pictures on the cards and the icons: Link's own moves, a foe of the player's game, the rest is ours.
internal sealed partial class Gifts
{
    private const int Loop = 60, MidX = Width / 2, MidY = 12 + StageHeight / 2;

    private static readonly Dictionary<string, ModImage> s_icons = new();
    private ModImage _foe;

    /// A gift's icon, 14 x 14.
    public ModImage IconOf(string id)
    {
        if (!s_icons.TryGetValue(id, out var icon))
        {
            s_icons[id] = icon = DrawIcon(id);
        }
        return icon;
    }

    private static ModImage DrawIcon(string id)
    {
        const int n = 14;
        const uint k = 0xff181010, gold = 0xff48c8f8, light = 0xffb0f0ff, white = 0xfff8f8f8, blue = 0xfff0b050, red = 0xff4048e0, steel = 0xffc8b0a0;
        var px = new uint[n * n];
        void Dot(int x, int y, uint c)
        {
            if ((uint)x < n && (uint)y < n)
            {
                px[y * n + x] = c;
            }
        }
        void Sword(int x, int y)   // its point at the right upper end
        {
            for (int i = 0; i < 7; i++)
            {
                Dot(x + i, y - i, white);
                Dot(x + i + 1, y - i, steel);
            }
            Dot(x - 1, y - 1, gold);
            Dot(x + 1, y + 1, gold);
            Dot(x - 1, y + 1, red);
            Dot(x - 2, y + 2, red);
        }
        void Arrow(int x, int y, int dx, int dy, uint c)
        {
            for (int i = 0; i < 6; i++)
            {
                Dot(x - dx * i, y - dy * i, c);
                Dot(x - dx * i + dy, y - dy * i + dx, c);
            }
            for (int i = 1; i < 4; i++)
            {
                Dot(x - dx * i + dy * (i + 1), y - dy * i + dx * (i + 1), c);
                Dot(x - dx * i - dy * i, y - dy * i - dx * i, c);
            }
        }
        switch (id)
        {
            case "wide":
                Arc(px, n, 6, 6, 6.4f, 2.6f, 5.6f, 5.2f, 0);
                Sword(4, 9);
                break;
            case "beam":
                Sword(3, 10);
                foreach (var (x, y) in new[] { (11, 0), (10, 1), (11, 1), (12, 1), (11, 2), (12, 4), (8, 1), (13, 2) })
                {
                    Dot(x, y, x == 11 && y == 1 ? white : blue);
                }
                break;
            case "spin":
                Arc(px, n, 6, 6, 6.4f, 3.4f, 0, 3, 0);
                Arc(px, n, 6, 6, 6.4f, 3.4f, MathF.PI, 3, 0);
                Dot(6, 6, white);
                Dot(7, 6, gold);
                Dot(6, 7, gold);
                break;
            case "push":
                Arrow(8, 6, 1, 0, gold);
                for (int y = 2; y < 11; y++)
                {
                    Dot(10, y, red);
                    Dot(11, y, y is > 3 and < 9 ? red : 0);
                }
                break;
            case "dash":
                Arrow(12, 6, 1, 0, red);
                for (int i = 0; i < 5; i++)
                {
                    Dot(i, 3, light);
                    Dot(i + 1, 10, light);
                }
                break;
            case "catch":
                Arrow(6, 1, 0, -1, gold);
                for (int x = 2; x < 12; x++)
                {
                    Dot(x, 11, blue);
                    Dot(x, 12, x is > 3 and < 10 ? blue : 0);
                }
                Dot(1, 10, blue);
                Dot(12, 10, blue);
                break;
            case "decoy":
                foreach (var (x0, y0, c) in new[] { (6, 1, blue), (2, 3, gold) })   // two of the same
                {
                    for (int i = 0; i < 49; i++)
                    {
                        int x = i % 7 - 3, y = i / 7;
                        if (y < 3 ? Math.Abs(x) < 2 : Math.Abs(x) < 4 - (y == 3 ? 1 : 0))
                        {
                            Dot(x0 + x + 2, y0 + y + 1, c);
                        }
                    }
                }
                break;
            default:
                if (s_signs.TryGetValue(id, out var sign))
                {
                    for (int y = 0; y < sign.Length; y++)
                    {
                        for (int x = 0; x < sign[y].Length; x++)
                        {
                            Dot(x + 1, y + (n - sign.Length) / 2, Ink(sign[y][x]));
                        }
                    }
                    break;
                }
                Dot(6, 6, gold);
                break;
        }
        // a dark line around it, so that it is seen on every ground
        var edged = (uint[])px.Clone();
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % n, y = i / n;
            if (px[i] == 0 && (x > 0 && px[i - 1] != 0 || x < n - 1 && px[i + 1] != 0 || y > 0 && px[i - n] != 0 || y < n - 1 && px[i + n] != 0))
            {
                edged[i] = k;
            }
        }
        return new ModImage(n, n, edged);
    }

    private static void Stamp(uint[] px, ModImage icon, int x, int y)
    {
        var from = icon.GetPixels();
        for (int i = 0; i < from.Length; i++)
        {
            if (from[i] >> 24 != 0)
            {
                px[(y + i / icon.Width) * Width + x + i % icon.Width] = from[i];
            }
        }
    }

    // ---- the scenes. False: this card has none of its own.

    private bool Scene(uint[] px, Card card, int t)
    {
        switch (card.Id)
        {
            case "wide":
                SceneWide(px, t);
                return true;
            case "beam":
                SceneBeam(px, t);
                return true;
            case "spin":
                SceneSpin(px, t);
                return true;
            case "push":
                ScenePush(px, t);
                return true;
            case "dash":
                SceneDash(px, t);
                return true;
            case "catch":
                SceneCatch(px, t);
                return true;
            case "decoy":
                SceneDecoy(px, t);
                return true;
            default:
                return SceneMore(px, card.Id, t);
        }
    }

    // every third one takes them all
    private void SceneWide(uint[] px, int t)
    {
        int cut = t / 13, at = t % 13;
        int ring = t - 28;
        foreach (var (x, y) in new[] { (MidX - 31, MidY - 4), (MidX + 21, MidY - 16), (MidX + 19, MidY + 13) })
        {
            float far = MathF.Sqrt((x + 8 - MidX) * (x + 8 - MidX) + (y + 8 - MidY) * (y + 8 - MidY));
            float gone = ring - far / 3;
            if (gone < 0)
            {
                Foe(px, x, y, 1);
            }
            else if (gone < 12)
            {
                Sparks(px, x + 8, y + 8, (int)gone);
            }
        }
        Swing(px, MidX - 8, MidY - 14, cut < 3 && at < 10 ? at / 10f : 1);
        if (ring is >= 0 and < 14)
        {
            Inside(px, Ring(10 + ring * 3, ring), MidX, MidY);
        }
    }

    private void SceneBeam(uint[] px, int t)
    {
        int at = t % 30;
        Foe(px, MidX + 26, MidY - 8, at is > 18 and < 26 && at % 4 < 2 ? 0 : 1);
        Swing(px, 20, MidY - 14, at < 10 ? at / 10f : 1);
        int x = 38 + (at - 6) * 4;
        if (at >= 6 && x < MidX + 32)
        {
            for (int k = 3; k >= 0; k--)
            {
                Diamond(px, x - k * 6, MidY, 6 - k, k == 0 ? 0xffffffff : 0xfff0c070);
            }
        }
        else if (at > 16)
        {
            Sparks(px, MidX + 34, MidY, at - 17);
        }
    }

    private void SceneSpin(uint[] px, int t)
    {
        int x = 24 + (t < 30 ? t : 60 - t) * 2;
        string[] turn = ["Down", "Right", "Up", "Left"];
        Body(px, turn[t / 3 % 4], x - 8, MidY - 14, t);
        Inside(px, Small(t), x, MidY);
    }

    private static ModImage Small(int t)
    {
        var px = new uint[41 * 41];
        Arc(px, 41, 20, 20, 19, 6, t * .8f, 3.8f, 0);
        return new ModImage(41, 41, px);
    }

    private void ScenePush(uint[] px, int t)
    {
        Hole(px, MidX + 28, MidY + 6, 15, 10);
        Swing(px, 18, MidY - 14, t < 10 ? t / 10f : 1);
        float f = Math.Clamp((t - 5) / 18f, 0, 1);
        f = 1 - (1 - f) * (1 - f);
        float size = t < 24 ? 1 : 1 - (t - 24) / 18f;
        int x = (int)(MidX - 17 + 37 * f);
        if (size > .1f)
        {
            Foe(px, x, MidY - 8 + (t < 24 ? 0 : (t - 24) / 3), size);
        }
        for (int k = 0; k < 3 && t is > 6 and < 26; k++)
        {
            Inside(px, Dust, x - 3 - k * 6, MidY + 7 - (t + k) % 3);
        }
    }

    private void SceneDash(uint[] px, int t)
    {
        int at = t % 40, x = 4 + at * 3;
        float off = Math.Max(0, at - 13) * 1.6f;
        Foe(px, MidX - 6 + (int)(off * .7f), MidY - 10 - (int)off, 1);
        Foe(px, MidX + 4 + (int)(off * .7f), MidY - 4 + (int)off, 1);
        for (int k = 3; k > 0; k--)
        {
            float thin = .25f + .12f * k;
            Body(px, "Right", x - k * 8, MidY - 16, t, c => Numbers.Mix(c, Numbers.Gold, thin), k);
        }
        Body(px, "Right", x, MidY - 16, t * 2);
        if (at is > 12 and < 22)
        {
            Sparks(px, MidX + 6, MidY - 4, at - 12);
        }
    }

    private void SceneCatch(uint[] px, int t)
    {
        const int home = 26;
        Hole(px, MidX + 18, MidY + 8, 24, 13);
        float x = home, y = MidY - 14, size = 1;
        if (t is >= 8 and < 32)
        {
            float f = (t - 8) / 24f;
            x += 38 * f;
            y += -12 * MathF.Sin(MathF.PI * f) + 6 * f;
            size = f < .6f ? 1 : 1 - (f - .6f) * 1.6f;
        }
        else if (t is >= 32 and < 50)
        {
            float f = (t - 32) / 18f;
            x += 38 * (1 - f);
            y += 6 * (1 - f) - 22 * MathF.Sin(MathF.PI * f);
            size = Math.Min(1, .36f + f * 2);
            for (int k = 0; k < 4; k++)
            {
                Inside(px, Numbers.Spark(t + k * 4), (int)x + 8 + k * 5, (int)y + 20 + k * 3);
            }
        }
        Body(px, t is >= 8 and < 50 ? new[] { "Down", "Left", "Up", "Right" }[t / 4 % 4] : "Right", (int)x, (int)y, 0, null, 0, size);
    }

    private void SceneDecoy(uint[] px, int t)
    {
        const int copy = MidX + 4;
        int away = Math.Clamp((t - 10) * 2, 0, 28), near = Math.Min(t, 10);
        Foe(px, copy + 26 - near + t / 4 % 2, MidY - 8, 1);
        if (t > 8)
        {
            Body(px, "Right", copy - 8, MidY - 14, 0, c => Numbers.Mix(c, 0xffe8a060, .45f));
        }
        Body(px, t is > 8 and < 26 ? "Left" : "Right", copy - 8 - away, MidY - 14, t is > 8 and < 26 ? t * 2 : 0);
        if (t is > 8 and < 18)
        {
            Sparks(px, copy, MidY - 4, t - 8);
        }
    }

    // ---- its pieces

    // the best picture there is of him facing that way (left and right are the same, mirrored)
    internal (ActorPicture Look, bool Flip) Find(string move, string way, float part)
    {
        string other = way == "Right" ? "Left" : way == "Left" ? "Right" : "Down";
        foreach (var (name, flip) in new[] { (move + "." + way, false), (move + "." + other, way is "Left" or "Right"), ("walk." + way, false), ("walk." + other, way is "Left" or "Right"), ("walk.Up", false), ("walk.Down", false) })
        {
            if (Moves.TryGetValue(name, out var list) && list.Count > 0)
            {
                return (list[Math.Clamp((int)(part * list.Count), 0, list.Count - 1)], flip);
            }
        }
        return (_now, false);
    }

    private ActorPicture _now;

    // a cut to the right; at 1 he stands
    private void Swing(uint[] px, int x, int y, float part)
    {
        var (look, flip) = part < 1 ? Find("cut", "Right", part) : Find("walk", "Right", 0);
        Paint(px, look, x, y, flip, null, 1);
    }

    private void Body(uint[] px, string way, int x, int y, int t, Func<uint, uint> tint = null, int late = 0, float size = 1)
    {
        var (look, flip) = Find("walk", way, ((t + 60 - late * 3) % 24) / 24f);
        Paint(px, look, x, y, flip, tint, size);
    }

    private static void Paint(uint[] px, ActorPicture look, int x, int y, bool flip, Func<uint, uint> tint, float size)
    {
        if (look != null)
        {
            int left = flip ? 16 - look.OffsetX - look.Image.Width : look.OffsetX;
            Scaled(px, look.Image, x + 8 + (left - 8) * size, y + 14 + (look.OffsetY - 14) * size, size, flip, tint);
        }
    }

    private void Foe(uint[] px, int x, int y, float size)
    {
        if (_foe == null)
        {
            try
            {
                _foe = Game.Sprites[SpriteId.GreenSwordSoldier].Pictures.Frame(0)?.Image;
            }
            catch (Exception)
            {
                // (then a round one of our own)
            }
            _foe ??= Disc(7, 0xff9048a0, 0xff402040);
        }
        if (size > 0)
        {
            Scaled(px, _foe, x + 8 - _foe.Width * size / 2, y + 12 - _foe.Height * size * .6f, size, false, null);
        }
    }

    private static void Scaled(uint[] px, ModImage image, float x, float y, float size, bool flip, Func<uint, uint> tint)
    {
        var from = image.GetPixels();
        int w = Math.Max(1, (int)MathF.Round(image.Width * size)), h = Math.Max(1, (int)MathF.Round(image.Height * size));
        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                int fx = Math.Min(image.Width - 1, i * image.Width / w), fy = Math.Min(image.Height - 1, j * image.Height / h);
                uint c = from[fy * image.Width + (flip ? image.Width - 1 - fx : fx)];
                if (c >> 24 != 0)
                {
                    Dot(px, (int)x + i, (int)y + j, tint == null ? c : tint(c));
                }
            }
        }
    }

    private static void Inside(uint[] px, ModImage image, int cx, int cy) => Scaled(px, image, cx - image.Width / 2, cy - image.Height / 2, 1, false, null);

    private static void Dot(uint[] px, int x, int y, uint c)
    {
        if (x is > 12 and < 12 + StageWidth - 1 && y is > 12 and < 12 + StageHeight - 1)
        {
            px[y * Width + x] = c | 0xff000000;
        }
    }

    private static void Sparks(uint[] px, int x, int y, int t)
    {
        for (int k = 0; k < 6; k++)
        {
            float way = k * MathF.Tau / 6 + .3f;
            Inside(px, Numbers.Spark(t + k * 3), x + (int)(t * 1.3f * MathF.Cos(way)), y + (int)(t * 1.3f * MathF.Sin(way)));
        }
    }

    private static void Diamond(uint[] px, int x, int y, int r, uint c)
    {
        for (int j = -r; j <= r; j++)
        {
            for (int i = -r; i <= r; i++)
            {
                int d = Math.Abs(i) + Math.Abs(j);
                if (d <= r && (d == r || d < r - 2))
                {
                    Dot(px, x + i, y + j, d == r ? 0xfff0b050 : c);
                }
            }
        }
    }

    private static void Hole(uint[] px, int cx, int cy, int rx, int ry)
    {
        for (int y = -ry; y <= ry; y++)
        {
            for (int x = -rx; x <= rx; x++)
            {
                float d = x * x / (float)(rx * rx) + y * y / (float)(ry * ry);
                if (d <= 1)
                {
                    Dot(px, cx + x, cy + y, d > .78f ? 0xff302018 : y < -ry / 3 ? 0xff180c08 : 0xff582c14);
                }
            }
        }
    }
}
