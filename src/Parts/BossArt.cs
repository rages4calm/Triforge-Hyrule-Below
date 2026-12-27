using Triforge.Api;

namespace HyruleBelow;

/// A boss's own pictures, piece by piece, taken from the player's game at run time. The engine keeps a sprite's pieces to
/// 256 pixels each way: a big one on our wide platform would come apart (his legs at the other side of the picture). So we
/// put the pieces together ourselves, each at its true place.
internal sealed class BossArt
{
    private const uint Shade = 0xff181018;
    private readonly ushort[] _tiles, _colors;
    private readonly Dictionary<int, ModImage> _pieces = new();
    private static readonly Dictionary<(int, int), uint[]> s_shadows = new();

    private BossArt(ushort[] tiles, ushort[] colors)
    {
        _tiles = tiles;
        _colors = colors;
    }

    /// Null: the game has no picture of him (then nothing is drawn, and the log says so).
    public static BossArt Of(SpriteId id)
    {
        if (Game.Sprites[id].Pictures.Frame(0) is { } frame && Engine.TilesOf(frame) is { Tiles: not null, Colors.Length: >= 128 } got)
        {
            return new BossArt(got.Tiles, got.Colors);
        }
        Tower.Say($"no pictures of {id}");
        return null;
    }

    /// One piece as the game writes it: flags and tile (vhppcccn tttttttt), 16 x 16 or 8 x 8.
    public ModImage Piece(int word, bool big = true)
    {
        int key = word & 0xcfff | (big ? 0x10000 : 0);
        if (_pieces.TryGetValue(key, out var known))
        {
            return known;
        }
        int size = big ? 16 : 8, palette = word >> 9 & 7;
        var px = new uint[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int sx = (word & 0x4000) != 0 ? size - 1 - x : x, sy = (word & 0x8000) != 0 ? size - 1 - y : y;
                int tile = word & 0x100 | (word & 0xf0) + (sy >> 3 << 4) & 0xf0 | (word & 15) + (sx >> 3) & 15;
                int at = tile * 16 - 0x400 + (sy & 7), bit = 7 - (sx & 7);
                if (at < 0 || at + 8 >= _tiles.Length)
                {
                    continue;
                }
                int low = _tiles[at], high = _tiles[at + 8];
                int index = low >> bit & 1 | (low >> bit + 8 & 1) << 1 | (high >> bit & 1) << 2 | (high >> bit + 8 & 1) << 3;
                if (index > 0)
                {
                    int c = _colors[palette * 16 + index], r = c & 31, g = c >> 5 & 31, b = c >> 10 & 31;
                    px[y * size + x] = 0xff000000 | (uint)(b << 3 | b >> 2) << 16 | (uint)(g << 3 | g >> 2) << 8 | (uint)(r << 3 | r >> 2);
                }
            }
        }
        return _pieces[key] = new ModImage(size, size, px);
    }

    /// Draws a piece at a place of the room. foot: the line it stands on: who stands lower is in front of it.
    public void Draw(Floor floor, int word, float x, float y, float foot, bool big = true) =>
        Game.Graphics.DrawWorldStanding(Piece(word, big), 0, floor.ToWorldX((int)MathF.Round(x)), floor.ToWorldY((int)MathF.Round(y)), floor.ToWorldY((int)foot));

    /// The same as pixels for the view (what is under the floor and seen through a hole).
    public void Below(int word, float x, float y, float deep, bool big = true)
    {
        var piece = Piece(word, big);
        Tower.Now.View.Things.Add(new(piece.GetPixels(), piece.Width, piece.Height, x, y, Math.Max(.6f, deep), 1, Math.Min(150, (int)(deep * 2)), Shade));
    }

    /// A soft shadow on the floor, its middle at this place; none where there is no floor.
    public static void Shadow(Floor floor, float x, float y, int width, int height, int dark = 96)
    {
        int tile = ((int)y >> 3) * 64 + ((int)x >> 3);
        if ((uint)tile > 4095 || floor.Storey.M[tile] != Storey.Floor)
        {
            return;
        }
        if (!s_shadows.TryGetValue((width, height), out var px))
        {
            px = new uint[width * height];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = (k % width + .5f) / width * 2 - 1, dy = (k / width + .5f) / height * 2 - 1;
                px[k] = dx * dx + dy * dy <= 1 ? Shade : 0;
            }
            s_shadows[(width, height)] = px;
        }
        Tower.Now.View.Things.Add(new(px, width, height, x - width / 2f, y - height / 2f, 0, 1, 0, 0) { Seen = dark });
    }

    /// Four stones out of the platform's own floor, for what is thrown or breaks.
    public static ModImage[] Stones(Floor floor)
    {
        var from = floor.Level.Px;
        var all = new ModImage[4];
        for (int n = 0; n < all.Length; n++)
        {
            int size = n % 2 == 0 ? 10 : 8;
            var px = new uint[size * size];
            for (int k = 0; k < px.Length; k++)
            {
                int x = k % size, y = k / size;
                float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1, far = dx * dx + dy * dy + (n * 7 + x * 3 + y * 5) % 4 * .05f;
                if (far < 1.05f)
                {
                    uint c = from[(300 + n * 16 + y) * 512 + 230 + n * 9 + x];
                    px[k] = far > .72f ? 0xff181420 : LandView.Mix(c, dx + dy < 0 ? 0xffd8d8e0 : 0xff302c38, 90) | 0xff000000;
                }
            }
            all[n] = new ModImage(size, size, px);
        }
        return all;
    }

    // ---- his blows

    /// Is Link's body within so many pixels of this place (its middle, room pixels)?
    public static bool Meets(Floor floor, float x, float y, float halfWide, float halfHigh)
    {
        var (lx, ly) = floor.LinkAt;
        return Game.Link.Z < 12 && Math.Abs(lx + 8 - x) < halfWide + 6 && Math.Abs(ly + 14 - y) < halfHigh + 7;
    }

    /// The boss strikes Link from this place: the engine's own touch (hearts, a push away of less than two tiles, a moment
    /// in which nothing hurts him). Only in his Behavior: the engine asks every fourth frame.
    public static void Strike(Sprite boss, Floor floor, float x, float y)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = lx + 8 - x, dy = ly + 14 - y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        int oldX = boss.X, oldY = boss.Y, oldZ = boss.Z;
        var shape = boss.HitBoxShape;
        bool untouched = boss.Untouchable, ignores = boss.IgnoresProjectiles;
        boss.X = floor.ToWorldX(lx - (int)(6 * dx / far));
        boss.Y = floor.ToWorldY(ly + 4 - (int)(6 * dy / far));
        boss.Z = 0;
        boss.HitBoxShape = (HitBoxShape)2;   // (16 x 16)
        boss.Untouchable = boss.IgnoresProjectiles = true;
        boss.CheckContactWithLink();
        (boss.X, boss.Y, boss.Z, boss.HitBoxShape, boss.Untouchable, boss.IgnoresProjectiles) = (oldX, oldY, oldZ, shape, untouched, ignores);
    }

    /// One of the game's explosions there.
    public static void Explode(Sprite boss, Floor floor, float x, float y)
    {
        int oldX = boss.X, oldY = boss.Y;
        boss.X = floor.ToWorldX((int)x);
        boss.Y = floor.ToWorldY((int)y);
        Game.Effects.BossExplosion(boss);
        (boss.X, boss.Y) = (oldX, oldY);
    }
}

