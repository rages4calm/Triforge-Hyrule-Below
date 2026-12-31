using Triforge.Api;

namespace HyruleBelow;

/// What is seen of the Reviewer: himself, the stars on his label, what comes down, his paper, and his last review.
internal sealed partial class CriticFight
{
    private const uint Gold = 0xff48d4ff, GoldDark = 0xff2088d0, Light = 0xffecfcff, Dust = 0xff7ca4c8, Ink = 0xffe87080, InkDark = 0xff6c1c2c;   // 0xAABBGGRR
    private const uint Paper = 0xffb4e0f4, PaperLight = 0xffecfcff, PaperDark = 0xff7ca4c8, Line = 0xff1c080e, Word = 0xff6c1c2c;
    private const int WritesAt = 40, CountsAt = 120, SighsAt = 216, EmptyAt = 280, FifthAt = 306, GoneAt = 380;      // of his end

    private static readonly Dictionary<(string, int), ModImage> s_papers = new();

    private static ModImage[] s_points;

    private static ModImage[] Points => s_points ??= [Point(false), Point(true)];

    // what comes off a star, turning
    private static ModImage Point(bool turned)
    {
        var px = new uint[81];
        for (int k = 0; k < 81; k++)
        {
            int x = turned ? k / 9 : k % 9, y = turned ? k % 9 : k / 9, half = (8 - y) / 2;
            int off = Math.Abs(x - 4);
            px[k] = off > 4 - half ? 0 : off == 4 - half || y == 0 ? 0xff1c3870 : x < 4 ? 0xffb0f8ff : Gold;
        }
        return new ModImage(9, 9, px);
    }

    private static OwnArt Him => OwnArt.Of("rev", 3);

    protected override void Paint(Floor floor)
    {
        foreach (var print in _prints)
        {
            OwnArt.Of(print.Kind == Tricks.Stamp ? "rev_print" : "rev_splat").Lie(print.Age < 90 ? "wet" : print.Age < 180 ? "dry" : "old", 0, print.X, print.Y, Math.Min(230, (260 - print.Age) * 4));
        }
        BossArt.Shadow(floor, X, Y - 1, 66, 14, 110);
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        if (_does == Does.Directs && IsSide(_wants))
        {
            bool left = _wants is Wants.Left or Wants.LeftSwing;
            for (int k = 0; k < 3; k++)
            {
                LieArrow(left ? 172 - k * 6 : 340 + k * 6, 300 + k * 62, left, Age);
            }
        }
        PaintTricks(floor);
        var (tag, age) = Pose();
        Him.Draw(floor, tag, age, X, Y, flash: Hurt > 18);
        int lit = _own.Count > 0 ? _own.Count(s => s.On) : _stars;
        if (tag is not ("read" or "weep" or "weephurt"))
        {
            Pips(floor, lit, 9);
        }
        foreach (var gift in _gifts)
        {
            float t = gift.Age / (float)Flies, x = gift.X + (X - 18 + 9 * gift.Slot - gift.X) * t, y = gift.Y + (Y - 14 - gift.Y) * t - 90 * t * (1 - t);
            OwnArt.Of("rev_pip").Over(floor, "on", 0, x, y);
        }
        PaintStars(floor);
        foreach (var page in _pages.Where(p => p.Y is > 218 and < 470))
        {
            PaintPage(floor, page);
        }
    }

    private static void LieArrow(float x, float y, bool left, int age)
    {
        var art = OwnArt.Of("rev_arrow");
        var px = art.Pixels("go", age);
        if (left)
        {
            px = px.Select((_, k) => px[k / art.Width * art.Width + art.Width - 1 - k % art.Width]).ToArray();
        }
        Tower.Now.View.Things.Add(new(px, art.Width, art.Height, x - art.Width / 2f, y - art.Height / 2f, 0, 1, 0, 0) { Seen = 210 });
    }

    // the five places on his label
    private void Pips(Floor floor, int lit, float z)
    {
        for (int k = 0; k < 5; k++)
        {
            bool comes = _gifts.Any(g => g.Slot == k);
            OwnArt.Of("rev_pip", 0).Draw(floor, k < lit && !comes ? "on" : "off", 0, X - 18 + 9 * k, Y, z, foot: Y + 1);
        }
    }

    // (these he does on his first two pages; the last blow of a page still shows the old one)
    private int Ink12 => Left + (Hurt > 6 ? 1 : 0) > DirectsAt ? 1 : 2;

