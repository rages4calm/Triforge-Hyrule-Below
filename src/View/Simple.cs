using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace HyruleBelow;

// "Simple view", for a slow PC: what lies under the floor is worked out at every second place of every second row and is made
// smooth between them, like the land always is. The floor he stands on, and every outline against the land or against this
// floor, stay as sharp as ever and exactly where they are. Fewer clouds, no shadows of clouds, half of the rain. No game types in here.
internal sealed partial class TowerView
{
    public bool Simple;

    // what the eye meets under a level at the corners between four pixels (as _soft for the land); 0: only the land
    private sealed class Net
    {
        public uint[] Px = [];
        public byte[] Same = [];   // for the four corners from here on: Land or Body, plus the Foot of all of them; 0: they are not alike
        public byte[] Foot = [];   // under the sight line on the level itself: 0 open air, 2 a pit, 1 the level: no use here
    }

    private readonly Net _net = new(), _net1 = new();   // under Levels[0]; under Levels[1] (between two floors)

    private const int Land = 4, Body = 8;

    private void Nets()
    {
        int size = _w2 * _h2, bands = (_bottom / 2 + 2 + 7) / 8, mix = (int)(Fade * 256);
        foreach (var net in new[] { _net, _net1 })
        {
            if (net.Px.Length != size)
            {
                (net.Px, net.Foot, net.Same) = (new uint[size], new byte[size], new byte[size]);
            }
        }
        int begin = Math.Clamp(Begin, 0, _bottom) / 16;
        Parallel.For(begin, bands, _all, i =>
        {
            int from = i * 8, to = Math.Min(_bottom / 2 + 2, from + 8);
            if (!Moving || mix > 0)
            {
                Knots(_net, 0, _on, from, to);
            }
            if (Moving && mix < 256)
            {
                Knots(_net1, 1, _under1, from, to);
            }
        });
        Parallel.For(begin, bands, _all, i =>
        {
            int from = i * 8, to = Math.Min(_bottom / 2 + 1, from + 8);
            if (!Moving || mix > 0)
            {
                Alike(_net, from, to);
            }
            if (Moving && mix < 256)
            {
                Alike(_net1, from, to);
            }
        });
    }

    [MethodImpl(Fast)]
    private void Knots(Net net, int first, Path path, int from, int to)
    {
        float q = 1 + path.Base / F;
        var level = first < Levels.Count ? Levels[first] : null;
        for (int j = from; j < to; j++)
        {
            float ry = _top + 2 * j - 1 - 112 - Vp;
            int row = Math.Clamp(2 * j - 1, 0, _h - 1) * _w;
            for (int i = _from + 1 >> 1; i < (_to >> 1) + 2; i++)
            {
                float rx = _left + 2 * i - 1 - 128, x = CamX + rx * q, y = CamY + Vp + ry * q;
                int at = j * _w2 + i, near = row + Math.Clamp(2 * i - 1, 0, _w - 1), foot = level == null ? 0 : Moving && Sample(level, x, y) != 0 ? 1 : Foot(level, x, y);
                net.Foot[at] = (byte)foot;
                net.Px[at] = foot == 1 || level == null || foot == 0 && _len[near] > _reach[_way[near]] ? 0 : Through(rx, ry, foot, _way[near], first, path);
            }
        }
    }

    [MethodImpl(Fast)]
    private void Alike(Net net, int from, int to)
    {
        for (int j = from; j < to; j++)
        {
            int at = j * _w2;
            var px = net.Px.AsSpan(at, 2 * _w2);
            var feet = net.Foot.AsSpan(at, 2 * _w2);
            var same = net.Same.AsSpan(at, _w2);
            for (int i = _from + 1 >> 1, last = (_to >> 1) + 1, below = i + _w2; i < last; i++, below++)
            {
                int foot = feet[i];
                bool alike = foot != 1 && foot == feet[i + 1] && foot == feet[below] && foot == feet[below + 1];
                bool body = px[i] != 0;
                same[i] = (byte)(alike && body == (px[i + 1] != 0) && body == (px[below] != 0) && body == (px[below + 1] != 0) ? (body ? Body : Land) + foot : 0);
            }
        }
    }

    // a pixel from the four corners around it; false: there is an outline between them, it has to be looked at by itself
    [MethodImpl(Inline)]
    private static bool Between4(Net net, int i, int w2, int dx, int dy, int foot, out uint color)
    {
        var px = net.Px;
        var feet = net.Foot;
        color = 0;
        int same = net.Same[i];
        if (same == Land + foot)
        {
            return true;
        }
        if (same == Body + foot)
        {
            color = Behind(px, i, w2, dx, dy);
            return true;
        }
        uint a = px[i], b = px[i + 1], c = px[i + w2], d = px[i + w2 + 1];
        if (feet[i] == foot && feet[i + 1] == foot && feet[i + w2] == foot && feet[i + w2 + 1] == foot)
        {
            return false;
        }
        // beside this floor's own outline, which is drawn pixel by pixel: from the corners that lie on the same side of it
        int all = 0, red = 0, green = 0, blue = 0;
        bool none = false;
        Add(a, feet[i], (4 - dx) * (4 - dy));
        Add(b, feet[i + 1], dx * (4 - dy));
        Add(c, feet[i + w2], (4 - dx) * dy);
        Add(d, feet[i + w2 + 1], dx * dy);
        if (all == 0)
        {
            return false;
        }
        if (none)
        {
            return red + green + blue == 0;
        }
        color = LandView.Rgb(red / all, green / all, blue / all);
        return true;

        void Add(uint at, int under, int much)
        {
            if (under == foot)
            {
                all += much;
                none |= at == 0;
                (red, green, blue) = (red + (int)(at & 255) * much, green + (int)(at >> 8 & 255) * much, blue + (int)(at >> 16 & 255) * much);
            }
        }
    }

    // between two floors: the level itself pixel by pixel, what is under it from the net
    [MethodImpl(Inline)]
    private uint Loose(Net net, float rx, float ry, int pixel, int first, Path path, int i, int dx, int dy)
    {
        if (first >= Levels.Count)
        {
            return 0;
        }
        float q = 1 + path.Base / F, x = CamX + rx * q, y = CamY + Vp + ry * q;
        uint top = Sample(Levels[first], x, y);
        if (top != 0)
        {
            return path.Base <= 0 ? top : LandView.Mix(top, _haze, path.Much);
        }
        int foot = Foot(Levels[first], x, y);
        return Between4(net, i, _w2, dx, dy, foot, out uint color) ? color : Through(rx, ry, foot, _way[pixel], first, path);
    }
}
