using Triforge.Api;

namespace HyruleBelow;

/// The Cleaning Staff's looks: the body is one drawing, but hose, cord, cone and flying squares are put together here.
internal sealed partial class VacuumFight
{
    private const int CordParts = 24;

    private sealed class Cloud { public float X, Y, Z, Dx, Dy; public int Age; }

    // what was in the bag
    private sealed class Junk { public string Tag; public float X, Y, Z, Dx, Dy, Dz; public int Age; public bool Flat, Falls; public float Deep; }

    private readonly List<Cloud> _puffs = new();
    private readonly List<Junk> _junk = new();
    private readonly (float X, float Y, float OldX, float OldY)[] _cord = new (float, float, float, float)[CordParts];
    private readonly Dictionary<(int, int), ModImage[]> _cuttings = new();
    private (float X, float Y) _plug;
    private bool _isOut;                                     // the plug
    private int _spark;
    private uint[] _wind = [], _wire = [];

    private static OwnArt Him => OwnArt.Of("vacuum_body", 3);
    private static OwnArt Bits => OwnArt.Of("vacuum_bits", 0);
    private static OwnArt Nozzle => OwnArt.Of("vacuum_nozzle", 0);
    private static OwnArt Rabbit => OwnArt.Of("vacuum_bunny", 2);

    // ---- the nozzle

    private static float Turned(float from, float to, float most) => from + Math.Clamp(MathF.IEEERemainder(to - from, MathF.Tau), -most, most);

    private void AimAt((int X, int Y) feet, float most) => _way = Turned(_way, MathF.Atan2(feet.Y - Y, feet.X - X), most);

    private void Reach(float x, float y, float z, float how) => (_nx, _ny, _nz) = (_nx + (x - _nx) * how, _ny + (y - _ny) * how, _nz + (z - _nz) * how);

    // so far from him in the way it looks
    private void Point(float far, float high, float how) => Reach(X + MathF.Cos(_way) * far * 1.15f, Y - 4 + MathF.Sin(_way) * far * .95f, high, how);

    // it hangs beside him and sniffs at Link
    private void Idle((int X, int Y) feet)
    {
        AimAt(feet, .05f);
        Point(44 + 3 * MathF.Sin(Age * .11f), 12 + 3 * MathF.Sin(Age * .07f), .1f);
    }

    private void Hang(float high)
    {
        _way = Turned(_way, _nx < X ? 2.2f : .95f, .08f);
        Reach(X + Side * 40, Y + 6, high, .12f);
    }

    // it flies behind him
    private void Trail(float dx, float dy)
    {
        _way = Turned(_way, MathF.Atan2(dy, dx) + .5f * MathF.Sin(Age * .5f), .3f);
        Reach(X + dx * 46, Y + dy * 34 + 6 * MathF.Sin(Age * .5f), 18, .2f);
    }

    // ---- the cord: a rope of short pieces

    private IEnumerable<(float X, float Y)> CordPoints() => _cord.Select(p => (p.X, p.Y));

    private void LayCord()
    {
        (_isOut, _spark) = (false, 0);
        for (int k = 0; k < CordParts; k++)
        {
            float part = k / (CordParts - 1f), x = SocketX + (X - SocketX) * part, y = SocketY + (Y - SocketY) * part + 26 * MathF.Sin(part * 6);
            _cord[k] = (x, y, x, y);
        }
    }

    private void Unplug()
    {
        _isOut = true;
        _plug = (SocketX, SocketY);
        // it whips towards him
        for (int k = 0; k < 10; k++)
        {
            var p = _cord[k];
            _cord[k] = (p.X, p.Y, p.X - (X - SocketX) * .06f, p.Y - (Y - SocketY) * .06f - 3 + k % 3 * 3);
        }
    }

    private void PlugBack() => _isOut = false;

