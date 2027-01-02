using System.Buffers.Binary;
using Triforge.Api;

namespace HyruleBelow;

/// Floor 0, the courtyard: the castle's own front garden, closed all round by its walls, with the way in at the top.
/// Nothing of it is drawn by the room: what is seen is the land itself, at the game's own size and sharpness (TowerView's
/// near ground). What each tile is for Link, and what of the picture lies over him, is read from the player's own game.
internal static class Yard
{
    /// This room's left upper corner lies on the land at (1792, 1664), the tower's rooms at (1792, 1474).
    public const int OffX = 0, OffY = 190;

    /// Where he lands after the great fall: on the path, in the middle of the garden (his body's left upper corner, room pixels).
    public static readonly (int X, int Y) Landing = (248, 360);

    /// Where he steps out of the castle's door; at this place he looks at the door from right before it.
    public static readonly (int X, int Y) Door = (248, 152);

    /// His feet's middle in the dark of the door, two steps further in: from there on he is not seen.
    public static readonly (int X, int Y) Dark = (256, 152);

    /// Where his sword sticks in the path: the middle of its point.
    public static readonly (int X, int Y) Sword = (256, 330);

    // the garden in the game's own map: the big area of the castle, 64 x 64 blocks of 16 pixels, ours from this block on
    private const AreaId Castle = (AreaId)0x1B;
    private const int BlockX = 16, BlockY = 8;

    // south of this row is the gatehouse with the shut gate: it is no way out
    private const int GateRow = 58;

    private const int OverLink = 0x2000;   // the bit of a tile's word: it is drawn over him

    private static byte[] s_kinds;         // 4096 tiles
    private static bool[] s_over;          // 512 x 512 pixels: this one lies over him

    public static Storey Make()
    {
        Read();
        var yard = new Storey { Name = "courtyard", Look = "61", Up = (30, 17), Down = (30, 17) };
        for (int tile = 0; tile < 4096; tile++)
        {
            yard.M[tile] = IsFree(tile) ? Storey.Floor : Storey.Wall;
        }
        return yard;
    }

    /// The room for the game: nothing of it is seen.
    public static RoomDefinition Room() => StoreyDraw.Bare("61");

    /// What a tile does for Link: the castle's steps, floor, or a wall.
    public static TileBehavior Kind(Storey yard, int tile)
    {
        Read();
        return (TileBehavior)s_kinds[tile];
    }

    /// Can he set his feet on it?
    public static bool IsFree(int tile)
    {
        Read();
        return s_kinds[tile] != (byte)TileBehavior.Solid;
    }

    /// What hides him in the real garden hides him here: tree tops, the castle's eaves, the small roofs. Cut out of the
    /// finished picture, so the hour and the shadows are on it too. (After Scene.Render, before Scene.Draw.)
    public static void Cover(Scene scene, Floor yard)
    {
        if (Crew.IsMany)
        {
            for (int k = 0; k < Crew.Count; k++)
            {
                Cover(scene, yard, Crew.All[k].X - yard.ToWorldX(0), Crew.All[k].Y - yard.ToWorldY(0));
            }
            return;
        }
        var (lx, ly) = yard.LinkAt;
        Cover(scene, yard, lx, ly);
    }

    private static void Cover(Scene scene, Floor yard, int lx, int ly)
    {
        const int wide = 48, high = 56;
        (lx, ly) = (lx - 16, ly - 20);
        uint[] cut = null;
        int left = (int)MathF.Round(lx + OffX - (scene.View.CamX - 128)) - Scene.Left;
        int top = (int)MathF.Round(ly + OffY - (scene.View.CamY - 112)) - Scene.Top;
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                int rx = lx + x, ry = ly + y;
                if ((uint)rx >= 512 || (uint)ry >= 512 || !s_over[ry * 512 + rx] || (uint)(left + x) >= Scene.Width || (uint)(top + y) >= Scene.Height)
                {
                    continue;
                }
                cut ??= new uint[wide * high];
                cut[y * wide + x] = scene.Pixels[(top + y) * Scene.Width + left + x] | 0xff000000;
            }
        }
        if (cut != null)
        {
            Game.Graphics.DrawWorldInFront(new ModImage(wide, high, cut), 0, yard.ToWorldX(lx), yard.ToWorldY(ly), 3);
        }
    }

    // ---- the game's own map of the place

    private static void Read()
    {
        if (s_kinds != null)
        {
            return;
        }
        var map = Game.World.Overworld.GameAreaMap(Castle);
        var words = Game.Data.Assets.Get("kMap16ToMap8");
        var kinds = new byte[4096];
        var over = new bool[512 * 512];
        var looks = new Dictionary<int, uint[]>();
        for (int tile = 0; tile < 4096; tile++)
        {
            int x = tile & 63, y = tile >> 6, part = (y & 1) * 2 + (x & 1);
            int block = map[BlockY + (y >> 1), BlockX + (x >> 1)];
            kinds[tile] = y >= GateRow ? (byte)TileBehavior.Solid : Kind(Game.World.Overworld.Map16Behaviors(block)[part]);
            if ((BinaryPrimitives.ReadUInt16LittleEndian(words.AsSpan((block & 0xfff) * 8 + part * 2)) & OverLink) == 0)
            {
                continue;
            }
            if (!looks.TryGetValue(block, out var look))
            {
                looks[block] = look = Game.Graphics.TilePixels(Castle, block);
            }
            for (int k = 0; k < 64; k++)
            {
                int px = k & 7, py = k >> 3;
                over[(y * 8 + py) * 512 + x * 8 + px] = look[((y & 1) * 8 + py) * 16 + (x & 1) * 8 + px] >> 24 != 0;
            }
        }
        Shut(kinds);
        (s_kinds, s_over) = (kinds, over);
    }

    // floor, short and high grass are floor (the high grass would be drawn over his feet with outdoor tiles the room does
    // not have), the steps stay steps; hedges, bushes, trees, walls, fences are walls
    private static byte Kind(int behavior) => behavior switch
    {
        0x00 or 0x48 or 0x40 => (byte)TileBehavior.Floor,
        0x22 => 0x22,
        _ => (byte)TileBehavior.Solid,
    };

    // whatever he cannot walk to from where he lands becomes a wall: no gap to get stuck in, nothing outside of the garden
    private static void Shut(byte[] kinds)
    {
        var reached = new bool[4096];
        var open = new Queue<int>();
        bool Free(int x, int y) => (uint)x < 64 && (uint)y < 64 && kinds[y * 64 + x] != (byte)TileBehavior.Solid;
        bool Stands(int x, int y) => Free(x, y) && Free(x + 1, y) && Free(x, y + 1) && Free(x + 1, y + 1);
        var seen = new bool[4096];
        void Go(int x, int y)
        {
            if (!Stands(x, y) || seen[y * 64 + x])
            {
                return;
            }
            seen[y * 64 + x] = true;
            open.Enqueue(y * 64 + x);
            reached[y * 64 + x] = reached[y * 64 + x + 1] = reached[y * 64 + x + 64] = reached[y * 64 + x + 65] = true;
        }
        Go(Landing.X / 8, (Landing.Y + 8) / 8);
        while (open.TryDequeue(out int tile))
        {
            int x = tile & 63, y = tile >> 6;
            Go(x - 1, y);
            Go(x + 1, y);
            Go(x, y - 1);
            Go(x, y + 1);
        }
        for (int tile = 0; tile < 4096; tile++)
        {
            if (!reached[tile])
            {
                kinds[tile] = (byte)TileBehavior.Solid;
            }
        }
    }
}
