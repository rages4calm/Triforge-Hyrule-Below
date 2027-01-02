namespace HyruleBelow;

/// What can lift off on a haunted floor.
internal enum Furnishing { Pot, Bush, Stone }

/// More furniture than elsewhere, on a storey whose riddle, foes and chests have their places already. Pure logic.
/// Placed like the ordinary pots: beside a wall where there is one, in pairs, never in a way, never at an edge.
internal static class Furniture
{
    /// Ordinary: one of the floor's pots, which would stand there without all this.
    public readonly record struct Spot(int X, int Y, Furnishing What, bool Ordinary = false);

    /// So many pieces a floor has at most, with its ordinary pots.
    public const int Most = 16;

    /// others: places (tiles) that something else needs, and how far (rows and columns together) a piece keeps from each.
    /// lanes: rectangles that must stay bare (a block's way). firm: tiles that are shut by somebody who stands there.
    public static List<Spot> Make(Storey s, Rng r, IReadOnlyList<(int X, int Y, int Far)> others, IReadOnlyList<(int X, int Y, int W, int H)> lanes, IEnumerable<int> firm)
    {
        var all = s.Pots.Select(p => new Spot(p.X, p.Y, Furnishing.Pot, true)).ToList();
        var shut = firm.Where(s.Solid.Add).ToList();
        s.Whole(out _);
        int rooms = s.Rooms(), pockets = s.Pockets();
        for (int k = 0; k < 900 && all.Count < Most; k++)
        {
            // along the walls first; where there are too few, out in the room with space around it; then wherever it harms nobody
            int open = k < 260 ? 0 : k < 420 ? 1 : 2;
            int x = r.Range(5, 29), y = r.Range(Storeys.Top + 10, 57);
            if (r.Chance(50))
            {
                x = 62 - x;
            }
            if (!Fits(x, y, open))
            {
                continue;
            }
            int n = r.Below(10);
            var what = n < 4 ? Furnishing.Pot : n < 7 ? Furnishing.Bush : Furnishing.Stone;
            bool both = Math.Abs(62 - 2 * x) > 5 && Fits(62 - x, y, open) && all.Count + 1 < Most;
            if (Try(x, y, what) && both)
            {
                Try(62 - x, y, what);
            }
        }
        s.Solid.ExceptWith(shut);
        s.Whole(out _);
        return all;

        bool Fits(int x, int y, int open)
        {
            if (open == 0 && !s.NearWall(x, y, 1) || open == 1 && s.NearWall(x, y, 2))
            {
                return false;
            }
            int around = open == 1 ? 3 : open == 2 ? 2 : 1;
            for (int j = y - around; j < y + 2 + around; j++)
            {
                for (int i = x - around; i < x + 2 + around; i++)
                {
                    int t = j * 64 + i;
                    bool mine = i >= x && i < x + 2 && j >= y && j < y + 2;
                    if (!mine && open != 1 && s.At(i, j) == Storey.Wall)
                    {
                        continue;
                    }
                    if (s.At(i, j) != Storey.Floor || s.Body.Contains(t) || s.Rim.Contains(t) || s.Solid.Contains(t) || (mine || open != 2) && s.Kind[t] != 0 || s.Seam.ContainsKey(t) || mine && StoreyDraw.Own(s, t))
                    {
                        return false;
                    }
                }
            }
            return !AtStairs(s.Down, s.HasDown) && !AtStairs(s.Up, s.HasUp) && !others.Any(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) < p.Far)
                && !lanes.Any(l => x + 2 > l.X && x < l.X + l.W && y + 2 > l.Y && y < l.Y + l.H)
                && all.TrueForAll(p => Math.Max(Math.Abs(p.X - x), Math.Abs(p.Y - y)) >= 3);

            bool AtStairs((int X, int Y) at, bool there) => there && Math.Abs(x - at.X - 1) < 7 && Math.Abs(y - at.Y - 4) < 9;
        }

        bool Try(int x, int y, Furnishing what)
        {
            s.Put(x, y, 2, 2);
            if (s.Whole(out _) && s.Rooms() <= rooms && s.Pockets() <= pockets)
            {
                all.Add(new Spot(x, y, what));
                return true;
            }
            for (int k = 0; k < 4; k++)
            {
                s.Body.Remove((y + k / 2) * 64 + x + k % 2);
            }
            return false;
        }
    }
}
