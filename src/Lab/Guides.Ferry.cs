using Triforge.Api;

namespace HyruleBelow.Lab;

// The clouds: which bell leads on, how he strikes it, how he stands on what it brings, and how he gets off again.
internal static partial class Guides
{
    private const int CloudUp = (int)Buttons.Up, CloudDown = (int)Buttons.Down, CloudLeft = (int)Buttons.Left, CloudRight = (int)Buttons.Right;

    private static int[] s_parts = new int[4096];   // the pieces of the floor one can walk about on
    private static Floor s_partsOf;
    private static int s_partsAt = -999, s_struckAt;

    // the riddle: a light on this island, or the next one by cloud
    private static int FerryRiddle(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var lights = floor.Storey.Lights.Where((_, k) => (floor.Record.Notes.GetValueOrDefault("cloud.lights") >> k & 1) == 0).ToList();
        if (lights.Count == 0)
        {
            return 0;
        }
        return lights.Exists(l => Part(floor, l.X, l.Y) == Part(floor)) && OnACloud(floor) == null ? walk(lights) : OnACloud(floor) ?? ToFerry(floor, lights, walk) ?? 0;
    }

    private static int Part(Floor floor, int x, int y) => (uint)x < 64 && (uint)y < 64 ? s_parts[y * 64 + x] : 0;

