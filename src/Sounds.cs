using Triforge.Api;

// For the trailer: TP_SOUND=FRAME:KIND NUMBER,... plays the game's own sounds at exact frames of play (e effect, m tune, a ambient; numbers in hex, m00 stops the tune).
public sealed partial class HyruleBelowMod
{
    void Sounds()
    {
        var list = Arg("TP_SOUND").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(q => q.Split(':')).Select(q => (At: int.Parse(q[0]), Kind: q[1][0], Number: Convert.ToInt32(q[1][1..], 16))).OrderBy(q => q.At).ToArray(); int n = 0, k = 0;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (n == 0 && !Game.World.IsPlaying) return; n++;
            for (; k < list.Length && list[k].At <= n; k++) { var (_, kind, number) = list[k]; if (kind == 'e') Game.Sound.PlayEffect((SoundEffect)number); else if (kind == 'a') Game.Sound.PlayAmbient((AmbientSound)number); else if (number == 0) Game.Sound.FadeOutMusic(); else Game.Sound.PlayMusic((MusicTrack)number); }
        });
    }
}
