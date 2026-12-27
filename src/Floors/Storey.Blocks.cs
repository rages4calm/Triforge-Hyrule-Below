namespace HyruleBelow;

// The coloured blocks of a storey (block 9) and the orbs that swap them. Kind 5: orange, up at first; 6: blue, down at first.
internal sealed partial class Storey
{
    /// Blocks of one colour in one piece, a rectangle from wall to wall: they go up and down together.
    public sealed class Field
    {
        public byte Kind;                          // 5 or 6
        public readonly HashSet<int> Tiles = new();
        public (int X, int Y, int W, int H) Box;   // what is seen of it (not the rim of a hole beside it), in tiles
        public uint[] Under;                       // the bare floor there and one tile around, for the picture
        public bool IsUp(int state) => Kind == 5 == (state == 0);
        public bool Touches(int x, int y, int w, int h)   // (pixels)
        {
            for (int j = y >> 3; j <= y + h - 1 >> 3; j++)
            {
                for (int i = x >> 3; i <= x + w - 1 >> 3; i++)
                {
                    if (Tiles.Contains(j * N + i))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }

    public readonly List<Field> Fields = new();

    /// The orbs: left upper tiles (2 x 2).
    public readonly List<(int X, int Y)> Orbs = new();

    /// What stands in his way now: the orbs, and the blocks that are up.
    public readonly HashSet<int> Blocked = new();

    /// These tiles are blocks of one colour.
    public void AddField(IEnumerable<int> tiles, byte kind)
    {
        var field = new Field { Kind = kind };
        field.Tiles.UnionWith(tiles);
        foreach (int t in field.Tiles)
        {
            Kind[t] = kind;
            Around(t % N, t / N, 1, 1, 1);
        }
        var seen = field.Tiles.Where(t => !BesideAHole(t)).ToArray();
        if (seen.Length > 0)
        {
            int x = seen.Min(t => t % N), y = seen.Min(t => t / N);
            field.Box = (x, y, seen.Max(t => t % N) + 1 - x, seen.Max(t => t / N) + 1 - y);
        }
        Fields.Add(field);
    }

    public bool BesideAHole(int t) => Enumerable.Range(0, 9).Any(k => At(t % N + k % 3 - 1, t / N + k / 3 - 1) is Air or Pit);

    public void AddOrb(int x, int y)
    {
        Orbs.Add((x, y));
        Put(x, y, 2, 2);
        Around(x, y, 2, 2, 2);
        for (int k = 0; k < 4; k++)
        {
            Loose.Add((y + k / 2) * N + x + k % 2);
        }
    }

    // the view draws the floor around it too: a shadow and a light fall on it
    private void Around(int x, int y, int w, int h, int far)
    {
        for (int j = y - far; j < y + h + far; j++)
        {
            for (int i = x - far; i < x + w + far; i++)
            {
                if (At(i, j) == Floor && !Body.Contains(j * N + i))
                {
                    Loose.Add(j * N + i);
                }
            }
        }
    }

    /// The blocks as they stand in this state; but for the field he is on: it carries him until he has stepped off.
    public void SetBlocks(int state, Func<Field, bool> open = null)
    {
        Blocked.Clear();
        foreach (var (x, y) in Orbs)
        {
            for (int k = 0; k < 4; k++)
            {
                Blocked.Add((y + k / 2) * N + x + k % 2);
            }
        }
        foreach (var field in Fields)
        {
            if (field.IsUp(state) && open?.Invoke(field) != true)
            {
                Blocked.UnionWith(field.Tiles);
            }
        }
    }

    /// From here (his feet's box) his sword gets to an orb: he stands right beside it.
    public bool BesideOrb(int x, int y)
    {
        foreach (var (ox, oy) in Orbs)
        {
            int dx = Math.Abs(x - ox), dy = Math.Abs(y - oy);
            if (dx <= 1 && dy == 2 || dy <= 1 && dx == 2)
            {
                return true;
            }
        }
        return false;
    }

    /// Every way he can walk or strike he can take back too. So there is no trap when every place to stand on, with the
    /// blocks this way and that way, can be reached from the stairs. The first one that cannot, or null.
    /// (The drop chest's island is meant to be alone: a hole brings him there, and one leads away.)
    public (int X, int Y, int State)? Trap()
    {
        var steps = StepsByState(Down.X + 1, Down.Y + 6);
        for (int i = 0; i < steps.Length; i++)
        {
            int t = i % (N * N), x = t % N, y = t / N;
            if (steps[i] < 0 && StandIn(x, y, i / (N * N)) && !(Catch is { } c && x >= c.X - 1 && x <= c.X + c.W && y >= c.Y - 1 && y <= c.Y + c.H))
            {
                return (x, y, i / (N * N));
            }
        }
        return null;
    }

    /// Steps from a place, the blocks as at first, to every place in both states (the second one after the first); -1: never.
    /// strikes false: he leaves the orbs alone.
    public int[] StepsByState(int fromX, int fromY, bool strikes = true)
    {
        const int all = N * N, strike = 5;
        var steps = new int[2 * all];
        Array.Fill(steps, -1);
        var next = new Queue<int>();
        void Come(int x, int y, int state, int step)
        {
            if (x is >= 0 and < N && y is >= 0 and < N && steps[state * all + y * N + x] < 0 && StandIn(x, y, state))
            {
                steps[state * all + y * N + x] = step;
                next.Enqueue(state * all + y * N + x);
            }
        }
        Come(fromX, fromY, 0, 0);
        while (next.TryDequeue(out int node))
        {
            int x = node % all % N, y = node % all / N, state = node / all, step = steps[node] + 1;
            Come(x - 1, y, state, step);
            Come(x + 1, y, state, step);
            Come(x, y - 1, state, step);
            Come(x, y + 1, state, step);
            if (strikes && BesideOrb(x, y))
            {
                Come(x, y, 1 - state, step + strike);
            }
        }
        return steps;
    }
}
