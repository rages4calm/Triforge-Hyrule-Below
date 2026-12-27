using System.Diagnostics;
using Triforge.Api;

// A boss's platform: squares of it break away while he fights, and when he is beaten grass, hedges and trees grow over it from where he fell.
// TP_ROOF=1; TP_BREAK=AT:X:Y,... (32-pixel squares, in room pixels); TP_BLOOM=AT:X:Y
public sealed partial class HyruleBelowMod
{
    sealed class RoofState { public Storey Bare; public RoomDefinition D; public uint[] Stone, Garden, Full; public int From = -1, X, Y; public (int X, int Y) Star; public readonly List<(int X, int Y)> Squares = new(), Broken = new(); public readonly List<(int X, int Y, int T)> Later = new(); public readonly List<int> CloudTiles = new(); public bool Done; public readonly List<(uint[] Px, float X, float Y, int Age)> Loose = new(); }
    readonly Dictionary<int, RoofState> _roofs = new(); readonly List<(float X, float Y, float Vx, float Vy, int Age, int Kind)> _petals = new();

    // the picture without its garden: bare stone (what the platform looks like until the boss falls)
    void MakeRoof(int f, Storey s, RoomDefinition d, uint[] garden, TowerView.Level l)
    {
        var lawn = s.Lawn.ToArray(); s.Lawn.Clear(); var bare = StoreyDraw.Picture(s, d, out _, _back.View.LightMips[0]); foreach (int i in lawn) s.Lawn.Add(i); var r = new RoofState { Bare = s, D = d, Stone = bare, Garden = garden, Full = (uint[])bare.Clone() }; _roofs[f] = r; foreach (int t in lawn) { for (int k = 0; k < 64; k++) { int i = (t / 64 * 8 + k / 8) * 512 + t % 64 * 8 + k % 8; l.Px[i] = bare[i]; } TowerView.Mend(l, t, TowerView.Beyond(s.M, t)); } 
    }

