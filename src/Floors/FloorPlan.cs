namespace HyruleBelow;

internal enum FloorKind
{
    /// halls and passages
    Rooms,
    /// the 4th floor of a block: a treasure, no danger
    Treasure,
    /// the 5th: a captain on an open platform
    Captain,
    /// the 10th: a boss on an open platform, a garden once he is beaten
    Boss,
    /// a rest place from the beginning (95)
    Garden,
    /// floor and sky change places
    Star,
    /// two platforms, a bridge of cloud
    Cloud,
    /// 0: the castle's lawn before the door
    Courtyard,
    /// 100
    Roof,
}

/// What opens the stairs up.
internal enum Goal
{
    Open, Foes, Captain, Boss, Switch, Lamps, Key,

    /// the floor's trick is the riddle: its part counts (FloorPlan.Done of Count)
    Trick,
}

/// What stands on a floor besides its walls. The parts fill it in Part.Plan: pure logic, the same for the same tower.
internal sealed class FloorPlan
{
    public Goal Goal = Goal.Open;

    /// Free places for foes the floor itself offers (room pixels, at most six, away from the stairs and from each other).
    public readonly List<(int X, int Y)> Places = new();

    /// How far the riddle of the floor's trick is (Goal.Trick), as its part counts while he is here.
    public int Count, Done;

    public readonly List<PlannedFoe> Foes = new();
    public readonly List<PlannedFind> Loot = new();
}

/// A foe of the plan: its kind (EnemyId) and the left upper corner of its 16 x 16 body, in room pixels.
internal sealed class PlannedFoe
{
    public int Kind;
    public int X;
    public int Y;
    public bool Elite;
}

/// Something to find: what (the part that puts it here decides the words) and where, in room pixels.
internal sealed class PlannedFind
{
    public string What = "";
    public int X;
    public int Y;
}
