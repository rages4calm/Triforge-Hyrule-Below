using Triforge.Api;

namespace HyruleBelow;

/// The haunted furniture's pictures: pot, bush and stone cut out of the player's own game as they are needed, and the ghost
/// of a pot made of this floor's own.
internal static class HauntedArt
{
    private static readonly Dictionary<string, Pic> s_kept = new();

    private static uint C(int r, int g, int b) => 0xff000000 | (uint)b << 16 | (uint)g << 8 | (uint)r;

    private static Pic Kept(string name, Func<Pic> make) => s_kept.TryGetValue(name, out var pic) ? pic : s_kept[name] = make();

    public static Pic Of(Furnishing what, string look) => what switch { Furnishing.Pot => Pot(look), Furnishing.Bush => Bush, _ => Stone };

    /// A pot as this floor's look has it, without the plate it stands on.
    public static Pic Pot(string look) => Kept("pot" + look, () =>
    {
        var room = StoreyDraw.Bare(look);
        room.Objects[0].Add(RoomObject.Pot(20, 20));
        var px = (uint[])Game.Graphics.RoomDrawing(room).Picture(20, 20, 2, 2).GetPixels().Clone();
        uint line = px[0];
        Flood(px, [17, 30, 225, 238], c => c != line);
        for (int i = 0; i < 16; i++)
        {
            px[i] = px[240 + i] = px[i * 16] = px[i * 16 + 15] = 0;
        }
        return new Pic(16, 16, px);
    });

    public static Pic Bush => Kept("bush", () =>
    {
        var px = (uint[])Game.Graphics.TilePixels(AreaId.LinksHouse, 0x36).Clone();
        uint ground = px[0];
        for (int i = 0; i < 16; i++)
        {
            Flood(px, [i, 240 + i, i * 16, i * 16 + 15], c => c == ground);
        }
        return new Pic(16, 16, px);
    });

    public static Pic Stone => Kept("stone", () =>
    {
        var px = (uint[])Game.Graphics.TilePixels(AreaId.LinksHouse, 0x20f).Clone();
        Flood(px, [0, 15, 240, 255], Green);
        return new Pic(16, 16, px);

        // (the meadow and the stone's shadow on it)
        static bool Green(uint c) => (c >> 8 & 255) > (c & 255) + 16 && (c >> 8 & 255) > (c >> 16 & 255) + 40;
    });

    // takes away what is joined to these places and looks like the ground
    private static void Flood(uint[] px, int[] from, Func<uint, bool> ground)
    {
        var next = new Stack<int>(from);
        while (next.TryPop(out int at))
        {
            if (px[at] == 0 || !ground(px[at]))
            {
                continue;
            }
            px[at] = 0;
            if (at % 16 > 0) next.Push(at - 1);
            if (at % 16 < 15) next.Push(at + 1);
            if (at >= 16) next.Push(at - 16);
            if (at < 240) next.Push(at + 16);
        }
    }

    // ---- him

    public enum Face { Plain, Cross, Startled, Shut }

    public const int Wide = 20, High = 23, Parts = 4;

    // which of his four missing pieces a place of the pot belongs to; 0: that one he still has
    private static int PieceAt(int x, int y)
    {
        int zig = (x * 7 + y * 5) % 3 - 1;
        return y + zig < 5 ? x < 8 ? 1 : 2 : y + zig > 9 ? x < 8 ? 3 : 4 : 0;
    }

    private static readonly uint[] s_pale = [C(38, 46, 96), C(84, 110, 190), C(142, 178, 236), C(206, 230, 255), C(246, 252, 255)];

    private static int Light(uint c) => (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8);

    private static bool Has(int piece, int have, int need) => piece == 0 || piece * need <= have * Parts;

