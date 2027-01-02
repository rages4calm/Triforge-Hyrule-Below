using Triforge.Api;

namespace HyruleBelow;

/// Nobody climbs in silence by accident. What was asked for is not always heard:
/// - The sound chip holds one set of songs at a time. The way from the garden into the tower, and the landing in the garden,
///   load it once more: the song stops, and nobody starts it again. The game believes it goes on, and the chip takes notice of
///   a number only when it is another one than before. (So it is told to pause first: Again.)
/// - The great fall fades its song out before he lands, and the garden's is the same one.
/// - A file can be there and give no sound: cut off, not to be read, no memory left for it.
/// So it is listened to. What has stopped is asked for again, and in the place of what gives no sound comes the next one down:
/// the player's choice or our song, his pack's recording for this dungeon, the tune itself, another one of the tower's.
/// All of it goes behind the game's back (Hear) and is kept outside of the climb: for a bug report nothing has changed.
internal sealed partial class Tunes
{
    // frames; in a game that runs faster also that much time
    private const int Settles = 10;      // what played before may still be on its way out
    private const int Stopped = 8;       // the chip gives nothing any more
    private const int Starts = 30;       // it has not begun at all
    private const int Soon = 120;        // nobody has heard anything yet
    private const int Reading = 360;     // the same, for a file that is read for the first time
    private const int Pause = 600;       // it was heard, and then no more: the longest pause in a piece
    private const int Pauses = 4, Times = 2, Steps = 4;

    private static int s_listened, s_age, s_quiet, s_still, s_times, s_last, s_pauses;
    private static long s_quietSince, s_stillSince;
    private static bool s_isNew, s_began, s_isOff, s_hasLanded;
    private static readonly List<string> s_blamed = new();   // what gave no sound since anything was heard

    private static void ListenAnew()
    {
        (s_isOff, s_listened) = (false, -1);
        s_blamed.Clear();
        Asked();
    }

    public override void Arrive(Floor floor, Way way) => s_hasLanded = true;   // (a fade from before was part of the way)

    // something was asked for just now
    private static void Asked(bool isNew = false)
    {
        (s_age, s_quiet, s_still, s_pauses, s_isNew, s_began) = (0, 0, 0, 0, isNew, false);
        s_quietSince = s_stillSince = Environment.TickCount64;
    }

    // each frame in which the place's tune should be heard
    private void Listen()
    {
        if (s_pauses > 0)
        {
            if (--s_pauses == 0)
            {
                Hear(Audible(s_heard));
                Asked();
            }
            return;
        }
        bool isGap = Tower.Frame != s_listened + 1;
        s_listened = Tower.Frame;
        // (not while anything fades, he falls with the music off, or a picture story has the sound for itself)
        if (isGap || Game.Sound.MusicOff || s_isLow || s_heard == null && _song == null || Tower.Trip is not (null or Journey or StairTrip)
            || _playing == MusicTrack.None || Want() != _playing)
        {
            (s_quiet, s_still, s_last) = (0, 0, MusicClimbs.Heard);
            s_quietSince = s_stillSince = Environment.TickCount64;
            return;
        }
        int heard = MusicClimbs.Heard;
        // the chip or his pack plays: a file of ours halts both. (In a replay that byte is the recording's: there only the ear counts)
        bool isFile = s_isFile || _song != null, isReplay = Game.Replay.IsPlaying, plays = isReplay || Game.Memory.Byte(0x648) != 0;
        bool sounds = MusicClimbs.HasBus ? heard != s_last : isFile || plays;
        s_last = heard;
        if (++s_age <= Settles)
        {
            return;
        }
        if (sounds)
        {
            (s_quiet, s_began, s_isOff) = (0, true, false);
            s_quietSince = Environment.TickCount64;
            s_blamed.Clear();
        }
        else
        {
            s_quiet++;
        }
        if (!isFile && !plays)
        {
            // (after a command of the game's own, a fade mostly, a tune of its own may follow)
            s_still++;
            if (s_isOff && s_times > 0)
            {
                return;   // (a PC without any sound: nothing will ever play)
            }
            if (Passed(s_still, s_stillSince, !Song(Game.Sound.LastMusic) && !s_hasLanded ? Soon : s_times == 0 ? Stopped : Starts))
            {
                if (++s_times > Times)
                {
                    Blame();
                }
                else
                {
                    Again();
                }
            }
            return;
        }
        if (!isFile)
        {
            (s_still, s_times, s_hasLanded) = (0, isReplay && !sounds ? s_times : 0, false);
            s_stillSince = Environment.TickCount64;
        }
        if (s_isOff || !Passed(s_quiet, s_quietSince, s_began && (isFile || !isReplay) ? Pause : s_isNew ? Reading : Soon))
        {
            return;
        }
        if (!isFile && isReplay && s_times++ < Times)
        {
            Again();
        }
        else if (!isFile && Game.Sound.MusicPackFilePlaying == null)
        {
            ItIsOff();   // the game's own plays, and still there is nothing
        }
        else if (s_began)
        {
            Change(Choice());   // it is over, or he has just switched his music off: from its beginning
        }
        else
        {
            Blame();
        }
    }

