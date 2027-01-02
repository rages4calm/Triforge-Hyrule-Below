using Triforge.Api;

namespace HyruleBelow;

// The lamps are blown out for some seconds: everybody sees a round of floor around himself, and what shines by itself.
internal sealed partial class Hand
{
    private const int DarkFor = 400, Cell = 2;

    private int _dark;

    private static readonly PictureStyle s_night = new() { InFront = true, Priority = 3, FootY = 9000, Scale = Cell, PivotX = 0, PivotY = 0 };
    private static uint[] s_px = [];
    private static byte[] s_shine = [];

    private void DrawDark(Floor floor)
    {
        if (_dark == 0)
        {
            return;
        }
        float strong = Math.Min(1, Math.Min((DarkFor - _dark) / 24f, _dark / 50f));
        // what is seen of the room, and a little more: on the next frame it is somewhere else
        var seen = Crew.IsMany && Game.Players.HaveViews ? (X: floor.ToWorldX(-64), Y: floor.ToWorldY(-48), Width: 640, Height: 608) : Game.World.View;
        int left = (seen.X - 16) & ~1, top = (seen.Y - 16) & ~1, w = (seen.Width + 34) / Cell, h = (seen.Height + 34) / Cell;
        if (s_px.Length != w * h)
        {
            (s_px, s_shine) = (new uint[w * h], new byte[w * h]);
        }
        Array.Clear(s_shine);
        // (higher up it is darker)
        int reach = 58 - floor.Number / 8;
        for (int k = 0; k < Crew.Count; k++)
        {
            if (Crew.Stands(Crew.All[k]))
            {
                Shine(Crew.All[k].X + 8 - left, Crew.All[k].Y + 14 - top, reach, w, h);
            }
        }
        foreach (var (x, y, far) in Lights)
        {
            Shine(floor.ToWorldX(x) - left, floor.ToWorldY(y) - top, far, w, h);
        }
        foreach (var (x, y) in floor.Storey.Torches)
        {
            Shine(floor.ToWorldX(x * 8 + 8) - left, floor.ToWorldY(y * 8 + 6) - top, 22, w, h);   // (they still glow)
        }
        if (floor.Storey.HasUp)
        {
            Shine(floor.ToWorldX(floor.Storey.Up.X * 8 + 16) - left, floor.ToWorldY(floor.Storey.Up.Y * 8 + 20) - top, 34, w, h);
        }
        for (int k = 0; k < s_px.Length; k++)
        {
            s_px[k] = (uint)((208 - s_shine[k] * 26) * strong) << 24 | 0x200c0c;
        }
        Game.Graphics.DrawWorld(new ModImage(w, h, s_px), 0, left, top, s_night);
    }

    // in steps, as a console does it: 0 dark to 8 as by day
    private static void Shine(float x, float y, float reach, int w, int h)
    {
        float cx = x / Cell, cy = y / Cell, r = reach / Cell;
        int x0 = Math.Max(0, (int)(cx - r)), x1 = Math.Min(w - 1, (int)(cx + r) + 1), y0 = Math.Max(0, (int)(cy - r)), y1 = Math.Min(h - 1, (int)(cy + r) + 1);
        for (int j = y0; j <= y1; j++)
        {
            for (int i = x0; i <= x1; i++)
            {
                float dx = i + .5f - cx, dy = (j + .5f - cy) * 1.15f, far = 1 - MathF.Sqrt(dx * dx + dy * dy) / r;
                if (far > 0)
                {
                    s_shine[j * w + i] = (byte)Math.Max(s_shine[j * w + i], Math.Min(8, (int)MathF.Ceiling(far * 2.4f * 8)));
                }
            }
        }
    }
}
