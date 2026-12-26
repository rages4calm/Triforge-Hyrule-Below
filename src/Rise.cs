using System.Diagnostics;
using Triforge.Api;

// The climb with random storeys: one room per floor, made while playing; the view behind it; stairs and falls as one
// movement of the eye; a robot that walks, and falls once from every floor it is told to.
public sealed partial class HyruleBelowMod
{
    sealed class Made { public Storey S; public TowerView.Level L; public bool[] Stand; }
    static readonly int[] s_rooms = Enumerable.Range(0x10, 0xE0).Where(n => (n & 15) != 0 && ((n >> 4) + n) % 2 == 0 && n is not (0x1B or 0x3F or 0xCE)).ToArray();
    static RoomId RoomOf(int floor) => (RoomId)(Bank << 8 | s_rooms[floor % s_rooms.Length]);
    static int IndexOf(int room) => room >> 8 == Bank ? Array.IndexOf(s_rooms, room & 255) : -1;
    readonly Dictionary<int, Made> _made2 = new(); LandBack _back; int _shown, _from, _to, _t, _base, _aimFor, _hold, _wait, _falls, _landX, _landY; int[] _way2; bool _falling, _toPit; readonly HashSet<int> _fell = new(); ActorPicture _linkPic; float _linkX, _linkY, _endX, _endY, _camX, _camY, _endCamX, _endCamY; double _worst2, _sum2, _viewSum, _viewWorst; int _n2, _viewN; readonly Dictionary<string, int> _kinds = new();
    (int, int, int) _was; int _was2, _quiet, _away, _awayFor; readonly Queue<string> _last16 = new();
    static float Smooth(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    int FloorAt(int room) { int i = IndexOf(room); if (i < 0) return -1; for (int f = _base - 8; f <= _base + 8; f++) if (f >= 0 && f % s_rooms.Length == i) return f; return -1; }

    void Rise()
    {
        _seed = (ulong)ArgI("TP_SEED", 1); _base = ArgI("TP_FLOOR", 1); _looks = Arg("TP_LOOKS", "31,8B,0E,C9,61").Split(','); ReadPlan(); Storeys.Roofs = Arg("TP_ROOF") == "1"; foreach (var q in Arg("TP_FIX").Split(',', StringSplitOptions.RemoveEmptyEntries)) Storeys.Fixed[int.Parse(q.Split(':')[0])] = q.Split(':')[1]; _back = new LandBack(); if (Arg("TP_PLANS") is { Length: > 0 } pl) for (ulong z = 1; z <= 60; z++) { var q = Storeys.Plan(z, int.Parse(pl), _looks); if (q.H <= 32) Say($"seed {z}: {q.Kind} x {q.X} height {q.H} cut {q.Cut} stairs {q.A} {q.B}"); } _view = new TowerView(_back.View) { Threads = ArgI("TP_THREADS", 4) };
        if (Arg("TP_FOES") + Arg("TP_BOSS") != "") Game.Rules.Enemies.LetSpritesWorkAnywhere();
        Game.Events.World.RoomDrawn.Subscribe(e =>
        {
            int f = FloorAt((int)e.Room.Id); if (f < 1 || !_made2.TryGetValue(f, out var a)) return; var m = Game.Memory; for (int i = 0; i < 4096; i++) m.Set_dung_bg1(i, None); StoreyDraw.Tiles(a.S, i => m.Get_dung_bg2(i), (i, w) => m.Set_dung_bg2(i, w)); _shown = f;
        });
        if (Arg("TP_FOES") is { Length: > 0 } foes) Game.Events.World.RoomReady.Subscribe(e =>
        {
            int f = FloorAt((int)e.Room.Id); if (f < 1 || !_made2.TryGetValue(f, out var a)) return; var kinds = foes.Split(','); int k = f; foreach (var (x, y) in a.S.Foes) Game.Enemies[(EnemyId)Convert.ToInt32(kinds[k++ % kinds.Length], 16)].Spawn(e.Room.WorldX(x * 8), e.Room.WorldY(y * 8));
        });
        if (Arg("TP_ROBOT") == "1" || Arg("TP_HOLD") != "") Game.Events.Input.Read.Subscribe(e => e.Held |= (Buttons)Keys);
        Game.Events.Time.HourChanged.Subscribe(e => { if (Arg("TP_CLOCK") != "") Say($"frame {_n}: hour {e.Hour}, day {e.Day}, jumped {e.Jumped}; weather {Game.Weather.Kind}, snow {Game.Weather.SnowCover:F2}, {Game.Time.Season}"); }); Game.Events.Weather.Changed.Subscribe(e => Say($"frame {_n}: weather {e.Previous} -> {e.Current}"));
        // TP_MUSIC=FLOOR:TRACK,...: the game's own tune by floor, asked for by its number (so a music pack plays its recording)
        if (Arg("TP_MUSIC") is { Length: > 0 } tunes)
        {
            var list = tunes.Split(',').Select(q => q.Split(':').Select(int.Parse).ToArray()).ToArray(); int asked = -1; string told = "-";
            Game.Events.Frame.Ended.Subscribe(_ => { if (_shown < 1) return; int t = list.LastOrDefault(q => q[0] <= _shown)?[1] ?? -1; if (t >= 0 && (t != asked || _n % 10 == 0 && Game.World.IsPlaying && (int)Game.Sound.LastMusic != t)) { asked = t; Game.Sound.PlayMusic((MusicTrack)t); } /* again when the room's own entrance started its tune */ string f = System.IO.Path.GetFileName(Game.Sound.MusicPackFilePlaying ?? "none"); if (f != told) { told = f; Say($"frame {_n}: floor {_shown}: tune {(MusicTrack)asked} asked, the pack plays {f}"); } });
        }
        Fights();
        Rpg();
        Game.Events.Frame.Starting.Subscribe(_ => Glide());
        Game.Events.Frame.Ended.Subscribe(_ => EachRise());
    }

    // floor f: its plan, its room, its picture
    void Build(int f)
    {
        if (f < 1 || _made2.ContainsKey(f)) return; var t = Stopwatch.StartNew(); var s = Storeys.Make(_seed, f, _looks); double a = t.Elapsed.TotalMilliseconds; var d = StoreyDraw.Define(s); d.Bounds = new RoomArea(0, 0, 512, 512);
        d.SetStairDestination(0, RoomOf(f + 1)); if (f > 1) d.SetStairDestination(1, RoomOf(f - 1)); if (f > 1) d.HoleDestination = RoomOf(f - 1); else d.PitsHurt = true;
        if (s.Name is "arena" or "roof" && Arg("TP_BOSS") is { Length: > 0 } boss) foreach (var q in boss.Split(',')) { var w = q.Split(':'); d.SpriteGraphics = Game.World.Rooms[(RoomId)ArgI("TP_BOSSROOM", 7)].Definition.SpriteGraphics; d.Sprites.Insert(0, new RoomSprite((SpriteId)Convert.ToInt32(w[0], 16), int.Parse(w[1]), int.Parse(w[2]), subtype: w.Length > 3 ? int.Parse(w[3]) : 0)); }
        var px = StoreyDraw.Picture(s, d, out var attr, _back.View.LightMips[0]); double b = t.Elapsed.TotalMilliseconds; var l = TowerView.Make(px, s.M, Enumerable.Range(0, 4096).Where(i => StoreyDraw.Own(s, i))); double c = t.Elapsed.TotalMilliseconds;
        bool bare = s.Name is "roof" or "star" or "cloud"; if (bare) MakeRoof(f, s, d, (uint[])px.Clone(), l);
        var id = RoomOf(f); Game.World.Rooms[id].Set(d); Game.World.Rooms[id].ForgetState(); double g = t.Elapsed.TotalMilliseconds;
        for (int i = 0; i < 4096; i++) Game.World.Tiles.SetInRoom(id, i & 63, i >> 6, i >> 6 == Storeys.Top - 1 && ((i & 63) - s.Up.X is >= 0 and < 4 || (i & 63) - s.Down.X is >= 0 and < 4) ? null : s.M[i] is Storey.Air or Storey.Pit || s.Rim.Contains(i) || s.Foot.Contains(i) && attr[i] == 0 ? TileBehavior.Pit : s.Solid.Contains(i) && !bare ? (TileBehavior)1 : StoreyDraw.Own(s, i) ? (TileBehavior)attr[i] : null);
        var made = new Made { S = s, L = l, Stand = new bool[4096] }; bool Ok(int x, int y) => s.At(x, y) == Storey.Floor && !s.Rim.Contains(y * 64 + x) && (bare || !s.Solid.Contains(y * 64 + x)) && !s.Body.Contains(y * 64 + x) && attr[y * 64 + x] is 0 or 0x22 or 0x3a or 0x3b; for (int y = 0; y < 63; y++) for (int x = 0; x < 63; x++) made.Stand[y * 64 + x] = Ok(x, y) && Ok(x + 1, y) && Ok(x, y + 1) && Ok(x + 1, y + 1);
        _made2[f] = made; if (s.Name is "star" or "cloud") Toy(f, s); _view.Prepare(); double ms = t.Elapsed.TotalMilliseconds; if (_n2 > 1) { _worst2 = Math.Max(_worst2, ms); _sum2 += ms; } _n2++; string kind = s.Name; _kinds[kind] = _kinds.GetValueOrDefault(kind) + 1;
        // a way from the stairs down to the stairs up and to every chest?
        var way = Ways(made, [(s.Up.X + 1, Storeys.Top + 5)]); int from = way[(Storeys.Top + 6) * 64 + s.Down.X + 1]; if (from < 0) Say($"BAD floor {f} ({kind}): no way from the stairs down to the stairs up");
        foreach (var (x, y) in s.Chests) if (way[(y + 2) * 64 + x] < 0) Say($"BAD floor {f} ({kind}): chest at {x},{y} out of reach");
        if (_n2 <= 3 || ms > 25) Say($"floor {f} {kind} look {s.Look} room {(int)id:X}: plan {a:F1}, picture {b - a:F1}, level {c - b:F1}, set {g - c:F1}, all {ms:F1} ms; way {from}, tries {s.Tries}, kinds {string.Join(" ", attr.Distinct().OrderBy(q => q).Select(q => q.ToString("X2")))}");
        foreach (int old in _made2.Keys.Where(k => k < f - 9).ToArray()) { _made2.Remove(old); Game.World.Rooms[RoomOf(old)].Reset(); }
    }

    // steps to the nearest goal, from every place to stand on; places at a pit's edge count as far (they pull Link in)
    int[] Ways(Made a, IEnumerable<(int X, int Y)> goals)
    {
        var w = new int[4096]; Array.Fill(w, -1); var q = new PriorityQueue<int, int>(); foreach (var (x, y) in goals) if (a.Stand[y * 64 + x]) { w[y * 64 + x] = 0; q.Enqueue(y * 64 + x, 0); }
        while (q.TryDequeue(out int i, out int at)) { if (at > w[i]) continue; foreach (int d in new[] { -1, 1, -64, 64 }) { int j = i + d; if (j is < 0 or > 4095 || !a.Stand[j]) continue; int c = w[i] + (Edge(a, j & 63, j >> 6) ? 12 : 1); if (w[j] < 0 || c < w[j]) { w[j] = c; q.Enqueue(j, c); } } }
        return w;
    }
    static bool Edge(Made a, int x, int y) { for (int k = 0; k < 16; k++) { int i = x - 1 + k % 4, j = y - 1 + k / 4; if (a.S.At(i, j) is Storey.Pit or Storey.Air || a.S.Rim.Contains(j * 64 + i)) return true; } return false; }

    // the wide camera's shift of this frame (as the engine works it out), and the room's edge opened: past it is only air
    static int Shift(int e) { var m = Game.Memory; if (!Game.Graphics.View.Current.WideCamera) return 0; int a = m.quadrant_fullsize_x & 2, x = Game.Camera.X, l = Math.Max(x - m.Word(0x608 + a), 0), r = Math.Max(m.Word(0x60C + a) - x, 0); return l + r < 2 * e ? (r - l) / 2 : l < e ? Math.Min(e - l, Math.Max(0, r - e)) : r < e ? -Math.Min(e - r, Math.Max(0, l - e)) : 0; }
    static void OpenSides(RoomId room)
    {
        var m = Game.Memory; int bx = Game.World.Rooms[room].WorldX(0), by = Game.World.Rooms[room].WorldY(0); const int x0 = 32, x1 = 480, y0 = 16, y1 = 472;
        for (int a = 0; a <= 2; a += 2) { m.SetWord(0x608 + a, (ushort)(bx + x1 - 512)); m.SetWord(0x60C + a, (ushort)(bx + x0 + 256)); m.SetWord(0x600 + a, (ushort)(by + y1 - 512)); m.SetWord(0x604 + a, (ushort)(by + y0 + 288)); }
    }
    // where the land is best seen on a floor, and how much of the picture it takes there and at the stairs (wide picture and 4:3)
    (int X, int Y, float Share) BestSpot(int floor)
    {
        var st = _made2[floor].S; float best = -9; int bx = 16, by = 24; float bs = 0; for (int y = 6; y < 58; y += 2) for (int x = 4; x < 60; x += 2) { if (!st.Stand(x, y) || !Clear(st, x, y)) continue; float s = ShareAt(st, x * 8, y * 8, 426, out float pit), k = -Math.Abs(s - .40f) + .35f * Math.Min(pit, .2f) - (Math.Abs(x - 31) < 5 ? 0 : .002f * Math.Abs(x - 31)); if (k > best) { best = k; bs = s; bx = x / 2; by = y / 2; } } return (bx, by, bs);
    }
    static bool Clear(Storey st, int x, int y) { for (int j = -2; j < 4; j++) for (int i = -2; i < 4; i++) if (st.At(x + i, y + j) is Storey.Pit or Storey.Air) return false; return true; }
    static float ShareAt(Storey st, int lx, int ly, int wide, out float pit)
    {
        var (cx, cy) = CameraFor(lx, ly); int left = cx + 128 - wide / 2, air = 0, holes = 0, n = 0; for (int y = 0; y < 224; y += 8) for (int x = 0; x < wide; x += 8) { int px = left + x, py = cy + y; n++; int m = px < 0 || py < 0 || px >= 512 || py >= 512 ? Storey.Air : st.At(px / 8, py / 8); if (m == Storey.Air) air++; else if (m == Storey.Pit) holes++; } pit = holes / (float)n; return air / (float)n;
    }
    static (int X, int Y) CameraFor(int lx, int ly) => (Math.Clamp(lx + 8 - 128, 0, 256), Math.Clamp(ly + 12 - 112, -40, 288));   // (RoomFrame.Snap with the whole room as bounds)

    // off the stairs the engine leaves the view where it was and puts it on Link at the first frame of play: here it goes there by itself
    void Glide()
    {
        var m = Game.Memory; if (Game.World.Module != GameModule.Dungeon || m.submodule_index != 14 || m.subsubmodule_index < 16 || _shown < 1 || FloorAt((int)(Game.World.Room ?? 0)) != _shown) return; var r = Game.World.Rooms[RoomOf(_shown)]; int bx = r.WorldX(0), by = r.WorldY(0);
        var (cx, cy) = CameraFor(Game.Link.X - bx, Game.Link.Y - by); int dx = Math.Clamp(bx + cx - m.BG2HOFS_copy2, -2, 2), dy = Math.Clamp(by + cy - m.BG2VOFS_copy2, -2, 2);
        m.BG2HOFS_copy2 = (ushort)(m.BG2HOFS_copy2 + dx); m.BG1HOFS_copy2 = m.BG2HOFS_copy2; m.BG2VOFS_copy2 = (ushort)(m.BG2VOFS_copy2 + dy); m.BG1VOFS_copy2 = m.BG2VOFS_copy2;
    }

    void EachRise()
    {
        Keys = 0; var m = Game.Memory; if (m.W12SEL_copy == 0x33 && m.TMW_copy != 0) { m.TMW_copy = 0; m.TSW_copy = 0; m.HDMAEN_copy = 0; }   // no round black window when a room is entered
        if (_was2 != _shown) { _was2 = _shown; _quiet = 0; } else if (++_quiet == 9000) { Say($"QUIET for long: floor {_shown}, module {m.main_module_index} {m.submodule_index}/{m.subsubmodule_index}, room {(int)(Game.World.Room ?? 0):X}, link {Game.Link.X},{Game.Link.Y}, playing {Game.World.IsPlaying}, from {_from} to {_to}"); Finished = true; } if (!Game.World.IsIndoors) return; int room = (int)(Game.World.Room ?? 0); if (IndexOf(room) < 0) { if (Game.World.IsPlaying && ++_out % 60 == 30) { for (int f = _base - 5; f <= _base + 1; f++) Build(f); var s = _made2[_base].S; int x = s.Down.X / 2 + 1, y = 8; Say($"into floor {_base} at {x},{y}"); Game.World.Rooms.Enter(RoomOf(_base), x, y); } return; }
        if (_diveT > 0 || Arg("TP_DIVE") is { Length: > 0 } dv && _shown > 0 && _n + 1 == int.Parse(dv)) { _n++; Dive(); return; }
        if (_fallT > 0) { _n++; LongFall(); return; }
        if (_shown < 1) return; _n++; if (_n % 1000 == 0 && _viewN > 0) { Say($"view: mean {_viewSum / _viewN:F2} ms, worst {_viewWorst:F1} ms of {_viewN} frames"); _viewSum = _viewWorst = 0; _viewN = 0; } if (_n % 50000 == 0) Say($"STILL going: frame {_n}, floor {_shown}, {_n2} floors made, {_falls} falls, {Game.Enemies.Count()} foes here"); var v = _view; int to = FloorAt(room), sub = m.submodule_index, step = m.subsubmodule_index; bool dungeon = Game.World.Module == GameModule.Dungeon, stairs = dungeon && sub == 14, falls = dungeon && sub == 7; m.dung_cur_floor = 1; m.hud_floor_changed_timer = 0; if (Arg("TP_FOES") != "" && Arg("TP_LAST") != "1") m.link_health_current = m.link_health_capacity = 160;   // TP_HEAL: the robot does not fight
        var r = Game.World.Rooms[RoomOf(_shown)]; int bx = r.WorldX(0), by = r.WorldY(0); OpenSides(RoomOf(_shown));
        if (Arg("TP_TELL") == "2") { var now = (sub, step, room); if (now != _was || _n % 60 == 0) Say($"  {_n}: module {m.main_module_index} {sub}/{step} room {room:X} link {Game.Link.X - bx},{Game.Link.Y - by} camera {Game.Camera.X - bx},{Game.Camera.Y - by} state {m.link_player_handler_state}"); _was = now; }
        if (_from == 0 && to > 0 && to != _shown && (stairs && step == 2 && m.staircase_var1 < 9 || falls))
        {
            (_from, _to, _t, _falling) = (_shown, to, 0, falls); (_camX, _camY) = (Game.Camera.X - bx, Game.Camera.Y - by); (_endCamX, _endCamY) = (_camX, _camY);
            if (falls)   // where he lands: the nearest place to stand on
            {
                int lx = Game.Link.X - bx, ly = m.Word(0x51) - by + 8; (_linkX, _linkY) = (lx, ly - 8); var a = _made2[to]; float best = 1e9f; for (int y = 0; y < 63; y++) for (int x = 0; x < 63; x++) if (a.Stand[y * 64 + x]) { float q = (x * 8 - lx) * (x * 8 - lx) + (y * 8 - ly) * (y * 8 - ly); if (q < best) { best = q; _landX = x * 8; _landY = y * 8 - 8; } }
                if (a.Stand[Math.Clamp(ly / 8, 0, 62) * 64 + Math.Clamp(lx / 8, 0, 62)] && a.Stand[Math.Clamp(ly + 7 >> 3, 0, 62) * 64 + Math.Clamp(lx + 7 >> 3, 0, 62)]) (_landX, _landY) = (lx, ly - 8); (_endX, _endY) = (_landX, _landY); var c = CameraFor(_landX, _landY); (_endCamX, _endCamY) = (c.X, c.Y); _falls++; _fell.Add(_from);
            }
        }
        float h = _shown, part = 1; bool moving = _from != 0;
        if (moving)
        {
            _t++; float q = Math.Min(1, _t / (_falling ? 76f : 40f)); part = _falling ? MathF.Pow(q, 1.7f) : Smooth(q); h = _from + (_to - _from) * part;
            if (_falling && falls && step >= 16) { m.link_x_coord = (ushort)(bx + _landX); m.link_y_coord = (ushort)(by + _landY); m.SetWord(0x51, (ushort)(by + _landY)); }
            if (_falling ? !falls && Game.World.IsPlaying && ++_wait > 1 : !(stairs && step < 16)) { if (_n < 100000 && Arg("TP_TELL") != "") Say($"frame {_n}: {(_falling ? "fall" : "stairs")} {_from} -> {_to} took {_t} frames"); _from = 0; _wait = 0; m.TM_copy |= 0x10; moving = false; h = _shown; }
            else { Game.Graphics.HideGameLayers(true, true); if (_falling && _wait == 1) m.TM_copy |= 0x10; /* (seen from the next frame on) */ else m.TM_copy &= 0xEF; foreach (int at in new[] { 0xf2, 0xf4, 0x132, 0x134 }) m.SetWord(0xC700 + at, 0x7f); m.flag_update_hud_in_nmi = 1; }
        }
        if (to > 0 && to != _base && !stairs && !falls && Game.World.IsPlaying) { if (Arg("TP_TELL") != "") Say($"frame {_n}: floor {_base} -> {to} ({_made2[to].S.Name})"); _base = to; for (int f = to - 5; f <= to + 1; f++) Build(f); if (_base >= ArgI("TP_TOP", 1000)) { Say($"TOP {_base}: {_n2} floors made, worst {_worst2:F1} ms, mean {_sum2 / Math.Max(1, _n2 - 2):F1} ms; {_falls} falls; {_n} frames; view {_viewSum / Math.Max(1, _viewN):F2} ms, worst {_viewWorst:F1}; plans {string.Join(", ", _kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} x{k.Value}"))}"); Finished = true; } }
        // for pictures: at these frames onto another floor (FRAME:FLOOR:X:Y in 16-pixel steps,...)
        foreach (var j in Arg("TP_JUMP").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(q => q.Split(':').Select(int.Parse).ToArray())) if (j[0] == _n && !moving)
        {
            _base = j[1]; _way2 = null; _aimFor = -1; foreach (int k in _made2.Keys.ToArray()) if (k < _base - 6 || k > _base + 2) { _made2.Remove(k); Game.World.Rooms[RoomOf(k)].Reset(); } for (int f = _base - 5; f <= _base + 1; f++) Build(f); var st = _made2[_base].S; var spot = BestSpot(_base); if (j.Length == 3 && j[2] < 0) Say($"floor {_base}: best spot {spot.X},{spot.Y}, land {spot.Share:P0}; at the stairs {(st.HasUp ? $"up {ShareAt(st, st.Up.X * 8 + 8, 64, 426, out _):P0} wide, {ShareAt(st, st.Up.X * 8 + 8, 64, 256, out _):P0} in 4:3" : "-")}"); int jx = j.Length == 3 && j[2] < 0 ? spot.X : j.Length > 2 ? j[2] : st.Down.X / 2 + 1, jy = j.Length == 3 && j[2] < 0 ? spot.Y : j.Length > 3 ? j[3] : 8; Say($"frame {_n}: jump to floor {_base} ({st.Name}) at {jx},{jy}"); m.player_near_pit_state = 0; m.link_visibility_status = 0; m.link_player_handler_state = 0; m.link_this_controls_sprite_oam = 0;   /* (he may have been falling) */ Game.World.Rooms.Enter(RoomOf(_base), jx, jy); return;
        }
        // the eye
        int top = moving ? Math.Max(_from, _to) : _shown, sides = Game.Graphics.View.Current.Sides, shift = Shift(sides); v.Levels.Clear(); for (int j = top; j > top - 6 && _made2.TryGetValue(j, out var a); j--) v.Levels.Add(a.L); v.Prepare(); if (v.Levels.Count == 0) return;
        v.Moving = moving; v.Lift = moving ? (top - h) * v.Step : 0; v.Fade = moving ? Smooth((1 - (top - h) - .08f) / .84f) : 1; float cx = moving ? _camX + (_endCamX - _camX) * Smooth(part) : Game.Camera.X - bx, cy = moving ? _camY + (_endCamY - _camY) * Smooth(part) : Game.Camera.Y - by; if (moving && _falling) { m.BG2HOFS_copy2 = m.BG1HOFS_copy2 = (ushort)(bx + (int)MathF.Round(cx)); m.BG2VOFS_copy2 = m.BG1VOFS_copy2 = (ushort)(by + (int)MathF.Round(cy)); shift = Shift(sides); } v.CamX = cx + 128 + shift; v.CamY = cy + 113;
        var p = _plan is { Length: > 0 } ? _plan.LastOrDefault(q => q.At <= _n) : default; (v.Night, v.Dusk, v.Dark) = (p.Night, p.Dusk, p.Dark); v.Time = _n / 60f; if (Arg("TP_SKY") != "") Outside(v, h, p.Dark > .5f); else { v.Drift = v.Time * 14; if (v.Night > .05f && v.Lamps.Length == 0) v.Lamps = HouseLamps(); } Eye(v, h); if (Arg("TP_GRADE") == "1") Light(v, p.Night, p.Dusk, p.Dark, bx, by, moving);
        EachRoof(v, bx, by); if (!moving) EachToy(v);
        if (!moving) EachFight();
        if (!moving) EachRpg(bx, by);
        if (Arg("TP_HOLD") != "") Hold();
        EachGhost(v, bx, by, moving);
        if (Arg("TP_LAND") != "0")
        {
            var w = Stopwatch.StartNew(); v.Render(_vpx, LandBack.W, LandBack.H, LandBack.Left, LandBack.Top); if (moving && _falling && _linkPic != null) Falling(part, cx + shift, cy);
            for (int k = 0; k < LandBack.H / 32; k++) { var a = new uint[LandBack.W * 32]; Array.Copy(_vpx, k * 32 * LandBack.W, a, 0, a.Length); Game.Graphics.DrawBackdrop(new ModImage(LandBack.W, 32, a), 0, LandBack.Left + shift, LandBack.Top + k * 32); }
            double ms = w.Elapsed.TotalMilliseconds; if (_n > 60) { _viewSum += ms; _viewN++; _viewWorst = Math.Max(_viewWorst, ms); }
            DrawPetals(bx, by);
        }
        if (Game.World.IsPlaying && !moving) { if (m.link_player_handler_state == 0 && _n % 4 == 0) _linkPic = Game.Link.Picture() ?? _linkPic; if (Arg("TP_ROBOT") == "1") { Robot2(_made2[_shown], r); _last16.Enqueue($"{Game.Link.X - bx},{Game.Link.Y - by + 8} keys {Keys:X} state {m.link_player_handler_state} pit {m.tiledetect_pit_tile:X}"); if (_last16.Count > 24) _last16.Dequeue(); } }
    }

    // how many times smaller the land is than the game's own picture, by floor: the true depth of the storeys at first, then about the same share more on every floor, at the top all of Hyrule
    static readonly (float H, float K)[] s_far = { (0, 1.08f), (1, 1.22f), (2, 1.37f), (4, 1.66f), (6, 1.95f), (8, 2.20f), (10, 2.42f), (15, 2.85f), (20, 3.22f), (30, 3.86f), (40, 4.55f), (50, 5.30f), (60, 6.10f), (70, 6.98f), (80, 7.90f), (90, 8.82f), (100, 9.75f), (110, 10.6f) };
    static float FarBy(float h)
    {
        h = Math.Clamp(h, 0, 109.9f); int i = 0; while (s_far[i + 1].H <= h) i++; float L(int j) => MathF.Log(s_far[Math.Clamp(j, 0, s_far.Length - 1)].K); float X(int j) => s_far[Math.Clamp(j, 0, s_far.Length - 1)].H;
        float Tan(int j) => j == 0 ? (L(1) - L(0)) / (X(1) - X(0)) : j >= s_far.Length - 1 ? (L(j) - L(j - 1)) / (X(j) - X(j - 1)) : (L(j + 1) - L(j - 1)) / (X(j + 1) - X(j - 1)); float w = X(i + 1) - X(i), t = (h - X(i)) / w, t2 = t * t, t3 = t2 * t;
        return MathF.Exp((2 * t3 - 3 * t2 + 1) * L(i) + (t3 - 2 * t2 + t) * w * Tan(i) + (-2 * t3 + 3 * t2) * L(i + 1) + (t3 - t2) * w * Tan(i + 1));
    }
    // how far the land is, what lies under the tower and where the clouds hang, by height
    void Eye(TowerView v, float h)
    {
        float k = Arg("TP_OLDEYE") == "1" ? 2.05f + 7.2f * (1 - MathF.Exp(-h / 45f)) / (1 - MathF.Exp(-100 / 45f)) : FarBy(h), away = Smooth(h / 60f); v.Depth = (k - 1) * v.F; _back.View.TowerX = 2048; _back.View.TowerY = 1730 * (1 - away) + 2900 * away; v.Vp = 170;
        float shut = Math.Clamp((v.Air.Cover - .22f) / .78f, 0, 1), inside = Smooth((h - 29.5f) / 2.5f) * (1 - Smooth((h - 41) / 3)); if (_diveT == 0) v.Haze = .30f + .10f * inside;   // 31-40: in the middle of the clouds (outside only)
        v.Clouds = s_layers.Where(c => c.High < h - .3f).Select(c => (c.High, c.Size, Much: c.Much + (c.High is 16 or 31 ? .30f : 0) * inside)).Concat(inside > 0 ? new[] { (High: h - 1.6f, Size: 6.5f, Much: .34f * inside), (High: h - 3.1f, Size: 8f, Much: .30f * inside) } : []).OrderBy(c => c.High).Select((c, i) => ((h - c.High) * v.Step, c.Size, c.Much + ((i == 0 ? .55f : i == 1 ? .80f : .96f) - c.Much) * shut)).ToArray();
    }

    // the long way down: beside the tower past every floor, through night, evening, clouds and noon to the castle's garden
    int _diveT; readonly Dictionary<int, TowerView.Level> _dive = new(); float _diveMs, _diveWorst;
    void Dive()
    {
        var m = Game.Memory; var v = _view; int frames = ArgI("TP_DIVEFOR", 540), top = ArgI("TP_DIVEFROM", 100); float t = _diveT++ / (float)frames; if (t > 1.35f) { Say($"DIVE done: view mean {_diveMs / _diveT:F2} ms, worst {_diveWorst:F1} ms"); Finished = true; return; }
        // slowly off the edge, faster and faster, and out softly over the garden
        float s = Math.Clamp(t, 0, 1), a = .22f, b = .16f, k = 1 / (1 - a / 2 - b / 2), fell = s < a ? k * s * s / (2 * a) : s < 1 - b ? k * (s - a / 2) : 1 - k * (1 - s) * (1 - s) / (2 * b), h = top - (top + 5.8f) * fell;   // (below the first floor: on down to the ground, the picture's size the game's own)
        var w = Stopwatch.StartNew(); int up = Math.Max(1, (int)MathF.Ceiling(h)); v.Levels.Clear(); for (int j = up; j > up - 6 && j > 0; j--) { if (!_dive.TryGetValue(j, out var l)) { var st = Storeys.Make(_seed, j, _looks); var d = StoreyDraw.Define(st); l = TowerView.Make(StoreyDraw.Picture(st, d, out _, _back.View.LightMips[0]), st.M, Enumerable.Range(0, 4096).Where(i => StoreyDraw.Own(st, i))); _dive[j] = l; } v.Levels.Add(l); } foreach (int o in _dive.Keys.Where(o => o > up + 1).ToArray()) _dive.Remove(o); v.Prepare();
        float edge = Smooth(Math.Min(1, t / .09f)); v.CamX = 256 + 34 * MathF.Sin(t * 5); v.CamY = 430 + 150 * edge; v.Moving = true; v.Lift = (up - h) * v.Step; v.Fade = Smooth((1 - (up - h) - .08f) / .84f);
        v.Night = 1 - Smooth((92 - h) / 26); v.Dusk = Math.Max(0, 1 - Math.Abs(h - 62) / 17); if (h > 97) v.Dusk = (h - 97) / 3 * .4f; v.Dark = 0; v.Time = _n / 60f; v.Drift = v.Time * 14; v.Air.Cover = .34f; if (v.Lamps.Length == 0) v.Lamps = HouseLamps(); Eye(v, Math.Max(0, h)); if (h < 0) { float g = Math.Clamp(-h / 5.8f, 0, 1); v.Depth = v.F * 1.05f * (1 - g); v.Soft = 1 - g; v.Haze = .30f * (1 - g); v.HazeMore = .3f * (1 - g); v.Grey = .14f * (1 - g); v.CamX += (256 - v.CamX) * Smooth(g); }
        m.TM_copy &= 0xEB; Game.Graphics.HideGameLayers(true, true); foreach (int at in new[] { 0xf2, 0xf4, 0x132, 0x134 }) m.SetWord(0xC700 + at, 0x7f); m.flag_update_hud_in_nmi = 1; v.Render(_vpx, LandBack.W, LandBack.H, LandBack.Left, LandBack.Top);
        if (_linkPic == null) _linkPic = Game.Link.Picture(); if (_linkPic != null) { _linkX = _endX = v.CamX - 8 + 7 * MathF.Sin(t * 9); _linkY = _endY = v.CamY - 12 + 60 * (1 - edge) * 0 + 5 * MathF.Sin(t * 13); Falling(.9f, v.CamX - 128, v.CamY - 112); }
        for (int q = 0; q < LandBack.H / 32; q++) { var c = new uint[LandBack.W * 32]; Array.Copy(_vpx, q * 32 * LandBack.W, c, 0, c.Length); Game.Graphics.DrawBackdrop(new ModImage(LandBack.W, 32, c), 0, LandBack.Left, LandBack.Top + q * 32); }
        float ms = (float)w.Elapsed.TotalMilliseconds; _diveMs += ms; if (_diveT > 3) _diveWorst = Math.Max(_diveWorst, ms); if (_diveT % 60 == 1) Say($"dive frame {_diveT}: floor {h:F1}, {ms:F1} ms");
    }

    // the hour and the weather outside: the world's own (Living World's, any mod's: Game.Time, Game.Weather), only read; when its
    // clock stands still indoors (Living World's own setting), the hour goes on here, for the picture alone
    double _clock = -1; int _strike = 999, _nextStrike = 120, _skyAt = -1; bool _airOnce; readonly Random _sky = new(7);
    static float Sun(double h, double rise, double set) => h > set - .1 ? Smooth((float)((h - (set - .1)) / 1.15)) : h < rise + .1 ? 1 - Smooth((float)((h - (rise - 1.05)) / 1.15)) : 0;   // how dark: quite dark an hour after the sunset
    static float Glow(double h, double rise, double set) { double d = h > 12 ? h - set : rise - h; return d < -1.9 || d > 1.0 ? 0 : d < 0 ? Smooth((float)((d + 1.9) / 1.5)) : 1 - Smooth((float)d); }   // the orange light: two hours before the sunset until the dark
    void Outside(TowerView v, float h, bool dark)
    {
        var t = Game.Time; var w = Game.Weather; var plan = Arg("TP_SKY").Split(',').Select(q => q.Split(':').Select(z => double.Parse(z, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray(); int k = Array.FindLastIndex(plan, q => q[0] <= _n);
        if (k != _skyAt && k >= 0) { _skyAt = k; var q = plan[k]; t.Minutes = (q.Length > 4 ? q[4] : 0) * t.DaysPerSeason * 1440 + q[1] * 60; w.Kind = (WeatherKind)(int)q[2]; if (q.Length > 3) w.SnowCover = q[3]; _airOnce = false; }
        if (_n % 60 == 0 && k >= 0 && _n - plan[k][0] is > 40 and < 130) Say($"frame {_n}: the world says hour {t.Hour:F2}, sun darkness {t.SunDarkness:F2}, twilight {t.Twilight:F2}, {t.Season}, {w.Kind}, snow {w.SnowCover:F2}, wind {w.Wind:F2}, {t.MinutesPerFrame:F4} minutes a frame");
        if (t.MinutesPerFrame == 0) { double rate = 1440.0 / (24 * 3600) * ArgI("TP_CLOCK", 1); t.MinutesPerFrame = rate; t.Minutes += rate; } else if (Arg("TP_CLOCK") != "" && t.Minutes == _clock) t.Minutes += t.MinutesPerFrame; _clock = t.Minutes; double hour = _clock % 1440 / 60;   // the clock stands still indoors: up here it goes on (any mod may set it), its mod's own weather with it
        v.Night = Sun(hour, t.Sunrise, t.Sunset); v.Dusk = Glow(hour, t.Sunrise, t.Sunset) * (1 - .75f * Math.Clamp((v.Air.Grey - .2f) / .6f, 0, 1)); if (v.Lamps.Length == 0) v.Lamps = HouseLamps();
        var kind = dark ? WeatherKind.Clear : w.Kind; float below = 1 - Smooth((h - 28) / 14); var (cover, grey, rain, snow, fog) = kind switch { WeatherKind.Cloudy => (.72f, .45f, 0f, 0f, 0f), WeatherKind.Rain => (1f, .80f, .65f, 0f, .05f), WeatherKind.Storm => (1f, 1f, 1f, 0f, .08f), WeatherKind.Snow => (.94f, .30f, 0f, .65f, .10f), WeatherKind.Blizzard => (1f, .50f, 0f, 1f, .35f), WeatherKind.Fog => (.55f, .30f, 0f, 0f, .85f), _ => (.22f, 0f, 0f, 0f, 0f) };
        float To(float now, float aim) => _airOnce ? now + Math.Clamp(aim - now, -.006f, .006f) : aim; ref var a = ref v.Air; a.Cover = To(a.Cover, cover); a.Grey = To(a.Grey, grey); a.Rain = To(a.Rain, rain * below); a.Snow = To(a.Snow, snow * below); a.Fog = To(a.Fog, fog); a.White = To(a.White, dark ? 0 : (float)w.SnowCover); a.Autumn = To(a.Autumn, t.Season == Season.Autumn && !dark ? .55f + .45f * (float)t.SeasonProgress : 0);
        a.Wind = To(a.Wind, w.Wind == 0 ? .8f : (float)Math.Clamp(w.Wind, -3.5, 3.5)); _airOnce = true; v.Drift += a.Wind * .23f;
        if (kind == WeatherKind.Storm && --_nextStrike <= 0) { _strike = 0; _nextStrike = 90 + _sky.Next(260); a.FlashX = v.CamX + _sky.Next(-900, 900); a.FlashY = v.CamY + _sky.Next(-700, 700); } if (Arg("TP_STRIKE") is { Length: > 0 } st && st.Split(',').Any(q => q == _n.ToString())) { _strike = 0; a.FlashX = v.CamX + 260; a.FlashY = v.CamY - 160; }
        a.Flash = ((Game.Memory.Byte(Game.Memory.kRam_Features0 + 2) & 1) != 0 ? 3f / 14 : 1) * (_strike < 12 ? .9f * Smooth(_strike / 12f) : _strike < 100 ? .9f * MathF.Exp(-(_strike - 12) / 20f) : 0); _strike++;   // one slow glow, never a flicker; the player's "Dim flashes" softens it like the game's own
    }

    // the hour's light over everything (the engine's own night): the torches, Link's lantern and the villages far below burn through it
    (int X, int Y, int R)[] _villages; readonly Dictionary<int, (int, int)[]> _flames = new();
    void Light(TowerView v, float night, float dusk, float dark, int bx, int by, bool moving)
    {
        var g = Game.Graphics.Grade; v.Graded = true; g.Darkness = night * 1.15f; g.LightRadius = 0; g.Red = 1 + .05f * dusk - .10f * dark; g.Green = 1 - .13f * dusk - .16f * dark; g.Blue = 1 - .26f * dusk + .04f * dark; g.Saturation = 1 + .10f * dusk - .1f * dark; if (night < .05f) return;
        if (v.Lamps.Length == 0) { v.Lamps = HouseLamps(); var left = v.Lamps.ToList(); var c = new List<(int, int, int)>(); while (left.Count > 0) { var (x0, y0, _, _) = left[0]; var near = left.Where(l => Math.Abs(l.X - x0) < 330 && Math.Abs(l.Y - y0) < 330).ToArray(); int x = (near.Min(l => l.X) + near.Max(l => l.X)) / 2, y = (near.Min(l => l.Y) + near.Max(l => l.Y)) / 2; c.Add((x, y, 130 + Math.Max(near.Max(l => l.X) - x, near.Max(l => l.Y) - y))); left.RemoveAll(l => near.Contains(l)); } _villages = c.ToArray(); Say($"{v.Lamps.Length} lamps, {c.Count} villages"); }
        var lights = Game.World.Lights; lights.Glow(Game.Link.X + 8, Game.Link.Y + 12, 46, LightColor.Lantern, .25f, moving ? .5f : .8f);
        if (!moving) foreach (var (x, y) in Flames(_shown)) lights.Glow(bx + x, by + y, 62, LightColor.Fire, .7f, .96f);
        float q = 1 + v.Depth / v.F; foreach (var (x, y, r) in _villages) { float sx = (x - _back.View.TowerX + 256 - v.CamX) / q + 128, sy = (y - _back.View.TowerY + 256 - v.CamY - v.Vp) / q + 112 + v.Vp; lights.Glow((int)(bx + v.CamX - 128 + sx), (int)(by + v.CamY - 112 + sy), Math.Max(9, r * 1.25f / q), new LightColor(1.15f, .92f, .66f), .15f, .62f); }
    }
    (int, int)[] Flames(int floor)
    {
        if (_flames.TryGetValue(floor, out var f)) return f; var l = new List<(int, int)>(); foreach (var (x, y) in _made2[floor].S.Torches) l.Add((x * 8 + 8, y * 8 + 6)); return _flames[floor] = l.ToArray();
    }
    static (int X, int Y, int Size, uint Color)[] HouseLamps()   // by the doors of the villages, from the game's own list of doors
    {
        var a = Game.Data.Assets.Get("kOverworld_Entrance_Area"); var p = Game.Data.Assets.Get("kOverworld_Entrance_Pos"); int[] homes = [0x18, 0x1B, 0x13, 0x16, 0x22, 0x28, 0x29, 0x2C, 0x34, 0x35, 0x02, 0x30, 0x1E, 0x03, 0x11]; var l = new List<(int, int, int, uint)>();
        for (int i = 0; i * 2 + 1 < a.Length; i++) { int area = a[i * 2] | a[i * 2 + 1] << 8, t = (p[i * 2] | p[i * 2 + 1] << 8) / 2; if (!homes.Contains(area)) continue; int x = (area & 7) * 512 + t % 64 * 16 + 8, y = (area >> 3) * 512 + t / 64 * 16 + 8; if (l.Any(q => Math.Abs(q.Item1 - x) < 20 && Math.Abs(q.Item2 - y) < 20)) continue; int k = i * 7 % 5; l.Add((x, y + 4, 26, LandView.Rgb(255, 180, 82))); l.Add((x - 34 + k * 3, y - 20 - k * 2, 15, LandView.Rgb(255, 208, 128))); if (k != 2) l.Add((x + 30 + k * 4, y - 16 + k * 3, 15, LandView.Rgb(255, 198, 108))); }
        return l.ToArray();
    }

    // Link falling with the eye: small at first (the game let him shrink into the pit), at the end as large as ever
    void Falling(float part, float cx, float cy)
    {
        var img = _linkPic.Image; var px = img.GetPixels(); float s = .35f + .65f * Smooth(part * 1.15f), x0 = _linkX + (_endX - _linkX) * Smooth(part) - cx + 8, y0 = _linkY + (_endY - _linkY) * Smooth(part) - cy + 12; int w = img.Width, hh = img.Height;
        for (int y = 0; y < (int)(hh * s); y++) for (int x = 0; x < (int)(w * s); x++) { uint c = px[Math.Min(hh - 1, (int)((y + .5f) / s)) * w + Math.Min(w - 1, (int)((x + .5f) / s))]; if (c >> 24 == 0) continue; int sx = (int)(x0 + (_linkPic.OffsetX - 8) * s) + x - LandBack.Left, sy = (int)(y0 + (_linkPic.OffsetY - 12) * s) + y - LandBack.Top; if (sx >= 0 && sy >= 0 && sx < LandBack.W && sy < LandBack.H) _vpx[sy * LandBack.W + sx] = c; }
    }

    void Map(string what, int cx, int cy) { Say(what); for (int y = Math.Max(0, cy - 7); y < Math.Min(64, cy + 8); y++) { var line = $"{y,3}: "; for (int x = Math.Max(0, cx - 11); x < Math.Min(64, cx + 12); x++) line += Game.Memory.Get_dung_bg2_attr_table(y * 64 + x).ToString("X2") + (x == cx - 1 && y == cy ? "[" : x == cx + 1 && y == cy ? "]" : " "); Say(line); } }

    void Robot2(Made a, Room r)
    {
        const int Up = 0x10, Down = 0x20, Left = 0x40, Right = 0x80; int lx = Game.Link.X - r.WorldX(0), ly = Game.Link.Y - r.WorldY(0) + 8, every = ArgI("TP_FALLS", 0);
        if (_aimFor != _shown || _way2 == null)
        {
            _aimFor = _shown; _awayFor = 0; _hold = 0; _toPit = every > 0 && _shown > 1 && _shown % every == 0 && !_fell.Contains(_shown); _stuck = 0; _since = _n;
            if (_toPit) { var g = Enumerable.Range(0, 4096).Where(i => a.Stand[i] && PitBeside(a, i & 63, i >> 6) != 0).Select(i => (i & 63, i >> 6)).ToArray(); var w = Ways(a, g); int at = Near(w, lx, ly); if (at >= 0) _way2 = w; else { _toPit = false; } }
            if (!_toPit) _way2 = Ways(a, [(a.S.Up.X + 1, Storeys.Top + 5)]);
        }
        int limit = ArgI("TP_LIMIT", 3000); if (_n - _since == limit) { Say($"STUCK on floor {_shown} ({a.S.Name}) at {lx},{ly} aim {(_toPit ? "pit" : "up")} {a.S.Up.X * 8} way {Near(_way2, lx, ly)} state {Game.Memory.link_player_handler_state}"); Map("kinds:", (lx + 4) / 8, (ly + 4) / 8); foreach (var q in _last16) Say("   " + q); Finished = true; return; }
        if (!_toPit && Game.Memory.link_player_handler_state == 1 && (Game.Memory.tiledetect_pit_tile & 15) != 0)   // at a pit's edge: straight away from it for a moment
        {
            int ax = 0, ay = 0; for (int j = (ly - 4) / 8; j <= (ly + 19) / 8; j++) for (int i = (lx - 4) / 8; i <= (lx + 19) / 8; i++) if (a.S.At(i, j) is Storey.Pit or Storey.Air || a.S.Rim.Contains(j * 64 + i) || a.S.Foot.Contains(j * 64 + i)) { ax += Math.Sign(lx + 8 - (i * 8 + 4)); ay += Math.Sign(ly + 8 - (j * 8 + 4)); }
            _away = (ax > 0 ? Right : ax < 0 ? Left : 0) | (ay > 0 ? Down : ay < 0 ? Up : 0); if (_away != 0) _awayFor = 6;
        }
        if (_awayFor > 0) { _awayFor--; Keys = _away; return; }
        int x = (lx + 4) / 8, y = (ly + 4) / 8, ox = lx - x * 8, oy = ly - y * 8, d = Dist(x, y);
        if (!_toPit && Math.Abs(lx - (a.S.Up.X + 1) * 8) <= 2 && ly <= (Storeys.Top + 5) * 8 + 10) { Keys = Up | (lx < (a.S.Up.X + 1) * 8 - 1 ? Right : lx > (a.S.Up.X + 1) * 8 + 1 ? Left : 0); return; }
        if (!_toPit && d == 0) { int g = (a.S.Up.X + 1) * 8; Keys = lx < g ? Right : lx > g ? Left : Up; return; }
        if (_toPit && d == 0) { _fell.Add(_shown); int side = PitBeside(a, x, y); Keys = side; _hold = side; return; } if (_toPit && _hold != 0) { Keys = _hold; if (_n - _since > 1500) { _hold = 0; _toPit = false; _way2 = null; } return; }
        if (d < 0) { for (int k = 0; k < 25 && d < 0; k++) { int bx = x + k % 5 - 2, by = y + k / 5 - 2; if (Dist(bx, by) >= 0) { d = Dist(bx, by); x = bx; y = by; } } Keys = (lx < x * 8 ? Right : lx > x * 8 ? Left : 0) | (ly < y * 8 ? Down : ly > y * 8 ? Up : 0); return; }
        foreach (var (p, q, key) in new[] { (x, y - 1, Up), (x, y + 1, Down), (x - 1, y, Left), (x + 1, y, Right) }) if (Dist(p, q) is >= 0 and var z && z < d) { int far = Edge(a, x, y) || Edge(a, p, q) ? 0 : 2; Keys = p != x ? oy > far ? Up : oy < -far ? Down : key : ox > far ? Left : ox < -far ? Right : key; return; }
        int Dist(int p, int q) => p is < 0 or > 62 || q is < 0 or > 62 ? -1 : _way2[q * 64 + p];
        static int Near(int[] w, int lx, int ly) { int cx = (lx + 4) / 8, cy = (ly + 4) / 8, best = -1; for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++) if (cx + i is >= 0 and < 64 && cy + j is >= 0 and < 64 && w[(cy + j) * 64 + cx + i] is >= 0 and var z && (best < 0 || z < best)) best = z; return best; }
        static int PitBeside(Made a, int x, int y) { bool P(int i, int j) { for (int k = 0; k < 9; k++) if (a.S.At(i + k % 3, j + k / 3) is not (Storey.Pit or Storey.Air)) return false; return true; } return P(x + 2, y) ? Right : P(x - 3, y) ? Left : P(x, y + 2) ? Down : P(x, y - 3) ? Up : 0; }
    }
}
