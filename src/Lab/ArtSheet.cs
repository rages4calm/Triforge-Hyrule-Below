using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_ART=CE:5:6 (a sprite's number, palettes): all 512 tiles of its pictures as a raw picture beside the shots.
/// HB_CAP=n: he has n heart containers, as many as a climber should have there (3 and one for each boss).
internal sealed class ArtSheet : Part
{
    private bool _done;

    public override void Arrive(Floor floor, Way way)
    {
        if (Lab.Number("CAP", 0) is > 0 and var hearts)
        {
            Game.Memory.link_health_capacity = (byte)(hearts * 8);
            Game.Memory.link_health_current = (byte)(hearts * 8);
        }
    }

    public override void Always()
    {
        if (_done || !Lab.Has("ART") || Tower.Here == null)
        {
            return;
        }
        _done = true;
        foreach (string one in Lab.Text("ART").Split(','))
        {
            var parts = one.Split(':');
            var id = (SpriteId)Convert.ToInt32(parts[0], 16);
            var art = BossArt.Of(id);
            foreach (string palette in parts.Skip(1))
            {
                int p = Convert.ToInt32(palette, 16);
                var px = new uint[128 * 256];
                for (int t = 0; t < 512; t++)
                {
                    var piece = art.Piece(p << 9 | t, false).GetPixels();
                    for (int k = 0; k < 64; k++)
                    {
                        px[(t / 16 * 8 + k / 8) * 128 + t % 16 * 8 + k % 8] = piece[k];
                    }
                }
                File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT") ?? ".", $"art_{parts[0]}_{palette}.raw"), System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan()).ToArray());
            }
        }
        Tower.Say("ART written");
    }
}
