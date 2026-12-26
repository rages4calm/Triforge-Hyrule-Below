using System.Diagnostics;
using Triforge.Api;

// The view in the game: the world's pictures of the player's own game, drawn by LandView behind the room each frame
internal sealed class LandBack
{
    public const int W = 576, H = 256, Left = -160, Top = -8, Strip = 32;
    readonly uint[] _px = new uint[W * H];
    readonly ModImage[] _now = new ModImage[H / Strip];
    public readonly LandView View;
    public double Ms, MsAll; public int Frames;

    public LandBack()
    {
        var t = Stopwatch.StartNew(); View = new LandView(World(0), World(0x40)) { Threads = HyruleBelowMod.ArgI("TP_THREADS", 4) };
        View.Lamps = Lamps(); HyruleBelowMod.Say($"land made in {t.ElapsedMilliseconds} ms, {View.Lamps.Length} lamps");
    }

    static uint[] World(int first)
    {
        var px = new uint[4096 * 4096];
        for (int id = 0; id < 64; id++)
        {
            var a = Game.Graphics.AreaPicture((AreaId)(first + id), 0, 0, 32, 32).GetPixels();
            for (int y = 0; y < 512; y++) Array.Copy(a, y * 512, px, (id / 8 * 512 + y) * 4096 + id % 8 * 512, 512);
        }
        return px;
    }

    // the lit windows at night: at the doors of the game's own list of entrances
    static (int, int, int, uint)[] Lamps() => [];

    public void Draw()
    {
        var t = Stopwatch.StartNew();
        View.Render(_px, W, H, Left, Top, Strip, part => { var a = new uint[W * Strip]; Array.Copy(_px, part * Strip * W, a, 0, a.Length); _now[part] = new ModImage(W, Strip, a); });
        for (int i = 0; i < _now.Length; i++) Game.Graphics.DrawBackdrop(_now[i], 0, Left, Top + i * Strip);
        Ms = t.Elapsed.TotalMilliseconds; if (Frames++ > 30) MsAll += Ms;
    }
    public double Average => MsAll / Math.Max(1, Frames - 31);
}
