using Triforge.Api;

// The RPG part seen in the fight: every blow's number, life bars, experience flying to Link, a level without a stop, and a boss's gift: one of three cards with small moving pictures
// (Link's own moves, recorded while he makes them: nothing in the package). TP_RPG=1 on an arena floor; TP_FIGHT=AT:id:x:y,... foes; TP_CARDS=AT
public sealed partial class HyruleBelowMod
{
    sealed class Num { public ModImage P; public float X, Y; public int Age; }
    sealed class Orb { public float X, Y, Vx, Vy; public int Age; }
    readonly List<Num> _nums = new(); readonly List<Orb> _orbs = new(); readonly Dictionary<int, (Sprite S, int Max, int Hp)> _life = new(); int _level = 1, _xp, _burst = -1, _cool, _cards = -1; readonly Dictionary<string, List<ActorPicture>> _moves = new(); readonly Random _dice = new(5); readonly Dictionary<string, ModImage> _texts = new();
    const uint Gold = 0xff48c8f8, White = 0xfff8f8f8, Red = 0xff5060f8, Green = 0xff68e078;
    ModImage Words(string s, uint c) => _texts.TryGetValue(s + c, out var p) ? p : _texts[s + c] = ModImage.Text(s, c, false);
    static int Need(int level) => 6 + 4 * level;

    void Rpg()
    {
        if (Arg("TP_RPG") != "1") return; Game.Items.Functions.DashWithoutBoots = true; Game.Rules.Enemies.LetSpritesWorkAnywhere(); FixExplosionsSoon = true;
        Game.Events.Sprites.Damaging.Subscribe(e =>
        {
            if (e.Sprite is not { } s || s.Kind == ActorKind.Boss) return; if (!_life.TryGetValue(s.Slot, out var l) || l.S != s) l = (s, 32, 32); bool big = _dice.Next(5) == 0; int d = 10 + _level - 1 + _dice.Next(-1, 2); if (big) d *= 2; l.Hp -= d; _life[s.Slot] = l;
            _nums.Add(new Num { P = big ? Words(d + "!", Gold) : Words(d.ToString(), White), X = s.X + 8 - (d > 9 ? 9 : 5), Y = s.Y - 8 }); if (l.Hp > 0) { s.Health = 200; e.Amount = 1; } else { s.Health = 1; e.Amount = 250; }
        });
        Game.Events.Sprites.Died.Subscribe(e => { if (e.Sprite is not { } s || !_life.Remove(s.Slot)) return; for (int k = 0; k < 7; k++) { float a = _dice.NextSingle() * MathF.Tau; _orbs.Add(new Orb { X = s.X + 8, Y = s.Y + 8, Vx = 1.6f * MathF.Cos(a), Vy = 1.6f * MathF.Sin(a) }); } Say($"frame {_n}: {s.Name} beaten"); });
    }

