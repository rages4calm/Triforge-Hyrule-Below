using Triforge.Api;

namespace HyruleBelow;

/// How Vitreous looks: eyes as balls that can turn any way, the slime, its way over the edge, the lanes and their lightning.
internal sealed partial class VitreousFight
{
    // 0xAABBGGRR
    private const uint Rim = 0xff1c3010, Deep = 0xff3c6820, Mid = 0xff549038, Light = 0xff88c860, Shine = 0xffc8f8b0;

    /// A ball with an iris, drawn point by point. Three arrows say how it lies: right, down and where it looks.
    private sealed class Ball(int radius)
    {
        private static readonly uint[] s_white = [0xff908c98, 0xffb8bcc8, 0xffe0e8e8, 0xfff8f8f8];
        private static readonly uint[] s_iris = [0xff305018, 0xff407828, 0xff60a840, 0xff98e078];
        private float[] _r = [1, 0, 0], _d = [0, 1, 0], _f = [0, 0, 1];
        private ModImage _image;
        private float _lid = -1;
        private bool _pale, _changed = true;

        public int Radius => radius;

        /// It turns to this direction (x right, y down, z to us), at most so far at once.
        public void Look(float x, float y, float z, float most)
        {
            float far = MathF.Sqrt(x * x + y * y + z * z);
            (x, y, z) = (x / far, y / far, z / far);
            float dot = Math.Clamp(_f[0] * x + _f[1] * y + _f[2] * z, -1, 1), angle = MathF.Acos(dot);
            if (angle < .02f)
            {
                return;
            }
            float ax = _f[1] * z - _f[2] * y, ay = _f[2] * x - _f[0] * z, az = _f[0] * y - _f[1] * x;
            Turn(ax, ay, az, Math.Min(angle, most));
        }

        /// It rolls over the floor that way.
        public void Roll(float dx, float dy, float angle) => Turn(-dy, dx, 0, angle);

        private void Turn(float ax, float ay, float az, float angle)
        {
            float far = MathF.Sqrt(ax * ax + ay * ay + az * az);
            if (far < 1e-4f)
            {
                (ax, ay, az, far) = (0, 1, 0, 1);
            }
            (ax, ay, az) = (ax / far, ay / far, az / far);
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            float[] Of(float[] v)
            {
                float dot = (ax * v[0] + ay * v[1] + az * v[2]) * (1 - c);
                return [v[0] * c + (ay * v[2] - az * v[1]) * s + ax * dot, v[1] * c + (az * v[0] - ax * v[2]) * s + ay * dot, v[2] * c + (ax * v[1] - ay * v[0]) * s + az * dot];
            }
            (_r, _d, _f, _changed) = (Of(_r), Of(_d), Of(_f), true);
        }

