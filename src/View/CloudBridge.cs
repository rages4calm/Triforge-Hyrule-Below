namespace HyruleBelow;

// A bridge of the same clouds as in the sky, at the height of the floor he is on.
internal sealed partial class TowerView
{
    // a bridge of the same clouds as in the sky, at the height of this floor: from one end to the other, sagging a little in the middle; Grow, Thin: how far along it has formed, dissolved
    public readonly record struct CloudBridge(float X0, float Y0, float X1, float Y1, float Arc, float Grow, float Thin, float Wide); public CloudBridge Cloud;
    void Bridge()
    {
        var b = Cloud; var l0 = Levels[0]; const int n = 8; Span<(float X, float Y, float R, float Z)> p = stackalloc (float, float, float, float)[n * 4]; int c = 0;
        static float In(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); } static float Pop(float t) { t = Math.Clamp(t, 0, 1) - 1; return 1 + 2.4f * t * t * t + 1.4f * t * t; } static float Any(int k) { uint h = (uint)(k * 374761393 + 1234567); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 1023) / 1023f; }
        for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++)
            {
                float q = (i + (k & 1) * .5f) / (n - .5f), g = Pop((b.Grow * 1.25f - q) / .22f) * (1 - In((b.Thin * 1.3f - q) / .3f)); if (g < .08f) continue; int id = i * 4 + k; float r = (k switch { 0 => 17f, 1 => 20f, 2 => 14f, _ => 12f }) * (.80f + .42f * Any(id)) * g * b.Wide / 25;
                float y = b.Y0 + (b.Y1 - b.Y0) * q + b.Arc * MathF.Sin(MathF.PI * q) + k switch { 0 => -7, 1 => 2, 2 => 11, _ => 15 } + 1.1f * MathF.Sin(Time * 1.3f + id * 1.7f); p[c++] = (b.X0 + (b.X1 - b.X0) * q + 6 * (Any(id + 99) - .5f), y, r, k * 2.5f);
            }
        if (c == 0) return; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < c; i++) { x0 = Math.Min(x0, p[i].X - p[i].R); x1 = Math.Max(x1, p[i].X + p[i].R); y0 = Math.Min(y0, p[i].Y - p[i].R); y1 = Math.Max(y1, p[i].Y + p[i].R + 12); }
        int xa = Math.Max(0, (int)(x0 - CamX + 128) - _left), xb = Math.Min(_w, (int)(x1 - CamX + 129) - _left), ya = Math.Max(0, (int)(y0 - CamY + 112) - _top), yb = Math.Min(_h, (int)(y1 - CamY + 113) - _top);
        Span<uint> tone = stackalloc uint[5]; (int, int, int)[] day = [(150, 172, 214), (186, 204, 234), (216, 228, 246), (238, 245, 253), (255, 255, 255)]; for (int i = 0; i < 5; i++) tone[i] = LandView.Tint(LandView.Rgb(day[i].Item1, day[i].Item2, day[i].Item3), Math.Min(256, _tr + 40), Math.Min(256, _tg + 40), Math.Min(256, _tb + 24));
        for (int y = ya; y < yb; y++) for (int x = xa; x < xb; x++)
            {
                float px = x + _left - 127.5f + CamX, py = y + _top - 111.5f + CamY; if (Foot(l0, (int)px, (int)py) == 1) continue; float best = -1, light = 0; bool under = false;
                for (int i = 0; i < c; i++) { var (cx, cy, r, z) = p[i]; float dx = px - cx, dy = py - cy, d2 = dx * dx + dy * dy; if (d2 < r * r) { float h = MathF.Sqrt(r * r - d2) + z; if (h > best) { best = h; light = .34f + .66f * (-.34f * dx / r - .62f * dy / r + .70f * MathF.Sqrt(1 - d2 / (r * r))); } } else if (best < 0) { float sy = dy - 11; under |= dx * dx + sy * sy < r * r * .9f; } }
                ref uint q = ref _px[y * _w + x]; if (best < 0) { if (under) q = LandView.Mix(q, 0xff5a3c30, 58) | 0xff000000; continue; } q = LandView.Mix(q, tone[Math.Clamp((int)(light * 5.6f + (((x ^ y) & 1) == 0 ? .12f : -.12f)), 0, 4)], 246) | 0xff000000;
            }
    }
}
