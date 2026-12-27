namespace HyruleBelow;

// Random storeys, always composed: a section of ten shares its outline (one solid tower) and its two stairwells, every
// floor's inside is one of a few plans, mirrored left and right, with sizes, places and furniture by chance. Pure logic.
internal static partial class Storeys
{
    public const int Top = 8;   // the tile row of every north wall: the stairs of two floors must lie over each other
    // the ten blocks' looks: Hyrule Castle, Eastern Palace, Tower of Hera, Skull Woods, Desert Palace, Palace of Darkness, Thieves' Town, Ice Palace, Turtle Rock, Ganon's Tower (a room of each)
    public const string TenLooks = "61,C9,31,57,84,4A,DB,0E,D6,0C";
    public enum Shape { Octagon, Broad, Twin, Cross, Quad }
    public readonly record struct Section(Shape Kind, int X, int H, int Cut, int A, int B, string Look);   // left inside column, height, corner cut, the two stairwells

    public static Section Plan(ulong seed, int section, string[] looks)
    {
        var r = new Rng(seed, section, 1); string look = looks[section % looks.Length]; var kind = (Shape)r.Below(5);
        switch (kind)
        {
            case Shape.Octagon: { int cut = r.Even(8, 16); return new(kind, 24 - cut, r.Even(Math.Max(2 * cut + 2, 30), 42), cut, 22, 38, look); }
            case Shape.Broad: { int x = r.Even(8, 14); return new(kind, x, r.Even(30, 42), 6, x + 6, 54 - x, look); }
            case Shape.Twin: return new(kind, 8, r.Even(30, 42), 8, 16, 44, look);
            case Shape.Cross: return new(kind, 8, r.Even(36, 42), 0, 22, 38, look);
            default: return new(kind, 8, 40, r.Chance(50) ? 6 : 0, 16, 44, look);
        }
    }

    public static Storey Make(ulong seed, int floor, string[] looks)
    {
        int section = (floor - 1) / 10; var p = Plan(seed, section, looks); if (Fixed.TryGetValue(floor, out var kind)) { var q = (floor & 1) != 0 ? p : p with { A = p.B, B = p.A }; return kind == "star" ? StarFloor(q) : Clouds(q); } if (floor == 100) return Arena(p, true); if (floor == 95) return Rest(p.B, p.A, p);   // the roof, and the last garden before it
        if (floor % 10 == 0) return Roof(p, Plan(seed, section + 1, looks)); if (floor % 10 == 5) { var a = Arena(p, false, floor == 5 ? 0 : (int)((seed + (ulong)section) % 3)); a.Trick = TrickPlan.Of(seed, floor); TrickPlan.Arena(a, seed, floor); return a; }   // (the first captain has the plain one)
        if (TrickPlan.Own(seed, floor, (floor & 1) != 0 ? p : p with { A = p.B, B = p.A }) is { } own) { own.AsAtFirst(); return own; }
        int card = Card(seed, floor); for (int t = 0; ; t++) { var s = Try(seed, floor, p, t, TrickPlan.CardFor(seed, floor, card, t)); if (s != null && s.Whole(out _) && (t > 14 || s.Roomy()) && s.Pockets() == 0 && s.Foes.RemoveAll(k => !s.Reached[k.Y * 64 + k.X]) >= 0 && s.Foes.Count >= 3 && (t > 56 || TrickPlan.Fit(s, seed, floor))) { s.Tries = t + 1; return s; } if (t > 64) throw new Exception($"no storey {seed}/{floor} {p}"); }
    }

