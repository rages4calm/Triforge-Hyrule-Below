using Triforge.Api;

namespace HyruleBelow;

/// The player's own choice for a place (Soundtrack), and the jukebox. The tune asked of the game is the same as ever, down to
/// the byte: a file plays over it, and another of the game's tunes goes to the sound chip behind the game's back (Hear).
internal sealed partial class Tunes
{
    private const string Hush = "Content/Sounds/hush.wav";   // a moment of nothing
    private const int Patience = 20 * 60;                    // so many frames may a file take until it is heard

    // What is really heard. It is no part of the climb: a bug report's snapshot must not bring back somebody else's.
    private static string s_heard = "";    // the choice; null: nobody knows (another moment was loaded, the page was open)
    private static bool s_isFile, s_isLow, s_wasTune, s_isFresh;
    private static int s_frame, s_sinks = -1, s_since, s_counted;

    /// The jukebox's record, until he leaves the garden. Null: none.
    public static string Record { get; set; }

    private static bool IsChosen(BossFight fight) => fight is OwnFight own && Soundtrack.For(Soundtrack.IdOf(own)) != "";

    // the choice for where he is, or is going to
    private string Choice()
    {
        if (Silence || Instead != null || Tower.Trip is Journey { Way: Way.Dive } || (Tower.Here ?? Tower.Trip?.To) is not { Number: > 0 } floor)
        {
            return "";
        }
        if (floor.IsGarden || floor.IsCalmRoof)
        {
            return Record ?? Soundtrack.For("garden");
        }
        if (Record != null)
        {
            return Record;   // (a jukebox in a built tower)
        }
        return _playing switch
        {
            MusicTrack.ZeldaRescue => Soundtrack.For("captain"),
            MusicTrack.GanonFight => Soundtrack.For("roof"),
            MusicTrack.Boss when Boss.Waiting(floor) is OwnFight own && (IsChosen(own) || Options.Songs) => Soundtrack.For(Soundtrack.IdOf(own)),
            MusicTrack.Boss => Soundtrack.For("boss"),
            _ => _playing == s_blocks[floor.House] ? Soundtrack.For(s_places[floor.House]) : "",
        };
    }

    private static readonly string[] s_places = [.. Enumerable.Range(0, 10).Select(k => "block" + k)];

    // the place's tune is about to be asked for: what shall be heard in its place must be there first
    private void Prepare()
    {
        s_sinks = -1;
        s_isFresh = Game.Sound.LastMusic != _playing;   // (else the game takes no notice of the request)
        s_wasTune = false;
        if (_song != null)
        {
            Rise();
            (s_isFile, s_heard) = (false, "");
            return;
        }
        string choice = Choice();
        if (Soundtrack.RecordingOf(choice) is { } number)
        {
            _recordings = [number];
        }
        if (Play(choice))
        {
            return;
        }
        if (Soundtrack.TuneOf(choice) != null)
        {
            // (the game's request waits behind it, so not one note of it slips out)
            s_isFile = Game.Sound.PlayMusicFile(Tower.Context, Hush);
        }
        s_heard = null;
    }

    // each frame
    private void Choose()
    {
        if (Tower.Frame != s_frame + 1)
        {
            s_heard = null;
        }
        s_frame = Tower.Frame;
        var asked = Game.Sound.LastMusic;
        if (_wait > 0 || Silence)
        {
            if ((s_isFile || _song != null) && !s_isLow)
            {
                s_isLow = true;
                MusicClimbs.Loud(0, Math.Max(10, _wait) / 60f);   // (the game fades its own music, but no file)
            }
            return;
        }
        if (_song != null)
        {
            return;
        }
        if (s_isFile && Song(asked) && asked != _playing)
        {
            Stop();          // a fanfare, or the game's own idea: it was waiting behind the file
            s_heard = null;
            return;
        }
        if (_playing == MusicTrack.None || asked != _playing || Want() != _playing)
        {
            return;   // (another tune is on its way)
        }
        string choice = Choice();
        if (choice == s_heard)
        {
            s_sinks = -1;
            if (s_isLow && s_isFile)
            {
                Rise();
            }
            if (Tower.Frame - s_since < 10)
            {
                s_counted = MusicClimbs.Heard;   // (what played before may still be on its way out)
            }
            // a file that never gives a sound: as it comes, then
            if (s_isFile && MusicClimbs.HasBus && MusicClimbs.Heard == s_counted && Tower.Frame - s_since > Patience)
            {
                Tower.Say("no sound from " + choice);
                Soundtrack.GaveNoSound(choice);
                s_heard = null;
            }
            return;
        }
        // the same tune of the game, but something else to hear: what plays goes softly first
        if (s_heard != null && MusicClimbs.HasBus && s_sinks != 0)
        {
            if (s_sinks < 0)
            {
                s_sinks = Fade;
                s_isLow = true;
                MusicClimbs.Loud(0, Fade / 60f);
            }
            s_sinks--;
            return;
        }
        s_sinks = -1;
        Change(choice);
    }

