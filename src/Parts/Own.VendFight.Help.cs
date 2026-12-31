using Triforge.Api;

namespace HyruleBelow;

/// How Exact Change is explained: the sign on its front while it walks, what it says itself, and the show.
internal sealed partial class VendFight
{
    public override int Stage => Phase;

    // (its head and the buttons, both, and his bar over none of them)
    protected override int? Middle => Phase == 2 || Dying ? null : 280;

    protected override string Why => Phase switch
    {
        1 => _does == Does.Jams ? "It hangs at my side. Hit THAT side." : "Closed. Step on a lit button first.",
        2 => "Fine glass. Just do not push my SIDE.",
        _ => _e5.Is == Crawls.Follows ? "As long as it does not touch ME." : "Closed. And nobody presses E5!",
    };

    protected override string Hint => Phase switch
    {
        1 => "Please stand on a lit button. When it is stuck, strike the side where it hangs.",
        2 => "When the machine leans away from you, please strike its side. It will fall over.",
        _ => "Please stand on E5. Then keep the machine between you and the sandwich.",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        switch (_does)
        {
            case Does.Waits or Does.Loads or Does.Spits or Does.Aims or Does.Tosses when Phase == 1 && _order < 0:
            case Does.Begs or Does.Loads or Does.Spits or Does.Shakes or Does.Sprays when Phase == 3 && _order < 0:
            {
                show.Shut(X - 5, Y - 37);
                if (PadFor(fx) is >= 0 and var pad)
                {
                    show.Walk(s_padX[pad], PadY, false).Point(s_padX[pad], PadY - 6);
                }
                break;
            }
            case Does.Jams:
            {
                int side = _right ? 1 : -1;
                show.Shut(X - 5, Y - 37).Walk(X + side * 50, Y - 2, false).Cut(X + side * 31, Y - 20, side, 0);   // (its own mark lies there)
                break;
            }
            case Does.Opens or Does.Faints or Does.Lies when IsOpen && Hits < MostHits:
                show.Cut(X + near * (_does == Does.Lies ? 34 : 24), Y - 18, near, 0);
                break;
            case Does.Rocks:
            {
                // the sword comes down in the moment in which it leans away
                float away = -_lean * near;
                show.Walk(X + near * 48, Y - 2).Cut(X + near * 30, Y - 22, near, 0, _pushed ? 0 : Math.Clamp((away - .1f) / .8f, 0, 1)).Push(X - near * 48, Y - 58, -near, 0);
                break;
            }
            case Does.Flees when _e5.Is == Crawls.Follows:
            {
                float dx = X - _e5.X, dy = Y - _e5.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                var (x, y) = (Math.Clamp(X + dx / far * 62, 112, 400), Math.Clamp(Y + dy / far * 48, 232, 448));
                show.Walk(x, y).Fly(OwnArt.Of("vend_e5", 3).Picture("wait", 0), _e5.X, _e5.Y - 10, X, Y - 26);
                break;
            }
        }
    }

    // the button the show means: the nearest one that sells
    private int PadFor(float fx)
    {
        int best = -1;
        for (int k = 0; k < 3; k++)
        {
            if (Sells(k) && (best < 0 || Math.Abs(s_padX[k] - fx) < Math.Abs(s_padX[best] - fx)))
            {
                best = k;
            }
        }
        return best;
    }

    // ---- the sign on its front: every such machine has one, and it says how it is done

    private static readonly Dictionary<int, ModImage> s_stickers = new();
    private static readonly string[] s_warning =
    [
        "###.###...#..#.###.###",
        "#.#.#.#...##.#.#.#..#.",
        "#.#.#.#...##.#.#.#..#.",
        "#.#.#.#...#.##.#.#..#.",
        "##..###...#..#.###..#.",
        "......................",
        "###.#.#..###...rrrrrr.",
        ".#..#.#...#....r####r.",
        ".#..#.#...#...r####r..",
        ".#..#.#...#...r####r..",
        ".#..#.###.#..rrrrrr...",
    ];

    // leaning as it leans: each row moves by itself
    private static ModImage Sticker(int lean)
    {
        if (!s_stickers.TryGetValue(lean, out var picture))
        {
            const int w = 28, h = 17, high = 45;          // (its upper edge over its foot)
            uint edge = GardenArt.C(26, 16, 34), gold = GardenArt.C(255, 212, 72), red = GardenArt.C(208, 40, 48);
            var px = new uint[(w + 12) * h];
            for (int y = 0; y < h; y++)
            {
                int off = 6 + (int)MathF.Round((high - y - 5) * lean * .062f) - (int)MathF.Round((high - h / 2 - 5) * lean * .062f);
                for (int x = 0; x < w; x++)
                {
                    char sign = x is > 2 and < w - 3 && y is > 2 and < h - 3 ? s_warning[y - 3][x - 3] : '.';
                    px[y * (w + 12) + off + x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 || sign == '#' ? edge : sign == 'r' ? red : gold;
                }
            }
            s_stickers[lean] = picture = new ModImage(w + 12, h, px);
        }
        return picture;
    }

    private void PaintSticker(Floor floor)
    {
        if (Phase != 2 || Hurt > 6 || _does is not (Does.Rocks or Does.Shakes or Does.Sprays or Does.Spits))
        {
            return;
        }
        int lean = _does == Does.Rocks ? LeanFrame - 4 : 0;
        var picture = Sticker(lean);
        float x = X - 5 + (45 - 8 - 5) * lean * .062f;
        Game.Graphics.DrawWorldStanding(picture, 0, floor.ToWorldX((int)MathF.Round(x) - picture.Width / 2), floor.ToWorldY((int)MathF.Round(Y) - 46), floor.ToWorldY((int)Y + 1));
    }
}
