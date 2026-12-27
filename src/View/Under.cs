using System.Runtime.CompilerServices;

namespace HyruleBelow;

// Things on or between the floors below: an enemy that fell, somebody walking down there, a broken piece of floor on its way down.
internal sealed partial class TowerView
{
    public readonly record struct Thing(uint[] Px, int W, int H, float X, float Y, float Z, float Size, int Dim, uint Color)   // X, Y: its left upper corner in room pixels; Z: how far under Link's floor; Dim 0-256: how much of Color
    {
        public int Seen { get; init; } = 256;   // 0-256: how much of it is seen
        public bool Soft { get; init; }         // every pixel's own alpha counts: light and darkness on the floor
        public bool Behind { get; init; }       // the first floor hides it, also while everything moves
    }
    public (int Much, uint Color) Gloom;            // a night of a fight's own: squares of the platform that fall or come up are as dark as the rest
    public readonly List<Thing> Things = new();

    void Place()
    {
        var l0 = Levels.Count > 0 ? Levels[0] : null; foreach (var t in Things)
        {
            float q = (1 + t.Z / F) / t.Size, d = 1 + t.Z / F, x0 = (t.X - CamX) / d + 128 - _left, y0 = (t.Y - CamY - Vp) / d + 112 + Vp - _top; int xa = Math.Max(0, (int)MathF.Floor(x0)), xb = Math.Min(_w, (int)MathF.Ceiling(x0 + t.W / q)), ya = Math.Max(0, (int)MathF.Floor(y0)), yb = Math.Min(_h, (int)MathF.Ceiling(y0 + t.H / q)); bool level = !Moving && t.Z < 24;   // (as high as the floor, or nearly: it goes with it)
            for (int y = ya; y < yb; y++) for (int x = xa; x < xb; x++)
            {
                int u = (int)((x + .5f - x0) * q), v = (int)((y + .5f - y0) * q); if ((uint)u >= t.W || (uint)v >= t.H) continue; uint c = t.Px[v * t.W + u]; if (c >> 24 == 0) continue; float rx = x + _left + .5f - 128, ry = y + _top + .5f - 112 - Vp;
                if (l0 != null && (!Moving || t.Behind) && t.Z > .5f && (Solid(l0, rx, ry, 0) || t.Z > Slab && Solid(l0, rx, ry, Slab))) continue; c = t.Dim > 0 ? LandView.Mix(c, t.Color, t.Dim) | 0xff000000 : c; if (l0 is { Mist: > 0 } && t.Z > .5f) c = Misted(c, rx, ry, l0.Mist * (Moving ? Fade : 1)); if (level && Room[y * _w + x] == 0) Room[y * _w + x] = 1; _px[y * _w + x] = t.Soft ? LandView.Mix(_px[y * _w + x], c, (int)(t.Px[v * t.W + u] >> 24)) | 0xff000000 : t.Seen < 256 ? LandView.Mix(_px[y * _w + x], c, t.Seen) | 0xff000000 : c;
            }
        }
        bool Solid(Level l, float rx, float ry, float z) { float k = 1 + z / F; int fx = (int)MathF.Floor(CamX + rx * k), fy = (int)MathF.Floor(CamY + Vp + ry * k); return Foot(l, fx, fy) == 1; }
    }

    // a square of this floor becomes open air (or solid again) at once
    public static void Break(Level l, int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) { l.Px[j * N + i] = 0; l.Foot[j * N + i] = 2; l.Full[(j >> 3) * 64 + (i >> 3)] = 0; } }
    public static void Mend(Level l, int t, byte open) { bool full = true; for (int k = 0; k < 64; k++) { int i = (t / 64 * 8 + k / 8) * N + t % 64 * 8 + k % 8; bool on = l.Px[i] >> 24 != 0; l.Foot[i] = on ? (byte)1 : open; full &= on; } l.Full[t] = (byte)(full ? 1 : 0); }
}
