namespace HyruleBelow.Lab;

/// Ways over a floor, and the place with the best view.
internal static class Paths
{
    /// Something that moves lies there now (its left upper tile, 2 x 2).
    public static (int X, int Y)? InTheWay;

    /// Steps to the nearest goal, from every place to stand on; places at an edge count as far (they pull Link in).
    public static int[] To(Floor floor, IEnumerable<(int X, int Y)> goals)
    {
        var ways = new int[4096];
        Array.Fill(ways, -1);
        var ball = InTheWay ?? Tower.Now.Part<Wind>()?.BallCell;
        if (ball == null && Tower.Now.Part<Goals>()?.BlockPlace is { } block)
        {
            ball = ((int)block.X / 8, (int)block.Y / 8);
        }
        var open = new PriorityQueue<int, int>();
        foreach (var (x, y) in goals)
        {
            if (floor.StandTile(x, y))
            {
                ways[y * 64 + x] = 0;
                open.Enqueue(y * 64 + x, 0);
            }
        }
        while (open.TryDequeue(out int i, out int at))
        {
            if (at > ways[i])
            {
                continue;
            }
            foreach (int d in new[] { -1, 1, -64, 64 })
            {
                int j = i + d;
                if (j is < 0 or > 4095 || !floor.StandTile(j & 63, j >> 6) || ball is { } it && Math.Abs((j & 63) - it.X) < 2 && Math.Abs((j >> 6) - it.Y) < 2)
                {
                    continue;
                }
                int cost = ways[i] + (IsEdge(floor.Storey, j & 63, j >> 6) ? 12 : 1);
                if (ways[j] < 0 || cost < ways[j])
                {
                    ways[j] = cost;
                    open.Enqueue(j, cost);
                }
            }
        }
        return ways;
    }

    public static bool IsEdge(Storey storey, int x, int y)
    {
        for (int k = 0; k < 16; k++)
        {
            int i = x - 1 + k % 4, j = y - 1 + k / 4;
            if (storey.At(i, j) is Storey.Pit or Storey.Air || storey.Rim.Contains(j * 64 + i))
            {
                return true;
            }
        }
        return false;
    }

    /// Where the land is best seen on a floor: room pixels.
    public static (int X, int Y) BestSpot(Floor floor)
    {
        var storey = floor.Storey;
        float best = -9;
        (int X, int Y) spot = (256, 384);
        for (int y = 6; y < 58; y += 2)
        {
            for (int x = 4; x < 60; x += 2)
            {
                if (!storey.Stand(x, y) || !IsClear(storey, x, y))
                {
                    continue;
                }
                var (air, pit) = Share(storey, x * 8, y * 8, 426);
                float value = -Math.Abs(air - .40f) + .35f * Math.Min(pit, .2f) - (Math.Abs(x - 31) < 5 ? 0 : .002f * Math.Abs(x - 31));
                if (value > best)
                {
                    best = value;
                    spot = (x / 2 * 16, y / 2 * 16 - 8);
                }
            }
        }
        return spot;
    }

    private static bool IsClear(Storey storey, int x, int y)
    {
        for (int k = 0; k < 36; k++)
        {
            if (storey.At(x - 2 + k % 6, y - 2 + k / 6) is Storey.Pit or Storey.Air)
            {
                return false;
            }
        }
        return true;
    }

    // how much of the picture is open air, how much a pit
    private static (float Air, float Pit) Share(Storey storey, int linkX, int linkY, int wide)
    {
        var (cx, cy) = Machine.CameraFor(linkX, linkY);
        int left = cx + 128 - wide / 2, air = 0, pits = 0, all = 0;
        for (int y = 0; y < 224; y += 8)
        {
            for (int x = 0; x < wide; x += 8)
            {
                int px = left + x, py = cy + y;
                int cell = px < 0 || py < 0 || px >= 512 || py >= 512 ? Storey.Air : storey.At(px / 8, py / 8);
                all++;
                air += cell == Storey.Air ? 1 : 0;
                pits += cell == Storey.Pit ? 1 : 0;
            }
        }
        return (air / (float)all, pits / (float)all);
    }
}
