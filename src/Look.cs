using System.Diagnostics;
using Triforge.Api;

// Pictures for judging the look: a stack of storeys of one section, Link on the top one, the view under it.
public sealed partial class HyruleBelowMod
{
    static Storey Section(string kind, int n)
    {
        var s = new Storey(); bool odd = (n & 1) != 0;
        void Stairs(int xa, int xb, int top) { s.StairsUp(odd ? xa : xb, top); s.StairsDown(odd ? xb : xa, top); }
        void Mirror(Action<Func<int, int, int>> put) { put((x, w) => x); put((x, w) => 64 - x - w); }
        void Columns(int x, int y) => Mirror(m => s.Piece(1, 0x39, m(x, 2), y)); void Pots(int x, int y) => Mirror(m => s.Pots.Add((m(x, 2), y))); void Torches(int x, int y) => Mirror(m => s.Torches.Add((m(x, 2), y)));
        void WallTorches(int x, int top) => Mirror(m => s.Piece(1, 0x55, m(x, 4), top + 1));
        switch (kind)
        {
            case "keep":   // one octagon
                s.Hall(18, 16, 28, 26, 10).Walls(); Stairs(26, 34, 12); if (n % 3 == 0) s.Hole(28, 26, 8, 6); else if (n % 3 == 1) { s.Hole(23, 26, 6, 6); s.Hole(35, 26, 6, 6); s.Chests.Add((31, 28)); } else { Columns(23, 22); Columns(23, 33); s.Chests.Add((31, 28)); }
                Torches(22, 19); Pots(27, 38); break;
            case "twin":   // two octagons and the passage between them
                s.Hall(8, 14, 20, 24, 8).Hall(36, 14, 20, 24, 8).Way(28, 23, 8, 6).Walls(); s.StairsUp(odd ? 14 : 44, 10); s.StairsDown(odd ? 44 : 14, 10); Mirror(m => s.Hole(m(14, 8), 23, 8, 6)); Torches(10, 20); Torches(24, 20); Columns(12, 31); s.Chests.Add((odd ? 45 : 17, 33)); Pots(23, 34); break;
            case "cross":
                s.Hall(20, 20, 24, 24).Way(26, 8, 12, 12).Way(26, 44, 12, 12).Way(8, 26, 12, 12).Way(44, 26, 12, 12).Walls(); Stairs(26, 34, 4); s.Hole(28, 28, 8, 8); Columns(22, 22); Columns(22, 38); Torches(27, 47); Mirror(m => s.Chests.Add((m(10, 2), 31))); break;
            case "ring":   // a walk around an open shaft
                s.Hall(8, 10, 48, 46, 14).Walls(); Stairs(22, 38, 6); s.Hole(20, 21, 24, 24); if (n % 3 != 0) s.Island(27, 28, 10, 10).Island(29, 38, 6, 7); Torches(17, 18); Torches(17, 46); Columns(12, 31); Pots(24, 50); if (n % 3 != 0) s.Chests.Add((31, 32)); break;
            case "garden":   // the rest floor: a walled garden and a balcony
                s.Hall(10, 8, 44, 32, 10).Way(26, 40, 12, 4).Open(20, 44, 24, 10).Walls().Grass(0, 0, 64, 40); s.StairsUp(odd ? 20 : 40, 4); s.StairsDown(odd ? 40 : 20, 4); Torches(21, 45); Torches(21, 51);
                void Stamp(int sx, int sy, int w, int h, int x, int y) => s.Stamps.Add((sx, sy, w, h, x, y));
                Stamp(432, 1872, 176, 184, 168, 96); Stamp(432, 1904, 16, 40, 240, 280); Stamp(592, 1904, 16, 40, 256, 280);                             // the weathercock's square and its way to the balcony
                foreach (int x in new[] { 92, 356 }) Stamp(1872, 1840, 64, 80, x, 100); foreach (int x in new[] { 144, 352 }) Stamp(1960, 1840, 16 + 8, 80, x - (x < 256 ? 8 : -8), 188);
                foreach (int x in new[] { 96, 392 }) foreach (int y in new[] { 200, 232 }) Stamp(1872, 1936, 16, 24, x + 4, y); Stamp(1888, 1920, 32, 64, 184, 288 - 8); Stamp(1888, 1920, 32, 64, 304, 288 - 8); Stamp(1888, 1920, 32, 64, 216, 76 - 12); break;
            case "arena":   // the boss floor: a platform under the open sky
                s.Open(14, 14, 36, 30).Walls(); if (n % 10 == 5) s.Hole(29, 26, 6, 6); Torches(16, 16); Torches(16, 40); break;
        }
        return s;
    }

