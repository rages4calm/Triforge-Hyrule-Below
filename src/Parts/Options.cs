using Triforge.Api;

namespace HyruleBelow;

/// What the player may switch (Options > Mods > Hyrule Below), kept between plays.
internal static class Options
{
    /// The number of every blow and the foes' life bars.
    public static bool Numbers { get; internal set; } = true;

    /// The lift's friendly voice.
    public static bool Announcements { get; private set; } = true;

    /// The songs of the tower's own bosses; without them they get the boss's tune of the game, or of a music pack.
    public static bool Songs { get; private set; } = true;

    /// Somebody else climbs the tower, too. Read only when a climb is made (Rival.Begin): for one that runs it changes nothing.
    public static bool Rival { get; private set; } = true;

    /// When a boss is explained. (What a climb does with it is read once: BossTips.Begin.)
    public static Tips Tips { get; internal set; }

    /// The view past the floor's edge with less work, for a slow PC.
    public static bool Simple { get; internal set; }

    /// The music gets thinner on the way up; it plays backwards while he falls.
    public static bool MusicClimbs { get; private set; } = true;
    public static bool MusicFalls { get; private set; } = true;

    public static void Load(ModContext context)
    {
        Numbers = context.Settings.Get("numbers", true);
        Announcements = context.Settings.Get("announcements", true);
        Songs = context.Settings.Get("songs", true);
        Rival = context.Settings.Get("rival", true);
        Tips = (Tips)Math.Clamp(context.Settings.Get("bossTips", 0), 0, 2);
        Simple = context.Settings.Get("simple", false);
        MusicClimbs = context.Settings.Get("musicClimbs", true);
        MusicFalls = context.Settings.Get("musicFalls", true);
        Soundtrack.Load(context);
        context.AddMenu("Hyrule Below", () => Menu(context));
    }

    /// The menu's lines.
    public static ModMenu Menu(ModContext context)
    {
        return new ModMenu("Hyrule Below", "The tower's small comforts")
            .Toggle("Numbers", () => Numbers, on => context.Settings.Set("numbers", Numbers = on), "How much every blow does, and the foes' life bars.")
            .Toggle("Announcements", () => Announcements, on => context.Settings.Set("announcements", Announcements = on), "The tower's polite voice. It means well.")
            .Toggle("Boss songs", () => Songs, on => context.Settings.Set("songs", Songs = on), "Some bosses bring their own music. Off: the game's, or your music pack's.")
            .Toggle("Rival", () => Rival, on => context.Settings.Set("rival", Rival = on), "Somebody races you to the top. Counts for climbs you begin from now on.")
            .Choice("Boss tips", [(Tips.AfterLoss, "After a loss"), (Tips.Always, "Always"), (Tips.Never, "Never")], () => Tips, how => context.Settings.Set("bossTips", (int)(Tips = how)), "How a boss is beaten. In the fight it counts at once, the pages count for climbs you begin from now on.")
            .Submenu("Tower soundtrack", SoundtrackPage.Menu, "Which music plays where. The game's, the tower's, or files of your own.")
            .Submenu("Online rankings", Ranks.Menu, "The Tower of the day and Boss rush against the whole world. Off until you turn it on.")
            .Toggle("Music follows the climb", () => MusicClimbs, on => context.Settings.Set("musicClimbs", MusicClimbs = on), "The higher you are, the thinner the air. The music notices.")
            .Toggle("Music falls with you", () => MusicFalls, on => context.Settings.Set("musicFalls", MusicFalls = on), "While you fall it plays backwards. It gets over it.")
            .Toggle("Simple view", () => Simple, on => context.Settings.Set("simple", Simple = on), "For a slow PC: softer floors below, fewer clouds.")
            .Text("If rooms ever shake: turn off Motion smoothing in Options > Video.")
            .Text("Hold Select in the tower to see your hero's page.");
    }
}
