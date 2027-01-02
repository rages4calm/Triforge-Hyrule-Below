using Triforge.Api;

namespace HyruleBelow;

/// How a climb is played: chosen with the new file, kept in Climb.Notes. The two others open by playing (Keepsakes).
internal enum Mode
{
    Climb,
    /// Half the damage, and out of hearts costs one floor.
    Walk,
    /// One life and no lift. When it is out, the climb goes on as an ordinary one, from the lawn.
    OneBreath,
    /// More foes and tougher ones, harder blows, fewer hearts.
    Hard,
    /// A riddle on every other floor, and fewer foes.
    Puzzles,
    /// The same tower for everybody who begins it on the same day (DayTower).
    Day,
    /// Only the big bosses, one after the other, with a clock (BossRush).
    Rush,
    /// He builds the floors, and others climb them (Landlord).
    Landlord,
    /// A tower somebody else built (GuestTower).
    Guest,
}

internal static class Modes
{
    private const string Note = "mode", WalkOpen = "keep.walk", BreathOpen = "keep.breath", BreathBest = "keep.breathbest";

    private static ModSettings Kept => Tower.Now.Context.Settings;

    public static Mode Of(Climb climb) => (Mode)climb.Notes.GetValueOrDefault(Note);

    /// day: which one, for a tower of the day; 0: today's.
    public static void Set(Climb climb, Mode mode, int day = 0)
    {
        climb.Notes[Note] = (int)mode;
        if (mode == Mode.Day)
        {
            DayTower.Prepare(climb, day > 0 ? day : DayTower.Today);
        }
        else if (mode == Mode.Rush)
        {
            BossRush.Prepare(climb);
        }
        else if (mode == Mode.Landlord)
        {
            Landlord.Prepare(climb);
        }
    }

    /// Everybody begins this one with the same: nothing from his other climbs comes along.
    public static bool IsEven => Tower.Now.Climb is { } climb && (climb.Blue != null || Of(climb) is Mode.Day or Mode.Rush);

    public static Mode[] Open
    {
        get
        {
            var open = new List<Mode> { Mode.Climb, Mode.Puzzles, Mode.Hard };
            if (Kept.Get(WalkOpen, false))
            {
                open.Add(Mode.Walk);
            }
            if (Kept.Get(BreathOpen, false))
            {
                open.Add(Mode.OneBreath);
            }
            open.Add(Mode.Rush);
            open.Add(Mode.Day);
            open.Add(Mode.Landlord);
            open.Add(Mode.Guest);
            return open.ToArray();
        }
    }

    public static (string Name, string Text) Words(Mode mode) => mode switch
    {
        Mode.Walk => ("Walk", "Half the damage, short falls"),
        Mode.OneBreath => ("One Breath", "One life, no lift"),
        Mode.Puzzles => ("Puzzle climb", "Half riddles, half fights"),
        Mode.Hard => ("Hard climb", "More foes, fewer hearts"),
        Mode.Day => ("Tower of the day", "Everybody gets this one today"),
        Mode.Rush => ("Boss rush", "Every big boss, and a clock"),
        Mode.Landlord => ("Landlord", "You do not climb it. You run it"),
        Mode.Guest => ("A friend's tower", "Somebody built it. Good luck"),
        _ => ("Climb", "The tower as it was meant to be"),
    };

    // {0}: "floor 23" or "the lawn"; {1}: the day of a tower of the day; {2}: what a built tower is called
    private static string[] Greetings(Mode mode) => mode switch
    {
        Mode.Walk =>
        [
            "Welcome back. Walk, {0}. No hurry. There never was.",
            "Walk, {0}. We asked the foes to be gentle. Again.",
            "Welcome back. Walk, {0}. The view costs the same.",
        ],
        Mode.OneBreath =>
        [
            "Welcome back. One Breath, {0}. Please do not sigh.",
            "One Breath, {0}. Still one life. We counted.",
            "Welcome back. One Breath, {0}. The lift does not miss you.",
        ],
        Mode.Puzzles =>
        [
            "Welcome back. Puzzle climb, {0}. The answers have not changed.",
            "Puzzle climb, {0}. You had all this time to think. Good.",
            "Welcome back. Puzzle climb, {0}. Nobody solved anything for you.",
        ],
        Mode.Hard =>
        [
            "Welcome back. Hard climb, {0}. This was your idea.",
            "Hard climb, {0}. The foes are well rested, too.",
            "Welcome back. Hard climb, {0}. You could have had a normal one.",
        ],
        Mode.Day =>
        [
            "Welcome back. Tower of {1}, {0}. We did not change the date.",
            "Tower of {1}, {0}. Somebody is ahead of you. Somebody always is.",
            "Welcome back. Tower of {1}, {0}. Same stairs for everybody.",
        ],
        Mode.Rush =>
        [
            "Welcome back. Boss rush, {0}. They did not sit down.",
            "Boss rush, {0}. The clock waited. It is the only one here who does.",
            "Welcome back. Boss rush, {0}. He asked where you were.",
        ],
        Mode.Landlord =>
        [
            "Welcome back, landlord. {2}, {0}. It stood the whole time.",
            "{2}, {0}. Somebody asked for you. We said you are building.",
            "Welcome back, landlord. {2}, {0}. Nobody swept.",
        ],
        Mode.Guest =>
        [
            "Welcome back. {2}, {0}. Every hole here is somebody's idea.",
            "{2}, {0}. The builder is not here. You may speak freely.",
            "Welcome back. {2}, {0}. It was not built in a day. Nearly.",
        ],
        _ =>
        [
            "Welcome back. Climb, {0}. It did not get shorter.",
            "Climb, {0}. We kept the stairs for you.",
            "Welcome back. Climb, {0}. Nobody asked where you were.",
        ],
    };

    /// What the tower says when a saved climb goes on: how it is played, and where he is. (By the climb's own count, not by
    /// chance: a replay says the same.)
    public static string Greeting(Climb climb)
    {
        var lines = Greetings(Of(climb));
        return string.Format(lines[climb.Counter % lines.Length], climb.Floor == 0 ? "the lawn" : "floor " + climb.Floor, DayTower.Of(climb) is > 0 and var day ? DayTower.Long(day) : "",
            climb.Blue != null && Blueprint.FromCode(climb.Blue, out _)?.Name is { Length: > 0 } house ? house : "The house");
    }

    /// What is left of a blow against him.
    public static float Soft => Of(Tower.Now.Climb) switch { Mode.Walk => .5f, Mode.Hard => 1.5f, _ => 1 };

    public static bool IsHard => Tower.Now.Climb is { } climb && Of(climb) == Mode.Hard;

    /// He was out of hearts, or came to a garden: a way to play opens, for the next file.
    public static void Unlock(Mode mode)
    {
        string key = mode == Mode.Walk ? WalkOpen : BreathOpen;
        if (Game.Replay.IsPlaying || Kept.Get(key, false))
        {
            return;
        }
        Kept.Set(key, true);
        Tower.Now.Announce(mode == Mode.Walk ? "Your next new file may also Walk. Softer foes, shorter falls." : "Your next new file may also try One Breath. One life. No lift.");
    }

    /// The highest floor reached in one breath.
    public static int BestBreath => Kept.Get(BreathBest, 0);

    public static void Reached(Climb climb, int floor)
    {
        if (Of(climb) == Mode.OneBreath && !climb.Helped && !Game.Replay.IsPlaying && floor > BestBreath)
        {
            Kept.Set(BreathBest, floor);
        }
    }
}