    static readonly (float High, float Size, float Much)[] s_layers = [(16, 7f, .16f), (31, 9f, .20f), (46, 12f, .30f)];   // cloud layers: at which floor, how big, how much of the sky
    byte[] _attr; Storey[] _stack; TowerView _view; readonly uint[] _vpx = new uint[LandBack.W * LandBack.H]; double _vms; int _vn; float _look0;
    void Look()
    {
        ReadPlan(); int floor = (int)_plan[0].Floor; var looks = Arg("TP_LOOKS", "31").Split(','); var t = Stopwatch.StartNew(); _stack = new Storey[ArgI("TP_BELOW", 5) + 1]; var land = new LandBack(); land.View.TowerX = ArgI("TP_X", 2048); land.View.TowerY = ArgI("TP_Y", 1730);
        _view = new TowerView(land.View) { Threads = 4 };
        var kinds = Arg("TP_KIND", "keep").Split(',');
        for (int j = 0; j < _stack.Length; j++)
        {
            var s = _stack[j] = Section(kinds[Math.Min(j, kinds.Length - 1)], floor - j); s.Look = looks[Math.Max(0, floor - j - 1) / 10 % looks.Length]; var d = StoreyDraw.Define(s); double a = t.Elapsed.TotalMilliseconds; var px = StoreyDraw.Picture(s, d, out var attr, land.View.LightMips[0]); _view.Levels.Add(TowerView.Make(px, s.M, Enumerable.Range(0, 4096).Where(i => StoreyDraw.Own(s, i)))); if (j == 0) _attr = attr; if (j > 0 && kinds[Math.Min(j, kinds.Length - 1)] is "garden" or "arena") _view.Levels[j - 1].Wall = _view.Levels[j - 1]; Say($"storey {floor - j}: {t.Elapsed.TotalMilliseconds - a:F1} ms, {s.Pieces.Count} pieces");
            if (j == 0) Game.World.Rooms[(RoomId)Mid].Set(d);
        }
        var side = new RoomDefinition(); side.CopyLookFrom(StoreyDraw.Define(_stack[0])); side.Layout = RoomLayout.OneRoom; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) Game.World.Rooms[(RoomId)(Mid + dx + dy * 16)].Set(side.Clone());
        Game.World.Rooms.SetBigRoom((RoomId)(Mid - 17), 3, 3); _view.Prepare(); for (int j = _stack.Length - 1; j >= 0; j--) if (_view.Levels[j].Stone == 0) _view.Levels[j].Stone = j + 1 < _stack.Length && _view.Levels[j + 1].Stone != 0 ? _view.Levels[j + 1].Stone : 0xff808080;
        Game.Events.World.RoomDrawn.Subscribe(e =>
        {
            int room = (int)e.Room.Id; if (room >> 8 != Bank) return; var m = Game.Memory; for (int i = 0; i < 4096; i++) m.Set_dung_bg1(i, None);
            if (room != Mid) { for (int i = 0; i < 4096; i++) m.Set_dung_bg2(i, None); return; }
            StoreyDraw.Tiles(_stack[0], i => m.Get_dung_bg2(i), (i, w) => m.Set_dung_bg2(i, w)); for (int i = 0; i < 4096; i++) if (_stack[0].M[i] is Storey.Air or Storey.Pit) Game.World.Tiles.SetInRoom((RoomId)room, i & 63, i >> 6, TileBehavior.Pit);
        });
        Game.Events.Frame.Ended.Subscribe(e =>
        {
            if (!Game.World.IsPlaying || !Game.World.IsIndoors) return; if ((int)(Game.World.Room ?? 0) >> 8 != Bank) { if (++_out % 60 == 30) { var at = Arg("TP_AT", "15:16").Split(':'); Game.World.Rooms.Enter((RoomId)Mid, int.Parse(at[0]), int.Parse(at[1])); } return; }
            _n++; var p = _plan.LastOrDefault(q => q.At <= _n); if (p.Floor == 0) p = _plan[0]; var r = Game.World.Rooms[(RoomId)Mid]; var v = _view; v.CamX = Game.Camera.X + 128 - r.WorldX(0); v.CamY = Game.Camera.Y + 113 - r.WorldY(0);   // (the picture shows a room's row one line higher)
            v.Time = _n / 60f;
            float rise = 1 - MathF.Exp(-p.Floor / 45f), k = 2.05f + 7.2f * rise / (1 - MathF.Exp(-100 / 45f)), away = Math.Clamp(p.Floor / 60f, 0, 1); away *= away * (3 - 2 * away); v.Depth = (k - 1) * v.F; land.View.TowerX = ArgI("TP_X", 2048) * (1 - away) + 2048 * away; land.View.TowerY = ArgI("TP_Y", 1730) * (1 - away) + 2900 * away; (v.Night, v.Dusk, v.Dark) = (p.Night, p.Dusk, p.Dark); v.Vp = ArgI("TP_VP", 170); v.F = ArgI("TP_F", 420); v.Haze = ArgI("TP_HAZE", 30) / 100f; v.HazeMore = ArgI("TP_MORE", 30) / 100f; v.Soft = ArgI("TP_SOFT", 100) / 100f; v.Lamps = land.View.Lamps; v.Threads = ArgI("TP_THREADS", 4);
            v.Clouds = s_layers.Where(c => c.High < p.Floor - .3f).OrderBy(c => c.High).Select(c => ((p.Floor - c.High) * v.Step, c.Size, c.Much)).ToArray();
            var w = Stopwatch.StartNew(); v.Render(_vpx, LandBack.W, LandBack.H, LandBack.Left, LandBack.Top);
            for (int part = 0; part < LandBack.H / 32; part++) { var a = new uint[LandBack.W * 32]; Array.Copy(_vpx, part * 32 * LandBack.W, a, 0, a.Length); Game.Graphics.DrawBackdrop(new ModImage(LandBack.W, 32, a), 0, LandBack.Left, LandBack.Top + part * 32); }
            if (_n > 60) { _vms += w.Elapsed.TotalMilliseconds; if (++_vn % 100 == 0) { Say($"view {_vms / 100:F2} ms a frame: below {v.Cost[0] / 1e6:F2}, sky {v.Cost[1] / 1e6:F2}, tower {v.Cost[2] / 1e6:F2}; rays out {v.Count[0] / 100}, in {v.Count[1] / 100}, steps {v.Count[2] / 100}, wall hits {v.Count[3] / 100}"); Array.Clear(v.Count); _vms = 0; Array.Clear(v.Cost); } }
        });
    }
}
public sealed partial class HyruleBelowMod
{
    // the pixels of the diagonals' columns (outermost tile first), as letters by color
    void Diagonals()
    {
        foreach (var look in Arg("TP_LOOKS", "31,8B").Split(','))
        {
            var s = new Storey { Look = look }; s.Hall(18, 16, 28, 26, 10).Walls(); var px = StoreyDraw.Picture(s, StoreyDraw.Define(s), out _); Say($"LOOK {look}");
            foreach (var p in s.Pieces.Where(p => p.Family == 1 && p.Id is 0x0d or 0x0e or 0x0f or 0x10))
            {
                bool up = p.Id is 0x0d or 0x10; int i = 4, x = p.X + i, y = up ? p.Y - i : p.Y + i; var names = new Dictionary<uint, char>(); Say($"piece {p.Id:X2} column at {x},{y}");
                for (int r = 0; r < 40; r++) { var line = ""; for (int c = -8; c < 16; c++) { uint v = px[(y * 8 + r) * 512 + x * 8 + c]; line += v >> 24 == 0 ? '.' : names.TryGetValue(v, out var n) ? n : names[v] = (char)('a' + names.Count); if (c == -1 || c == 7) line += ' '; } Say(line + (r % 8 == 7 ? "  --" : "")); }
                Say(string.Join(" ", names.Select(n => $"{n.Value}={n.Key & 255},{n.Key >> 8 & 255},{n.Key >> 16 & 255}")));
            }
        }
    }
}