        /// lid: 0 open, 1 shut. pale: just struck.
        public ModImage Image(float lid, bool pale)
        {
            if (!_changed && _lid == lid && _pale == pale)
            {
                return _image;
            }
            (_changed, _lid, _pale) = (false, lid, pale);
            int wide = radius * 2 + 1;
            var px = new uint[wide * wide];
            bool big = radius > 12;
            for (int k = 0; k < px.Length; k++)
            {
                float x = (k % wide - radius) / (radius + .3f), y = (k / wide - radius) / (radius + .3f), flat = x * x + y * y;
                if (flat > 1)
                {
                    continue;
                }
                float z = MathF.Sqrt(1 - flat), light = -.42f * x - .58f * y + .70f * z + ((k % wide + k / wide) % 2 == 0 ? .03f : -.03f);
                if (flat > (big ? .91f : .78f))
                {
                    px[k] = Rim;
                    continue;
                }
                // under the lids
                float open = 1 - lid;
                if (Math.Abs(y + .1f) > open * 1.05f)
                {
                    px[k] = Math.Abs(Math.Abs(y + .1f) - open * 1.05f) < .06f ? Rim : light > .72f ? Light : light > .3f ? Mid : Deep;
                    continue;
                }
                float ex = x * _r[0] + y * _r[1] + z * _r[2], ey = x * _d[0] + y * _d[1] + z * _d[2], ez = x * _f[0] + y * _f[1] + z * _f[2];
                float pupil = big ? .955f : .93f, iris = big ? .80f : .74f;
                if (ez > pupil)
                {
                    px[k] = 0xff181410;
                }
                else if (ez > iris)
                {
                    float ray = big ? .12f * MathF.Sin(MathF.Atan2(ey, ex) * 14) : 0;
                    px[k] = ez < iris + .03f ? s_iris[0] : s_iris[Math.Clamp((int)((light + ray) * 3.4f + .4f), 0, 3)];
                }
                else if (ez < -.93f)
                {
                    px[k] = 0xff3060a8;   // (where he was held)
                }
                else
                {
                    px[k] = s_white[Math.Clamp((int)(light * 4.2f + .5f), 0, 3)];
                    // veins, from behind to the front
                    if (big && ez < .62f)
                    {
                        float round = MathF.Atan2(ey, ex) / MathF.Tau * 9, back = MathF.Acos(Math.Clamp(ez, -1, 1));
                        int vein = (int)MathF.Floor(round + .5f);
                        float off = Math.Abs(round - vein - .16f * MathF.Sin(back * 6 + vein * 1.7f)), thin = .05f + .05f * Math.Max(0, back - 1.2f);
                        if (back > .95f + (vein & 1) * .22f && off < thin / Math.Max(.3f, MathF.Sin(back)))
                        {
                            px[k] = (vein & 1) == 0 ? 0xff50a0e8 : 0xff3878d0;
                        }
                    }
                }
                if (pale)
                {
                    px[k] = LandView.Mix(px[k], 0xffffffff, 130) | 0xff000000;
                }
            }
            // a small light on it: it is wet
            if (lid < .5f)
            {
                int at = radius - (int)(radius * .42f);
                for (int k = 0; k < (big ? 9 : 2); k++)
                {
                    px[(at + k / 4) * wide + at + k % 4] = 0xffffffff;
                }
            }
            return _image = new ModImage(wide, wide, px);
        }
    }

    // ---- the slime

    private const int PoolW = 150, PoolH = 104, Cell = 2, Columns = 160, Rows = 128;
    private readonly uint[] _pool = new uint[PoolW * PoolH], _flood = new uint[Columns * Rows];
    private readonly List<(float X, float Y, float Deep, float Fast)> _drops = new();
    private ModImage _lip;
    private int _spilled, _lipAt = -1;

    // its colour at a place; t: how it moves
    private static uint Slime(float x, float y, float inside, float t, bool thin = false)
    {
        if (inside < .07f)
        {
            return Rim;
        }
        float a = MathF.Sin(x * .11f + 1.7f * MathF.Sin(y * .13f + t)) + MathF.Sin(y * .19f - t * .7f + 2 * MathF.Sin(x * .06f + t * .4f));
        if (thin)
        {
            return inside < .14f ? Deep : a > 1.35f ? Light : Mid;
        }
        return inside < .16f ? Deep : a > 1.45f ? Shine : a > .95f ? Light : a < -1.1f ? Deep : Mid;
    }

