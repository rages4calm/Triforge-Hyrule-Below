using Triforge.Api;

namespace HyruleBelow;

/// What stays for ever, for every climb to come: the blue treasures, the people he freed, the best height and the best
/// time. It is kept in the mod's settings; nothing of it is written while a replay plays.
internal sealed class Keepsakes : Part
{
    private sealed record Blue(string Id, string Name, string Line, Action Give);

    private const string Given = "keep.given", Told = "keep.best";

    private static readonly Blue[] s_blue =
    [
        new("jar", "BLUE JAR", "A blue jar. Every climb now begins with 100 rupees in it.", () => Game.Link.Rupees += 100),
        new("shield", "OLD SHIELD", "A blue shield. It waits for you at the bottom from now on.", () => Game.Memory.link_shield_type = Math.Max(Game.Memory.link_shield_type, (byte)1)),
        new("heart", "SPARE HEART", "A spare heart. Every climb now begins with one more.", () =>
        {
            Game.Link.MaxHealth += 8;
            Crew.Each(_ => Game.Memory.link_health_current = Game.Memory.link_health_capacity);
        }),
        new("lamp", "BLUE LANTERN", "A blue lantern. Every climb now begins with one.", () => Game.Items[ItemId.Lamp].Give(1)),
        new("bottle", "BLUE BOTTLE", "A blue bottle, with company. Every climb now begins with a fairy.", () => Game.Items.Bottles[0].Content = BottleContent.Fairy),
        new("clover", "BLUE CLOVER", "A blue clover. You are a little lucky for ever.", () => Add("shop.luck")),
        new("bombs", "BLUE BAG", "A blue bag. Every climb now begins with ten bombs.", () => Game.Link.Bombs = Math.Max(10, Game.Link.Bombs)),
        new("card", "BLUE CARD", "A blue card. Every climb now begins with a gift.", () => Add(Gifts.Owed)),
    ];

    private static void Add(string note)
    {
        var notes = Tower.Now.Climb.Notes;
        notes[note] = notes.GetValueOrDefault(note) + 1;
    }

    // ---- what is kept

    private static ModSettings Kept => Tower.Now.Context.Settings;

    /// The blue treasures he has, by name (for the hero's page).
    public static int Count => List("keep.blue").Length;
    public static int All => s_blue.Length;

    public static int BestHeight => Kept.Get("keep.height", 0);

    /// In minutes; 0: never on the roof.
    public static int BestTime => Kept.Get("keep.time", 0);

    public static bool IsFreed(string who) => Modes.IsEven ? Captives.IsFreedHere(who) : List("keep.people").Contains(who);

    private static string[] List(string key) => (Kept.Get(key, "") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);

    public static void Free(string who) => Put("keep.people", who);

    private static void Put(string key, string what)
    {
        if (!Game.Replay.IsPlaying && !List(key).Contains(what))
        {
            Kept.Set(key, string.Join(",", List(key).Append(what)));
        }
    }

    /// The blue treasure of this floor's chest: one he has not yet. Null: he has them all.
    public static (string Name, string Line)? Find(Floor floor)
    {
        var have = List("keep.blue");
        var left = s_blue.Where(b => !have.Contains(b.Id)).ToList();
        if (left.Count == 0 && !DayTower.Is)
        {
            return null;
        }
        var blue = DayTower.Is ? DayTower.Turn(floor, s_blue) : floor.Random("blue").Of(left);
        Put("keep.blue", blue.Id);
        blue.Give();   // (this climb has it at once)
        return (blue.Name, blue.Line);
    }

    // ---- a climb

    public override void Frame(Floor floor)
    {
        var climb = Tower.Climb;
        // at the bottom, sword in hand: what he has kept is his again
        if (climb.Rules >= 2 && !Modes.IsEven && floor.Number <= 1 && Game.Memory.link_sword_type > 0 && climb.Notes.TryAdd(Given, 1))
        {
            var have = List("keep.blue");
            foreach (var blue in s_blue.Where(b => have.Contains(b.Id)))
            {
                blue.Give();
            }
            if (have.Length > 0)
            {
                Tower.Announce(have.Length == 1 ? "Your blue treasure is with you. It never left." : $"Your {have.Length} blue treasures are with you. They never left.");
            }
            Tower.SaveSoon();
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        var climb = Tower.Climb;
        if (BossRush.Is)
        {
            return;   // (he did not climb up here)
        }
        if (Tower.Blue != null)
        {
            return;   // (floor 20 of somebody's house is not floor 20)
        }
        Modes.Reached(climb, floor.Number);
        if (floor.Number >= 10 && floor.IsGarden)
        {
            Modes.Unlock(Mode.OneBreath);
        }
        int best = BestHeight;
        if (climb.Helped || floor.Number <= best || Game.Replay.IsPlaying)
        {
            return;
        }
        Kept.Set("keep.height", floor.Number);
        if (best >= 10 && climb.Notes.TryAdd(Told, 1))
        {
            Tower.Announce($"Floor {floor.Number}. You have never been this high.");
        }
    }

    /// He has won. (The time counts only without help.)
    public static void Won(Climb climb)
    {
        int minutes = Math.Max(1, (int)(climb.Frames / 3600));
        DayTower.Finished(climb);
        if (climb.Helped || Game.Replay.IsPlaying || !climb.Notes.TryAdd("keep.won", 1))
        {
            return;
        }
        if (BestTime == 0 || minutes < BestTime)
        {
            Kept.Set("keep.time", minutes);
        }
    }
}
