using Triforge.Api;

namespace HyruleBelow;

/// What comes down on the stage of the Reviewer: a stamp, blots, a pen that underlines, darts. His review, and his own five
/// stars.
internal sealed partial class CriticFight
{
    private enum Tricks { Stamp, Blot, Pen, Dart }

    /// It comes down at a marked place after Warns frames. (A pen comes from the side and runs along its line.)
    private sealed class Trick { public Tricks Kind; public float X, Y; public int Age, Warns, Judged; public bool Done; }   // (Judged: a bit for each Link)

    /// One line of his review: a paper across the whole roof, with a blank at Gap. Up: it comes from the front edge.
    private sealed class Page { public string Before, After; public float Gap, Y; public int Age; public bool Up, Struck, Past; }

    private sealed class Star { public float Turn, X, Y; public bool On; public int Age; }

    /// A star on its way to his label.
    private sealed class Gift { public float X, Y; public int Slot, Age; }

    private const int Blank = 30;                      // half of the blank's width
    private static float Reads => Fair(1.5f, 1.25f);   // how fast a line goes over the floor
    private static int Unrolls => Fair(54, 72);
    private static int Blots => Fair(84, 112);         // while his stars turn: a blot in so many frames
    private const int Flies = 26;
    private const int Bursts = 26;                     // a star that is struck off trembles so long

    private readonly List<Trick> _tricks = new();
    private readonly List<Star> _own = new();
    private readonly List<Gift> _gifts = new();
    private readonly List<Page> _pages = new();
    private int _line;
    private bool _struck, _close;                      // by what came down since he last looked
    private int _brave;                                // who stood in the gold

    private void Drop(Tricks kind, float x, float y, int warns) => _tricks.Add(new Trick { Kind = kind, X = x, Y = Math.Max(y, 222), Warns = warns });

    // where a pen is now: over its line, from one side to the other
    private static float PenAt(Trick pen) => pen.X < 256 ? pen.X + Math.Max(0, pen.Age - pen.Warns) * 5.2f : pen.X - Math.Max(0, pen.Age - pen.Warns) * 5.2f;

    private void MoveTricks(Floor floor, (int X, int Y) feet)
    {
        foreach (var trick in _tricks)
        {
            trick.Age++;
            if (trick.Kind == Tricks.Pen)
            {
                Underline(floor, trick);
                continue;
            }
            if (trick.Age != trick.Warns)
            {
                continue;
            }
            trick.Done = true;
            var (wide, high, outX, outY) = trick.Kind switch { Tricks.Stamp => (23, 12, Fair(57, 65), Fair(38, 45)), Tricks.Blot => (11, 6, Fair(40, 47), Fair(27, 33)), _ => (6, 4, 0, 0) };
            Game.Sound.PlayEffect(trick.Kind switch { Tricks.Stamp => SoundEffect.HammerPound, Tricks.Blot => SoundEffect.SmallSplash, _ => SoundEffect.Thud });
            Splash(trick);
            Lands(floor, trick, wide, high, outX, outY);
        }
        _tricks.RemoveAll(t => t.Kind == Tricks.Pen ? t.Age > t.Warns + 64 : t.Age > t.Warns + (t.Kind == Tricks.Dart ? 24 : 22));
        foreach (var print in _prints)
        {
            print.Age++;
        }
        _prints.RemoveAll(p => p.Age > 260);
    }

    private void Hit(int hurts)
    {
        _struck = true;
        if (Game.Link.Blinking == 0)
        {
            _hurts++;
            Game.Link.Damage(hurts);
        }
    }

    private void Lands(Floor floor, Trick trick, int wide, int high, float outX, float outY) => Crew.Each(_ =>
    {
        if (BossArt.Meets(floor, trick.X, trick.Y - 2, wide, high))
        {
            Hit(trick.Kind == Tricks.Stamp ? 8 : 4);
        }
        else if (outX > 0)
        {
            var at = FightTools.Feet(floor);
            float dx = (at.X - trick.X) / outX, dy = (at.Y - trick.Y) / outY;
            Dares(dx * dx + dy * dy < 1);
        }
    });

    private void Dares(bool near)
    {
        if (near)
        {
            (_close, _brave) = (true, Crew.Now);
        }
    }