    private void Pool(Floor floor)
    {
        float t = Tower.Now.Frame * .035f;
        if (InSlime || _does == Does.Dies && _spilled == 0 && _left > Free)
        {
            if (Tower.Now.Frame % 2 == 0 || _pool[PoolH / 2 * PoolW + PoolW / 2] == 0)
            {
                for (int k = 0; k < _pool.Length; k++)
                {
                    float x = k % PoolW - PoolW / 2f, y = k / PoolW - PoolH / 2f, dx = x / PoolWide, dy = y / PoolHigh;
                    float way = MathF.Atan2(dy, dx), inside = 1 - dx * dx - dy * dy + .07f * MathF.Sin(way * 5 + t * 1.3f) + .05f * MathF.Sin(way * 9 - t);
                    _pool[k] = inside > 0 ? Slime(x, y, inside, t) & 0xffffff | 0xf0000000 : 0;
                }
                // bubbles come up and burst
                for (int n = 0; n < 7; n++)
                {
                    float age = (t * .55f + n * .37f) % 1, bx = PoolW / 2f + (n * 37 % 90 - 45), by = PoolH / 2f + (n * 23 % 52 - 24), r = 1.5f + 3.2f * age;
                    for (int k = 0; k < 144; k++)
                    {
                        int px = (int)bx + k % 12 - 6, py = (int)by + k / 12 - 6;
                        float far = MathF.Sqrt((px - bx) * (px - bx) + (py - by) * (py - by));
                        if (far < r && _pool[py * PoolW + px] >> 24 != 0)
                        {
                            _pool[py * PoolW + px] = (far > r - 1.2f ? age > .9f ? Shine : Deep : px < bx && py < by ? Shine : Light) & 0xffffff | 0xf0000000;
                        }
                    }
                }
            }
            Tower.Now.View.Things.Add(new(_pool, PoolW, PoolH, PoolX - PoolW / 2, PoolY - PoolH / 2, 0, 1, 0, 0) { Soft = true });
            return;
        }
        if (_spilled is 0 or > 170)
        {
            return;
        }
        // it runs over the whole floor, thinner and thinner, and off its edges
        float wide = PoolWide + 2.3f * _spilled, high = PoolHigh + 2.1f * _spilled, left = Math.Clamp((170 - _spilled) / 90f, 0, 1);
        for (int k = 0; k < _flood.Length; k++)
        {
            float x = 97 + k % Columns * Cell, y = 209 + k / Columns * Cell;
            _flood[k] = 0;
            if (floor.Storey.M[((int)y >> 3) * 64 + ((int)x >> 3)] != Storey.Floor)
            {
                continue;
            }
            float dx = (x - PoolX) / wide, dy = (y - PoolY) / high, way = MathF.Atan2(dy, dx), inside = 1 - dx * dx - dy * dy + .10f * MathF.Sin(way * 7) + .06f * MathF.Sin(way * 13 + 1);
            // (it breaks up into puddles)
            float holes = .65f * Lumps(x / 21, y / 17) + .35f * Lumps(x / 9 + 40, y / 8);
            inside = Math.Min(inside, 1.6f * (holes - 1 + 1.15f * left));
            if (inside > 0)
            {
                _flood[k] = Slime(x * .55f, y * .55f, inside, t, true) & 0xffffff | (uint)(50 + 150 * left) << 24;
            }
        }
        Tower.Now.View.Things.Add(new(_flood, Columns, Rows, 96, 208, 0, Cell, 0, 0) { Soft = true });
    }

