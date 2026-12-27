using Triforge.Api;

namespace HyruleBelow;

/// Open Dungeons (2.0.17) cuts the number of the room behind stairs and pits to its last nine bits when a frame starts, to get
/// from its own copies back to the game's rooms: 0x3415, floor 2, became 0x15 in Turtle Rock. It listens from the moment it
/// is loaded, the tower only from the first floor on, so the tower comes after it and before the game reads the number.
/// In a fall it also moves Link and the camera up or down to where the other room lies: then he never landed.
internal static class RoomNumbers
{
    private const int Edges = 0x600;   // how far the camera may go up and down: four words

    private static ushort _now, _second, _before, _linkY, _cameraY;
    private static readonly ushort[] s_edges = new ushort[4];

    /// At the end of a frame: these are right.
    public static void Keep()
    {
        var m = Game.Memory;
        (_now, _second, _before) = (m.dungeon_room_index, m.dungeon_room_index2, m.dungeon_room_index_prev);
        (_linkY, _cameraY) = (m.link_y_coord, m.BG2VOFS_copy2);
        for (int i = 0; i < 4; i++)
        {
            s_edges[i] = m.Word(Edges + 2 * i);
        }
    }

    /// At the start of the next one: a floor's number that lost its bank gets it back. Every other change stays.
    public static void Restore()
    {
        var m = Game.Memory;
        if (m.player_is_indoors == 0 || Game.World.Module != GameModule.Dungeon || !Lost(_now, m.dungeon_room_index))
        {
            return;
        }
        (m.dungeon_room_index, m.dungeon_room_index2, m.dungeon_room_index_prev) = (_now, _second, _before);
        (m.link_y_coord, m.BG2VOFS_copy2) = (_linkY, _cameraY);
        for (int i = 0; i < 4; i++)
        {
            m.SetWord(Edges + 2 * i, s_edges[i]);
        }
    }

    private static bool Lost(int was, int now) => was >> 8 == Rooms.Bank && now >> 8 != Rooms.Bank;
}
