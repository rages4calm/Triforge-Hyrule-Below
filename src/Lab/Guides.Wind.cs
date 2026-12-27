using Triforge.Api;

namespace HyruleBelow.Lab;

// The wind's riddle: which gust comes next, and from which side he has to strike the weathercock for it.
internal static partial class Guides
{
    private static int WindRiddle(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var wind = Tower.Now.Part<Wind>();
        var s = floor.Storey;
        if (wind.BallCell is not { } ball)
        {
            // (he must not stand in the ball's way: a few steps aside, as anybody would)
            var (called, age) = wind.Called;
            return age is > 4 and < 34 ? (int)(called.X != 0 ? Buttons.Down : Buttons.Right) : 0;
        }
        (int X, int Y)? next = null;
        for (int k = 0; k < s.Plates.Count && next == null; k++)
        {
            next = wind.IsDone(k) ? null : TrickPlan.NextWind(s, ball, s.Plates[k]);
        }
        if (next == null)
        {
            // from here it never comes there: over an edge with it
            var steps = TrickPlan.Rolls(s, ball);
            foreach (var at in steps.OrderBy(p => p.Value.Step).Select(p => p.Key))
            {
                if (s.Winds.Where(w => !s.Roll(at, w).Rests).Select(w => ((int X, int Y)?)w).FirstOrDefault() is { } over)
                {
                    next = at == ball ? over : TrickPlan.NextWind(s, ball, at);
                    break;
                }
            }
        }
        if (next is not { } way)
        {
            return 0;
        }
        var (lx, ly) = floor.LinkAt;
        (int X, int Y) from = (s.Cock.X - 2 * way.X, s.Cock.Y - 2 * way.Y);
        if (Math.Abs(lx - from.X * 8) > 4 || Math.Abs(ly + 8 - from.Y * 8) > 4)
        {
            Paths.InTheWay = ball;
            int keys = walk([from]);
            Paths.InTheWay = null;
            return keys;
        }
        int face = (int)(way.X > 0 ? Buttons.Right : way.X < 0 ? Buttons.Left : way.Y > 0 ? Buttons.Down : Buttons.Up);
        int beat = Tower.Now.Frame % 30;
        return beat < 5 ? face : beat < 8 ? face | (int)Buttons.B : 0;
    }

    /// Before a gust, and while it blows: to a calm place, or to one with floor enough behind him. null: go on with whatever it was.
    public static int? BeforeTheWind(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        const int room = 7;
        var wind = Tower.Now.Part<Wind>();
        if (floor.Storey.Winds.Count == 0 || floor.Storey.IsRiddle || wind.Until > 80)
        {
            return null;
        }
        var way = wind.Direction;
        bool Safe(int x, int y)
        {
            if (wind.IsCalm(x * 8 + 8, y * 8 + 8))
            {
                return true;
            }
            for (int d = 1; d <= room; d++)
            {
                if (floor.Storey.At(x + (way.X > 0 ? 1 : 0) + way.X * d, y + (way.Y > 0 ? 1 : 0) + way.Y * d) is Storey.Air or Storey.Pit)
                {
                    return false;
                }
            }
            return true;
        }
        var (lx, ly) = floor.LinkAt;
        if (Safe(lx + 4 >> 3, ly + 12 >> 3))
        {
            return wind.Until < 30 && wind.IsCalm(lx + 8, ly + 16) && floor.Storey.IsOutside(lx + 8 >> 3, ly + 16 >> 3) ? 0 : null;
        }
        var places = new List<(int X, int Y)>();
        for (int i = 0; i < 4096; i++)
        {
            if (floor.StandTile(i & 63, i >> 6) && !Paths.IsEdge(floor.Storey, i & 63, i >> 6) && Safe(i & 63, i >> 6))
            {
                places.Add((i & 63, i >> 6));
            }
        }
        return walk(places);
    }

    private static int? ToShelter(Floor floor, IReadOnlyList<(int X, int Y)> goals, Func<IReadOnlyList<(int X, int Y)>, int> walk) => null;
}