    /// The ghost of a pot: so many of the pieces he needs are back; beat 0 to 3 moves what he has instead of legs.
    public static Pic Him(string look, int have, int need, Face face, int beat) => Kept($"him{look}{have}/{need}{face}{beat}", () =>
    {
        var pot = Pot(look).Px;
        var pad = new GardenArt.Pad(Wide, High);
        for (int i = 0; i < 256; i++)
        {
            int x = i % 16, y = i / 16;
            if (pot[i] == 0)
            {
                continue;
            }
            if (Has(PieceAt(x, y), have, need))
            {
                pad.Px[(y + 1) * Wide + x + 2] = s_pale[Math.Min(4, Light(pot[i]) / 42)];
            }
            else if ((x + y) % 2 == 0 && IsEdge(pot, x, y))
            {
                pad.Px[(y + 1) * Wide + x + 2] = s_pale[1];   // (what is missing: only its outline)
            }
        }
        // a wisp from his foot down, to and fro
        for (int y = 0; y < 9; y++)
        {
            float half = 4.2f - y * .42f, mid = 9.5f + 1.9f * MathF.Sin(beat * MathF.PI / 2 + y * .75f) * y / 8;
            for (int x = 0; x < Wide; x++)
            {
                float off = Math.Abs(x + .5f - mid - .5f);
                int at = (y + 13) * Wide + x;
                if (off < half && pad.Px[at] == 0)
                {
                    pad.Px[at] = off > half - 1 ? s_pale[1] : y < 4 ? s_pale[2] : s_pale[3];
                }
            }
        }
        var ink = C(16, 16, 40);
        var (left, right) = (6, 11);
        foreach (int x in new[] { left, right })
        {
            switch (face)
            {
                case Face.Shut:
                    pad.Box(x, 9, 3, 1, ink);
                    break;
                case Face.Startled:
                    pad.Box(x, 6, 3, 4, ink).Box(x + 1, 7, 1, 2, s_pale[4]);
                    break;
                case Face.Cross:
                    pad.Box(x, 7, 3, 3, ink).Box(x + (x == left ? 0 : 2), 7, 1, 1, s_pale[2]).Box(x + 1, 8, 1, 1, C(255, 120, 96));
                    break;
                default:
                    pad.Box(x, 7, 3, 3, ink).Box(x + 1, 7, 1, 1, s_pale[4]);
                    break;
            }
        }
        if (face == Face.Startled)
        {
            pad.Box(9, 11, 2, 2, ink);
        }
        return new Pic(Wide, High, pad.Px);
    });

    private static bool IsEdge(uint[] px, int x, int y) => x == 0 || y == 0 || x == 15 || y == 15 || px[y * 16 + x - 1] == 0 || px[y * 16 + x + 1] == 0 || px[y * 16 - 16 + x] == 0 || px[y * 16 + 16 + x] == 0;

    /// What is left of him on the floor: the pieces he has not got back yet.
    public static Pic Shards(string look, int have, int need) => Kept($"shards{look}{have}/{need}", () =>
    {
        var pot = Pot(look).Px;
        var px = new uint[256];
        // each piece a little way off its place, flat on the floor
        (int X, int Y)[] off = [(0, 0), (-1, 4), (2, 6), (-2, 2), (3, 1)];
        for (int i = 0; i < 256; i++)
        {
            int x = i % 16, y = i / 16, piece = PieceAt(x, y);
            if (pot[i] == 0 || piece == 0 || Has(piece, have, need))
            {
                continue;
            }
            int to = (y + off[piece].Y) * 16 + x + off[piece].X;
            if (x + off[piece].X is >= 0 and < 16 && to < 256)
            {
                px[to] = pot[i];
            }
        }
        return new Pic(16, 16, px);
    });

    /// He himself, glued, asleep.
    public static Pic Whole(string look) => Kept("whole" + look, () =>
    {
        var pad = new GardenArt.Pad(16, 16);
        Pot(look).Px.CopyTo(pad.Px, 0);
        uint ink = C(24, 16, 20), cloth = C(248, 240, 220), edge = C(200, 176, 140);
        pad.Box(4, 7, 3, 1, ink).Box(9, 7, 3, 1, ink);
        // (a plaster, and one more)
        pad.Box(4, 9, 5, 2, cloth).Box(5, 9, 1, 2, edge).Box(7, 9, 1, 2, edge).Box(9, 2, 2, 4, cloth).Box(9, 3, 2, 1, edge);
        return new Pic(16, 16, pad.Px);
    });
}
