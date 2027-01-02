namespace HyruleBelow;

/// How far it is from every place of a floor to one wish, and what has to be done on the way: walk, strike an orb, ring a bell.
/// Two layers, one for each way the floor can be (the star's squares, the coloured blocks); most floors have only one.
internal sealed class Trail
{
    public const int N = 64, All = N * N, Never = int.MaxValue;

    /// What leads on from a place.
    public const byte OnFoot = 0, Orb = 1, Bell = 2;   // (Bell + k: the k-th bell of the storey)

    public readonly int[] Far = new int[2 * All];
    public readonly byte[] By = new byte[2 * All];

    internal Floor Floor;
    internal int Ground;
    internal ulong Goals;
    internal int Used;

    public int At(int state, int x, int y) => (uint)x < N && (uint)y < N ? Far[state * All + y * N + x] : Never;
}

/// Ways over a floor for everybody the computer plays. One search from the wish backwards gives the way from everywhere, so a few
/// of them are enough for four Links; they are kept until the ground changes. What is kept is always what a new search would find:
/// a replay that has to search again goes the same way.
internal static class Ways
{
    private const int N = Trail.N, All = Trail.All, Edge = 12;

    private static readonly Trail[] s_kept = new Trail[16];
    private static int s_clock;

    // what one step onto a place costs (0: nobody can stand there), by the floor as it is now
    private static readonly byte[] s_cost = new byte[2 * All];
    private static Floor s_floor;
    private static int s_ground = -1;
    private static int s_states;
    private static readonly byte[] s_more = new byte[All];   // what a step there costs besides, because of what goes round there
    private static readonly bool[] s_edge = new bool[All], s_shut = new bool[All];

    // the open ends of the search, by their distance: a ring of lists
    private const int Ring = 64;
    private static readonly int[] s_first = new int[Ring];
    private static int[] s_node = new int[4096], s_far = new int[4096], s_next = new int[4096];
    private static int s_count;

    /// The floor's two layers mean something: a star's squares, coloured blocks.
    public static int States(Floor floor) => floor.Storey.Stars.Count > 0 && !floor.Storey.Restless || floor.Storey.Orbs.Count > 0 ? 2 : 1;

    /// Which layer is real now.
    public static int State(Floor floor) => States(floor) == 1 ? 0 : floor.Storey.Orbs.Count > 0 ? Tower.Now.Part<Blocks>().State : Tower.Now.Part<Star>().State;

    /// Beside an edge (or on a ledge): careful steps.
    public static bool IsEdge(Floor floor, int x, int y)
    {
        Learn(floor);
        return (uint)x >= N || (uint)y >= N || s_edge[y * N + x];
    }

    /// What a step there costs; 0: no place to stand.
    public static int Cost(Floor floor, int state, int x, int y)
    {
        Learn(floor);
        return (uint)x >= N || (uint)y >= N ? 0 : s_cost[state * All + y * N + x];
    }

    // (with two layers each of them stays as it is, however often the squares come and go)
    private static int GroundOf(Floor floor) => States(floor) == 2 ? 0 : floor.Ground;

    /// What a step there costs besides because of these zones.
    public static int More(int x, int y, List<int> zones)
    {
        foreach (int zone in zones)
        {
            int dx = x - zone % N, dy = y - zone / N % N, r = zone / All;
            if (dx * dx + dy * dy <= r * r)
            {
                return 6;
            }
        }
        return 0;
    }

