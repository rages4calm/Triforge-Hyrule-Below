using Triforge.Api;

namespace HyruleBelow;

/// What Exact Change sells, by throwing it: cans that roll, a bag that bursts where Link stood, a bar that comes back, foam,
/// small change. And E5.
internal sealed partial class VendFight
{
    private enum Goods { Can, Coin, Bag, Bar }

    private enum Crawls { Inside, Drops, Follows, Loves, Goes, Climbs, Naps }

    private sealed class Good { public Goods Kind; public float X, Y, Z, Dx, Dy, Dz, FromX, FromY, Deep; public int Age, Bow; public bool Hit; }

    /// The sandwich. Times: so often it was ordered.
    private sealed class Sandwich { public Crawls Is; public float X, Y, Z, FromX, FromY, ToX, ToY; public int Age, Times; public bool Flip; }

    private const int BagFlies = 46, BarFlies = 116;

    private readonly List<Good> _goods = new();
    private readonly Sandwich _e5 = new();
    private Goods _kind;                               // what is in its hand

    // ---- throwing

    private void Load((int X, int Y) feet, bool away)
    {
        if (Age < _lasts || away)
        {
            Age = Math.Min(Age, _lasts);
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Cannon);
        if (Phase == 1)
        {
            float way = MathF.Atan2(feet.Y - Y, feet.X - X);
            int many = Left <= All - 2 ? 4 : 3;
            for (int k = 0; k < many; k++)
            {
                Roll(Goods.Can, X, Y - 2, way + (k - (many - 1) / 2f) * .46f, 1.7f);
            }
        }
        else
        {
            Coins(feet, 5, .36f);
        }
        Do(Does.Spits, 34);
    }

    private void Coins((int X, int Y) feet, int many, float apart)
    {
        if (FightTools.Far(feet.X, feet.Y, X, Y) < 62)
        {
            return;   // (whoever stands at its side is under the slot; only who keeps away gets his change)
        }
        Game.Sound.PlayEffect(SoundEffect.RupeePickup);
        float way = MathF.Atan2(feet.Y - Y, feet.X - X);
        for (int k = 0; k < many; k++)
        {
            Roll(Goods.Coin, X, Y - 2, way + (k - (many - 1) / 2f) * apart, 1.5f);
        }
    }

    private void Roll(Goods kind, float x, float y, float way, float fast) =>
        _goods.Add(new Good { Kind = kind, X = x + 26 * MathF.Cos(way), Y = y + 10 * MathF.Sin(way), Z = 8, Dx = fast * MathF.Cos(way), Dy = fast * MathF.Sin(way), Dz = .8f });

    private void AimAt((int X, int Y) feet, bool away)
    {
        if (Age < _lasts || away)
        {
            Age = Math.Min(Age, _lasts);
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Throw);
        Do(Does.Tosses, 40);
        float x = X + 50, y = Y;
        if (_kind == Goods.Bag)
        {
            _goods.Add(new Good { Kind = Goods.Bag, X = x, Y = y, FromX = x, FromY = y, Dx = Math.Clamp(feet.X, 112, 400), Dy = Math.Clamp(feet.Y, 226, 452) });
            return;
        }
        // out in a bow and back again, one to each side
        float way = MathF.Atan2(feet.Y - Y, feet.X - X), far = Math.Clamp(FightTools.Far(feet.X, feet.Y, X, Y) + 24, 90, 170);
        foreach (int bow in new[] { -1, 1 })
        {
            _goods.Add(new Good { Kind = Goods.Bar, X = X, Y = Y, FromX = X, FromY = Y, Dx = far * MathF.Cos(way), Dy = far * MathF.Sin(way), Bow = bow });
        }
    }

