using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RUSH=1: a robot for the boss rush (HB_MODE=6): it takes the first gift, then the lift from one floor and the stairs from
/// the next. HB_RUSH=2: somebody without patience: he runs to the lift and hammers on A as soon as the boss is down.
/// HB_FELL=after:every: the robot's blows on the boss, whatever he does. HB_OFF=frame:frame: he walks off the platform then. HB_AGAIN=1: on the last
/// page he takes "once more".
/// HB_DAYPRINT=1 (with HB_MODE=5 and HB_DAY=20261229): everything this tower offers in one line for each kind, to compare
/// two climbs with other names, other treasures at home and other gifts (HB_OWNED).
internal sealed class ModesTest : Part
{
    private int _since, _came, _visits;
    private bool _printed;
    private string _last = "";

    public override void Always()
    {
        if (Lab.Has("RUSH") && Tower.Part<BossRush>().IsShowing)
        {
            int t = ++_since;
            Robot.Keys = Lab.Has("AGAIN") && t % 80 == 60 && _last != "down" ? (int)Buttons.Down : t % 80 == 75 && t > (Lab.Has("STAY") ? 200 : 400) ? (int)Buttons.A : 0;
            if (Robot.Keys == (int)Buttons.Down)
            {
                _last = "down";
            }
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (Lab.Has("RUSH"))
        {
            Robot.Keys = 0;
            (_since, _came) = (0, Tower.Frame);
            _last = "";
            _visits++;
            Tower.Say($"RUSH {Tower.Frame}: floor {floor.Number} by {way}, wounds {floor.Record.Wounds}, level {Tower.Climb.Level}, hearts {Game.Link.Health}/{Game.Link.MaxHealth}, sword {Game.Memory.link_sword_type}, clock {BossRush.Clock(BossRush.Total(Tower.Climb))}, losses {Tower.Climb.Losses}, gifts {Tower.Climb.Gifts.Count}");
        }
    }

    public override void Frame(Floor floor)
    {
        if (Lab.Has("DAYPRINT") && !_printed && Tower.Frame > 20)
        {
            _printed = true;
            Print();
        }
        if (!Lab.Has("RUSH"))
        {
            return;
        }
        if (Lab.List("OFF").Any(l => l.Contains(Tower.Frame)))
        {
            // the first air tile below him
            for (int y = 52; y < 62; y++)
            {
                if (floor.Storey.At(32, y) == Storey.Air && floor.Storey.At(32, y + 2) == Storey.Air)
                {
                    Put(floor, 252, y * 8 + 4);
                    Tower.Say($"RUSH {Tower.Frame}: over the edge, wounds {floor.Record.Wounds}, hearts {Game.Link.Health}");
                    break;
                }
            }
        }
        if (Lab.List("FELL").FirstOrDefault() is { } fell && Tower.Part<Boss>() is { IsFighting: true, IsDying: false } boss && Tower.Frame - _came is var t && t >= fell[0])
        {
            if ((t - fell[0]) % 45 == 0)
            {
                var (px, py) = floor.NearestStand(196 + (_visits + t / 45) % 3 * 56, 350);
                Put(floor, px, py);   // (never on the same square twice)
            }
            foreach (var him in Game.Actors.Sprites.Where(s => (t - fell[0]) % fell[1] == 0 && s.Exists && s.IsAlive && Boss.Of(floor).IsHis(s)).ToArray())
            {
                if (boss.Fight is OwnFight)
                {
                    boss.Wound(him, 1, "robot");
                    break;
                }
                (him.PendingDamage, him.HitFlash) = (16, 25);   // (the game's own bosses end by their own code)
            }
        }
        if (!floor.Record.Open || floor.Number == 100)
        {
            return;
        }
        int now = ++_since;
        if (now % 300 == 0)
        {
            Tower.Say($"RUSH {now} frames in the garden: grown {floor.Platform?.Grown}, {floor.Platform?.Growing}, stands {Garden.StandsOn(floor)}, at {floor.LinkAt}");
        }
        Robot.Keys = 0;
        if (Tower.Part<Gifts>().IsOffering)
        {
            Robot.Keys = now % 40 == 0 ? (int)Buttons.A : 0;
            return;
        }
        bool hasty = Lab.Number("RUSH", 1) == 2;
        if (!hasty && !floor.Record.Notes.ContainsKey(Gifts.Chosen) || now < (hasty ? 5 : 420) || Tower.Riding)
        {
            return;
        }
        if (floor.Number / 10 % 2 == 1)
        {
            var (x, y) = Garden.LiftAt(floor);
            if (now % 60 == 5)
            {
                (x, y) = Garden.StandsOn(floor) ? (x + 8, y + 12) : (now % 120 < 60 ? 248 : 170, 392);   // (no hedge grows where he stands)
                Put(floor, x, y);
            }
            Robot.Keys = now % (hasty ? 6 : 30) == 2 ? (int)Buttons.A : 0;
        }
        else
        {
            if (now % 200 == (hasty ? 5 : 20))
            {
                Put(floor, floor.Storey.Up.X * 8 + 8, floor.Storey.Up.Y * 8 + 60);
            }
            Robot.Keys = (int)Buttons.Up;
        }
    }

    private static void Put(Floor floor, int x, int y) => (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(x), floor.ToWorldY(y));

    // the real questions, each asked as the chest, the seller and the cards ask them
    private void Print()
    {
        var gifts = Tower.Part<Gifts>();
        const BindingFlags own = BindingFlags.Instance | BindingFlags.NonPublic;
        var cards = typeof(Gifts).GetField("_cards", own);
        var close = typeof(Gifts).GetMethod("Close", own | BindingFlags.Public);
        Tower.Say($"WHO {Tower.Climb.Name}: gifts {string.Join(",", Tower.Climb.Gifts)}, day {DayTower.Of(Tower.Climb)}, blue {Tower.Context.Settings.Get("keep.blue", "")}, people {Tower.Context.Settings.Get("keep.people", "")}");
        Tower.Say($"DAY seed {Tower.Climb.Seed}, haggles {Captives.Haggles}, freed {Captives.Freed}");
        // the days in a row: 27, 28, 28 again, 30, 31 December, 1 January, an old one, one with help
        var keep = typeof(DayTower).GetMethod("Keep", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var (day, high, helped) in new[] { (20271227, 12, false), (20271228, 40, false), (20271228, 15, false), (20271230, 8, false), (20271231, 9, false), (20280101, 44, true), (20271220, 50, false), (20280102, 3, false) })
        {
            keep.Invoke(null, [new Climb { Highest = high, Helped = helped }, day, true]);
            Tower.Say($"ROW {day} floor {high}{(helped ? " with help" : "")}: {DayTower.Asked(day)} | best of the day {DayTower.BestOn(day)}, next day: {DayTower.InARow(day + 1)}");
        }
        string longest = "Today floor 88, best 88, 128 days in a row";
        Tower.Say($"WIDE {longest}: {Letters.Picture(longest).Width} of 244");
        var line = new List<string>();
        for (int f = 1; f < 100; f++)
        {
            if (Treasures.Of(Tower[f]) is { } find)
            {
                line.Add(f + " " + find.Name);
            }
        }
        Tower.Say("DAY finds: " + string.Join(", ", line));
        foreach (bool bought in new[] { false, true })
        {
            line.Clear();
            for (int f = 5; f < 100; f += 5)
            {
                gifts.OfferHere(Tower[f], bought);
                line.Add(f + " " + string.Join("/", ((Gifts.Card[])cards.GetValue(gifts) ?? []).Select(c => c.Id)));
                close.Invoke(gifts, null);
                if (bought)
                {
                    DayTower.Took(true);
                }
            }
            Tower.Say($"DAY cards {(bought ? "bought" : "given")}: " + string.Join(", ", line));
        }
        line.Clear();
        for (int f = 10; f < 100; f += 10)
        {
            for (int k = 0; k < 3; k++)
            {
                for (int n = 0; n < 4 && Wares.At(Tower[f], k) is { } ware; n++)
                {
                    line.Add($"{f}.{k} {ware.What} {ware.Price}");
                    Wares.Sell(Tower[f], k);
                }
            }
        }
        Tower.Say("DAY shop: " + string.Join(", ", line));
        Tower.Say("DAY drops: " + string.Join(", ", Enumerable.Range(1, 99).Select(f => f + " " + string.Join("/", Enumerable.Range(0, 3).Select(_ => DayTower.Drop(Tower[f]))))));
        Tower.Say("DAY blue: " + string.Join(", ", new[] { 24, 44, 64, 84 }.Select(f => f + " " + Keepsakes.Find(Tower[f])?.Name)));
    }
}
