using Triforge.Api;

namespace HyruleBelow;

/// How the Head Chef is explained: what he says himself, the tower's word, and the show.
internal sealed partial class ChefFight
{
    public override int Stage => Phase;

    protected override string Why => Phase switch
    {
        1 => "Hands off the chef! And nothing foul into my POT!",
        2 => "Hands off the chef! And keep that PEPPER away!",
        _ => "Hands off the chef! I only listen to my DOME.",
    };

    protected override string Hint => Phase switch
    {
        1 => "Please stand so that the pot is between you and the chef. A boot in the soup makes him ill. Then strike!",
        2 => "Please face the chef and strike a pepper mill. He has to sneeze. Then strike him!",
        _ => "Please step away from the dome, twice. Then strike the empty dome. He lifts it: strike him!",
    };

    protected override void Shows(Floor floor, Show show)
    {
        if (!IsOpen)
        {
            show.Shut(X, Y - 34);
        }
        if (Phase == 1 && !IsOpen)
        {
            show.Fly(Drop(true), X, Y - 40, PotX, PotY - 20);
        }
        ShowWish(floor, show, Wish(floor));
    }
}
