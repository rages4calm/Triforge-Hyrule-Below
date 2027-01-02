namespace HyruleBelow;

// What the tower's hand may take out of a storey for a while (Parts/Hand.Holes.cs).
internal sealed partial class Storey
{
    /// These tiles can be a hole for a while, and nobody is cut off by it: wherever he could walk from one place to another
    /// before, he still can, as long as both places are there. (With the star's squares or the blocks this way and that way,
    /// and as the floor is now: the holes that are there already count.)
    public bool Spares(HashSet<int> gone)
    {
        int states = Restless ? 3 : Stars.Count + Orbs.Count > 0 ? 2 : 1;
        for (int state = 0; state < states; state++)
        {
            var before = Joined(state, null);
            var after = Joined(state, gone);
            var becomes = new int[N * N + 1];
            for (int i = 0; i < N * N; i++)
            {
                if (after[i] == 0)
                {
                    continue;
                }
                if (becomes[before[i]] == 0)
                {
                    becomes[before[i]] = after[i];
                }
                else if (becomes[before[i]] != after[i])
                {
                    return false;
                }
            }
        }
        return true;
    }

    // by place: the number of the piece of floor it belongs to, from 1 on; 0: he cannot stand there
    private int[] Joined(int state, HashSet<int> gone)
    {
        var piece = new int[N * N];
        var next = new Queue<int>();
        int count = 0;
        bool Free(int x, int y) => StandIn(x, y, state)
            && (gone == null || !gone.Contains(y * N + x) && !gone.Contains(y * N + x + 1) && !gone.Contains((y + 1) * N + x) && !gone.Contains((y + 1) * N + x + 1));
        for (int i = 0; i < N * N; i++)
        {
            if (piece[i] != 0 || !Free(i % N, i / N))
            {
                continue;
            }
            piece[i] = ++count;
            next.Enqueue(i);
            while (next.TryDequeue(out int t))
            {
                for (int k = 0; k < 4; k++)
                {
                    int x = t % N + (k == 0 ? 1 : k == 1 ? -1 : 0), y = t / N + (k == 2 ? 1 : k == 3 ? -1 : 0), n = y * N + x;
                    if ((uint)x < N && (uint)y < N && piece[n] == 0 && Free(x, y))
                    {
                        piece[n] = count;
                        next.Enqueue(n);
                    }
                }
            }
        }
        return piece;
    }

    /// The square of 32 x 32 pixels with this left upper tile, and a tile around it, is plain floor: no square of the trick's,
    /// nothing that stands there or lies under something, no grass, not before stairs or a chest.
    public bool IsPlain(int x, int y)
    {
        for (int j = y - 1; j < y + 5; j++)
        {
            for (int i = x - 1; i < x + 5; i++)
            {
                int t = j * N + i;
                if (!TrickPlan.IsBare(this, i, j) || Loose.Contains(t) || Lawn.Contains(t) || Furnished.Contains(t) || Taken.Contains(t) || Runs.ContainsKey(t) || Foot.Contains(t) || Blocked.Contains(t) || Carries(t) != 0)
                {
                    return false;
                }
            }
        }
        bool Near((int X, int Y) at, int more) => at.X + 2 + more > x && at.X - more < x + 4 && at.Y + 2 + more > y && at.Y - more < y + 4;
        return !Stars.Exists(s => Near(s, 1)) && !Orbs.Exists(o => Near(o, 2)) && !Ferries.Exists(f => Near(f.From, 1) || Near(f.To, 1)) && !Torches.Exists(t => Near(t, 1)) && !Pots.Exists(p => Near(p, 1))
            && !StarLights.Exists(l => Near(l, 0));
    }
}