    private void MoveCord(Floor floor)
    {
        const float piece = Cord / (CordParts - 1);
        _spark = Math.Max(0, _spark - 1);
        for (int k = 0; k < CordParts; k++)
        {
            var (x, y, ox, oy) = _cord[k];
            _cord[k] = (x + (x - ox) * .82f, y + (y - oy) * .82f, x, y);
        }
        bool held = !_isOut || _does == Does.Plugs;
        for (int turn = 0; turn < 12; turn++)
        {
            if (held)
            {
                (_cord[0].X, _cord[0].Y) = _isOut ? _plug : (SocketX - 6, SocketY);
            }
            (_cord[^1].X, _cord[^1].Y) = (X, Y - 5);
            for (int k = 1; k < CordParts; k++)
            {
                float dx = _cord[k].X - _cord[k - 1].X, dy = _cord[k].Y - _cord[k - 1].Y, far = MathF.Sqrt(dx * dx + dy * dy);
                if (far <= piece)
                {
                    continue;       // (a rope only pulls)
                }
                float give = (far - piece) / far * .5f;
                (_cord[k].X, _cord[k].Y) = (_cord[k].X - dx * give, _cord[k].Y - dy * give);
                (_cord[k - 1].X, _cord[k - 1].Y) = (_cord[k - 1].X + dx * give, _cord[k - 1].Y + dy * give);
            }
        }
        for (int k = 0; k < CordParts; k++)
        {
            (_cord[k].X, _cord[k].Y) = (Math.Clamp(_cord[k].X, 99, 412), Math.Clamp(_cord[k].Y, 214, 459));
        }
        if (_isOut && _does != Does.Plugs)
        {
            _plug = (_cord[0].X, _cord[0].Y);
        }
    }

