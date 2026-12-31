using Triforge.Api;

namespace HyruleBelow;

/// How the Saturday Knight is explained: what he says himself, the tower's word, and the show.
internal sealed partial class DiscoFight
{
    public override int Stage => Math.Clamp(_phase, 1, 3);

    protected override string Why => Stage switch
    {
        1 => "Not while I DANCE. First stand on the colour my BALL shows.",
        2 => "Not while I dance. I only wobble when I slide to the EDGE.",
        _ => "Not while I dance. Beat me at my own STEPS first.",
    };

    protected override string Hint => Stage switch
    {
        1 => "Please stand on the colour his mirror ball shows, not on the one he shouts. Then he poses: strike!",
        2 => "When he slides, please step off the line. At the edge he wobbles: strike!",
        _ => "Please stand on the footprints. Then do his steps, one square each. His trousers rip: strike!",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        if (IsOpen)
        {
            if (Hits < MostHits)
            {
                StrikeAt(show, fx, fy, X, Y - 18, 14);
            }
            return;
        }
        show.Shut(X, Y - 30);
        if (Stands(floor) is var (x, y))
        {
            show.Walk(x, y);
        }
    }
}
