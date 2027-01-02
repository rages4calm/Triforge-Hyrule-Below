using Triforge.Api;

namespace HyruleBelow;

internal enum Good { Potion, Magic, Fairy, Arrows, Bombs, BombBag, Quiver, Heart, Card, Edge, Luck, Coat }

/// What the seller has: on each of the three places of his rug one thing after the other. What is sold makes room for the
/// next one, so there is always something to save for. The same tower's garden always has the same.
internal static class Wares
{
    /// What he bought for the whole climb (Climb.Notes): each of them counts up.
    private const string Edge = "shop.edge", Luck = "shop.luck", Coat = "shop.coat";

    /// The sharper blade: 5 percent on every blow against foes.
    public static float Sharp => 1 + .05f * Bought(Edge);

    /// Of a hundred blows so many more count twice.
    public static int Lucky => 3 * Bought(Luck);

    /// The lining: every blow against him gets smaller.
    public static float Lined => 1 / (1 + .05f * Bought(Coat));

    /// How often he bought it (only what lasts a climb).
    public static int Owned(Good good) => good switch { Good.Edge => Bought(Edge), Good.Luck => Bought(Luck), Good.Coat => Bought(Coat), _ => 0 };

    /// What all of it together does, in plain words.
    public static string Does(Good good) => good switch
    {
        Good.Edge => $"Your blows are {5 * Bought(Edge)}% harder",
        Good.Luck => $"{Lucky} more of 100 blows hit twice",
        _ => $"Hits hurt {Less}% less",
    };

    /// The same in 22 letters.
    public static string Brief(Good good) => good switch { Good.Edge => $"Blows {5 * Bought(Edge)}% harder", Good.Luck => $"{Lucky}% more double hits", _ => Does(good) };

    public static string Short(Good good) => good switch { Good.Edge => $"HIT +{5 * Bought(Edge)}%", Good.Luck => $"X2 +{Lucky}%", _ => $"HURT -{Less}%" };

    private static int Less => (int)MathF.Round(100 * (1 - Lined));

    private static int Bought(string what) => Tower.Now.Climb?.Notes.GetValueOrDefault(what) ?? 0;

    private static string Place(int k) => "shop.sold" + k;

    // how many were sold at this place (a garden of an older version knows only yes or no)
    private static int SoldAt(Floor floor, int k)
    {
        var notes = floor.Record.Notes;
        return notes.TryGetValue(Place(k), out int count) ? count : notes.GetValueOrDefault("garden.sold") >> k & 1;
    }

    /// What lies at this place now; null: it is empty.
    public static (Good What, int Price)? At(Floor floor, int k)
    {
        var row = Row(floor, k);
        int sold = SoldAt(floor, k);
        if (sold >= row.Count)
        {
            return null;
        }
        var (what, price) = row[sold];
        return (what, Captives.Haggles ? price * 4 / 5 : price);
    }

    public static void Sell(Floor floor, int k) => floor.Record.Notes[Place(k)] = SoldAt(floor, k) + 1;

    private static List<(Good, int)> Row(Floor floor, int k)
    {
        var dice = floor.Random("shop" + k);
        int block = floor.Block, garden = block + (floor.Kind == FloorKind.Garden ? 1 : 0);
        var row = new List<(Good, int)>();
        switch (k)
        {
            case 0:
                row.Add((Good.Potion, dice.Range(6, 9) * 10 + block * 8));
                row.Add((Good.Magic, dice.Range(4, 7) * 10 + block * 6));
                row.Add((Good.Fairy, dice.Range(12, 16) * 10 + block * 15));
                if (block > 1 && dice.Chance(50))
                {
                    row.Reverse(0, 2);
                }
                break;
            case 1:
                row.Add((Good.Bombs, dice.Range(4, 6) * 5 + block * 5));
                bool bow = DayTower.Is ? DayTower.SellsArrows(floor) : Game.Items[ItemId.Bow].Has;   // (nothing for a bow before he has one)
                row.Add((bow ? Good.Arrows : Good.Bombs, dice.Range(3, 5) * 5 + block * 5));
                if (dice.Chance(50))
                {
                    row.Reverse();
                }
                row.Insert(dice.Range(0, 2), (garden % 2 == 0 || !bow ? Good.BombBag : Good.Quiver, 100 + block * 25));
                break;
            default:
                row.Add((Good.Card, 200 + block * 50));
                Good[] turns = [Good.Edge, Good.Luck, Good.Coat];
                int first = (int)(Tower.Now.Climb.Seed % 3) + garden;
                foreach (var what in new[] { turns[first % 3], turns[(first + 1) % 3] })
                {
                    row.Insert(dice.Range(0, row.Count), (what, 130 + block * 40));
                }
                // (a heart after floors 30, 60 and 90 only: else he has them all before he is half way up)
                bool heart = block % 3 == 2 && !Modes.IsHard;
                int at = dice.Range(0, 1), price = dice.Range(14, 18) * 10 + block * 10;
                row.Insert(at, heart ? (Good.Heart, price) : (turns[(first + 2) % 3], 130 + block * 40));
                break;
        }
        return row;
    }

    public static string Name(Good good) => good switch
    {
        Good.Potion => "Red potion",
        Good.Magic => "Green potion",
        Good.Fairy => "Fairy in a bottle",
        Good.Arrows => "Ten arrows",
        Good.Bombs => "Ten bombs",
        Good.BombBag => "Bigger bomb bag",
        Good.Quiver => "Bigger quiver",
        Good.Heart => "One more heart",
        Good.Card => "Choose a gift",
        Good.Edge => "Sharper sword",
        Good.Luck => "Lucky clover",
        _ => "Warm lining",
    };