    private static int Part(Floor floor)
    {
        Parts(floor);
        var (lx, ly) = floor.LinkAt;
        for (int ring = 0; ring < 3; ring++)
        {
            for (int k = 0; k < 25; k++)
            {
                int dx = k % 5 - 2, dy = k / 5 - 2;
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == ring && Part(floor, (lx + 4) / 8 + dx, (ly + 12) / 8 + dy) is > 0 and var part)
                {
                    return part;
                }
            }
        }
        return 0;
    }

    private static void Parts(Floor floor)
    {
        if (s_partsOf == floor && Tower.Now.Frame - s_partsAt < 200)
        {
            return;
        }
        (s_partsOf, s_partsAt) = (floor, Tower.Now.Frame);
        Array.Clear(s_parts);
        int count = 0;
        var next = new Stack<int>();
        for (int i = 0; i < 4096; i++)
        {
            if (s_parts[i] != 0 || !floor.StandTile(i & 63, i >> 6))
            {
                continue;
            }
            s_parts[i] = ++count;
            next.Push(i);
            while (next.TryPop(out int t))
            {
                foreach (int n in new[] { t - 1, t + 1, t - 64, t + 64 })
                {
                    if (n is >= 0 and < 4096 && s_parts[n] == 0 && floor.StandTile(n & 63, n >> 6))
                    {
                        s_parts[n] = count;
                        next.Push(n);
                    }
                }
            }
        }
    }

    private static int To(float dx, float dy, float loose) => (dx > loose ? CloudRight : dx < -loose ? CloudLeft : 0) | (dy > loose ? CloudDown : dy < -loose ? CloudUp : 0);

    /// He stands on a cloud: in its middle until it has brought him, then off it. Null: he does not.
    public static int? OnACloud(Floor floor)
    {
        var ferry = Tower.Now.Part<Ferry>();
        if (floor.Storey.Trick != Trick.Cloud || ferry.Under is not { } under)
        {
            return null;
        }
        if (under.Brought && floor.Stand(floor.LinkAt.X, floor.LinkAt.Y + 8))
        {
            return null;   // (he is on the planks already)
        }
        if (Lab.Has("TELL") && Tower.Now.Frame % 120 == 0)
        {
            Tower.Say($"CLOUD under him, he is at {floor.LinkAt}: {ferry.Told}, lights {floor.Record.Notes.GetValueOrDefault("cloud.lights")}");
        }
        if (under.Brought)
        {
            return To(-under.Dock.Out.X, -under.Dock.Out.Y, .5f);
        }
        var (lx, ly) = floor.LinkAt;
        return To(under.X - lx - 8, under.Y - ly - 16, 4) | (floor.Storey.Skyways.Exists(w => w.Storms.Count > 0) && Tower.Now.Frame % 24 < 3 ? (int)Buttons.B : 0);
    }

    private static int? ToFerry(Floor floor, IReadOnlyList<(int X, int Y)> goals, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var ferry = Tower.Now.Part<Ferry>();
        var s = floor.Storey;
        Parts(floor);
        var (lx, ly) = floor.LinkAt;
        float fx = lx + 8, fy = ly + 16;
        int here = Part(floor);
        if (s.Skyways.Find(w => w.Stands) is { } bridge && (here == 0 || !floor.StandTile((lx + 4) / 8, (ly + 12) / 8) && ferry.IsOpen(bridge)))
        {
            // on the bridge: on to the side where he wants to go
            var to = goals.Any(g => Part(floor, g.X, g.Y) == Part(floor, bridge.From.X, bridge.From.Y)) ? bridge.From : bridge.To;
            return To(to.X * 8 + 8 - fx, to.Y * 8 + 8 - fy, 2);
        }
        // the first bell of the shortest way over the pieces
        var before = new Dictionary<int, (int Part, Bell Bell)> { [here] = default };
        var next = new Queue<int>([here]);
        int found = 0;
        while (found == 0 && next.TryDequeue(out int at))
        {
            if (goals.Any(g => Part(floor, g.X, g.Y) == at))
            {
                found = at;
                break;
            }
            foreach (var bell in s.Bells.Where(b => b.Way >= 0))
            {
                var way = s.Skyways[bell.Way];
                var (from, to) = bell.End == 0 ? (way.From, way.To) : (way.To, way.From);
                if (Part(floor, from.X, from.Y) == at && before.TryAdd(Part(floor, to.X, to.Y), (at, bell)))
                {
                    next.Enqueue(Part(floor, to.X, to.Y));
                }
            }
        }
        if (found == 0 || found == here)
        {
            return null;
        }
        while (before[found].Part != here)
        {
            found = before[found].Part;
        }
        var ring = before[found].Bell;
        var line = s.Skyways[ring.Way];
        var dock = ring.End == 0 ? line.From : line.To;
        if (Lab.Has("TELL") && Tower.Now.Frame % Math.Max(2, Lab.Number("TELL", 120) == 1 ? 120 : Lab.Number("TELL", 120)) == 0)
        {
            Tower.Say($"CLOUD he is at {floor.LinkAt}, the bell at {ring.X},{ring.Y}, the dock at {dock.X},{dock.Y}: {ferry.Told}");
        }
        if (line.Stands ? ferry.IsOpen(line) : (ferry.IsAt((dock.X, dock.Y)) || ferry.IsComing((dock.X, dock.Y))) && Tower.Now.Frame - s_struckAt < 400)
        {
            float out_ = (fx - dock.X * 8 - 8) * dock.Out.X + (fy - dock.Y * 8 - 8) * dock.Out.Y, off = Math.Abs((fx - dock.X * 8 - 8) * dock.Out.Y) + Math.Abs((fy - dock.Y * 8 - 8) * dock.Out.X);
            int keys = out_ > -4 && off < 8 ? 0 : walk([(dock.X, dock.Y)]);
            return keys != 0 ? keys : line.Stands || ferry.IsAt((dock.X, dock.Y)) ? To(dock.Out.X, dock.Out.Y, .5f) : 0;
        }
        if (line.Stands)
        {
            return 0;   // (it forms again by itself)
        }
        (int X, int Y, int Key)[] places = [(ring.X, ring.Y + 2, CloudUp), (ring.X - 2, ring.Y, CloudRight), (ring.X + 2, ring.Y, CloudLeft), (ring.X, ring.Y - 2, CloudDown)];
        foreach (var place in places)
        {
            if (Math.Abs(lx - place.X * 8) < 5 && Math.Abs(ly + 8 - place.Y * 8) < 5)
            {
                s_struckAt = Tower.Now.Frame;
                return Tower.Now.Frame % 24 < 2 ? place.Key : Tower.Now.Frame % 24 < 5 ? (int)Buttons.B : 0;   // (pushing on he slides round the post)
            }
        }
        int going = walk([.. places.Select(p => (p.X, p.Y)).Where(p => Part(floor, p.X, p.Y) == here)]);
        if (Lab.Has("TELL") && Tower.Now.Frame % 120 == 0)
        {
            Tower.Say($"CLOUD to the bell: keys {going}, piece {here}, places {string.Join(" ", places.Select(p => $"{p.X},{p.Y}:{Part(floor, p.X, p.Y)}"))}");
        }
        return going;
    }
}