    private (string Tag, int Age) Pose()
    {
        if (Hurt > 6)
        {
            return (_does is Does.Weeps ? "weephurt" : "hurt" + Ink12, 24 - Hurt);
        }
        return _does switch
        {
            Does.Walks => (FightTools.Far(X, Y, HomeX, HomeY) > 1.5f && Phase > 1 || Phase == 1 && FightTools.Far(X, Y, s_places[_place % 4].X, s_places[_place % 4].Y) > 1.5f ? "walk" + Phase : "idle" + Phase, Age),
            Does.Calls => ("call", Age), Does.Flings => ("fling1", Age), Does.Sends => ("send", Age),
            Does.Watches => (Age < 20 && _tricks.Count == 3 ? "flung1" : "write", Age),
            Does.Notes => ("note" + Ink12, Age), Does.Fumes => ("outrage" + Ink12, Age), Does.Claps => ("clap" + Ink12, Age),
            Does.Directs => (Age < Tells ? "direct" : _wants == Wants.Still ? "idle2" : "direct", Age),
            Does.Reads => ("read", Age), Does.Asks => ("proud", Age),
            Does.Shows => (Age % Blots is > 44 and < 60 ? "fling3" : Age % Blots is >= 60 and < 80 ? "flung3" : _own.Any(s => !s.On && s.Age < 50) ? "shock" : "proud", Age % Blots is > 44 and < 60 ? Age % Blots - 44 : Age % Blots is >= 60 and < 80 ? Age % Blots - 60 : Age),
            Does.Gasps => ("shock", Age), Does.Weeps => ("weep", Age),
            _ => ("idle" + Phase, Age),
        };
    }

    private void PaintTricks(Floor floor)
    {
        foreach (var trick in _tricks)
        {
            float left = trick.Warns - trick.Age;
            switch (trick.Kind)
            {
                case Tricks.Stamp:
                    if (left > 0)
                    {
                        OwnArt.Of("rev_ring").Lie("ring", trick.Age, trick.X, trick.Y);
                        BossArt.Shadow(floor, trick.X, trick.Y, 20 + (int)(28 * (1 - left / trick.Warns)), 10 + (int)(14 * (1 - left / trick.Warns)), 110);
                    }
                    if (left < 20)
                    {
                        // down, it stays a moment, and up again
                        float up = left > 0 ? left * 11 : trick.Age - trick.Warns < 10 ? 0 : (trick.Age - trick.Warns - 10) * 16;
                        OwnArt.Of("rev_stamp", 9).Draw(floor, "stamp", 0, trick.X, trick.Y, up);
                    }
                    break;
                case Tricks.Blot when left > 0:
                {
                    if (_does != Does.Shows)
                    {
                        OwnArt.Of("rev_rings").Lie("ring", trick.Age, trick.X, trick.Y);
                    }
                    else
                    {
                        BossArt.Shadow(floor, trick.X, trick.Y, 26, 15, 90 + trick.Age / 4 % 2 * 60);
                    }
                    float t = trick.Age / (float)trick.Warns, x = X + 30 + (trick.X - X - 30) * t, y = Y + (trick.Y - Y) * t;
                    OwnArt.Of("rev_blob", 8).Draw(floor, "fly", trick.Age, x, y, 40 * (1 - t) + 4 * 54 * t * (1 - t), foot: Math.Max(y, Y + 1));
                    break;
                }
                case Tricks.Pen:
                    PaintLine(floor, trick, left);
                    break;
                case Tricks.Dart:
                    if (left > 0)
                    {
                        BossArt.Shadow(floor, trick.X, trick.Y, 14, 8, 100);
                    }
                    OwnArt.Of("rev_dart", 5).Draw(floor, "fly", 0, trick.X + (left < 0 && left > -6 ? (int)left % 2 : 0), trick.Y, Math.Max(0, left * 9));
                    break;
            }
        }
    }

    // where it will run: a red line, and a row of gold at each side
    private void PaintLine(Floor floor, Trick pen, float left)
    {
        if (left > 0)
        {
            for (int x = 104; x < 412; x += 14)
            {
                if (Math.Abs(x - pen.X) < pen.Age * 14 && FightTools.IsFloor(floor, x, pen.Y))
                {
                    Tower.Now.View.Things.Add(new(s_dash, 8, 3, x - 4, pen.Y - 1, 0, 1, 0, 0) { Seen = 230 });
                }
                if (x % 28 == 20)
                {
                    foreach (int side in new[] { -31, 31 })
                    {
                        if (FightTools.IsFloor(floor, x, pen.Y + side))
                        {
                            OwnArt.Of("rev_pip").Lie("on", 0, x, pen.Y + side, 220);
                        }
                    }
                }
            }
        }
        float at = PenAt(pen);
        if (at is > 84 and < 428)
        {
            BossArt.Shadow(floor, at, pen.Y, 16, 7);
            OwnArt.Of("rev_pen", 8).Draw(floor, "run", pen.Age, at + 4, pen.Y, left > 0 ? 3 + 3 * MathF.Sin(pen.Age * .3f) : 0);
        }
    }

    private static readonly uint[] s_dash = Enumerable.Repeat(0xff506cf8u, 24).ToArray();

    private void PaintStars(Floor floor)
    {
        foreach (var star in _own)
        {
            if (star.On)
            {
                BossArt.Shadow(floor, star.X, star.Y, 26, 8);
            }
            OwnArt.Of("rev_star", 4).Draw(floor, star.On ? "awake" : star.Age < Bursts ? "hit" : "dark", star.Age, star.X + (star.On || star.Age > Bursts ? 0 : star.Age / 2 % 2 * 2 - 1), star.Y);
        }
    }

    // ---- the paper

