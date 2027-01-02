using Triforge.Api;

namespace HyruleBelow;

/// Several Links in one tower: falls, last hearts, gifts, and who counts.
internal sealed class Companions : Part
{
    /// Somebody else than Game.Link is on his feet: nothing is lost yet.
    public static bool OthersStand() => Crew.IsMany && Crew.All.Any(p => !p.IsCurrent && Crew.Stands(p));

    /// Those who lie there or only watch stand up, with all hearts.
    public static void EverybodyUp()
    {
        for (int k = 0; Crew.IsMany && k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if (one.IsDown || one.IsSpectator)
            {
                one.GetUp(Game.Memory.link_health_capacity);
            }
        }
    }

    private const string LastTurn = "crew.turn";

    /// Who takes the next gift (his place in an array): one after the other, those who stand, and only who can be asked.
    public static int NextAtTheCards()
    {
        if (!Crew.IsMany)
        {
            return 0;
        }
        var notes = Tower.Climb.Notes;
        int last = notes.GetValueOrDefault(LastTurn, Crew.Most);   // (1 to 4; the first time it is the first one's)
        for (int k = 1; k <= Crew.Most; k++)
        {
            int next = (last - 1 + k) % Crew.Most;
            if (next < Crew.Count && Crew.Stands(Crew.All[next]) && !Crew.ByComputer[next])
            {
                notes[LastTurn] = next + 1;
                return next;
            }
        }
        return Crew.First.Number - 1;
    }
}
