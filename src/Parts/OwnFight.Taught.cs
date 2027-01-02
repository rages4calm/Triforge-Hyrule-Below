using Triforge.Api;

namespace HyruleBelow;

/// A fight that can say what somebody does who has understood its trick (for the playing robot of the tests).
internal interface ITaught
{
    /// What the boss does now, by its name.
    string Now { get; }

    /// Where his feet go now, and whether he strikes (at this place) once he stands there. Null: what one always does.
    (float X, float Y, (float X, float Y)? Strikes)? Wish(Floor floor);
}

/// Things in a fight that stand on the floor like furniture.
internal static class Solid
{
    /// Nobody walks through it: Link is pushed out of this box round its foot, at the nearest side that has floor.
    public static void KeepOut(Floor floor, float x, float y, int halfWide, int back, int front)
    {
        if (Crew.IsMany)
        {
            KeepAllOut(floor, x, y, halfWide, back, front);
        }
        else
        {
            KeepHimOut(floor, x, y, halfWide, back, front);
        }
    }

    private static void KeepAllOut(Floor floor, float x, float y, int halfWide, int back, int front) => Crew.Each(_ => KeepHimOut(floor, x, y, halfWide, back, front));

    private static void KeepHimOut(Floor floor, float x, float y, int halfWide, int back, int front)
    {
        if (Game.Link.State != LinkState.Ground || Game.Memory.link_incapacitated_timer > 0)
        {
            return;
        }
        var (lx, ly) = FightTools.Feet(floor);
        (float Far, int Dx, int Dy)[] sides = [(lx - (x - halfWide), -1, 0), (x + halfWide - lx, 1, 0), (ly - (y - back), 0, -1), (y + front - ly, 0, 1)];
        float least = sides.Min(s => s.Far);
        if (least <= 0)
        {
            return;
        }
        int step = (int)Math.Ceiling(Math.Min(3, least));
        foreach (var (far, dx, dy) in sides.OrderBy(s => s.Far))
        {
            if (FightTools.IsFloor(floor, lx + dx * (far + 8), ly + dy * (far + 8)))
            {
                (Game.Link.X, Game.Link.Y) = (Game.Link.X + dx * step, Game.Link.Y + dy * step);
                return;
            }
        }
    }
}
