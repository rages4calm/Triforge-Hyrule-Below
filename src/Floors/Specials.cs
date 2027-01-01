namespace HyruleBelow;

/// What 2.0 puts onto some floors of a tower besides the block's trick.
internal enum Special
{
    None,

    /// He plays it several times, and his earlier selves are still in there (Parts/Repeat). A storey of its own, no trick.
    Repeat,

    /// Made of a piece of the real Hyrule, which is missing in the land below (Parts/Stolen). A storey of its own, no trick.
    Stolen,

    /// Pots, bushes and stones that lift off and come at him (Parts/Haunted). An ordinary floor with its trick.
    Haunted,

    /// Foes that are seen only in lamplight (Parts/LightsOut). An ordinary floor with its trick.
    LightsOut,
}

/// Which floor is special. Pure logic: the same tower always has the same ones. Climbs from version 2.0 on (Climb.Rules 5).
internal static partial class Specials
{
    /// Set as a climb begins (Tower.Begin): a climb that began before keeps its floors as they were.
    public static bool On { get; set; }

    public static Special Of(ulong seed, int floor)
    {
        if (!On || floor is < 11 or > 99 || Puzzles.Of(seed, floor).What != Puzzle.None)
        {
            return Special.None;
        }
        int block = (floor - 1) / 10, step = (floor - 1) % 10 + 1;
        return step switch
        {
            2 when block % 2 == 1 => Special.Stolen,        // 12, 32, 52, 72, 92
            3 when block % 2 == 0 => Special.Repeat,        // 23, 43, 63, 83
            1 or 7 or 9 when block >= 2 && step == Step(seed, block, 0) => Special.Haunted,      // one in each block from 21 on
            1 or 7 or 9 when block >= 4 && step == Step(seed, block, 1) => Special.LightsOut,    // one in each block from 41 on
            _ => Special.None,
        };
    }

    /// It has a storey of its own and no trick.
    public static bool Owns(ulong seed, int floor) => Of(seed, floor) is Special.Repeat or Special.Stolen;

    /// That storey; null: an ordinary one. q: the block's outline, the stairs up at q.B, the stairs down at q.A (as TrickPlan.Own).
    public static Storey Own(ulong seed, int floor, Storeys.Section q) => Of(seed, floor) switch
    {
        Special.Repeat => RepeatOwn(seed, floor, q),
        Special.Stolen => StolenOwn(seed, floor, q),
        _ => null,
    };

    // the k-th of the three steps, in an order of the block's own
    private static int Step(ulong seed, int block, int k)
    {
        var r = new Rng(seed, block, Rng.Purpose("specials"));
        int first = r.Below(3), second = (first + 1 + r.Below(2)) % 3;
        return new[] { 1, 7, 9 }[k == 0 ? first : second];
    }
}
