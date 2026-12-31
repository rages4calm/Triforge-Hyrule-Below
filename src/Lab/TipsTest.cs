using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_LOST=floor:times: he has lost so often to the boss of this floor already. HB_CARD=1: every page of every report and card is
/// drawn once, and it is said when one is higher or wider than the screen has room for.
internal sealed class TipsTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new TipsTest());
#pragma warning restore CA2255

    public override void Begin(bool resumed)
    {
        foreach (var lost in Lab.List("LOST"))
        {
            Tower.Climb.Notes["tips.lost." + lost[0]] = lost[1];
        }
        if (Lab.Has("CARD"))
        {
            BossTips.Measure();
        }
    }
}
