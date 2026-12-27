using Triforge.Api;

namespace HyruleBelow;

/// The tune of each block, asked for by the game's own number, so a music pack plays its recording. STUB: a first list;
/// captains, bosses, gardens and falls have no tune of their own yet.
internal sealed class Tunes : Part
{
    private static readonly MusicTrack[] s_blocks =
    [
        MusicTrack.HyruleCastle, MusicTrack.LightWorldDungeon, MusicTrack.DeathMountain, MusicTrack.LostWoods, MusicTrack.Soldiers,
        MusicTrack.DarkWorldDungeon, MusicTrack.SecretWay, MusicTrack.Pyramid, MusicTrack.DarkWorld, MusicTrack.HyruleCastle,
    ];

    private MusicTrack _asked;

    /// Another part's tune for now (a boss's, the garden's). Null: the block's own.
    public MusicTrack? Instead { get; set; }

    public override void Begin(bool resumed)
    {
        _asked = MusicTrack.None;
        Instead = null;
    }

    public override void Leave(Floor floor, Way way) => Instead = null;

    public override void Always()
    {
        if (Tower.Here is not { } floor)
        {
            return;
        }
        var tune = Instead ?? (floor.Number == 0 ? MusicTrack.LightWorld : s_blocks[floor.Block]);
        // again when the room's own entrance started its tune
        if (tune != _asked || Tower.Frame % 10 == 0 && Tower.Playing && Game.Sound.LastMusic != tune)
        {
            _asked = tune;
            Game.Sound.PlayMusic(tune);
        }
    }
}