    private void MoveGoods(Floor floor)
    {
        for (int k = 0; k < _goods.Count; k++)
        {
            var good = _goods[k];
            good.Age++;
            switch (good.Kind)
            {
                case Goods.Bag:
                    MoveBag(floor, good);
                    continue;
                case Goods.Bar:
                {
                    float t = good.Age / (float)BarFlies, along = MathF.Sin(t * MathF.PI), aside = MathF.Sin(t * MathF.Tau) * .34f * good.Bow;
                    (good.X, good.Y, good.Z) = (good.FromX + good.Dx * along - good.Dy * aside, good.FromY - 4 + good.Dy * along + good.Dx * aside, 8);
                    if (good.Age % 14 == 1)
                    {
                        Game.Sound.PlayEffect(SoundEffect.Swish);
                    }
                    break;
                }
                default:
                    if (!RollOn(floor, good))
                    {
                        continue;
                    }
                    break;
            }
            if (good.Age > 12 && good.Kind != Goods.Coin && FightTools.IsCut(floor, good.X, good.Y - 4, 32, 17))
            {
                // struck aside
                Game.Sound.PlayEffect(SoundEffect.Clank);
                for (int m = 0; m < 6; m++)
                {
                    Motes.Add(good.X, good.Y, 8, 2 * (Dice.NextSingle() - .5f), 2 * (Dice.NextSingle() - .5f), 1, 30, 4, good.Kind == Goods.Can ? Foam : Leaf, good.Kind == Goods.Can ? FoamDark : LeafDark, true);
                }
                good.Age = 9999;
            }
            else if (!good.Hit && good.Z < 12 && Game.Link.Blinking == 0 && BossArt.Meets(floor, good.X, good.Y - 3, 5, 3))
            {
                Game.Link.Damage(4);
                good.Hit = true;
            }
        }
        _goods.RemoveAll(g => g.Age > (g.Kind switch { Goods.Bag => BagFlies, Goods.Bar => BarFlies, _ => 260 }) || g.Deep > 170 || g.Deep == 0 && g.Y < 212);   // (nothing into the hall)
    }

    // true: it is on the floor or over it
    private static bool RollOn(Floor floor, Good good)
    {
        (good.X, good.Y) = (good.X + good.Dx, good.Y + good.Dy);
        if (good.Deep > 0)
        {
            good.Deep += 1 + good.Deep * .06f;
            return false;
        }
        good.Z += good.Dz;
        good.Dz -= .14f;
        if (good.Z > 0)
        {
            return true;
        }
        if (!FightTools.IsFloor(floor, good.X, good.Y))
        {
            (good.Deep, good.Dx, good.Dy, good.Z) = (1, good.Dx * .5f, good.Dy * .5f, 0);
            return false;
        }
        (good.Z, good.Dz) = (0, Math.Max(0, -good.Dz * .4f));
        return true;
    }

    private void MoveBag(Floor floor, Good bag)
    {
        float t = Math.Min(1, bag.Age / (float)BagFlies);
        (bag.X, bag.Y, bag.Z) = (bag.FromX + (bag.Dx - bag.FromX) * t, bag.FromY + (bag.Dy - bag.FromY) * t, 46 * (1 - t) + 4 * 40 * t * (1 - t));
        if (bag.Age < BagFlies)
        {
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Pop);
        Strike(floor, bag.X, bag.Y - 2, 9, 6);
        int many = Left <= All - 2 ? 8 : 6;
        for (int k = 0; k < many; k++)
        {
            float turn = (k + .5f) * MathF.Tau / many;
            Shots.Add(Crumbs, bag.X, bag.Y - 2, 8, 1.35f * MathF.Cos(turn), 1.05f * MathF.Sin(turn), 1.2f, 66, true);
        }
        for (int k = 0; k < 8; k++)
        {
            Motes.Add(bag.X, bag.Y, 6, 2.4f * (Dice.NextSingle() - .5f), 1.6f * (Dice.NextSingle() - .5f), 1.6f * Dice.NextSingle(), 34, 4, Gold, GoldDark, true);
        }
    }

    // ---- foam

    private void Shake((int X, int Y) feet, bool away)
    {
        if (Age <= 14)
        {
            _jet = MathF.Atan2(feet.Y - Y, feet.X - X);   // (then it stays: one sees where it will go)
        }
        if (Every(10))
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (Age >= _lasts)
        {
            if (away)
            {
                Next();
                return;
            }
            Game.Sound.PlayEffect(SoundEffect.BigSplash);
            Do(Does.Sprays, JetLasts);
        }
    }

    // so far the foam reaches now (and never into the hall)
    private float JetFar
    {
        get
        {
            float up = -MathF.Sin(_jet);
            return Math.Min(up > .01f ? Math.Min(JetLong, (Y - 212) / up) : JetLong, 24 + Age * 12);
        }
    }

