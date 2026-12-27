using Triforge.Api;

namespace HyruleBelow;

/// Kholdstare's ice: what falls, what it leaves on the floor, and the frost around him.
internal sealed partial class KholdstareFight
{
    private const int Warning = 62, Drops = 16;                               // so long the shadow grows; the last frames of it the ice is seen falling
    private const int Reach = 27, Lasts = 480, Sheet = 60;                    // a frozen place: its size, how long it stays

    private sealed class Fall { public float X, Y; public int Age; }
    private sealed class Frozen { public int X, Y, Age; public uint[] Px; public readonly List<int> Tiles = new(); }
    private sealed class Flake { public ModImage Look; public float X, Y, Z, Dx, Dy, Dz, Deep; public int Age, Lasts; }
    private sealed class Puff { public float X, Y; public int Size, Age; }

    private readonly List<Fall> _falls = new();
    private readonly List<Frozen> _frozen = new();
    private readonly List<Flake> _flakes = new();
    private readonly List<Puff> _mist = new();
    private readonly BossShots _shots = new();
    private static readonly ModImage[] s_splinters = [Splinter(7), Splinter(5), Splinter(3)];

    // everything of it is gone, and the floor is stone again
    private void Thaw()
    {
        foreach (var place in _frozen)
        {
            Melt(place, false);
        }
        _frozen.Clear();
        _falls.Clear();
        _flakes.Clear();
        _mist.Clear();
        _shots.Clear();
    }

    // ---- what falls

    // one onto Link's place, the others round him: where they lie together there is always a way between
    private void Call(Floor floor, float lx, float ly)
    {
        int count = _parts switch { 1 => 3, 2 => 3, _ => 2 };
        float turn = _dice.NextSingle() * MathF.Tau;
        for (int k = 0; k < count; k++)
        {
            float far = k == 0 ? 0 : 64 + 22 * _dice.NextSingle(), way = turn + k * MathF.Tau / Math.Max(1, count - 1);
            float x = lx + far * MathF.Cos(way), y = ly - 4 + far * MathF.Sin(way);
            if (x is > 106 and < 406 && y is > 220 and < 454)
            {
                _falls.Add(new Fall { X = x, Y = y, Age = -14 * k });
            }
        }
        Game.Sound.PlayEffect(SoundEffect.IceRod);
    }

    private void MoveIce(Floor floor)
    {
        foreach (var fall in _falls)
        {
            fall.Age++;
            if (fall.Age == Warning - 26)
            {
                Game.Sound.PlayEffect(SoundEffect.Fall);
            }
            if (fall.Age == Warning)
            {
                Lands(floor, fall);
            }
        }
        _falls.RemoveAll(f => f.Age >= Warning);
        _shots.Move(floor);
        for (int k = _frozen.Count - 1; k >= 0; k--)
        {
            var place = _frozen[k];
            place.Age++;
            if (place.Age >= Lasts)
            {
                _frozen.RemoveAt(k);
                Melt(place, true);
            }
            else if (place.Age % 16 == 0)
            {
                Set(floor, place);   // (a square that fell and came back is stone for the game)
            }
        }
        foreach (var flake in _flakes)
        {
            Move(floor, flake);
        }
        _flakes.RemoveAll(f => f.Age > f.Lasts || f.Deep > 170);
        _mist.RemoveAll(m => ++m.Age > 34);
    }

