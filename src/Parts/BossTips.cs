using Triforge.Api;

namespace HyruleBelow;

/// Whoever loses to a boss is told how he is beaten.
internal sealed partial class BossTips : Part
{
    private const string Lost = "tips.lost.";

    /// So often he has lost to the boss or the captain of this floor in this climb.
    public static int Losses(int floor) => Tower.Now.Climb.Notes.GetValueOrDefault(Lost + floor);

    /// How much help the words and the pictures in a fight give him: 0 none, 1 when he is stuck, 2 he has lost once, 3 more often. On
    /// the hard climb one less.
    public static int HelpOn(Floor floor)
    {
        if (floor == null || Options.Tips == Tips.Never)
        {
            return 0;
        }
        int help = 1 + Math.Min(2, Math.Max(Options.Tips == Tips.Always ? 1 : 0, Losses(floor.Number)));
        return Modes.IsHard ? Math.Max(1, help - 1) : help;
    }
}

/// When a boss is explained: once he has beaten somebody, from the start, or not at all.
internal enum Tips { AfterLoss, Always, Never }
