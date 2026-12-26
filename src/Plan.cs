// A tower floor as pure logic (no game types): made from the climb's seed and the floor's number, always the same again.
public struct Rng
{
    ulong _s;
    public Rng(ulong seed, int floor, int purpose) => _s = Mix(Mix(Mix(seed) + (uint)floor) + (uint)purpose);
    public int Below(int n) { ulong r = Mix(_s); _s = unchecked(_s + 0x9E3779B97F4A7C15UL); return (int)System.Math.BigMul(r, (ulong)n, out _); }
    public int Range(int a, int b) => a + Below(b - a + 1);          // a .. b
    public int Even(int a, int b) => a + 2 * Below((b - a) / 2 + 1); // a, a + 2 .. b
    public bool Chance(int percent) => Below(100) < percent;
    static ulong Mix(ulong z) { unchecked { z += 0x9E3779B97F4A7C15UL; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return z ^ (z >> 31); } }
}

public sealed class Plan
{
    public const int N = 64, Rows = 58; public const byte Void = 0, Floor = 1, Wall = 2;
    public readonly int Number; public readonly ulong Seed; public readonly byte[] M = new byte[N * N];
    public readonly List<(int X, int Y, int W, int H, bool Wall)> Rooms = new();
    public (int X, int Y) Up, Down; public (int X, int Y) Land;   // the stairs' top left tile in their wall; the middle of the first room
    public readonly List<(int X, int Y)> Torches = new(), Pots = new(), Chests = new(), Foes = new(), Columns = new();
    public int Tries;

    // where the stairs between floor n and n + 1 are: a place of the 3 x 3 grid and an offset, the same for both floors
    static (int Cell, int X, int Y) Stair(ulong seed, int n)
    {
        int cell = -1, x = 0, y = 0;
        n = System.Math.Max(0, n); for (int i = 0; i <= n; i++)   // (each place is away from the one before)
        {
            var r = new Rng(seed, i, 1); int c; int k = 0;
            do c = r.Below(9); while (cell >= 0 && k++ < 60 && System.Math.Abs(c % 3 - cell % 3) + System.Math.Abs(c / 3 - cell / 3) < 2);
            cell = c; x = 2 + c % 3 * 20 + r.Even(4, 10); y = 3 + c / 3 * 18 + r.Even(0, 2);   // (rows 0-2 stay empty: arriving by stairs, the game writes the first two rows' collisions once more)
        }
        return (cell, x, y);
    }

    public Plan(ulong seed, int number)
    {
        Seed = seed; Number = number;
        for (int t = 0; ; t++) { Tries = t + 1; if (Make(new Rng(seed, number, 100 + t)) || t > 200) break; }
    }

    byte At(int x, int y) => x is < 0 or >= N || y is < 0 or >= N ? Void : M[y * N + x];
    void Fill(int x, int y, int w, int h, byte v) { for (int j = System.Math.Max(0, y); j < System.Math.Min(Rows, y + h); j++) for (int i = System.Math.Max(0, x); i < System.Math.Min(N, x + w); i++) M[j * N + i] = v; }