    private void Underline(Floor floor, Trick pen)
    {
        float before = PenAt(pen);
        if (pen.Age < pen.Warns)
        {
            return;
        }
        if (pen.Age == pen.Warns)
        {
            Game.Sound.PlayEffect(SoundEffect.Zap);
        }
        if (pen.Age % 3 == 0 && FightTools.IsFloor(floor, before, pen.Y))
        {
            Motes.Add(before, pen.Y, 2, 0, 0, .5f, 24, 5, Ink, InkDark, true);
        }
        if (Crew.IsMany)
        {
            Crew.Each(Passes, floor, pen);
        }
        else
        {
            Passes(floor, pen);
        }
    }

    // it goes by him, or through him
    private void Passes(Floor floor, Trick pen)
    {
        var feet = FightTools.Feet(floor);
        float before = PenAt(pen);
        if (Math.Abs(before - feet.X) < 10 && Math.Abs(pen.Y - feet.Y) < 9)
        {
            Hit(8);
        }
        bool past = pen.X < 256 ? before > feet.X : before < feet.X;
        int me = 1 << Crew.Now;
        if (past && (pen.Judged & me) == 0)
        {
            pen.Judged |= me;
            Dares(Math.Abs(pen.Y - feet.Y) < Fair(36, 43));
        }
    }

    private void Splash(Trick trick)
    {
        if (trick.Kind == Tricks.Dart)
        {
            return;
        }
        _prints.Add(new Trick { Kind = trick.Kind, X = trick.X, Y = trick.Y });
        for (int k = 0; k < 10; k++)
        {
            float turn = k * MathF.Tau / 10;
            var (young, old) = trick.Kind == Tricks.Stamp ? (Light, Dust) : (Ink, InkDark);
            Motes.Add(trick.X + 16 * MathF.Cos(turn), trick.Y + 8 * MathF.Sin(turn), 2, 1.2f * MathF.Cos(turn), .6f * MathF.Sin(turn), .8f, 26, 5, young, old);
        }
    }

    private readonly List<Trick> _prints = new();      // what stays on the floor for a while

    private void MoveGifts()
    {
        foreach (var gift in _gifts)
        {
            gift.Age++;
        }
        _gifts.RemoveAll(g => g.Age > Flies);
        foreach (var star in _own)
        {
            star.Age++;
        }
    }

    // ---- three: the review

    // near: about there the blank shall be
    private void Unroll((int X, int Y) feet, float near, bool up)
    {
        // near enough to be reached, and never where he stands himself
        float gap = near + (Dice.Next(0, 2) == 0 ? -1 : 1) * Dice.Next(44, 84);
        gap = gap is < 140 or > 372 ? 2 * near - gap : gap;
        gap = Math.Clamp(Math.Abs(gap - X) < 72 ? X + (near < X ? -72 : 72) : gap, 136, 376);
        // the hero's name is missing: at the beginning of the line, or at its end. (All of it is true.)
        string[] first = [_hurts == 0 ? "was not hit?" : $"took {_hurts} hit{(_hurts == 1 ? "" : "s")}.", "is too short.", _rude == 0 ? "never hit me." : $"hit me: {_rude}x.", "has no lines."];
        string[] last = ["Overrated:", "Weak spot:", _hurts == 0 ? "Lucky:" : $"{_hurts} mistakes:", "Badly lit:"];
        int at = _line++ % 4;
        var page = new Page { Before = gap < X ? "" : last[at], After = gap < X ? first[at] : "", Gap = gap, Up = up };
        page.Y = up ? 462 : 220;
        _pages.Add(page);
        Game.Sound.PlayEffect(SoundEffect.MenuOpen);
    }