    /// One half of a line: as wide as it must be, its words next to the blank.
    private static ModImage Half(string words, int wide, bool isLeft)
    {
        if (s_papers.TryGetValue((words, isLeft ? wide : -wide), out var known))
        {
            return known;
        }
        const int high = 30;
        var px = new uint[wide * high];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % wide, y = k / wide, tear = isLeft ? wide - 1 - x : x;
            bool gone = tear < (y * 7 % 5 + y / 3 % 2) / 2;     // (torn at the blank)
            px[k] = gone ? 0 : y is 0 or high - 1 || tear < 3 && y % 3 == 0 ? Line : y == 1 ? PaperLight : y > high - 4 ? PaperDark : Paper;
        }
        // the game's letters, twice as big, in ink
        var text = Letters.Picture(words, 0xffffffff);
        var from = text.GetPixels();
        int left = isLeft ? wide - 8 - text.Width * 2 : 8, top = 15 - text.Height;
        for (int y = 0; y < text.Height * 2; y++)
        {
            for (int x = 0; x < text.Width * 2; x++)
            {
                if (from[y / 2 * text.Width + x / 2] == 0xffffffff && left + x >= 0 && left + x < wide && top + y is > 1 and < high - 2)
                {
                    px[(top + y) * wide + left + x] = Word;
                }
            }
        }
        if (s_papers.Count > 40)
        {
            s_papers.Clear();
        }
        return s_papers[(words, isLeft ? wide : -wide)] = new ModImage(wide, high, px);
    }

    private void PaintPage(Floor floor, Page page)
    {
        int from = (int)page.Gap - Blank, to = (int)page.Gap + Blank;
        float open = Math.Min(1, page.Age / 24f), y = page.Y;
        if (page.Age <= Unrolls)
        {
            // where to stand
            for (int k = 0; k < 7; k++)
            {
                BossArt.Shadow(floor, page.Gap, page.Up ? y - 14 - k * 26 : y + 14 + k * 26, 40, 14, 60 + (page.Age / 5 + k) % 3 * 24);
            }
        }
        foreach (var (words, isLeft, start, wide) in new[] { (page.Before, true, 96, from - 96), (page.After, false, to, 416 - to) })
        {
            if (open < 1)
            {
                y = page.Y - 60 * (1 - open);   // (it comes down like a curtain)
            }
            BossArt.Shadow(floor, start + wide / 2f, page.Y, wide, 8, 90);
            Game.Graphics.DrawWorldStanding(Half(words, wide, isLeft), 0, floor.ToWorldX(start), floor.ToWorldY((int)y - 28), floor.ToWorldY((int)page.Y));
        }
        // the blank itself
        for (int x = from + 4; x < to - 4; x += 10)
        {
            Tower.Now.View.Things.Add(new(s_dash, 8, 3, x, page.Y - 1, 0, 1, 0, 0) { Seen = 230 });
        }
    }

    // ---- his last review

    protected override bool Dies(Floor floor)
    {
        switch (Age)
        {
            case 0:
                Leave();
                _stars = 0;
                Says("Wait. I must... write this down.", High, 80);
                break;
            case > WritesAt and < CountsAt when Every(9):
                Game.Sound.PlayEffect(SoundEffect.TextLetter);
                break;
            case CountsAt or CountsAt + 20 or CountsAt + 40 or CountsAt + 60:
                _stars++;
                Game.Sound.PlayEffect(SoundEffect.Chime);
                break;
            case CountsAt + 70:
                Says("Four stars.", High, 60);
                break;
            case SighsAt + 16:
                Says("Would lose again.", High, 70);
                break;
            case EmptyAt:
                Game.Sound.PlayEffect(SoundEffect.Tink);
                break;
            case FifthAt + 24:
                // that one is from the readers
                _stars++;
                Game.Sound.PlayEffect(SoundEffect.Secret);
                break;
        }
        if (Age < GoneAt)
        {
            return false;
        }
        for (int k = 0; k < 30; k++)
        {
            float turn = k * 2.4f, fast = .4f + k % 6 * .35f;
            Motes.Add(X, Y - 4, 4 + k % 9 * 5, fast * MathF.Cos(turn), fast * .6f * MathF.Sin(turn), .5f + k % 5 * .4f, 70, 5 + k % 3, k % 3 == 0 ? Gold : Light, k % 3 == 0 ? GoldDark : Dust);
        }
        Game.Sound.PlayEffect(SoundEffect.Poof);
        return true;
    }

    private void PaintEnd(Floor floor)
    {
        var (tag, age) = Age < WritesAt ? ("weep", Age) : Age < SighsAt ? ("last", Age) : Age < EmptyAt ? ("sigh", 0) : ("empty", 0);
        Him.Draw(floor, tag, age, X, Y);
        if (Age > CountsAt - 20)
        {
            Pips(floor, _stars, 6);
        }
        if (Age is >= FifthAt and < FifthAt + 24)
        {
            float t = (Age - FifthAt) / 24f;
            OwnArt.Of("rev_pip").Over(floor, "on", 0, X + 18 + 20 * (1 - t), Y - 11 - 110 * (1 - t) * (1 - t));
        }
    }
}