    void EachRpg(int bx, int by)
    {
        if (Arg("TP_RPG") != "1") return; var m = Game.Memory; int lx = Game.Link.X, ly = Game.Link.Y; Record();
        foreach (var f in Arg("TP_FIGHT").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(z => z.Split(':')))
            if (int.Parse(f[0]) == _n) Game.Enemies[(EnemyId)Convert.ToInt32(f[1], 16)].Spawn(bx + int.Parse(f[2]), by + int.Parse(f[3]), s => { s.Health = 200; Say($"frame {_n}: {s.Name} comes"); });
        if (_cards < 0 && _n > ArgI("TP_FIGHTER", 405) && Arg("TP_FIGHT") != "") Fighter(bx, by);
        foreach (var z in Game.Actors.Sprites.ToArray())
        {
            if (!z.Exists || z.Kind != ActorKind.Enemy) continue; if (z.State is SpriteState.Active or SpriteState.Stunned) { if (_n % 3 == 0 || !_clean.ContainsKey(z.Slot)) { try { if (Game.Sprites[z.GameType].Pictures.Frame(z.Frame, (int)m.Get_sprite_D(z.Slot)) is { } fr) _clean[z.Slot] = fr; } catch { } } continue; }
            if (z.State is SpriteState.Falling or SpriteState.FallingDown) { if (_clean.Remove(z.Slot, out var im)) _down.Add((_shown - 1, z.X - bx - im.OriginX, z.Y - by - im.OriginY, im.Image.GetPixels(), im.Image.Width, im.Image.Height, 2, 1)); _life.Remove(z.Slot); z.Remove(); Say($"frame {_n}: {z.Name} over the edge"); for (int k = 0; k < 7; k++) { float a = _dice.NextSingle() * MathF.Tau; _orbs.Add(new Orb { X = z.X + 8, Y = z.Y + 8, Vx = 1.6f * MathF.Cos(a), Vy = 1.6f * MathF.Sin(a) }); } }
        }
        foreach (var o in _orbs) { o.Age++; if (o.Age < 14) { o.X += o.Vx; o.Y += o.Vy; o.Vx *= .9f; o.Vy *= .9f; } else { float q = Math.Min(1, (o.Age - 14) / 22f), dx = lx + 8 - o.X, dy = ly + 8 - o.Y; o.X += dx * (.08f + .5f * q); o.Y += dy * (.08f + .5f * q); if (dx * dx + dy * dy < 30) { o.Age = 999; _xp++; if (_xp >= Need(_level)) { _xp = 0; _level++; _burst = 0; m.link_health_current = (byte)Math.Min(m.link_health_capacity, m.link_health_current + 8); Say($"frame {_n}: level {_level}"); } } } if (o.Age < 900) Game.Graphics.DrawWorldInFront(Spark(o.Age), 0, (int)o.X - 2, (int)o.Y - 2, 3); }
        _orbs.RemoveAll(o => o.Age > 900);
        foreach (var k in _life.Keys.ToArray()) { var l = _life[k]; if (!l.S.Exists) { _life.Remove(k); continue; } if (l.Hp < l.Max && l.Hp > 0) Game.Graphics.DrawWorldInFront(Bar(18, l.Hp * 16 / l.Max, Red, 4), 0, l.S.X - 1, l.S.Y - 7, 3); }
        foreach (var q in _nums) { q.Age++; float up = q.Age < 8 ? 9 * (1 - (1 - q.Age / 8f) * (1 - q.Age / 8f)) : 9; Game.Graphics.DrawWorldInFront(q.P, 0, (int)q.X, (int)(q.Y - up - Math.Max(0, q.Age - 22) * .5f), 3); } _nums.RemoveAll(q => q.Age > 40);
        if (_burst >= 0) { int t = _burst++; for (int k = 0; k < 16; k++) { float a = k * MathF.Tau / 16 + t * .05f, r = 6 + 34 * (1 - MathF.Exp(-t / 12f)); if (t < 46) Game.Graphics.DrawWorldInFront(Spark(t + k * 3), 0, (int)(lx + 6 + r * MathF.Cos(a)), (int)(ly + 6 + r * .8f * MathF.Sin(a)), 3); } var w = Words("LEVEL " + _level, Gold); int rise = Math.Min(16, t); if (t < 90) { Game.Graphics.DrawWorldInFront(w, 0, lx + 8 - w.Width / 2, ly - 14 - rise, 3); if (t > 14) { var p = Words("ATTACK " + (9 + _level), White); Game.Graphics.DrawWorldInFront(p, 0, lx + 8 - p.Width / 2, ly - 4 - rise, 3); } } else _burst = -1; }
        if (_cards < 0) Game.Graphics.DrawHud(Words("LV" + _level, Gold), 0, 160, 44); if (_cards < 0) Game.Graphics.DrawHud(Bar(58, _xp * 56 / Need(_level), Green, 6), 0, 192, 46);
        if (Arg("TP_CARDS") is { Length: > 0 } c && _n == int.Parse(c)) { _cards = 0; Game.Actors.AreHeld = true; _cardPics.Clear(); _stage = new uint[88 * 66]; var px = _made2[_shown].L.Px; for (int y = 0; y < 66; y++) for (int x = 0; x < 88; x++) _stage[y * 88 + x] = px[(200 + y) * 512 + 200 + x]; } if (_cards >= 0) Cards();
    }