    private void Read(Floor floor, (int X, int Y) feet)
    {
        // the second time he turns the page before he is through, and goes on from the other edge
        if (Again && _pages.Count == 1 && Age == Unrolls + 30)
        {
            Unroll(feet, _pages[0].Gap, !_pages[0].Up);
        }
        foreach (var page in _pages)
        {
            page.Age++;
            if (page.Age <= Unrolls || page.Past && page.Y is < 218 or > 470)
            {
                continue;
            }
            page.Y += (page.Up ? -Reads : Reads) * (Again ? 1.25f : 1);
            page.Past |= page.Up ? page.Y < feet.Y - 8 : page.Y > feet.Y + 8;
            if (FightCrew.HurtWhere(floor, page, static (p, at) => Math.Abs(at.Y - p.Y) < 6 && Math.Abs(at.X - p.Gap) > Blank - Fair(6, 0), 8, true))
            {
                (page.Struck, _struck) = (true, true);
                _hurts++;
            }
        }
        if (Every(16))
        {
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
        }
        if (_pages.Any(p => p.Y is > 218 and < 470))
        {
            return;
        }
        bool missed = _pages.Any(p => p.Struck);
        _pages.Clear();
        (_struck, _close) = (false, false);
        // and now himself
        for (int k = 0; k < 5; k++)
        {
            _own.Add(new Star { Turn = k * MathF.Tau / 5, On = true });
        }
        Says(missed ? "Not even in it. I? Five stars." : "And I? Five stars. Obviously.", High, 110);
        Game.Sound.PlayEffect(SoundEffect.Chime);
        Do(Does.Asks, 60);
        PlaceStars();
    }

    private void PlaceStars()
    {
        foreach (var star in _own.Where(s => s.On))
        {
            float out_ = _does == Does.Asks ? Math.Min(1, Age / 50f) : 1;
            (star.X, star.Y) = (256 + 100 * out_ * MathF.Cos(star.Turn), 364 + 52 * out_ * MathF.Sin(star.Turn));
        }
    }

    private void Show(Floor floor, (int X, int Y) feet, bool away)
    {
        foreach (var star in _own)
        {
            if (!star.On)
            {
                if (star.Age == Bursts)
                {
                    // the points come off
                    Game.Sound.PlayEffect(SoundEffect.Shatter);
                    for (int k = 0; k < 5; k++)
                    {
                        float turn = (k * .4f - .5f) * MathF.PI;
                        Shots.Add(Points, star.X, star.Y - 4, 7, 1.7f * MathF.Cos(turn), 1.4f * MathF.Sin(turn), .8f, 60, true);
                    }
                }
                continue;
            }
            star.Turn += Again ? Fair(.013f, .010f) : Fair(.009f, .007f);
            if (FightCrew.Hurt(floor, star.X, star.Y - 5, 7, 4, 4, true))   // (they have points)
            {
                _struck = true;
                _hurts++;
            }
            if (FightTools.IsCut(floor, star.X, star.Y - 8, Fair(36, 40), Fair(20, 24)))
            {
                (star.On, star.Age) = (false, 0);
                WasRight(floor, star.X, star.Y - 12);
                Game.Sound.PlayEffect(SoundEffect.Clank);
                for (int k = 0; k < 8; k++)
                {
                    Motes.Add(star.X, star.Y, 14, 2.4f * (Dice.NextSingle() - .5f), 1.4f * (Dice.NextSingle() - .5f), 1.2f + Dice.NextSingle(), 40, 5, Gold, GoldDark, true);
                }
                int left = _own.Count(s => s.On);
                Says(left switch { 4 => "Four? FOUR?", 3 => "I know the owner!", 2 => "That one was from my mother!", 1 => "Please. I have a family of pens.", _ => "..." }, High, 80);
            }
        }
        PlaceStars();
        if (_own.All(s => !s.On))
        {
            Hits = 0;
            _tricks.Clear();
            Shots.Clear();
            (_struck, _close) = (false, false);
            Game.Sound.PlayEffect(SoundEffect.Break);
            Says("NO stars?", High, 70);
            Do(Does.Gasps, 54);
            return;
        }
        if (away)
        {
            return;
        }
        // now and then he gives himself one back
        if (Age % (Again ? Fair(190, 250) : Fair(230, 300)) == 0 && _own.Where(s => !s.On).MaxBy(s => s.Age) is { } dark)
        {
            (dark.On, dark.Age) = (true, 0);
            Game.Sound.PlayEffect(SoundEffect.Chime);
            Says("I revise that one.", High, 70);
        }
        if (Age % Blots == 60)
        {
            Game.Sound.PlayEffect(SoundEffect.Swish);
            Drop(Tricks.Blot, feet.X, feet.Y, 40);
            if (Again)
            {
                Drop(Tricks.Blot, feet.X + (feet.X < 256 ? 50 : -50), feet.Y, 60);
            }
        }
        (_struck, _close) = (false, false);
    }
}
