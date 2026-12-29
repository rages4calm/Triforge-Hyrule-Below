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
}

internal static class Modes
{
    private const string Note = "mode", WalkOpen = "keep.walk", BreathOpen = "keep.breath", BreathBest = "keep.breathbest";

    private static ModSettings Kept => Tower.Now.Context.Settings;

    public static Mode Of(Climb climb) => (Mode)climb.Notes.GetValueOrDefault(Note);
    public static void Set(Climb climb, Mode mode) => climb.Notes[Note] = (int)mode;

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
            return open.ToArray();
        }
    }

    public static (string Name, string Text) Words(Mode mode) => mode switch
    {
        Mode.Walk => ("Walk", "Half the damage, short falls"),
        Mode.OneBreath => ("One Breath", "One life, no lift"),
        Mode.Puzzles => ("Puzzle climb", "Half riddles, half fights"),
        Mode.Hard => ("Hard climb", "More foes, fewer hearts"),
        _ => ("Climb", "The tower as it was meant to be"),
    };

    // {0}: "floor 23" or "the lawn"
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
        return string.Format(lines[climb.Counter % lines.Length], climb.Floor == 0 ? "the lawn" : "floor " + climb.Floor);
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
