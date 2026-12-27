using System.Diagnostics;
using Triforge.Api;

// The long way down beside the tower: from the roof past every floor to the castle's lawn, as one movement of the eye.
public sealed partial class HyruleBelowMod
{
    // The whole tower from height h: the next floors one by one, and below them the others closer and closer together down to
    // the lawn, so nothing of it ever jumps into view. all: every floor; else only those whose outline is another one.
    static void Stack(TowerView v, float h, int up, bool all, Func<int, TowerView.Level> level)
    {
        const int near = 6; float s = v.Step, deep = v.Depth, rest = deep - near * s, bend = rest > 1 ? (h - near) * s / rest : 1; v.Levels.Clear(); v.Stack.Clear();
        float Z(int f) { float k = h - f; return k <= near || rest <= 1 ? k * s : near * s + rest * (1 - MathF.Pow(1 - (k - near) / (h - near), bend)); }
        var fs = new List<int>(); for (int f = up; f > 0; f--) if (all || up - f < near || f % 5 < 2) fs.Add(f);
        for (int i = 0; i < fs.Count; i++)
        {
            bool last = i + 1 == fs.Count; float z = Z(fs[i]); v.Levels.Add(level(fs[i])); v.Stack.Add((z - Z(up), ((last ? deep : Z(fs[i + 1])) - z) / (fs[i] - (last ? 0 : fs[i + 1]))));
        }
        v.Prepare();
    }

    TowerView.Level DiveLevel(int f)
    {
        if (_dive.TryGetValue(f, out var l)) return l; var st = Storeys.Make(_seed, f, _looks); var d = StoreyDraw.Define(st);
        var px = StoreyDraw.Picture(st, d, out _, _back.View.LightMips[0]); StoreyDraw.Torches(st, d, px); return _dive[f] = TowerView.Make(px, st.M, Enumerable.Range(0, 4096).Where(i => StoreyDraw.Own(st, i)));
    }

    // Link in the air: he turns over and over and kicks; at the end he stands and looks at us (his own pose again: Game.Link.Pose = null)
    void Tumble(int n, bool down)
    {
        var l = Game.Link; l.Pose = BodyPose.Walking; l.PoseStep = down ? 0 : n / 5 % 8; l.Facing = down ? Facing.Down : (n / 8 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right }; _linkPic = Body(!down) ?? _linkPic;
    }

    // Link as the game drew him this frame; in the air without the shadow under his feet (its two halves are out only while the picture is put together)
    static ActorPicture Body(bool air)
    {
        var m = Game.Memory; var was = new List<(int At, byte Y)>(); if (air) for (int e = 0; e < 128; e++) { int o = 0x800 + e * 4; if (m.Byte(o + 2) is 0x6c or 0x28 && (m.Byte(o + 3) & 1) == 0 && (m.Byte(0xa20 + e) & 2) == 0 && m.Byte(o + 1) < 0xf0) { was.Add((o + 1, m.Byte(o + 1))); m.SetByte(o + 1, 0xf0); } }
        var p = Game.Link.Picture(); foreach (var (at, y) in was) m.SetByte(at, y); return p;
    }

    int _diveT; float _diveCamX, _diveCamY, _diveCover; readonly Dictionary<int, TowerView.Level> _dive = new(); float _diveMs, _diveWorst, _fromX, _fromY; (float At, float High)[] _divePlan;
    // the height at a time: straight pieces between the given points, rounded where they meet
    static float Along((float At, float High)[] p, float t)
    {
        if (t <= p[0].At) return p[0].High; int n = p.Length; if (t >= p[n - 1].At) return p[n - 1].High; int i = 0; while (p[i + 1].At <= t) i++;
        float D(int k) => k < 0 || k >= n - 1 ? 0 : (p[k + 1].High - p[k].High) / (p[k + 1].At - p[k].At);
        float T(int k) { float a = D(k - 1), b = D(k); return a * b <= 0 ? 0 : 2 * a * b / (a + b); }   // (never past a point: he does not bounce up again)
        float w = p[i + 1].At - p[i].At, u = (t - p[i].At) / w, u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * p[i].High + (u3 - 2 * u2 + u) * w * T(i) + (-2 * u3 + 3 * u2) * p[i + 1].High + (u3 - u2) * w * T(i + 1);
    }

