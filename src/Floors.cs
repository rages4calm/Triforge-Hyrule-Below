using System.Diagnostics;
using System.Globalization;
using Triforge.Api;
using Buttons = Triforge.Api.Buttons;

public sealed partial class HyruleBelowMod
{
    const int Bank = 52, Mid = Bank * 256 + 0x22; const ushort None = 0x1ec;
    LandBack _land; int _n;
    // the plan of a run: "frame:floor:night:dusk:dark:fog,..." - what the view shows from that frame on
    (int At, float Floor, float Night, float Dusk, float Dark, float Fog)[] _plan;

    void ReadPlan() => _plan = Arg("TP_PLAN", "0:1").Split(',').Select(p => p.Split(':').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray()).Select(a => ((int)a[0], a[1], a.Length > 2 ? a[2] : 0, a.Length > 3 ? a[3] : 0, a.Length > 4 ? a[4] : 0, a.Length > 5 ? a[5] : 0)).ToArray();

    // a 3 x 3 big room: one of the game's own rooms in the middle, nothing around it
    private void View()
    {
        ReadPlan(); var look = Game.World.Rooms[(RoomId)Convert.ToInt32(Arg("TP_ROOM", "31"), 16)].Definition; var t = Stopwatch.StartNew();
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var d = dx == 0 && dy == 0 ? look.Clone() : new RoomDefinition();
                if (dx != 0 || dy != 0) { d.CopyLookFrom(look); d.Layout = RoomLayout.OneRoom; d.Tag1 = d.Tag2 = 0; }
                Game.World.Rooms[(RoomId)(Mid + dx + dy * 16)].Set(d);
            }
        Game.World.Rooms.SetBigRoom((RoomId)(Mid - 17), 3, 3); Say($"rooms set in {t.Elapsed.TotalMilliseconds:F1} ms");
        Game.Events.World.RoomDrawn.Subscribe(e => Drawn((int)e.Room.Id));
        Game.Events.Frame.Ended.Subscribe(e => Each());
    }

    private void Drawn(int room)
    {
        if (room >> 8 != Bank) return;
        var m = Game.Memory; var t = Stopwatch.StartNew(); int n = 0;
        if (room != Mid) { for (int i = 0; i < 4096; i++) { m.Set_dung_bg2(i, None); m.Set_dung_bg1(i, None); } }
        else
        {
            var open = new bool[4096]; var next = new Queue<int>(); ushort outside = new[] { 0, 63, 4032, 4095 }.Select(i => m.Get_dung_bg2(i)).GroupBy(v => v).MaxBy(g => g.Count()).Key;
            void Look(int x, int y) { int i = y * 64 + x; if (x is < 0 or > 63 || y is < 0 or > 63 || open[i] || m.Get_dung_bg2(i) != outside) return; open[i] = true; next.Enqueue(i); }
            for (int k = 0; k < 64; k++) { Look(k, 0); Look(k, 63); Look(0, k); Look(63, k); }
            while (next.TryDequeue(out int i)) { int x = i % 64, y = i / 64; Look(x + 1, y); Look(x - 1, y); Look(x, y + 1); Look(x, y - 1); }
            for (int i = 0; i < 4096; i++) if (open[i]) { n++; m.Set_dung_bg2(i, None); m.Set_dung_bg1(i, None); Game.World.Tiles.SetInRoom((RoomId)room, i % 64, i / 64, TileBehavior.Solid); }
            Say($"room {room:X} drawn: outside tile {outside:X}, {n} emptied, {t.Elapsed.TotalMilliseconds:F1} ms");
        }
    }

    private void Each()
    {
        if (!Game.World.IsPlaying || !Game.World.IsIndoors || (int)(Game.World.Room ?? 0) >> 8 != Bank) return;
        _land ??= new LandBack(); _n++; int f = _n; var p = _plan.LastOrDefault(q => q.At <= f); if (p.Floor == 0) p = _plan[0];
        var r = Game.World.Rooms[(RoomId)Mid]; var v = _land.View;
        v.LookX = Game.Camera.X + 128 - r.WorldX(256); v.LookY = Game.Camera.Y + 112 - r.WorldY(256); v.Time = _n / 60f; v.Height = p.Floor * 40; (v.Night, v.Dusk, v.Dark, v.Fog) = (p.Night, p.Dusk, p.Dark, p.Fog);
        if (Arg("TP_LAND") != "0") _land.Draw();
        if (_n % 120 == 0) Say($"frame {f}: land {_land.Average:F2} ms a frame, camera {Game.Camera.X},{Game.Camera.Y} link {Game.Link.X},{Game.Link.Y} gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
    }
}
