namespace HyruleBelow;

// One storey of the tower as pure logic (no game types): its outline (halls and passages in one piece), an unbroken wall
// around it from the game's own pieces, joined the way the game's rooms join them, and what stands inside.
internal sealed partial class Storey
{
    public const int N = 64; public const byte Air = 0, Floor = 1, Wall = 2, Pit = 3;
    public readonly byte[] M = new byte[N * N];
    public readonly List<(int Family, int Id, int X, int Y, int Size)> Pieces = new();     // in drawing order; Size: the game's 0-15
    public readonly List<(int X, int Y)> Torches = new(), Pots = new(), Chests = new(), Foes = new();
    public readonly Dictionary<int, int> Slant = new();        // outermost tiles of the diagonal walls: 0 NW, 1 NE, 2 SW, 3 SE (what lies outside of their edge line is cut off)
    public (int X, int Y) Up, Down, Land; public string Look = "31", Name = ""; public bool HasUp, HasDown; public int Tries; public readonly HashSet<int> Taken = new();
    public readonly Dictionary<int, int> Ends = new();         // where a wall ends in the open air: its outer line goes round that end; 0 west, 1 east, 2 north, 3 south
    public readonly Dictionary<int, int> Seam = new();         // innermost tiles of the diagonal walls (the floor goes on under their inner half)
    public readonly List<(int SrcX, int SrcY, int W, int H, int X, int Y)> Stamps = new(); public readonly HashSet<int> Lawn = new();   // whole pieces of the overworld (pixels there, pixels here) on grass
    public BlueFloor Built; public readonly HashSet<int> Furnished = new();   // what somebody built here: his furniture is in the picture (HouseArt), on these tiles
    public bool Beds;                                          // its grass lies in beds on the floor, with an edge (StoreyDraw.Bed)
    public readonly List<(int X, int Y)> Squares = new(), Gaps = new();   // on a star's floor: the squares that come and go (left upper corners in pixels), and those that are missing at first
    public readonly List<(int X, int Y, string What)> Finds = new();   // special chests: "great" (4 x 3 tiles), "drop" (2 x 2, on an island nobody walks to); Whole() does not ask for them
    public (int X, int Y, int W, int H)? Catch;                // the drop chest's island: who falls into its pit's reach lands on it
    readonly bool[] _in = new bool[N * N], _deck = new bool[N * N]; readonly Dictionary<(int X, int Y, int Corner), int> _cut = new();   // corner: 0 NW, 1 NE, 2 SW, 3 SE of the inside, by its inside tile

    bool In(int x, int y) => x is >= 0 and < N && y is >= 0 and < N && (_in[y * N + x] || _deck[y * N + x]); bool Deck(int x, int y) => x is >= 0 and < N && y is >= 0 and < N && _deck[y * N + x];
    public byte At(int x, int y) => x is >= 0 and < N && y is >= 0 and < N ? M[y * N + x] : Air;
    void Set(int x, int y, byte v) { if (x is >= 0 and < N && y is >= 0 and < N) M[y * N + x] = v; }