    private void Again()
    {
#if LAB
        Tower.Say($"{Tower.Frame}: the music has stopped, again: {NameOfIt()}");
#endif
        s_isFile = Game.Sound.PlayMusicFile(Tower.Context, Hush);
        s_pauses = Pauses;
    }

    private static bool Passed(int frames, long since, int limit) => frames >= limit && Environment.TickCount64 - since >= limit * Each;

#if LAB
    internal static int Each = 15;       // ms (0: only the frames count, for a run that is faster than the game)
#else
    private const int Each = 15;
#endif

    // It gave no sound: the next one down.
    private void Blame()
    {
        string name = NameOfIt();
        s_times = 0;
        s_blamed.Add(name);
        if (s_blamed.Count > Steps)
        {
            ItIsOff();
            return;
        }
        Soundtrack.GaveNoSound(name);
        if (_song != null)
        {
            StopSong();
            Asked();
        }
        else
        {
            (s_wasTune, s_isFresh) = (true, false);
            Change(Choice());
        }
        Tower.Say($"no sound from {name}, so here is {NameOfIt()}");
    }

    // Not one of them is heard: he has his music off, or its volume at nothing. Then all is as it was, and nobody is to blame.
    private void ItIsOff()
    {
        s_isOff = true;
        if (s_blamed.Count == 0)
        {
            return;
        }
        Tower.Say("no music is heard at all: switched off in the options, its volume is 0, or this PC gives no sound");
        s_blamed.ForEach(Soundtrack.Forgive);
        s_blamed.Clear();
        s_wasTune = true;
        Change(Choice());
    }

    private string NameOfIt()
    {
        if (_song != null)
        {
            return "song:" + _song;
        }
        if (s_isFile)
        {
            return s_heard;
        }
        int recording = s_wasTune && Soundtrack.TuneOf(s_heard) != null ? 0 : Array.Find(_recordings, Game.Sound.HasRecording);
        return recording > 0 ? "pack:" + recording : "tune:" + (int)Audible(s_heard);
    }

    // The tune the chip or his pack shall play: the chosen one, the place's own, or another one where that gives no sound.
    private MusicTrack Audible(string choice)
    {
        if (Soundtrack.TuneOf(choice) is { } chosen && !Soundtrack.IsSilent(choice))
        {
            return chosen;
        }
        return Soundtrack.IsSilent("tune:" + (int)_playing) ? s_blocks.Append(MusicTrack.FairyFountain).FirstOrDefault(tune => !Soundtrack.IsSilent("tune:" + (int)tune), _playing) : _playing;
    }
}
