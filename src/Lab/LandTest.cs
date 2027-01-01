using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_LANDS=1: whoever falls to any place of a floor, every 4 pixels: does a way lead from where he
/// lands to the stairs, in a garden to its middle, or at least over an edge? HB_ONLY=floor: only that one. HB_GARDENS=1: only the gardens.
/// HB_GROWS=1 (with HB_FLOOR=20): the garden grows while he stands on the ledge behind its hedge; then he walks along it and in (HB_KEYS=0: he stays). HB_GROWS=2: on the other side. HB_UP=1: by the top.
internal sealed class LandTest : Part
{
    private static HashSet<(int X, int Y)> From(Floor floor, int x, int y)
    {
        var seen = new HashSet<(int X, int Y)> { (x, y) };
        var next = new Queue<(int X, int Y)>(seen);
        while (next.TryDequeue(out var at))
        {
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (floor.StandTile(at.X + dx, at.Y + dy) && seen.Add((at.X + dx, at.Y + dy)))
                {
                    next.Enqueue((at.X + dx, at.Y + dy));
                }
            }
        }
        return seen;
    }

    private static bool Leads(Floor floor, HashSet<(int X, int Y)> part)
    {
        var (ex, ey) = floor.NearestStand(floor.Entry.X, floor.Entry.Y);
        if (part.Contains((ex >> 3, ey >> 3)))
        {
            return true;
        }
        if (floor.IsGarden || floor.Number == 0)
        {
            return false;
        }
        return part.Any(p => new[] { (2, 0), (2, 1), (-1, 0), (-1, 1), (0, 2), (1, 2), (0, -1), (1, -1) }.Any(d => floor.KindFor((p.Y + d.Item2 & 63) * 64 + (p.X + d.Item1 & 63)) == TileBehavior.Pit))
            || floor.Storey.HasUp && part.Any(p => Math.Abs(p.X - floor.Storey.Up.X - 1) < 3 && p.Y < floor.Storey.Up.Y + 8);
    }

    private static void Run(Floor here)
    {
        int places = 0, floors = 0, gardens = 0;
        for (int f = 0; f < 100; f++)
        {
            if (Lab.Number("ONLY", -1) is >= 0 and var only && f != only || Lab.Has("GARDENS") && f % 10 != 0 && f != 95)
            {
                continue;
            }
            var floor = Tower[f];
            bool near = Math.Abs(f - here.Number) < 4;
            if (!near)
            {
                floor.Record.Open = true;
                floor.ForgetPicture();
            }
            _ = floor.Level;
            floors++;
            gardens += floor.IsGarden ? 1 : 0;
            var parts = new List<(HashSet<(int X, int Y)> Tiles, bool Leads)>();
            var bad = new Dictionary<int, (int Count, int X0, int X1, int Y0, int Y1)>();
            int moved = 0;
            for (int y = 0; y < 504; y += 4)
            {
                for (int x = 0; x < 504; x += 4)
                {
                    var (lx, ly) = floor.Landing(x, y);
                    int k = parts.FindIndex(p => p.Tiles.Contains((lx >> 3, ly >> 3)));
                    if (k < 0)
                    {
                        k = parts.Count;
                        var part = From(floor, lx >> 3, ly >> 3);
                        parts.Add((part, Leads(floor, part)));
                    }
                    places++;
                    moved += parts[k].Leads && floor.Storey.Catch == null && floor.Stand(x, y) && (lx, ly) != (x, y) ? 1 : 0;
                    if (!parts[k].Leads)
                    {
                        (int Count, int X0, int X1, int Y0, int Y1) b = bad.GetValueOrDefault(k, (0, 999, 0, 999, 0));
                        bad[k] = (b.Count + 1, Math.Min(b.X0, lx), Math.Max(b.X1, lx), Math.Min(b.Y0, ly), Math.Max(b.Y1, ly));
                    }
                }
            }
            if (floor.IsGarden || bad.Count > 0)
            {
                Tower.Say($"LANDS {Tower.Climb.Seed}/{f} {floor.Storey.Name}: {parts.Count} parts ({string.Join(" ", parts.Select(p => p.Tiles.Count))}), stood well but moved {moved}" + string.Concat(bad.Values.Select(b => $"; SHUT IN from {b.Count} places, x {b.X0}-{b.X1}, y {b.Y0}-{b.Y1}")));
            }
            if (!near)
            {
                floor.ForgetPicture();
            }
        }
        Tower.Say($"LANDS done: tower {Tower.Climb.Seed}, {floors} floors, {gardens} gardens, {places} falls");
        Robot.Finished = true;
    }

    public override void Frame(Floor floor)
    {
        if (Lab.Has("LANDS") && Tower.Frame == 60)
        {
            Run(floor);
            return;
        }
        if (Lab.Has("LEDGE"))   // HB_LEDGE=400 (or 96), with HB_FLOOR=95: he stands behind the hedge of a garden, as in a file from before 1.4.3
        {
            if (Tower.Frame == 90)
            {
                Game.Link.X = floor.ToWorldX(Lab.Number("LEDGE", 400));
                Game.Link.Y = floor.ToWorldY(300);
            }
            if (Tower.Frame is 91 or 119 or 125 or 200)
            {
                Tower.Say($"LEDGE {Tower.Frame}: he is at {floor.LinkAt}");
            }
            Robot.Finished |= Tower.Frame > 200;
            return;
        }
        if (!Lab.Has("GROWS") || floor.Platform == null)
        {
            return;
        }
        int side = Lab.Number("GROWS", 1) == 1 ? 1 : -1, t = Tower.Frame;
        if (t == 30)
        {
            Game.Link.X = floor.ToWorldX(side > 0 ? Lab.Number("LEDGEX", 400) : Lab.Number("LEDGEX", 96));
            Game.Link.Y = floor.ToWorldY(Lab.Number("LEDGEY", 300));
        }
        if (t == 40)
        {
            floor.Grow(256, 256);
        }
        if (t > 40)
        {
            Robot.Keys = Lab.Number("KEYS", 1) == 0 || t < 460 ? 0 : t < 526 ? (int)(Lab.Has("UP") ? Buttons.Up : Buttons.Down) : t > 600 ? 0 : (int)(side > 0 ? Buttons.Left : Buttons.Right);   // (along the ledge, then in)
        }
        if (t % 60 == 40 && t > 400)
        {
            var (lx, ly) = floor.LinkAt;
            Tower.Say($"GROWS {t}: he is at {lx},{ly}, {(floor.Inside().Contains((ly + 8 >> 3) * 64 + (lx >> 3)) ? "in the garden" : "outside")}, grown {floor.Platform.Grown}");
        }
        Robot.Finished |= t > 1000;
    }
}
