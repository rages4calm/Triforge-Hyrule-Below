using Triforge.Api;

namespace HyruleBelow;

/// How Count Taxula is explained: what he says himself, the tower's word, and the show.
internal sealed partial class AuditFight
{
    public override int Stage => Math.Clamp(_part, 1, 3);
    protected override bool CanBeMet => IsSolid && !(_does == Does.Waits && Age < 30);

    protected override string Why => Stage switch
    {
        1 => "By appointment only. You will find me when there are FOUR of me. I have no SHADOW.",
        2 => "By appointment only. And never send me a WRONG sum!",
        _ => "By appointment only. After my LAST landing I may need a rest.",
    };

    protected override string Hint => Stage switch
    {
        1 => "When there are four of him, please strike the one without a shadow.",
        2 => "Please check his sums. Strike the paper with the wrong one, and it flies back at him.",
        _ => "Please stay out of the red ring. After his last landing he is out of breath: strike!",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        if (IsOpen)
        {
            if (Hits < MostHits)
            {
                StrikeAt(show, fx, fy, X, Y - 18, Flesh.Wide / 2);
            }
        }
        else if (_forms.Find(f => f.IsWrong && !f.Back) is { } form)
        {
            StrikeAt(show, fx, fy, form.X, form.Y, 12);
        }
        else if (CanBeMet)
        {
            show.Shut(X, Y - 26);
        }
    }
}
