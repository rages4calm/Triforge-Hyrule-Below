using System.Diagnostics;
using Triforge.Api;

// Fights inside the tower: a boss hit until he falls (his end is ours: nothing of the game's story, no heart container), and Link's last blow: no game over, he falls past
// the floors he climbed into the last garden. TP_HIT=AT:EVERY (the boss gets a sword's blow every so many frames), TP_LAST=1, TP_HEARTS=n
public sealed partial class HyruleBelowMod
{
    int _fallT, _fallFrom, _fallTo, _fallFrames, _fallWait, _fallX, _fallY, _hurts; float _fcx, _fcy, _flx, _fly; float _fallMs, _fallWorst; readonly List<(float X, float Y, float Vx, float Vy, float Lag, int Kind)> _purse = new(); SpriteFrame[] _rupees; bool _bossDying; int _halfs;

    void Fights()
    {
        if (Arg("TP_HIT") != "") Game.Events.Sprites.Damaging.Subscribe(e =>
        {
            if (e.Sprite is not { } s || _bossDying || s.Kind != ActorKind.Boss) { if (_bossDying) e.Cancel = true; return; } if (_hurts++ < 12) Say($"frame {_n}: {s.Name} #{s.Slot} health {s.Health}, blow {e.Amount}");
            if (e.Amount < s.Health) return; e.Cancel = true; _bossDying = true; FixExplosions(); if (_roofs.TryGetValue(_shown, out var rf)) { foreach (var (qx, qy) in rf.Broken) Up(qx, qy, 4 + 3 * _rising.Count); rf.Broken.Clear(); } int bx = Game.World.Rooms[RoomOf(_shown)].WorldX(0), by = Game.World.Rooms[RoomOf(_shown)].WorldY(0), n = _n; Say($"frame {_n}: the last blow on {s.Name}: his end begins");
            Game.Effects.DefeatBoss(s, heartContainer: false, died: () => { int x = s.X - bx + 8, y = s.Y - by + 8; Say($"frame {_n}: he is gone after {_n - n} frames, at {x},{y}; the Start menu is {(Game.Memory.flag_block_link_menu == 0 ? "open" : "shut")}, module {Game.World.Module}, still in the tower {IndexOf((int)(Game.World.Room ?? 0)) >= 0}"); foreach (var o in Game.Actors.Sprites.ToArray()) if (o.Exists && o.Kind == ActorKind.Boss) o.Remove(); Game.Memory.flag_block_link_menu = 0; if (_roofs.TryGetValue(_shown, out var r)) { r.From = 0; r.X = Math.Clamp(x, 130, 382); r.Y = Math.Clamp(y, 240, 432); } _bossDying = false; });
        });
        if (Arg("TP_LAST") == "1") Game.Events.Player.Damaging.Subscribe(e =>
        {
            if (_shown < 1) return; if (_fallT > 0) { e.Cancel = true; return; } if (e.Amount < Game.Memory.link_health_current) { Say($"frame {_n}: Link is hit by {e.Attacker?.Name ?? "?"} for {e.Amount}, has {Game.Memory.link_health_current}"); return; }
            e.Cancel = true; Game.Memory.countdown_for_blink = 58; Say($"frame {_n}: the last blow, by {e.Attacker?.Name ?? "?"} ({e.Amount} of {Game.Memory.link_health_current}): he falls"); StartFall();
        });
    }

    void EachFight()
    {
        if (Arg("TP_HALF") == "1" && (Game.Memory.load_chr_halfslot_even_odd != 0 || _bossDying) && _halfs++ < 40) Say($"frame {_n}: half slot {Game.Memory.load_chr_halfslot_even_odd}, nmi {Game.Memory.nmi_subroutine_index}, submodule {Game.Memory.submodule_index}, target {Game.Memory.Word(0x116):x}");
        if (Arg("TP_HEARTS") is { Length: > 0 } hearts && _n == 75) { Game.Memory.link_health_capacity = Game.Memory.link_health_current = (byte)(int.Parse(hearts) * 8); }
        if (Arg("TP_HIT") is { Length: > 0 } hit && hit.Split(':').Select(int.Parse).ToArray() is var q && _n >= q[0] && (_n - q[0]) % q[1] == 0 && !_bossDying)
            foreach (var s in Game.Actors.Sprites.ToArray()) if (s.Exists && s.Kind == ActorKind.Boss && s.IsAlive) { s.PendingDamage = 4; s.HitFlash = 25; break; }
    }