/// What a boss throws: stones from the broken floor, fire. Ours, so that they fly over the edge and fall like everything
/// else up here, and take none of the engine's sixteen places. A shot is a light blow and pushes nobody.
internal sealed class BossShots
{
    private sealed class Shot { public ModImage[] Looks; public float X, Y, Z, Dx, Dy, Dz, Deep; public int Age, Lasts; public bool Rolls; }

    private readonly List<Shot> _shots = new();

    public void Clear() => _shots.Clear();

    /// Where they are and how near one should not come (for the robot).
    public IEnumerable<(int X, int Y, int Near)> Dangers => _shots.Where(s => s.Z < 14 && s.Deep == 0).Select(s => ((int)(s.X + 6 * s.Dx), (int)(s.Y + 6 * s.Dy), 18));

    /// x, y: the middle. rolls: it bounces on the floor and falls off the edge; else it flies on.
    public void Add(ModImage[] looks, float x, float y, float z, float dx, float dy, float dz, int lasts, bool rolls) =>
        _shots.Add(new Shot { Looks = looks, X = x, Y = y, Z = z, Dx = dx, Dy = dy, Dz = dz, Lasts = lasts, Rolls = rolls });

    /// Every frame in which the game goes on (from the boss's Behavior).
    public void Move(Floor floor)
    {
        foreach (var shot in _shots)
        {
            shot.Age++;
            shot.X += shot.Dx;
            shot.Y += shot.Dy;
            if (shot.Deep > 0)
            {
                shot.Deep += 1 + shot.Deep * .06f;
                continue;
            }
            if (shot.Rolls)
            {
                shot.Z += shot.Dz;
                shot.Dz -= .14f;
                if (shot.Z <= 0)
                {
                    int tile = ((int)shot.Y >> 3) * 64 + ((int)shot.X >> 3);
                    if ((uint)tile > 4095 || floor.Storey.M[tile] is not Storey.Floor)
                    {
                        // over the edge: down it goes (against a wall it just ends)
                        shot.Deep = (uint)tile <= 4095 && floor.Storey.M[tile] is Storey.Air or Storey.Pit ? 1 : 999;
                        (shot.Dx, shot.Dy) = (shot.Dx * .5f, shot.Dy * .5f);
                        continue;
                    }
                    shot.Z = 0;
                    shot.Dz = Math.Max(0, -shot.Dz * .5f);
                }
            }
            if (shot.Z < 12 && Game.Memory.countdown_for_blink == 0 && BossArt.Meets(floor, shot.X, shot.Y, 3, 3))
            {
                Game.Link.Damage(4);   // (Foes says how much it is on this floor)
                shot.Age = 9999;
            }
        }
        _shots.RemoveAll(s => s.Age > s.Lasts && s.Deep == 0 || s.Deep > 170 || s.Age > 2000);
    }

    public void Draw(Floor floor)
    {
        foreach (var shot in _shots)
        {
            var look = shot.Looks[shot.Age / 4 % shot.Looks.Length];
            float x = shot.X - look.Width / 2f, y = shot.Y - look.Height / 2f;
            if (shot.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(look.GetPixels(), look.Width, look.Height, x, y, shot.Deep, 1, Math.Min(180, (int)shot.Deep), 0xffb0a090));
                continue;
            }
            BossArt.Shadow(floor, shot.X, shot.Y + look.Height / 2f, look.Width, Math.Max(3, look.Height / 3));
            Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)x), floor.ToWorldY((int)(y - shot.Z)), floor.ToWorldY((int)shot.Y + 8));
        }
    }
}