    // floors 10, 20 ...: a walled garden with a balcony; down at this section's stairwell, up at the next section's
    static Storey Rest(int up, int down, Section p)
    {
        var s = new Storey { Look = p.Look, Name = "garden" }; int cut = Math.Min(10, Math.Min(Math.Min(up, down) - 8, 52 - Math.Max(up, down))); s.Hall(8, Top + 4, 48, 32, cut).Way(26, Top + 36, 12, 8).Open(18, Top + 44, 28, 8).Walls().Grass(0, 0, 64, Top + 36); s.StairsUp(up, Top); s.StairsDown(down, Top); const int dy = 32;
        void Stamp(int sx, int sy, int w, int h, int x, int y) => s.Stamps.Add((sx, sy, w, h, x, y)); void Solid(int x, int y, int w, int h) { for (int j = y / 8; j < (y + h) / 8; j++) for (int i = x / 8; i < (x + w) / 8; i++) s.Solid.Add(j * 64 + i); }
        Stamp(432, 1872, 176, 184, 168, 96 + dy); Stamp(432, 1904, 16, 40, 240, 280 + dy); Stamp(592, 1904, 16, 40, 256, 280 + dy);
        foreach (int x in new[] { 84, 364 }) { Stamp(1872, 1840, 64, 80, x, 100 + dy); Solid(x + 4, 104 + dy, 56, 72); } foreach (int x in new[] { 120, 368 }) Stamp(1960, 1840, 24, 80, x, 188 + dy);
        foreach (int x in new[] { 88, 408 }) foreach (int y in new[] { 204, 236 }) { Stamp(1872, 1936, 16, 24, x, y + dy); Solid(x, y + dy + 4, 16, 16); } foreach (int x in new[] { 184, 304 }) Stamp(1888, 1920, 32, 64, x, 280 + dy);
        Solid(232, 160 + dy, 48, 48); foreach (int y in new[] { Top + 45, Top + 49 }) foreach (int x in new[] { 19, 43 }) { s.Torches.Add((x, y)); s.Put(x, y, 2, 2); } s.Ledge(); return s;
    }

    // floor 10, 20 ... with a boss: the open platform he falls on; when he is beaten the same place becomes the garden (Lawn and Stamps)
    static Storey Roof(Section p, Section next)
    {
        var s = new Storey { Look = p.Look, Name = "roof" }; s.Hall(8, Top + 4, 48, 6).Way(28, Top + 10, 8, 8).Open(12, Top + 18, 40, 32).Walls().Grass(14, Top + 20, 36, 28); s.StairsUp(next.A, Top); s.StairsDown(p.B, Top); const int y0 = (Top + 20) * 8;
        void Stamp(int sx, int sy, int w, int h, int x, int y, int sw = 0, int sh = 0) { s.Stamps.Add((sx, sy, w, h, x, y)); if (sw > 0) for (int j = (y + h - sh) / 8; j < (y + h) / 8; j++) for (int i = (x + (w - sw) / 2) / 8; i < (x + (w + sw) / 2 + 7) / 8; i++) s.Solid.Add(j * 64 + i); }
        void Both(int sx, int sy, int w, int h, int x, int y, int sw = 0, int sh = 0) { Stamp(sx, sy, w, h, x, y, sw, sh); Stamp(sx, sy, w, h, 512 - x - w, y, sw, sh); }
        for (int k = 0; k < 7; k++) Stamp(1992, 1872, 32, 32, 240, y0 + k * 32); Stamp(1872, 1840, 64, 80, 224, y0 + 64, 48, 48);                                    // the way, and the great tree where the boss fell
        Both(1960, 1936, 24, 48, 184, y0 + 12, 24, 48); Stamp(1960, 1936, 24, 48, 304, y0 + 148, 24, 48); for (int k = 0; k < 14; k++) Both(2112, 1936, 16, 16, 112, y0 + k * 16, 16, 16); for (int k = 1; k < 7; k++) Both(2112, 1936, 16, 16, 112 + k * 16, y0 + 208, 16, 16); Both(1872, 1936, 16, 24, 224, y0 + 200, 16, 16);   // a hedge all round, its gap in the south is the balcony (Parts/Garden)
        foreach (int y in new[] { 92, 124 }) Both(2112, 1936, 32, 32, 152, y0 + y, 32, 32); foreach (var (x, y) in new[] { (136, 72), (194, 112), (208, 24) }) Both(1888, 1920, 24, 16, x, y0 + y); for (int j = y0 / 8 + 3; j < y0 / 8 + 7; j++) for (int i = 43; i < 47; i++) s.Solid.Add(j * 64 + i);   // (the bed)
        foreach (int y in new[] { Top + 19, Top + 47 }) foreach (int x in new[] { 13, 49 }) { s.Torches.Add((x, y)); s.Put(x, y, 2, 2); for (int k = 0; k < 4; k++) s.Lawn.Remove((y + k / 2) * 64 + x + k % 2); } s.Ledge(); return s;
    }

