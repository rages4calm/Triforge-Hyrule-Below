using Triforge.Api;

namespace HyruleBelow;

/// A chest that has had enough. It looks like any other until he comes near; then it runs. Slower than he is, and out of
/// breath every few seconds. Blows (or a firm grip) shake coins out of it, the fourth one empties it.
internal sealed class LegChest(Loot loot) : ModSpriteType
{
    private sealed class Mind { public bool Up; public int Age, Hits, Safe, Rest; public float X, Y, Dx, Dy; }

    private const int Size = 16;
    private ModImage _chest;

    public override string Id => "LegChest";
    public override int Health => 200;
    public override int ContactDamage => 0;
    public override bool StaysOffScreen => true;

    public override void OnSpawn(Sprite sprite)
    {
        sprite.NotAnEnemy = true;
        sprite.FallsInPits = false;
    }

    /// The chest's own picture, from the player's game: cut out of a floor that has one.
    public void Picture(Floor floor)
    {
        foreach (var at in new[] { floor, Tower.Now[floor.Number - 1], Tower.Now[floor.Number + 1], Tower.Now[floor.Number - 2], Tower.Now[4] })
        {
            if (at.Storey.Chests.Count == 0)
            {
                continue;
            }
            var (x, y) = at.Storey.Chests[0];
            var px = new uint[Size * Size];
            for (int j = 0; j < Size; j++)
            {
                Array.Copy(at.Level.Px, (y * 8 + j) * 512 + x * 8, px, j * Size, Size);
            }
            _chest = new ModImage(Size, Size, px);
            return;
        }
        _chest ??= Numbers.Bar(Size, Size, Numbers.Gold, Size);
    }

    public void Forget() => _chest = null;

    public void Struck(Sprite sprite)
    {
        var mind = sprite.Data<Mind>();
        if (mind.Safe > 0)
        {
            return;
        }
        mind.Up = true;
        mind.Safe = 34;
        mind.Rest = 0;
        mind.Age = 1;
        if (++mind.Hits >= 4)
        {
            loot.Caught(sprite);
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.RupeePickup);
        loot.Coins(sprite.X, sprite.Y, 2);
        Tower.Now.Part<Numbers>().Show(mind.Hits switch { 1 => "HEY!", 2 => "OW!", _ => "MY COINS!" }, Numbers.White, sprite.X + 8, sprite.Y - 10);
    }

