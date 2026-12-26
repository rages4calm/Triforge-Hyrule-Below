using System.Diagnostics;
using Triforge.Api;

// The tower as three big rooms in turn (the floor Link is on, the one above, the one below), each floor made during play.
public sealed partial class HyruleBelowMod
{
    public static int Keys;   // the robot's buttons (the lab reads them)
    public static bool Finished;   // the lab stops here
    static int MidOf(int floor) => Bank * 256 + 0x22 + (floor % 3 + 3) % 3 * 3;
    readonly Plan[] _made = new Plan[3]; readonly string[] _look = new string[3]; int _floor, _room = -1, _since, _best; ulong _seed; string[] _looks; float _height; double _worst, _sum; int _count; (int X, int Y) _lastAt; int _stuck, _climbed; int[] _ways; int _waysFor = -1, _out;
    readonly Stopwatch _all = Stopwatch.StartNew();

    void Climb()
    {
        _seed = (ulong)ArgI("TP_SEED", 1); _floor = ArgI("TP_FLOOR", 1); _looks = Arg("TP_LOOKS", "31").Split(','); ReadPlan();
        for (int f = _floor - 1; f <= _floor + 1; f++) Make(f);
        Game.Events.World.RoomDrawn.Subscribe(e => Paint((int)e.Room.Id));
        Game.Events.Frame.Ended.Subscribe(e => Step());
    }

