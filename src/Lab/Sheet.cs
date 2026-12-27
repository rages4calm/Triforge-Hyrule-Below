using System.Runtime.InteropServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_SHEET=n: writes the pictures of floors 1 to n from above into the shots' folder, 512 x 512, 4 bytes a pixel
/// (tools/sheet.py puts them together). HB_TUNES=1: every change of the music in the log.
internal sealed class Sheet : Part
{
    private MusicTrack _last;

    public override void Always()
    {
        if (Tower.Frame == 20 && Lab.Number("SHEET", 0) is > 0 and var n)
        {
            string folder = Game.Launch.Get("OUT");
            for (int f = 1; f <= n; f++)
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