    // floors 5, 15 ...: a gatehouse with the two stairs, and before it a platform under the open sky: the place of a boss
    static Storey Arena(Section p, bool roof = false, int form = 0)   // (floor 100 is the roof: no stairs up)
    {
        var s = new Storey { Look = p.Look, Name = "arena" }; s.Hall(p.X, Top + 4, 64 - 2 * p.X, 6).Way(28, Top + 10, 8, 8); int lx = 16, ly = 20; if (form == 1) { s.Open(20, Top + 18, 24, 30).Open(14, Top + 24, 36, 18); lx = 22; } else if (form == 2) { s.Open(22, Top + 18, 20, 30).Open(16, Top + 21, 32, 24).Open(11, Top + 25, 42, 16); lx = 19; ly = 23; } else s.Open(14, Top + 18, 36, 30); s.Walls(); if (roof) { s.StairsDown(p.B, Top); s.Up = s.Down; } else { s.StairsUp(p.B, Top); s.StairsDown(p.A, Top); } foreach (int y in new[] { Top + ly, Top + 64 - ly }) foreach (int x in new[] { lx, 62 - lx }) { s.Torches.Add((x, y)); s.Put(x, y, 2, 2); } s.Ledge(); return s;
    }

    public static readonly Dictionary<int, string> Fixed = new();
    // a platform whose squares change places at the star: # always there, a there at first, b after the star, * the star, c where a chest is
    public static readonly string[] StarPlan = ["...#####...", "ccc..a..ccc", "ccc..a..ccc", ".b...a...b.", ".b..***..b.", ".bbb***bbb.", "....***....", ".....a.....", "...aaaaa..."];
    public static readonly (int X, int Y) Star = (256, (Top + 18) * 8 + 22 * 8);   // the star tile's middle, in pixels
    static Storey StarFloor(Section p)
    {
        var s = new Storey { Look = p.Look, Name = "star" }; s.Hall(p.X, Top + 4, 64 - 2 * p.X, 6).Way(28, Top + 10, 8, 8); const int x0 = 10, y0 = Top + 18; for (int j = 0; j < 9; j++) for (int i = 0; i < 11; i++) if (StarPlan[j][i] != '.') s.Open(x0 + i * 4, y0 + j * 4, 4, 4); s.Walls(); for (int j = 0; j < 9; j++) for (int i = 0; i < 11; i++) if (StarPlan[j][i] != '.') s.Grass(x0 + i * 4, y0 + j * 4, 4, 4);
        s.StairsUp(p.B, Top); s.StairsDown(p.A, Top); for (int k = 0; k < 4; k++) s.Lawn.Remove((y0 + 21 + k / 2) * 64 + 31 + k % 2); s.Piece(2, 0x1f, 31, y0 + 21); foreach (int x in new[] { 15, 47 }) { s.Chests.Add((x, y0 + 7)); s.Put(x, y0 + 7, 2, 2); for (int k = 0; k < 4; k++) s.Lawn.Remove((y0 + 7 + k / 2) * 64 + x + k % 2); } s.Ledge();
        for (int j = 0; j < 9; j++) for (int i = 0; i < 11; i++) { char c = StarPlan[j][i]; if (c is 'a' or 'b') s.Squares.Add(((x0 + i * 4) * 8, (y0 + j * 4) * 8)); if (c == 'b') s.Gaps.Add(((x0 + i * 4) * 8, (y0 + j * 4) * 8)); }
        return s;
    }
    // a gatehouse, and before it two platforms far out over the land with only sky between them
    public const int CloudY = 392;
    static Storey Clouds(Section p)
    {
        var s = new Storey { Look = p.Look, Name = "cloud" }; s.Hall(8, Top + 4, 48, 10).Way(14, Top + 14, 6, 8).Way(44, Top + 14, 6, 8); foreach (int x in new[] { 4, 40 }) s.Open(x, Top + 22, 20, 26); s.Walls(); foreach (int x in new[] { 4, 40 }) s.Grass(x, Top + 22, 20, 26); s.StairsUp(p.B, Top); s.StairsDown(p.A, Top); s.Hole(28, Top + 4, 8, 10, true);
        foreach (int y in new[] { Top + 24, Top + 44 }) foreach (int x in new[] { 10, 52 }) { s.Torches.Add((x, y)); s.Put(x, y, 2, 2); for (int k = 0; k < 4; k++) s.Lawn.Remove((y + k / 2) * 64 + x + k % 2); } s.Chests.Add((47, Top + 44)); s.Put(47, Top + 44, 2, 2); for (int k = 0; k < 4; k++) s.Lawn.Remove((Top + 44 + k / 2) * 64 + 47 + k % 2); s.Ledge(); return s;
    }

