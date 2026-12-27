using System.Runtime.CompilerServices;

namespace HyruleBelow;

// The lights of the houses on the land close by, at full size: the same ones, as strong, as from above (Night2).
internal sealed partial class TowerView
{
    [MethodImpl(Fast)]
    private void NearLights(Span<uint> row, float ry, int first)
    {
        float middle = ry + 112 + Vp - _top;   // (this row, in rows of the picture)
        foreach (var (lx, ly, size, color) in Lamps)
        {
            float sx = (lx - _land.TowerX + 256 - CamX) / _ql + 128 - _left, dy = (ly - _land.TowerY + 256 - CamY - Vp) / _ql + 112 + Vp - _top - middle;
            float r = Math.Clamp(size / _ql * .44f, 1.2f, 10), wide = r * 3.4f;
            if (Math.Abs(dy) >= wide || sx < -wide || sx > _w + wide)
            {
                continue;
            }
            float live = Night * (.86f + .14f * MathF.Sin(Time * 3.1f + lx * .37f + ly * .11f));
            int to = (int)Math.Min(first + row.Length, sx + wide);
            for (int x = (int)Math.Max(first, sx - wide); x < to; x++)
            {
                float dx = x + .5f - sx, d = MathF.Sqrt(dx * dx + dy * dy), core = Math.Clamp(1.25f - d / r, 0, 1), halo = Math.Max(0, 1 - d / wide);
                int t = (int)((core * 235 + halo * halo * 74) * live);
                if (t > 0)
                {
                    row[x - first] = LandView.Add(row[x - first], color, t);
                }
            }
        }
    }
}