    static readonly Dictionary<int, ModImage> s_sparks = new();
    static ModImage Spark(int age) { int k = age / 4 % 3; if (s_sparks.TryGetValue(k, out var p)) return p; var px = new uint[25]; void P(int x, int y, uint c) => px[y * 5 + x] = c; P(2, 2, 0xffffffff); if (k != 1) { P(1, 2, Gold); P(3, 2, Gold); P(2, 1, Gold); P(2, 3, Gold); } if (k == 2) { P(0, 2, 0xff2080c8); P(4, 2, 0xff2080c8); P(2, 0, 0xff2080c8); P(2, 4, 0xff2080c8); } return s_sparks[k] = new ModImage(5, 5, px); }
    static readonly Dictionary<(int, int, uint, int), ModImage> s_bars = new();
    static ModImage Bar(int w, int full, uint color, int h) { if (s_bars.TryGetValue((w, full, color, h), out var p)) return p; var px = new uint[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 ? 0xff181010 : x <= full ? y == 1 ? Mix(color, White, .45f) : color : 0xff402828; return s_bars[(w, full, color, h)] = new ModImage(w, h, px); }
    static uint Mix(uint a, uint b, float t) { uint r = 0xff000000; for (int k = 0; k < 24; k += 8) r |= (uint)((a >> k & 255) * (1 - t) + (b >> k & 255) * t) << k; return r; }

    // Link's own moves for the cards: a cut, the spin, the dash
    void Record()
    {
        if (Arg("TP_FIGHTER") != "") return;
        void Take(string name, int from, int to) { if (_n < from || _n > to) return; if (!_moves.TryGetValue(name, out var l)) _moves[name] = l = new(); if (Game.Link.Picture() is { } p) l.Add(p); }
        if (_n is > 60 and < 64) Keys = 1; if (_n is > 100 and < 175) Keys = 1; if (_n is > 240 and < 318) Keys = 256 | 32; if (_n is > 334 and < 372) Keys = 16; Take("cut", 62, 84); Take("spin", 176, 204); Take("dash", 292, 316); if (_n == 206 || _n == 330) Say($"frame {_n}: moves {string.Join(", ", _moves.Select(q => q.Key + " " + q.Value.Count))}, link at {Game.Link.X - Game.World.Rooms[RoomOf(_shown)].WorldX(0)},{Game.Link.Y - Game.World.Rooms[RoomOf(_shown)].WorldY(0)}");
    }

    // a simple fighter: goes to the nearest foe and cuts
    void Fighter(int bx, int by)
    {
        var f = Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Health > 0 && _life.ContainsKey(s.Slot) | s.Kind == ActorKind.Enemy).OrderBy(s => Math.Abs(s.X - Game.Link.X) + Math.Abs(s.Y - Game.Link.Y)).FirstOrDefault(); if (f == null) { Keys = 0; return; }
        int dx = f.X - Game.Link.X, dy = f.Y - Game.Link.Y; const int Up = 16, Down = 32, Left = 64, Right = 128; bool side = Math.Abs(dx) > Math.Abs(dy); int far = side ? Math.Abs(dx) : Math.Abs(dy), off = side ? dy : dx, dir = side ? dx > 0 ? Right : Left : dy > 0 ? Down : Up; if (_cool > 0) _cool--;
        if (far < 30 && Math.Abs(off) < 12) { Keys = _cool == 0 ? dir | 1 : _cool > 12 ? 0 : _cool < 3 ? dir : 0; if (_cool == 0) _cool = 17; } else Keys = Math.Abs(off) > 7 ? side ? dy > 0 ? Down : Up : dx > 0 ? Right : Left : dir;
    }

    ModImage _veil; readonly Dictionary<(int, bool, int), ModImage> _cardPics = new();
    void Cards()
    {
        int t = _cards++, at = t < 70 ? 0 : t < 120 ? 1 : t < 165 ? 2 : 1, chosen = t >= 205 ? t - 205 : -1; Keys = 0; if (_veil == null) { var px = new uint[640 * 240]; for (int y = 0; y < 240; y++) for (int x = 0; x < 640; x++) if (((x + y) & 1) == 0) px[y * 640 + x] = 0xff180c08; _veil = new ModImage(640, 240, px); } if (t > 4) Game.Graphics.DrawScreenInFront(_veil, -192, 0);
        string[][] words = [["WIDE CUT", "EVERY THIRD", "CUT GOES", "ALL ROUND"], ["DASH", "RUN STRAIGHT", "THROUGH", "YOUR FOES"], ["DOUBLE", "YOUR SHADOW", "COPIES EVERY", "CUT"]]; string[] move = ["spin", "dash", "cut"]; var head = Words("CHOOSE A GIFT", Gold); Game.Graphics.DrawScreenInFront(head, 128 - head.Width / 2, 44);
        for (int k = 0; k < 3; k++) { if (chosen > 24 && k != at) continue; int frame = t / 2; float rise = 1 - Math.Clamp((t - 6 - k * 7) / 16f, 0, 1); rise = rise * rise * rise; int x = 128 - 56 + (k - 1) * 124, y = 62 + (int)(190 * rise) - (k == at && rise == 0 ? 3 : 0); if (chosen > 24) { x += (int)((128 - 56 - x) * Math.Min(1, (chosen - 24) / 14f)); } if (y < 230) Game.Graphics.DrawScreenInFront(Card(k, k == at, frame % 60, words[k], move[k], chosen is >= 0 and < 24 && chosen / 4 % 2 == 0 && k == at), x, y); }
        if (chosen > 70) { _cards = -1; Game.Actors.AreHeld = false; }
    }

