using System.IO;
using Triforge.Api;

// private: the building pieces of a look as a sheet (raw rgb; labels by python) - this PC only
public sealed partial class HyruleBelowMod
{
    void Kit()
    {
        bool done = false;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (done || !Game.World.IsPlaying) return; done = true;
            foreach (var h in Arg("TP_LIST").Split(','))
            {
                int room = Convert.ToInt32(h, 16); const int Cell = 88, Cols = 18; var ids = new List<(int F, int Id, int Sx, int Sy)>();
                foreach (int i in new[] { 1, 2, 3, 4, 0x61, 0x62, 0x63, 0x64, 7, 8, 0x67, 0x68, 0x27, 0x28, 0x29, 0x2a, 0x2b, 0x2c, 0x2d, 0x2e, 0x6a, 0x6b, 0xa4, 0xc0, 0xc2, 0xc3, 0x22, 0x69, 0x5f, 0x8a, 0x39, 0x3d, 0x75, 0x87, 0x5e, 0x5d, 0x88, 0x33, 0x34, 0x70, 0x94, 0xba, 0xc4, 0xdb, 0xde, 0x38, 0x36, 0x37, 0x3a, 0x3b, 0x3e, 0x55, 0x56, 0x7f, 0x80, 0x81, 0x82, 0xb0, 0xb1, 0x8b, 0x8c, 0x8d, 0x8e, 0x2f, 0x30, 0x6c, 0x6d, 0x21, 0xc1, 0xdc, 0xdd, 0x4b, 0xb6, 0xb7 }) ids.Add((1, i, 1, 0));
                for (int i = 0; i < 0x40; i++) ids.Add((2, i, 0, 0));
                for (int i = 0; i < 0x80; i++) ids.Add((3, i, 0, 0));
                int rows = (ids.Count + Cols - 1) / Cols; var px = new byte[Cols * Cell * rows * Cell * 3]; Array.Fill(px, (byte)90); int n = 0;
                foreach (var (f, id, sx, sy) in ids)
                {
                    int cx = n % Cols * Cell, cy = n / Cols * Cell; n++; RoomObjectPicture p;
                    try { p = f == 1 ? Game.Graphics.Object((RoomId)room, (RoomObjectId)id, sx, sy) : f == 2 ? Game.Graphics.Object((RoomId)room, (RoomSingleObject)id) : Game.Graphics.Object((RoomId)room, (RoomSpecialObject)id); } catch (Exception e) { Say($"K {h} {f} {id:X2} fail {e.Message}"); continue; }
                    if (p.IsEmpty) { Say($"K {h} {f} {id:X2} empty"); continue; }
                    string solid = string.Join("/", Enumerable.Range(0, Math.Min(p.H, 10)).Select(y => string.Concat(Enumerable.Range(0, Math.Min(p.W, 12)).Select(x => !p.Drawn[x, y] ? '.' : p.Solid[x, y] ? '#' : 'o'))));
                    Say($"K {h} {f} {id:X2} {p.W}x{p.H} at {p.X0},{p.Y0} {solid}");
                    for (int y = 0; y < Math.Min(p.H * 8, Cell - 10); y++) for (int x = 0; x < Math.Min(p.W * 8, Cell - 2); x++) { uint c = p.Rgba[y * p.W * 8 + x]; if (c >> 24 < 128) continue; int o = ((cy + 10 + y) * Cols * Cell + cx + x) * 3; px[o] = (byte)c; px[o + 1] = (byte)(c >> 8); px[o + 2] = (byte)(c >> 16); }
                }
                File.WriteAllBytes(Path.Combine(Arg("TP_OUT"), $"kit_{h}.rgb"), px); File.WriteAllLines(Path.Combine(Arg("TP_OUT"), $"kit_{h}.txt"), ids.Select(i => $"{i.F}:{i.Id:X2}"));
            }
            Say("DONE");
        });
    }
}
