using Triforge.Api;

namespace HyruleBelow.Lab;

/// The floor he plays several times: he rings, and with each take he goes to the next plate of the proven order and stays.
/// HB_LAZY=1: in the first go he stands still in the last take (it must come again); HB_ANEW=1: he rings once in the middle.
internal static partial class Guides
{
    private static int s_begun, s_told = -1;

    public static int Repeated(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var again = floor.Storey.Again;
        var (runs, take, rings) = Tower.Now.Part<Repeat>().State;
        if (runs && take != s_told)
        {
            s_told = take;
            s_begun += take == 0 ? 1 : 0;
            Tower.Say($"REPEAT floor {floor.Number}: take {take + 1} of {again.Takes} begins at frame {Tower.Now.Frame}, he is at {floor.LinkAt}");
        }
        if (rings || runs && take == 1 && Lab.Has("ANEW") && s_begun < 2)
        {
            // (from below, or from wherever there is room beside it)
            var (bx, by) = again.Bell;
            (int X, int Y, Buttons Key, Facing Looks)[] sides = [(bx, by + 2, Buttons.Up, Facing.Up), (bx + 2, by, Buttons.Left, Facing.Left), (bx - 2, by, Buttons.Right, Facing.Right), (bx, by - 2, Buttons.Down, Facing.Down)];
            var side = sides.First(s => floor.StandTile(s.X, s.Y) && !again.Marks.Contains((s.X, s.Y)));
            int keys = walk([(side.X, side.Y)]);
            if (keys == 0)
            {
                bool looks = Game.Link.Facing == side.Looks;
                keys = (int)side.Key | (looks && Tower.Now.Frame % 24 < 8 ? (int)Buttons.B : 0);
            }
            return keys;
        }
        if (!runs || take == again.Takes - 1 && Lab.Has("LAZY") && Tower.Now.Frame < Lab.Number("LAZY", 0))
        {
            return 0;
        }
        return walk([again.Plates[again.Order[take]]]);
    }
}
