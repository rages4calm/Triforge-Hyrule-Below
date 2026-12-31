using Triforge.Api;

namespace HyruleBelow;

/// How the Reviewer is explained: what he says himself, the tower's word, and the show.
internal sealed partial class CriticFight
{
    public override int Stage => Phase;

    protected override string Why => Phase switch
    {
        1 => "Do not touch the press! I give stars for a NEAR miss. Stand in the gold.",
        2 => "Do not touch the press! Do what I SAY. That is a star.",
        _ => _does is Does.Shows or Does.Asks ? "I have FIVE stars. Nobody strikes those off!" : "There is a blank in my review. It is YOUR place.",
    };

    protected override string Hint => Phase switch
    {
        1 => "Please stand in the gold, but not in the red, when something lands. That is a star. At three stars he claps: strike!",
        2 => "Please do what he shouts. Each time is a star. At three stars he claps: strike!",
        _ => "Please stand in the gap of his review. Then strike off all five of his stars.",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        if (IsOpen)
        {
            if (Hits < MostHits)
            {
                show.Walk(X + near * 48, Y - 2).Cut(X + near * 27, Y - 18, near, 0);
            }
            return;
        }
        switch (_does)
        {
            case Does.Watches when _tricks.Count > 0 && Phase == 1 && Wish(floor) is var place:
                // there, and a star is on its way to his label
                show.Shut(X, Y - 30).Walk(place.X, place.Y).Fly(OwnArt.Of("rev_pip").Picture("on", 0), place.X, place.Y - 34, X - 18 + 9 * Math.Min(4, _stars), Y - 14);
                break;
            case Does.Walks or Does.Calls or Does.Flings or Does.Sends or Does.Notes or Does.Fumes or Does.Reads:
                show.Shut(X, Y - 30);
                if (_pages.FirstOrDefault(p => !p.Past) is { } page)
                {
                    show.Walk(page.Gap, Math.Clamp(fy, 250, 440)).Point(page.Gap, page.Y - 12);
                }
                break;
            case Does.Directs:
                show.Shut(X, Y - 30);
                switch (_wants)
                {
                    case Wants.Still:
                        show.Wait(fx, fy - 44);
                        break;
                    case Wants.Swing:
                        show.Cut(fx + 30, fy - 10, -1, 0);
                        break;
                    case Wants.Run:
                    {
                        var run = Wish(floor);
                        show.Walk(run.X, run.Y);
                        break;
                    }
                    default:
                    {
                        bool left = _wants is Wants.Left or Wants.LeftSwing;
                        if (left ? fx > 190 : fx < 322)
                        {
                            show.Walk(left ? 150 : 362, 372);
                        }
                        else if (_wants >= Wants.LeftSwing && _swings == 0)
                        {
                            show.Cut(fx + (left ? 30 : -30), fy - 10, left ? -1 : 1, 0);
                        }
                        break;
                    }
                }
                break;
            case Does.Shows when _own.Where(s => s.On).OrderBy(s => FightTools.Far(s.X, s.Y, fx, fy)).FirstOrDefault() is { } star:
            {
                float dx = fx - star.X, dy = fy - star.Y;
                bool level = Math.Abs(dx) > Math.Abs(dy);
                show.Shut(X, Y - 30).Cut(star.X, star.Y - 6, level ? Math.Sign(dx) : 0, level ? 0 : dy < 0 ? -1 : 1);
                break;
            }
        }
    }
}
