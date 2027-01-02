using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace HyruleBelow;

// The land seen from the tower: the whole world picture in true perspective, drawn by the processor into one picture.
// No game types in here, so the same code runs in the game and in a bench outside it.
internal sealed class LandView
{
    public const int Cloud = 1024, Side = 4096;
    readonly uint[][] _light, _dark;
    static byte[] s_cloud;
    internal static byte[] CloudMap => s_cloud; internal uint[][] LightMips => _light; internal uint[][] DarkMips => _dark;
    public int Threads = 4;

    // the camera and the scene (one frame's settings)
    public float Pitch = 72, Focal = 300, TowerX = 2048, TowerY = 1750;
    public float Height = 40, LookX, LookY, Time;         // height above the ground in pixels; what the camera looks at from the tower's middle; seconds
    public float Dark;                                     // 0 the Light World .. 1 the Dark World
    public float Night, Dusk;                              // 0..1
    public float Fog;                                      // 0..1: inside the clouds
    public float Bright = 1;                               // the game's own fade
    public (int X, int Y, int Size, uint Color)[] Lamps = [];
    public float TowerHalf = 150, ShadowDir = 0.9f, ShadowLen = 1.2f;   // the tower's body and its shadow
    public bool Tower = true;

    public LandView(uint[] light, uint[] dark)
    {
        s_cloud ??= Clouds();
        Holes(light, Rgb(150, 178, 214), Rgb(248, 250, 255)); if (dark != null) Holes(dark, Rgb(96, 72, 44), Rgb(120, 92, 56));
        _light = Mips(light); _dark = dark == null ? _light : Mips(dark);
    }

    // the sky between the mountain's floating islands is black in the game's own pictures: clouds there
    static void Holes(uint[] a, uint low, uint high) => Parallel.For(0, Side, y =>
    {
        for (int x = 0; x < Side; x++) if (a[y * Side + x] == 0xff000000) a[y * Side + x] = Mix(low, high, s_cloud[(y & Cloud - 1) * Cloud + (x & Cloud - 1)]);
    });

    static uint[][] Mips(uint[] a)
    {
        var all = new List<uint[]> { a };
        for (int n = Side; n > 64; n /= 2)
        {
            var s = all[^1]; int m = n / 2; var d = new uint[m * m]; int nn = n;
            Parallel.For(0, m, y =>
            {
                for (int x = 0; x < m; x++)
                {
                    uint p = s[2 * y * nn + 2 * x], q = s[2 * y * nn + 2 * x + 1], r = s[(2 * y + 1) * nn + 2 * x], u = s[(2 * y + 1) * nn + 2 * x + 1];
                    uint rb = ((p & 0xff00ff) + (q & 0xff00ff) + (r & 0xff00ff) + (u & 0xff00ff) + 0x020002) >> 2 & 0xff00ff;
                    uint g = ((p & 0xff00) + (q & 0xff00) + (r & 0xff00) + (u & 0xff00) + 0x0200) >> 2 & 0xff00;
                    d[y * m + x] = 0xff000000 | rb | g;
                }
            });
            all.Add(d);
        }
        return all.ToArray();
    }

    /// The land looks different there from now on (px: w x h pixels in its full size, all multiples of 64): in every picture but the
    /// full-sized one, which the gardens are cut from and only the lowest floors see.
    public void Change(bool dark, int left, int top, int w, int h, uint[] px)
    {
        var mips = dark ? _dark : _light; var s = px; int sw = w, side = Side;
        for (int k = 1; k < mips.Length; k++)
        {
            int x0 = left >> k, y0 = top >> k, dw = Math.Max(1, w >> k), dh = Math.Max(1, h >> k); var d = new uint[dw * dh]; side /= 2; bool whole = (w >> k - 1) % 2 == 0 && (h >> k - 1) % 2 == 0;
            for (int y = 0; y < dh; y++)
                for (int x = 0; x < dw; x++)
                {
                    uint p, q, r, u; if (whole) { int i = 2 * y * sw + 2 * x; (p, q, r, u) = (s[i], s[i + 1], s[i + sw], s[i + sw + 1]); }
                    else { var a = mips[k - 1]; int i = (2 * (y0 + y)) * side * 2 + 2 * (x0 + x); (p, q, r, u) = (a[i], a[i + 1], a[i + side * 2], a[i + side * 2 + 1]); }
                    uint rb = ((p & 0xff00ff) + (q & 0xff00ff) + (r & 0xff00ff) + (u & 0xff00ff) + 0x020002) >> 2 & 0xff00ff, g = ((p & 0xff00) + (q & 0xff00) + (r & 0xff00) + (u & 0xff00) + 0x0200) >> 2 & 0xff00;
                    d[y * dw + x] = mips[k][(y0 + y) * side + x0 + x] = 0xff000000 | rb | g;
                }
            s = d; sw = dw;
        }
    }

