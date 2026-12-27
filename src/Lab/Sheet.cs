using System.Runtime.InteropServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_SHEET=n (or from:to): writes the pictures of floors 1 to n from above into the shots' folder, 512 x 512, 4 bytes a
/// pixel (tools/sheet.py puts them together). HB_MAP=from:to: their plans as text in the log (MapText). HB_TUNES=1: every change of the music in the log. HB_CLOCK=1: every hour of the
/// world and its weather in the log. HB_DAYSPEED=n: the day goes n times faster.
internal sealed class Sheet : Part
{
    private MusicTrack _last;

    public Sheet()
    {
        Parts.All.OfType<Outside>().First().Speed = Lab.Number("DAYSPEED", 1);
        if (Lab.Has("CLOCK"))
        {
            Game.Events.Time.HourChanged.Subscribe(e => Tower.Say($"CLOCK at {Tower.Frame}: day {Game.Time.Day}, {Game.Time.Minutes % 1440 / 60:0.00} h, {(e.Jumped ? "a jump" : "even")}, {Game.Weather.Kind}, night {Tower.View.Night:0.00}, floor {Tower.FloorShown}"));
        }
    }

    public override void Always()
    {
        if (Tower.Frame == 20 && Lab.List("MAP") is [var map, ..])
        {
            for (int f = map[0]; f <= map[^1]; f++)
            {
                MapText.Say(Tower[f]);
            }
        }
        if (Tower.Frame == 20 && Lab.List("SHEET") is [var range, ..])
        {
            string folder = Game.Launch.Get("OUT");
            int n = range[^1];
            for (int f = range.Length > 1 ? range[0] : 1; f <= n; f++)
            {
                File.WriteAllBytes(Path.Combine(folder, $"{f:000}_{Tower[f].Storey.Name}.raw"), MemoryMarshal.AsBytes<uint>(Tower[f].Level.Px).ToArray());
            }
            Tower.Say($"SHEET: {n} floors");
        }
        if (Lab.Has("TUNES") && Game.Sound.LastMusic != _last)
        {
            _last = Game.Sound.LastMusic;
            Tower.Say($"TUNE at {Tower.Frame}: {_last}, floor {Tower.FloorShown}");
        }
    }
}