    private void Spray(Floor floor)
    {
        if (Every(12))
        {
            Game.Sound.PlayEffect(SoundEffect.WaterFill);
        }
        var (fx, fy) = FightTools.Feet(floor);
        float dx = fx - X, dy = fy - 4 - Y, along = dx * MathF.Cos(_jet) + dy * MathF.Sin(_jet), aside = dy * MathF.Cos(_jet) - dx * MathF.Sin(_jet);
        if (Age < JetLasts - 8 && along > 20 && along < JetFar && Math.Abs(aside) < 14 && Game.Link.Blinking == 0 && Game.Link.Z < 12)
        {
            Game.Link.Damage(4);
        }
        if (Age >= _lasts)
        {
            Next();
        }
    }

    // ---- E5

    private void MakeE5(Floor floor) => (_e5.Is, _e5.Times, _e5.Age) = (Crawls.Inside, Left > 2 ? 0 : 1, 0);

    // out of the flap it comes, and lands before the machine
    private void Drop(Floor floor)
    {
        var (x, y) = Carried(floor, X, Y + 46, 14);
        (_e5.Is, _e5.Age, _e5.FromX, _e5.FromY, _e5.ToX, _e5.ToY) = (Crawls.Drops, 0, X, Y, x, y);
        (_e5.X, _e5.Y) = (X, Y);
        _e5.Times++;
        Game.Sound.PlayEffect(SoundEffect.Pop);
    }

    // it has found a friend
    private void Meet(Floor floor)
    {
        int side = _e5.X < X ? -1 : 1;
        var (x, y) = Carried(floor, X + side * 34, Y + 16, 12);
        (_e5.Is, _e5.Age, _e5.FromX, _e5.FromY, _e5.ToX, _e5.ToY) = (Crawls.Goes, 0, _e5.X, _e5.Y, x, y);
    }

    private void MoveE5(Floor floor, (int X, int Y) feet)
    {
        _e5.Age++;
        switch (_e5.Is)
        {
            case Crawls.Drops:
            case Crawls.Goes:
            {
                float lasts = _e5.Is == Crawls.Drops ? 34 : 24, t = Math.Min(1, _e5.Age / lasts);
                (_e5.X, _e5.Y, _e5.Z) = (_e5.FromX + (_e5.ToX - _e5.FromX) * t, _e5.FromY + (_e5.ToY - _e5.FromY) * t, 4 * 18 * t * (1 - t));
                if (t >= 1)
                {
                    Game.Sound.PlayEffect(SoundEffect.Land);
                    (_e5.Is, _e5.Age) = (_e5.Is == Crawls.Drops ? Crawls.Follows : Crawls.Loves, 0);
                }
                break;
            }
            case Crawls.Loves when _e5.Age % 26 == 1:
                Motes.Add(_e5.X, _e5.Y, 38, .3f * (Dice.NextSingle() - .5f), 0, .5f, 44, 5, 0xff5078ff, 0xff3830d0);
                break;
            case Crawls.Follows when _does == Does.Flees:
            {
                // after Link; when that takes too long it goes to see the family
                bool home = _e5.Age > Fair(900, 600) || IsAtTheStairs(floor);
                float dx = (home ? X : feet.X) - _e5.X, dy = (home ? Y : feet.Y) - _e5.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                int hop = _e5.Age % HopLasts;
                _e5.Z = hop < 26 ? 4 * 9 * (hop / 26f) * (1 - hop / 26f) : 0;
                if (hop < 26 && far > 4)
                {
                    float pace = _e5.Times < 2 ? 1.35f : 1.6f;
                    (_e5.X, _e5.Y) = (_e5.X + dx / far * pace, _e5.Y + dy / far * pace);
                    _e5.Flip = dx < 0;
                }
                if (hop == 26)
                {
                    Game.Sound.PlayEffect(SoundEffect.SmallSplash);
                    Motes.Add(_e5.X, _e5.Y, 1, 0, 0, .2f, 40, 5, Leaf, LeafDark);
                }
                if (Game.Link.Blinking == 0 && BossArt.Meets(floor, _e5.X, _e5.Y - 5, 8, 4))
                {
                    Game.Link.Damage(8);   // (it only wants to be near him)
                }
                break;
            }
        }
    }

    private int HopLasts => 36;

    private IEnumerable<(int X, int Y, int Near)> GoodsDangers()
    {
        foreach (var good in _goods.Where(g => g.Deep == 0))
        {
            yield return good.Kind == Goods.Bag ? ((int)good.Dx, (int)good.Dy, 34) : ((int)(good.X + 8 * good.Dx * (good.Kind == Goods.Bar ? 0 : 1)), (int)(good.Y + 8 * good.Dy * (good.Kind == Goods.Bar ? 0 : 1)), 22);
        }
    }
}
