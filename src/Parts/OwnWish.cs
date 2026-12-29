namespace HyruleBelow;

/// Where somebody who has understood a boss would stand now (his feet, room pixels), and what he would strike at. Only the
/// robot of the tests asks for it, to prove that the boss can be beaten.
internal sealed record Wish(float X, float Y, (float X, float Y)? Strikes = null);

/// A boss who can say so.
internal interface IWished
{
    /// Null: stay where you are, out of the way of what flies about.
    Wish Wish(Floor floor);

    /// What he does now, for the log.
    string Now { get; }

    /// What to keep away from, and how far.
    IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor);
}
