using Triforge.Api;

namespace HyruleBelow.Lab;

// The coloured blocks for the playing robot: it thinks in (place, which colour is up), goes to the orb that leads on and strikes it.
internal static partial class Guides
{
    public static int? ToOrb(Floor floor, IReadOnlyList<(int X, int Y)> goals, Func<IReadOnlyList<(int X, int Y)>, int> walk)
    {
        const int n = 4096;
        var s = floor.Storey;
        var blocks = Tower.Now.Part<Blocks>();
        var (lx, ly) = floor.LinkAt;
        int sx = (lx + 4) / 8, sy = (ly + 12) / 8;
        var block = Tower.Now.Part<Goals>().BlockPlace;
        int[] back = new int[2 * n], cost = new int[2 * n];
        Array.Fill(back, -1);
        Array.Fill(cost, int.MaxValue);
        var next = new PriorityQueue<int, int>();
        void Come(int x, int y, int state, int from, int step)
        {
            int node = state * n + y * 64 + x;
            if (x is < 1 or > 61 || y is < 1 or > 61 || !s.StandIn(x, y, state) || from >= 0 && block is { } b && Math.Abs(b.X / 8 - x) < 2 && Math.Abs(b.Y / 8 - y) < 2)
            {
                return;
            }
            int all = from < 0 ? 0 : cost[from] + step;
            if (all < cost[node])
            {
                (cost[node], back[node]) = (all, from < 0 ? node : from);
                next.Enqueue(node, all);
            }
        }
        for (int k = 0; k < 49 && next.Count == 0; k++)
        {
            Come(sx + (k + 3) % 7 - 3, sy + (k / 7 + 3) % 7 - 3, blocks.State, -1, 0);
        }
        while (next.TryDequeue(out int node, out _))
        {
            int x = node % n % 64, y = node % n / 64, state = node / n;
            if (!goals.Contains((x, y)))
            {
                for (int k = 0; k < 4; k++)
                {
                    int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    Come(i, j, state, node, Paths.IsEdge(s, i, j) ? 12 : 1);
                }
                if (s.BesideOrb(x, y))
                {
                    Come(x, y, 1 - state, node, 8);
                }
                continue;
            }
            // the place of the first strike on that way
            int strike = -1;
            for (int at = node; back[at] != at; at = back[at])
            {
                if (back[at] / n != at / n)
                {
                    strike = back[at] % n;
                }
            }
            if (strike < 0)
            {
                return walk(goals);
            }
            int px = strike % 64, py = strike / 64;
            var orb = s.Orbs.Find(o => Math.Abs(o.X - px) <= 2 && Math.Abs(o.Y - py) <= 2);
            if (Math.Abs(lx - px * 8) > 4 || Math.Abs(ly + 8 - py * 8) > 4)
            {
                return walk([(px, py)]);
            }
            int key = orb.Y - py == 2 ? (int)Buttons.Down : orb.Y - py == -2 ? (int)Buttons.Up : orb.X > px ? (int)Buttons.Right : (int)Buttons.Left;
            return !blocks.IsStill ? 0 : Tower.Now.Frame % 30 < 3 ? key : Tower.Now.Frame % 30 is > 5 and < 9 ? (int)Buttons.B : 0;
        }
        return null;
    }
}
