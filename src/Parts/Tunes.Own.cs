using Triforge.Api;

namespace HyruleBelow;

/// What is heard in the place of the game's own tunes. The tune asked for stays the game's (its memory, and so a bug
/// report, is the same for everybody); only the recording is another one:
/// - a randomizer's music pack has a tune for each dungeon and each big boss: every ten floors look like a dungeon, so they
///   get its tune, and the bosses their own;
/// - a boss of our own brings his song (Content/Music, made by tools/music).
internal sealed partial class Tunes
{
    // the dungeon each ten floors look like, by its number in such a pack
    private static readonly int[] s_dungeons = [37, 35, 43, 41, 36, 39, 44, 42, 45, 46];
    private const int LastClimb = 59, FirstOfThem = 36, LastOfThem = 61;   // (some ordinary packs have a 35 that is something else)

    private static readonly HashSet<string> s_read = new();   // files that were played before: from now on they begin at once
    private Func<MusicTrack, IEnumerable<int>> _others;
    private bool _isOurs;
    private int[] _recordings = [];
    private OwnFight _singer;
    private string _song;
    private int _sung, _from;
    private bool _again;

    private static int BossOf(BossFight fight) => fight switch
    {
        ReceptionFight => 47, LanmolasFight or VendFight => 48, AgahnimFight => 49, ArrghusFight or LiftFight => 50, HelmasaurFight or CriticFight => 51, VitreousFight => 52,
        HenFight => 53, KholdstareFight or ChefFight => 54, MoldormFight => 55, BlindFight or DiscoFight => 56, VacuumFight => 57, AuditFight => 58, _ => 0,
    };

    private void AskForRecordings()
    {
        _others = Game.Sound.Recordings;
        _recordings = [];
        Game.Sound.Recordings = OfTheTower;
        _isOurs = true;
    }

    private void AskNoMore()
    {
        if (_isOurs && Game.Sound.Recordings is { } now && now.Equals((Func<MusicTrack, IEnumerable<int>>)OfTheTower))
        {
            Game.Sound.Recordings = _others;
        }
        (_isOurs, _others) = (false, null);
    }

    private IEnumerable<int> OfTheTower(MusicTrack track) => track == _playing ? _recordings : [];

    // the tune is about to be asked for: which recordings would be better here?
    private void ChooseRecordings()
    {
        _recordings = [];
        if ((Tower.Here ?? Tower.Trip?.To) is not { Number: > 0 } floor || Instead != null || !Enumerable.Range(FirstOfThem, LastOfThem - FirstOfThem + 1).Any(Game.Sound.HasRecording))
        {
            return;
        }
        if (_playing == s_blocks[floor.House])
        {
            _recordings = floor.Number > 95 ? [LastClimb, s_dungeons[floor.House]] : [s_dungeons[floor.House]];
        }
        else if (_playing == MusicTrack.Boss && Boss.Waiting(floor) is { } fight)
        {
            _recordings = [BossOf(fight)];
        }
        _recordings = [.. _recordings.Where(number => !Soundtrack.IsSilent("pack:" + number))];
    }

    // ---- the songs

    // He has a song, and it is not his turn yet: he sings when Link stands before him.
    private static bool WaitsToSing(Floor floor) => Options.Songs && Tower.Here != floor && Boss.Waiting(floor) is OwnFight own && !IsChosen(own);

    private OwnFight Singer => Options.Songs && _playing == MusicTrack.Boss && _wait == 0 && !IsChosen(Tower.Part<Boss>().Fight) ? Tower.Part<Boss>().Fight as OwnFight : null;

    // each frame, and right before the boss's tune is asked for (which then waits behind the song)
    private void Sing(bool begins = false)
    {
        var singer = Singer;
        // It ends when the game has asked for another tune, which then follows at once. (Stopped sooner, the boss's own tune
        // would be heard for a moment: when he is beaten, and while Link falls.)
        if (_song != null && (!Options.Songs || singer != null && singer != _singer || !begins && Song(Game.Sound.LastMusic) && Game.Sound.LastMusic != MusicTrack.Boss))
        {
            StopSong();
            return;
        }
        if (singer == null || !begins && Game.Sound.LastMusic != MusicTrack.Boss)
        {
            return;
        }
        _sung++;
        var (file, again) = singer.Song;
        bool other = file != _song;
        if (!other && singer.Clock is int clock)
        {
            // his feet and the song keep the same beat: they are brought together at each beginning, and after a pause
            int off = ((clock - _from - _sung) % singer.Beats + singer.Beats) % singer.Beats;
            _again |= _sung >= singer.SongLasts || off > 3 && off < singer.Beats - 3;
            other = _again && singer.IsOnTheOne;
        }
        if (!other && !begins)
        {
            return;
        }
        string name = "song:" + file;
        if (Soundtrack.IsSilent(name))
        {
            return;   // (the boss's own tune plays)
        }
        string path = $"Content/Music/{file}.ogg";
        if (!Game.Sound.PlayMusicFile(Tower.Context, path, again))
        {
            Tower.Say("no song: " + path);
            Soundtrack.GaveNoSound(name);
            return;
        }
        bool isNew = s_read.Add(file);
        _again = isNew && singer.Clock != null;   // (it is read while the first beats go by: then once more, on the one)
        (_singer, _song, _sung, _from) = (singer, file, 0, singer.Clock ?? 0);
        Asked(isNew);
#if LAB
        Tower.Say($"{Tower.Frame}: song {file}, clock {_from}");
#endif
    }

#if LAB
    private int _heard = -1;

    // which file of the pack is really playing
    private void TellRecording()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        int now = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.ZeldaGame.Audio")).First(a => a != null).GetField("s_packActual", all)?.GetValue(null) is int number ? number : -2;
        if (_song != null && _sung == 150)
        {
            var audio = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.ZeldaGame.Audio")).First(a => a != null);
            dynamic read = audio.GetField("s_modPlaying", all)?.GetValue(null);
            object track = read?.GetType().GetProperty("Result").GetValue(read);
            var samples = (short[])track?.GetType().GetField("Samples").GetValue(track);
            Tower.Say($"{Tower.Frame}: song {_song} is read, {samples?.Length / 2} frames, at {audio.GetField("s_modPos", all)?.GetValue(null)}");
        }
        if (now != _heard)
        {
            Tower.Say($"{Tower.Frame}: song of the pack {_heard = now}, tune {_playing}, floor {Tower.Here?.Number}");
        }
    }
#endif

    private void StopSong()
    {
        if (_song == null)
        {
            return;
        }
        (_song, _singer, _again) = (null, null, false);
        Rise();
        Game.Sound.StopMusic();   // (what the game asked for last is heard now)
#if LAB
        Tower.Say($"{Tower.Frame}: song over, {Game.Sound.LastMusic}");
#endif
    }
}
