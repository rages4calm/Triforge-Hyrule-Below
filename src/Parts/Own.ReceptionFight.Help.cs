using Triforge.Api;

namespace HyruleBelow;

/// How the Front Desk is explained: what it says itself, the tower's word, and the show.
internal sealed partial class ReceptionFight
{
    public override int Stage => Phase;

    // (all the tickets, and none of them under its bar)
    protected override int? Middle => Phase == 3 && !Dying && !_home ? 340 : null;

    protected override string Why => Phase switch
    {
        1 => "Closed. Wait until my board shows YOUR number.",
        2 => "I am on my break. Do NOT ring my bell when I land!",
        _ => "Not your number. Find the ticket with the number on my board.",
    };

    protected override string Hint => Phase switch
    {
        1 => "Please wait until the board shows the number over your head. Then strike the open shutter.",
        2 => "When the desk lands, please strike it at once. That rings its bell, and the bell opens it.",
        _ => "Please pick up the ticket with the number that is on the board. Then strike.",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        switch (_does)
        {
            case Does.Opens when Hits < MostHits:
                show.Walk(X, Y + 22).Cut(X, Y - 10, 0, 1);
                break;
            case Does.Flies when !_home:
            {
                // beside the place where it comes down; the sword falls when it does
                int side = fx < _toX ? -1 : 1;
                show.Walk(_toX + side * 58, _toY + 2).Cut(_toX + side * 34, _toY - 14, side, 0, Math.Clamp((Age - Flight + 12) / 12f, 0, 1));
                break;
            }
            case Does.Squats:
                show.Walk(X + near * 58, Y + 2).Cut(X + near * 34, Y - 14, near, 0);
                break;
            case Does.Calls when _mine != _called && _tickets.Find(t => t.Number == _called) is { } right:
                show.Shut(X, Y - 20).Walk(right.X, right.Y + 2).Point(right.X, right.Y - 24);
                break;
            case Does.Gives or Does.Stamps or Does.Planes or Does.Drawers when Phase == 1 && _mine > 0:
                // these two have to be the same
                show.Shut(X, Y - 20).Fly(TicketPicture(_mine, false), fx, fy - 34, X + 86, _boardLow - 20);
                break;
            case Does.Shut or Does.Crouches or Does.Spins or Does.Sighs or Does.Lowers:
                show.Shut(X, Y - 20);
                break;
        }
    }
}
