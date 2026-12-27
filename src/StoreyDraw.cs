using System.Reflection;
using Triforge.Api;

// A storey for the game: its room definition, its tiles (rims of the pits, open air outside), its picture for the floors above.
internal static class StoreyDraw
{
    const ushort None = 0x1ec;
    static readonly MethodInfo s_draw = typeof(GraphicsRegistry).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance), s_look = typeof(GraphicsRegistry).GetMethod("Look", BindingFlags.NonPublic | BindingFlags.Instance), s_char = typeof(GraphicsRegistry).GetMethod("Char", BindingFlags.NonPublic | BindingFlags.Instance);   // (prototype: a public way is one of the small additions to offer)

    public static RoomDefinition Define(Storey s)
    {
        var look = Game.World.Rooms[(RoomId)Convert.ToInt32(s.Look, 16)].Definition; var d = new RoomDefinition(); d.CopyLookFrom(look);
        d.Layout = RoomLayout.OneRoom; d.Tag1 = d.Tag2 = 0; d.LightsOut = false; d.Background = RoomBackground.Off; d.Effect = 0; d.Floor2 = 14;
        var o = d.Objects[0]; void S(int id, int x, int y, int n = 0) => o.Add(new RoomObject((RoomObjectId)id, x, y, n >> 2, n & 3));
        for (int y = 0; y < 64; y += 16) for (int x = 0; x < 64; x += 16) S(0xc4, x, y, 15);           // bare floor over the layout's own walls
        S(0x27, 0, 0); S(0x28, 4, 0); S(0x29, 8, 0); S(0x2a, 12, 0); S(0x6a, 16, 0); S(0x6b, 17, 0);   // the rims' tiles, read in Tiles and never seen
        foreach (var (f, id, x, y, n) in s.Pieces) o.Add(f == 1 ? new RoomObject((RoomObjectId)id, x, y, n >> 2, n & 3) : f == 2 ? new RoomObject((RoomSingleObject)id, x, y) : new RoomObject((RoomSpecialObject)id, x, y));
        foreach (var (x, y) in s.Pots) o.Add(RoomObject.Pot(x, y)); foreach (var (x, y) in s.Chests) { o.Add(RoomObject.Chest(x, y)); d.Chests.Add(new RoomChest(ReceiptId.TwentyRupees)); }
        foreach (var (x, y) in s.Torches) d.Torches.Add(new RoomTorch(x, y, true));
        return d;
    }

    // tiles the view draws instead of the game: the slanted walls' two edges, a garden
    public static bool Own(Storey s, int i) => s.Slant.ContainsKey(i) || s.Seam.ContainsKey(i) || s.Lawn.Contains(i);

    // the tiles the game drew, finished: the pits' rims, and nothing where there is open air
    public static void Tiles(Storey s, Func<int, ushort> get, Action<int, ushort> set, bool cut = true)
    {
        var rim = new ushort[18]; for (int i = 0; i < 18; i++) rim[i] = get(i); bool P(int x, int y) => s.At(x, y) is Storey.Pit or Storey.Air;
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int i = y * 64 + x; byte m = s.M[i]; if (m is Storey.Air or Storey.Pit || cut && Own(s, i)) { set(i, None); continue; } if (m != Storey.Floor) continue;
                bool n = P(x, y - 1), u = P(x, y + 1), w = P(x - 1, y), e = P(x + 1, y);
                int r = n && w ? 8 : n && e ? 10 : u && w ? 12 : u && e ? 14 : u ? 1 : n ? 5 : e ? 16 : w ? 17 : P(x + 1, y + 1) ? 0 : P(x - 1, y + 1) ? 2 : P(x + 1, y - 1) ? 4 : P(x - 1, y - 1) ? 6 : -1;
                if (r >= 0) set(i, rim[r]);
            }
    }

    // the garden's golden bushes: the HD light effect takes such a gold for a flame, so by day they are a paler gold; by night they glow as lanterns
    static bool Flame(uint c) { int r = (int)(c & 255), g = (int)(c >> 8 & 255), b = (int)(c >> 16 & 255); return r >= 150 && g * 10 >= r * 3 && g * 100 <= r * 92 && b * 10 <= r * 4; }
    static uint Leaf(uint c) { if (Game.Time.IsNight || !Flame(c)) return c; int r = Math.Min(255, (int)(c & 255) + 8), g = (int)(c >> 8 & 255); return c & 0xff000000 | (uint)r | (uint)(g + (r - g) * 55 / 100) << 8 | (uint)(r * 43 / 100) << 16; }   // (colours here: 0xAABBGGRR)

    static readonly Dictionary<string, uint[]> s_floors = new();
    static (ushort[] Main, byte[] Attr, uint[] Px) Paint(RoomDefinition d, Action<ushort[]> finish = null)
    {
        var g = Game.Graphics; var r = ((ushort[], ushort[], byte[]))s_draw.Invoke(g, [d]); var (vram, cg) = ((ushort[], ushort[]))s_look.Invoke(g, [d]); var main = r.Item1; var ch = s_char.CreateDelegate<Action<ushort[], ushort[], ushort, uint[]>>(g); finish?.Invoke(main);
        var px = new uint[512 * 512]; var tile = new uint[64]; for (int t = 0; t < 4096; t++) { if ((main[t] & 0x3ff) == None) continue; Array.Clear(tile); ch(vram, cg, main[t], tile); for (int y = 0; y < 8; y++) Array.Copy(tile, y * 8, px, (t / 64 * 8 + y) * 512 + t % 64 * 8, 8); }
        return (main, r.Item3, px);
    }

    // the torches stand in the picture too, so they stay where they are when only this picture shows (on the stairs, in a fall); their four tiles are the game's own, read once in a room that has some
    public static ushort[] Torch;
    public static void Torches(Storey s, RoomDefinition d, uint[] px)
    {
        if (Torch == null || s.Torches.Count == 0) return; var g = Game.Graphics; var (vram, cg) = ((ushort[], ushort[]))s_look.Invoke(g, [d]); var ch = s_char.CreateDelegate<Action<ushort[], ushort[], ushort, uint[]>>(g); var tile = new uint[64];
        foreach (var (x, y) in s.Torches) for (int k = 0; k < 4; k++) { Array.Clear(tile); ch(vram, cg, Torch[k], tile); for (int i = 0; i < 64; i++) if (tile[i] >> 24 != 0) px[((y + k / 2) * 8 + i / 8) * 512 + (x + k % 2) * 8 + i % 8] = tile[i]; }
    }

    // 512 x 512, see-through where there is nothing
    public static uint[] Picture(Storey s, RoomDefinition d, out byte[] attr, uint[] world = null)
    {
        var (_, at, px) = Paint(d, main => Tiles(s, i => main[i], (i, t) => main[i] = t, false)); attr = at;
        if (!s_floors.TryGetValue(s.Look, out var floor)) { var e = new RoomDefinition(); e.CopyLookFrom(d); e.Layout = RoomLayout.OneRoom; e.Floor2 = 14; for (int y = 0; y < 64; y += 16) for (int x = 0; x < 64; x += 16) e.Objects[0].Add(new RoomObject((RoomObjectId)0xc4, x, y, 3, 3)); s_floors[s.Look] = floor = Paint(e).Px; }
        const uint grass = 0xff4a9c4a; if (s.Lawn.Count > 0) { for (int i = 0; i < px.Length; i++) if (s.Lawn.Contains((i >> 12) * 64 + ((i & 511) >> 3))) px[i] = grass; foreach (var (sx, sy, w, h, x0, y0) in s.Stamps) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y0 + y) * 512 + x0 + x; if (s.Lawn.Contains((i >> 12) * 64 + ((i & 511) >> 3))) px[i] = Leaf(world[(sy + y) * 4096 + sx + x]); } }
        foreach (var (t, way) in s.Slant) for (int k = 0; k < 64; k++) { int x = k & 7, y = k >> 3; if (way switch { 0 => x + y < 7, 1 => x > y, 2 => x < y, _ => x + y > 7 }) px[(t / 64 * 8 + y) * 512 + t % 64 * 8 + x] = 0; }
        foreach (var (t, way) in s.Seam) for (int k = 0; k < 64; k++) { int x = k & 7, y = k >> 3, i = (t / 64 * 8 + y) * 512 + t % 64 * 8 + x; if (way switch { 0 => x + y > 8, 1 => x < y - 1, 2 => x > y + 1, _ => x + y < 6 }) px[i] = s.Lawn.Count > 0 ? grass : floor[i]; }
        return px;
    }
}