    // (lab only: a one-line fix for the engine tried from here. With LetSpritesWorkAnywhere a boss's explosions, which are sprites of type 0 in state 4, are drawn with the raven's graphics)
    bool _bankFixed;
    void FixExplosions()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic; if (_bankFixed) return; _bankFixed = true;
        var t = typeof(Sprite).Assembly.GetTypes().First(t => t.Name == "ModHost"); object en = t.GetField("Enemies", all)?.GetValue(null) ?? t.GetProperty("Enemies", all)?.GetValue(null); var f = en?.GetType().GetField("SpriteOwnBank", all); if (f?.GetValue(en) is not Delegate d) { Say("explosions: nothing to fix"); return; }
        var w = (Delegate)typeof(HyruleBelowMod).GetMethod("WrapBank", all).MakeGenericMethod(f.FieldType.GetGenericArguments()[1]).Invoke(null, new object[] { d }); f.SetValue(en, w); Say("explosions: fixed for the lab");
    }
    static Func<int, T> WrapBank<T>(Delegate d) where T : class => k => Game.Memory.Get_sprite_state(k) == 4 && Game.Memory.Get_sprite_A(k) != 0 ? null : (T)d.DynamicInvoke(k);

    void StartFall()
    {
        _fallFrom = _shown; _fallTo = Math.Max(1, (_shown - 1) / 10 * 10); _fallT = 1; _fallWait = 0; _petals.Clear(); _fallMs = _fallWorst = 0; _fallFrames = Math.Min(260, 70 + 14 * (_fallFrom - _fallTo)); var r = Game.World.Rooms[RoomOf(_shown)]; int bx = r.WorldX(0), by = r.WorldY(0), shift = Shift(Game.Graphics.View.Current.Sides);
        (_fcx, _fcy) = (Game.Camera.X - bx + 128 + shift, Game.Camera.Y - by + 113); (_flx, _fly) = (Game.Link.X - bx, Game.Link.Y - by); Game.Actors.AreHeld = true; _dive.Clear(); foreach (var (f, a) in _made2) if (f <= _shown) _dive[f] = a.L;
        _rupees ??= new[] { SpriteId.GreenRupee, SpriteId.BlueRupee, SpriteId.RedRupee }.Select(i => { try { return Game.Sprites[i].Pictures.Frame(0); } catch { return null; } }).Where(z => z != null).ToArray(); _purse.Clear(); var rnd = new Random(_n); for (int k = 0; k < 22; k++) { float a = rnd.NextSingle() * MathF.Tau, v = .5f + 1.4f * rnd.NextSingle(); _purse.Add((0, 0, MathF.Cos(a) * v, MathF.Sin(a) * v, .5f + 1.6f * rnd.NextSingle(), k % 7 == 0 ? 2 : k % 3 == 0 ? 1 : 0)); }
        foreach (int k in _made2.Keys.ToArray()) if (k > _fallTo + 1 || k < _fallTo - 6) _made2.Remove(k);
    }

    // one frame of the long fall; the garden's room is entered while only this picture shows
    void LongFall()
    {
        var m = Game.Memory; var v = _view; var w = Stopwatch.StartNew(); _fallT++; float t = Math.Min(1, _fallT / (float)_fallFrames), a = .34f, b = .20f, k = 1 / (1 - a / 2 - b / 2), fell = t < a ? k * t * t / (2 * a) : t < 1 - b ? k * (t - a / 2) : 1 - k * (1 - t) * (1 - t) / (2 * b), h = _fallFrom + (_fallTo - _fallFrom) * fell;
        int up = Math.Max(_fallTo, (int)MathF.Ceiling(h - .001f)); v.Levels.Clear(); v.Things.Clear(); for (int j = up; j > up - 6 && j > 0; j--) { if (!_dive.TryGetValue(j, out var l)) { var st = Storeys.Make(_seed, j, _looks); var d = StoreyDraw.Define(st); l = TowerView.Make(StoreyDraw.Picture(st, d, out _, _back.View.LightMips[0]), st.M, Enumerable.Range(0, 4096).Where(i => StoreyDraw.Own(st, i))); _dive[j] = l; } v.Levels.Add(l); } v.Prepare();
        if (_fallT == _fallFrames - 46) { _base = _fallTo; for (int f = _base - 5; f <= _base + 1; f++) Build(f); _way2 = null; var g = _made2[_fallTo].S; int gx = g.Name == "garden" ? 256 : g.Down.X * 8 + 8, gy = g.Name == "garden" ? 368 : 128; _fallX = gx; _fallY = gy; Game.Actors.AreHeld = false; Game.World.Rooms.Enter(RoomOf(_fallTo), gx / 16, gy / 16); }
        var (ex, ey) = _fallX > 0 ? CameraFor(_fallX, _fallY) : (128, 144); float q = Smooth(t); int shift = Shift(Game.Graphics.View.Current.Sides); v.CamX = _fcx + (ex + 128 - _fcx) * q; v.CamY = _fcy + (ey + 113 - _fcy) * q; v.Moving = true; v.Lift = (up - h) * v.Step; v.Fade = Smooth((1 - (up - h) - .08f) / .84f);
        v.Time = _n / 60f; Outside(v, h, false); Eye(v, h); m.TM_copy &= 0xEF; Game.Graphics.HideGameLayers(true, true); foreach (int at in new[] { 0xf2, 0xf4, 0x132, 0x134 }) m.SetWord(0xC700 + at, 0x7f); m.flag_update_hud_in_nmi = 1;
        float lx = _flx + ((_fallX > 0 ? _fallX : 248) - _flx) * q, ly = _fly + ((_fallY > 0 ? _fallY : 380) - _fly) * q; if (_rupees is { Length: > 0 }) for (int i = 0; i < _purse.Count; i++) { var p = _purse[i]; float age = _fallT, z = -MathF.Min(330, p.Lag * age * (.55f + .012f * age)); var im = _rupees[Math.Min(p.Kind, _rupees.Length - 1)]; if (z > -330) v.Things.Add(new(im.Image.GetPixels(), im.Width, im.Height, lx + 4 + p.Vx * age * .9f, ly + 6 + p.Vy * age * .7f, z, 1, 0, 0)); }
        v.Render(_vpx, LandBack.W, LandBack.H, LandBack.Left, LandBack.Top); if (_linkPic != null) { _linkX = _endX = lx + 3 * MathF.Sin(_fallT * .21f); _linkY = _endY = ly; float s = t < .12f ? 1 - .1f * t / .12f : .9f + .1f * Smooth((t - .85f) / .15f); Falling(Math.Clamp((s - .35f) / .65f, 0, 1), v.CamX - 128, v.CamY - 113); }
        for (int i = 0; i < LandBack.H / 32; i++) { var c = new uint[LandBack.W * 32]; Array.Copy(_vpx, i * 32 * LandBack.W, c, 0, c.Length); Game.Graphics.DrawBackdrop(new ModImage(LandBack.W, 32, c), 0, LandBack.Left, LandBack.Top + i * 32); }
        float ms = (float)w.Elapsed.TotalMilliseconds; _fallMs += ms; if (_fallT > 3) _fallWorst = Math.Max(_fallWorst, ms);
        if (_fallT >= _fallFrames && _shown == _fallTo && Game.World.IsPlaying && ++_fallWait > 1 || _fallT > _fallFrames + 200) { Say($"frame {_n}: fell from floor {_fallFrom} into {_fallTo} ({_made2[_fallTo].S.Name}) in {_fallT} frames, mean {_fallMs / _fallT:F1} ms, worst {_fallWorst:F1}; hearts {m.link_health_current / 8f} of {m.link_health_capacity / 8f}, module {m.main_module_index}/{m.submodule_index}"); m.link_health_current = m.link_health_capacity; m.TM_copy |= 0x10; _fallT = 0; _fallX = 0; _from = 0; }
    }
}