    static Storey Try(ulong seed, int floor, Section p, int t, int card)
    {
        var r = new Rng(seed, floor, 2 + t); var s = new Storey { Look = p.Look, Trick = TrickPlan.Of(seed, floor) }; int y0 = Top + 4, y1 = y0 + p.H, x0 = p.X, w = 64 - 2 * p.X, x1 = x0 + w; bool odd = (floor & 1) != 0; int up = odd ? p.B : p.A, down = odd ? p.A : p.B;
        void Mirror(Action<Func<int, int, int>> put) { put((x, n) => x); put((x, n) => 64 - x - n); }
        void Pair(int x, int y, int n, Action<int, int> put) => Mirror(m => put(m(x, n), y));
        var holes = new List<(int X, int Y, int W, int H)>(); var land = new List<(int X, int Y, int W, int H)>(); void Hole(int x, int y, int a, int b) => holes.Add((x, y, a, b)); void Land(int x, int y, int a, int b) => land.Add((x, y, a, b));
        var chest = new List<(int, int)>(); var column = new List<(int, int)>(); string name;
        if (card >= 100) { var d = new Draft(); name = ((More)(card - 100)).ToString().ToLowerInvariant(); y1 = 54; Build((More)(card - 100), s, p, r, d); holes = d.Holes; land = d.Lands; chest = d.Chests; column = d.Columns; }
        else        switch (p.Kind)
        {
            case Shape.Twin:
                {
                    s.Hall(8, y0, 20, p.H, 8).Hall(36, y0, 20, p.H, 8); int high = r.Chance(50) ? 6 : 8, low = r.Even(12, p.H - 8 - high); s.Way(28, y0 + low, 8, high);   // (a passage only in the straight part of a wall: its corners need 4 tiles on both sides)
                    if (p.H >= 38 && low >= 26 && r.Chance(40)) s.Way(28, y0 + 10, 8, 4);
                    int q = card % 3; name = "twin " + q;
                    if (q == 0) { int a = r.Even(6, 10), b = r.Even(6, 10); Pair(18 - a / 2, y0 + r.Even(10, Math.Max(10, p.H - b - 8)), a, (x, y) => Hole(x, y, a, b)); }
                    else if (q == 1) { Pair(11, y0 + 10, 2, (x, y) => column.Add((x, y))); Pair(23, y0 + 10, 2, (x, y) => column.Add((x, y))); Pair(11, y1 - 12, 2, (x, y) => column.Add((x, y))); Pair(23, y1 - 12, 2, (x, y) => column.Add((x, y))); }
                    else { int a = 12, b = r.Even(8, 12), y = y0 + r.Even(9, 11); Pair(12, y, a, (x, _) => Hole(x, y, a, b)); Pair(16, y, 4, (x, _) => Land(x, y, 4, b)); }
                    chest.Add((odd ? 17 : 45, y1 - 6)); if (r.Chance(40)) chest.Add((odd ? 45 : 17, y1 - 6)); break;
                }
            case Shape.Quad:
                {
                    foreach (int x in new[] { 8, 36 }) foreach (int y in new[] { y0, y0 + 24 }) s.Hall(x, y, 20, 16, p.Cut);
                    int closed = card % 4; name = "quad " + closed;   // one of the four passages is missing: never the short way only
                    int py = p.Cut > 0 ? 6 : 4, ph = p.Cut > 0 ? 4 : 8; if (closed != 0 && r.Chance(25)) s.Way(28, y0 + py, 8, ph); s.Way(28, y0 + 24 + py, 8, ph); s.Way(14, y0 + 16, 8, 8).Way(42, y0 + 16, 8, 8);
                    int a = r.Even(6, 10); if (closed == 0) Pair(18 - a / 2, y0 + 24 + 5, a, (x, y) => Hole(x, y, a, 6)); else if (closed == 1) { Pair(11, y0 + 24 + 3, 2, (x, y) => column.Add((x, y))); Pair(23, y0 + 24 + 3, 2, (x, y) => column.Add((x, y))); } else if (closed == 2) { Pair(10, y0 + 9, 4, (x, y) => Hole(x, y, 4, 4)); Pair(22, y0 + 9, 4, (x, y) => Hole(x, y, 4, 4)); }
                    chest.Add((r.Chance(50) ? 17 : 45, y1 - 4)); break;
                }
            case Shape.Cross:
                {
                    int arm = r.Even(8, 10), body = r.Even(14, 18); s.Way(20, y0, 24, arm).Hall(8, y0 + arm, 48, body).Way(20, y0 + arm + body, 24, p.H - arm - body);
                    int by = y0 + arm; Hole(28, y0, 8, arm + r.Even(0, 2)); int q = card % 3; name = "cross " + q;
                    if (q == 0) { int a = r.Even(8, 14); Hole(32 - a / 2, by + 5, a, body - 8); } else if (q == 1) { Pair(14, by + 4, 8, (x, y) => Hole(x, y, 8, body - 8)); } else { Pair(22, by + 5, 2, (x, y) => column.Add((x, y))); Pair(14, by + 5, 2, (x, y) => column.Add((x, y))); Hole(28, by + 6, 8, 6); }
                    Mirror(m => chest.Add((m(9, 2), by + body / 2 - 1))); if (r.Chance(50)) chest.RemoveAt(r.Below(2)); break;
                }
            default:
                {
                    s.Hall(x0, y0, w, p.H, p.Cut); int c = p.Cut, q = card % 6; name = $"{p.Kind} {q}";
                    if (q == 0)   // a court: a pit in the middle, sometimes with an island and its bridge
                    {
                        int a = r.Even(10, Math.Max(10, w - 20)), b = r.Even(8, Math.Max(8, p.H - 22)), y = y0 + 10 + (p.H - 16 - b) / 4 * 2; a = Math.Min(a, w - 2 * Math.Max(4, (c + 8) / 2 - 2)); Hole(32 - a / 2, y, a, b);
                        if (a >= 14 && b >= 12) { int g = b >= 16 ? 8 : 6, k = y + (b - g) / 4 * 2; Land(32 - g / 2, k, g, g); if (r.Chance(60)) Land(30, k + g, 4, y + b - k - g); else Land(30, y, 4, k - y); chest.Add((31, k + g / 2 - 1)); } else Mirror(m => column.Add((m(32 - a / 2 - 4, 2), y + b / 2 - 2)));
                        Hole(30, y0, 4, 8);
                    }
                    else if (q == 1)   // a walk around an open shaft; broken between the two stairs
                    {
                        int m = Math.Max(8, (c + 9) / 4 * 2 + 2), a = w - 2 * m, b = p.H - 8 - m; if (a < 8 || b < 8) return null; Hole(32 - a / 2, y0 + 8, a, b); int gap = r.Even(6, 8); Hole(32 - gap / 2, y0, gap, 8);
                        if (a >= 16 && b >= 16) { Land(28, y0 + 8 + (b - 8) / 4 * 2, 8, 8); int k = y0 + 8 + (b - 8) / 4 * 2 + 8; Land(30, k, 4, y0 + 8 + b - k); chest.Add((31, k - 5)); }
                    }
                    else if (q == 2)   // tongues of open air: the way winds
                    {
                        int l = p.H - r.Even(8, 10); Hole(28, y0, 8, l); int sx = 32 - Math.Max(14, (32 - x0) / 4 * 2 + 4), sl = r.Even(8, Math.Max(8, p.H - 24)); if (w >= 40) Pair(sx, y1 - sl - 6, 4, (x, y) => Hole(x, y, 4, sl)); chest.Add((31, y1 - 4));
                    }
                    else if (q == 3)   // a hall of columns
                    {
                        Hole(28, y0, 8, r.Even(10, 14)); int rows = p.H >= 38 ? 3 : 2, gap = (p.H - 16) / rows / 2 * 2; for (int i = 0; i < rows; i++) { int y = y0 + 11 + i * gap; int out_ = Math.Min(x0 + c / 2 + 4, 20); Pair(out_ / 2 * 2 + 1, y, 2, (x, yy) => column.Add((x, yy))); if (w >= 36) Pair(25, y, 2, (x, yy) => column.Add((x, yy))); }
                        chest.Add((31, y1 - 5));
                    }
                    else if (q == 4)   // islands and bridges
                    {
                        Hole(x0, y0, w, p.H); int L = Math.Min(p.A, p.B) - 2, R = 64 - L - 8, rows = p.H >= 38 ? 3 : 2, step = (p.H - 8 - 2) / rows / 2 * 2; int Y(int i) => y0 + i * step; bool mid1 = r.Chance(50);
                        for (int i = 0; i <= rows; i++) { int k = i == rows && c > 8 ? 2 : 0; if (i > 0 || true) { Land(L, Y(i), 8, 8); Land(R, Y(i), 8, 8); } if (i < rows) { Land(L + 2, Y(i) + 8, 4, step - 8 + (step < 8 ? 8 : 0)); Land(R + 2, Y(i) + 8, 4, step - 8 + (step < 8 ? 8 : 0)); } }
                        int row = r.Range(1, rows); Land(L + 8, Y(row) + 2, R - L - 8, 4); Land(28, Y(row), 8, 8); chest.Add((31, Y(row) + 3)); if (rows == 3 && r.Chance(50)) { int o = 1 + row % rows; Land(L + 8, Y(o) + 2, R - L - 8, 4); }
                    }
                    else   // a block in the middle: a corridor all around; the short way is broken
                    {
                        int m = Math.Max(8, (c + 9) / 4 * 2 + 2), a = w - 2 * m, b = p.H - 9 - m & ~1; if (a < 8 || b < 8) return null; s.Block(32 - a / 2, y0 + 9 & ~1, a, b); Hole(30, y0, 4, (y0 + 9 & ~1) - y0); chest.Add((31, y1 - 4)); if (r.Chance(50)) { Hole(x0 + 2 + c / 3 / 2 * 2, y0 + p.H / 4 * 2, 4, 4); Hole(64 - (x0 + 2 + c / 3 / 2 * 2) - 4, y0 + p.H / 4 * 2, 4, 4); }
                    }
                    break;
                }
        }
        s.Name = name; s.Walls(); if (floor > 1) foreach (var (x, y, a, b) in holes) s.Hole(x, y, a, b, true); foreach (var (x, y, a, b) in land) s.Fill(x, y, a, b);
        s.StairsUp(up, Top); s.Down = (down, Top); s.StairsDown(down, Top); s.Ledge();
        // what stands inside: only where it leaves the ways free
        bool Free(int x, int y, int a, int b, int room) { for (int j = y - room; j < y + b + room; j++) for (int i = x - room; i < x + a + room; i++) if (s.At(i, j) != Storey.Floor || s.Taken.Contains(j * 64 + i)) return false; return !(y < y0 + 8 && (x + a > up - 3 && x < up + 7 || x + a > down - 3 && x < down + 7)); }
        bool Edge(int x, int y, int a, int b) { for (int j = y - 1; j <= y + b; j++) for (int i = x - 1; i <= x + a; i++) if (s.At(i, j) is Storey.Air or Storey.Pit) return true; return false; }
        void Take(int x, int y, int a, int b) { for (int j = y; j < y + b; j++) for (int i = x; i < x + a; i++) s.Taken.Add(j * 64 + i); }
        foreach (var (cx, cy) in chest) foreach (int k in Enumerable.Range(0, 49).OrderBy(k => Math.Abs(k % 7 - 3) + Math.Abs(k / 7 - 3))) if ((cx + k % 7 - 3, cy + k / 7 - 3) is var (x, y) && Free(x, y, 2, 2, 0) && !Edge(x, y, 2, 2) && s.Stand(x, y + 2)) { s.Chests.Add((x, y)); s.Put(x, y, 2, 2); Take(x, y, 2, 2); Take(x - 1, y + 2, 4, 2); break; }
        for (int i = 0; i + 1 < column.Count; i += 2) if (Free(column[i].Item1, column[i].Item2, 2, 4, 1) && Free(column[i + 1].Item1, column[i + 1].Item2, 2, 4, 1)) for (int k = 0; k < (column[i] == column[i + 1] ? 1 : 2); k++) { s.Piece(1, 0x39, column[i + k].Item1, column[i + k].Item2); s.Put(column[i + k].Item1, column[i + k].Item2, 2, 4); Take(column[i + k].Item1 - 1, column[i + k].Item2, 4, 4); }
        // (a pair of lamps or pots leaves every way at least three tiles wide)
        int rooms = s.Rooms();
        bool Space(int x, int y)
        {
            var own = Enumerable.Range(0, 8).Select(k => (y + k / 4) * 64 + (k % 4 < 2 ? x : 60 - x) + k % 4).ToArray();
            s.Body.UnionWith(own);
            int now = s.Rooms();
            s.Body.ExceptWith(own);
            if (now > rooms) return false;
            rooms = now;
            return true;
        }
        int torches = 2 * r.Range(1, 2), pots = 2 * r.Range(0, 3); for (int k = 0; k < 60 && s.Torches.Count < torches; k++) { int x = r.Range(9, 29), y = y0 + r.Even(2, y1 - y0 - 4); if (Free(x, y, 2, 2, 1) && Free(62 - x, y, 2, 2, 1) && s.NearWall(x, y, 3) && Space(x, y)) { Pair(x, y, 2, (a, b) => { s.Torches.Add((a, b)); s.Put(a, b, 2, 2); Take(a - 1, b - 1, 4, 4); }); } }
        for (int k = 0; k < 60 && s.Pots.Count < pots; k++) { int x = r.Range(8, 29), y = y0 + r.Even(0, y1 - y0 - 2); if (Free(x, y, 2, 2, 0) && Free(62 - x, y, 2, 2, 0) && !Edge(x, y, 2, 2) && !Edge(62 - x, y, 2, 2) && s.NearWall(x, y, 1) && Space(x, y)) { Pair(x, y, 2, (a, b) => { s.Pots.Add((a, b)); s.Put(a, b, 2, 2); Take(a, b, 2, 2); }); } }
        for (int k = 0; k < 200 && s.Foes.Count < 6; k++) { int x = r.Range(8, 54), y = y0 + r.Range(8, y1 - y0 - 3); if (Free(x, y, 2, 2, 1)) { s.Foes.Add((x, y)); Take(x - 2, y - 2, 6, 6); } }
        return s.Foes.Count < 3 ? null : s;
    }
}