    ModImage Card(int k, bool on, int frame, string[] words, string move, bool flash)
    {
        const int W = 112, H = 148; if (!flash && _cardPics.TryGetValue((k, on, frame), out var known)) return known; var px = new uint[W * H]; uint gold = on ? 0xff58d0ff : 0xff5a78a0, fill = 0xff48241c, deep = 0xff30140c; if (flash) { gold = 0xffffffff; fill = 0xffa07858; }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int e = Math.Min(Math.Min(x, W - 1 - x), Math.Min(y, H - 1 - y)); bool corner = Math.Min(x, W - 1 - x) + Math.Min(y, H - 1 - y) < 3; if (corner) continue; px[y * W + x] = e == 0 ? 0xff100808 : e == 1 ? gold : e == 2 ? Mix(gold, 0xff100808, .55f) : e == 3 ? 0xff100808 : Mix(fill, deep, y / (float)H); }
        // the little stage: this floor's own stone, Link making the move
        for (int y = 12; y < 78; y++) for (int x = 12; x < W - 12; x++) { bool rim = x == 12 || x == W - 13 || y == 12 || y == 77; px[y * W + x] = rim ? 0xff100808 : _stage != null ? _stage[(y - 12) * 88 + x - 12] : 0xff586830; }
        void Put(ModImage im, int ox, int oy, Func<uint, uint> tint = null) { var p = im.GetPixels(); for (int y = 0; y < im.Height; y++) for (int x = 0; x < im.Width; x++) { uint c = p[y * im.Width + x]; int a = ox + x, b = oy + y; if (c >> 24 != 0 && a > 12 && a < W - 13 && b > 12 && b < 77) px[b * W + a] = tint == null ? c : tint(c); } }
        if (_moves.TryGetValue(move, out var l) && l.Count > 0)
        {
            var q = l[Math.Min(frame * l.Count / (move == "dash" ? 60 : 40), l.Count - 1)]; if (move == "dash") q = l[frame % l.Count]; int cx = W / 2 - 8, cy = 34; if (k == 2) { Put(q.Image, cx + 14 + q.OffsetX, cy + q.OffsetY, c => Mix(c, 0xff40102a, .78f)); Put(q.Image, cx - 14 + q.OffsetX, cy + q.OffsetY); } else if (k == 1) { int yy = 10 + frame % 30 * 2; for (int g = 3; g > 0; g--) { int gy = yy - g * 9; Put(q.Image, cx + q.OffsetX, gy + q.OffsetY, c => Mix(c, 0xff586830, .35f + .18f * g)); } Put(q.Image, cx + q.OffsetX, yy + q.OffsetY); } else Put(q.Image, cx + q.OffsetX, cy + q.OffsetY);
        }
        void Line(string s, int y, uint c) { var p = Words(s, c); Put2(p, W / 2 - p.Width / 2, y); } void Put2(ModImage im, int ox, int oy) { var p = im.GetPixels(); for (int y = 0; y < im.Height; y++) for (int x = 0; x < im.Width; x++) if (p[y * im.Width + x] >> 24 != 0 && ox + x is >= 0 and < W) px[(oy + y) * W + ox + x] = p[y * im.Width + x]; }
        Line(words[0], 84, Gold); for (int i = 1; i < words.Length; i++) Line(words[i], 90 + i * 12, White); var r = new ModImage(W, H, px); if (!flash) _cardPics[(k, on, frame)] = r; return r;
    }
    uint[] _stage; bool FixExplosionsSoon; readonly Dictionary<int, SpriteFrame> _clean = new();
}
