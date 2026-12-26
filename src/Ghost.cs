using Triforge.Api;

// Somebody in the room you just left: he does there what you did there (TP_GHOST=1). An enemy pushed over an edge stands one floor down (TP_PUSH=hexid:x:y:dx:dy, 8-pixel cells and pixels a frame).
public sealed partial class HyruleBelowMod
{
    sealed class Step2 { public int X, Y; public ActorPicture P; } readonly Dictionary<int, List<Step2>> _trail = new(); int _ghostOn, _ghostAt; ActorPicture _lastPic;
    readonly Dictionary<ModImage, uint[]> _dark2 = new();
    uint[] Dark(ModImage im)   // your own picture as a shadow: nearly black, a thin violet light around it
    {
        if (_dark2.TryGetValue(im, out var d)) return d; int w = im.Width, h = im.Height, W = w + 2; var p = im.GetPixels(); d = new uint[W * (h + 2)]; bool On(int x, int y) => (uint)x < w && (uint)y < h && p[y * w + x] >> 24 != 0;
        for (int y = -1; y <= h; y++) for (int x = -1; x <= w; x++) { int i = (y + 1) * W + x + 1; if (On(x, y)) { uint c = p[y * w + x]; int g = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8); d[i] = LandView.Rgb(22 + g * 34 / 256, 8 + g * 16 / 256, 40 + g * 66 / 256); } else if (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1)) d[i] = LandView.Rgb(150, 84, 232); }
        if (_dark2.Count > 400) _dark2.Clear(); return _dark2[im] = d;
    }
    readonly List<(int Floor, float X, float Y, uint[] Px, int W, int H, float Z, float V)> _down = new(); Sprite _pushed; int _pushStart = -1; SpriteFrame _pushFrame; float _px, _py;

    void EachGhost(TowerView v, int bx, int by, bool moving)
    {
        if (Arg("TP_GHOST") == "1" && !moving && Game.World.IsPlaying)
        {
            if (_n % 3 == 0) _lastPic = Game.Link.Picture() ?? _lastPic; if (!_trail.TryGetValue(_shown, out var t)) _trail[_shown] = t = new(); if (_lastPic != null && t.Count < 3600) t.Add(new() { X = Game.Link.X - bx, Y = Game.Link.Y - by, P = _lastPic });
            if (_ghostOn != _shown) { _ghostOn = _shown; _ghostAt = 0; } _ghostAt++;
            if (_trail.TryGetValue(_shown - 1, out var u) && u.Count > 30) { int skip = Math.Max(0, u.Count - ArgI("TP_GHOSTLEN", 900)), i = Math.Min(u.Count - 1, skip + _ghostAt); if (i < u.Count - 1) { var s = u[i]; var d = Dark(s.P.Image); v.Things.Add(new(d, s.P.Image.Width + 2, s.P.Image.Height + 2, s.X + s.P.OffsetX - 1, s.Y + s.P.OffsetY - 1, v.Step, 1, 0, 0)); } }
        }
        if (Arg("TP_PUSH") is { Length: > 0 } p && Game.World.IsPlaying && !moving)
        {
            var q = p.Split(':'); int kind = Convert.ToInt32(q[0], 16);
            if (_pushStart < 0) { if (_n < ArgI("TP_PUSHAT", 80)) return; _pushStart = 0; _pushed = Game.Enemies[(EnemyId)kind].Spawn(bx + int.Parse(q[1]) * 8, by + int.Parse(q[2]) * 8); Say($"frame {_n}: enemy {kind:X} at {q[1]},{q[2]}: {_pushed}"); return; }
            if (_pushed != null) { _pushStart++; if (_pushed.Exists && _pushed.State == SpriteState.Active) { (_px, _py) = (_pushed.X - bx, _pushed.Y - by); if (_pushStart % 4 == 1) { try { _pushFrame = Game.Sprites[(SpriteId)kind].Pictures.Frame(_pushed.Frame, (int)Game.Memory.Get_sprite_D(_pushed.Slot)) ?? _pushFrame; } catch (Exception e) { if (_pushStart < 6) Say("picture: " + e.Message); } } if (_pushStart > 40) _pushed.Push(int.Parse(q[3]), int.Parse(q[4])); } else { Say($"frame {_n}: enemy over the edge at {_px},{_py}, state {_pushed.State}, exists {_pushed.Exists}"); if (_pushFrame != null) { var im = _pushFrame.Image; _down.Add((_shown - 1, _px - _pushFrame.OriginX + int.Parse(q[3]) * 6, _py - _pushFrame.OriginY + int.Parse(q[4]) * 6, im.GetPixels(), im.Width, im.Height, 2, 1)); } if (_pushed.Exists) _pushed.Remove(); _pushed = null; } }
        }
        for (int k = 0; k < _down.Count; k++) { var d = _down[k]; float z = Math.Min(v.Step, d.Z + d.V), vel = d.V + .13f; _down[k] = d with { Z = z, V = vel }; if (d.Floor == _shown - 1) v.Things.Add(new(d.Px, d.W, d.H, d.X, d.Y, z, 1, (int)(112 * Math.Min(1, z / v.Step)), LandView.Rgb(16, 20, 40))); }
    }
}
