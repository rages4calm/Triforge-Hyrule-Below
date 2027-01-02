using Triforge.Api;

namespace HyruleBelow;

/// The music follows the climb (MusicBender does it, here is only when): thinner towards the top, and while Link falls it
/// plays backwards. It is on a sound bus of its own while a climb lasts; when other mods have taken them all, the music
/// simply stays as it is. Only what is heard changes, so nothing here has to be the same in a bug report.
internal sealed class MusicClimbs : Part
{
    private const int Low = 25;     // up to here the music is whole
    private const int Turned = 24;  // so many frames after he fell the tape runs backwards

    // (not the part's own: a bug report's snapshot has no use for them)
    private static readonly MusicBender s_bender = new();
    private static SoundBus s_bus;
    private static float s_height;
    private static int s_falls;
    private static bool s_isOff;    // by us

    public override bool OnStage => true;

    /// The music can be bent: files can fade.
    public static bool HasBus => s_bus is { IsOpen: true, Process: not null };

    /// In how many frames the sound has heard any music.
    public static int Heard => s_bender.Heard;

    public override void Begin(bool resumed)
    {
        Close();
        (s_bender.Height, s_bender.Backwards) = (0, false);
        Loud(1, .01f);
        s_height = Tower.Height;
        s_bus = Game.Sound.CreateBus(Tower.Context, "the climb");
        if (s_bus != null)
        {
            (s_bus.Music, s_bus.Return) = (1, 1);   // (all of it: only so the rest cancels out)
            s_bus.Process = s_bender.Bend;
        }
    }

    public override void End() => Close();

    private static void Close()
    {
        Falls(false);
        s_bus?.Close();
        s_bus = null;
    }

    /// How loud the music is from now on (1: as it comes), reached in so many seconds.
    public static void Loud(float gain, float seconds) => (s_bender.GainTakes, s_bender.Gain) = (seconds, gain);

    public override void Always()
    {
        float height = Tower.Height;
        s_bender.Height = Options.MusicClimbs ? Thin(height) : 0;
        // stairs, a lift and a door go down, too, but he does not fall there; and the great fall brings a tune of its own, which
        // has only just begun (backwards there is next to nothing of it: the opening was silent, the end had no song)
        bool falls = Tower.Trip is { Way: Way.Hole or Way.Thrown or Way.Loss or Way.Dive } and not GreatFall && height < s_height;
        Falls(Options.MusicFalls && falls && HasBus);
        s_height = height;
    }

    // The sound chip's own echo does not come by the bus: under the tape it would go on forwards. So once the tape runs, the
    // game's music is switched off until he lands (it goes on unheard, and is where it should be then).
    private static void Falls(bool falls)
    {
        s_bender.Backwards = falls;
        s_falls = falls ? s_falls + 1 : 0;
        if (s_falls == Turned && !Game.Sound.MusicOff)
        {
            Game.Sound.MusicOff = s_isOff = true;
        }
        else if (!falls && s_isOff)
        {
            Game.Sound.MusicOff = s_isOff = false;
        }
        s_bender.Deaf = s_isOff;
    }

    /// How much of it at this height, 0 to 1.
    public static float Thin(float height) => MathF.Pow(Math.Clamp((height - Low) / (95 - Low), 0, 1), 1.15f);
}
