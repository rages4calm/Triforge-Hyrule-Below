using System.Collections.Concurrent;
using Triforge.Api;

namespace HyruleBelow;

/// A storey for the game (its room definition, its tiles) and for the view (its picture, seen from the floors above).
/// Define and Read borrow the game; everything else in here is pure and may run on any thread.
internal static class StoreyDraw
{
    /// What the game drew of a room, and the graphics to turn it into a picture.
    public sealed class Drawn
    {
        public ushort[] Tiles;
        public byte[] Kinds;
        public ushort[] Graphics;
        public ushort[] Colors;
        public string Look;
        public ushort[] Floor;   // the same look's bare floor, for the slanted walls' inner half
    }

    private const uint Grass = 0xff4a9c4a;

    /// The four tiles of a burning torch: left upper, right upper, left lower, right lower. From the game's own data.
    private static ushort[] s_torch;
    private static readonly Dictionary<string, ushort[]> s_floors = new();
    private static readonly ConcurrentDictionary<string, uint[]> s_floorPictures = new();

    /// The room for the game: walls, columns, stairs, pots, chests, torches as the game's own objects.
    public static RoomDefinition Define(Storey s)
    {
        var d = LookOf(s.Look);
        d.Layout = RoomLayout.OneRoom;
        d.Tag1 = d.Tag2 = 0;
        d.LightsOut = false;
        d.Background = RoomBackground.Off;
        d.Effect = 0;
        d.Floor2 = 14;
        d.Bounds = new RoomArea(0, 0, 512, 512);
        var objects = d.Objects[0];
        void Put(int id, int x, int y, int size = 0) => objects.Add(new RoomObject((RoomObjectId)id, x, y, size >> 2, size & 3));

        BareFloor(d, 3);   // over the layout's own walls
        // the pits' rims, read in Tiles and never seen
        Put(0x27, 0, 0);
        Put(0x28, 4, 0);
        Put(0x29, 8, 0);
        Put(0x2a, 12, 0);
        Put(0x6a, 16, 0);
        Put(0x6b, 17, 0);

        foreach (var (family, id, x, y, size) in s.Pieces)
        {
            objects.Add(family switch
            {
                1 => new RoomObject((RoomObjectId)id, x, y, size >> 2, size & 3),
                2 => new RoomObject((RoomSingleObject)id, x, y),
                _ => new RoomObject((RoomSpecialObject)id, x, y),
            });
        }
        foreach (var (x, y) in s.Pots)
        {
            objects.Add(RoomObject.Pot(x, y));
        }
        foreach (var (x, y) in s.Chests)
        {
            objects.Add(RoomObject.Chest(x, y));
            d.Chests.Add(new RoomChest(ReceiptId.TwentyRupees));
        }
        foreach (var (x, y) in s.Torches)
        {
            d.Torches.Add(new RoomTorch(x, y, true));
        }
        return d;
    }

    /// A room of that look with nothing in it but floor.
    public static RoomDefinition Bare(string look)
    {
        var room = LookOf(look);
        room.Layout = RoomLayout.OneRoom;
        room.Tag1 = room.Tag2 = 0;
        room.LightsOut = false;
        room.Background = RoomBackground.Off;
        room.Effect = 0;
        room.Floor2 = 14;
        room.Bounds = new RoomArea(0, 0, 512, 512);
        BareFloor(room, 3);
        return room;
    }

    private static RoomDefinition LookOf(string look)
    {
        var d = new RoomDefinition();
        d.CopyLookFrom(Game.World.Rooms[(RoomId)Convert.ToInt32(look, 16)].Definition);
        return d;
    }

    private static void BareFloor(RoomDefinition d, int size)
    {
        for (int y = 0; y < 64; y += 16)
        {
            for (int x = 0; x < 64; x += 16)
            {
                d.Objects[0].Add(new RoomObject((RoomObjectId)0xc4, x, y, size, 3));
            }
        }
    }

    /// Lets the game draw the room away from the screen. Only on the game's own thread.
    public static Drawn Read(Storey s, RoomDefinition d)
    {
        s_torch ??= TorchTiles();
        var (tiles, kinds) = Engine.DrawRoom(d);
        var (graphics, colors) = Engine.Look(d);
        if (!s_floors.TryGetValue(s.Look, out var floor))
        {
            var bare = LookOf(s.Look);
            bare.Layout = RoomLayout.OneRoom;
            bare.Floor2 = 14;
            BareFloor(bare, 3);
            s_floors[s.Look] = floor = Engine.DrawRoom(bare).Tiles;
        }
        return new Drawn { Tiles = tiles, Kinds = kinds, Graphics = graphics, Colors = colors, Look = s.Look, Floor = floor };
    }

    // the game keeps a room object's tiles in one table; the burning torch's four begin at 0xECA (column by column)
    private static ushort[] TorchTiles()
    {
        var table = Game.Data.Assets.Get("kPredefinedTileData");
        ushort Word(int n) => BitConverter.ToUInt16(table, 0xECA + n * 2);
        return [Word(0), Word(2), Word(1), Word(3)];
    }

    /// Tiles the view draws instead of the game: the slanted walls' two edges, a garden.
    public static bool Own(Storey s, int tile) => s.Slant.ContainsKey(tile) || s.Seam.ContainsKey(tile) || s.Lawn.Contains(tile);

