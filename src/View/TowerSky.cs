using System.Runtime.CompilerServices;

namespace HyruleBelow;

// The hour and the weather outside of the tower: only in the picture behind the rooms, never over them. The land takes the
// season's colors and the snow, the clouds close and darken, their shadows run over the land, rain and snow fall past the
// tower toward the ground, lightning flashes inside the clouds. No game types in here.
internal sealed partial class TowerView
{
    public struct Weather
    {
        public float Cover, Grey, Rain, Snow, Fog;      // 0-1: how closed the sky is, how dark its clouds; what falls here
        public float White, Autumn;                     // 0-1: snow on the land; the greens turned yellow and red
        public float Wind, Flash, FlashX, FlashY;       // 1: a breeze to the right; lightning: how bright now, and where in the clouds
    }
    public Weather Air = new() { Cover = .22f, Wind = 1 }; public float Drift;   // Drift: how far the wind has carried the clouds
    float _shadow; int _shadowLow;

    void Overcast()
    {
        int g = (int)(256 * Air.Grey); if (g > 0)
        {
            float dim = 1 - Dim * .55f; uint G(int r, int q, int b) => LandView.Rgb((int)(r * dim), (int)(q * dim), (int)(b * dim));
            _white = LandView.Mix(_white, G(150, 160, 180), g * 3 / 4); _shade = LandView.Mix(_shade, G(84, 94, 120), g * 3 / 4); _haze = LandView.Mix(_haze, G(140, 152, 172), g * 3 / 4); _grey = Math.Min(200, _grey + g * 90 / 256);
            _tr = _tr * (256 - g * 60 / 256) >> 8; _tg = _tg * (256 - g * 54 / 256) >> 8; _tb = _tb * (256 - g * 38 / 256) >> 8;
        }
        if (Air.Flash > .01f) { int f = (int)(256 * Air.Flash * .5f); _tr += f * 3 / 4; _tg += f * 7 / 8; _tb += f; }
        _hz = (int)Math.Min(236, _hz + 256 * (.40f * Air.Fog + .16f * Air.Rain + .14f * Air.Snow)); _shadow = (1 - Dim) * (1 - Air.Grey) * .30f * Math.Clamp(1.4f - Air.Cover, 0, 1); if (Simple) _shadow = 0; _shadowLow = Low(.10f + .42f * Air.Cover);
    }

    // the season's colors and the snow, as the engine's own grade gives them
    [MethodImpl(Fast)]
    void Seasons(Span<uint> line, float x0, float wy, float k, int first)
    {
        var m = LandView.CloudMap; const int c1 = LandView.Cloud - 1; int cy = ((int)(wy / 9) & c1) * LandView.Cloud; float autumn = Air.Autumn * .85f, white = Air.White;
        for (int x = 0; x < line.Length; x++)
        {
            uint c = line[x]; float r = c & 255, g = c >> 8 & 255, b = c >> 16 & 255; float green = Math.Clamp((g - Math.Max(r, b)) * 5 / 255, 0, 1), lum = (r * .299f + g * .587f + b * .114f) / 255, h = m[cy + ((int)((x0 + (x + first) * k) / 9) & c1)] / 255f; float leaf = Math.Clamp((g - b) * 4 / 255, 0, 1);
            if (autumn > 0 && green > 0) { float t = green * autumn, l = (.50f + lum * .95f) * 255; h = Math.Clamp((h - .3f) * 2.2f, 0, 1); r += (Math.Min(255, (.96f - .14f * h) * l) - r) * t; g += ((.66f - .32f * h) * l - g) * t; b += ((.22f - .07f * h) * l - b) * t; }
            if (white > 0) { float earth = Math.Clamp((r - b) * 3 / 255, 0, 1) * .8f, t = Math.Max(Math.Max(green, leaf * .9f), earth) * white * (.74f + .26f * h), l = (.62f + .38f * Math.Min(1, lum * 1.7f)) * 255; r += (.90f * l - r) * t; g += (.94f * l - g) * t; b += (l - b) * t; }
            line[x] = LandView.Rgb((int)r, (int)g, (int)b);
        }
    }

