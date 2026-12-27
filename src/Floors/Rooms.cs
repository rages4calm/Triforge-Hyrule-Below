using Triforge.Api;

namespace HyruleBelow;

/// Every floor has a room number of its own, in a bank of rooms the game does not use. A new tower uses the same rooms.
internal static class Rooms
{
    /// The rooms 0x3411 .. 0x34EF.
    public const int Bank = 0x34;

    /// How many floors there are: the courtyard (0) and 1 to 100.
    public const int Count = 101;

    // like the black fields of a chessboard: no two of our rooms lie side by side (the game looks at a room's neighbours),
    // and without the numbers whose low byte the game's own code treats in a special way
    private static readonly int[] s_numbers = Enumerable.Range(0x10, 0xE0)
        .Where(n => (n & 15) != 0 && ((n >> 4) + n) % 2 == 0 && n is not (0x1B or 0x3F or 0xCE))
        .Take(Count).ToArray();

    private static readonly int[] s_floors = Enumerable.Range(0, 256).Select(n => Array.IndexOf(s_numbers, n)).ToArray();

    public static RoomId Of(int floor) => (RoomId)(Bank << 8 | s_numbers[floor]);

    /// The floor a room belongs to; -1: not one of ours.
    public static int FloorOf(int room) => room >> 8 == Bank ? s_floors[room & 255] : -1;
}
