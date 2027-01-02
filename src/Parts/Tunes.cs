using Triforge.Api;

namespace HyruleBelow;

/// The tune of each place in the tower, asked for by the game's own number, so a music pack plays its recording. A tune
/// that plays already goes on; another one comes after the old one has faded out.
internal sealed partial class Tunes : Part
{
    private const int Fade = 40;   // frames from the fade's command to the next tune
    private const int Once = 300;

    private static readonly MusicTrack[] s_blocks =
    [
        MusicTrack.HyruleCastle, MusicTrack.LightWorldDungeon, MusicTrack.FortuneTeller, MusicTrack.Sanctuary, MusicTrack.Cave,
        MusicTrack.DarkWorldDungeon, MusicTrack.CrystalMaiden, MusicTrack.LightWorldDungeon, MusicTrack.Pyramid, MusicTrack.HyruleCastle,
    ];

    private static bool IsForRooms(MusicTrack track) => (int)track is >= 0x10 and <= 0x1f;   // (the others are for outdoors and for the end)

    private MusicTrack _before, _playing, _next;
    private int _wait, _once;
    private byte _queued;

    /// Another part's tune for now, until he leaves this floor. Null: the place's own.
    public MusicTrack? Instead { get; set; }

    /// No tune at all for now, until he leaves this floor.
    public bool Silence { get; set; }

    /// The tune that plays, or is about to.
    public MusicTrack Tune => _wait > 0 ? _next : _playing;

    public override void Begin(bool resumed)
    {
        StopSong();
        AskNoMore();
        AskForRecordings();
        _before = Song(Game.Sound.LastMusic) ? Game.Sound.LastMusic : MusicTrack.None;
        _queued = Game.Memory.queued_music_control;
        _playing = _next = MusicTrack.None;
        _wait = _once = 0;
        Instead = null;
        Silence = false;
        ListenAnew();
    }

    public override void Leave(Floor floor, Way way) => (Instead, Silence, Record) = (null, false, null);

    public override void Always()
    {
        // every room is entered like one of the game's own: without this its entrance would start its tune each time
        Game.Memory.queued_music_control = 0;
        Sing();
        SeePack();
        Choose();
#if LAB
        TellRecording();
#endif
        if (Silence)
        {
            if (_playing != MusicTrack.None || Tower.Frame % 30 == 0 && Song(Game.Sound.LastMusic))
            {
                Game.Sound.FadeOutMusic();
                _playing = MusicTrack.None;
                _wait = 0;
            }
            return;
        }
        // a tune that is played once (a boss's end) is heard to its end, then the place's own comes back
        if (Game.Sound.LastMusic is MusicTrack.Fanfare or MusicTrack.BossBeaten or MusicTrack.MasterSword)
        {
            if (++_once < Once)
            {
                return;
            }
            _once = 0;
            _next = Want();
            Start();
            return;
        }
        _once = 0;
        var want = Want();
        if (want != MusicTrack.None && want != Tune)
        {
            _next = want;
            if (_playing == MusicTrack.None)
            {
                Start();
            }
            else if (_wait == 0)
            {
                _wait = Fade;
                Game.Sound.FadeOutMusic();
            }
        }
        if (_wait > 0)
        {
            if (--_wait == 0)
            {
                Start();
            }
        }
        // the room's own entrance, or a fanfare, has put another tune in its place
        else if (Tower.Frame % 10 == 0 && Tower.Playing && _playing != MusicTrack.None && Song(Game.Sound.LastMusic) && Game.Sound.LastMusic != _playing)
        {
            Start();
        }
        else
        {
            Listen();
        }
    }

    public override void End()
    {
        ChooseNoMore();
        StopSong();
        AskNoMore();
        if (Game.Memory.queued_music_control == 0)
        {
            Game.Memory.queued_music_control = _queued;
        }
        // where he goes the game mostly asks for a tune itself; if it does not, the one from before comes back
        if (_before != MusicTrack.None && IsForRooms(_before) && _playing != MusicTrack.None && Game.Sound.LastMusic == _playing && _before != _playing)
        {
            Game.Sound.PlayMusic(_before);
        }
        else if (_wait > 0)
        {
            Game.Sound.RaiseMusic();
        }
        _playing = MusicTrack.None;
        _wait = 0;
        Instead = null;
    }

    private void Start()
    {
        _playing = _next == MusicTrack.None ? Want() : _next;
        _next = _playing;
        _wait = 0;
        if (_playing != MusicTrack.None)
        {
            Asked();
            ChooseRecordings();
            Sing(true);
            Prepare();
            Game.Sound.PlayMusic(_playing);
        }
    }

    // on his way he hears already where he is going; None: as it is
    private MusicTrack Want()
    {
        if (Tower.Trip is Journey { Way: Way.Dive })
        {
            return MusicTrack.HyruleCastle;
        }
        if ((Tower.Here ?? Tower.Trip?.To) is not { } floor)
        {
            return MusicTrack.None;
        }
        if (Instead is { } other)
        {
            return other;
        }
        if (floor.Number == 0)
        {
            return MusicTrack.HyruleCastle;
        }
        if (floor.Kind == FloorKind.Roof && Tower.Here == null)
        {
            return MusicTrack.None;   // (it is quiet up there at first)
        }
        if (floor.IsGarden || floor.IsCalmRoof)
        {
            return MusicTrack.FairyFountain;
        }
        if (WaitsToSing(floor))
        {
            return MusicTrack.None;
        }
        if (floor.Kind is FloorKind.Captain or FloorKind.Boss or FloorKind.Roof && !floor.Record.Open)
        {
            return floor.Kind switch { FloorKind.Captain => MusicTrack.ZeldaRescue, FloorKind.Roof => MusicTrack.GanonFight, _ => MusicTrack.Boss };
        }
        return s_blocks[floor.House];
    }

    private static bool Song(MusicTrack track) => (int)track is > 0 and < 0xf0;
}
