using Triforge.Api;

namespace HyruleBelow;

/// Something big stands there: nobody walks through it, and it hurts nobody.
internal static class OwnBulk
{
    /// Out of it at the nearest side that has floor, a few pixels a frame. x, y: its foot; back and front: how far its floor goes.
    public static void KeepOut(Floor floor, float x, float y, int halfWide, int back = 16, int front = 8)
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
        float left = lx - (x - halfWide), right = x + halfWide - lx, up = ly - (y - back), down = y + front - ly;
        float least = Math.Min(Math.Min(left, right), Math.Min(up, down));
        if (least <= 0)
        {
            return;
        }
        int step = (int)Math.Ceiling(Math.Min(3, least));
        foreach (var (far, dx, dy) in new[] { (left, -1, 0), (right, 1, 0), (up, 0, -1), (down, 0, 1) }.OrderBy(s => s.Item1))
        {
            if (FightTools.IsFloor(floor, lx + dx * (far + 8), ly + dy * (far + 8)))
            {
                (Game.Link.X, Game.Link.Y) = (Game.Link.X + dx * step, Game.Link.Y + dy * step);
                return;
            }
        }
    }
}