    private void Lands(Floor floor, Fall fall)
    {
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        if (BossArt.Meets(floor, fall.X, fall.Y - 4, 12, 9))
        {
            BossArt.Strike(_body, floor, fall.X, fall.Y - 4);
        }
        for (int k = 0; k < 6; k++)
        {
            float turn = (k + .5f) * MathF.Tau / 6;
            _shots.Add([s_splinters[0]], fall.X + 8 * MathF.Cos(turn), fall.Y - 2 + 6 * MathF.Sin(turn), 5, 1.7f * MathF.Cos(turn), 1.7f * MathF.Sin(turn), 0, 30, false);
        }
        Burst(fall.X, fall.Y, 9);
        int tile = ((int)fall.Y >> 3) * 64 + ((int)fall.X >> 3);
        if (floor.Storey.M[tile] != Storey.Floor)
        {
            return;
        }
        // ice on ice is too much for the stone (only the three do that)
        if (_parts == 3 && _frozen.Exists(p => p.Tiles.Contains(tile)))
        {
            int x = ((int)fall.X & ~31), y = 208 + ((int)fall.Y - 208 & ~31);
            if (_boss.MayOpen(x, y))
            {
                _boss.Open(x, y, 50, 420);
                Tower.Say($"floor {floor.Number}: ice on ice: the square {x},{y} cracks");
            }
            return;
        }
        var place = new Frozen { X = (int)fall.X, Y = (int)fall.Y, Px = Picture(_dice.Next(1000)) };
        _frozen.Add(place);
        Set(floor, place);
    }

    // ---- the frozen floor: the game's own ice for Link's feet

    private static void Set(Floor floor, Frozen place)
    {
        for (int k = 0; k < 64; k++)
        {
            int tx = (place.X >> 3) - 4 + k % 8, ty = (place.Y >> 3) - 4 + k / 8, tile = ty * 64 + tx;
            float dx = tx * 8 + 4 - place.X, dy = ty * 8 + 4 - place.Y;
            if (dx * dx + dy * dy < Reach * Reach && ty >= 26 && floor.Storey.M[tile] == Storey.Floor && !floor.Storey.Torches.Exists(t => tx - t.X is 0 or 1 && ty - t.Y is 0 or 1))
            {
                floor.Tile(tile, TileBehavior.Ice);
                if (!place.Tiles.Contains(tile))
                {
                    place.Tiles.Add(tile);
                }
            }
        }
    }

    // stone again, where no other ice lies
    private void Melt(Frozen place, bool others)
    {
        foreach (int tile in place.Tiles)
        {
            if (_floor != null && _floor.Storey.M[tile] == Storey.Floor && !(others && _frozen.Exists(p => p.Tiles.Contains(tile))))
            {
                _floor.Tile(tile, TileBehavior.Floor);
            }
        }
    }

    // ---- frost and splinters

    private void Mist(float x, float y, float size) => _mist.Add(new Puff { X = x, Y = y, Size = Math.Max(6, (int)size) });

    private void Sparkle(float x, float y, int count)
    {
        for (int k = 0; k < count; k++)
        {
            float turn = _dice.NextSingle() * MathF.Tau, fast = .6f + _dice.NextSingle();
            _flakes.Add(new Flake { Look = s_splinters[1 + k % 2], X = x + 14 * MathF.Cos(turn), Y = y + 20, Z = 20 + 12 * MathF.Sin(turn), Dx = fast * MathF.Cos(turn), Dy = fast * .5f * MathF.Sin(turn), Dz = 1.2f, Lasts = 40 });
        }
    }

    private void Burst(float x, float y, int count)
    {
        for (int k = 0; k < count; k++)
        {
            float turn = k * 2.4f, fast = .7f + k % 5 * .38f;
            _flakes.Add(new Flake { Look = s_splinters[k % 3], X = x, Y = y + 8, Z = 12, Dx = fast * MathF.Cos(turn), Dy = fast * .75f * MathF.Sin(turn), Dz = 1.3f + k % 4 * .6f, Lasts = 60 + k % 7 * 6 });
        }
        for (int k = 0; k < count / 2; k++)
        {
            float turn = k * 2.4f;
            Mist(x + 14 * MathF.Cos(turn), y + 12 * MathF.Sin(turn), 14 + k % 3 * 5);
        }
    }

