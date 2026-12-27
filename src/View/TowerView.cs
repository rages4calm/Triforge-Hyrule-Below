using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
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

    public readonly long[] Cost = new long[3];   // for the tests: the tower, land and sky, both together
    static float[] Shade(Level l)   // a soft shade around the floor: how much of it is near, by tile
    {
        var a = new float[4096]; for (int i = 0; i < 4096; i++) a[i] = l.Foot[(i / 64 * 8 + 4) * N + i % 64 * 8 + 4] == 0 ? 0 : 1; var b = new float[4096];
        for (int p = 0; p < 2; p++) { Blur(a, b, 1); Blur(b, a, 64); }
        return a;
        static void Blur(float[] s, float[] d, int step) { for (int i = 0; i < 4096; i++) { float v = 0; int at = step == 1 ? i & 63 : i >> 6; for (int k = -3; k <= 3; k++) if (at + k is >= 0 and < 64) v += s[i + k * step]; d[i] = v / 7; } }
    }

    // ---- one frame
    public byte[] Room = [];   // of the last picture: where the floor itself is: 1 drawn here, 2 by the game (none on a ride: Moving)
    uint[] _px, _soft = []; int _w, _h, _from, _to, _bottom, _left, _top, _w2, _h2, _l0, _blend, _hz, _grey, _tr, _tg, _tb; float _ql; uint _haze, _white, _shade, _sea0, _sea1, _under; ushort[] _way; float[] _len; float _vp; int[] _low = new int[8]; readonly float[] _reach = new float[Turn]; readonly bool[] _looks = new bool[Turn];   // _looks: a direction in which the picture has a pixel
    static readonly (float C, float S)[] s_turn = Enumerable.Range(0, Turn).Select(a => (MathF.Cos((a + .5f) * MathF.Tau / Turn), MathF.Sin((a + .5f) * MathF.Tau / Turn))).ToArray(); const int Turn = 1024; float[] _down = [], _tall = [];

    public void Render(uint[] px, int W, int H, int left, int top)
    {
        if (Levels.Count == 0) return;   // (the one frame after a save state, before a floor is there)
        int stack = Levels.Count; if (_down.Length < stack) (_down, _tall) = (new float[stack + 8], new float[stack + 8]); for (int i = 0; i < stack; i++) (_down[i], _tall[i]) = Stack.Count == stack ? Stack[i] : (i * Step, Step);
        _px = px; bool fresh = _way == null || _w != W || _h != H || _left != left || _top != top || _vp != Vp; (_w, _h, _left, _top, _vp, _w2, _h2) = (W, H, left, top, Vp, W / 2 + 2, H / 2 + 2);
        if (fresh)
        {
            _way = new ushort[W * H]; _len = new float[W * H]; _soft = new uint[_w2 * _h2]; Array.Clear(_looks);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float rx = x + left + .5f - 128, ry = y + top + .5f - 112 - Vp; _way[y * W + x] = (ushort)((int)((MathF.Atan2(ry, rx) / MathF.Tau + 1) * Turn) % Turn); _looks[_way[y * W + x]] = true; _len[y * W + x] = MathF.Sqrt(rx * rx + ry * ry); }
        }
        if (Room.Length != W * H) Room = new byte[W * H]; else Array.Clear(Room);
        _ql = 1 + Depth / F; float lod = Math.Clamp(MathF.Log2(Math.Max(1, _ql)) + Soft, 0, 5.9f); _l0 = (int)lod; _blend = (int)((lod - _l0) * 256); _hz = (int)((Haze + HazeMore * Math.Clamp((_ql - 2) / 9, 0, 1)) * 256); _grey = (int)(Grey * 256); int dk = (int)(Dark * 200);
        _haze = LandView.Mix(LandView.Lerp3(LandView.Rgb(178, 204, 236), LandView.Rgb(248, 164, 108), Graded ? LandView.Rgb(60, 68, 106) : LandView.Rgb(46, 60, 116), Dusk, Night), LandView.Rgb(74, 54, 92), dk); _under = 0xff000000 | (_haze >> 2 & 0x3f3f3f);
        _white = LandView.Mix(LandView.Lerp3(LandView.Rgb(250, 252, 255), LandView.Rgb(255, 214, 166), Graded ? LandView.Rgb(226, 228, 220) : LandView.Rgb(124, 142, 198), Dusk, Night), LandView.Rgb(150, 126, 168), dk); _shade = LandView.Mix(LandView.Lerp3(LandView.Rgb(190, 206, 230), LandView.Rgb(206, 124, 128), LandView.Rgb(62, 76, 134), Dusk, Night), LandView.Rgb(70, 52, 92), dk);
        _sea0 = LandView.Mix(LandView.Rgb(150, 178, 214), _haze, 90); _sea1 = LandView.Rgb(248, 250, 255);
        _tr = (int)(256 * (1 - Dim * .56f) * (1 + Warm * .04f)); _tg = (int)(256 * (1 - Dim * .45f) * (1 - Warm * .20f)); _tb = (int)(256 * (1 - Dim * .10f) * (1 - Warm * .40f)); _land.Time = Time; Overcast(); for (int i = 0; i < Clouds.Length; i++) _low[i] = Low(Clouds[i].Much);
        _mist = MistColor(); Ways(); Picture();
        if (Things.Count > 0) Place(); if (Cumuli.Count > 0) Drifting(); if (Air.Rain > .01f || Air.Snow > .01f) Falling();
    }

    // how far the tower reaches from the vanishing point in every direction: beyond it a sight line meets only the land
    [MethodImpl(Fast)]
    void Reach(int from, int to)
    {
        float ox = CamX, oy = CamY + Vp; for (int a = from; a < to; a++)
        {
            if (!_looks[a]) continue; float best = 0; var (c, s) = s_turn[a];
            float r = 760; while (r > 0) { float gap = Far(_outline, ox + c * r, oy + s * r); if (gap < 5.6f) break; r -= gap - 4; } if (r > best) best = r;
            // and by what is left of it further down
            for (int k = 0; k < Groups && Start(k) < Levels.Count; k++) { r = 760; var clear = _clear[Start(k)]; while (r > 0) { float gap = Far(clear, ox + c * r, oy + s * r); if (gap < 5.6f) break; r -= gap - 4; } _reaches[k][a] = r + 8; }
            _reach[a] = Moving ? (best + 8) / (1 - Lift / F) : best + 8;
        }
    }

    // land, clouds and the floor's soft shade, at half size (all of it is soft): sample i at screen pixel left + 2i - 1; only where one sees it (spans: from, to)
    [MethodImpl(Fast)]
    void Below(int j, int a, Span<int> spans)
    {
        var mips = Dark > .5f ? _land.DarkMips : _land.LightMips; float k = _ql * 2, sy = _top + 2 * j - 1, ry = sy - 112 - Vp, wy = _land.TowerY + CamY + Vp - 256 + ry * _ql, x0 = _land.TowerX + CamX - 256 + (_left - 1 - 128) * _ql; x0 += a * k; var soft = _soft.AsSpan(j * _w2, _w2);
        for (int n = 0; n < spans.Length; n += 2)
        {
            int first = spans[n] - a; var part = soft[spans[n]..spans[n + 1]];
            if (Dark is > .004f and < .996f) Turning(part, x0, wy, k, first); else LandView.Row(part, mips, _l0, _blend, x0, wy, k, 256, first); if (Air.Autumn > .01f || Air.White > .01f) Seasons(part, x0, wy, k, first); _land.Edge(part, x0, wy, k, _sea0, _sea1, _haze, 0, first);
            Aired(part);
        }
        if (_shadow > 0) Shadows(soft, x0, wy, k, a, spans);
    }

    // the land turns: the other world rolls out from under the tower like a wave, a violet light at its edge (only while it happens)
    [MethodImpl(Fast)]
    void Turning(Span<uint> part, float x0, float wy, float k, int first)
    {
        Span<uint> other = stackalloc uint[part.Length]; LandView.Row(part, _land.LightMips, _l0, _blend, x0, wy, k, 256, first); LandView.Row(other, _land.DarkMips, _l0, _blend, x0, wy, k, 256, first);
        var m = LandView.CloudMap; const int c1 = LandView.Cloud - 1; int cy = ((int)(wy / 3) & c1) * LandView.Cloud; float dy = wy - _land.TowerY, reach = (50 + MathF.Pow(Dark, 1.3f) * 430) * _ql, wide = 7 * _ql;
        for (int x = 0; x < part.Length; x++)
        {
            float lx = x0 + (x + first) * k, dx = lx - _land.TowerX, d = MathF.Sqrt(dx * dx + dy * dy) + (m[cy + ((int)(lx / 3) & c1)] - 128) * .16f * _ql, t = (reach - d) / wide; if (t <= -1) continue;
            if (t > 0) part[x] = LandView.Mix(part[x], other[x], (int)(256 * Math.Min(1, t))); float rim = t < 0 ? 1 + t : Math.Max(0, 1 - t / 2.6f); if (rim > 0) part[x] = LandView.Add(part[x], 0xffff70c8, (int)(rim * rim * 200));
        }
    }

    void Lights(int from, int to)   // the lights of the land, in these rows
    {
        if (Night > .05f && Lamps.Length > 0) foreach (var (lx, ly, size, color) in Lamps)
            {
                float sx = (lx - _land.TowerX + 256 - CamX) / _ql + 128, sy = (ly - _land.TowerY + 256 - CamY - Vp) / _ql + 112 + Vp; float i = (sx - _left + 1) / 2, j = (sy - _top + 1) / 2, r = Math.Clamp(size / _ql * .22f, .62f, 5), wide = r * 3.4f; int i0 = (int)MathF.Floor(i - wide), i1 = (int)MathF.Ceiling(i + wide), j0 = (int)MathF.Floor(j - wide), j1 = (int)MathF.Ceiling(j + wide); float live = Night * (.86f + .14f * MathF.Sin(Time * 3.1f + lx * .37f + ly * .11f));
                for (int y = Math.Max(from, j0); y <= Math.Min(to - 1, j1); y++) for (int x = Math.Max(0, i0); x <= Math.Min(_w2 - 1, i1); x++) { float d = MathF.Sqrt((x - i) * (x - i) + (y - j) * (y - j)), core = Math.Clamp(1.25f - d / r, 0, 1), halo = Math.Max(0, 1 - d / wide); int t = (int)((core * 235 + halo * halo * 74) * live); if (t > 0) _soft[y * _w2 + x] = LandView.Add(_soft[y * _w2 + x], color, t); }
            }
    }

    [MethodImpl(Fast)]
    void Sky(int j, int a, Span<int> spans)   // clouds and the floor's shade over it
    {
        float sy = _top + 2 * j - 1, ry = sy - 112 - Vp; var line = _soft.AsSpan(j * _w2, _w2);
        for (int n = 0; n < Clouds.Length; n++)
        {
            var (at, size, _) = Clouds[n]; if (at <= 0) continue; float q = 1 + at / F, over = Over(at) * 256, v = (CamY + Vp + ry * q) / size, du = 2 * q / size, u = (CamX + (_left - 1 - 128) * q + Drift) / size + 4096 + a * du; int x = a, low = _low[n]; bool flash = Air.Flash > .01f;
            for (int s = 0; s < spans.Length; s += 2)
            {
                for (; x < spans[s]; x++) u += du;   // (added up as before: to the last bit the same place)
                if (flash) for (; x < spans[s + 1]; x++, u += du) { float p = Puff(u, v, at, low, out uint c); if (p > 0) line[x] = LandView.Mix(line[x], Lit(c, CamX + (_left + 2 * x - 1 - 128) * q, CamY + Vp + ry * q), (int)(p * over)); }
                else for (; x < spans[s + 1]; x++, u += du) { float p = Puff(u, v, at, low, out uint c); if (p > 0) line[x] = LandView.Mix(line[x], c, (int)(p * over)); }
            }
        }
        float hy = CamY + Vp - 14 + ry * 1.06f; if (hy is < -8 or > 520) return; var h0 = Levels[0].Halo; var h1 = Moving && Levels.Count > 1 ? Levels[1].Halo : h0;
        for (int s = 0; s < spans.Length; s += 2) for (int x = spans[s]; x < spans[s + 1]; x++) { float hx = CamX + (_left + 2 * x - 1 - 128) * 1.06f, h = Halo(h0, hx, hy); if (h1 != h0) h = h * Fade + Halo(h1, hx, hy) * (1 - Fade); if (h > 0) line[x] = LandView.Mix(line[x], _under, (int)(h * 140)); }
    }

    [MethodImpl(Inline)] static bool Shut(Level l, float x, int y0, int y1) => Closed(l, (int)x - 2, y0) && Closed(l, (int)x + 2, y0) && Closed(l, (int)x - 2, y1) && Closed(l, (int)x + 2, y1);
    [MethodImpl(Inline)] static bool Closed(Level l, int x, int y) => (uint)x < N && (uint)y < N && l.Full[(y >> 3) * 64 + (x >> 3)] != 0;

    // the floor and the tower under it; 0 where one sees past them
    [MethodImpl(Fast)]
    void Rows(int from, int to)
    {
        var l0 = Levels[0]; var px = _px; int W = _to; bool simple = Simple; for (int row = from; row < to; row++)
        {
            float ry = row + _top + .5f - 112 - Vp; int fy = (int)MathF.Floor(CamY + Vp + ry), at = row * _w, dy = (row & 1) == 0 ? 3 : 1, s0 = (row + 1 >> 1) * _w2; float cx = CamX + _left + .5f - 128; int run = 0, start = 0;
            for (int x = _from; x < W; x++)
            {
                int fx = (int)MathF.Floor(cx + x); if (Closed(l0, fx, fy)) { run = 99; int more = Math.Min(8 - (fx & 7), W - x); l0.Px.AsSpan(fy * N + fx, more).CopyTo(px.AsSpan(at + x)); Room.AsSpan(at + x, more).Fill((byte)(l0.Own[(fy >> 3) * 64 + (fx >> 3)] != 0 ? 1 : 2)); x += more - 1; continue; }
                int foot = Foot(l0, fx, fy); if (foot == 1) { run = 99; px[at + x] = l0.Px[fy * N + fx]; Room[at + x] = (byte)(l0.Own[(fy >> 3) * 64 + (fx >> 3)] != 0 ? 1 : 2); continue; }
                uint c = 0; if ((!simple || !Between4(_net, s0 + (x + 1 >> 1), _w2, (x & 1) == 0 ? 3 : 1, dy, foot, out c)) && (foot == 2 || _len[at + x] <= _reach[_way[at + x]])) c = Through(x + _left + .5f - 128, ry, foot, _way[at + x], 0, _on);
                if (c != 0) { if (run == 0) start = x; run = foot == 2 ? 99 : run + 1; px[at + x] = c; continue; }
                if (run is 1 or 2 && start + run == x) for (int k = start; k < x; k++) px[at + k] = 0;   // (a wall seen edge-on is a line without width: not drawn)
                run = 0; px[at + x] = 0;
            }
            Wanted(row);
        }
    }

    // the land and the sky into every place that was left open
    [MethodImpl(Fast)]
    void Beyond(int from, int to)
    {
        if (Moving) { Mixed(from, to); return; } var soft = _soft; int w2 = _w2, near = Sharp; Span<uint> ground = stackalloc uint[near > 0 ? _w : 0]; for (int row = from; row < to; row++)
        {
            if (near > 0) Ground(ground[_from.._to], row + _top + .5f - 112 - Vp, _from); int j = row + 1 >> 1, dy = (row & 1) == 0 ? 3 : 1, s0 = j * w2; var line = _px.AsSpan(row * _w, _to);
            for (int x = _from; x < line.Length;)
            {
                int open = line[x..].IndexOf(0u); if (open < 0) break; x += open;
                for (; x < line.Length && line[x] == 0; x++) line[x] = near == 256 ? ground[x] | 0xff000000 : Far2(ground, x, near, Behind(soft, s0 + (x + 1 >> 1), w2, (x & 1) == 0 ? 3 : 1, dy));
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
    void Ground(Span<uint> part, float ry, int first)
    {
        float k = _ql, wy = _land.TowerY + CamY + Vp - 256 + ry * k, x0 = _land.TowerX + CamX - 256 + (_left + .5f - 128) * k; var mips = Dark > .5f ? _land.DarkMips : _land.LightMips;
        LandView.Row(part, mips, 0, 0, x0, wy, k, 256, first); if (Air.Autumn > .01f || Air.White > .01f) Seasons(part, x0, wy, k, first); _land.Edge(part, x0, wy, k, _sea0, _sea1, _haze, 0, first);
        Aired(part); if (_shadow > 0) Shadows(part, x0, wy, k, 0, [0, part.Length], first); if (Night > .05f) NearLights(part, ry, first);
    }

    // the light of the hour and the air before it
    [MethodImpl(Fast)]
    void Aired(Span<uint> part)
    {
        int x = 0; if (Vector128.IsHardwareAccelerated && _tr >= 0 && _tg >= 0 && _tb >= 0)   // (four at once: the same sums as below)
        {
            var low = Vector128.Create(255); var top = Vector128.Create(0xff000000u).AsInt32(); int fr = 256 - _grey, h = 256 - _hz, hr = (int)(_haze & 255) * _hz, hg = (int)(_haze >> 8 & 255) * _hz, hb = (int)(_haze >> 16 & 255) * _hz; ref uint start = ref MemoryMarshal.GetReference(part);
            for (; x <= part.Length - 4; x += 4)
            {
                var c = Vector128.LoadUnsafe(ref start, (nuint)x).AsInt32(); var r = c & low; var g = Vector128.ShiftRightLogical(c, 8) & low; var b = Vector128.ShiftRightLogical(c, 16) & low; var grey = Vector128.ShiftRightLogical(r * 77 + g * 150 + b * 29, 8) * _grey;
                r = Vector128.Min(low, Vector128.ShiftRightLogical(Vector128.ShiftRightLogical(r * fr + grey, 8) * _tr, 8)); g = Vector128.Min(low, Vector128.ShiftRightLogical(Vector128.ShiftRightLogical(g * fr + grey, 8) * _tg, 8)); b = Vector128.Min(low, Vector128.ShiftRightLogical(Vector128.ShiftRightLogical(b * fr + grey, 8) * _tb, 8));
                r = Vector128.ShiftRightLogical(r * h + Vector128.Create(hr), 8); g = Vector128.ShiftRightLogical(g * h + Vector128.Create(hg), 8); b = Vector128.ShiftRightLogical(b * h + Vector128.Create(hb), 8);
                (top | r | Vector128.ShiftLeft(g, 8) | Vector128.ShiftLeft(b, 16)).AsUInt32().StoreUnsafe(ref start, (nuint)x);
            }
        }
        for (; x < part.Length; x++) { uint c = part[x]; int g = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8); part[x] = LandView.Mix(LandView.Tint(LandView.Mix(c, LandView.Rgb(g, g, g), _grey), _tr, _tg, _tb), _haze, _hz); }
    }

    // between two floors: what is seen without the upper one, and with it (0: past all of them)
    [MethodImpl(Fast)]
    void Both(int from, int to)
    {
        int W = _w, w2 = _w2, mix = (int)(Fade * 256); for (int row = from; row < to; row++)
        {
            float ry = row + _top + .5f - 112 - Vp; int dy = (row & 1) == 0 ? 3 : 1, at = row * W, s0 = (row + 1 >> 1) * w2, run = 0; var low = _px.AsSpan(at, _to); var high = _upper.AsSpan(at, _to); var want = _want.AsSpan(s0, 2 * w2);
            for (int x = _from; x < _to; x++)
            {
                float rx = x + _left + .5f - 128; uint a = 0, b = 0; if (_len[at + x] <= _reach[_way[at + x]])
                {
                    if (Simple) { int i = s0 + (x + 1 >> 1), dx = (x & 1) == 0 ? 3 : 1; if (mix < 256) a = Loose(_net1, rx, ry, at + x, 1, _under1, i, dx, dy); if (mix > 0) b = Loose(_net, rx, ry, at + x, 0, _on, i, dx, dy); }
                    else { if (mix < 256) a = Through(rx, ry, -1, _way[at + x], 1, _under1); if (mix > 0) b = Through(rx, ry, -1, _way[at + x], 0, _on); }
                }
                low[x] = a; high[x] = b;
                // (a wall seen edge-on is a line without width: not drawn)
                if (a != 0 || b != 0) run++; else { if (run is 1 or 2 && run < x - _from) for (int k = x - run; k < x; k++) { low[k] = high[k] = 0; Want(want, k, w2); } run = 0; }
                if (mix < 256 && a == 0 || mix > 0 && b == 0) Want(want, x, w2);
            }
        }
        static void Want(Span<byte> want, int x, int w2) { int i = x + 1 >> 1; want[i] = want[i + 1] = want[i + w2] = want[i + w2 + 1] = 1; }
    }

    // and the two mixed, with the land behind them
    [MethodImpl(Fast)]
    void Mixed(int from, int to)
    {
        var px = _px; var soft = _soft; int W = _w, w2 = _w2, mix = (int)(Fade * 256), near = Sharp; Span<uint> ground = stackalloc uint[near > 0 ? W : 0]; for (int row = from; row < to; row++)
        {
            if (near > 0) Ground(ground[_from.._to], row + _top + .5f - 112 - Vp, _from); int dy = (row & 1) == 0 ? 3 : 1, at = row * W, s0 = (row + 1 >> 1) * w2;
            for (int x = _from; x < _to; x++)
            {
                uint a = px[at + x], b = _upper[at + x], c = 0; if (mix < 256 && a == 0 || mix > 0 && b == 0) c = near == 256 ? ground[x] | 0xff000000 : Far2(ground, x, near, Behind(soft, s0 + (x + 1 >> 1), w2, (x & 1) == 0 ? 3 : 1, dy));
                if (a == 0) a = c; if (b == 0) b = c; px[at + x] = mix == 0 ? a : mix == 256 ? b : LandView.Mix(a, b, mix) | 0xff000000;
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
        foreach (ref readonly var n in _veils.AsSpan(0, _veiled)) { if (n.At >= z) continue; float a = Puff((CamX + rx * n.Q + Drift) / n.Size + 4096, (CamY + Vp + ry * n.Q) / n.Size, n.At, n.Low, out uint k); if (a > 0) c = LandView.Mix(c, k, (int)(a * n.Over * 256)); }
        return c;
    }

    // ---- the tower
    [MethodImpl(Inline)] static int Foot(Level l, float x, float y) => x >= 0 && y >= 0 && x < N && y < N ? l.Foot[(int)y * N + (int)x] : 0;
    // (outside of the picture: at least as far as the picture's nearest place is)
    [MethodImpl(Inline)] static float Far(float[] far, float x, float y) { if ((uint)(int)x < N && (uint)(int)y < N && x >= 0 && y >= 0) return far[((int)y >> 2) * 128 + ((int)x >> 2)]; float cx = Math.Clamp(x, 0, N - 1), cy = Math.Clamp(y, 0, N - 1); return Math.Max(Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)), far[((int)cy >> 2) * 128 + ((int)cx >> 2)]); }

    // what the eye meets below an open place of the floor; 0: only the land
    [MethodImpl(Fast)]
    uint Trace(float rx, float ry, int foot, int way, uint haze, int first, Path path)   // way: its direction (_way); foot: what is under the sight line on the first level when that is known, else -1; path: how deep the levels lie, from the first one on
    {
        float ox = CamX, oy = CamY + Vp, len = MathF.Sqrt(rx * rx + ry * ry) + .01f, base_ = path.Base, q0 = 1 + base_ / F; int n = Levels.Count;
        if (foot < 0) { if (first >= n) return 0; float fx = ox + rx * q0, fy = oy + ry * q0; uint top = Sample(Levels[first], fx, fy); if (top != 0) return base_ <= 0 ? top : LandView.Mix(top, haze, path.Much); foot = Foot(Levels[first], fx, fy); }
        bool within = foot == 2; var stages = path.Stages.AsSpan(0, n);
        for (int j = first; j < stages.Length; j++)
        {
            // the slab under level j: its side, where the sight line runs into it
            ref readonly var on = ref stages[j]; float q = on.Under, qe = on.Next; float qx = ox + rx * q, qy = oy + ry * q;
            if (Foot(on.Level, qx, qy) == 1)
            {
                var l = on.Level; float a = q0, b = q, d = on.Down, slab = on.Slab; for (int i = 0; i < 5; i++) { float m = (a + b) * .5f; if (Foot(l, ox + rx * m, oy + ry * m) == 1) b = m; else a = m; }
                bool south = Foot(l, ox + rx * a, oy + ry * b) == 1; float v = Math.Clamp(((b - 1) * F - d) / slab, 0, 1); uint side = Side(l.Stone, v, south); float seen = Math.Clamp(1.6f - F * b / (len * slab), 0, 1); if (seen < 1 && !within) side = LandView.Mix(LandView.Tint(l.Stone, 214, 214, 214), side, (int)(256 * seen)); return Deep(side, Math.Max(0, d + v * slab), within, haze, j - first);
            }
            bool last = j == stages.Length - 1; var next = on.Below; var wall = on.Wall;
            if (Foot(wall, qx, qy) == 0)
            {
                // outside: along the tower's outer wall, down to the next floor's level (or to the ground)
                if (len * q > on.Reach[way]) return 0;   // (past everything there still is in this direction)
                float at = q; bool over = false; float free = Far(_clear[j], qx, qy) * .9f - 8;
                if (free > 0 && len * (qe - q) <= free) { do { if (++j == stages.Length) return 0; } while (len * (stages[j].Next - q) <= free); q0 = stages[--j].Next; within = false; continue; }   // (nothing of the tower is near for so long: on to the storey where something may be)
                for (int i = 0; i < 60 && at < qe; i++)
                {
                    float gap = Far(wall.Far, ox + rx * at, oy + ry * at); if (gap < 5.6f) { if (Foot(wall, ox + rx * at, oy + ry * at) != 0) return Outer(wall, on.Level.Stone, on.Down, on.Tall, at - 4 / len, at, rx, ry, ox, oy); at += 1.5f / len; } else at += (gap - 4) / len;
                    if (len * at > 760) { over = true; break; }
                }
                if (last || over) return 0; within = false; if (wall == next && Foot(next, ox + rx * qe, oy + ry * qe) != 0) return Outer(next, on.Level.Stone, on.Down, on.Tall, Math.Max(q, qe - 4 / len), qe, rx, ry, ox, oy);
            }
            else if (last) return Deep(LandView.Rgb(26, 24, 40), Math.Max(0, on.Down), true, haze, j - first + 1);
            float ex = ox + rx * qe, ey = oy + ry * qe; uint c = Sample(next, ex, ey);
            if (c != 0)
            {
                if (within) return on.In.Of(c); if (qe > 1.7f) c = LandView.Mix(c, next.Tone, on.Plain); return Veil(on.Out.Of(LandView.Tint(c, 204, 208, 220)), rx, ry, on.NextDown);
            }
            int pit = Foot(next, ex, ey); if (pit == 2 && qe > 2.3f && !within) return Veil(on.Out.Of(LandView.Tint(next.Tone, 190, 194, 210)), rx, ry, on.NextDown);   // (a pit that far down would only blink)
            within |= pit == 2; q0 = qe;
        }
        return 0;
    }

    // the outer wall where the sight line enters it: a ledge per storey, courses of stone, windows; light from the southwest
    [MethodImpl(Fast)]
    uint Outer(Level l, uint stone, float zero, float tall, float a, float b, float rx, float ry, float ox, float oy)
    {
        for (int i = 0; i < 5; i++) { float m = (a + b) * .5f; if (Foot(l, ox + rx * m, oy + ry * m) != 0) b = m; else a = m; }
        int ix = (int)MathF.Floor(ox + rx * b), iy = (int)MathF.Floor(oy + ry * b), way = Facing(l, ix, iy); bool plain = way > 8; var (nx, ny) = s_ring[way - 1 & 7];
        // the wall as an exact plane, not as the steps of its pixels: its ledges and windows stay straight on a slanted wall too
        { float nr = rx * nx + ry * ny, s0 = (ix + .5f) * nx + (iy + .5f) * ny + ((way - 1 & 1) == 0 ? .5f : 0), c = Math.Abs(nr) > .01f ? (s0 - ox * nx - oy * ny) / nr : b; if (Math.Abs(c - b) * MathF.Sqrt(rx * rx + ry * ry) < 3) b = c; } float x = ox + rx * b, y = oy + ry * b;
        float z = (b - 1) * F, dz = F * b / Math.Max(4, Math.Abs(nx * rx + ny * ry)), u = x * ny - y * nx, light = .60f + .46f * Math.Max(0, -nx * .45f + ny * .89f), fine = Math.Clamp(1.5f - dz / (tall * .16f), 0, 1); bool lit = Night > .3f || Dusk > .5f || Dark > .5f;
        // four places one over the other, at once
        var v = Vector128.Create(z - zero) + Vector128.Create(dz) * Vector128.Create(-1.5f, -.5f, .5f, 1.5f) / Vector128.Create(4f); var t = v / Vector128.Create(tall); t -= Vector128.Floor(t); float w = u - MathF.Floor(u / 36) * 36;
        var course = Vector128.Equals(Vector128.ConvertToInt32(t * tall / Vector128.Create(11f)) & Vector128.Create(1), Vector128<int>.Zero).AsSingle();
        var s = Vector128.ConditionalSelect(course, Vector128.Create(1.0f), Vector128.Create(.93f)); s = Vector128.ConditionalSelect(Vector128.GreaterThan(t, Vector128.Create(.93f)), Vector128.Create(.74f), s); s = Vector128.ConditionalSelect(Vector128.LessThan(t, Vector128.Create(.19f)), Vector128.Create(.52f), s); s = Vector128.ConditionalSelect(Vector128.LessThan(t, Vector128.Create(.11f)), Vector128.Create(1.46f), s);
        var red = Vector128.Create((float)(stone & 255)); var green = Vector128.Create((float)(stone >> 8 & 255)); var blue = Vector128.Create((float)(stone >> 16 & 255));
        if (plain && w is > 11 and < 25)
        {
            var window = Vector128.GreaterThan(t, Vector128.Create(.34f)) & Vector128.LessThan(t, Vector128.Create(.74f)); s = Vector128.ConditionalSelect(window, Vector128.Create(1.24f), s);
            if (w is >= 13.5f and <= 22.5f)
            {
                var glass = window & Vector128.GreaterThanOrEqual(t, Vector128.Create(.40f)); uint c = lit ? LandView.Rgb(255, 192, 96) : LandView.Rgb(44, 46, 78); if (fine < 1) c = LandView.Mix(stone, c, (int)(fine * 256)); s = Vector128.ConditionalSelect(glass, Vector128.Create(lit ? 1.25f / light : .9f), s);
                red = Vector128.ConditionalSelect(glass, Vector128.Create((float)(c & 255)), red); green = Vector128.ConditionalSelect(glass, Vector128.Create((float)(c >> 8 & 255)), green); blue = Vector128.ConditionalSelect(glass, Vector128.Create((float)(c >> 16 & 255)), blue);
            }
        }
        s *= light; if (fine < 1) s = s * fine + Vector128.Create(light * (lit ? .98f : .92f) * (1 - fine));
        int r = Vector128.Sum(Vector128.ConvertToInt32(red * s)), g = Vector128.Sum(Vector128.ConvertToInt32(green * s)), bl = Vector128.Sum(Vector128.ConvertToInt32(blue * s));
        return Veil(_open.At(Math.Max(0, z)).Of(LandView.Rgb(Math.Min(255, r / 4), Math.Min(255, g / 4), Math.Min(255, bl / 4))), rx, ry, z);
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
    uint Deep(uint c, float d, bool within, uint haze, int below) => new Light(this, d, within, haze, below).Of(c);

    readonly struct Light
    {
        readonly int _r, _g, _b, _much; readonly uint _air; readonly float _most;
        public Light(TowerView v, float d, bool within, uint haze, int below)
        {
            if (within) { float s = .36f + .64f * MathF.Pow(.58f, Math.Max(below, .5f)); (_r, _g, _b, _air, _much) = ((int)(256 * s * .92f), (int)(256 * s * .95f), (int)(256 * s * 1.12f), LandView.Mix(haze, 0xff201828, 170), (int)(256 * Math.Min(.5f, d / 800))); return; } _most = v.Haze + v.HazeMore * .8f;
            (_r, _g, _b, _air, _much) = ((int)(256 * (1 - v.Dim * .46f)), (int)(256 * (1 - v.Dim * .38f) * (1 - v.Warm * .1f)), (int)(256 * (1 - v.Dim * .12f) * (1 - v.Warm * .2f)), haze, (int)(256 * Math.Min(_most, .04f + (1 - MathF.Exp(-d / 1100)) * .8f)));
        }
        Light(in Light o, float d) { this = o; _much = (int)(256 * Math.Min(_most, .04f + (1 - MathF.Exp(-d / 1100)) * .8f)); }
        public Light At(float d) => new(this, d);   // the same (outside), at another depth
        [MethodImpl(Inline)] public uint Of(uint c) => LandView.Mix(LandView.Tint(c, _r, _g, _b), _air, _much);
    }
}
