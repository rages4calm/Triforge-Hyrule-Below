using System.Text.Json;
using Triforge.Api;

namespace HyruleBelow;

/// Everything a climb is, as it is saved. Only properties with plain values in here: it is written as JSON.
internal sealed class Climb
{
    /// The name of its place in the mod's data of a game file.
    public const string Key = "tower";

    /// The rules the towers are made by now. Raised when the same name would give another tower than before.
    public const int NewestRules = 5;

    public int Version { get; set; } = 1;
    public int Rules { get; set; } = NewestRules;
    public string Name { get; set; } = "";
    public ulong Seed { get; set; }

    /// The floor he is on; 0: the courtyard.
    public int Floor { get; set; }
    public int Highest { get; set; }

    /// The last garden he reached; 0: the courtyard.
    public int Garden { get; set; }

    public int Level { get; set; } = 1;
    public int Xp { get; set; }

    /// The gifts he chose, in order; one he took twice is in here twice.
    public List<string> Gifts { get; set; } = new();
    public Dictionary<int, FloorRecord> Floors { get; set; } = new();

    /// The rupees that lie where he last lost; null: none.
    public Purse Purse { get; set; }

    public long Frames { get; set; }
    public int Falls { get; set; }
    public int Losses { get; set; }
    public int Foes { get; set; }

    /// A save state was loaded or the debug mode was on: the climb counts as "with help".
    public bool Helped { get; set; }

    /// What a part wants to keep: a number by a name of its own ("shop.potion"). A part adds no property to this class.
    public Dictionary<string, int> Notes { get; set; } = new();

    /// A tower somebody built, as its code (Blueprint.Code.cs); null: the hundred floors of the seed.
    public string Blue { get; set; }

    /// The seven letters that tower came by (TowerPost); null: it came as a long code, and nobody waits for a review.
    public string BlueId { get; set; }

    /// He does not climb it, he runs it: his house (Landlord). Null: every other way to play.
    public House House { get; set; }

    /// The game file's own block (hearts, sword, items) as text, for the part that saves.
    public string Link { get; set; }

    /// The tower's own number. The game file carries it too: so the two always find each other, and nothing else is taken for them.
    public uint Id { get; set; }

    /// The game file's print as it was named, before it carried that number (Block.Print). 0: the number is in the file for good.
    public uint Born { get; set; }

    /// Goes up by one with every save: of two copies the higher one is the newer.
    public int Counter { get; set; }

    /// What is known of a floor; made when it is asked for the first time.
    public FloorRecord Of(int floor)
    {
        if (!Floors.TryGetValue(floor, out var record))
        {
            Floors[floor] = record = new FloorRecord();
        }
        return record;
    }

    public string ToText() => JsonSerializer.Serialize(this);

    /// Null when there is none or it cannot be read.
    public static Climb FromText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<Climb>(text);
        }
        catch (JsonException e)
        {
            Tower.Say("a saved climb cannot be read: " + e.Message);
            return null;
        }
    }

    public void Write(ModValues to) => to.Set(Key, ToText());

    public static Climb Read(ModValues from) => from.Has(Key) ? FromText(from.Get<string>(Key)) : null;
}

/// What happened on one floor of this tower.
internal sealed class FloorRecord
{
    /// He was here.
    public bool Seen { get; set; }

    /// Its stairs up are open. On a boss's floor: the boss is beaten and the garden has grown.
    public bool Open { get; set; }

    /// One bit for each foe of the plan (Floor.Plan.Foes, same order) that is beaten for good.
    public ulong Beaten { get; set; }

    /// One bit for each find of the plan (Floor.Plan.Loot, same order) that was taken.
    public ulong Taken { get; set; }

    /// How many blows its captain or boss has had: he keeps them.
    public int Wounds { get; set; }

    /// Foes that fell down here from the floor above and wait.
    public List<WaitingFoe> Waiting { get; set; } = new();

    public Dictionary<string, int> Notes { get; set; } = new();
}

/// A foe that fell onto this floor: its kind (EnemyId) and where it lies, in room pixels.
internal sealed class WaitingFoe
{
    public int Kind { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
}

/// The rupees he lost: on which floor, where (room pixels), how many.
internal sealed class Purse
{
    public int Floor { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Rupees { get; set; }
}