    bool Make(Rng r)
    {
        System.Array.Clear(M); Rooms.Clear(); Torches.Clear(); Pots.Clear(); Chests.Clear(); Foes.Clear(); Columns.Clear();
        var (dc, dx, dy) = Stair(Seed, Number - 1); var (uc, ux, uy) = Stair(Seed, Number); Down = (dx, dy); Up = (ux, uy);
        var has = new bool[9]; has[dc] = has[uc] = true;
        // a way through the grid from one stairs to the other, then some more places
        int at = dc; while (at != uc) { int gx = System.Math.Sign(uc % 3 - at % 3), gy = System.Math.Sign(uc / 3 - at / 3); if (gx != 0 && (gy == 0 || r.Chance(50))) at += gx; else at += gy * 3; has[at] = true; }
        for (int i = 0; i < 9; i++) if (r.Chance(35)) for (int d = 0; d < 4; d++) { int q = Next(i, d); if (q >= 0 && has[q]) { has[i] = true; break; } }
        var box = new (int X, int Y, int W, int H, bool Wall)[9];
        for (int i = 0; i < 9; i++)
        {
            if (!has[i]) continue;
            int cx = 2 + i % 3 * 20, cy = 3 + i / 3 * 18; bool st = i == dc || i == uc; int sx = i == dc ? dx : ux, sy = i == dc ? dy : uy;
            int x0 = st ? System.Math.Max(cx, sx - r.Even(4, 6)) : cx + r.Even(0, 4), x1 = st ? System.Math.Min(cx + 20, sx + 4 + r.Even(4, 8)) : System.Math.Min(cx + 20, x0 + r.Even(12, 18));
            if (st) { if (r.Chance(50)) x1 = System.Math.Min(cx + 20, System.Math.Max(x1, sx + 14)); else x0 = System.Math.Max(cx, System.Math.Min(x0, sx - 8)); }   // (room for a way beside the stairs)
            x0 -= x0 & 1; x1 -= x1 & 1; int y0 = st ? sy + 4 : cy + 4 + r.Even(0, 2), y1 = System.Math.Min(cy + 17, y0 + r.Even(8, 14));
            box[i] = (x0, y0, x1 - x0, y1 - y0, st || r.Chance(55)); Rooms.Add(box[i]);
            Fill(x0, y0, x1 - x0, y1 - y0, Floor);
        }
        // ways between neighbours: a tree over all of them, and sometimes one more
        var root = new int[9]; for (int i = 0; i < 9; i++) root[i] = i; int Root(int i) { while (root[i] != i) i = root[i]; return i; }
        var links = new List<(int A, int B)>(); for (int i = 0; i < 9; i++) { if (i % 3 < 2 && has[i] && has[i + 1]) links.Add((i, i + 1)); if (i < 6 && has[i] && has[i + 3]) links.Add((i, i + 3)); }
        for (int i = links.Count - 1; i > 0; i--) { int j = r.Below(i + 1); (links[i], links[j]) = (links[j], links[i]); }
        foreach (var (a, b) in links)
        {
            bool need = Root(a) != Root(b); if (!need && !r.Chance(30)) continue;
            var A = box[a]; var B = box[b]; int wide = r.Chance(30) ? 8 : 6;
            if (b == a + 1)
            {
                int lo = System.Math.Max(A.Y, B.Y), hi = System.Math.Min(A.Y + A.H, B.Y + B.H) - wide; if (hi < lo) { wide = 6; hi = System.Math.Min(A.Y + A.H, B.Y + B.H) - wide; if (hi < lo) { if (need) return false; continue; } }
                int y = r.Range(lo, hi); Fill(A.X + A.W, y, B.X - A.X - A.W, wide, Floor);
            }
            else
            {
                int lo = System.Math.Max(A.X, B.X), hi = System.Math.Min(A.X + A.W, B.X + B.W) - wide; lo += lo & 1; if (hi < lo) { if (need) return false; continue; }
                int x = -1; for (int k = 0; k < 12 && x < 0; k++) { int q = r.Even(lo, hi - (hi - lo & 1)); if ((b == dc || b == uc) && q < (b == dc ? dx : ux) + 6 && q + wide > (b == dc ? dx : ux) - 2) continue; x = q; }
                if (x < 0) { if (need) return false; continue; }
                Fill(x, A.Y + A.H, wide, B.Y - A.Y - A.H, Floor);
            }
            root[Root(a)] = Root(b);
        }
        for (int i = 0; i < 9; i++) if (has[i] && Root(i) != Root(dc)) return false;
        // crumbled: corners bitten off, holes in the big ones (kept only while everything can still be reached)
        foreach (var b in Rooms)
        {
            for (int k = 0; k < 4; k++)
            {
                if (!r.Chance(45)) continue; int w = r.Even(2, 4), h = r.Even(2, 4), x = (k & 1) == 0 ? b.X : b.X + b.W - w, y = (k & 2) == 0 ? b.Y : b.Y + b.H - h;
                if ((k & 2) == 0 && b.Wall) continue; Bite(x, y, w, h);
            }
            if (b.W >= 14 && b.H >= 10 && r.Chance(60)) { int w = r.Even(2, b.W - 12 + 2), h = r.Even(2, System.Math.Max(2, b.H - 8)); Bite(b.X + (b.W - w) / 2, b.Y + (b.H - h) / 2 + 1, w, h); }
        }
        // the back walls: four tiles over a room's top side, where nothing else is
        foreach (var b in Rooms) if (b.Wall) for (int x = b.X; x < b.X + b.W; x += 2) if (At(x, b.Y) == Floor && At(x + 1, b.Y) == Floor && Free(x, b.Y - 4, 2, 4)) Fill(x, b.Y - 4, 2, 4, Wall);
        if (!Reach()) return false;
        // what stands on it
        foreach (var b in Rooms)
        {
            bool first = b.X <= dx && b.X + b.W > dx && b.Y == dy + 4; if (first) Land = (b.X + b.W / 2, b.Y + b.H / 2);
            if (b.Wall && r.Chance(70)) { Put(Torches, b.X + 2, b.Y + 2, 2, 2); Put(Torches, b.X + b.W - 4, b.Y + 2, 2, 2); }
            if (r.Chance(45)) { Put(Columns, b.X + 2, b.Y + b.H - 6, 2, 4); Put(Columns, b.X + b.W - 4, b.Y + b.H - 6, 2, 4); }
            for (int k = r.Below(3); k > 0; k--) Put(Pots, b.X + 2 * r.Range(1, b.W / 2 - 2), b.Y + 2 * r.Range(1, b.H / 2 - 2), 2, 2);
            if (!first) for (int k = r.Range(0, 2); k > 0; k--) Put(Foes, b.X + 2 * r.Range(1, b.W / 2 - 2), b.Y + 2 * r.Range(1, b.H / 2 - 2), 2, 2);
            if (!first && r.Chance(40)) Put(Chests, b.X + b.W / 2 - 1 & ~1, b.Y + b.H / 2 - 1, 2, 2);
        }
        return true;
    }
    static int Next(int i, int d) => d switch { 0 => i % 3 > 0 ? i - 1 : -1, 1 => i % 3 < 2 ? i + 1 : -1, 2 => i > 2 ? i - 3 : -1, _ => i < 6 ? i + 3 : -1 };
    bool Free(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (At(i, j) != Void || j < 0) return false; return true; }
    void Bite(int x, int y, int w, int h) { var old = (byte[])M.Clone(); Fill(x, y, w, h, Void); if (!Reach()) old.CopyTo(M, 0); }