    private void Change(string choice)
    {
        ChooseRecordings();
        if (Soundtrack.RecordingOf(choice) is { } number)
        {
            _recordings = [number];
        }
        if (Play(choice))
        {
            return;
        }
        bool other = s_wasTune || Soundtrack.RecordingOf(s_heard) != null || Soundtrack.RecordingOf(choice) != null;
        if (Soundtrack.TuneOf(choice) is { } tune)
        {
            Hear(tune);
        }
        else if (s_isFile)
        {
            Stop();   // (the place's own was waiting behind it)
        }
        else if (other && !s_isFresh)
        {
            Hear(_playing);
        }
        s_isFresh = false;
        s_wasTune = Soundtrack.TuneOf(choice) != null;
        s_heard = choice;
        Rise();
#if LAB
        Tower.Say($"{Tower.Frame}: heard is \"{choice}\", asked {Game.Sound.LastMusic}, floor {Tower.Here?.Number}");
#endif
    }

    // a file, ours or the player's
    private bool Play(string choice)
    {
        string path = Soundtrack.PathOf(choice) ?? (Soundtrack.RecordingOf(choice) is { } number ? InThePack(number) : null);
        if (path == null || !Game.Sound.PlayMusicAt(path, Soundtrack.AgainOf(choice)))
        {
            return false;
        }
        (s_isFile, s_wasTune, s_heard, s_since, s_counted) = (true, false, choice, Tower.Frame, MusicClimbs.Heard);
        Rise(Soundtrack.IsHis(choice) ? Soundtrack.Volume / 100f : 1);
#if LAB
        Tower.Say($"{Tower.Frame}: heard is \"{choice}\" from {Path.GetFileName(path)}, asked {Game.Sound.LastMusic}, floor {Tower.Here?.Number}");
#endif
        return true;
    }

    private static void Rise(float loud = 1)
    {
        s_isLow = false;
        MusicClimbs.Loud(loud, .01f);
    }

    private static void Stop()
    {
        s_isFile = false;
        Game.Sound.StopMusic();
        Rise();
    }

    // the climb is over: the game's own music again
    private void ChooseNoMore()
    {
        bool other = s_wasTune && _playing != MusicTrack.None && Game.Sound.LastMusic == _playing;
        if (s_isFile)
        {
            Stop();
        }
        if (other)
        {
            Hear(_playing);
        }
        (s_heard, s_isFile, s_wasTune, Record) = ("", false, false, null);
    }

    /// The page was open and has played this and that: all of it begins anew.
    public void Anew()
    {
        if (_song != null)
        {
            Game.Sound.StopMusic();
            _song = null;
        }
        (s_heard, s_wasTune) = (null, true);
    }

    /// One of the game's tunes, to the sound chip or the player's pack at once, without the game knowing: it goes on
    /// believing in the one it asked for. (When a mod's file ends, the game plays what it believes to have been playing. So for
    /// the blink of an eye it believes in ours.)
    public static void Hear(MusicTrack tune)
    {
        var memory = Game.Memory;
        byte asks = memory.music_control, plays = memory.music_unk1;
        Game.Sound.StopMusic();
        Game.Sound.PlayMusic(tune);         // (only so the right set of songs gets loaded for it)
        memory.music_control = asks;
        memory.music_unk1 = (byte)tune;
        Game.Sound.PlayMusicFile(Tower.Context, Hush);
        memory.music_unk1 = plays;
        Game.Sound.StopMusic();
        s_isFile = false;
    }

    // ---- the player's pack

    private static string s_packs;   // a file of it that was seen playing

    /// Each frame of the climb, and before anything is tried out.
    public static void SeePack()
    {
        s_packs = Game.Sound.MusicPackFilePlaying ?? s_packs;
    }

    /// A recording's file beside the one that was seen; null: not known.
    public static string InThePack(int number)
    {
        if (s_packs == null || !Game.Sound.HasRecording(number))
        {
            return null;
        }
        string name = Path.GetFileNameWithoutExtension(s_packs), start = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        string path = Path.Combine(Path.GetDirectoryName(s_packs), start + number + Path.GetExtension(s_packs));
        return File.Exists(path) ? path : null;
    }
}
