using Triforge.Api;

namespace HyruleBelow;

/// How the Lift is explained: what it says itself, its other voice, the polite one, and the show.
internal sealed partial class LiftFight
{
    private int _refused;   // a dead button has said why: not again for so long

    public override int Stage => Phase;
    protected override bool CanBeMet => _sunk < 40;

    protected override string Why => Phase switch
    {
        1 => "The doors are SHUT. A lift is CALLED. With a BUTTON.",
        2 => "I hang up here. And nobody hits my WEIGHT!",
        _ => "No swords. Put it AWAY and walk IN. One floor. Please.",
    };

    protected override string Hint => Phase switch
    {
        1 => "To call the lift, please strike the button with the lit arrow: left is up, right is down. If it is dark, let the lift attack first.",
        2 => "Please strike the iron weight three times. When it goes up, the lift comes down.",
        _ => "When it asks you in, please put the sword away and step inside. Strike when the doors have closed.",
    };

    protected override void Shows(Floor floor, Show show)
    {
        if (!IsOpen && _does is not (Does.Asks or Does.Rides or Does.Hunts or Does.Sinks))
        {
            show.Shut(X, Y - Z - 30);
        }
        ShowWish(floor, show, Wish(floor));
    }

    // the button is dark: it says why
    private void DeadButtons(Floor floor)
    {
        _refused = Math.Max(0, _refused - 1);
        if (_refused > 0 || Phase != 1 || !IsDead || _does is Does.Opens or Does.Shuts or Does.Waits)
        {
            return;
        }
        foreach (int side in s_sides)
        {
            var (x, y) = Post(side);
            if (FightTools.IsCut(floor, x, y - 8, 34, 18))
            {
                _refused = 90;
                InVain(floor, x, y - 14);
                Says("Not yet. First I am ANGRY. Then you may press.", Tall, 110);
                return;
            }
        }
    }
}