    /// The edge of the floor: a floor tile with nothing beside it.
    public bool Edge(int x, int y) { for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (At(x + i, y + j) == Void) return true; return false; }
    readonly HashSet<int> _full = new();   // tiles under something solid
    public bool Stand(int x, int y) { for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int q = (y + j) * N + x + i; if (At(x + i, y + j) != Floor || Edge(x + i, y + j) || _full.Contains(q)) return false; } return true; }
    void Put(List<(int X, int Y)> to, int x, int y, int w, int h)
    {
        for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (At(i, j) != Floor || Edge(i, j) || _full.Contains(j * N + i)) return;
        if (System.Math.Abs(x - Up.X - 1) < 5 && y < Up.Y + 9 && y > Up.Y || System.Math.Abs(x - Down.X - 1) < 5 && y < Down.Y + 9 && y > Down.Y) return;
        if (to != Foes) for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) _full.Add(j * N + i);
        if (to != Foes && !Reach()) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) _full.Remove(j * N + i); return; }
        to.Add((x, y));
    }

    // from the bottom of the stairs down to the bottom of the stairs up, and into every room
    bool Reach() { var d = Ways(Up.X + 1, Up.Y + 4); if (d[(Down.Y + 4) * N + Down.X + 1] < 0) return false; foreach (var b in Rooms) { bool any = false; for (int y = b.Y; y < b.Y + b.H && !any; y++) for (int x = b.X; x < b.X + b.W && !any; x++) any = d[y * N + x] >= 0; if (!any) return false; } return true; }
    /// Steps from every tile to (tx, ty), walked with Link's whole body (2 x 2 tiles); -1: no way.
    public int[] Ways(int tx, int ty)
    {
        var d = new int[N * N]; System.Array.Fill(d, -1); if (At(tx, ty) != Floor) return d; var q = new Queue<int>(); d[ty * N + tx] = 0; q.Enqueue(ty * N + tx);
        while (q.TryDequeue(out int i)) { int x = i % N, y = i / N; foreach (var (a, b) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) }) if (a is >= 0 and < N - 1 && b is >= 0 and < N - 1 && d[b * N + a] < 0 && Stand(a, b)) { d[b * N + a] = d[i] + 1; q.Enqueue(b * N + a); } }
        return d;
    }
}
