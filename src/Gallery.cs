using Triforge.Api;

// Whole storeys as pictures (kept on this PC only), to judge them.
public sealed partial class HyruleBelowMod
{
    void Gallery()
    {
        var land = new LandBack(); var looks = Arg("TP_LOOKS", Storeys.TenLooks).Split(','); string dir = Arg("TP_DIR", "gallery"); System.IO.Directory.CreateDirectory(dir);
        foreach (var q in Arg("TP_LIST").Split(',', StringSplitOptions.RemoveEmptyEntries)) { var a = q.Split(':').Select(int.Parse).ToArray(); var s = Storeys.Make((ulong)a[0], a[1], looks); var px = StoreyDraw.Picture(s, StoreyDraw.Define(s), out _, land.View.LightMips[0]); var b = new byte[px.Length * 4]; Buffer.BlockCopy(px, 0, b, 0, b.Length); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"{a[0]}_{a[1]}_{s.Name.Replace(' ', '-')}.raw"), b); }
        Finished = true;
    }
}
