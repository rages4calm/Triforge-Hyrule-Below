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

    /// What needs its own place. Others: places (tiles), and how far (rows and columns together) a piece keeps from each.
    /// Lanes: rectangles that must stay bare (a block's way). Firm: tiles that are shut by somebody who stands there.
    public sealed record Needs(List<(int X, int Y, int Far)> Others, List<(int X, int Y, int W, int H)> Lanes, List<int> Firm);

    /// All that the other parts have planned for this floor.
    public static Needs Around(Floor floor)
    {
        var s = floor.Storey;
        var others = new List<(int X, int Y, int Far)>();
        void Keep(IEnumerable<(int X, int Y)> places, int far = 6) => others.AddRange(places.Select(p => (p.X, p.Y, far)));
        Keep(floor.Plan.Loot.Select(l => (l.X / 8, l.Y / 8)));
        Keep(floor.Plan.Foes.Select(f => (f.X / 8, f.Y / 8)), 4);
        Keep(s.Chests);
        Keep(s.Torches, 4);
        Keep(s.Finds.Select(f => (f.X + 1, f.Y + 1)), 7);
        Keep(s.Stars);
        Keep(s.Ferries.SelectMany(f => new[] { f.From, f.To }));
        // who else stands here, and what is shut by him
        var firm = new List<int>();
        void Person((int X, int Y)? at, int wide)
        {
            if (at is { } place)
            {
                others.Add((place.X + wide / 2, place.Y, 6 + wide / 2));
                firm.AddRange(Enumerable.Range(0, wide * 2).Select(k => (place.Y + k / wide) * 64 + place.X + k % wide));
            }
        }
        Person(Tower.Now.Part<Gerald>().PlaceOn(floor), Tower.Now.Part<Gerald>().FirmOn(floor));
        Person(Tower.Now.Part<Complaints>().PlaceOn(floor), 0);
        if (Tower.Now.Part<Rival>().PlaceOn(floor) is { } rival)
        {
            Person((rival.X, rival.Y), rival.Firm);
        }
        if (floor.Plan.Loot.Find(l => l.What == "captive") is { } cage)
        {
            Person((cage.X / 8, cage.Y / 8), 2);
        }
        var lanes = new List<(int X, int Y, int W, int H)>();
        if (Tower.Now.Part<Goals>().SetupOf(floor) is { } set)
        {
            Keep(set.Lamps.Concat(set.Plates).Append(set.Key).Append(set.Target));
            if (set.Block is { } block)
            {
                // (he walks round it, and it slides to there)
                int left = Math.Min(block.X, set.Target.X) - 4, top = Math.Min(block.Y, set.Target.Y) - 4;
                lanes.Add((left, top, Math.Abs(block.X - set.Target.X) + 10, Math.Abs(block.Y - set.Target.Y) + 10));
            }
        }
        return new(others, lanes, firm);
    }

    /// most: no more than these, with what is there already. apart: so many tiles between two of them.
    public static List<Spot> Make(Storey s, Rng r, Needs needs, IEnumerable<Spot> already = null, int most = Most, int apart = 3)
    {
        var (others, lanes, firm) = needs;
        var all = (already ?? s.Pots.Select(p => new Spot(p.X, p.Y, Furnishing.Pot, true))).ToList();
        var shut = firm.Where(s.Solid.Add).ToList();
        s.Whole(out _);
        int rooms = s.Rooms(), pockets = s.Pockets();
        for (int k = 0; k < 900 && all.Count < most; k++)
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
            bool both = Math.Abs(62 - 2 * x) > 5 && Fits(62 - x, y, open) && all.Count + 1 < most;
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
                && all.TrueForAll(p => Math.Max(Math.Abs(p.X - x), Math.Abs(p.Y - y)) >= apart);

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

    /// One that stands at this place (pixels of the room) on a floor one can see; up: so many frames ago it came out of the ground.
    public static void Show(Floor floor, Pic pic, int x, int y, int up = 99)
    {
        bool here = Tower.Now.Here == floor, visit = here || Tower.Now.Here == null && Tower.Now.Shown == floor;
        float deep = (Tower.Now.Height - floor.Number) * Tower.Now.View.Step;
        if (here)
        {
            int hop = up < 16 ? (int)(7 * MathF.Sin(up / 16f * MathF.PI)) : 0;
            Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX(x), floor.ToWorldY(y - hop), floor.ToWorldY(y + pic.H - 2));
            return;
        }
        if (deep < 1 && (Tower.Now.Here != null || !visit && Tower.Now.Trip is not { Way: HyruleBelow.Way.Stairs } || deep < -7))
        {
            return;   // (a floor above him)
        }
        if (Tower.Now.Here != null || deep < 32 || Tower.Now.Known(floor.Number + 1) is not { } over || over.Storey.At(x + 8 >> 3, y + 8 >> 3) is Storey.Pit or Storey.Air)
        {
            Tower.Now.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep, 1, 0, 0) { Behind = Tower.Now.Here != null });
        }
    }
}