    private static void Learn(Floor floor)
    {
        _ = floor.StandTile(0, 0);   // (its picture, if it has none yet)
        int ground = GroundOf(floor);
        if (s_floor == floor && s_ground == ground)
        {
            return;
        }
        (s_floor, s_ground) = (floor, ground);
        var s = floor.Storey;
        s_states = States(floor);
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                bool edge = false;
                for (int k = 0; k < 16 && !edge; k++)
                {
                    int i = x - 1 + k % 4, j = y - 1 + k / 4;
                    edge = s.At(i, j) is Storey.Pit or Storey.Air || s.Rim.Contains(j * N + i);
                }
                s_edge[y * N + x] = edge;
            }
        }
        for (int state = 0; state < s_states; state++)
        {
            for (int t = 0; t < All; t++)
            {
                int x = t % N, y = t / N;
                s_shut[t] = !(x is > 0 and < 63 && y is > 0 and < 63 && (s_states == 1 ? floor.StandTile(x, y) : s.StandIn(x, y, state)));
            }
            for (int t = 0; t < All; t++)
            {
                int x = t % N, y = t / N, cost = s_shut[t] ? 0 : 1 + (s_edge[t] ? Edge - 1 : 0) + Slips(s, x, y);
                if (cost > 0 && s_states == 2 && s.Stars.Count > 0 && (s_shut[t - N - 1] || s_shut[t - N + 1] || s_shut[t + N - 1] || s_shut[t + N + 1]))
                {
                    cost += 5;
                }
                s_cost[state * All + t] = (byte)cost;
            }
        }
    }

    private static bool Near(int x, int y) => (uint)x >= N || (uint)y >= N || s_edge[y * N + x];

    // a belt that runs over an edge, and ice near one: a wide way round it
    private static int Slips(Storey s, int x, int y)
    {
        if (s.Runs.TryGetValue(y * N + x, out int way))
        {
            var (dx, dy) = way switch { 0 => (0, -1), 1 => (0, 1), 2 => (-1, 0), _ => (1, 0) };
            for (int k = 1; k <= 6; k++)
            {
                if (Near(x + dx * k, y + dy * k))
                {
                    return 12;
                }
            }
            return 2;
        }
        return s.Kind[y * N + x] == Storey.Frozen && (Near(x - 3, y) || Near(x + 3, y) || Near(x, y - 3) || Near(x, y + 3)) ? 8 : 0;
    }

    /// The way to the nearest of these places (tiles, y * 64 + x). blocks: what stands there now, two tiles wide and high, and may be
    /// gone in a moment: a block, a ball, somebody (left upper tiles). zones: better round them (tile + 4096 * radius).
    public static Trail To(Floor floor, List<int> goals, List<int> blocks, List<int> zones)
    {
        Learn(floor);
        int ground = GroundOf(floor);
        ulong hash = 14695981039346656037;
        foreach (int goal in goals)
        {
            hash = (hash ^ (uint)goal) * 1099511628211;
        }
        foreach (int block in blocks)
        {
            hash = (hash ^ (uint)(block + 9999)) * 1099511628211;
        }
        foreach (int zone in zones)
        {
            hash = (hash ^ (uint)(zone + 99999)) * 1099511628211;
        }
        Trail way = null;
        int oldest = int.MaxValue, at = 0;
        for (int i = 0; i < s_kept.Length; i++)
        {
            if (s_kept[i] is not { } kept)
            {
                if (oldest >= 0)
                {
                    (oldest, at) = (-1, i);
                }
                continue;
            }
            if (kept.Floor == floor && kept.Ground == ground && kept.Goals == hash)
            {
                way = kept;
                break;
            }
            if (kept.Used < oldest)
            {
                (oldest, at) = (kept.Used, i);
            }
        }
        if (way == null)
        {
            way = s_kept[at] ??= new Trail();
            (way.Floor, way.Ground, way.Goals) = (floor, ground, hash);
            Search(way, floor.Storey, goals, blocks, zones);
        }
        way.Used = ++s_clock;
        return way;
    }

    /// Nothing of the tower that was: its floors are let go.
    public static void Forget()
    {
        Array.Clear(s_kept);
        s_floor = null;
        s_ground = -1;
        s_clock = 0;
    }

    private static void Search(Trail way, Storey s, List<int> goals, List<int> blocks, List<int> zones)
    {
        Array.Fill(way.Far, Trail.Never);
        Array.Clear(way.By);
        Array.Fill(s_first, -1);
        s_count = 0;
        Array.Clear(s_shut);
        foreach (int block in blocks)
        {
            for (int k = 0; k < 9; k++)
            {
                if (block + (k / 3 - 1) * N + k % 3 - 1 is >= 0 and < All and var t)
                {
                    s_shut[t] = true;
                }
            }
        }
        Array.Clear(s_more);
        foreach (int zone in zones)
        {
            int zx = zone % N, zy = zone / N % N, r = zone / All;
            for (int y = Math.Max(0, zy - r); y <= Math.Min(N - 1, zy + r); y++)
            {
                for (int x = Math.Max(0, zx - r); x <= Math.Min(N - 1, zx + r); x++)
                {
                    if ((x - zx) * (x - zx) + (y - zy) * (y - zy) <= r * r)
                    {
                        s_more[y * N + x] = 6;
                    }
                }
            }
        }
        bool stars = s.Stars.Count > 0 && s_states == 2, orbs = s.Orbs.Count > 0 && s_states == 2, bells = s.Skyways.Count > 0;
        foreach (int goal in goals)
        {
            for (int state = 0; state < s_states; state++)
            {
                if ((uint)goal < All && s_cost[state * All + goal] > 0)
                {
                    way.Far[state * All + goal] = 0;
                    Add(state * All + goal, 0);
                }
            }
        }
        int open = s_count;
        for (int d = 0; open > 0; d++)
        {
            for (int e = s_first[d % Ring]; e >= 0; e = s_first[d % Ring])
            {
                s_first[d % Ring] = s_next[e];
                open--;
                int node = s_node[e];
                if (s_far[e] > way.Far[node])
                {
                    continue;
                }
                int state = node / All, t = node % All, x = t % N, y = t / N, cost = s_cost[node] + s_more[node % All];
                bool star = stars && s.OnStar(x, y);
                // who steps from here onto that place
                for (int k = 0; k < 4; k++)
                {
                    int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    int from = (star && !s.OnStar(i, j) ? 1 - state : state) * All + j * N + i;
                    if ((uint)i >= N || (uint)j >= N || s_shut[j * N + i])
                    {
                        continue;
                    }
                    Come(way, from, d + cost, Trail.OnFoot, ref open);
                }
                if (orbs && s.BesideOrb(x, y))
                {
                    Come(way, (1 - state) * All + t, d + 8, Trail.Orb, ref open);
                }
                for (int b = 0; bells && b < s.Bells.Count; b++)
                {
                    var bell = s.Bells[b];
                    if (bell.Way < 0)
                    {
                        continue;
                    }
                    var line = s.Skyways[bell.Way];
                    var (dock, other) = bell.End == 0 ? (line.From, line.To) : (line.To, line.From);
                    if (other.X != x || other.Y != y)
                    {
                        continue;
                    }
                    if (line.Stands)
                    {
                        Come(way, dock.Y * N + dock.X, d + 30, (byte)(Trail.Bell + b), ref open);
                        continue;
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        var (i, j) = BesideBell(bell, k);
                        Come(way, j * N + i, d + 40, (byte)(Trail.Bell + b), ref open);
                    }
                }
            }
        }
    }

    /// The four places from which his sword gets to a bell: below it, left, right, above.
    public static (int X, int Y) BesideBell(Bell bell, int k) => k switch { 0 => (bell.X, bell.Y + 2), 1 => (bell.X - 2, bell.Y), 2 => (bell.X + 2, bell.Y), _ => (bell.X, bell.Y - 2) };

    private static void Come(Trail way, int node, int far, byte by, ref int open)
    {
        if ((uint)node >= 2 * All || s_cost[node] == 0 || far >= way.Far[node])
        {
            return;
        }
        way.Far[node] = far;
        way.By[node] = by;
        Add(node, far);
        open++;
    }

    private static void Add(int node, int far)
    {
        if (s_count == s_node.Length)
        {
            Array.Resize(ref s_node, 2 * s_count);
            Array.Resize(ref s_far, 2 * s_count);
            Array.Resize(ref s_next, 2 * s_count);
        }
        int at = far % Ring;
        (s_node[s_count], s_far[s_count], s_next[s_count]) = (node, far, s_first[at]);
        s_first[at] = s_count++;
    }
}
