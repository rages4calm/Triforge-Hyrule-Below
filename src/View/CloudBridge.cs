namespace HyruleBelow;

// The clouds he rides on, of the same puffs as the ones in the sky, and the mist under the floors where they fly.
internal sealed partial class TowerView
{
    public sealed partial class Level
    {
        /// 0-1: a sea of mist lies under this floor. What is below it, storeys and all, is far away then: there is sky.
        public float Mist;
    }

    private uint _mist;

    // by day it is as blue as the sky it stands for
    private uint MistColor() => LandView.Mix(_haze, LandView.Rgb(116, 170, 236), (int)(150 * (1 - Night) * (1 - Dusk * .7f) * (1 - Dark)));

    // the mist drifts, thick and thin
    private uint Misted(uint c, float rx, float ry, float much)
    {
        const int wrap = LandView.Cloud - 1;
        float deep = 1 + 40 / F;
        float u = (CamX + rx * deep + Drift * .4f) / 1.7f + 4096, v = (CamY + Vp + ry * deep) / 1.7f + 4096;
        int x = (int)u, y = (int)v, n = LandView.CloudMap[(y & wrap) * LandView.Cloud + (x & wrap)];
        return LandView.Mix(c, LandView.Mix(_mist, _white, Math.Clamp(n * 3 / 2 - 90, 0, 230)), (int)(much * Math.Clamp(134 + n * 2 / 5, 0, 232))) | 0xff000000;
    }

    // what is seen below the floor (Trace), and the mist before it
    private uint Through(float rx, float ry, int foot, int way, int first, Path path)
    {
        uint c = Trace(rx, ry, foot, way, _haze, first, path);
        if (c == 0 || first >= Levels.Count || Levels[first].Mist <= 0)
        {
            return c;
        }
        if (foot < 0)
        {
            float q = 1 + path.Base / F;
            if (Sample(Levels[first], CamX + rx * q, CamY + Vp + ry * q) != 0)
            {
                return c;   // (the floor itself)
            }
        }
        return Misted(c, rx, ry, Levels[first].Mist);
    }

    /// One cloud near the floor he is on: its puffs (middle, radius, how high it bulges) in the tower's pixels.
    public sealed class Cumulus
    {
        public readonly List<(float X, float Y, float R, float High)> Puffs = new();

        /// How deep it lies under the plane he is on (above him: less than 0), and how much of it is seen, 0 to 1.
        public float Z, Seen = 1;

        /// 0 white ... 1 a thundercloud; Flash: lightning in it.
        public float Storm, Flash;

        /// Who stands on it: their feet, for a soft shadow.
        public readonly List<(float X, float Y)> Feet = new();
    }

    /// The clouds of this frame (Parts/Ferry fills it anew each time).
    public readonly List<Cumulus> Cumuli = new();

    private static readonly (int R, int G, int B)[] s_white = [(150, 172, 214), (186, 204, 234), (216, 228, 246), (238, 245, 253), (255, 255, 255)];
    private static readonly (int R, int G, int B)[] s_storm = [(44, 42, 76), (62, 60, 100), (84, 82, 124), (110, 108, 150), (146, 144, 184)];

    // The same puffs as the bridge above, for any number of clouds, moving, in the light of the hour.
    private void Drifting()
    {
        Span<uint> tone = stackalloc uint[5];
        var level = Levels.Count > 0 ? Levels[0] : null;
        foreach (var cloud in Cumuli)
        {
            if (cloud.Puffs.Count == 0 || cloud.Seen <= .02f)
            {
                continue;
            }
            float scale = 1 + cloud.Z / F, x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var (x, y, r, _) in cloud.Puffs)
            {
                (x0, x1) = (Math.Min(x0, x - r), Math.Max(x1, x + r));
                (y0, y1) = (Math.Min(y0, y - r), Math.Max(y1, y + r + 12));
            }
            int left = Math.Max(0, (int)((x0 - CamX) / scale + 128) - _left), right = Math.Min(_w, (int)((x1 - CamX) / scale + 130) - _left);
            int top = Math.Max(0, (int)((y0 - CamY - Vp) / scale + 112 + Vp) - _top), bottom = Math.Min(_h, (int)((y1 - CamY - Vp) / scale + 114 + Vp) - _top);
            for (int i = 0; i < 5; i++)
            {
                int Of(int a, int b) => Math.Min(255, (int)(a + (b - a) * cloud.Storm + cloud.Flash * 90));
                var (w, s) = (s_white[i], s_storm[i]);
                tone[i] = LandView.Tint(LandView.Rgb(Of(w.R, s.R), Of(w.G, s.G), Of(w.B, s.B)), Math.Min(256, _tr + 40), Math.Min(256, _tg + 40), Math.Min(256, _tb + 24));
            }
            int full = (int)(246 * cloud.Seen), below = (int)(58 * cloud.Seen);
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    float px = (x + _left - 127.5f) * scale + CamX, py = (y + _top - 111.5f - Vp) * scale + CamY + Vp;
                    if (!Moving && level != null && Foot(level, px, py) == 1)
                    {
                        continue;
                    }
                    float best = -1, light = 0;
                    bool under = false;
                    foreach (var (cx, cy, r, high) in cloud.Puffs)
                    {
                        float dx = px - cx, dy = py - cy, far = dx * dx + dy * dy;
                        if (far < r * r)
                        {
                            float up = MathF.Sqrt(r * r - far) + high;
                            if (up > best)
                            {
                                best = up;
                                light = .34f + .66f * (-.34f * dx / r - .62f * dy / r + .70f * MathF.Sqrt(1 - far / (r * r)));
                            }
                        }
                        else if (best < 0)
                        {
                            under |= dx * dx + (dy - 11) * (dy - 11) < r * r * .9f;
                        }
                    }
                    ref uint at = ref _px[y * _w + x];
                    if (best < 0)
                    {
                        if (under)
                        {
                            at = LandView.Mix(at, 0xff5a3c30, below) | 0xff000000;
                        }
                        continue;
                    }
                    foreach (var (fx, fy) in cloud.Feet)
                    {
                        float dx = (px - fx) / 13f, dy = (py - fy) / 6f, far = dx * dx + dy * dy;
                        if (far < 1)
                        {
                            light -= .68f * Math.Min(1, 2.4f * (1 - far));
                        }
                    }
                    at = LandView.Mix(at, tone[Math.Clamp((int)(light * 5.6f + (((x ^ y) & 1) == 0 ? .12f : -.12f)), 0, 4)], full) | 0xff000000;
                }
            }
        }
    }
}