    public static ModImage Picture(Good good) => good switch
    {
        Good.Card or Good.Edge or Good.Luck or Good.Coat or Good.BombBag or Good.Quiver => Tower.Now.Part<Gifts>().IconOf("shop." + good),
        _ => Game.Items.ReceiptIcon(good switch
        {
            Good.Potion => ReceiptId.BottleWithRedPotion,
            Good.Magic => ReceiptId.BottleWithGreenPotion,
            Good.Fairy => ReceiptId.BottleWithFairy,
            Good.Arrows => ReceiptId.TenArrows,
            Good.Bombs => ReceiptId.TenBombs,
            _ => ReceiptId.HeartContainer,
        }),
    };

    /// Why he will not sell it; null: he does.
    public static string Refusal(Good good) => good switch
    {
        Good.Potion or Good.Magic or Good.Fairy => FreeBottle() == null && Swap(good) == null ? "All your bottles are full." : null,
        Good.Arrows => !Game.Items[ItemId.Bow].Has ? "Throwing them won't work. Find a bow." : Game.Link.Arrows >= MostArrows ? "You carry enough arrows." : null,
        Good.Bombs => Game.Link.Bombs >= MostBombs ? "You carry enough bombs." : null,
        Good.Heart => Game.Link.MaxHealth >= 160 ? "More hearts would not fit." : null,
        _ => null,
    };

    /// It is his. What to say about it; null: only thanks.
    public static string Take(Good good)
    {
        var notes = Tower.Now.Climb.Notes;
        switch (good)
        {
            case Good.Potion or Good.Magic or Good.Fairy:
                (FreeBottle() ?? Swap(good)).Content = good == Good.Potion ? BottleContent.RedPotion : good == Good.Magic ? BottleContent.GreenPotion : BottleContent.Fairy;
                return null;
            case Good.Arrows:
                Game.Link.Arrows = Math.Min(MostArrows, Game.Link.Arrows + 10);
                return null;
            case Good.Bombs:
                Game.Link.Bombs = Math.Min(MostBombs, Game.Link.Bombs + 10);
                return null;
            case Good.BombBag:
                Game.Link.BombUpgrades = Math.Min(7, Game.Link.BombUpgrades + 2);
                Game.Link.Bombs = Math.Min(MostBombs, Game.Link.Bombs + 10);
                return $"Now you carry {MostBombs} bombs. Walk softly.";
            case Good.Quiver:
                Game.Link.ArrowUpgrades = Math.Min(7, Game.Link.ArrowUpgrades + 2);
                Game.Link.Arrows = Math.Min(MostArrows, Game.Link.Arrows + 10);
                return $"Now you carry {MostArrows} arrows.";
            case Good.Heart:
                Game.Link.MaxHealth = Math.Min(160, Game.Link.MaxHealth + 8);
                Crew.Each(_ => Game.Memory.link_health_current = Game.Memory.link_health_capacity);
                return null;
            case Good.Card:
                notes[Gifts.Owed] = notes.GetValueOrDefault(Gifts.Owed) + 1;
                return "Pick any one. I never look.";
            case Good.Edge:
                notes[Edge] = Bought(Edge) + 1;
                return $"{Does(Good.Edge)} now. Hold Select to see it.";
            case Good.Luck:
                notes[Luck] = Bought(Luck) + 1;
                return $"{Does(Good.Luck)} now. Hold Select to see it.";
            default:
                notes[Coat] = Bought(Coat) + 1;
                return $"{Does(Good.Coat)} now. Hold Select to see it.";
        }
    }

    // by the game's own steps
    public static int MostBombs => new[] { 10, 15, 20, 25, 30, 35, 40, 50 }[Math.Clamp(Game.Link.BombUpgrades, 0, 7)];

    public static int MostArrows => new[] { 30, 35, 40, 45, 50, 55, 60, 70 }[Math.Clamp(Game.Link.ArrowUpgrades, 0, 7)];

    /// All bottles are full: the one he can best do without. Null: there is an empty one, or nothing worth a change.
    public static Bottle Swap(Good good)
    {
        if (good is not (Good.Potion or Good.Magic or Good.Fairy) || FreeBottle() != null)
        {
            return null;
        }
        var same = good == Good.Potion ? BottleContent.RedPotion : good == Good.Magic ? BottleContent.GreenPotion : BottleContent.Fairy;
        return s_first.Where(c => c != same).Select(c => Game.Items.Bottles.FirstOrDefault(b => b.Content == c)).FirstOrDefault(b => b != null);
    }

    // (a fairy is never let go)
    private static readonly BottleContent[] s_first = [BottleContent.Bee, BottleContent.GreenPotion, BottleContent.RedPotion, BottleContent.BluePotion];

    public static string Inside(Bottle bottle) => bottle.Content switch { BottleContent.Bee => "bee", BottleContent.GreenPotion => "green potion", BottleContent.RedPotion => "red potion", _ => "blue potion" };

    // (the first bottle comes with its first potion, the others are in chests)
    private static Bottle FreeBottle()
    {
        var all = Game.Items.Bottles;
        return all.FirstOrDefault(b => b.Content == BottleContent.Empty) ?? (all.All(b => b.Content == BottleContent.None) ? all.First() : null);
    }
}
