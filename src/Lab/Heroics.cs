using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_XP=frame:amount,... HB_FOEBAR=frame:now:most,...
internal sealed class Heroics : Part
{
    public override void Frame(Floor floor)
    {
        foreach (int[] at in Lab.List("XP").Where(at => at[0] == Tower.Frame))
        {
            Tower.Part<Levels>().Gain(at[1], Game.Link.X + 50, Game.Link.Y + 20);
        }
        foreach (int[] at in Lab.List("FOEBAR").Where(at => at[0] == Tower.Frame))
        {
            Tower.Part<Hud>().ShowFoe("Iron Ball Captain", at[1], at[2]);
        }
    }
}
