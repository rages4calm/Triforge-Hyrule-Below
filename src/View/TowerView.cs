using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace HyruleBelow;

// The view past the edge of a floor: the tower itself as a solid body (its outer walls going down, the real floors below
// through the pits, terraces where the tower is wider), clouds, and far below the land. The camera looks straight down
// with its vanishing point a little to the south, so the floor Link stands on fits the game's own picture exactly and
// every deeper thing shrinks toward it. No game types in here.
internal sealed partial class TowerView(LandView land)
{
    public sealed partial class Level
    {
        public uint[] Px; public byte[] Foot, Full, Own; public float[] Far, Halo; public readonly byte[] Dir = new byte[512 * 512]; public Level Wall; public uint Stone, Tone;   // Foot by pixel: 0 open air, 1 stone, 2 a pit; Full, Own by tile: nothing to see through; drawn here, not by the game; Far: pixels to the outside of the tower, at a quarter; Wall: the outline of the wall under this floor
    }
    public readonly List<Level> Levels = new();                 // [0]: the floor Link is on, [1]: the one below...
    public readonly List<(float Down, float Tall)> Stack = new();   // how deep every level lies under the first one and how tall the storeys under it are; empty: one storey after the other, all alike
    public float CamX, CamY, Time;                              // the room pixel in the middle of the screen
    public float F = 420, Vp = 170, Step = 64, Slab = 14, Depth = 900;   // eye over the floor; vanishing point under the screen's middle; storey height; slab; the ground's depth
    public float Night, Dusk, Dark; public int Threads = 4; public bool Graded;   // Graded: the engine darkens and warms the whole picture (Game.Graphics.Grade): no tint of the hour here
    float Dim => Graded ? 0 : Night; float Warm => Graded ? 0 : Dusk; public (float X, float Y, float R)[] LampsShown = [];   // where the land's lights are on the screen
   
    public float Haze = .30f, HazeMore = .30f, Soft = 1f, Grey = .14f;
    public float Lift, Fade = 1; public bool Moving;             // between two floors: Levels[0] is Lift pixels over the plane Link is on, seen Fade (0-1) strong; all of the picture is drawn here then
    public (float At, float Size, float Much)[] Clouds = [];    // cloud layers: depth under the floor, size, share of the sky
    public (int X, int Y, int Size, uint Color)[] Lamps = [];   // lights on the land at night
    readonly LandView _land = land; const int N = 512; const MethodImplOptions Fast = MethodImplOptions.AggressiveOptimization, Inline = MethodImplOptions.AggressiveInlining;

    // what a see-through pixel of a tile looks into: 0 the open air, 2 a pit; beside a rim it is what lies beyond that rim
    public static byte Beyond(byte[] cell, int t)
    {
        if (cell[t] is Storey.Air or Storey.Wall) return 0; if (cell[t] == Storey.Pit) return 2; int x = t & 63, y = t >> 6;
        for (int k = 0; k < 9; k++) { int i = x + k % 3 - 1, j = y + k / 3 - 1; if ((uint)i < 64 && (uint)j < 64 && cell[j * 64 + i] == Storey.Air) return 0; } return 2;
    }

    public static Level Make(uint[] px, byte[] cell, IEnumerable<int> own = null)
    {
        var l = new Level { Px = px, Foot = new byte[N * N], Full = new byte[4096], Far = new float[128 * 128], Own = new byte[4096] }; foreach (int i in own ?? []) l.Own[i] = 1;
        for (int t = 0; t < 4096; t++)
        {
            int full = 1; byte open = Beyond(cell, t); for (int k = 0; k < 64; k++) { int i = (t / 64 * 8 + k / 8) * N + t % 64 * 8 + k % 8; bool on = px[i] >> 24 != 0; if (!on) full = 0; l.Foot[i] = on ? (byte)1 : open; }
            l.Full[t] = (byte)full;
        }
        { long r = 0, g = 0, b = 0, n = 0; for (int t = 0; t < 4096; t++) if (cell[t] == Storey.Wall) for (int k = 0; k < 64; k++) { uint c = px[(t / 64 * 8 + k / 8) * N + t % 64 * 8 + k % 8]; if (c >> 24 == 0) continue; r += c & 255; g += c >> 8 & 255; b += c >> 16 & 255; n++; } l.Stone = n > 0 ? LandView.Rgb((int)(r / n), (int)(g / n), (int)(b / n)) : 0; r = g = b = n = 0; for (int i = 0; i < px.Length; i += 3) { uint c = px[i]; if (c >> 24 == 0 || cell[(i >> 12) * 64 + ((i & 511) >> 3)] == Storey.Wall) continue; r += c & 255; g += c >> 8 & 255; b += c >> 16 & 255; n++; } l.Tone = n > 0 ? LandView.Rgb((int)(r / n), (int)(g / n), (int)(b / n)) : l.Stone; }
        // how far the tower is from every place outside of it (two sweeps)
        var f = l.Far; for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { bool any = false; for (int k = 0; k < 16 && !any; k++) any = l.Foot[(y * 4 + k / 4) * N + x * 4 + k % 4] != 0; f[y * 128 + x] = any ? 0 : 1e6f; }
        void Near(int i, int j, float d) { if (f[j] + d < f[i]) f[i] = f[j] + d; }
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { int i = y * 128 + x; if (x > 0) Near(i, i - 1, 4); if (y > 0) { Near(i, i - 128, 4); if (x > 0) Near(i, i - 129, 5.6f); if (x < 127) Near(i, i - 127, 5.6f); } }
        for (int y = 127; y >= 0; y--) for (int x = 127; x >= 0; x--) { int i = y * 128 + x; if (x < 127) Near(i, i + 1, 4); if (y < 127) { Near(i, i + 128, 4); if (x < 127) Near(i, i + 129, 5.6f); if (x > 0) Near(i, i + 127, 5.6f); } }
        l.Halo = Shade(l); return l;
    }