    private void PaintCord()
    {
        const uint dark = 0xff180a0c, cable = 0xff287cb8, light = 0xff5ad0f6;
        float left = _cord.Min(p => p.X) - 4, top = _cord.Min(p => p.Y) - 4;
        int wide = (int)(_cord.Max(p => p.X) - left) + 6, high = (int)(_cord.Max(p => p.Y) - top) + 6;
        if (_wire.Length < wide * high)
        {
            _wire = new uint[wide * high * 2];
        }
        Array.Clear(_wire);
        bool taut = _does == Does.Taut;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 1; k < CordParts; k++)
            {
                var (a, b) = (_cord[k - 1], _cord[k]);
                float shake = taut ? MathF.Sin(k * 1.4f + Age * 1.3f) * 1.4f : 0;
                for (int step = 0; step < 10; step++)
                {
                    int x = (int)(a.X + (b.X - a.X) * step / 10 - left), y = (int)(a.Y + (b.Y - a.Y) * step / 10 - top + shake);
                    if (pass == 0)
                    {
                        for (int n = 0; n < 16; n++)
                        {
                            Set(x - 1 + n % 4, y - 1 + n / 4, dark);
                        }
                    }
                    else
                    {
                        // (taut it flashes: here is something to cut)
                        bool bright = taut && Age / 5 % 2 == 0;
                        Set(x, y, bright ? 0xffffffff : light);
                        Set(x + 1, y, bright ? 0xffffffff : cable);
                        Set(x, y + 1, bright ? light : cable);
                        Set(x + 1, y + 1, bright ? light : cable);
                    }
                }
            }
        }
        Tower.Now.View.Things.Add(new(_wire, wide, high, left, top, 0, 1, 0, 0));

        void Set(int x, int y, uint c)
        {
            if ((uint)x < wide && (uint)y < high)
            {
                _wire[y * wide + x] = c;
            }
        }
    }

    // ---- the cone on the floor

    // way: -1 the stripes run to the nozzle, 1 away from it, 0 it only warns
    private void PaintCone(int way, float reach, int seen)
    {
        float ux = MathF.Cos(_way), uy = MathF.Sin(_way), end = 13 + reach * Spread;
        float ax = _nx + ux * reach, ay = _ny + uy * reach, px = -uy * end, py = ux * end;
        int left = (int)Math.Min(_nx - 14, Math.Min(ax - px, ax + px)) - 1, right = (int)Math.Max(_nx + 14, Math.Max(ax - px, ax + px)) + 2;
        int top = (int)Math.Min(_ny - 14, Math.Min(ay - py, ay + py)) - 1, foot = (int)Math.Max(_ny + 14, Math.Max(ay - py, ay + py)) + 2;
        int wide = right - left, high = foot - top;
        if (_wind.Length < wide * high)
        {
            _wind = new uint[wide * high * 2];
        }
        Array.Clear(_wind);
        uint fill = way == 0 ? 0x4060a8ffu : way < 0 ? 0xf0f0d8u : 0xa0e0ffu;
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                float dx = x + left - _nx, dy = y + top - _ny, along = dx * ux + dy * uy, across = Math.Abs(dx * uy - dy * ux), edge = 13 + along * Spread - across;
                if (along < 4 || along > reach || edge < 0)
                {
                    continue;
                }
                float fade = Math.Min(1, (reach - along) / 34);
                int a = (int)(30 * fade);
                if (edge < 2)
                {
                    a = (int)(((int)along / 6 % 2 == 0 ? 190 : 60) * fade);
                }
                else if (way != 0)
                {
                    float bow = along + across * across / (along + 30) * .5f - way * Age * 2.6f;
                    float at = bow - MathF.Floor(bow / 30) * 30;
                    a = at < 3 ? (int)(150 * fade) : at < 7 ? (int)(80 * fade) : a;
                }
                _wind[y * wide + x] = (uint)(a * seen >> 8) << 24 | fill & 0xffffff;
            }
        }
        Tower.Now.View.Things.Add(new(_wind, wide, high, left, top, 0, 1, 0, 0) { Soft = true });
    }

    // his way when he charges: chevrons that run ahead
    private void PaintLane(Floor floor)
    {
        float dx = _toX - X, dy = _toY - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        int seen = Math.Min(230, Age * 8);
        for (float along = 34 + Age % 12 * 1.5f; along < far + 16; along += 18)
        {
            for (int k = -5; k <= 5; k++)
            {
                float back = along - Math.Abs(k) * 1.6f, x = X + dx / far * back - dy / far * k * 4, y = Y - 4 + dy / far * back + dx / far * k * 4;
                if (FightTools.IsFloor(floor, x, y))
                {
                    Tower.Now.View.Things.Add(new(s_red, 4, 4, x - 2, y - 2, 0, 1, 0, 0) { Seen = seen });
                }
            }
        }
    }

    private static readonly uint[] s_red = Enumerable.Repeat(0xff4055dau, 16).ToArray();

    // ---- squares of the floor that fly: cut from the floor itself, seen from four sides

    private ModImage[] Cutting(Floor floor, int x, int y)
    {
        if (_cuttings.TryGetValue((x, y), out var known))
        {
            return known;
        }
        const int size = 24;
        var all = new ModImage[4];
        for (int n = 0; n < 4; n++)
        {
            int high = n % 2 == 0 ? size : 14;
            var px = new uint[size * high];
            for (int k = 0; k < px.Length; k++)
            {
                int i = k % size, j = k / size;
                bool rim = i == 0 || j == 0 || i == size - 1 || j == high - 1, lit = i == 1 || j == 1, dim = i == size - 2 || j >= high - 4;
                uint c = floor.Level.Px[(y + 4 + j * 24 / high) * 512 + x + 4 + i] | 0xff000000;
                c = LandView.Mix(c, 0xffd8e8f0, n == 2 ? 20 : 90);
                bool corner = (i is 0 or size - 1) && (j == 0 || j == high - 1);
                px[k] = corner ? 0 : rim ? 0xff180a0c : (lit ? LandView.Mix(c, 0xffffffff, 130) : dim ? LandView.Mix(c, 0xff402820, 130) : c) | 0xff000000;
            }
            all[n] = new ModImage(size, high, px);
        }
        return _cuttings[(x, y)] = all;
    }

    // ---- dust and rubbish

    private void Puff(float x, float y, float z, int many)
    {
        for (int k = 0; k < many; k++)
        {
            float way = Dice.NextSingle() * MathF.Tau, fast = many == 1 ? .2f : .5f + Dice.NextSingle() * 1.4f;
            _puffs.Add(new Cloud { X = x, Y = y, Z = z, Dx = MathF.Cos(way) * fast, Dy = MathF.Sin(way) * fast * .6f, Age = -Dice.Next(many) });
        }
    }

    private void Drop(string tag, float x, float y) => _junk.Add(new Junk { Tag = tag, X = x, Y = y, Falls = true });

    private void Burst()
    {
        Game.Sound.PlayEffect(SoundEffect.Explosion);
        Game.Sound.PlayEffect(SoundEffect.Quake);
        Puff(X, Y, 30, 34);
        for (int k = 0; k < 60; k++)
        {
            float way = Dice.NextSingle() * MathF.Tau, fast = 1 + Dice.NextSingle() * 3.4f;
            Motes.Add(X, Y, 30, MathF.Cos(way) * fast, MathF.Sin(way) * fast * .7f, 1 + Dice.NextSingle() * 3, 90, 5, 0xffd0ccd2, 0xffa28e94, true);
        }
        string[] all = ["sock", "sockb", "sock", "feather", "sign", "bone", "bucket", "button", "sockb", "button", "sock", "feather"];
        for (int k = 0; k < all.Length; k++)
        {
            float way = k * MathF.Tau / all.Length + .3f, fast = 1.1f + k % 3 * .5f;
            _junk.Add(new Junk { Tag = all[k], X = X, Y = Y, Z = 34, Dx = MathF.Cos(way) * fast, Dy = MathF.Sin(way) * fast * .72f, Dz = 2.6f + k % 4 * .5f });
        }
        // the bunnies are free: all of them, and some nobody knew of
        for (int k = 0; k < 9; k++)
        {
            float way = k * MathF.Tau / 9;
            if (k >= _bunnies.Count)
            {
                _bunnies.Add(new Bunny { Does = Hop.Inside });
            }
            var bunny = _bunnies[k];
            if (bunny.Does == Hop.Inside)
            {
                (bunny.X, bunny.Y) = (X, Y);
            }
            (bunny.Does, bunny.Age, bunny.Dx, bunny.Dy, bunny.Dz) = (Hop.Free, 0, MathF.Cos(way) * .95f, MathF.Sin(way) * .7f, 3.4f);
        }
    }

    private void MoveJunk(Floor floor)
    {
        foreach (var thing in _junk.Where(t => !t.Flat && !t.Falls))
        {
            thing.Age++;
            bool light = thing.Tag == "feather";
            (thing.X, thing.Y, thing.Z) = (thing.X + thing.Dx, thing.Y + thing.Dy, thing.Z + thing.Dz);
            thing.Dz = light ? Math.Max(-.45f, thing.Dz - .1f) : thing.Dz - .14f;
            if (light)
            {
                (thing.Dx, thing.Dy) = (.8f * MathF.Sin(thing.Age * .09f), thing.Dy * .95f);
            }
            if (thing.Z <= 0)
            {
                thing.Z = 0;
                (thing.Flat, thing.Falls) = (true, !FightTools.IsFloor(floor, thing.X, thing.Y));
                if (!thing.Falls && thing.Tag is "bucket" or "sign")
                {
                    Game.Sound.PlayEffect(SoundEffect.Clank);
                }
            }
        }
    }

    // ---- all of it

    // a drawing whose middle is at this place, so high over the floor; foot: who stands lower is in front
    private static void Put(Floor floor, OwnArt art, string tag, int age, float x, float y, float z, float foot, bool flip = false) =>
        art.Draw(floor, tag, age, x, y + art.Height / 2f, z, flip, false, foot);

    protected override void Paint(Floor floor)
    {
        int bang = Him.Lasts("burst");
        bool burst = Dying && Age >= bang;
        // on the floor
        PaintCord();
        Bits.Lie(_isOut ? "socket" : "socketon", 0, SocketX, SocketY);
        if (_isOut)
        {
            Bits.Lie("plug", 0, _plug.X + 4, _plug.Y);
        }
        else
        {
            Bits.Lie("plug", 0, SocketX - 8, SocketY, _spark > 0 ? 200 : 256);
        }
        if (_spark > 0)
        {
            Put(floor, Bits, "spark", _spark, SocketX, SocketY, 4, SocketY + 30);
        }
        if (_does == Does.Warns)
        {
            PaintCone(0, SuckReach, Math.Min(256, Age * 9) * (Age / 6 % 2 == 0 ? 2 : 3) / 3);
        }
        else if (Pulls && !Dying)
        {
            PaintCone(-1, SuckReach, 256);
        }
        else if (_does == Does.Turns)
        {
            PaintCone(0, BlowReach, Math.Min(256, Age * 9) * (Age / 6 % 2 == 0 ? 2 : 3) / 3);
        }
        else if (Pushes && !Dying)
        {
            PaintCone(1, BlowReach, 256);
        }
        else if (_does == Does.Aims)
        {
            PaintLane(floor);
        }
        if (_does == Does.Thumps && Age < 42 && !Dying)
        {
            Bits.Lie("mark", 0, _toX, _toY - 2, Age / 5 % 2 == 0 ? 256 : 150);
        }
        PaintSmall(floor);
        PaintPuffs(floor);
        if (burst)
        {
            BossArt.Shadow(floor, X, Y - 4, 96, 18);
            var rest = OwnArt.Of("vacuum_rest", 4);
            int after = Age - bang;
            rest.Draw(floor, after < 168 ? "look" : "out", after < 168 ? after : after - 168, X, Y);
            return;
        }
        PaintHim(floor);
    }

    private void PaintHim(Floor floor)
    {
        BossArt.Shadow(floor, X, Y - 4, 84, 20);
        float shakeX = _does switch { Does.Chokes => Age / 2 % 2, Does.Taut => Age / 2 % 2 * 2 - 1, _ => Dying ? Age / 2 % 2 * 2 - 1 : 0 };
        var (tag, age) = Dying ? ("burst", Age) : _does switch
        {
            Does.Warns => ("warn", Age),
            Does.Sucks => ("suck", Age),
            Does.Swallows => Age < 30 ? ("suck", Age) : Age < 84 ? ("clog", Age / 2) : ("cough", Age - 74),
            Does.Chokes => Age < 40 && !_jammed ? ("suck", Age) : ("clog", Age),
            Does.Coughs => ("cough", Age),
            Does.Soft or Does.Pants => Hurt > 4 ? ("hurt", 24 - Hurt) : ("soft", Age),
            Does.Changes => Hurt > 4 ? ("hurt", 24 - Hurt) : _setting == 2 ? ("warn", Age) : Age > 100 ? ("rage", Age) : ("shy", Age),
            Does.Eats => _belly.Count > 1 ? ("full", Age) : ("suck", Age),
            Does.Turns => ("full", Age),
            Does.Blows => ("blow", Age),
            Does.Aims or Does.Charges => ("rage", Age),
            Does.Taut => ("taut", Age),
            Does.Off => Hurt > 14 ? ("hurt", 24 - Hurt) : ("off", Age),
            Does.Plugs => ("off", 40),
            Does.Shy => ("shy", Age),
            Does.Rolls => ("roll", Age),
            _ => ("idle", Age),
        };
        Him.Draw(floor, tag, age, X + shakeX, Y, 0, Side < 0, Hurt > 20);
        PaintHose(floor);
    }

    private void PaintHose(Floor floor)
    {
        const int beads = 17;
        float ux = MathF.Cos(_way), uy = MathF.Sin(_way) * .82f;
        float x0 = X + Side * 23, y0 = Y, z0 = 36, x2 = _nx - ux * 19, y2 = _ny - uy * 19, z2 = _nz;
        // it bows out to the side and up
        float x1 = (x0 + x2) / 2 + Side * 14 - ux * 8, y1 = (y0 + y2) / 2, z1 = Math.Max(z0, z2) + (_does is Does.Off or Does.Soft or Does.Pants ? -16 : 12);
        for (int k = 0; k <= beads; k++)
        {
            float t = k / (float)beads, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
            float x = a * x0 + b * x1 + c * x2, y = a * y0 + b * y1 + c * y2, z = a * z0 + b * z1 + c * z2, foot = Math.Max(y + 3, uy > -.3f ? Y + 1 : 0);
            bool bulge = _bulge > 0 && Math.Abs((1 - t) * 100 - _bulge) < 5;
            Put(floor, Bits, bulge ? "bulge" : k % 2 == 0 ? "ring" : "ringb", 0, x, y, z, foot);
        }
        int way = ((int)MathF.Round(_way / (MathF.PI / 8)) % 16 + 16) % 16;
        bool open = Pulls || Pushes || _does is Does.Eats or Does.Swallows or Does.Coughs;
        float front = _ny + (uy > -.3f ? Math.Max(8, Y - _ny + 2) : 2);
        Put(floor, Nozzle, "way" + way, open ? Age % 24 : _does is Does.Warns or Does.Turns ? 8 : 0, _nx, _ny, _nz, front);
        if (_does == Does.Chokes && (_jammed || Age < 12))
        {
            // what is stuck in it
            if (_jammed)
            {
                var look = Cutting(floor, 240, 208)[0];
                Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)(_nx + ux * 5) - 12), floor.ToWorldY((int)(_ny + uy * 5 - _nz) - 12), floor.ToWorldY((int)front + 1));
            }
            else
            {
                Put(floor, Bits, "bucketlie", 0, _nx + ux * 6, _ny + uy * 6, _nz, front + 1, ux < 0);
            }
        }
    }

    private void PaintSmall(Floor floor)
    {
        foreach (var bunny in _bunnies.Where(b => b.Does != Hop.Inside))
        {
            BossArt.Shadow(floor, bunny.X, bunny.Y - 1, 14, 5);
            var (tag, age) = bunny.Does switch { Hop.Sits => ("sit", bunny.Age), Hop.Hops => ("hop", 6 + Math.Min(8, bunny.Age)), Hop.Sucked => ("fly", bunny.Age), _ => ("free", bunny.Z > 3 ? 8 : 0) };
            if (bunny.Does == Hop.Free && !FightTools.IsFloor(floor, bunny.X, bunny.Y) && bunny.Z < 1)
            {
                Puff(bunny.X, bunny.Y, 4, 1);
                (bunny.Does, bunny.X, bunny.Y) = (Hop.Inside, X, Y);
                continue;
            }
            Rabbit.Draw(floor, tag, age, bunny.X, bunny.Y, bunny.Z, bunny.Dx < 0);
        }
        if (!_bucket.Eaten && _bucket.Away is 0 or -2)
        {
            BossArt.Shadow(floor, _bucket.X, _bucket.Y - 2, _bucket.Z > 60 ? 14 : 24, _bucket.Z > 60 ? 6 : 9);
            Bits.Draw(floor, _bucket.Slides ? "bucketlie" : "bucket", 0, _bucket.X + (_bucket.Shakes > 0 ? Tower.Now.Frame / 2 % 2 * 2 - 1 : 0), _bucket.Y + 3, _bucket.Z, _nx < _bucket.X, false, _bucket.Y);
        }
        foreach (var square in _squares.Where(s => s.Wait == 0))
        {
            var look = square.Looks[square.Age / (square.Home ? 2 : 5) % 4];
            BossArt.Shadow(floor, square.X, square.Y + 6, 22, 8);
            int x = floor.ToWorldX((int)square.X - 12), y = floor.ToWorldY((int)(square.Y - square.Z) - look.Height / 2);
            // (near enough to be struck: it blinks)
            Game.Graphics.DrawWorldStanding(square.Near && square.Age / 3 % 2 == 0 && !square.Home ? Bright(look) : look, 0, x, y, floor.ToWorldY((int)square.Y + 8));
        }
        for (int k = _junk.Count - 1; k >= 0; k--)
        {
            var thing = _junk[k];
            if (thing.Falls)
            {
                thing.Deep += Tower.Now.Playing ? 1.5f + thing.Deep * .05f : 0;
                Tower.Now.View.Things.Add(new(Bits.Pixels(thing.Tag, 0), 32, 32, thing.X - 16, thing.Y - 16, Math.Max(1, thing.Deep), 1, Math.Min(180, (int)thing.Deep), 0xffb0a090));
                if (thing.Deep > 170)
                {
                    _junk.RemoveAt(k);
                }
            }
            else
            {
                BossArt.Shadow(floor, thing.X, thing.Y, 16, 6);
                Bits.Draw(floor, thing.Tag, 0, thing.X, thing.Y + 4, thing.Z, thing.Dx < 0 && thing.Tag != "sign", false, thing.Y);
            }
        }
    }

    private readonly Dictionary<ModImage, ModImage> _bright = new();

    private ModImage Bright(ModImage of) => _bright.TryGetValue(of, out var known) ? known : _bright[of] = of.Recolor(c => c >> 24 == 0 ? c : LandView.Mix(c, 0xffffffff, 170) | 0xff000000);

    private void PaintPuffs(Floor floor)
    {
        int lasts = Bits.Lasts("puff");
        foreach (var puff in _puffs)
        {
            if (Tower.Now.Playing)
            {
                puff.Age++;
                (puff.X, puff.Y, puff.Z) = (puff.X + puff.Dx, puff.Y + puff.Dy, puff.Z + .3f);
            }
            if (puff.Age >= 0 && puff.Age < lasts)
            {
                Put(floor, Bits, "puff", puff.Age, puff.X, puff.Y, puff.Z, puff.Y + 12);
            }
        }
        _puffs.RemoveAll(p => p.Age >= lasts);
    }
}
