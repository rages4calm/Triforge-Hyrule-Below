using Triforge.Api;

namespace HyruleBelow;

/// Floor 0, the courtyard: PLACEHOLDER. A bare walkable field before the castle's door; what is seen is the land itself
/// at the game's own size. The real one (which tile is a wall, a hedge, water) replaces the inside of this file.
internal static class Yard
{
    /// The castle's front garden: this room's left upper corner lies at the world's pixel (1792, 1664), the tower's rooms
    /// at (1792, 1474).
    public const int OffX = 0;
    public const int OffY = 190;

    /// Where he lands after the great fall, in room pixels.
    public static readonly (int X, int Y) Landing = (240, 376);

    /// Before the castle's door.
    public static readonly (int X, int Y) Door = (248, 168);

    public static Storey Make()
    {
        var yard = new Storey { Name = "courtyard", Look = "61", Up = (30, 16), Down = (30, 16) };
        yard.Open(8, 20, 48, 36);
        for (int y = 20; y < 56; y++)
        {
            for (int x = 8; x < 56; x++)
            {
                yard.M[y * 64 + x] = Storey.Floor;
            }
        }
        return yard;
    }

    /// The room for the game: nothing of it is seen.
    public static RoomDefinition Room() => StoreyDraw.Bare("61");

    /// What a tile does for Link.
    public static TileBehavior Kind(Storey yard, int tile) => yard.M[tile] == Storey.Floor ? TileBehavior.Floor : TileBehavior.Solid;
}
