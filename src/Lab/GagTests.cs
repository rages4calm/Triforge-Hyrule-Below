using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_UMBRELLA=n: he has been asked n times (6: he has it). HB_PIT=frame,...: he is put over the nearest hole. HB_LIFT=frame:floor,...: the garden's
/// lift; HB_GUEST=n: with this guest. HB_BONKS=n: so many walls already. HB_IDLE=n: the chicken comes after n frames, HB_SAT=n: it sat on him n times.
internal sealed class GagTests : Part
{
    public override void Begin(bool resumed)
    {
        void Note(string name, string note)
        {
            if (Lab.Has(name))
            {
                Tower.Climb.Notes[note] = Lab.Number(name, 0);
            }
        }
        Note("UMBRELLA", "gags.umbrella");
        Note("BONKS", "gags.bonks");
        Note("SAT", "gags.chicken");
        if (Lab.Has("UMBRELLA"))
        {
            Tower.Climb.Notes["gags.holes"] = 1 + Lab.Number("HOLES", 0);
        }
        Tower.Part<LiftGuests>().Always_ = Lab.Has("GUEST") ? Lab.Number("GUEST", 0) : null;
        Tower.Part<IdleChicken>().Patience = Lab.Number("IDLE", 35 * 60);
    }

    public override void Frame(Floor floor)
    {
        foreach (var lift in Lab.List("LIFT"))
        {
            if (lift[0] == Tower.Frame)
            {
                Tower.Part<Garden>().GoTo(floor, lift[1]);
            }
        }
        if (Lab.List("PIT").Any(at => at[0] == Tower.Frame))
        {
            var storey = floor.Storey;
            for (int t = 64 * 20; t < 4096; t++)
            {
                int x = t & 63, y = t >> 6;
                if (x is > 4 and < 58 && Enumerable.Range(0, 16).All(k => storey.At(x + k % 4, y + k / 4) == Storey.Pit))
                {
                    (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(x * 8 + 8), floor.ToWorldY(y * 8));
                    return;
                }
            }
        }
    }
}
