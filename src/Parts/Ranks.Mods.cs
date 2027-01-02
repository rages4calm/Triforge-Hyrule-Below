using Triforge.Api;

namespace HyruleBelow;

/// Which other mods may run during a climb for the online rankings. Only those listed here: they change the looks, the sound,
/// the menus or the buttons, or they show something, and none makes Link stronger or a foe weaker (by what their makers write).
/// Any other keeps the climb off the ordinary board, also one nobody here knows: not every mod is in the catalogue. The climb
/// itself goes on as ever. The list is looked at on this PC; the names go to the server only with "Show my mods" (Ranks.cs).
///
/// An id is only a name a mod gives itself: whether it is that mod, its files say (Ranks.Files.cs).
///
/// (No class and no record of its own: a snapshot in a replay or a state fits only a version of the mod with the same types.)
internal sealed partial class Ranks
{
    /// The climb's notes: "rank.mod.ID" = its version, for each mod that ran in it and is not listed. They stay when the mod is
    /// gone, so half a climb with it does not count as one without.
    private const string Ran = "rank.mod.";

    /// (as FAIR in docs/rankings-server/lib.php)
    private static readonly HashSet<string> s_fair = new(StringComparer.OrdinalIgnoreCase)
    {
        "HyruleBelow",
        "Cheats",                     // (it rests in the tower; one too old for that lets nobody climb: CheatsLock)
        "DynamicControllerPrompts", "EnhancedInventory", "GbaSoundPack", "ItemMapChecklist", "KeybindManager", "LinkSpriteSwap", "LivingWorld",
        "MoonlitVoices", "MusicPacks", "OpenDungeons", "SNITracker", "SpatialAudio", "StartMenuBelow", "TurtleRockFluteWarp", "Vertonung",
    };

    private static (string Id, string Name, int Version, bool Fair)[] s_mods;

    // (mods load once, when the game starts: asked for after that only)
    private static (string Id, string Name, int Version, bool Fair)[] Mods => s_mods ??= Game.Mods.All.Select(mod => (mod.Id, mod.Name, Packed(mod.Version), s_fair.Contains(mod.Id))).ToArray();

    private static int Packed(Version v) => Math.Clamp(v.Major, 0, 999) * 1_000_000 + Math.Clamp(v.Minor, 0, 999) * 1000 + Math.Clamp(v.Build, 0, 999);

    private static string Text(string id, int version) => $"{id} {version / 1_000_000}.{version / 1000 % 1000}.{version % 1000}";

    private static bool Spoiled(Climb climb) => climb.Notes.Keys.Any(key => key.StartsWith(Ran) && !IsFair(key[Ran.Length..])) || s_known != null && FilesOf(climb).Any(f => !IsFair(f.Id));

    /// Other mods may have helped in this climb: said beside his result.
    public static bool HadHelp(Climb climb) => climb.Notes.Keys.Any(key => key.StartsWith(Ran)) || climb.Floors.Values.Any(floor => floor.Notes.ContainsKey(Guest));

    /// Writes down what runs now and is not listed. True: something was new.
    private static bool Look(Climb climb)
    {
        bool some = false;
        foreach (var mod in Mods)
        {
            some |= !mod.Fair && climb.Notes.TryAdd(Ran + mod.Id, mod.Version);
        }
        return some | LookAtFiles(climb);
    }

    /// "LivingWorld 2.2.2": the ones that are not listed first, also those of earlier in this climb, then the rest that runs now.
    private static string[] ModsOf(Climb climb) =>
        [.. climb.Notes.Where(n => n.Key.StartsWith(Ran)).Select(n => Text(n.Key[Ran.Length..], n.Value))
            .Concat(Mods.Where(mod => mod.Fair && mod.Id != "HyruleBelow").Select(mod => Text(mod.Id, mod.Version))).Take(24)];

    /// Why the climbs of now are not on the ordinary board, for the menu; null: nothing is in the way.
    private static string Why(Climb climb)
    {
        var strange = Strange(climb).ToList();
        if (strange.Count > 0)
        {
            return $"{Some(strange)}: not as in the mod browser.";
        }
        var others = Mods.Where(mod => !IsFair(mod.Id)).Select(mod => mod.Name).ToList();
        return others.Count > 0 ? Some(others) + " may change the fights."
            : climb != null && Spoiled(climb) ? "Another mod ran in this climb that may change the fights."
            : null;

        static string Some(List<string> names) => string.Join(", ", names.Take(3)) + (names.Count > 3 ? $" and {names.Count - 3} more" : "");
    }
}
