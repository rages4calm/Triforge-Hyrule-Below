using Triforge.Api;

// Two floor tricks under the open sky, tried in the lab (TP_FIX=FLOOR:star,FLOOR:cloud makes such a floor).
// TP_STAR=AT,AT: the star tile is stepped on: some squares fall away, others come up (it also works when Link walks onto it).
// TP_CLOUD=AT:FOR: a bridge of cloud between the two platforms, walkable for so many frames. TP_HOLD=FROM:TO:BUTTONS,... holds buttons.
public sealed partial class HyruleBelowMod
{
    sealed class Rise1 { public int X, Y, Age; }
    readonly List<Rise1> _rising = new(); bool _onStar; int _cloudAt = -1, _cloudFor; readonly HashSet<int> _cloudTiles = new(); bool _dirty;

    // a 32 x 32 square of floor f: floor or open sky, for the rules (live: also in the room Link is in)
    void Square(int f, int x, int y, bool floor, bool live)
    {
        var r = _roofs[f]; for (int j = y / 8; j < y / 8 + 4; j++) for (int i = x / 8; i < x / 8 + 4; i++) { int t = j * 64 + i; r.Bare.M[t] = floor ? Storey.Floor : Storey.Pit; if (live) Kind(t, (byte)(floor ? 0 : 0x20)); else Game.World.Tiles.SetInRoom(RoomOf(f), i, j, floor ? 0 : TileBehavior.Pit); }
    }
    // the picture of a platform again, with the rims where its squares now end
    void Redraw(int f)
    {
        var r = _roofs[f]; var l = _made2[f].L; var lawn = r.Bare.Lawn.ToArray(); r.Bare.Lawn.Clear(); r.Stone = StoreyDraw.Picture(r.Bare, r.D, out _, _back.View.LightMips[0]); foreach (int i in lawn) r.Bare.Lawn.Add(i);
        foreach (int t in lawn) { for (int k = 0; k < 64; k++) { int i = (t / 64 * 8 + k / 8) * 512 + t % 64 * 8 + k % 8; l.Px[i] = r.Stone[i]; } TowerView.Mend(l, t, r.Star.X > 0 ? (byte)0 : TowerView.Beyond(r.Bare.M, t)); }
    }
    uint[] Piece(RoofState r, int x, int y) { var p = new uint[32 * 32]; for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++) p[j * 32 + i] = r.Full[(y + j) * 512 + x + i]; return p; }
    void Up(int x, int y, int after) => _rising.Add(new Rise1 { X = x, Y = y, Age = -after });

    // the star's two sets of squares change places, from the star outward
    void Swap(RoofState r)
    {
        var (sx, sy) = r.Star; _swaps++; foreach (var (x, y) in r.Squares) { int far = (int)(MathF.Sqrt((x + 16 - sx) * (x + 16 - sx) + (y + 16 - sy) * (y + 16 - sy)) * .16f); if (r.Bare.M[y / 8 * 64 + x / 8] == Storey.Floor) r.Later.Add((x, y, far)); else Up(x, y, far + 6); }
        Say($"frame {_n}: the star: {r.Later.Count} squares fall, {_rising.Count} come up");
    }
    int _swaps;

    void EachToy(TowerView v)
    {
        v.Cloud = default; if (!_roofs.TryGetValue(_shown, out var r)) { _rising.Clear(); return; }
        for (int k = 0; k < r.Later.Count; k++) { var (x, y, t) = r.Later[k]; if (t <= 0) { r.Loose.Add((Piece(r, x, y), x, y, 4)); Square(_shown, x, y, false, true); _dirty = true; } r.Later[k] = (x, y, t - 1); } r.Later.RemoveAll(q => q.T < 0);
        foreach (var q in _rising.ToArray())
        {
            q.Age++; if (q.Age < 0) continue; const int long_ = 26; if (q.Age >= long_) { Square(_shown, q.X, q.Y, true, true); _rising.Remove(q); _dirty = true; continue; }
            float t = q.Age / (float)long_, z = 150 * MathF.Pow(1 - t, 2.2f) - 3 * MathF.Sin(t * MathF.PI) * t; v.Things.Add(new(Piece(r, q.X, q.Y), 32, 32, q.X, q.Y, Math.Max(.6f, z), 1, (int)(150 * (1 - t)), 0xfffff0d8));
        }
        if (_dirty) { Redraw(_shown); _dirty = false; }
        if (r.Star.X > 0)
        {
            bool on = Math.Abs(Game.Link.X - Game.World.Rooms[RoomOf(_shown)].WorldX(0) + 8 - r.Star.X) < 11 && Math.Abs(Game.Link.Y - Game.World.Rooms[RoomOf(_shown)].WorldY(0) + 16 - r.Star.Y) < 11;
            if ((on && !_onStar && Arg("TP_STAR") == "" || Arg("TP_STAR").Split(',').Contains(_n.ToString())) && r.Later.Count + _rising.Count == 0) Swap(r); _onStar = on;
        }
        if (Arg("TP_CLOUD") is { Length: > 0 } c && r.Bare.Name == "cloud")
        {
            var a = c.Split(':').Select(int.Parse).ToArray(); if (_n == a[0]) { _cloudAt = 0; _cloudFor = a[1]; Say($"frame {_n}: the bell: the cloud bridge"); } if (_cloudAt < 0) return; _cloudAt++; float grow = Math.Min(1.2f, _cloudAt / 46f), thin = Math.Clamp((_cloudAt - _cloudFor) / 60f, 0, 1.2f);
            v.Cloud = new(186, Storeys.CloudY, 326, Storeys.CloudY, 9, grow, thin, 25); foreach (int t in r.CloudTiles) { float s = ((t & 63) * 8 + 4 - 182) / 148f; bool now = grow * 1.05f > s + .12f && thin * 1.05f < s + .12f; if (now != _cloudTiles.Contains(t)) { Kind(t, (byte)(now ? 0 : 0x20)); if (now) _cloudTiles.Add(t); else _cloudTiles.Remove(t); } } if (thin >= 1.2f) { _cloudAt = -1; Say($"frame {_n}: the cloud is gone"); }
        }
    }

    // a floor of that kind, just made: its second set of squares is sky at first; under the cloud there is sky until it comes
    void Toy(int f, Storey s)
    {
        var r = _roofs[f]; const int x0 = 80, y0 = (Storeys.Top + 14) * 8; if (s.Name == "star") { for (int j = 0; j < 9; j++) for (int i = 0; i < 11; i++) { char c = Storeys.StarPlan[j][i]; if (c is 'a' or 'b') r.Squares.Add((x0 + i * 32, y0 + j * 32)); if (c == 'b') Square(f, x0 + i * 32, y0 + j * 32, false, false); } r.Star = (256, y0 + 22 * 8); Redraw(f); }
        else for (int t = 0; t < 4096; t++) { float x = (t & 63) * 8 + 4, y = (t >> 6) * 8 + 4, q = Math.Clamp((x - 182) / 148f, 0, 1); if (x is > 182 and < 330 && s.M[t] == Storey.Air && Math.Abs(y - Storeys.CloudY - 2 - 9 * MathF.Sin(MathF.PI * q)) < 19) r.CloudTiles.Add(t); }
    }

    void Hold() { foreach (var h in Arg("TP_HOLD").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(q => q.Split(':').Select(int.Parse).ToArray())) if (_n >= h[0] && _n < h[1]) Keys = h[2]; }
}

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
