using Triforge.Api;

namespace HyruleBelow.Lab;

internal static partial class Guides
{
    /// The puzzle climb's floors: the riddle says where to, this finds the way (feet's middle, room pixels).
    private static int Riddles(Floor floor)
    {
        var riddle = Tower.Now.Part<HyruleBelow.Riddles>().Now;
        return riddle == null || riddle.Won > 0 || riddle.IsThrown ? 0 : riddle.Play((x, y, not) => Steer(floor, x, y, not));
    }

    private static int Steer(Floor floor, float tx, float ty, Func<int, int, bool> not)
    {
        var (lx, ly) = floor.LinkAt;
        int cx = lx + 8, cy = ly + 16;
        if (Math.Abs(cx - tx) < 9 && Math.Abs(cy - ty) < 9)
        {
            return Keys(tx - cx, ty - cy, 2);
        }
        // tiles: he stands with his feet's box at (i, j)
        const int n = 64;
        var far = new int[n * n];
        Array.Fill(far, -1);
        var next = new Queue<int>();
        int gx = ((int)tx - 8 + 4) / 8, gy = ((int)ty - 8 + 4) / 8, best = -1, least = int.MaxValue;
        bool Free(int i, int j) => floor.StandTile(i, j) && !Taken(floor, i, j) && (not == null || !not(i * 8 + 8, j * 8 + 8));
        for (int k = 0; k < n * n; k++)
        {
            int d = Math.Abs(k % n - gx) + Math.Abs(k / n - gy);
            if (d < least && Free(k % n, k / n))
            {
                (best, least) = (k, d);
            }
        }
        if (best < 0)
        {
            return 0;
        }
        far[best] = 0;
        next.Enqueue(best);
        while (next.TryDequeue(out int t))
        {
            foreach (int d in new[] { -1, 1, -n, n })
            {
                int u = t + d;
                if (u is >= 0 and < n * n && far[u] < 0 && Free(u % n, u / n))
                {
                    far[u] = far[t] + 1;
                    next.Enqueue(u);
                }
            }
        }
        int x = (lx + 4) / 8, y = (ly + 12) / 8, at = y * n + x;
        if (far[at] == 0)
        {
            return Keys(tx - cx, ty - cy, 2);
        }
        if (far[at] < 0)
        {
            int near = Enumerable.Range(0, n * n).Where(k => far[k] >= 0).DefaultIfEmpty(at).MinBy(k => Math.Abs(k % n - x) + Math.Abs(k / n - y));
            return Keys(near % n * 8 - lx, near / n * 8 - ly - 8, 1);
        }
        int step = new[] { at - n, at + n, at - 1, at + 1 }.Where(u => far[u] >= 0).MinBy(u => far[u]);
        int dx = step % n - x, dy = step / n - y, ox = lx - x * 8, oy = ly + 8 - y * 8;
        return dx != 0 ? Math.Abs(oy) > 2 ? Keys(0, -oy, 2) : Keys(dx * 8, 0, 1) : Math.Abs(ox) > 2 ? Keys(-ox, 0, 2) : Keys(0, dy * 8, 1);
    }

    // what a riddle has put in the way
    private static bool Taken(Floor floor, int i, int j)
    {
        for (int k = 0; k < 4; k++)
        {
            if (Game.Memory.Get_dung_bg2_attr_table((j + k / 2) * 64 + i + k % 2) == (byte)TileBehavior.Solid)
            {
                return true;
            }
        }
        return false;
    }

    private static int Keys(float dx, float dy, int loose)
        => (int)((dx > loose ? Buttons.Right : dx < -loose ? Buttons.Left : 0) | (dy > loose ? Buttons.Down : dy < -loose ? Buttons.Up : 0));
}
