using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_LISTEN=n: every n frames where he is and what was asked of the music, with the number of the sound's frame, so that
/// tools/listen.py can put it beside what is really in the run's sound (--WAV=file). With AUDIO='"soundEffects":false' before
/// tools/lab.sh nothing but music is in there.
/// HB_MUSICIS=frame:track,...: the game itself asks for this then (241: it fades out, 242: half as loud).
/// ("set": which songs the game believes the chip has: 0 the overworld's, 1 the rooms'.)
/// HB_LISTENS=0: how long nothing is heard (Tunes.Heard.cs) is counted in frames only, as if the lab were as slow as the game.
/// HB_MUSICON=frame:0,frame:1: the player switches the game's music off and on in its options.
internal sealed class Listen : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new Listen());
#pragma warning restore CA2255

    private static int s_frames;
    private static string s_last = "";

    public override bool OnStage => true;

    public override void Load()
    {
        Tunes.Each = Lab.Number("LISTENS", Tunes.Each);
        if (Lab.Has("LISTEN"))
        {
            Game.Events.Frame.Ended.Subscribe(_ => Write());
        }
    }

    public override void Always()
    {
        foreach (var ask in Lab.List("MUSICIS").Where(ask => ask[0] == Tower.Frame))
        {
            Game.Memory.music_control = (byte)ask[1];
            Tower.Say($"{Tower.Frame}: the game asks for the music {ask[1]}");
        }
        foreach (var option in Lab.List("MUSICON").Where(option => option[0] == Tower.Frame))
        {
            var config = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.ZeldaGame.Config") ?? a.GetType("Triforge.Config")).First(t => t != null);
            object all = config.GetProperty("Instance")?.GetValue(null) ?? config.GetField("Instance").GetValue(null);
            if (config.GetProperty("Music") is { } music)
            {
                music.SetValue(all, option[1] != 0);
            }
            else
            {
                config.GetField("Music").SetValue(all, option[1] != 0);
            }
            Tower.Say($"{Tower.Frame}: the music is switched {(option[1] != 0 ? "on" : "off")} in the options");
        }
    }

    private static void Write()
    {
        s_frames++;
        var floor = Tower.Here ?? Tower.Trip?.To;
        string now = $"{(Tower.Climb == null ? "none" : Modes.Of(Tower.Climb))} {(floor == null ? "-" : floor.Number + (floor.IsGarden ? "g" : ""))} {(Tower.Riding ? Tower.Trip?.Way.ToString() ?? "ride" : Tower.Here == null ? "away" : "there")} {(int)Game.Sound.LastMusic}";
        if (s_frames % Lab.Number("LISTEN", 60) == 0 || now != s_last)
        {
            s_last = now;
            Tower.Say($"LISTEN {s_frames} {now} chip {Game.Memory.Byte(0x648)} module {Game.Memory.main_module_index:x2}/{Game.Memory.submodule_index:x2} at {Tower.Frame}, pending {Game.Memory.music_control:x2} plays {Game.Memory.music_unk1:x2} queued {Game.Memory.queued_music_control:x2} set {Game.Memory.flag_which_music_type}{(Tower.Stage ? " STAGE" : "")}{(Game.Sound.MusicOff ? " OFF" : "")}{(Tower.Part<Tunes>().Silence ? " SILENCE" : "")} bus {MusicClimbs.HasBus} heard {MusicClimbs.Heard}");
        }
    }
}