    public readonly long[] Cost = new long[3]; public readonly long[] Count = new long[6];   // rays outside, rays in pits, steps, outer hits, floors sampled
    static float[] Shade(Level l)   // a soft shade around the floor: how much of it is near, by tile
    {
        var a = new float[4096]; for (int i = 0; i < 4096; i++) a[i] = l.Foot[(i / 64 * 8 + 4) * N + i % 64 * 8 + 4] == 0 ? 0 : 1; var b = new float[4096];
        for (int p = 0; p < 2; p++) { Blur(a, b, 1); Blur(b, a, 64); }
        return a;
        static void Blur(float[] s, float[] d, int step) { for (int i = 0; i < 4096; i++) { float v = 0; int at = step == 1 ? i & 63 : i >> 6; for (int k = -3; k <= 3; k++) if (at + k is >= 0 and < 64) v += s[i + k * step]; d[i] = v / 7; } }
    }

    // ---- one frame
    public byte[] Room = [];   // of the last picture: where the floor itself is: 1 drawn here, 2 by the game (none on a ride: Moving)
    uint[] _px, _soft = []; int _w, _h, _left, _top, _w2, _h2, _l0, _blend, _hz, _grey, _tr, _tg, _tb; float _ql; uint _haze, _white, _shade, _sea0, _sea1, _under; ushort[] _way; float[] _len; float _vp; int[] _low = new int[8]; readonly float[] _reach = new float[Turn]; const int Turn = 1024; float[] _down = [], _tall = [];