    /// The tiles the game drew, finished: the pits' rims, and nothing where there is open air.
    public static void Tiles(Storey s, Func<int, ushort> get, Action<int, ushort> set, bool cut = true)
    {
        var rim = new ushort[18];
        for (int i = 0; i < 18; i++)
        {
            rim[i] = get(i);
        }
        bool Open(int x, int y) => s.At(x, y) is Storey.Pit or Storey.Air;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                int i = y * 64 + x;
                byte cell = s.M[i];
                if (cell is Storey.Air or Storey.Pit || cut && Own(s, i))
                {
                    set(i, Machine.NoTile);
                    continue;
                }
                if (cell != Storey.Floor)
                {
                    continue;
                }
                bool n = Open(x, y - 1), u = Open(x, y + 1), w = Open(x - 1, y), e = Open(x + 1, y);
                int r = n && w ? 8 : n && e ? 10 : u && w ? 12 : u && e ? 14 : u ? 1 : n ? 5 : e ? 16 : w ? 17
                    : Open(x + 1, y + 1) ? 0 : Open(x - 1, y + 1) ? 2 : Open(x + 1, y - 1) ? 4 : Open(x - 1, y - 1) ? 6 : -1;
                if (r >= 0)
                {
                    set(i, rim[r]);
                }
            }
        }
    }

    /// The storey's picture: 512 x 512 pixels, see-through where there is nothing. world: the land's picture (4096 wide),
    /// a garden's trees and hedges are cut from it. garden: with what grows here, else the bare stone.
    public static uint[] Picture(Storey s, Drawn drawn, uint[] world, bool garden)
    {
        var tiles = (ushort[])drawn.Tiles.Clone();
        Tiles(s, i => tiles[i], (i, t) => tiles[i] = t, false);
        var px = Paint(tiles, drawn);
        var floor = s_floorPictures.GetOrAdd(drawn.Look, _ => Paint(drawn.Floor, drawn));
        bool grown = garden && s.Lawn.Count > 0;
        if (grown)
        {
            Plant(s, px, world);
        }
        foreach (var (tile, way) in s.Slant)
        {
            Corner(tile, (x, y) => way switch { 0 => x + y < 7, 1 => x > y, 2 => x < y, _ => x + y > 7 }, i => px[i] = 0);
        }
        foreach (var (tile, way) in s.Seam)
        {
            Corner(tile, (x, y) => way switch { 0 => x + y > 8, 1 => x < y - 1, 2 => x > y + 1, _ => x + y < 6 }, i => px[i] = grown ? Grass : floor[i]);
        }
        Torches(s, drawn, px);
        return px;
    }

    private static void Corner(int tile, Func<int, int, bool> inside, Action<int> set)
    {
        for (int k = 0; k < 64; k++)
        {
            int x = k & 7, y = k >> 3;
            if (inside(x, y))
            {
                set((tile / 64 * 8 + y) * 512 + tile % 64 * 8 + x);
            }
        }
    }

    private static void Plant(Storey s, uint[] px, uint[] world)
    {
        var lawn = new bool[4096];
        foreach (int t in s.Lawn)
        {
            lawn[t] = true;
        }
        bool Lawn(int i) => lawn[(i >> 12) * 64 + ((i & 511) >> 3)];
        for (int i = 0; i < px.Length; i++)
        {
            if (Lawn(i))
            {
                px[i] = Grass;
            }
        }
        foreach (var (sx, sy, w, h, x0, y0) in s.Stamps)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = (y0 + y) * 512 + x0 + x;
                    if (Lawn(i))
                    {
                        px[i] = Leaf(world[(sy + y) * 4096 + sx + x]);
                    }
                }
            }
        }
    }

    // the garden's golden bushes: the HD light effect takes such a gold for a flame, so here they are a paler gold
    private static uint Leaf(uint c)   // (colours here: 0xAABBGGRR)
    {
        int r = (int)(c & 255), g = (int)(c >> 8 & 255), b = (int)(c >> 16 & 255);
        if (!(r >= 150 && g * 10 >= r * 3 && g * 100 <= r * 92 && b * 10 <= r * 4))
        {
            return c;
        }
        r = Math.Min(255, r + 8);
        return c & 0xff000000 | (uint)r | (uint)(g + (r - g) * 55 / 100) << 8 | (uint)(r * 43 / 100) << 16;
    }

    // the torches stand in the picture too: they stay where they are while only this picture shows (on the stairs, in a fall)
    private static void Torches(Storey s, Drawn drawn, uint[] px)
    {
        if (s.Torches.Count == 0)
        {
            return;
        }
        var tile = new uint[64];
        foreach (var (x, y) in s.Torches)
        {
            for (int k = 0; k < 4; k++)
            {
                Array.Clear(tile);
                Engine.Tile(drawn.Graphics, drawn.Colors, s_torch[k], tile);
                for (int i = 0; i < 64; i++)
                {
                    if (tile[i] >> 24 != 0)
                    {
                        px[((y + k / 2) * 8 + i / 8) * 512 + (x + k % 2) * 8 + i % 8] = tile[i];
                    }
                }
            }
        }
    }

    private static uint[] Paint(ushort[] tiles, Drawn drawn)
    {
        var px = new uint[512 * 512];
        var tile = new uint[64];
        for (int t = 0; t < 4096; t++)
        {
            if ((tiles[t] & 0x3ff) == Machine.NoTile)
            {
                continue;
            }
            Array.Clear(tile);
            Engine.Tile(drawn.Graphics, drawn.Colors, tiles[t], tile);
            for (int y = 0; y < 8; y++)
            {
                Array.Copy(tile, y * 8, px, (t / 64 * 8 + y) * 512 + t % 64 * 8, 8);
            }
        }
        return px;
    }
}
