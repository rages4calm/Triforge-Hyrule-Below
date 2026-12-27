namespace HyruleBelow.Lab;

// The star's floors for the playing robot: it thinks in (place, state of the squares) and walks to the star it needs next.
internal static partial class Guides
{
    // to the nearest light that is still there
    private static int StarRiddle(Floor floor, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        var star = Tower.Now.Part<Star>();
        var lights = new List<(int X, int Y)>();
        for (int k = 0; k < floor.Storey.StarLights.Count; k++)
        {
            if (star.IsThere(k))
            {
                lights.Add(floor.Storey.StarLights[k]);
            }
        }
        return ToStar(floor, lights, walk) ?? 0;
    }

    private static int? ToStar(Floor floor, IReadOnlyList<(int X, int Y)> goals, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        const int n = 4096;
        var s = floor.Storey;
        var star = Tower.Now.Part<Star>();
        if (s.Restless)
        {
            return InTime(floor, goals);
        }
        if (!star.IsStill)
        {
            return 0;
        }
        var (lx, ly) = floor.LinkAt;
        int sx = (lx + 4) / 8, sy = (ly + 12) / 8;
        var block = Tower.Now.Part<Goals>().BlockPlace;
        int[] back = new int[2 * n], cost = new int[2 * n];
        Array.Fill(back, -1);
        Array.Fill(cost, int.MaxValue);
        var next = new PriorityQueue<int, int>();
        // (along an edge he slips: a tile away from it if there is room)
        bool IsNarrow(int x, int y, int state) => !(s.StandIn(x - 1, y - 1, state) && s.StandIn(x + 1, y - 1, state) && s.StandIn(x - 1, y + 1, state) && s.StandIn(x + 1, y + 1, state));
        void Come(int x, int y, int state, int from)
        {
            int node = state * n + y * 64 + x;
            if (x is < 1 or > 61 || y is < 1 or > 61 || !s.StandIn(x, y, state) || from >= 0 && block is { } b && Math.Abs(b.X / 8 - x) < 2 && Math.Abs(b.Y / 8 - y) < 2)
            {
                return;
            }
            int all = from < 0 ? 0 : cost[from] + (IsNarrow(x, y, state) ? 6 : 1);
            if (all < cost[node])
            {
                (cost[node], back[node]) = (all, from < 0 ? node : from);
                next.Enqueue(node, all);
            }
        }
        for (int k = 0; k < 25 && next.Count == 0; k++)
        {
            Come(sx + (k + 2) % 5 - 2, sy + (k / 5 + 2) % 5 - 2, star.State, -1);
        }
        while (next.TryDequeue(out int node, out _))
        {
            int x = node % n % 64, y = node % n / 64, state = node / n;
            if (goals.Contains((x, y)))
            {
                var way = new List<int>();
                for (int at = node; ; at = back[at])
                {
                    way.Add(at);
                    if (back[at] == at)
                    {
                        break;
                    }
                }
                way.Reverse();
                // step by step: what lies on foot between two places may be a star
                return way.Count < 2 ? walk(goals) : Steer(lx, ly + 8, way[0] % n % 64, way[0] % n / 64, way[1] % n % 64, way[1] % n / 64);
            }
            bool on = back[node] == node ? star.IsOn : s.OnStar(x, y);
            for (int k = 0; k < 4; k++)
            {
                int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                Come(i, j, s.OnStar(i, j) && !on ? 1 - state : state, node);
            }
        }
        return null;
    }

    // from one tile to the next: first onto its line
    private static int Steer(int lx, int ly, int x, int y, int toX, int toY)
    {
        const int up = 16, down = 32, left = 64, right = 128;
        int dx = toX * 8 - lx, dy = toY * 8 - ly;
        int across = dx > 1 ? right : dx < -1 ? left : 0, along = dy > 1 ? down : dy < -1 ? up : 0;
        return toX == x ? across != 0 && y != toY ? across : along : along != 0 ? along : across;
    }

    // the brave floor: on while both sets are there, and he stops where it will hold
    private static int? InTime(Floor floor, IReadOnlyList<(int X, int Y)> goals)
    {
        var s = floor.Storey;
        var star = Tower.Now.Part<Star>();
        var far = new int[4096];
        Array.Fill(far, -1);
        var next = new Queue<(int X, int Y)>();
        void Come(int x, int y, int steps)
        {
            if (x is >= 0 and < 63 && y is >= 0 and < 63 && far[y * 64 + x] < 0 && s.StandIn(x, y, 2))
            {
                far[y * 64 + x] = steps;
                next.Enqueue((x, y));
            }
        }
        foreach (var (x, y) in goals)
        {
            Come(x, y, 0);
        }
        while (next.TryDequeue(out var at))
        {
            int d = far[at.Y * 64 + at.X] + 1;
            Come(at.X - 1, at.Y, d);
            Come(at.X + 1, at.Y, d);
            Come(at.X, at.Y - 1, d);
            Come(at.X, at.Y + 1, d);
        }
        var (lx, ly) = floor.LinkAt;
        ly += 8;
        int cx = (lx + 4) / 8, cy = (ly + 4) / 8;
        // the best place he can get to in time that will hold afterwards, in the middle of its square
        int time = star.BothFor > 0 ? (star.BothFor - 6) * 5 / 4 / 8 : 0, best = far[cy * 64 + cx] < 0 ? 9999 : far[cy * 64 + cx];
        (int X, int Y) to = (cx, cy);
        bool Holds(int x, int y)
        {
            for (int k = 0; k < 16; k++)
            {
                int i = x - 1 + k % 4, j = y - 1 + k / 4, t = j * 64 + i;
                if (s.Kind[t] == (star.State == 0 ? 2 : 1) || s.Kind[t] == 0 && s.M[t] != Storey.Floor)
                {
                    return false;
                }
            }
            return true;
        }
        bool safe = Holds(cx, cy);
        var steps = new Dictionary<(int X, int Y), (int Steps, (int X, int Y) First)> { [(cx, cy)] = (0, (cx, cy)) };
        var open = new Queue<(int X, int Y)>([(cx, cy)]);
        best = safe ? best : 9999;
        while (open.TryDequeue(out var at))
        {
            var (count, first) = steps[at];
            if (Holds(at.X, at.Y) && far[at.Y * 64 + at.X] is >= 0 and var left && left < best)
            {
                (best, to) = (left, count == 0 ? at : first);
            }
            if (time > 0 && count >= time)
            {
                continue;
            }
            foreach (var (i, j) in new[] { (at.X - 1, at.Y), (at.X + 1, at.Y), (at.X, at.Y - 1), (at.X, at.Y + 1) })
            {
                if (!steps.ContainsKey((i, j)) && floor.StandTile(i, j) && (time > 0 || Holds(i, j)))
                {
                    steps[(i, j)] = (count + 1, count == 0 ? (i, j) : first);
                    open.Enqueue((i, j));
                }
            }
        }
        int dx = to.X * 8 - lx, dy = to.Y * 8 - ly;
        const int up = 16, down = 32, leftKey = 64, right = 128;
        return Math.Abs(dx) > 1 && Math.Abs(dx) >= Math.Abs(dy) ? dx > 0 ? right : leftKey : Math.Abs(dy) > 1 ? dy > 0 ? down : up : 0;
    }
}