    private static void Move(Floor floor, Flake flake)
    {
        flake.Age++;
        flake.X += flake.Dx;
        flake.Y += flake.Dy;
        if (flake.Deep > 0)
        {
            flake.Deep += 1 + flake.Deep * .06f;
            return;
        }
        flake.Z += flake.Dz;
        flake.Dz -= .14f;
        if (flake.Z > 0)
        {
            return;
        }
        int tile = ((int)flake.Y >> 3) * 64 + ((int)flake.X >> 3);
        if ((uint)tile <= 4095 && floor.Storey.M[tile] is Storey.Air or Storey.Pit)
        {
            flake.Deep = 1;
            flake.Lasts = 999;
            return;
        }
        flake.Z = 0;
        flake.Dz = flake.Dz < -1 ? -flake.Dz * .4f : 0;
        (flake.Dx, flake.Dy) = (flake.Dx * .7f, flake.Dy * .7f);
    }

    // ---- how it looks

    private void DrawIce(Floor floor)
    {
        foreach (var place in _frozen)
        {
            int left = Lasts - place.Age, seen = Math.Min(170, place.Age * 24);
            // (before it melts it gets thin)
            BossBig.Lay(floor, place.Px, Sheet, Sheet, place.X - Sheet / 2, place.Y - Sheet / 2, left < 90 ? seen * (left + 20) / 110 : seen, true);
        }
        foreach (var fall in _falls)
        {
            if (fall.Age <= 0)
            {
                continue;
            }
            float t = fall.Age / (float)Warning;
            BossBig.Spot(floor, fall.X, fall.Y, (int)(10 + 26 * t), (int)(5 + 13 * t), (int)(60 + 100 * t));
            if (fall.Age > Warning - 30 && fall.Age / 4 % 2 == 0)
            {
                BossBig.Spot(floor, fall.X, fall.Y, (int)(26 * t) - 4, (int)(13 * t) - 3, 130, 0xfff0c070);
            }
            if (fall.Age > Warning - Drops)
            {
                float s = (fall.Age - Warning + Drops) / (float)Drops, z = 210 * (1 - s * s);
                var block = _big.Of(0x0588, 16, 16, () => [(0, 0, 0x0588)], 30, 30);
                Game.Graphics.DrawWorldStanding(block, 0, floor.ToWorldX((int)fall.X - 15), floor.ToWorldY((int)(fall.Y + 4 - z) - 30), floor.ToWorldY((int)(fall.Y + (z > 40 ? 40 : 4))));
            }
        }
        foreach (var puff in _mist)
        {
            int size = puff.Size + puff.Age / 3 & ~1;
            var px = Soft(size);
            Tower.Now.View.Things.Add(new(px, size, size, puff.X - size / 2, puff.Y - size / 2 - puff.Age * .15f, 0, 1, 0, 0) { Seen = Math.Max(1, 80 - puff.Age * 80 / 34) });
        }
        foreach (var flake in _flakes)
        {
            float x = flake.X - flake.Look.Width / 2f, y = flake.Y - flake.Look.Height;
            if (flake.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(flake.Look.GetPixels(), flake.Look.Width, flake.Look.Height, x, y, flake.Deep, 1, Math.Min(180, (int)flake.Deep), 0xffb0a090));
            }
            else if (flake.Age < flake.Lasts - 20 || (flake.Age & 2) != 0)
            {
                Game.Graphics.DrawWorldStanding(flake.Look, 0, floor.ToWorldX((int)x), floor.ToWorldY((int)(y - flake.Z)), floor.ToWorldY((int)flake.Y + 2));
            }
        }
        _shots.Draw(floor);
    }

    // the block he freezes into: it grows round him, his eye still looks out of it, and it gets white lines before it breaks
    private void DrawBlock(Floor floor, float x, float y, float size, int foot, bool lines)
    {
        int side = (int)(size * (.5f + .85f * Math.Min(1, _age / 26f))) & ~1, cracks = _age switch { < 40 => 0, < 64 => 1, < 84 => 2, < 100 => 3, _ => 4 };
        Game.Graphics.DrawWorldStanding(Block(side, lines ? cracks : -1), 0, floor.ToWorldX((int)x - side / 2), floor.ToWorldY((int)y - side / 2), foot);
    }

    private static readonly Dictionary<(int, int), ModImage> s_blocks = new();
    private static readonly Dictionary<int, uint[]> s_soft = new();

    private static ModImage Block(int side, int cracks)
    {
        if (s_blocks.TryGetValue((side, cracks), out var known))
        {
            return known;
        }
        const uint rim = 0xff803818, light = 0xffffffff, body = 0xfff0c890, low = 0xffd89850;   // 0xAABBGGRR
        var px = new uint[side * side];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % side, y = k / side, off = Math.Min(Math.Min(x, y), Math.Min(side - 1 - x, side - 1 - y)), corner = Math.Min(x, side - 1 - x) + Math.Min(y, side - 1 - y);
            px[k] = corner < 5 || cracks >= 0 ? 0 : off == 0 || corner == 5 ? rim : x == 2 && y < side - 4 || y == 2 && x < side - 4 ? light : y > side * 3 / 4 ? low : (x + y) % 23 < 3 && x + y < side ? 0xffffffff : body;
        }
        var dice = new Random(5);
        for (int line = 0; line < cracks * 2; line++)
        {
            float cx = side / 2f, cy = side / 2f, way = dice.NextSingle() * MathF.Tau;
            for (int step = 0; step < side; step++)
            {
                int ix = (int)cx, iy = (int)cy;
                if (ix < 1 || iy < 1 || ix > side - 2 || iy > side - 2)
                {
                    break;
                }
                px[iy * side + ix] = 0xffffffff;
                px[iy * side + ix + 1] = 0xffb86830;
                way += (dice.NextSingle() - .5f) * 1.4f;
                cx += MathF.Cos(way);
                cy += MathF.Sin(way);
            }
        }
        return s_blocks[(side, cracks)] = new ModImage(side, side, px);
    }

    // a soft white ball: thick in the middle, dotted at its rim
    private static uint[] Soft(int size)
    {
        if (!s_soft.TryGetValue(size, out var px))
        {
            px = new uint[size * size];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = (k % size + .5f) / size * 2 - 1, dy = (k / size + .5f) / size * 2 - 1, far = dx * dx + dy * dy;
                px[k] = far < .55f || far < 1 && (k % size + k / size) % 2 == 0 ? 0xfffff4e0 : 0;
            }
            s_soft[size] = px;
        }
        return px;
    }

    // a frozen place: ragged at its rim, bright lines across it as on the ice of the game's own rooms
    private static uint[] Picture(int seed)
    {
        var px = new uint[Sheet * Sheet];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % Sheet, y = k / Sheet;
            float dx = x + .5f - Sheet / 2f, dy = y + .5f - Sheet / 2f, turn = MathF.Atan2(dy, dx), far = MathF.Sqrt(dx * dx + dy * dy);
            float rim = 26.5f + 1.8f * MathF.Sin(turn * 5 + seed) + 1.4f * MathF.Sin(turn * 9 + seed * 3);
            if (far > rim)
            {
                continue;
            }
            int line = x * 2 + y + seed & 31;
            px[k] = far > rim - 1.6f ? 0xffffffff : far > rim - 3 ? 0xfff0c080 : line is 0 or 1 or 5 ? 0xffffffff : line is > 14 and < 19 ? 0xfff8dcb0 : 0xffe8b878;
        }
        return px;
    }

    // a splinter: a small star of ice
    private static ModImage Splinter(int size)
    {
        var px = new uint[size * size];
        int mid = size / 2;
        for (int k = 0; k < px.Length; k++)
        {
            int dx = Math.Abs(k % size - mid), dy = Math.Abs(k / size - mid), far = dx + dy;
            px[k] = far > mid ? 0 : far == mid && size > 3 ? 0xffb06830 : k % size <= mid && k / size <= mid ? 0xffffffff : 0xfff0c888;
        }
        return new ModImage(size, size, px);
    }
}