    void EachRoof(TowerView v, int bx, int by)
    {
        v.Things.Clear(); if (!_roofs.TryGetValue(_shown, out var r) || !_made2.TryGetValue(_shown, out var made)) return; var l = made.L; var room = RoomOf(_shown);
        foreach (var q in Arg("TP_BREAK").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(z => z.Split(':').Select(int.Parse).ToArray())) if (q[0] == _n) BreakAt(q[1], q[2]);
        for (int k = 0; k < r.Loose.Count; k++) { var (px, x, y, age) = r.Loose[k]; age++; r.Loose[k] = (px, x, y, age); float z = age < 10 ? 0 : .055f * (age - 10) * (age - 10); if (z > v.Step - 4 && v.Levels.Count > 1 && v.Levels[1].Foot[Math.Clamp((int)y + 16, 0, 511) * 512 + Math.Clamp((int)x + 16, 0, 511)] == 1) { r.Loose[k] = (px, x, y, 999); continue; } v.Things.Add(new(px, 32, 32, x + (age < 10 ? age % 4 / 2 : 0), y, Math.Max(.6f, z), 1, Math.Min(200, (int)(z * .12f)), 0xffb0a090)); } r.Loose.RemoveAll(q => q.Age > 170);
        if (Arg("TP_BLOOM") is { Length: > 0 } b && b.Split(':').Select(int.Parse).ToArray() is var at && at[0] == _n) { r.From = 0; r.X = at[1]; r.Y = at[2]; Say($"frame {_n}: the platform blooms"); }
        if (r.From < 0) return; int n = r.From++;
        if (!r.Done)
        {
            // grass first, from where he fell; what stands on it comes up behind the front
            float grass = 2.3f * n, tall = 2.0f * (n - 34); bool all = true; const uint green = 0xff4a9c4a; foreach (int t in r.Bare.Lawn)
            {
                int tx = t % 64 * 8, ty = t / 64 * 8; float far = MathF.Sqrt((tx + 4 - r.X) * (tx + 4 - r.X) + (ty + 4 - r.Y) * (ty + 4 - r.Y)); bool grown = _grown.Contains(_shown * 4096 + t); if (grown && l.Foot[ty * 512 + tx] == 1) continue; bool wait = !grown && r.Bare.Solid.Contains(t) && Math.Abs(tx + 4 - (Game.Link.X - bx + 8)) < 30 && Math.Abs(ty + 4 - (Game.Link.Y - by + 16)) < 30;   // no hedge grows over Link: grass, until he steps aside
                if (tall > far + 30 && !wait) { for (int k = 0; k < 64; k++) { int i = (ty + k / 8) * 512 + tx + k % 8; l.Px[i] = r.Garden[i]; } TowerView.Mend(l, t, TowerView.Beyond(r.Bare.M, t)); _grown.Add(_shown * 4096 + t); Kind(t, (byte)(r.Bare.Solid.Contains(t) ? 1 : 0)); continue; }
                all = false; if (grass < far - 24) continue; for (int k = 0; k < 64; k++) { int x = tx + k % 8, y = ty + k / 8, i = y * 512 + x; float d = MathF.Sqrt((x - r.X) * (x - r.X) + (y - r.Y) * (y - r.Y)) + (Hash(x >> 1, y >> 1) & 15); if (grass > d) { uint g = r.Garden[i]; l.Px[i] = grass - d < 5 ? 0xffb8f0a0 : !wait && (g == green || tall > d) ? g : green; } } TowerView.Mend(l, t, TowerView.Beyond(r.Bare.M, t));
            }
            if (all) { r.Done = true; Say($"frame {_n}: the garden is grown after {n} frames"); }
            if (n < 110) for (int k = 0; k < 3; k++) { float a = _sky.NextSingle() * MathF.Tau, rad = Math.Min(grass, 190) * (.7f + .3f * _sky.NextSingle()); float x = r.X + rad * MathF.Cos(a), y = r.Y + rad * .8f * MathF.Sin(a); if (x is > 100 and < 412 && y is > 208 and < 460) _petals.Add((x, y, .9f * MathF.Cos(a) + .3f, -.9f - .8f * _sky.NextSingle(), 0, _sky.Next(3))); }
        }
        for (int k = 0; k < _petals.Count; k++) { var (x, y, vx, vy, age, kind) = _petals[k]; _petals[k] = (x + vx + .5f * MathF.Sin(age * .11f + kind), y + vy, vx * .985f + .006f, Math.Min(.42f, vy + .022f), age + 1, kind); } _petals.RemoveAll(p => p.Age > 150);
    }
    // what a place is, from now on and at every later visit
    void Kind(int t, byte kind) { Game.World.Tiles.SetInRoom(RoomOf(_shown), t & 63, t >> 6, (TileBehavior)kind); Game.Memory.Set_dung_bg2_attr_table(t, kind); }
    readonly HashSet<int> _grown = new(); static int Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return (int)(h ^ h >> 16) & 0x7fffffff; }

    void BreakAt(int x, int y)
    {
        var r = _roofs[_shown]; var made = _made2[_shown]; var l = made.L; var w = Stopwatch.StartNew(); var piece = new uint[32 * 32]; for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++) piece[j * 32 + i] = l.Px[(y + j) * 512 + x + i]; r.Loose.Add((piece, x, y, 0));
        for (int j = y / 8; j < y / 8 + 4; j++) for (int i = x / 8; i < x / 8 + 4; i++) { r.Bare.M[j * 64 + i] = Storey.Pit; Kind(j * 64 + i, 0x20); } r.Broken.Add((x, y));
        var lawn = r.Bare.Lawn.ToArray(); r.Bare.Lawn.Clear(); r.Stone = StoreyDraw.Picture(r.Bare, r.D, out _, _back.View.LightMips[0]); foreach (int i in lawn) r.Bare.Lawn.Add(i); foreach (int t in lawn) { for (int k = 0; k < 64; k++) { int i = (t / 64 * 8 + k / 8) * 512 + t % 64 * 8 + k % 8; l.Px[i] = r.Stone[i]; } TowerView.Mend(l, t, TowerView.Beyond(r.Bare.M, t)); }
        Say($"frame {_n}: a square of the floor breaks at {x},{y}: {w.Elapsed.TotalMilliseconds:F1} ms");
    }

    static readonly uint[][] s_petal = [[0xffe0a0ff, 0xffb070f0], [0xfff0f0ff, 0xffc8d8ff], [0xff80e8ff, 0xff50b8f0]];
    void DrawPetals(int bx, int by) { foreach (var (x, y, _, _, age, kind) in _petals) { bool flat = age / 7 % 2 == 0; Game.Graphics.DrawWorldInFront(_petalPics[kind * 2 + (flat ? 0 : 1)], 0, bx + (int)x, by + (int)y, 3); } }
    readonly ModImage[] _petalPics = s_petal.SelectMany(c => new[] { new ModImage(3, 2, [c[0], c[0], 0, 0, c[1], c[0]]), new ModImage(2, 3, [c[0], 0, c[0], c[1], 0, c[1]]) }).ToArray();
}