    public void Render(uint[] px, int W, int H, int left, int top)
    {
        if (Levels.Count == 0) return;   // (the one frame after a save state, before a floor is there)
        int stack = Levels.Count; if (_down.Length < stack) (_down, _tall) = (new float[stack + 8], new float[stack + 8]); for (int i = 0; i < stack; i++) (_down[i], _tall[i]) = Stack.Count == stack ? Stack[i] : (i * Step, Step);
        _px = px; bool fresh = _way == null || _w != W || _h != H || _left != left || _top != top || _vp != Vp; (_w, _h, _left, _top, _vp, _w2, _h2) = (W, H, left, top, Vp, W / 2 + 2, H / 2 + 2);
        if (fresh)
        {
            _way = new ushort[W * H]; _len = new float[W * H]; _soft = new uint[_w2 * _h2];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float rx = x + left + .5f - 128, ry = y + top + .5f - 112 - Vp; _way[y * W + x] = (ushort)((int)((MathF.Atan2(ry, rx) / MathF.Tau + 1) * Turn) % Turn); _len[y * W + x] = MathF.Sqrt(rx * rx + ry * ry); }
        }
        if (Room.Length != W * H) Room = new byte[W * H]; else Array.Clear(Room);
        _ql = 1 + Depth / F; float lod = Math.Clamp(MathF.Log2(Math.Max(1, _ql)) + Soft, 0, 5.9f); _l0 = (int)lod; _blend = (int)((lod - _l0) * 256); _hz = (int)((Haze + HazeMore * Math.Clamp((_ql - 2) / 9, 0, 1)) * 256); _grey = (int)(Grey * 256); int dk = (int)(Dark * 200);
        _haze = LandView.Mix(LandView.Lerp3(LandView.Rgb(178, 204, 236), LandView.Rgb(248, 164, 108), Graded ? LandView.Rgb(60, 68, 106) : LandView.Rgb(46, 60, 116), Dusk, Night), LandView.Rgb(74, 54, 92), dk); _under = 0xff000000 | (_haze >> 2 & 0x3f3f3f);
        _white = LandView.Mix(LandView.Lerp3(LandView.Rgb(250, 252, 255), LandView.Rgb(255, 214, 166), Graded ? LandView.Rgb(226, 228, 220) : LandView.Rgb(124, 142, 198), Dusk, Night), LandView.Rgb(150, 126, 168), dk); _shade = LandView.Mix(LandView.Lerp3(LandView.Rgb(190, 206, 230), LandView.Rgb(206, 124, 128), LandView.Rgb(62, 76, 134), Dusk, Night), LandView.Rgb(70, 52, 92), dk);
        _sea0 = LandView.Mix(LandView.Rgb(150, 178, 214), _haze, 90); _sea1 = LandView.Rgb(248, 250, 255);
        _tr = (int)(256 * (1 - Dim * .56f) * (1 + Warm * .04f)); _tg = (int)(256 * (1 - Dim * .45f) * (1 - Warm * .20f)); _tb = (int)(256 * (1 - Dim * .10f) * (1 - Warm * .40f)); _land.Time = Time; Overcast(); for (int i = 0; i < Clouds.Length; i++) _low[i] = Low(Clouds[i].Much);
        var all = new ParallelOptions { MaxDegreeOfParallelism = Threads }; int bands = (_h2 + 7) / 8;
        _mist = MistColor();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Parallel.For(0, 8 + bands, all, i => { if (i < 8) Reach(i * Turn / 8, (i + 1) * Turn / 8); else Below(_soft, (i - 8) * 8, Math.Min(_h2, (i - 7) * 8)); }); long t1 = System.Diagnostics.Stopwatch.GetTimestamp(); Night2(); long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        Parallel.For(0, (H + 7) / 8, all, i => Rows(i * 8, Math.Min(H, i * 8 + 8))); if (Things.Count > 0) Place(); if (Cumuli.Count > 0) Drifting(); if (Air.Rain > .01f || Air.Snow > .01f) Falling(); long t3 = System.Diagnostics.Stopwatch.GetTimestamp(); Cost[0] += t1 - t0; Cost[1] += t2 - t1; Cost[2] += t3 - t2;
    }

    // how far the tower reaches from the vanishing point in every direction: beyond it a sight line meets only the land
    [MethodImpl(Fast)]
    void Reach(int from, int to)
    {
        float ox = CamX, oy = CamY + Vp; for (int a = from; a < to; a++)
        {
            float best = 0, c = MathF.Cos((a + .5f) * MathF.Tau / Turn), s = MathF.Sin((a + .5f) * MathF.Tau / Turn);
            foreach (var l in Levels) { float r = 760; while (r > best) { float gap = Far(l, ox + c * r, oy + s * r); if (gap < 5.6f) break; r -= gap - 4; } if (r > best) best = r; }
            _reach[a] = Moving ? (best + 8) / (1 - Lift / F) : best + 8;
        }
    }

    // land, clouds and the floor's soft shade, at half size (all of it is soft): sample i at screen pixel left + 2i - 1
    [MethodImpl(Fast)]
    void Below(uint[] soft, int from, int to)
    {
        var l0 = Levels[0]; var mips = Dark > .5f ? _land.DarkMips : _land.LightMips; float k = _ql * 2; Span<uint> line = stackalloc uint[_w2];
        for (int j = from; j < to; j++)
        {
            float sy = _top + 2 * j - 1, ry = sy - 112 - Vp, wy = _land.TowerY + CamY + Vp - 256 + ry * _ql, x0 = _land.TowerX + CamX - 256 + (_left - 1 - 128) * _ql, ry2 = CamY + sy - 112; int y0 = (int)ry2 - 2, y1 = (int)ry2 + 2;
            // the part of the row that is needed at all
            int a = 0, b = _w2; float rx0 = CamX + _left - 1 - 128; if (!Moving) { while (a < b && Shut(l0, rx0 + 2 * a, y0, y1)) a++; while (b > a && Shut(l0, rx0 + 2 * b - 2, y0, y1)) b--; } if (a == b) continue; var part = line[a..b]; x0 += a * k;
            if (Dark is > .004f and < .996f) Turning(part, x0, wy, k); else LandView.Row(part, mips, _l0, _blend, x0, wy, k, 256); if (Air.Autumn > .01f || Air.White > .01f) Seasons(part, x0, wy, k); _land.Edge(part, x0, wy, k, _sea0, _sea1, _haze, 0);
            for (int x = 0; x < part.Length; x++) { uint c = part[x]; int g = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8); part[x] = LandView.Mix(LandView.Tint(LandView.Mix(c, LandView.Rgb(g, g, g), _grey), _tr, _tg, _tb), _haze, _hz); } if (_shadow > 0) Shadows(part, x0, wy, k);
            part.CopyTo(soft.AsSpan(j * _w2 + a));
        }
    }

    // the land turns: the other world rolls out from under the tower like a wave, a violet light at its edge (only while it happens)
    [MethodImpl(Fast)]
    void Turning(Span<uint> part, float x0, float wy, float k)
    {
        Span<uint> other = stackalloc uint[part.Length]; LandView.Row(part, _land.LightMips, _l0, _blend, x0, wy, k, 256); LandView.Row(other, _land.DarkMips, _l0, _blend, x0, wy, k, 256);
        var m = LandView.CloudMap; const int c1 = LandView.Cloud - 1; int cy = ((int)(wy / 3) & c1) * LandView.Cloud; float dy = wy - _land.TowerY, reach = (50 + MathF.Pow(Dark, 1.3f) * 430) * _ql, wide = 7 * _ql;
        for (int x = 0; x < part.Length; x++)
        {
            float lx = x0 + x * k, dx = lx - _land.TowerX, d = MathF.Sqrt(dx * dx + dy * dy) + (m[cy + ((int)(lx / 3) & c1)] - 128) * .16f * _ql, t = (reach - d) / wide; if (t <= -1) continue;
            if (t > 0) part[x] = LandView.Mix(part[x], other[x], (int)(256 * Math.Min(1, t))); float rim = t < 0 ? 1 + t : Math.Max(0, 1 - t / 2.6f); if (rim > 0) part[x] = LandView.Add(part[x], 0xffff70c8, (int)(rim * rim * 200));
        }
    }

    void Night2()   // the lights of the land, then clouds and shade over everything
    {
        if (Night > .05f && Lamps.Length > 0) foreach (var (lx, ly, size, color) in Lamps)
            {
                float sx = (lx - _land.TowerX + 256 - CamX) / _ql + 128, sy = (ly - _land.TowerY + 256 - CamY - Vp) / _ql + 112 + Vp; float i = (sx - _left + 1) / 2, j = (sy - _top + 1) / 2, r = Math.Clamp(size / _ql * .22f, .62f, 5), wide = r * 3.4f; int i0 = (int)MathF.Floor(i - wide), i1 = (int)MathF.Ceiling(i + wide), j0 = (int)MathF.Floor(j - wide), j1 = (int)MathF.Ceiling(j + wide); float live = Night * (.86f + .14f * MathF.Sin(Time * 3.1f + lx * .37f + ly * .11f));
                for (int y = Math.Max(0, j0); y <= Math.Min(_h2 - 1, j1); y++) for (int x = Math.Max(0, i0); x <= Math.Min(_w2 - 1, i1); x++) { float d = MathF.Sqrt((x - i) * (x - i) + (y - j) * (y - j)), core = Math.Clamp(1.25f - d / r, 0, 1), halo = Math.Max(0, 1 - d / wide); int t = (int)((core * 235 + halo * halo * 74) * live); if (t > 0) _soft[y * _w2 + x] = LandView.Add(_soft[y * _w2 + x], color, t); }
            }
        Parallel.For(0, (_h2 + 7) / 8, new ParallelOptions { MaxDegreeOfParallelism = Threads }, i => Sky(i * 8, Math.Min(_h2, i * 8 + 8)));
    }

    [MethodImpl(Fast)]
    void Sky(int from, int to)
    {
        var l0 = Levels[0]; for (int j = from; j < to; j++)
        {
            float sy = _top + 2 * j - 1, ry = sy - 112 - Vp, ry2 = CamY + sy - 112, rx0 = CamX + _left - 1 - 128; int y0 = (int)ry2 - 2, y1 = (int)ry2 + 2, a = 0, b = _w2; if (!Moving) { while (a < b && Shut(l0, rx0 + 2 * a, y0, y1)) a++; while (b > a && Shut(l0, rx0 + 2 * b - 2, y0, y1)) b--; } if (a == b) continue; var line = _soft.AsSpan(j * _w2, _w2);
            for (int n = 0; n < Clouds.Length; n++)
            {
                var (at, size, _) = Clouds[n]; if (at <= 0) continue; float q = 1 + at / F, over = Over(at) * 256, v = (CamY + Vp + ry * q) / size, du = 2 * q / size, u = (CamX + (_left - 1 - 128) * q + Drift) / size + 4096 + a * du;
                if (Air.Flash > .01f) { for (int x = a; x < b; x++, u += du) { float p = Puff(u, v, at, _low[n], out uint c); if (p > 0) line[x] = LandView.Mix(line[x], Lit(c, CamX + (_left + 2 * x - 1 - 128) * q, CamY + Vp + ry * q), (int)(p * over)); } continue; }
                for (int x = a; x < b; x++, u += du) { float p = Puff(u, v, at, _low[n], out uint c); if (p > 0) line[x] = LandView.Mix(line[x], c, (int)(p * over)); }
            }
            float hy = CamY + Vp - 14 + ry * 1.06f; var h0 = Levels[0].Halo; var h1 = Moving && Levels.Count > 1 ? Levels[1].Halo : h0; for (int x = a; x < b; x++) { float hx = CamX + (_left + 2 * x - 1 - 128) * 1.06f, h = Halo(h0, hx, hy); if (h1 != h0) h = h * Fade + Halo(h1, hx, hy) * (1 - Fade); if (h > 0) line[x] = LandView.Mix(line[x], _under, (int)(h * 140)); }
        }
    }

    [MethodImpl(Inline)] static bool Shut(Level l, float x, int y0, int y1) => Closed(l, (int)x - 2, y0) && Closed(l, (int)x + 2, y0) && Closed(l, (int)x - 2, y1) && Closed(l, (int)x + 2, y1);
    [MethodImpl(Inline)] static bool Closed(Level l, int x, int y) => (uint)x < N && (uint)y < N && l.Full[(y >> 3) * 64 + (x >> 3)] != 0;

    [MethodImpl(Fast)]
    void Rows(int from, int to)
    {
        if (Moving) { Between(from, to); return; } var l0 = Levels[0]; var px = _px; var soft = _soft; int W = _w, w2 = _w2, near = Sharp; Span<uint> ground = stackalloc uint[near > 0 ? W : 0]; for (int row = from; row < to; row++)
        {
            float ry = row + _top + .5f - 112 - Vp; if (near > 0) Ground(ground, ry); int fy = (int)MathF.Floor(CamY + Vp + ry), j = row + 1 >> 1, dy = (row & 1) == 0 ? 3 : 1, at = row * W, s0 = j * w2; float cx = CamX + _left + .5f - 128; int run = 0, start = 0;
            for (int x = 0; x < W; x++)
            {
                int fx = (int)MathF.Floor(cx + x); if (Closed(l0, fx, fy)) { run = 99; int more = Math.Min(8 - (fx & 7), W - x); l0.Px.AsSpan(fy * N + fx, more).CopyTo(px.AsSpan(at + x)); Room.AsSpan(at + x, more).Fill((byte)(l0.Own[(fy >> 3) * 64 + (fx >> 3)] != 0 ? 1 : 2)); x += more - 1; continue; }
                int foot = Foot(l0, fx, fy); if (foot == 1) { run = 99; px[at + x] = l0.Px[fy * N + fx]; Room[at + x] = (byte)(l0.Own[(fy >> 3) * 64 + (fx >> 3)] != 0 ? 1 : 2); continue; }
                uint c = 0; if (foot == 2 || _len[at + x] <= _reach[_way[at + x]]) c = Through(x + _left + .5f - 128, ry, foot, 0, 0);
                if (c != 0) { if (run == 0) start = x; run = foot == 2 ? 99 : run + 1; px[at + x] = c; continue; }
                if (run is 1 or 2 && start + run == x) for (int k = start; k < x; k++) px[at + k] = Far2(ground, k, near, Behind(soft, s0 + (k + 1 >> 1), w2, (k & 1) == 0 ? 3 : 1, dy));   // (a wall seen edge-on is a line without width: not drawn)
                run = 0; px[at + x] = Far2(ground, x, near, Behind(soft, s0 + (x + 1 >> 1), w2, (x & 1) == 0 ? 3 : 1, dy));
            }
        }
    }

    [MethodImpl(Inline)] static uint Far2(Span<uint> ground, int x, int near, uint half) => near == 0 ? half : LandView.Mix(half, ground[x], near);
    [MethodImpl(Inline)]
    static uint Behind(uint[] soft, int i, int w2, int dx, int dy)   // the background, from half size
    {
        uint p = soft[i], q = soft[i + 1], r = soft[i + w2], u = soft[i + w2 + 1]; int a = (4 - dx) * (4 - dy), b = dx * (4 - dy), e = (4 - dx) * dy, d = dx * dy;
        return 0xff000000 | (uint)((p & 0xff00ff) * a + (q & 0xff00ff) * b + (r & 0xff00ff) * e + (u & 0xff00ff) * d >> 4) & 0xff00ff | (uint)((p & 0xff00) * a + (q & 0xff00) * b + (r & 0xff00) * e + (u & 0xff00) * d >> 4) & 0xff00;
    }

    // how much of the land is drawn pixel by pixel (0-256): all of it on the lawn, nothing from floor 3 up
    int Sharp => (int)(256 * Math.Clamp((1.5f - _ql) / .3f, 0, 1) * (1 - Math.Clamp(Soft, 0, 1)));

    // one row of the land at full size, with the same light and air as at half size
    [MethodImpl(Fast)]
    void Ground(Span<uint> part, float ry)
    {
        float k = _ql, wy = _land.TowerY + CamY + Vp - 256 + ry * k, x0 = _land.TowerX + CamX - 256 + (_left + .5f - 128) * k; var mips = Dark > .5f ? _land.DarkMips : _land.LightMips;
        LandView.Row(part, mips, 0, 0, x0, wy, k, 256); if (Air.Autumn > .01f || Air.White > .01f) Seasons(part, x0, wy, k); _land.Edge(part, x0, wy, k, _sea0, _sea1, _haze, 0);
        for (int x = 0; x < part.Length; x++) { uint c = part[x]; int g = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8); part[x] = LandView.Mix(LandView.Tint(LandView.Mix(c, LandView.Rgb(g, g, g), _grey), _tr, _tg, _tb), _haze, _hz); } if (_shadow > 0) Shadows(part, x0, wy, k); if (Night > .05f) NearLights(part, ry);
    }

    // between two floors: the picture without the upper one, and the one with it, mixed
    [MethodImpl(Fast)]
    void Between(int from, int to)
    {
        var px = _px; var soft = _soft; int W = _w, w2 = _w2, mix = (int)(Fade * 256); float up = -Lift, low = Step - Lift; int near = Sharp; Span<uint> ground = stackalloc uint[near > 0 ? W : 0]; for (int row = from; row < to; row++)
        {
            float ry = row + _top + .5f - 112 - Vp; if (near > 0) Ground(ground, ry); int j = row + 1 >> 1, dy = (row & 1) == 0 ? 3 : 1, at = row * W, s0 = j * w2, run = 0;
            for (int x = 0; x < W; x++)
            {
                float rx = x + _left + .5f - 128; uint a = 0, b = 0; if (_len[at + x] <= _reach[_way[at + x]]) { if (mix < 256) a = Through(rx, ry, -1, 1, low); if (mix > 0) b = Through(rx, ry, -1, 0, up); }
                // (a wall seen edge-on is a line without width: not drawn)
                if (a != 0 || b != 0) run++; else { if (run is 1 or 2 && run < x) for (int k = x - run; k < x; k++) px[at + k] = Far2(ground, k, near, Behind(soft, s0 + (k + 1 >> 1), w2, (k & 1) == 0 ? 3 : 1, dy)); run = 0; }
                uint c = 0; if (mix < 256 && a == 0 || mix > 0 && b == 0) c = Behind(soft, s0 + (x + 1 >> 1), w2, (x & 1) == 0 ? 3 : 1, dy); if (near > 0 && c != 0) c = LandView.Mix(c, ground[x], near); if (a == 0) a = c; if (b == 0) b = c; px[at + x] = mix == 0 ? a : mix == 256 ? b : LandView.Mix(a, b, mix) | 0xff000000;
            }
        }
    }

    static float Halo(float[] m, float x, float y)
    {
        x = x / 8 - .5f; y = y / 8 - .5f; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); if (x0 < -1 || y0 < -1 || x0 > 63 || y0 > 63) return 0; float fx = x - x0, fy = y - y0;
        return (V(m, x0, y0) * (1 - fx) + V(m, x0 + 1, y0) * fx) * (1 - fy) + (V(m, x0, y0 + 1) * (1 - fx) + V(m, x0 + 1, y0 + 1) * fx) * fy;
    }
    [MethodImpl(Inline)] static float V(float[] m, int a, int b) => (uint)a < 64 && (uint)b < 64 ? m[b * 64 + a] : 0;

    // ---- clouds
    static int[] s_share;
    static int Low(float share)   // from which cloud value up this share of the sky is covered
    {
        if (s_share == null) { var h = new int[256]; foreach (byte v in LandView.CloudMap) h[v]++; var t = new int[101]; long sum = 0; int at = 100; for (int v = 255; v >= 0 && at >= 0; v--) { sum += h[v]; while (at >= 0 && sum * 100 >= (100 - at) * (long)LandView.CloudMap.Length) t[100 - at--] = v; } s_share = t; }
        return s_share[Math.Clamp((int)(share * 100), 0, 100)];
    }
    // one cloud layer at one place: how thick (0-1) and its color
    [MethodImpl(Inline)]
    float Puff(float u, float v, float at, int lo, out uint color)
    {
        const int c = LandView.Cloud - 1; var m = LandView.CloudMap; int x = (int)MathF.Floor(u), y = (int)MathF.Floor(v) + (int)(at * .37f), n = m[(y & c) * LandView.Cloud + (x & c)]; if (n <= lo) { color = 0; return 0; }
        float a = Math.Min(1, (n - lo) / 46f); int near = n - m[(y - 9 & c) * LandView.Cloud + (x - 7 & c)], wide = n - m[(y - 26 & c) * LandView.Cloud + (x - 20 & c)], thick = n - lo; color = LandView.Mix(_shade, _white, Math.Clamp(126 + near * 4 + wide * 2 + (thick < 70 ? thick : 70 - (thick - 70) / 3), 0, 256)); return a * a * (3 - 2 * a);
    }
    static float Over(float at) => Math.Clamp(at / 380, 0, 1) * .86f;   // a cloud just under the floor is still thin
    uint Veil(uint c, float rx, float ry, float z)   // the clouds between the eye and a place of the tower
    {
        for (int n = 0; n < Clouds.Length; n++) { var (at, size, _) = Clouds[n]; if (at <= 0 || at >= z) continue; float q = 1 + at / F, a = Puff((CamX + rx * q + Drift) / size + 4096, (CamY + Vp + ry * q) / size, at, _low[n], out uint k); if (a > 0) c = LandView.Mix(c, k, (int)(a * Over(at) * 256)); }
        return c;
    }

    // ---- the tower
    [MethodImpl(Inline)] static int Foot(Level l, float x, float y) => x >= 0 && y >= 0 && x < N && y < N ? l.Foot[(int)y * N + (int)x] : 0;
    // (outside of the picture: at least as far as the picture's nearest place is)
    [MethodImpl(Inline)] static float Far(Level l, float x, float y) { if ((uint)(int)x < N && (uint)(int)y < N && x >= 0 && y >= 0) return l.Far[((int)y >> 2) * 128 + ((int)x >> 2)]; float cx = Math.Clamp(x, 0, N - 1), cy = Math.Clamp(y, 0, N - 1); return Math.Max(Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)), l.Far[((int)cy >> 2) * 128 + ((int)cx >> 2)]); }

    // what the eye meets below an open place of the floor; 0: only the land
    [MethodImpl(Fast)]
    uint Trace(float rx, float ry, int foot, uint haze, int first, float base_)   // foot: what is under the sight line on the first level when that is known, else -1; base_: that level's depth under the plane Link is on
    {
        if (Threads == 1) Count[foot == 2 ? 1 : 0]++; float ox = CamX, oy = CamY + Vp, len = MathF.Sqrt(rx * rx + ry * ry) + .01f, q0 = 1 + base_ / F; int n = Levels.Count;
        if (foot < 0) { if (first >= n) return 0; float fx = ox + rx * q0, fy = oy + ry * q0; uint top = Sample(Levels[first], fx, fy); if (top != 0) return base_ <= 0 ? top : LandView.Mix(top, haze, (int)(256 * (.04f * Math.Min(1, base_ / 20) + (1 - MathF.Exp(-base_ / 1100)) * .8f))); foot = Foot(Levels[first], fx, fy); }
        bool within = foot == 2;
        for (int j = first; j < n; j++)
        {
            // the slab under level j: its side, where the sight line runs into it
            var l = Levels[j]; float d = base_ + _down[j] - _down[first], tall = _tall[j], slab = MathF.Min(Slab, tall * .22f), q = 1 + (d + slab) / F; int deep = j - first;
            if (Foot(l, ox + rx * q, oy + ry * q) == 1)
            {
                float a = q0, b = q; for (int i = 0; i < 5; i++) { float m = (a + b) * .5f; if (Foot(l, ox + rx * m, oy + ry * m) == 1) b = m; else a = m; }
                bool south = Foot(l, ox + rx * a, oy + ry * b) == 1; float v = Math.Clamp(((b - 1) * F - d) / slab, 0, 1); uint side = Side(l.Stone, v, south); float seen = Math.Clamp(1.6f - F * b / (len * slab), 0, 1); if (seen < 1 && !within) side = LandView.Mix(LandView.Tint(l.Stone, 214, 214, 214), side, (int)(256 * seen)); return Deep(side, Math.Max(0, d + v * slab), within, haze, deep);
            }
            bool last = j == n - 1; var next = last ? l : Levels[j + 1]; var wall = l.Wall ?? next; float dn = last ? Depth : base_ + _down[j + 1] - _down[first], qe = 1 + dn / F;
            if (Foot(wall, ox + rx * q, oy + ry * q) == 0)
            {
                // outside: along the tower's outer wall, down to the next floor's level (or to the ground)
                float at = q; bool over = false; for (int i = 0; i < 60 && at < qe; i++)
                {
                    if (Threads == 1) Count[2]++; float gap = Far(wall, ox + rx * at, oy + ry * at); if (gap < 5.6f) { if (Foot(wall, ox + rx * at, oy + ry * at) != 0) return Outer(wall, l.Stone, d, tall, at - 4 / len, at, rx, ry, ox, oy, haze, deep); at += 1.5f / len; } else at += (gap - 4) / len;
                    if (len * at > 760) { over = true; break; }
                }
                if (last || over) return 0; within = false; if (wall == next && Foot(next, ox + rx * qe, oy + ry * qe) != 0) return Outer(next, l.Stone, d, tall, Math.Max(q, qe - 4 / len), qe, rx, ry, ox, oy, haze, deep);
            }
            else if (last) return Deep(LandView.Rgb(26, 24, 40), Math.Max(0, d), true, haze, deep + 1);
            uint c = Sample(next, ox + rx * qe, oy + ry * qe); if (c != 0 && qe > 1.7f && !within) c = LandView.Mix(c, next.Tone, (int)(256 * Math.Clamp((qe - 1.7f) / 1.1f, 0, .92f))); if (c != 0) return within ? Deep(c, dn, true, haze, deep + 1) : Veil(Deep(LandView.Tint(c, 204, 208, 220), dn, false, haze, deep + 1), rx, ry, dn);
            int pit = Foot(next, ox + rx * qe, oy + ry * qe); if (pit == 2 && qe > 2.3f && !within) return Veil(Deep(LandView.Tint(next.Tone, 190, 194, 210), dn, false, haze, deep + 1), rx, ry, dn);   // (a pit that far down would only blink)
            within |= pit == 2; q0 = qe;
        }
        return 0;
    }

    // the outer wall where the sight line enters it: a ledge per storey, courses of stone, windows; light from the southwest
    [MethodImpl(Fast)]
    uint Outer(Level l, uint stone, float zero, float tall, float a, float b, float rx, float ry, float ox, float oy, uint haze, int below)
    {
        if (Threads == 1) Count[3]++; for (int i = 0; i < 5; i++) { float m = (a + b) * .5f; if (Foot(l, ox + rx * m, oy + ry * m) != 0) b = m; else a = m; }
        int ix = (int)MathF.Floor(ox + rx * b), iy = (int)MathF.Floor(oy + ry * b), way = Facing(l, ix, iy); bool plain = way > 8; var (nx, ny) = s_ring[way - 1 & 7];
        // the wall as an exact plane, not as the steps of its pixels: its ledges and windows stay straight on a slanted wall too
        { float nr = rx * nx + ry * ny, s0 = (ix + .5f) * nx + (iy + .5f) * ny + ((way - 1 & 1) == 0 ? .5f : 0), c = Math.Abs(nr) > .01f ? (s0 - ox * nx - oy * ny) / nr : b; if (Math.Abs(c - b) * MathF.Sqrt(rx * rx + ry * ry) < 3) b = c; } float x = ox + rx * b, y = oy + ry * b;
        float z = (b - 1) * F, dz = F * b / Math.Max(4, Math.Abs(nx * rx + ny * ry)), u = x * ny - y * nx, light = .60f + .46f * Math.Max(0, -nx * .45f + ny * .89f), fine = Math.Clamp(1.5f - dz / (tall * .16f), 0, 1); bool lit = Night > .3f || Dusk > .5f || Dark > .5f; int r = 0, g = 0, bl = 0;
        for (int i = 0; i < 4; i++)
        {
            float v = z - zero + dz * (i - 1.5f) / 4, t = v / tall - MathF.Floor(v / tall), w = u - MathF.Floor(u / 36) * 36, s = t < .11f ? 1.46f : t < .19f ? .52f : t > .93f ? .74f : ((int)(t * tall / 11) & 1) == 0 ? 1.0f : .93f; uint c = stone;
            if (plain && t is > .34f and < .74f && w is > 11 and < 25) { if (t < .40f || w is < 13.5f or > 22.5f) s = 1.24f; else { c = lit ? LandView.Rgb(255, 192, 96) : LandView.Rgb(44, 46, 78); s = lit ? 1.25f / light : .9f; } }
            s *= light; if (fine < 1) { c = LandView.Mix(stone, c, (int)(fine * 256)); s = s * fine + light * (lit ? .98f : .92f) * (1 - fine); }
            r += (int)((c & 255) * s); g += (int)((c >> 8 & 255) * s); bl += (int)((c >> 16 & 255) * s);
        }
        return Veil(Deep(LandView.Rgb(Math.Min(255, r / 4), Math.Min(255, g / 4), Math.Min(255, bl / 4)), Math.Max(0, z), false, haze, below), rx, ry, z);
    }
    static readonly (float, float)[] s_ring = [(1, 0), (.7071f, .7071f), (0, 1), (-.7071f, .7071f), (-1, 0), (-.7071f, -.7071f), (0, -1), (.7071f, -.7071f)];
    // which of the eight ways the wall faces at a pixel of its outline (1-8; +8: straight there, no corner near), worked out once
    static int Facing(Level l, int ix, int iy)
    {
        if ((uint)ix >= N || (uint)iy >= N) return 3; int d = l.Dir[iy * N + ix]; if (d != 0) return d; float nx = 0, ny = 0; for (int k = 0; k < 32; k++) { float a = k * MathF.Tau / 32, cx = MathF.Cos(a), cy = MathF.Sin(a); if (Foot(l, ix + .5f + cx * 5.3f, iy + .5f + cy * 5.3f) == 0) { nx += cx; ny += cy; } }
        float t = MathF.Atan2(ny, nx) * 8 / MathF.Tau, r = MathF.Round(t); d = 1 + ((int)r & 7) + (Math.Abs(t - r) < .2f ? 8 : 0); l.Dir[iy * N + ix] = (byte)d; return d;
    }

    static uint Sample(Level l, float x, float y)   // smooth; 0 when see-through
    {
        x -= .5f; y -= .5f; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); if (x0 < 0 || y0 < 0 || x0 > N - 2 || y0 > N - 2) return 0; int fx = (int)((x - x0) * 256), fy = (int)((y - y0) * 256), i = y0 * N + x0; uint a = l.Px[i], b = l.Px[i + 1], c = l.Px[i + N], d = l.Px[i + N + 1];
        if (a >> 24 == 0 || b >> 24 == 0 || c >> 24 == 0 || d >> 24 == 0) { uint z = fy > 128 ? fx > 128 ? d : c : fx > 128 ? b : a; return z >> 24 == 0 ? 0 : z; }
        return LandView.Mix(LandView.Mix(a, b, fx), LandView.Mix(c, d, fx), fy);
    }

    static uint Side(uint stone, float v, bool south) { int s = (int)(256 * (v < .2f ? 1.05f : .62f - v * .22f) * (south ? 1 : .8f)); return LandView.Tint(stone, s, s, s); }

    // light and air between the eye and what it sees
    uint Deep(uint c, float d, bool within, uint haze, int below)
    {
        if (within) { float s = .36f + .64f * MathF.Pow(.58f, Math.Max(below, .5f)); return LandView.Mix(LandView.Tint(c, (int)(256 * s * .92f), (int)(256 * s * .95f), (int)(256 * s * 1.12f)), LandView.Mix(haze, 0xff201828, 170), (int)(256 * Math.Min(.5f, d / 800))); }
        c = LandView.Tint(c, (int)(256 * (1 - Dim * .46f)), (int)(256 * (1 - Dim * .38f) * (1 - Warm * .1f)), (int)(256 * (1 - Dim * .12f) * (1 - Warm * .2f)));
        return LandView.Mix(c, haze, (int)(256 * Math.Min(Haze + HazeMore * .8f, .04f + (1 - MathF.Exp(-d / 1100)) * .8f)));
    }
}
