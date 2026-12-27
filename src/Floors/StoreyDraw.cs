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

    /// Tiles the view draws instead of the game: the slanted walls' two edges, the ends of a wall's front, the wall beside the stairs, a garden, squares that come and go.
    public static bool Own(Storey s, int tile) => s.Slant.ContainsKey(tile) || s.Seam.ContainsKey(tile) || s.Ends.ContainsKey(tile) || s.Well.Wall.Contains(tile) || s.Lawn.Contains(tile) || s.Loose.Contains(tile) || s.Kind[tile] is Storey.Belt or Storey.Frozen;

    /// All tiles that only the view draws: those, and the stairwells behind the wall.
    public static IEnumerable<int> Ours(Storey s) => Enumerable.Range(0, 4096).Where(i => Own(s, i) || s.Well.Roof.Contains(i));

    /// The tiles the game drew, finished: the pits' rims, and nothing where there is open air.
    public static void Tiles(Storey s, Func<int, ushort> get, Action<int, ushort> set, bool cut = true)
    {
        var rim = Rims(get);
        for (int i = 0; i < 4096; i++)
        {
            if (cut && Own(s, i))
            {
                set(i, Machine.NoTile);
            }
            else if (Changed(s, s.M, i, rim) is { } tile)
            {
                set(i, tile);
            }
        }
    }

    // the pits' rims, which the room has in its first tiles
    private static ushort[] Rims(Func<int, ushort> get)
    {
        var rim = new ushort[18];
        for (int i = 0; i < 18; i++)
        {
            rim[i] = get(i);
        }
        return rim;
    }

    // what is drawn there and not the game's own tile: nothing where there is no floor, a rim where the floor ends
    private static ushort? Changed(Storey s, byte[] m, int i, ushort[] rim)
    {
        byte cell = m[i];
        if (cell is Storey.Air or Storey.Pit)
        {
            return Machine.NoTile;
        }
        if (cell != Storey.Floor)
        {
            return null;
        }
        int x = i & 63, y = i >> 6;
        bool Open(int px, int py) => (uint)px > 63 || (uint)py > 63 || m[py * 64 + px] is Storey.Pit or Storey.Air;
        bool n = Open(x, y - 1), u = Open(x, y + 1), w = Open(x - 1, y), e = Open(x + 1, y);
        int r = n && w ? 8 : n && e ? 10 : u && w ? 12 : u && e ? 14 : u ? 1 : n ? 5 : e ? 16 : w ? 17
            : Open(x + 1, y + 1) ? 0 : Open(x - 1, y + 1) ? 2 : Open(x + 1, y - 1) ? 4 : Open(x - 1, y - 1) ? 6 : -1;
        return r >= 0 ? rim[r] : null;
    }

    /// Some tiles of the storey's picture again, as its map is now (a square fell, a square came back). Only tiles without
    /// slanted walls, torches or trees: the ones of Storey.Loose. A square is always drawn whole: tiles gets what it needs.
    public static void Patch(Storey s, Drawn drawn, uint[] px, HashSet<int> tiles)
    {
        var squares = s.Squares.Where(q => s.TilesOf(q.X, q.Y).Any(tiles.Contains)).ToArray();
        foreach (var (x, y) in squares)
        {
            tiles.UnionWith(s.TilesOf(x, y));
        }
        var rim = Rims(i => drawn.Tiles[i]);
        var tile = new uint[64];
        foreach (int t in tiles)
        {
            Array.Clear(tile);
            ushort word = Changed(s, s.M, t, rim) ?? drawn.Tiles[t];
            if ((word & 0x3ff) != Machine.NoTile)
            {
                Engine.Tile(drawn.Graphics, drawn.Colors, word, tile);
            }
            for (int y = 0; y < 8; y++)
            {
                Array.Copy(tile, y * 8, px, (t / 64 * 8 + y) * 512 + t % 64 * 8, 8);
            }
        }
        foreach (var (x, y) in squares)
        {
            TrickArt.Dress(s, s.M, px, x, y);
        }
        TrickArt.Stars(s, px, tiles);
    }

    /// The storey's picture: 512 x 512 pixels, see-through where there is nothing. map: another state of its plan. world: the land's picture (4096 wide),
    /// a garden's trees and hedges are cut from it. garden: with what grows here, else the bare stone.
    public static uint[] Picture(Storey s, Drawn drawn, uint[] world, bool garden, byte[] map = null)
    {
        map ??= s.M;
        var tiles = (ushort[])drawn.Tiles.Clone();
        var rim = Rims(i => drawn.Tiles[i]);
        for (int i = 0; i < 4096; i++)
        {
            tiles[i] = Changed(s, map, i, rim) ?? tiles[i];
        }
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
        Ends(s, px);
        s.Well.Paint(px);
        Torches(s, drawn, px);
        foreach (var (x, y) in s.Squares)
        {
            TrickArt.Dress(s, map, px, x, y);
        }
        TrickArt.Stars(s, px);
        TrickArt.BlocksAtFirst(s, px);
        TrickArt.Belts(s, px);
        TrickArt.Ice(s, px);
        return px;
    }

    // where a wall ends in the open it gets the outer line of the hall's other walls (their outermost pixels), mitred with
    // the one it comes from: the building's outline goes on in one piece
    private static void Ends(Storey s, uint[] px)
    {
        const int Line = 4;
        foreach (var (tile, way) in s.Ends)
        {
            int id = way switch { 0 => 0x61, 1 => 0x62, 2 => 0x01, _ => 0x02 };
            int side = s.Pieces.FindIndex(p => p.Family == 1 && p.Id == id);
            if (side < 0)
            {
                continue;
            }
            // the wall's ridge: at the end of this row of tiles where nothing of it goes on
            var wall = s.Pieces[side];
            int x0 = tile % Storey.N, y0 = tile / Storey.N, along = way < 2 ? Storey.N : 1;
            bool first = !s.Ends.ContainsKey(tile - along) && Outside(tile - along), last = !s.Ends.ContainsKey(tile + along) && Outside(tile + along);
            for (int n = 0; n < 8; n++)
            {
                for (int k = 0; k < Line; k++)
                {
                    if (first && n < k || last && 7 - n < k)
                    {
                        continue;
                    }
                    int deep = way is 0 or 2 ? k : 31 - k, at = way is 0 or 2 ? k : 7 - k;
                    int from = way < 2 ? (wall.Y * 8 + n) * 512 + wall.X * 8 + deep : (wall.Y * 8 + deep) * 512 + wall.X * 8 + n;
                    int to = way < 2 ? (y0 * 8 + n) * 512 + x0 * 8 + at : (y0 * 8 + at) * 512 + x0 * 8 + n;
                    px[to] = px[from];
                }
            }
        }
        bool Outside(int t) => t is < 0 or >= Storey.N * Storey.N || s.M[t] is Storey.Air or Storey.Wall;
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

    /// The burning torch of this look, 16 x 16: for lamps a boss has of his own.
    public static uint[] Torch(Drawn drawn)
    {
        var px = new uint[256];
        var tile = new uint[64];
        for (int k = 0; k < 4; k++)
        {
            Array.Clear(tile);
            Engine.Tile(drawn.Graphics, drawn.Colors, s_torch[k], tile);
            for (int i = 0; i < 64; i++)
            {
                px[(k / 2 * 8 + i / 8) * 16 + k % 2 * 8 + i % 8] = tile[i];
            }
        }
        return px;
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