    // the clouds' shadows running over the land
    [MethodImpl(Fast)]
    void Shadows(Span<uint> line, float x0, float wy, float k, int a, ReadOnlySpan<int> spans, int first = 0)   // a: the place in the line that x0 is, less first
    {
        var m = LandView.CloudMap; const int c1 = LandView.Cloud - 1; const float size = 6.5f; int cy = ((int)(wy / size) & c1) * LandView.Cloud; float u = (x0 + Drift * 1.6f) / size + 8192, du = k / size; int full = (int)(_shadow * 256);
        for (int i = 0; i < first; i++) u += du; for (int s = 0, x = a; s < spans.Length; s += 2) { for (; x < spans[s]; x++) u += du; for (; x < spans[s + 1]; x++, u += du) { int n = m[cy + ((int)u & c1)] - _shadowLow; if (n <= 0) continue; int t = 256 - Math.Min(full, n * full / 26); line[x] = LandView.Tint(line[x], t, t, Math.Min(256, t + 14)); } }
    }

    // a cloud's color with the lightning in it
    [MethodImpl(Inline)]
    uint Lit(uint c, float x, float y) { float dx = x - Air.FlashX, dy = y - Air.FlashY, d = (dx * dx + dy * dy) / (620f * 620f), a = Air.Flash * (.22f + .95f / (1 + d * 6)); return LandView.Add(c, 0xffffeee0, (int)(200 * a)); }

    // rain and snow between the eye and the land: every drop has its place in the air and falls away from the eye, toward the
    // vanishing point; never over a room, a terrace of this floor or a pit
    void Falling()
    {
        const float box = 1500; float ox = CamX, oy = CamY + Vp; var l0 = Levels[0]; bool snow = Air.Snow > Air.Rain; float much = Math.Max(Air.Rain, Air.Snow), deep = Math.Min(Depth, 620), speed = snow ? 95 : 1050, len = snow ? 0 : 34 + 20 * much; int count = (int)((snow ? 1500 : 1300) * much) / (Simple ? 2 : 1); float dim = 1 - Dim * .45f; uint color = snow ? LandView.Rgb((int)(250 * dim), (int)(252 * dim), (int)(255 * dim)) : LandView.Rgb((int)(196 * dim), (int)(212 * dim), (int)(240 * dim));
        // (a picture of several who stand far apart is wider and higher than one's: as far as it is seen, and the same drops once more on each side)
        float wide = Math.Max(330, Math.Max(128 - _left - _from, _to + _left - 128) - 24), high = Math.Max(330, 112 + Vp - _top); int more = wide > 330 ? 1 : 0;
        for (int i = 0; i < count * (1 + 2 * more); i++)
        {
            uint h = (uint)(i % count) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; float a = (h & 0xffff) / 65536f, b = (h >> 16) / 65536f, z = (i % count * .61803399f) % 1, v = .85f + .3f * a, d = -150 + ((z * 4 + Time * speed * v / (deep + 150)) % 1) * (deep + 150);
            float fall = d + 150, sway = snow ? MathF.Sin(Time * 1.7f + i % count) * 7 : 0, x = Wrap(a * box + Air.Wind * fall * (snow ? .55f : .16f) + sway - ox, box) + (i / count - more) * box, y = Wrap(b * box - oy + Vp, box) - Vp;
            float q = 1 + d / F, x1 = x / q, y1 = y / q; if (x1 < -wide || x1 > wide || y1 < -high || y1 > 170) continue; float near = 1 - fall / (deep + 150), q2 = 1 + (d + len) / F, x2 = x / q2 + Air.Wind * len * .16f / q2, y2 = y / q2; int full = (int)(256 * (snow ? .35f + .6f * near : .10f + .42f * near));
            if (snow) { int s = near > .72f ? 2 : 1; for (int j = 0; j < s; j++) for (int e = 0; e < s; e++) Dot(l0, x1 + e, y1 + j, color, full); continue; }
            int steps = (int)Math.Max(1, Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1))); if (steps > 26) steps = 26; for (int e = 0; e <= steps; e++) { float t = e / (float)steps; Dot(l0, x1 + (x2 - x1) * t, y1 + (y2 - y1) * t, color, (int)(full * (.35f + .65f * t))); }
        }
        static float Wrap(float x, float n) { x %= n; if (x < 0) x += n; return x - n / 2; }
    }

    [MethodImpl(Inline)]
    void Dot(Level l0, float rx, float ry, uint color, int t)
    {
        int x = (int)MathF.Floor(rx + 128) - _left, y = (int)MathF.Floor(ry + 112 + Vp) - _top; if ((uint)x >= (uint)_w || (uint)y >= (uint)_h) return; if (!Moving && Foot(l0, CamX + rx, CamY + Vp + ry) != 0) return; ref uint p = ref _px[y * _w + x]; p = LandView.Mix(p, color, t);
    }
}