    // soft lumps, 0 to 1
    private static float Lumps(float x, float y)
    {
        int cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y);
        float fx = x - cx, fy = y - cy;
        (fx, fy) = (fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy));
        static float At(int i, int j)
        {
            uint h = (uint)(i * 374761393 + j * 668265263);
            h = (h ^ h >> 13) * 1274126177;
            return ((h ^ h >> 16) & 1023) / 1023f;
        }
        float top = At(cx, cy) + (At(cx + 1, cy) - At(cx, cy)) * fx, low = At(cx, cy + 1) + (At(cx + 1, cy + 1) - At(cx, cy + 1)) * fx;
        return top + (low - top) * fy;
    }

    // what runs off falls: green drops, all round
    private void Drops()
    {
        if (Tower.Now.Playing)
        {
            for (int k = 0; k < 3 && _spilled is > 36 and < 140; k++)
            {
                int side = _dice.Next(3);
                _drops.Add((side == 0 ? 94 : side == 1 ? 417 : _dice.Next(100, 412), side == 2 ? 466 : _dice.Next(230, 460), .6f, .5f + _dice.NextSingle()));
            }
            for (int k = _drops.Count - 1; k >= 0; k--)
            {
                var drop = _drops[k];
                drop.Deep += drop.Fast;
                drop.Fast += .09f;
                _drops[k] = drop;
                if (drop.Deep > 260)
                {
                    _drops.RemoveAt(k);
                }
            }
        }
        foreach (var drop in _drops)
        {
            Tower.Now.View.Things.Add(new(s_drop, 5, 8, drop.X - 2, drop.Y, drop.Deep, 1, Math.Min(140, (int)drop.Deep), 0xffb0a090));
        }
    }

    private static readonly uint[] s_drop = [.. "..#....#....o...#o#..#o#.#ow#.#oo#..##..".Select(c => c switch { '#' => Rim, 'o' => Mid, 'w' => Shine, _ => 0u })];

    private void Splash(float x, float y, float z, int count)
    {
        for (int k = 0; k < count; k++)
        {
            float turn = _dice.NextSingle() * MathF.Tau, fast = .5f + 1.2f * _dice.NextSingle();
            _motes.Add(x, y, z, fast * MathF.Cos(turn), fast * .7f * MathF.Sin(turn), .8f + 1.2f * _dice.NextSingle(), 46, 3 + k % 3, k % 3 == 0 ? Shine : Light, Mid, true);
        }
    }

    // ---- all of it

    public override void Draw(Floor floor)
    {
        if (_spilled > 0 || _does == Does.Drains)
        {
            _spilled += Tower.Now.Playing ? 1 : 0;
        }
        if (_body != null)
        {
            Pool(floor);
        }
        Drops();
        Lanes(floor);
        if (InSlime && _body != null)
        {
            Peeps(floor);
        }
        foreach (var eye in _eyes)
        {
            DrawSmall(floor, eye);
        }
        if (_body is { Exists: true })
        {
            DrawHim(floor);
        }
        _motes.Draw(floor);
    }

    // more of them lie in the slime round him and look
    private static readonly (int X, int Y)[] s_peeps = [(-45, -13), (-37, 13), (45, -11), (39, 14), (-22, -29), (24, -29), (-14, 30), (13, 31)];
    private readonly Ball[] _peeping = [.. s_peeps.Select(_ => new Ball(6))];

    private void Peeps(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        for (int k = 0; k < s_peeps.Length; k++)
        {
            float x = PoolX + s_peeps[k].X, y = PoolY + s_peeps[k].Y, far = Math.Max(1, FightTools.Far(lx, ly, x, y));
            int now = Tower.Now.Frame + k * 53, seen = 9 + (int)MathF.Round(1.4f * MathF.Sin(now * .045f)), foot = (int)y + 4;
            _peeping[k].Look(.75f * (lx - x) / far, .75f * (ly - y) / far, .6f, .07f);
            var image = _peeping[k].Image(now % 230 < 8 ? .9f : 0, false).Crop(0, 0, 13, seen);
            Game.Graphics.DrawWorldStanding(image, 0, floor.ToWorldX((int)x - 6), floor.ToWorldY(foot - seen), floor.ToWorldY(foot - 4));
            Game.Graphics.DrawWorldStanding(s_ring, 0, floor.ToWorldX((int)x - 8), floor.ToWorldY(foot - 3), floor.ToWorldY(foot - 3));
        }
    }

    // the slime's own edge before a small eye
    private static readonly ModImage s_ring = new(17, 5, [.. "#...............##w...........w#.#owo.....owo#...#oowwwwwoo#.....#########...".PadRight(85, '.').Select(c => c switch { '#' => Deep, 'o' => Mid, 'w' => Light, _ => 0u })]);

    private void DrawSmall(Floor floor, Eye eye)
    {
        var image = eye.Ball.Image(eye.Does == Small.Rests && eye.Age is > 4 and < 8 ? .7f : 0, false);
        if (eye.Does == Small.Falls)
        {
            Tower.Now.View.Things.Add(new(image.GetPixels(), image.Width, image.Height, eye.X - 8, eye.Y - 14, eye.Deep, 1, Math.Min(180, (int)eye.Deep), 0xffb0a090));
            return;
        }
        int foot = (int)eye.Y + 3, up = (int)MathF.Round(eye.Z);
        if (eye.Does == Small.Climbs)
        {
            // it comes up out of the slime: what is still in it is not seen
            int seen = Math.Clamp(eye.Age * 17 / eye.Lasts, 1, 17);
            image = image.Crop(0, 0, image.Width, seen);
            Game.Graphics.DrawWorldStanding(image, 0, floor.ToWorldX((int)eye.X - 8), floor.ToWorldY(foot - seen), floor.ToWorldY(foot));
            Game.Graphics.DrawWorldStanding(s_ring, 0, floor.ToWorldX((int)eye.X - 8), floor.ToWorldY(foot - 3), floor.ToWorldY(foot + 1));
            return;
        }
        BossArt.Shadow(floor, eye.X, eye.Y + 2, 15 - up / 5, 6, 100);
        Game.Graphics.DrawWorldStanding(image, 0, floor.ToWorldX((int)MathF.Round(eye.X) - 8), floor.ToWorldY(foot - 17 - up), floor.ToWorldY(foot));
    }

    private void DrawHim(Floor floor)
    {
        // before the lightning he shuts himself, and he blinks when he is struck
        bool charges = _bolt is > 0 and < Marked;
        float lid = _hurt > 12 ? .8f : charges ? Math.Min(.55f, _bolt * .02f) : _does == Does.Bends ? .25f : Tower.Now.Frame % 190 < 7 ? .75f : 0;
        lid = MathF.Round(lid * 10) / 10;
        var image = _ball.Image(lid, _hurt > 0 && _hurt % 6 < 3 || _does == Does.Dies && _age % 8 < 3);
        float shake = _does == Does.Dies || charges ? Tower.Now.Frame / 2 % 2 * 2 - 1 : 0;
        int x = (int)MathF.Round(_x + shake), y = (int)MathF.Round(_y), r = _ball.Radius;
        bool slime = InSlime || _does == Does.Drains && _age < 70 || _does == Does.Dies && _left > Free;
        if (slime)
        {
            int down = _does == Does.Drains ? 12 - _age * 12 / 70 : 12 + (int)MathF.Round(1.5f * MathF.Sin(Tower.Now.Frame * .05f));
            // (what is in the slime is not seen)
            Game.Graphics.DrawWorldStanding(image.Crop(0, 0, image.Width, image.Height - Math.Max(0, down)), 0, floor.ToWorldX(x - r), floor.ToWorldY(y + 8 - 2 * r + down), floor.ToWorldY(y + 6));
            if (down > 1 && (_does != Does.Drains || _age < 24))
            {
                Lip(floor, x, y + 8, down);
            }
            return;
        }
        // where he will come down
        if (_does == Does.Jumps)
        {
            float t = _age / (float)_lasts;
            BossArt.Shadow(floor, _toX, _toY + 2, 2 * (int)(9 + 11 * t), 2 * (int)(4 + 5 * t), 150);
            for (int k = 0; k < 16; k++)
            {
                float turn = k * MathF.Tau / 16 + _age * .05f;
                float px = _toX + 25 * MathF.Cos(turn), py = _toY + 2 + 13 * MathF.Sin(turn);
                if (FightTools.IsFloor(floor, px, py))
                {
                    Game.Graphics.DrawWorldStanding(FightTools.Dot(2, _age / 4 % 2 == 0 ? Shine : Light), 0, floor.ToWorldX((int)px), floor.ToWorldY((int)py), floor.ToWorldY(0));
                }
            }
        }
        else
        {
            BossArt.Shadow(floor, x, y + 3, 46, 16, 120);
        }
        // he gets flat as he lands and bends, and long as he flies
        float flat = _does == Does.Bends ? .16f * MathF.Sin(MathF.PI * _age / _lasts) : _does == Does.Rests && _hop > 0 && _age < 16 ? .2f * (1 - _age / 16f) * MathF.Cos(_age * .55f) : 0;
        if (Math.Abs(flat) > .02f)
        {
            image = Pressed(image, flat);
        }
        int left = x - image.Width / 2, top = y + 8 - image.Height - (int)_z;
        Game.Graphics.DrawWorldStanding(Seen(floor, image, left, top, y + 6), 0, floor.ToWorldX(left), floor.ToWorldY(top), floor.ToWorldY(y + 6));
    }

    // Link is behind him: he can be seen through a fine net, or nobody would know where he strikes from
    private static ModImage Seen(Floor floor, ModImage image, int left, int top, int foot)
    {
        var (lx, ly) = floor.LinkAt;
        int cx = lx + 8 - left, cy = ly + 12 - top;
        if (ly + 24 > foot || cx < -8 || cy < -8 || cx > image.Width + 8 || cy > image.Height + 8)
        {
            return image;
        }
        var px = (uint[])image.GetPixels().Clone();
        for (int k = 0; k < px.Length; k++)
        {
            int dx = k % image.Width - cx, dy = k / image.Width - cy;
            px[k] = dx * dx + dy * dy < 13 * 13 && (dx + dy & 1) == 0 ? 0 : px[k];
        }
        return new ModImage(image.Width, image.Height, px);
    }

    private static ModImage Pressed(ModImage from, float flat)
    {
        int w = (int)(from.Width * (1 + flat * .8f)) | 1, h = (int)(from.Height * (1 - flat));
        var old = from.GetPixels();
        var px = new uint[w * h];
        for (int k = 0; k < px.Length; k++)
        {
            px[k] = old[k / w * from.Height / h * from.Width + k % w * from.Width / w];
        }
        return new ModImage(w, h, px);
    }

    // the slime before him: he sits in it, not on it
    private void Lip(Floor floor, int x, int y, int high)
    {
        int at = Tower.Now.Frame / 6;
        const int w = 72, h = 20;
        if (_lipAt != at)
        {
            _lipAt = at;
            var px = new uint[w * h];
            for (int i = 0; i < w; i++)
            {
                float side = (i - w / 2f) / (w / 2f);
                // (its upper line is a bow: it lies round a ball)
                float top = h - 5 - 9 * MathF.Sqrt(Math.Max(0, 1 - side * side)) + 7 * Math.Max(0, 1 - 2.2f * side * side) + 1.2f * MathF.Sin(i * .5f + at * .5f);
                for (int j = Math.Max(0, (int)top); j < h; j++)
                {
                    float under = h - j - 4 * side * side;
                    if (under > 0)
                    {
                        px[j * w + i] = j - (int)top == 0 ? Shine : j - (int)top < 3 ? Light : (i + at) % 11 == 3 && j - (int)top < 6 ? Light : Mid;
                    }
                }
            }
            _lip = new ModImage(w, h, px);
        }
        int wx = floor.ToWorldX(x - w / 2), wy = floor.ToWorldY(y - Math.Min(h, high + 5));
        Game.Graphics.DrawWorldStanding(_lip, 0, wx, wy, floor.ToWorldY(y + 1));
    }

    // ---- the lightning

    private const int LaneTop = 208, LaneHigh = 256;
    private static ModImage[] s_lanes;
    private ModImage _flash;

    private void Lanes(Floor floor)
    {
        if (_lanes.Count == 0)
        {
            return;
        }
        s_lanes ??= [.. Enumerable.Range(0, 4).Select(LaneAt)];
        if (_bolt >= Marked && (_bolt % 3 == 0 || _flash == null))
        {
            _flash = Bolt();
        }
        foreach (int lane in _lanes)
        {
            if (_bolt < Marked)
            {
                Game.Graphics.DrawWorldStanding(s_lanes[_bolt / (_bolt < 40 ? 5 : 2) % 4], 0, floor.ToWorldX(lane - Lane), floor.ToWorldY(LaneTop), floor.ToWorldY(0));
            }
            else
            {
                Game.Graphics.DrawWorldInFront(_flash, 0, floor.ToWorldX(lane - _flash.Width / 2), floor.ToWorldY(LaneTop - 40), 3);
            }
        }
    }

    // two broken lines and arrow heads that run down
    private static ModImage LaneAt(int step)
    {
        const int w = Lane * 2;
        var px = new uint[w * LaneHigh];
        for (int k = 0; k < px.Length; k++)
        {
            int side = Math.Min(k % w, w - 1 - k % w), row = k / w, arrow = (row - side / 2 - step * 4 + 64) % 16;
            px[k] = side < 2 ? (row - step * 4 + 64) % 16 < 9 ? 0xff70f0e8 : 0 : arrow < 3 && (k % w + row) % 2 == 0 ? 0xff38c0b8 : 0;
        }
        return new ModImage(w, LaneHigh, px);
    }

    private ModImage Bolt()
    {
        const int w = Lane * 2 + 8, h = LaneHigh + 40;
        var px = new uint[w * h];
        for (int line = 0; line < 3; line++)
        {
            float x = w / 2f, aim = x;
            for (int y = 0; y < h; y++)
            {
                if (y % 10 == 0)
                {
                    aim = w / 2f + Math.Min(Lane, 4 + y * .5f) * (2 * _dice.NextSingle() - 1);
                }
                x += Math.Clamp(aim - x, -3, 3);
                int thick = line == 0 ? 2 : 1;
                for (int i = -thick - 2; i <= thick + 2; i++)
                {
                    int at = (int)x + i, far = Math.Abs(i) - thick;
                    if (at is >= 0 and < w && px[y * w + at] != 0xffffffff)
                    {
                        px[y * w + at] = far <= 0 && (thick == 2 || i == 0) ? 0xffffffff : far <= 1 || px[y * w + at] != 0 ? 0xff90f8f0 : (y + i & 1) == 0 ? 0xff40c090 : 0;
                    }
                }
            }
        }
        return new ModImage(w, h, px);
    }
}