    public override void Update(Sprite sprite)
    {
        var mind = sprite.Data<Mind>();
        if (Tower.Now.Here is not { } floor || FightTools.StandsStill)
        {
            return;
        }
        float x = sprite.X - floor.ToWorldX(0), y = sprite.Y - floor.ToWorldY(0);
        var (lx, ly) = floor.LinkAt;
        float dx = x - lx, dy = y - ly - 4, far = MathF.Sqrt(dx * dx + dy * dy) + .01f;
        if (mind.Safe > 0)
        {
            mind.Safe--;
        }
        sprite.CheckContactWithLink();   // (his blows come back by Loot.Hit)
        if (!sprite.Exists)
        {
            return;
        }
        if (!mind.Up)
        {
            if (far < 44)
            {
                mind.Up = true;
                mind.Rest = 26;   // it stands up first
                mind.Safe = 26;
                (mind.X, mind.Y) = (x, y);
                Game.Sound.PlayEffect(SoundEffect.Pop);
                Tower.Now.Part<Numbers>().Show("!", Numbers.Gold, sprite.X + 8, sprite.Y - 10);
            }
            return;
        }
        if (mind.X == 0)
        {
            (mind.X, mind.Y) = (x, y);
        }
        mind.Age++;
        if (far < 13 && mind.Safe == 0)
        {
            Struck(sprite);
            return;
        }
        if (mind.Rest > 0)
        {
            mind.Rest--;
            return;
        }
        if (mind.Age % 170 == 0)
        {
            mind.Rest = 50;   // out of breath
            Tower.Now.Part<Numbers>().Show("PUFF...", Numbers.White, sprite.X + 8, sprite.Y - 10);
            return;
        }
        if (far > 120)
        {
            return;
        }
        // of sixteen ways the one that leads away and is free for some steps; the way it runs already counts a little
        if (mind.Age % 6 == 1 || !Free(floor, mind.X + mind.Dx * 3, mind.Y + mind.Dy * 3))
        {
            float best = -1e9f;
            for (int k = 0; k < 16; k++)
            {
                float way = k * MathF.Tau / 16, cx = MathF.Cos(way), cy = MathF.Sin(way), room = 0;
                while (room < 40 && Free(floor, mind.X + cx * (room + 4), mind.Y + cy * (room + 4)))
                {
                    room += 4;
                }
                float ex = dx + cx * room, ey = dy + cy * room;
                float good = MathF.Sqrt(ex * ex + ey * ey) + room * .4f + 8 * (cx * mind.Dx + cy * mind.Dy) - (room < 4 ? 1000 : 0);
                if (good > best)
                {
                    (best, mind.Dx, mind.Dy) = (good, cx, cy);
                }
            }
        }
        const float speed = 1.2f;
        float nx = mind.X + mind.Dx * speed, ny = mind.Y + mind.Dy * speed;
        if (Free(floor, nx, ny))
        {
            (mind.X, mind.Y) = (nx, ny);
            sprite.X = floor.ToWorldX((int)nx);
            sprite.Y = floor.ToWorldY((int)ny);
        }
    }

    private static bool Free(Floor floor, float x, float y) => floor.Stand((int)x, (int)y);

    public override void Draw(Sprite sprite)
    {
        if (_chest == null || sprite == null || sprite.Data<Mind>() is not { } mind)   // (no sprite: a blow emptied it just before its turn to be drawn)
        {
            return;
        }
        int x = sprite.X, y = sprite.Y;
        if (!mind.Up)
        {
            Game.Graphics.DrawWorld(_chest, 0, x, y);
            return;
        }
        bool runs = mind.Rest == 0;
        int step = runs ? mind.Age / 4 % 4 : 0, hop = runs ? step & 1 : mind.Age / 12 % 2;
        if (mind.Safe > 8 && mind.Hits > 0 && mind.Safe % 4 < 2)
        {
            hop += 2;
        }
        Game.Graphics.DrawWorld(Legs(step, mind.Dx < 0), 0, x, y + 11);
        Game.Graphics.DrawWorld(_chest, 0, x, y - 5 - hop);
    }

    private static readonly Dictionary<(int, bool), ModImage> s_legs = new();

    // two thin legs in boots, in four steps: our own pixels
    private static ModImage Legs(int step, bool left)
    {
        if (s_legs.TryGetValue((step, left), out var known))
        {
            return known;
        }
        const uint dark = 0xff201818, skin = 0xff88b8f0, boot = 0xff3058a8;
        var px = new uint[16 * 7];
        void Leg(int x, int lift)
        {
            for (int y = 0; y < 5 - lift; y++)
            {
                px[y * 16 + x - 1] = px[y * 16 + x + 2] = dark;
                px[y * 16 + x] = px[y * 16 + x + 1] = y < 3 - lift ? skin : boot;
            }
            int toe = left ? x - 2 : x + 3, row = 5 - lift;
            for (int k = x - 1; k <= x + 2; k++)
            {
                px[(row - 1) * 16 + k] = boot;
                px[row * 16 + k] = dark;
            }
            px[(row - 1) * 16 + toe] = boot;
            px[row * 16 + toe] = dark;
        }
        Leg(step == 1 ? 3 : 4, step == 1 ? 2 : 0);
        Leg(step == 3 ? 11 : 10, step == 3 ? 2 : 0);
        return s_legs[(step, left)] = new ModImage(16, 7, px);
    }
}
