using Triforge.Api;

namespace HyruleBelow;

/// Out of hearts: no game over. He falls past the floors he climbed into the last garden, his rupees around him, and wakes
/// with all hearts. STUB: the fall is here; the purse that stays up there is noted, but nobody lays it down yet.
internal sealed class Losing : Part
{
    private sealed class Coin { public float Dx, Dy, Lag; public int Kind; }

    private readonly List<Coin> _coins = new();
    private SpriteFrame[] _pictures;

    public override void Hurt(DamageArgs blow)
    {
        if (blow.Amount < Game.Memory.link_health_current)
        {
            return;
        }
        blow.Cancel = true;
        Game.Memory.countdown_for_blink = 58;
        Lose();
    }

    /// The fall into the last garden begins, whatever the reason.
    public void Lose()
    {
        var climb = Tower.Climb;
        var floor = Tower.Here;
        if (floor == null)
        {
            return;
        }
        int garden = Math.Min(climb.Garden, floor.Number);
        Throw();
        if (!Tower.Ride(new Journey(garden, Way.Loss) { Each = Rain, Done = Wake }))
        {
            return;
        }
        climb.Losses++;
        var (x, y) = floor.LinkAt;
        climb.Purse = new Purse { Floor = floor.Number, X = x, Y = y, Rupees = 0 };
        Tower.Say($"floor {floor.Number}: out of hearts, down to {garden}");
    }

    private static void Wake()
    {
        var m = Game.Memory;
        m.link_health_current = m.link_health_capacity;
    }

    private void Throw()
    {
        _pictures ??= new[] { SpriteId.GreenRupee, SpriteId.BlueRupee, SpriteId.RedRupee }.Select(id => Game.Sprites[id].Pictures.Frame(0)).ToArray();
        _coins.Clear();
        var dice = new Random();
        for (int k = 0; k < 22; k++)
        {
            float way = dice.NextSingle() * MathF.Tau, speed = .5f + 1.4f * dice.NextSingle();
            _coins.Add(new Coin { Dx = MathF.Cos(way) * speed, Dy = MathF.Sin(way) * speed, Lag = .5f + 1.6f * dice.NextSingle(), Kind = k % 7 == 0 ? 2 : k % 3 == 0 ? 1 : 0 });
        }
    }

    // they fall a little slower than he does: they rise past us
    private void Rain(Journey fall)
    {
        foreach (var coin in _coins)
        {
            float deep = -coin.Lag * fall.Frame * (.55f + .012f * fall.Frame);
            if (deep <= -330 || _pictures[coin.Kind] is not { } look)
            {
                continue;
            }
            float x = fall.LinkAt.X + 4 + coin.Dx * fall.Frame * .9f, y = fall.LinkAt.Y + 6 + coin.Dy * fall.Frame * .7f;
            Tower.View.Things.Add(new(look.Image.GetPixels(), look.Image.Width, look.Image.Height, x, y, deep, 1, 0, 0));
        }
    }
}
