using System.Runtime.CompilerServices;

namespace HyruleBelow.Lab;

/// Whole years of a landlord without anybody playing (HB_YEARS=days): what a good, a cruel, a dear and a lazy house earn and what
/// is said of them. The guests are reckoned: how far somebody gets is a guess from the floors' danger; the money, the crowd and
/// the reviews are the mod's own (HouseBooks, Guests, Opinion). HB_YEARSEED=n, HB_YEARTELL=1: every day.
internal sealed class YearsTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new YearsTest());
#pragma warning restore CA2255

    private bool _done;

    public override void Begin(bool resumed)
    {
        if (!Lab.Has("YEARS") || _done)
        {
            return;
        }
        _done = true;
        foreach (string how in new[] { "good", "small", "cruel", "dear", "free", "lazy" })
        {
            Play(how, Lab.Number("YEARS", 30), (ulong)Lab.Number("YEARSEED", 1));
        }
        Robot.Finished = true;
    }

    private static void Play(string how, int days, ulong seed)
    {
        var house = new House();
        var blue = Blueprints.Of("small");
        blue.Floors.RemoveRange(3, blue.Floors.Count - 3);
        var (good, cruel, small) = (Blueprints.Of("every"), Blueprints.Of("cruel"), Blueprints.Of("small"));
        house.Door = how switch { "dear" => 50, "free" => 0, _ => 10 };
        var dice = new Rng(seed, 7, Rng.Purpose("years"));
        int won = 0, broke = 0;
        for (; house.Day <= days; house.Day++)
        {
            // ---- the morning: he builds what he can pay, and keeps the next day's wages
            if (how == "cruel" && house.Day == 1)
            {
                blue = cruel;   // (somebody gave it to him)
            }
            while (how != "lazy" && blue.Floors.Count < house.Room)
            {
                var from = how == "cruel" ? cruel : how == "small" ? small : good;
                var next = from.Floors[blue.Floors.Count % from.Floors.Count].Copy();
                int price = BuildItems.AnotherFloor.Price + BuildItems.PriceOf(next);
                if (house.Till < price + BuildItems.WageOf(blue))
                {
                    break;
                }
                house.Till -= price;
                blue.Floors.Add(next);
            }
            house.Today = Events.Of(seed, house, house.Day, BuildItems.WageOf(blue));
            house.Answer = dice.Below(2);
            int fair = HouseBooks.Fair(blue.Floors.Count, house.Said);
            house.Door = how switch { "dear" => 50, "free" => 0, _ => HouseBooks.Doors.Last(d => d <= fair) };
            // ---- the day
            int before = house.Said, till = house.Till, wages;
            if (house.Today == Happening.Strike && house.Answer == 0)
            {
                house.Notes["rise"] = house.Day + 6;
            }
            wages = Events.Wages(house, BuildItems.WageOf(blue));
            var visited = house.Today == Happening.Strike && house.Answer == 1 ? Events.Empty(blue) : blue;
            var night = new Night { Day = house.Day };
            var all = Guests.Of(seed, house, blue.Floors.Count);
            string tops = "";
            foreach (var v in all)
            {
                v.Strikes = visited != blue;
                Climb(v, visited, house, night, dice);
                var (stars, _) = Opinion.Of(v, blue.Floors.ToArray(), house.Said, new Rng(seed, house.Day * 64 + night.Guests, Rng.Purpose("opinion")));
                house.Said = HouseBooks.After(house.Said, house.Reviews++, stars, v.Temper.Weight);
                house.Guests++;
                night.Guests++;
                tops += $" {v.Temper.Name[0]}{v.Top}:{stars}";
            }
            house.Till += night.Door + night.Tolls + night.Things + night.Others.Values.Sum() - night.Chests - wages + (won > 0 ? 30 + blue.Floors.Count * 3 : 0);
            if (house.Today == Happening.Audit)
            {
                house.Till -= Events.Audit(seed, house, blue.Floors.Exists(f => f.Things.Exists(t => t.What == Thing.Vending))).Takes;
            }
            else if (house.Today == Happening.Coupons)
            {
                house.Rival = Math.Clamp(house.Rival + (house.Answer == 0 ? 12 : -10), 220, 470);
            }
            house.Till = Math.Max(0, house.Till);
            broke += house.Till == 0 ? 1 : 0;
            house.Room = Math.Max(house.Room, HouseBooks.Room(house.Said, house.Guests));
            if (won == 0 && blue.Floors.Count >= Blueprint.MostFloors && house.Said >= HouseBooks.Five)
            {
                won = house.Day;
            }
            if (Lab.Has("YEARTELL") || house.Day is 1 or 2 or 3 or 5 or 8 or 12 or 16 or 20 or 25 or 30 or 40 or 50 || house.Day == days)
            {
                Tower.Say($"YEARS {how,-5} day {house.Day,2}: {blue.Floors.Count,2} floors (room {house.Room,2}), door {house.Door,2}, {night.Guests,2} guests{(house.Today == Happening.None ? "" : $" ({house.Today} {house.Answer})")}: +{night.Door} +{night.Tolls} +{night.Things} -{night.Chests} -{wages} = {house.Till - till,4}, till {house.Till,5}, stars {before} > {house.Said}{(Lab.Has("YEARTELL") ? tops : "")}");
            }
        }
        Tower.Say($"YEARS {how}: won on day {won}, {broke} days without a rupee");
    }

    // how he fares: a guess, made like what the brains did in the lab
    private static void Climb(Visit v, Blueprint blue, House house, Night night, Rng dice)
    {
        if (house.Door > v.Purse || Opinion.IsDear(v.Kind, house.Door, blue.Floors.Count, house.Said) && dice.Chance(60))
        {
            v.How = Leaves.Broke;
            return;
        }
        int door = Events.DoorOf(house, v.Kind);
        v.Pays(door);
        v.Door = door;
        night.Door += door;
        if (house.Today == Happening.Rain && (house.Answer == 0 || v.Pays(Events.Umbrella)))
        {
            v.Umbrella = house.Answer + 1;
            night.Others["Umbrellas"] = night.Others.GetValueOrDefault("Umbrellas") + (house.Answer == 0 ? -1 : Events.Umbrella);
        }
        v.How = Leaves.None;
        for (int n = 1; n <= blue.Floors.Count + 1 && v.How == Leaves.None; n++)
        {
            if (n > 1)
            {
                if (!v.Pays(HouseBooks.Toll))
                {
                    v.How = Leaves.Broke;
                    break;
                }
                night.Tolls += HouseBooks.Toll;
            }
            v.Top = Math.Max(1, Math.Min(n, blue.Floors.Count));
            if (n > blue.Floors.Count)
            {
                v.How = Leaves.Roof;
                break;
            }
            var floor = blue[n];
            float danger = floor.Things.Where(t => t.What == Thing.Foe).Sum(t => BlueFoes.Of(t.Kind)?.Danger ?? 0), holes = floor.Squares.Count(s => s is Ground.Hole or Ground.Brittle) / (float)floor.Squares.Length;
            var temper = v.Temper;
            v.Frames += 700 + (int)(temper.Chests * 3 + temper.Pots * 4 + danger * 20 + 60000f / temper.Stops);
            foreach (var chest in floor.Things.Where(t => t.What == Thing.Chest))
            {
                if (dice.Chance(temper.Chests))
                {
                    int inside = chest.Kind switch { 0 => 5, 1 => 20, 2 => 50, _ => 0 };
                    v.Chests++;
                    v.Purse += inside;
                    night.Chests += inside;
                }
            }
            v.Beaten += (int)(floor.Things.Count(t => t.What == Thing.Foe) * temper.Courage);
            bool paid = false;
            foreach (var thing in floor.Things)
            {
                int price = thing.What switch { Thing.Vending => 10, Thing.Bed => 20, Thing.Jukebox => 3, _ => 0 };
                if (price > 0 && !paid && v.Purse > price * 2 && dice.Chance(price == 20 ? 15 : 35) && v.Pays(price))
                {
                    paid = true;   // (one on each floor, as Visitors.Choose)
                    night.Things += price;
                    (v.Drinks, v.Nights, v.Songs) = (v.Drinks + (price == 10 ? 1 : 0), v.Nights + (price == 20 ? 1 : 0), v.Songs + (price == 3 ? 1 : 0));
                }
            }
            v.Sits += floor.Things.Exists(t => t.What == Thing.Bench) && dice.Chance(30) ? 1 : 0;
            if (dice.Chance((int)(danger * 7 * (1.2f - temper.Skill))))
            {
                int hurt = dice.Range(4, 12);
                v.HurtOf("somebody", hurt);
            }
            if (v.Hurt >= temper.Hearts * 8 * (1 + n / 5))
            {
                v.How = Leaves.Fainted;
            }
            if (dice.Chance((int)(holes * 90 * (1.9f - temper.Care))))
            {
                v.FellOff(n);
                v.HurtOf("the floor", 4);
                n = Math.Max(0, n - 2);
                if (v.Falls > 3)
                {
                    v.How = Leaves.Fell;
                }
            }
            if (floor.Goal != Goal.Open && dice.Chance((100 - temper.Wits) / 9))
            {
                v.Waited += 1000;
                if (v.Waited > temper.Patience)
                {
                    v.How = Leaves.Enough;
                }
            }
        }
    }
}
