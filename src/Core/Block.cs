namespace HyruleBelow;

/// A game file's own block, the 0x500 bytes the game saves: hearts, items, story, rooms. And where it is kept: in the
/// console's memory while the file is played, and twice in the save memory (that is what sram.dat holds).
internal static class Block
{
    public const int Size = 0x500;

    private const int Playing = 0xF000;     // the block of the file that is played, in the console's memory
    private const int Backup = 0xF00;       // from a file's place in the save memory to its second copy
    private const int WorldEnd = 0x340;     // below: what happened in the rooms and areas of the adventure
    private const int Items = 0x340, ItemsEnd = 0x38A;
    private const int Hearts = 0x36C, Health = 0x36D, Abilities = 0x379;
    private const int Step = 0x3C5, StartingPoint = 0x3C8, DarkWorld = 0x3CA, Follower = 0x3CC;
    private const int Named = 0x3E5, Mark = 0x408, Checksum = 0x4FE;
    private const int MarkSign = 0x4248;    // "HB", and after it the tower's number: bytes the game never uses
    private const int Moment = Mark + 6;    // (never used by the game either)

    // ---- where it is

    public static byte[] OfGame()
    {
        var block = new byte[Size];
        ReadGame(block);
        return block;
    }

    public static void ReadGame(byte[] into) => Array.Copy(Game.Memory.g_ram, Playing, into, 0, Size);

    public static void ToGame(byte[] block) => block.CopyTo(Game.Memory.g_ram, Playing);

    /// The frame of the climb that the game's memory stands at. A save state brings its own.
    public static uint MomentOfGame
    {
        get => BitConverter.ToUInt32(Game.Memory.g_ram, Playing + Moment);
        set => BitConverter.TryWriteBytes(Game.Memory.g_ram.AsSpan(Playing + Moment, 4), value);
    }

    /// The block of a file (1 to 3) in a save memory; the second copy when only that one is whole. Null: no save memory.
    public static byte[] OfSlot(byte[] save, int file)
    {
        if (save == null)
        {
            return null;
        }
        int at = (file - 1) * Size;
        var block = save.AsSpan(at, Size).ToArray();
        if (Word(block, Checksum) != SumOf(block))
        {
            var second = save.AsSpan(at + Backup, Size).ToArray();
            if (Word(second, Checksum) == SumOf(second))
            {
                return second;
            }
        }
        return block;
    }

    /// Both copies, with the checksum the game looks at: a file with a wrong one is erased by the file select.
    public static void ToSlot(byte[] save, int file, byte[] block)
    {
        SetWord(block, Checksum, SumOf(block));
        block.CopyTo(save, (file - 1) * Size);
        block.CopyTo(save, (file - 1) * Size + Backup);
    }

    private static int SumOf(byte[] block)
    {
        int sum = 0x5A5A;
        for (int i = 0; i < Checksum; i += 2)
        {
            sum -= Word(block, i);
        }
        return sum & 0xFFFF;
    }

    // ---- as text, for the climb

    public static string ToText(byte[] block) => Convert.ToBase64String(block);

    /// Null when it is not a whole block.
    public static byte[] FromText(string text)
    {
        var block = new byte[Size];
        return !string.IsNullOrEmpty(text) && Convert.TryFromBase64String(text, block, out int got) && got == Size ? block : null;
    }

    // ---- what is in it

    /// There is a named game in it.
    public static bool IsUsed(byte[] block) => block != null && Word(block, Named) == 0x55AA;

    /// The number of the tower this file belongs to; 0: none, a normal adventure.
    public static uint MarkOf(byte[] block) => Word(block, Mark) == MarkSign ? (uint)(Word(block, Mark + 2) | Word(block, Mark + 4) << 16) : 0;

    /// 0 takes the mark away.
    public static void SetMark(byte[] block, uint id)
    {
        SetWord(block, Mark, id == 0 ? 0 : MarkSign);
        SetWord(block, Mark + 2, (int)(id & 0xFFFF));
        SetWord(block, Mark + 4, (int)(id >> 16));
    }

    /// A number for the whole block: another block, another number.
    public static uint Print(byte[] block)
    {
        uint hash = 2166136261;
        foreach (byte b in block)
        {
            hash = unchecked((hash ^ b) * 16777619);
        }
        return hash;
    }

    /// The same rooms and areas were seen and changed in both.
    public static bool SameWorld(byte[] a, byte[] b) => a.AsSpan(0, WorldEnd).SequenceEqual(b.AsSpan(0, WorldEnd));

    public static void TakeWorld(byte[] from, byte[] into) => Array.Copy(from, into, WorldEnd);

    /// What every new file of the game begins with, whatever another mod gives new files: three hearts, no sword, no items.
    public static void EmptyHands(byte[] block)
    {
        Array.Clear(block, Items, ItemsEnd - Items);
        block[Hearts] = block[Health] = 0x18;
        block[Abilities] = 0xF8;
    }

    /// What is the same in every file of the tower. Without the mod it still opens as a normal game: at Link's house, on the
    /// night the story begins.
    public static void Settle(byte[] block, uint id)
    {
        SetMark(block, id);
        block[Step] = 1;            // his things can be used from here on, and the game saves after a death; the story has not begun
        block[StartingPoint] = 0;   // ours must never be saved: without the mod the game would read past the end of its table
        block[DarkWorld] = 0;
        block[Follower] = 0;
        if (block[Health] == 0)
        {
            block[Health] = Math.Min(block[Hearts], (byte)0x18);   // dead: the hearts the game gives after a death
        }
    }

    private static int Word(byte[] block, int at) => block[at] | block[at + 1] << 8;

    private static void SetWord(byte[] block, int at, int value) => (block[at], block[at + 1]) = ((byte)value, (byte)(value >> 8));
}