    /// A hall: its inside (the walls come outside of it), its corners cut by diagonal walls of <cut> steps (0, or 6 and more, even).
    public Storey Hall(int x, int y, int w, int h, int cut = 0)
    {
        for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) _in[j * N + i] = true;
        if (cut >= 6) { _cut[(x, y, 0)] = cut; _cut[(x + w - 1, y, 1)] = cut; _cut[(x, y + h - 1, 2)] = cut; _cut[(x + w - 1, y + h - 1, 3)] = cut; }
        return this;
    }
    /// Grass instead of the floor (after Walls).
    public Storey Grass(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (At(i, j) == Floor) Lawn.Add(j * N + i); return this; }
    /// Floor without a wall: a balcony, an open platform (its edge gets the pits' own rim). Below a hall it begins eight rows
    /// under the hall's last one: four for the hall's own wall, four for that wall's front, which is seen from here and is
    /// exactly as wide as the platform (its ends get the wall's outer line, see Ends). A gap in the platform's first rows has
    /// to be a Hole: the front goes on over it. It reaches four tiles and more beyond a gate; all places are even.
    public Storey Open(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) _deck[j * N + i] = true; return this; }
    public Storey Way(int x, int y, int w, int h) => Hall(x, y, w, h);
    /// A part of a hall that stays solid (before Walls; 8 x 8 and more: two walls back to back; open in the middle when larger).
    public Storey Block(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) _in[j * N + i] = false; return this; }

    /// The wall around everything. Call once, after the halls and passages.
    public Storey Walls()
    {
        for (int i = 0; i < N * N; i++) if (_in[i] || _deck[i]) M[i] = Floor;
        // a platform before a hall: the hall's front stands over its first row
        bool Hall(int x, int y) => In(x, y) && !Deck(x, y);
        var front = new HashSet<int>();
        for (int y = 9; y < N; y++)
            for (int a = 0; a < N; a++)
            {
                if (!Deck(a, y) || In(a, y - 1)) continue; int b = a; while (Deck(b, y) && !In(b, y - 1)) b++;
                if (Enumerable.Range(a, b - a).Any(x => Hall(x, y - 9) && !In(x, y - 8))) for (int x = a; x < b; x++) front.Add(y * N + x);
                a = b;
            }
        var straight = new List<(int, int, int, int, int)>(); var corners = new List<(int, int, int, int, int)>(); var diagonal = new List<(int, int, int, int, int)>();
        void Run(int id, int x, int y, int from, int to, bool across) { int n = (to - from) / 2; while (n > 0) { int k = Math.Min(15, n); straight.Add((1, id, across ? from : x, across ? y : from, k)); from += 2 * k; n -= k; } }
        int Cut(int x, int y, int c) => _cut.TryGetValue((x, y, c), out int s) && Lone(x, y, c) ? s : 0;
        bool Lone(int x, int y, int c) => c switch { 0 => !In(x - 1, y) && !In(x, y - 1), 1 => !In(x + 1, y) && !In(x, y - 1), 2 => !In(x - 1, y) && !In(x, y + 1), _ => !In(x + 1, y) && !In(x, y + 1) };
        for (int y = 0; y < N; y++)
            for (int side = -1; side <= 1; side += 2)   // the walls over and under
                for (int a = 0; a < N; a++)
                {
                    bool E(int x) => In(x, y) && (!Deck(x, y) || side < 0 && front.Contains(y * N + x)) && !In(x, y + side); if (!E(a) || E(a - 1)) continue; int b = a; while (E(b)) b++;
                    bool north = side < 0; int top = north ? y - 4 : y + 1, from = a, to = b, c0 = north ? 0 : 2;
                    bool gate = front.Contains(y * N + a);   // (beside a front's end the platform goes on only under a gate)
                    if (Deck(a - 1, y) && !gate) End(a, top, 1, 4, 0); else if (In(a - 1, y)) { corners.Add((2, north ? 0x06 : 0x07, a, top, 0)); from = a + 4; }
                    else if (Cut(a, y, c0) is > 0 and var s) { from = a - 4 + s; diagonal.Add((1, north ? 0x0d : 0x0e, a - 4, north ? y - 5 + s : y - s + 1, s - 6)); }
                    else if (gate) End(a, top, 1, 4, 0);
                    else corners.Add((2, north ? 0x00 : 0x01, a - 4, top, 0));
                    if (Deck(b, y) && !gate) End(b - 1, top, 1, 4, 1); else if (In(b, y)) { corners.Add((2, north ? 0x04 : 0x05, b - 4, top, 0)); to = b - 4; }
                    else if (Cut(b - 1, y, c0 + 1) is > 0 and var s) { to = b + 4 - s; diagonal.Add((1, north ? 0x0f : 0x10, b + 4 - s, north ? y - 4 : y, s - 6)); }
                    else if (gate) End(b - 1, top, 1, 4, 1);
                    else corners.Add((2, north ? 0x02 : 0x03, b, top, 0));
                    Run(north ? 0x01 : 0x02, 0, top, from, to, true); a = b;
                }
        for (int x = 0; x < N; x++)
            for (int side = -1; side <= 1; side += 2)   // the walls left and right
                for (int a = 0; a < N; a++)
                {
                    bool E(int y) => In(x, y) && !Deck(x, y) && !In(x + side, y); if (!E(a) || E(a - 1)) continue; int b = a; while (E(b)) b++;
                    bool west = side < 0; int from = a, to = b, c0 = west ? 0 : 1;
                    if (Deck(x, a - 1)) End(west ? x - 4 : x + 1, a, 4, 1, 2); else if (In(x, a - 1)) from = a + 4; else if (Cut(x, a, c0) is > 0 and var s) from = a - 4 + s;
                    if (Deck(x, b) && !front.Contains(b * N + x + side)) End(west ? x - 4 : x + 1, b - 1, 4, 1, 3); else if (In(x, b)) to = b - 4; else if (Cut(x, b - 1, c0 + 2) is > 0 and var s) to = b + 4 - s;
                    Run(west ? 0x61 : 0x62, west ? x - 4 : x + 1, 0, from, to, false); a = b;
                }
        Pieces.AddRange(diagonal); Pieces.AddRange(straight); Pieces.AddRange(corners);
        // what the pieces cover: wall; beyond a diagonal: air
        foreach (var (f, id, x, y, n) in Pieces)
            if (f == 2) Band(x, y, 4, 4); else if (id is 1 or 2) Band(x, y, 2 * n, 4); else if (id is 0x61 or 0x62) Band(x, y, 4, 2 * n);
            else for (int i = 0; i < n + 6; i++)
                {
                    bool up = id is 0x0d or 0x10, north = id is 0x0d or 0x0f; int cx = x + i, cy = up ? y - i : y + i, end = north ? (up ? y - (n + 5) : y) : (up ? y + 4 : y + n + 9);
                    if (north) for (int j = end; j < cy; j++) Set(cx, j, Air); else for (int j = cy + 5; j <= end; j++) Set(cx, j, Air);
                    for (int j = cy; j < cy + 5; j++) Set(cx, j, Wall); { int way = id switch { 0x0d => 0, 0x0f => 1, 0x0e => 2, _ => 3 }; Slant[(north ? cy : cy + 4) * N + cx] = way; Seam[(north ? cy + 4 : cy) * N + cx] = way; }
                }
        foreach (var (f, id, x, y, n) in Pieces) if (f == 1 && id is 0x61 or 0x62) Band(x, y, 4, 2 * n); else if (f == 1 && id is 1 or 2) Band(x, y, 2 * n, 4);
        foreach (var (f, id, x, y, n) in Pieces) { int w = f == 2 ? 4 : id is 1 or 2 ? 2 * n : id is 0x61 or 0x62 ? 4 : 0, h = f == 2 ? 4 : id is 1 or 2 ? 4 : id is 0x61 or 0x62 ? 2 * n : 0; for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) { Slant.Remove(j * N + i); Seam.Remove(j * N + i); } }
        void End(int x, int y, int w, int h, int way) { for (int k = 0; k < w * h; k++) Ends[(y + k / w) * N + x + k % w] = way; }
        void Band(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, Wall); }
        return this;
    }

    public bool Inside(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (At(i, j) != Floor) return false; return true; }

    /// A pit of any size with the game's own rim: what lies below is seen through it.
    public Storey Hole(int x, int y, int w, int h, bool floorOnly = false)
    {
        for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (!floorOnly || At(i, j) == Floor) Set(i, j, Pit);
        return this;
    }
    public Storey Fill(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (At(i, j) == Pit) Set(i, j, Floor); return this; }
    /// A narrow ledge where a pit would touch a wall: the wall keeps a foot.
    public Storey Ledge() { var add = new List<int>(); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (At(x, y) == Pit) { bool w = false; for (int k = 0; k < 9 && !w; k++) w = At(x + k % 3 - 1, y + k / 3 - 1) == Wall; if (w) add.Add(y * N + x); } foreach (int i in add) { M[i] = Floor; Rim.Add(i); } foreach (int i in add) for (int k = 0; k < 9; k++) { int x = (i & 63) + k % 3 - 1, y = (i >> 6) + k / 3 - 1; if (At(x, y) == Wall) Foot.Add(y * N + x); } return this; }
    public readonly HashSet<int> Body = new();   // tiles under furniture
    public void Put(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Body.Add(j * N + i); }
    /// Can Link (two tiles wide and high) stand with his box's left upper tile here?
    public bool Stand(int x, int y) { for (int k = 0; k < 4; k++) { int i = x + (k & 1), j = y + (k >> 1), t = j * N + i; if (At(i, j) != Floor || Rim.Contains(t) || Solid.Contains(t) || Body.Contains(t)) return false; } return true; }
    /// After Whole: places to stand on from which he cannot walk away (who falls down here could land there).
    public int Pockets() { int n = 0; for (int i = 0; i < N * N; i++) if (!Reached[i] && Stand(i % N, i / N)) n++; return n; }
    public bool[] Reached = [];   // after Whole: the places he can walk to
    /// Every place he can walk to from below the stairs down (or the stairs up); null where the stairs, a chest or the way between them is cut off.
    public bool Whole(out int reach)
    {
        var far = Explore(Down.X + 1, Down.Y + 6); var seen = Reached = new bool[N * N]; reach = 0; for (int i = 0; i < N * N; i++) if (far[i] >= 0) { seen[i] = true; reach++; } if (reach == 0) return false;
        for (int k = 5; k < 8; k++) if (!seen[(Up.Y + k) * N + Up.X + 1] && !(k == 5)) return false; foreach (var (x, y) in Chests) if (!seen[(y + 2) * N + x]) return false; return Orbs.Count == 0 || Trap() == null;
    }
    /// Is there a way from stairs to stairs for a body three tiles wide? (Link is two wide: he should not have to squeeze.)
    public bool Roomy()
    {
        var far = Flood(Enumerable.Range(5, 5).SelectMany(y => new[] { (Down.X, Down.Y + y), (Down.X + 1, Down.Y + y) }), true);
        return !HasUp || Enumerable.Range(5, 5).Any(y => far[(Up.Y + y) * N + Up.X] >= 0 || far[(Up.Y + y) * N + Up.X + 1] >= 0);
    }

    /// In how many pieces is the floor for a body three tiles wide? Furniture must not make them more: then it stands in a way.
    public int Rooms()
    {
        var free = new bool[N * N];
        for (int i = 0; i < N * N; i++) free[i] = M[i] == Floor && !Body.Contains(i) && !Rim.Contains(i) && !Solid.Contains(i);
        bool Fits(int x, int y) { for (int k = 0; k < 9; k++) if (x + k % 3 >= N || y + k / 3 >= N || !free[(y + k / 3) * N + x + k % 3]) return false; return true; }
        var seen = new bool[N * N];
        var next = new Stack<int>();
        int rooms = 0;
        for (int i = 0; i < N * N; i++)
        {
            if (seen[i] || !Fits(i % N, i / N)) continue;
            rooms++;
            seen[i] = true;
            next.Push(i);
            while (next.TryPop(out int t))
            {
                foreach (int n in new[] { t - 1, t + 1, t - N, t + N })
                {
                    if (n is >= 0 and < N * N && !seen[n] && Fits(n % N, n / N)) { seen[n] = true; next.Push(n); }
                }
            }
        }
        return rooms;
    }

    public readonly HashSet<int> Rim = new(), Foot = new(), Solid = new();   // that ledge: too narrow to stand on (a pit for Link), and so is the wall's own foot beside it; Solid: under a tree, a statue
    public bool NearWall(int x, int y, int far) { for (int j = y - far; j < y + 2 + far; j++) for (int i = x - far; i < x + 2 + far; i++) if (At(i, j) == Wall) return true; return false; }
    public Storey Island(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, Floor); return this; }

    public Storey Piece(int family, int id, int x, int y, int size = 0) { Pieces.Add((family, id, x, y, size)); return this; }
    Stairwell _well; public Stairwell Well => _well ??= new Stairwell(this);   // what is seen behind the stairs (ask when the storey is finished)
    public Storey StairsUp(int x, int wallTop) { Up = (x, wallTop); HasUp = true; return Piece(2, 0x38, x, wallTop); }
    public Storey StairsDown(int x, int wallTop) { Down = (x, wallTop); HasDown = true; return Piece(2, 0x39, x, wallTop); }
}