    static byte[] Clouds()
    {
        var f = new float[Cloud * Cloud]; int seed = 3;
        foreach (var (cells, w) in new[] { (4, .5f), (8, .27f), (16, .14f), (32, .07f), (64, .04f) })
        {
            var r = new Random(seed++); var g = new float[cells * cells]; for (int i = 0; i < g.Length; i++) g[i] = r.NextSingle();
            for (int y = 0; y < Cloud; y++)
            {
                float v = (float)y * cells / Cloud; int y0 = (int)v; float fy = v - y0; fy = fy * fy * (3 - 2 * fy); int y1 = (y0 + 1) % cells;
                for (int x = 0; x < Cloud; x++)
                {
                    float u = (float)x * cells / Cloud; int x0 = (int)u; float fx = u - x0; fx = fx * fx * (3 - 2 * fx); int x1 = (x0 + 1) % cells;
                    f[y * Cloud + x] += w * ((g[y0 * cells + x0] * (1 - fx) + g[y0 * cells + x1] * fx) * (1 - fy) + (g[y1 * cells + x0] * (1 - fx) + g[y1 * cells + x1] * fx) * fy);
                }
            }
        }
        var b = new byte[f.Length]; for (int i = 0; i < b.Length; i++) b[i] = (byte)Math.Clamp(f[i] * 255 / 1.02f, 0, 255);
        return b;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Mix(uint a, uint b, int t)   // t 0..256
    {
        uint rb = ((a & 0xff00ff) * (uint)(256 - t) + (b & 0xff00ff) * (uint)t) >> 8 & 0xff00ff, g = ((a & 0xff00) * (uint)(256 - t) + (b & 0xff00) * (uint)t) >> 8 & 0xff00;
        return 0xff000000 | rb | g;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Tint(uint a, int r, int g, int b) => 0xff000000u | (uint)Math.Min(255, (int)(a >> 16 & 255) * b >> 8) << 16 | (uint)Math.Min(255, (int)(a >> 8 & 255) * g >> 8) << 8 | (uint)Math.Min(255, (int)(a & 255) * r >> 8);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Add(uint a, uint c, int t) => 0xff000000u | (uint)Math.Min(255, (int)(a >> 16 & 255) + ((int)(c >> 16 & 255) * t >> 8)) << 16 | (uint)Math.Min(255, (int)(a >> 8 & 255) + ((int)(c >> 8 & 255) * t >> 8)) << 8 | (uint)Math.Min(255, (int)(a & 255) + ((int)(c & 255) * t >> 8));
    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Rgb(int r, int g, int b) => 0xff000000u | (uint)b << 16 | (uint)g << 8 | (uint)r;
    internal static uint Lerp3(uint day, uint dusk, uint night, float du, float ni) => Mix(Mix(day, dusk, (int)(du * 256)), night, (int)(ni * 256));

    // draws W x H; (left, top): the picture's first pixel, from the SNES screen's top left (256 x 224)
    public void Render(uint[] px, int W, int H, int left, int top, int strip = 32, Action<int> done = null)
    {
        double ph = Pitch * Math.PI / 180; float c = (float)Math.Cos(ph), s = (float)Math.Sin(ph), f = Focal, h = Height, up = h + f * s;
        int dk = (int)(Dark * 256); int lit = (int)(Math.Clamp(Bright, 0, 1) * 256), fog = (int)(Math.Clamp(Fog, 0, 1) * 256);
        uint haze = Mix(Lerp3(Rgb(176, 204, 232), Rgb(236, 170, 132), Rgb(26, 34, 74), Dusk, Night), Lerp3(Rgb(120, 96, 128), Rgb(150, 84, 96), Rgb(26, 14, 44), Dusk, Night), dk);
        uint sea0 = Mix(Lerp3(Rgb(150, 178, 214), Rgb(190, 116, 128), Rgb(18, 24, 58), Dusk, Night), Lerp3(Rgb(70, 50, 84), Rgb(84, 40, 66), Rgb(16, 8, 30), Dusk, Night), dk);
        uint sea1 = Mix(Lerp3(Rgb(248, 250, 255), Rgb(255, 214, 170), Rgb(74, 92, 150), Dusk, Night), Lerp3(Rgb(176, 150, 176), Rgb(206, 140, 130), Rgb(64, 48, 96), Dusk, Night), dk);
        uint white = Mix(Lerp3(Rgb(250, 252, 255), Rgb(255, 220, 184), Rgb(86, 104, 160), Dusk, Night), Lerp3(Rgb(196, 176, 200), Rgb(214, 150, 140), Rgb(70, 54, 104), Dusk, Night), dk);
        uint shade = Mix(Lerp3(Rgb(186, 200, 222), Rgb(206, 140, 140), Rgb(36, 46, 92), Dusk, Night), Lerp3(Rgb(110, 90, 120), Rgb(120, 66, 84), Rgb(30, 20, 52), Dusk, Night), dk);
        uint sky0 = Mix(Lerp3(Rgb(70, 120, 200), Rgb(84, 62, 128), Rgb(8, 10, 34), Dusk, Night), Rgb(40, 24, 60), dk), sky1 = Mix(Lerp3(Rgb(200, 220, 242), Rgb(255, 186, 130), Rgb(38, 48, 100), Dusk, Night), Rgb(150, 110, 140), dk);
        int tr = (int)(256 * (1 - Night * .66f) * (1 + Dusk * .06f)), tg = (int)(256 * (1 - Night * .58f) * (1 - Dusk * .12f)), tb = (int)(256 * (1 - Night * .26f) * (1 - Dusk * .24f));
        bool tint = tr != 256 || tg != 256 || tb != 256; float seen = h + f * s * .35f, shx = MathF.Cos(ShadowDir), shy = MathF.Sin(ShadowDir), shl = h * ShadowLen + TowerHalf;
        var lamps = Night > .02f && Lamps.Length > 0 ? Lamps : null;
        Parallel.For(0, (H + strip - 1) / strip, new ParallelOptions { MaxDegreeOfParallelism = Threads }, part =>
        {
            Span<float> glowR = stackalloc float[0];
            for (int row = part * strip; row < Math.Min(H, (part + 1) * strip); row++)
            {
                float sy = row + top + .5f - 112, den = sy * c + f * s; var line = px.AsSpan(row * W, W);
                if (den < 1) { float q = Math.Clamp((-f * s / Math.Max(c, .001f) - sy) / 90, 0, 1); line.Fill(Mix(Mix(Mix(sky1, sky0, (int)(q * 256)), white, fog), 0xff000000, 256 - lit)); continue; }
                float k = up / den, wy = TowerY + LookY + f * c + k * (sy * s - f * c), x0 = TowerX + LookX + k * (left + .5f - 128);
                float lod = Math.Clamp(MathF.Log2(Math.Max(1, k * Math.Max(1, f / den * .5f + .5f))), 0, _light.Length - 1.01f); int l0 = (int)lod, blend = (int)((lod - l0) * 256);
                int hz = (int)(Math.Clamp(1 - MathF.Exp(-Math.Max(k * f - f, 0) / 17000), 0, .93f) * 256);
                if (fog < 250)
                {
                    if (dk < 256) Row(line, _light, l0, blend, x0, wy, k, 256);
                    if (dk > 0) Row(line, _dark, l0, blend, x0, wy, k, dk);
                    if (tint) for (int x = 0; x < W; x++) line[x] = Tint(line[x], tr, tg, tb);
                    if (Tower && Night < .9f) Shadow(line, x0 - TowerX, wy - TowerY, k, shx, shy, shl, (int)(96 * (1 - Night)));
                    if (lamps != null) Lamp(line, lamps, x0, wy, k, (int)(Night * 256));
                    Edge(line, x0, wy, k, sea0, sea1, haze, hz);
                    Layer(line, 900, 2.0f, .56f, .75f, 11, sy, den, up, c, s, f, left, seen, white, shade, hz);
                    Layer(line, 2100, 3.2f, .57f, .8f, 407, sy, den, up, c, s, f, left, seen, white, shade, hz);
                }
                else line.Fill(white);
                if (fog > 0)
                {
                    int v = ((int)(sy * 1.6f + Time * 9) & Cloud - 1) * Cloud;
                    for (int x = 0; x < W; x++) line[x] = Mix(line[x], Mix(shade, white, 96 + (s_cloud[v + ((int)((x + left) * 1.6f + Time * 22) & Cloud - 1)] * 160 >> 8)), fog);
                }
                if (lit < 256) for (int x = 0; x < W; x++) line[x] = Mix(0xff000000, line[x], lit);
            }
            done?.Invoke(part);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal static void Row(Span<uint> line, uint[][] m, int l0, int blend, float x0, float wy, float k, int over, int first = 0)   // first: the line's first pixel, counted from x0
    {
        for (int pass = 0; pass < (blend > 0 ? 2 : 1); pass++)
        {
            int l = l0 + pass, n = Side >> l; var t = m[l]; float inv = 1f / (1 << l), v = wy * inv - .5f; int y0 = (int)MathF.Floor(v), fy = (int)((v - y0) * 256), a = Math.Clamp(y0, 0, n - 1) * n, b = Math.Clamp(y0 + 1, 0, n - 1) * n;
            int amount = over < 256 ? pass == 0 ? over : over * blend >> 8 : pass == 0 ? 256 : blend;
            long du = (long)(k * inv * 65536), u = (long)((x0 * inv - .5f) * 65536) + first * du;
            for (int x = 0; x < line.Length; x++, u += du)
            {
                int xi = (int)(u >> 16), fx = (int)(u >> 8) & 255, x1 = Math.Clamp(xi, 0, n - 1), x2 = Math.Clamp(xi + 1, 0, n - 1);
                uint p = Mix(Mix(t[a + x1], t[a + x2], fx), Mix(t[b + x1], t[b + x2], fx), fy);
                line[x] = amount == 256 ? p : Mix(line[x], p, amount);
            }
        }
    }

    void Shadow(Span<uint> line, float x0, float y, float k, float dx, float dy, float len, int dark)
    {
        // a long strip from the tower's foot away from the sun
        for (int x = 0; x < line.Length; x++)
        {
            float wx = x0 + k * x, along = wx * dx + y * dy, off = Math.Abs(-wx * dy + y * dx); if (along < 0 || along > len || off > TowerHalf + 24) continue;
            float a = Smooth(TowerHalf + 10, TowerHalf - 14, off) * Smooth(len, len * .55f, along); if (a > 0) line[x] = Mix(line[x], 0xff201828, (int)(a * dark));
        }
    }

    static void Lamp(Span<uint> line, (int X, int Y, int Size, uint Color)[] lamps, float x0, float wy, float k, int night)
    {
        foreach (var (lx, ly, size, color) in lamps)
        {
            float r = Math.Max(size, k * 2.2f), dy = Math.Abs(wy - ly); if (dy > r) continue;
            int from = Math.Max(0, (int)((lx - r - x0) / k)), to = Math.Min(line.Length - 1, (int)((lx + r - x0) / k) + 1); float core = Math.Max(5, k * .8f);
            for (int x = from; x <= to; x++) { float dx = x0 + k * x - lx, d = MathF.Sqrt(dx * dx + dy * dy); if (d > r) continue; float g = 1 - d / r; g *= g; if (d < core) g = Math.Max(g, 1.2f - d / core * .4f); line[x] = Add(line[x], color, (int)(g * night * .8f)); }
        }
    }

    internal void Edge(Span<uint> line, float x0, float wy, float k, uint sea0, uint sea1, uint haze, int hz, int first = 0)
    {
        float ey = Math.Max(-wy, wy - Side), sea = Time * .3f; int cy = ((int)(wy / 2.2f) & Cloud - 1) * Cloud, cs = ((int)(wy / 3.4f) & Cloud - 1) * Cloud;
        if (hz == 0 && ey < -701 && -(x0 + k * first) < -701 && x0 + k * (first + line.Length) - Side < -701)
        {
            return;   // (far from the edge of the world: nothing to change)
        }
        for (int x = 0; x < line.Length; x++)
        {
            float wx = x0 + k * (x + first), e = Math.Max(ey, Math.Max(-wx, wx - Side)); uint p = line[x];
            if (e > -700)
            {
                float o = Smooth(-430, -70, e + (s_cloud[cy + ((int)(wx / 2.2f) + 77 & Cloud - 1)] / 255f - .5f) * 620);
                if (o > 0) p = Mix(p, Mix(sea0, sea1, s_cloud[cs + ((int)(wx / 3.4f + sea) & Cloud - 1)]), (int)(o * 256));
            }
            line[x] = Mix(p, haze, hz);
        }
    }

    void Layer(Span<uint> line, float at, float size, float th, float al, int off, float sy, float den, float up, float c, float s, float f, int left, float seen, uint white, uint shade, int hz)
    {
        float over = Smooth(0, 500, seen - at) * al; if (over <= 0) return;
        float k = (up - at) / den, wy = TowerY + LookY + f * c + k * (sy * s - f * c), x0 = TowerX + LookX + k * (left + .5f - 128) + Time * 30;
        int v = ((int)(wy / size) + off * 2 & Cloud - 1) * Cloud, v2 = ((int)((wy - 26) / size) + off * 2 & Cloud - 1) * Cloud; over *= 1 - hz / 256f * .6f;
        float u = x0 / size + off + Cloud * 16, du = k / size; int lo = (int)(th * 255), span = (int)(.14f * 255);
        for (int x = 0; x < line.Length; x++, u += du)
        {
            int i = (int)u & Cloud - 1, n = s_cloud[v + i]; if (n <= lo) continue;
            float a = Math.Min(1, (n - lo) / (float)span); a = a * a * (3 - 2 * a) * over; int d = Math.Clamp(150 + (n - s_cloud[v2 + (i - 8 & Cloud - 1)]) * 5, 0, 256);
            line[x] = Mix(line[x], Mix(shade, white, d), (int)(a * 256));
        }
    }
}