    // floor f into its big room (made again only when another floor was there)
    void Make(int f)
    {
        if (f < 1) return; int s = (f % 3 + 3) % 3; if (_made[s] is { } old && old.Number == f) return;
        var t = Stopwatch.StartNew(); var p = new Plan(_seed, f); double plan = t.Elapsed.TotalMilliseconds; int mid = MidOf(f); string lk = _looks[System.Math.Max(0, f - 1) / 10 % _looks.Length];
        var look = Game.World.Rooms[(RoomId)System.Convert.ToInt32(lk, 16)].Definition; var d = new RoomDefinition(); d.CopyLookFrom(look); d.Layout = RoomLayout.OneRoom; d.Tag1 = d.Tag2 = 0; d.LightsOut = false; d.Background = RoomBackground.Off; d.Effect = 0; d.Floor2 = d.Floor1;
        var o = d.Objects[0]; void S(int id, int x, int y, int n = 0) => o.Add(new RoomObject((RoomObjectId)id, x, y, n >> 2, n & 3)); void One(int id, int x, int y) => o.Add(new RoomObject((RoomSingleObject)id, x, y));
        // the samples: the look's own wall and edge pieces, read in Paint, never seen
        S(0x01, 0, 60, 1); S(0x02, 2, 60, 1); S(0x61, 4, 60, 1); S(0x62, 4, 62, 1); for (int i = 0; i < 8; i++) One(i, 8 + i * 4, 60);
        S(0x27, 40, 60); S(0x28, 40, 61); S(0x29, 40, 62); S(0x2a, 40, 63); S(0x6a, 43, 60); S(0x6b, 43, 61); S(0x03, 44, 60); S(0x07, 46, 60);
        // the real things
        One(0x38, p.Up.X, p.Up.Y); if (f > 1) One(0x39, p.Down.X, p.Down.Y);
        foreach (var (x, y) in p.Columns) S(0x39, x, y); foreach (var (x, y) in p.Pots) o.Add(RoomObject.Pot(x, y)); foreach (var (x, y) in p.Chests) { o.Add(RoomObject.Chest(x, y)); d.Chests.Add(new RoomChest(ReceiptId.TwentyRupees)); }
        foreach (var (x, y) in p.Torches) d.Torches.Add(new RoomTorch(x, y, true));
        if (Arg("TP_FOES") is { Length: > 0 } foes) { var kinds = foes.Split(','); int k = 0; foreach (var (x, y) in p.Foes) d.Sprites.Add(new RoomSprite((SpriteId)System.Convert.ToInt32(kinds[k++ % kinds.Length], 16), x / 2, y / 2)); }
        d.SetStairDestination(0, (RoomId)MidOf(f + 1)); d.SetStairDestination(1, (RoomId)MidOf(f - 1)); d.HoleDestination = (RoomId)MidOf(f - 1);
        if (_look[s] != lk)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) { var e = new RoomDefinition(); e.CopyLookFrom(d); e.Layout = RoomLayout.OneRoom; e.Tag1 = e.Tag2 = 0; Game.World.Rooms[(RoomId)(mid + dx + dy * 16)].Set(e); }
        }
        Game.World.Rooms[(RoomId)mid].Set(d); if (_look[s] == null) Game.World.Rooms.SetBigRoom((RoomId)(mid - 17), 3, 3); _look[s] = lk;
        Game.World.Rooms[(RoomId)mid].ForgetState(); _made[s] = p; double ms = t.Elapsed.TotalMilliseconds; _worst = System.Math.Max(_worst, ms); _sum += ms; _count++;
        if (_count <= 4) Say($"floor {f} made in room {mid:X}: plan {plan:F1} ms, all {ms:F1} ms, {o.Count} pieces");
    }

    // the room just drawn by the game: everything that is not one of its real things painted again from the plan
    void Paint(int room)
    {
        if (room >> 8 != Bank) return; var m = Game.Memory; Plan p = null; foreach (var q in _made) if (q != null && MidOf(q.Number) == room) p = q;
        if (p == null) { for (int i = 0; i < 4096; i++) { m.Set_dung_bg2(i, None); m.Set_dung_bg1(i, None); } return; }
        ushort G(int x, int y) => m.Get_dung_bg2(y * 64 + x); var old = new ushort[4096]; for (int i = 0; i < 4096; i++) old[i] = m.Get_dung_bg2(i);
        var keep = new bool[4096]; void Keep(int x, int y, int w, int h) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (i is >= 0 and < 64 && j is >= 0 and < 64) keep[j * 64 + i] = true; }
        void Stairs(int x, int y) => Keep(x, y, 4, 3); Stairs(p.Up.X, p.Up.Y); if (p.Number > 1) Stairs(p.Down.X, p.Down.Y);
        foreach (var (x, y) in p.Columns) Keep(x, y, 2, 4); foreach (var (x, y) in p.Pots) Keep(x, y, 2, 2); foreach (var (x, y) in p.Chests) Keep(x, y, 2, 2); foreach (var (x, y) in p.Torches) Keep(x, y, 2, 2);
        // the bare floor's pattern (4 x 4 tiles): from a place without anything on it
        var bare = new ushort[16]; for (int i = 0; i < 16; i++) { int fx = 20 + i % 4, fy = 20 + i / 4; for (int k = 0; keep[fy * 64 + fx] && k < 6; k++) fx += 4; bare[i] = G(fx, fy); }
        bool F(int x, int y) => p.M[System.Math.Clamp(y, 0, 63) * 64 + System.Math.Clamp(x, 0, 63)] == Plan.Floor && x is >= 0 and < 64 && y is >= 0 and < 64; bool V(int x, int y) => x is < 0 or > 63 || y is < 0 or > 63 || p.M[y * 64 + x] == Plan.Void; bool W(int x, int y) => !F(x, y) && !V(x, y);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int i = y * 64 + x; m.Set_dung_bg1(i, None); if (keep[i]) continue; ushort t = None;
                if (F(x, y))
                {
                    bool n = V(x, y - 1), s = V(x, y + 1), w = V(x - 1, y), e = V(x + 1, y);
                    t = n && w ? old[62 * 64 + 40] : n && e ? old[62 * 64 + 42] : s && w ? old[63 * 64 + 40] : s && e ? old[63 * 64 + 42]     // the platform's corners
                      : s ? old[60 * 64 + 41] : n ? old[61 * 64 + 41] : e ? old[60 * 64 + 43] : w ? old[61 * 64 + 43]                         // its sides
                      : V(x + 1, y + 1) ? old[60 * 64 + 40] : V(x - 1, y + 1) ? old[60 * 64 + 42] : V(x + 1, y - 1) ? old[61 * 64 + 40] : V(x - 1, y - 1) ? old[61 * 64 + 42]   // a pit's corners
                      : bare[(y & 3) * 4 + (x & 3)];
                }
                else if (W(x, y)) { int k = 0; while (W(x, y + k + 1)) k++; t = old[(63 - k) * 64 + (x & 1)]; }
                else
                {
                    // the slab's side under a south edge: two rows of brick, then two that fade into the depth
                    int k = 1; while (k <= 4 && V(x, y - k)) k++;
                    if (k <= 4 && F(x, y - k)) t = k <= 2 ? old[(60 + k - 1) * 64 + 44 + (x & 1)] : old[(60 + k - 3) * 64 + 46 + (x & 1)];
                    bool stairs = y == p.Up.Y - 1 && x - p.Up.X is >= 0 and < 4 || y == p.Down.Y - 1 && x - p.Down.X is >= 0 and < 4;   // (the stairs' own trigger is a tile above them)
                    Game.World.Tiles.SetInRoom((RoomId)room, x, y, stairs ? null : TileBehavior.Pit); m.Set_dung_bg2(i, t); continue;
                }
                Game.World.Tiles.SetInRoom((RoomId)room, x, y, null); m.Set_dung_bg2(i, t);
            }
    }

    void Step()
    {
        Keys = 0; if (!Game.World.IsPlaying || !Game.World.IsIndoors) return; int room = (int)(Game.World.Room ?? 0); _n++;
        if (room >> 8 != Bank)
        {
            if (++_out % 60 == 30) { var p = _made[(_floor % 3 + 3) % 3]; Say($"into floor {_floor}, room {MidOf(_floor):X} at {p.Land.X / 2},{p.Land.Y / 2}"); Game.World.Rooms.Enter((RoomId)MidOf(_floor), p.Land.X / 2, p.Land.Y / 2); }
            return;
        }
        Plan here = null; foreach (var q in _made) if (q != null && MidOf(q.Number) == room) here = q; if (here == null) return;
        if (here.Number != _floor || _room < 0)
        {
            bool up = here.Number > _floor; if (_room >= 0) { if (up) _climbed++; Say($"floor {_floor} -> {here.Number} after {_n - _since} frames, link {Game.Link.X - Game.World.Rooms[(RoomId)room].WorldX(0)},{Game.Link.Y - Game.World.Rooms[(RoomId)room].WorldY(0)} (stairs {here.Down.X * 8},{here.Down.Y * 8})"); }
            _floor = here.Number; _room = room; _since = _n; _best = System.Math.Max(_best, _floor); Make(_floor + 1); Make(_floor - 1);
            if (_floor >= ArgI("TP_TOP", 1000)) { Say($"TOP reached: {_climbed} climbs, floors made {_count}, worst {_worst:F1} ms, mean {_sum / _count:F1} ms, {_n} frames"); Finished = true; }
        }
        _land ??= new LandBack(); var r = Game.World.Rooms[(RoomId)room]; var v = _land.View; int fr = _n; var pl = _plan.LastOrDefault(q => q.At <= fr); float want = Arg("TP_PLAN") != "" && pl.Floor > 0 ? pl.Floor : _floor; _height = _height == 0 ? want : _height + (want - _height) * 0.05f;
        v.LookX = Game.Camera.X + 128 - r.WorldX(256); v.LookY = Game.Camera.Y + 112 - r.WorldY(256); v.Time = _n / 60f; v.Height = _height * 40; (v.Night, v.Dusk, v.Dark, v.Fog) = (pl.Night, pl.Dusk, pl.Dark, pl.Fog);
        if (Arg("TP_LAND") != "0") _land.Draw(); if (Arg("TP_ROBOT") == "1") Robot(here, r);
    }

    // walks to the stairs up along the plan's own way
    void Robot(Plan p, Room r)
    {
        int lx = Game.Link.X - r.WorldX(0), ly = Game.Link.Y - r.WorldY(0) + 8; if (_waysFor != p.Number) { _ways = p.Ways(p.Up.X + 1, p.Up.Y + 4); _waysFor = p.Number; _stuck = 0; }
        if ((lx, ly) == _lastAt) _stuck++; else _stuck = 0; _lastAt = (lx, ly); if (_n - _since == 2400) { Say($"NO WAY UP on floor {p.Number}: link {lx},{ly}, stairs {p.Up.X * 8},{p.Up.Y * 8}"); Finished = true; } if (_stuck == 300) { for (int j = -2; j < 5; j++) Say($"  {ly / 8 + j,3}: " + string.Join(" ", Enumerable.Range(-3, 9).Select(i => $"{(int)(Game.World.Tiles.BehaviorAt(r.WorldX((lx / 8 + i) * 8), r.WorldY((ly / 8 + j) * 8)) ?? 0):X2}{(p.Stand(lx / 8 + i, ly / 8 + j) ? '+' : ' ')}"))); } if (_stuck == 300) Say($"STUCK on floor {p.Number} at {lx},{ly} (tile {lx / 8},{ly / 8}) mask {p.M[System.Math.Clamp(ly / 8, 0, 63) * 64 + System.Math.Clamp(lx / 8, 0, 63)]}");
        int ux = (p.Up.X + 1) * 8, uy = (p.Up.Y + 4) * 8; const int Up = 0x10, Down = 0x20, Left = 0x40, Right = 0x80;
        if (System.Math.Abs(lx - ux) <= 2 && ly <= uy + 12) { Keys = Up | (lx < ux - 1 ? Right : lx > ux + 1 ? Left : 0); return; }
        int x = (lx + 4) / 8, y = (ly + 4) / 8, at = Dist(x, y), ox = lx - x * 8, oy = ly - y * 8;   // (within 2 pixels is close enough: the game itself nudges Link past corners)
        if (at < 0) { for (int k = 0; k < 9 && at < 0; k++) { int a = Dist(x + k % 3 - 1, y + k / 3 - 1); if (a >= 0) { x += k % 3 - 1; y += k / 3 - 1; at = a; } } Keys = (lx < x * 8 ? Right : lx > x * 8 ? Left : 0) | (ly < y * 8 ? Down : ly > y * 8 ? Up : 0); return; }
        foreach (var (a, b, key) in new[] { (x, y - 1, Up), (x, y + 1, Down), (x - 1, y, Left), (x + 1, y, Right) })
            if (Dist(a, b) is >= 0 and var q && q < at) { Keys = a != x ? oy > 2 ? Up : oy < -2 ? Down : key : ox > 2 ? Left : ox < -2 ? Right : key; return; }
        int Dist(int a, int b) => a is < 0 or > 62 || b is < 0 or > 62 ? -1 : _ways[b * 64 + a];
    }
}