    void Dive()
    {
        var m = Game.Memory; var v = _view; int frames = ArgI("TP_DIVEFOR", 540), top = ArgI("TP_DIVEFROM", 100), n = _diveT++; float t = n / (float)frames; if (t > 1.35f) { Say($"DIVE done: view mean {_diveMs / _diveT:F2} ms, worst {_diveWorst:F1} ms"); Finished = true; return; }
        // slowly off the edge, faster and faster, and out softly over the garden; or as TP_FALLPLAN=FRAME:FLOOR,... says
        _divePlan ??= Arg("TP_FALLPLAN").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(q => q.Split(':').Select(z => float.Parse(z, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(q => (q[0], q[1])).ToArray();
        if (n == 0) { bool here = _shown == top; _diveCamX = here ? v.CamX : 256; _diveCamY = here ? v.CamY : 430; _diveCover = here ? v.Air.Cover : .34f; } float s = Math.Clamp(t, 0, 1), a = .22f, b = .16f, k = 1 / (1 - a / 2 - b / 2), fell = s < a ? k * s * s / (2 * a) : s < 1 - b ? k * (s - a / 2) : 1 - k * (1 - s) * (1 - s) / (2 * b), h = _divePlan.Length > 0 ? Along(_divePlan, n) : top * (1 - fell);   // (0: on the ground, the picture's size the game's own)
        var w = Stopwatch.StartNew(); int up = Math.Max(1, (int)MathF.Ceiling(h));
        // the hour: night at the top, sunrise on the way, morning below
        float dawn = ArgI("TP_DAWN", 0); v.Night = 1 - Smooth((92 - dawn - h) / 26); v.Dusk = Math.Max(0, 1 - Math.Abs(h - 62 + dawn) / 17); if (h > 97) v.Dusk = (h - 97) / 3 * .4f; v.Dark = 0; v.Time = _n / 60f; v.Drift += 14 / 60f; v.Air.Cover = _diveCover + (.34f - _diveCover) * Smooth(n / 90f); if (v.Lamps.Length == 0) v.Lamps = HouseLamps();
        // the eye: over the edge, and down along the wall; land and tower share one vanishing point (Tilt under the picture's middle), so nothing slides over anything else
        float edge = Smooth(Math.Min(1, n / (float)ArgI("TP_EDGE", 54))), calm = 1 - Smooth((t - .55f) / .4f), tilt = ArgI("TP_TILT", 70); Eye(v, Math.Max(0, h)); v.Vp += (tilt - v.Vp) * edge; _back.View.TowerY += (1730 - _back.View.TowerY) * edge;
        v.CamX = _diveCamX + (256 - _diveCamX) * edge + ArgI("TP_SWAY", 34) * MathF.Sin(t * 5) * calm; v.CamY = _diveCamY + (580 - _diveCamY) * edge; v.Moving = true; v.Lift = (up - h) * v.Step; v.Fade = Smooth((1 - (up - h) - .08f) / .84f);
        if (h < 3) { float g = 1 - h / 3; if (h < 1) v.Depth = v.F * .22f * h; v.Soft = 1 - g; v.Haze = .30f * (1 - g); v.HazeMore = .3f * (1 - g); v.Grey = .14f * (1 - g); }
        Stack(v, h, up, Arg("TP_ALLFLOORS", "1") == "1", f => _made2.TryGetValue(f, out var own) ? own.L : DiveLevel(f)); foreach (int o in _dive.Keys.Where(o => o > up + 1).ToArray()) _dive.Remove(o);
        m.TM_copy &= 0xEB; Game.Graphics.HideGameLayers(true, true); foreach (int at in new[] { 0xf2, 0xf4, 0x132, 0x134 }) m.SetWord(0xC700 + at, 0x7f); m.flag_update_hud_in_nmi = 1; v.Render(_vpx, LandBack.W, LandBack.H, LandBack.Left, LandBack.Top);
        Tumble(n, t > .97f);
        if (_linkPic != null && Arg("TP_NOLINK") != "1") { _linkX = _endX = v.CamX - 8 + 7 * MathF.Sin(t * 9) * calm; _linkY = _endY = v.CamY - 12 + 5 * MathF.Sin(t * 13) * calm; Falling(.9f, v.CamX - 128, v.CamY - 112); }
        for (int q = 0; q < LandBack.H / 32; q++) { var c = new uint[LandBack.W * 32]; Array.Copy(_vpx, q * 32 * LandBack.W, c, 0, c.Length); Game.Graphics.DrawBackdrop(new ModImage(LandBack.W, 32, c), 0, LandBack.Left + Shift(Game.Graphics.View.Current.Sides), LandBack.Top + q * 32); }
        float ms = (float)w.Elapsed.TotalMilliseconds; _diveMs += ms; if (_diveT > 3) _diveWorst = Math.Max(_diveWorst, ms); if (_diveT % 60 == 1) Say($"dive frame {_diveT}: floor {h:F1}, {v.Levels.Count} floors in view, {ms:F1} ms");
    }
}
