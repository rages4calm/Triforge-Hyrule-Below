namespace HyruleBelow.Lab;

/// What the playing robot knows about the tricks: how a trick's riddle is done, and what to do when there is no way on foot.
/// walk: the keys for a step on foot to the nearest of these places (0: there is no way, or he is there).
internal static partial class Guides
{
    /// The next keys for the riddle of the floor's trick (Goal.Trick).
    public static int Riddle(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk) => floor.Storey.Puzzle != Puzzle.None ? Riddles(floor) : floor.Storey.Trick switch
    {
        Trick.Crumble => Field(floor, walk),
        Trick.Star => StarRiddle(floor, walk),
        Trick.Cloud => FerryRiddle(floor, walk),
        Trick.Edge => WindRiddle(floor, walk),
        _ => 0,
    };

    /// He wants to get to one of these places and cannot walk there now. (null: nothing to be done, he waits.)
    public static int? Stuck(Floor floor, IReadOnlyList<(int X, int Y)> goals, Func<IReadOnlyList<(int X, int Y)>, int> walk) => floor.Storey.Trick switch
    {
        Trick.Crumble => OffTheStones(floor, walk),
        Trick.Star => ToStar(floor, goals, walk),
        Trick.Cloud => ToFerry(floor, goals, walk),
        Trick.Edge => ToShelter(floor, goals, walk),
        Trick.Blocks => ToOrb(floor, goals, walk),
        _ => null,
    };

    // every stone once, in the order of the answer
    private static int Field(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var answer = floor.Storey.Answer;
        var stones = Tower.Now.Part<Crumble>();
        if (stones.Walked == 0 && stones.Standing == null)
        {
            s_back = floor.LinkAt.X < 248 == floor.Storey.Up.X < 32;
        }
        if (s_back)
        {
            answer = [.. answer];   // (he is on the other side already: the same way from its end)
            answer.Reverse();
        }
        if (stones.Walked == 0 && stones.Standing == null)
        {
            var (x, y) = Crumble.Place(answer[0]);
            return walk([(x / 8 + 1, y / 8 + 1)]);
        }
        for (int k = 0; k + 1 < answer.Count; k++)
        {
            if (stones.Standing == Crumble.Place(answer[k]))
            {
                var (x, y) = Crumble.Place(answer[k + 1]);
                return walk([(x / 8 + 1, y / 8 + 1)]);
            }
        }
        // from the last one to the bank; or he waits there until they are all back
        var bank = s_back ? floor.Storey.Down : floor.Storey.Up;
        return walk([(bank.X + 1, bank.Y + 7)]);
    }

    private static bool s_back;

    // the stones that would lead there are gone for now: not on one of those that still hang
    private static int? OffTheStones(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var firm = new List<(int X, int Y)>();
        for (int i = 0; i < 4096; i++)
        {
            if (floor.StandTile(i & 63, i >> 6) && floor.Storey.IsFirm(i & 63, i >> 6) && !Paths.IsEdge(floor.Storey, i & 63, i >> 6))
            {
                firm.Add((i & 63, i >> 6));
            }
        }
        return walk(firm);
    }
}
