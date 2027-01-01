namespace HyruleBelow;

/// What the building page works on, and who pays for it.
internal sealed class BuildJob
{
    /// Changed in place. The page never leaves it broken: it can be closed at any moment.
    public Blueprint Tower;

    /// The floor it opens with (1 is the lowest); afterwards the one he left it with.
    public int Floor;

    /// What he has. Null: everything is free.
    public Func<int> Rupees;

    /// Takes so many rupees; a negative number gives them back.
    public Action<int> Pay;

    /// Why he cannot have this (not unlocked yet, ...), in one short line; null: he can. Null itself: he can have everything.
    public Func<BuildItem, string> Refuse;

    /// The page was closed.
    public Action Closed;
}
