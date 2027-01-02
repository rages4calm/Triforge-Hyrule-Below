using Triforge.Api;

namespace HyruleBelow;

// The days on which something happens (House/Events.cs has the rules): the rain, the coupons, the class, the audit, the strike;
// and the day she sells.
internal sealed partial class Landlord
{
    private WeatherKind? _skyWas;   // the world's own weather, while it rains for us

    // a new morning: what kind of day is it?
    private static void Comes()
    {
        var house = House;
        house.Today = Events.Of(Tower.Climb.Seed, house, house.Day, BuildItems.WageOf(Tower.Blue));
        house.Answer = 0;
        Tower.Say($"HOUSE: day {house.Day} brings {house.Today}");
    }

    private void Sky()
    {
        bool rains = _phase is not (Phase.None or Phase.Evening) && House.Today == Happening.Rain;
        if (rains && _skyWas == null)
        {
            _skyWas = Game.Weather.Kind;
            Game.Weather.Kind = WeatherKind.Rain;
        }
        else if (!rains)
        {
            SkyBack();
        }
    }

    private void SkyBack()
    {
        if (_skyWas is { } was)
        {
            (_skyWas, Game.Weather.Kind) = (null, was);
        }
    }

    // the doors open: what he answered counts from now on
    private void BeginEvent()
    {
        var house = House;
        if (house.Today == Happening.Strike)
        {
            if (house.Answer == 0)
            {
                house.Notes["rise"] = house.Day + 6;
            }
            else
            {
                _guests.ForEach(v => v.Strikes = true);
            }
        }
    }

    // he is at the door, and it rains
    private void Umbrella(Visit who)
    {
        if (House.Today != Happening.Rain)
        {
            return;
        }
        who.Umbrella = House.Answer + 1;
        if (House.Answer == 0)
        {
            Other("Umbrellas (none came back)", -1);
            House.Till--;
        }
        else if (who.Pays(Events.Umbrella))
        {
            Other("Umbrellas", Events.Umbrella);
            Gets(who, Events.Umbrella);
        }
    }

    private void Other(string what, int rupees) => _night.Others[what] = _night.Others.GetValueOrDefault(what) + rupees;

    // the evening: the auditor, the neighbour, and whether that was the day
    private void EndEvent(int floors)
    {
        var house = House;
        _said = null;
        if (house.IsWon)
        {
            int annex = 30 + floors * 3;
            Other("The annex", annex);
            Earn(annex);
        }
        switch (house.Today)
        {
            case Happening.Audit:
                bool family = Tower.Blue.Floors.Exists(f => f.Things.Exists(t => t.What == Thing.Vending));
                var (takes, says) = Events.Audit(Tower.Climb.Seed, house, family);
                Other("Exact Change", -takes);
                house.Till -= takes;
                _said = says;
                break;
            case Happening.Coupons:
                house.Rival = Math.Clamp(house.Rival + (house.Answer == 0 ? 12 : -10), 220, 470);
                _said = house.Answer == 0 ? "Some of them went over to her. I waved. They had coupons in both hands." : "Half price. She was so angry that she fell off her balcony. She says she jumped.";
                break;
            case Happening.Strike:
                _said = house.Answer == 0 ? "They took the money and bit everybody twice as politely." : "Nobody worked today. I sat with them. We sang.";
                break;
            case Happening.School:
                _said = "I counted them at the door. Eight in, nine out. I don't ask.";
                break;
            case Happening.Rain:
                _said = house.Answer == 0 ? "All umbrellas are gone. The rain is still here." : "We sold every umbrella. It is a roof, they said. Yes. With a door.";
                break;
        }
        if (!house.IsWon && floors >= Blueprint.MostFloors && _open >= Blueprint.MostFloors && house.Said >= HouseBooks.Five)
        {
            house.Notes["won"] = house.Day;
            Tower.Say($"HOUSE: Hortensia sells on day {house.Day}");
        }
    }

    private string _said;   // Gerald's word about a day like this

    // ---- the last pages of an evening

    private ModImage TownSheet()
    {
        var house = House;
        var pad = Sheet("The town", $"Day {house.Day}");
        int y = 25;
        int best = house.Notes.GetValueOrDefault("best"), was = house.Notes.GetValueOrDefault("best.was", 300);
        Put($"Room for {house.Room} floors. You have {Tower.Blue.Floors.Count}.");
        var fresh = BuildItems.All.Where(i => StarsFor(i) is > 0 and var from && from > was && from <= best && i.Name is { Length: > 0 }).Select(i => i.Name).Distinct().ToList();
        if (fresh.Count > 0)
        {
            const int Most = 7;
            Put("New in the plans: " + string.Join(", ", fresh.Take(Most)) + (fresh.Count > Most ? $" and {fresh.Count - Most} more things." : "."), s_green);
        }
        else if (BuildItems.All.Where(i => StarsFor(i) > best).MinBy(StarsFor) is { } next)
        {
            Put($"{next.Name}: from {Stars(StarsFor(next))} stars on.");
        }
        y += 3;
        pad.Box(12, y, SheetWide - 24, 1, s_edge);
        y += 4;
        Put(_hortensia ?? "");
        if (!house.IsWon)
        {
            Put($"She sells when we have {Blueprint.MostFloors} floors and five stars. She said it laughing.");
        }
        else
        {
            Put($"Two houses, one broom. {house.Guests} guests so far.");
        }
        y += 3;
        pad.Box(12, y, SheetWide - 24, 1, s_edge);
        y += 6;
        var tomorrow = Events.Of(Tower.Climb.Seed, house, house.Day + 1, BuildItems.WageOf(Tower.Blue));
        string word = Events.Warning(tomorrow) ?? Nothing();
        if (GeraldArt.Him() is { } him)
        {
            pad.Put(him.Head, 12, y);
        }
        foreach (string row in GeraldArt.Rows(word, SheetWide - 50))
        {
            pad.Put(GeraldArt.Ink(row, s_violet), 32, y);
            y += 12;
        }
        return pad.Image();

        void Put(string text, uint? color = null)
        {
            foreach (string row in GeraldArt.Rows(text, SheetWide - 26))
            {
                pad.Put(GeraldArt.Ink(row, color ?? s_ink), 12, y);
                y += 12;
            }
        }

        string Nothing()
        {
            string[] lines = ["Nothing is planned for tomorrow. I have written that down.", "Tomorrow is a day. I checked.", "I will oil the door. People like it when it does not scream.", "Good night. I don't sleep. I stand in the cupboard."];
            return lines[house.Day % lines.Length];
        }
    }

    private static ModImage[] WonSheets()
    {
        string[] letter =
        [
            "To the landlord across the lawn.", "", "Twenty floors. Five stars. I counted both from my balcony. Twice. Then I went down and counted the stairs.",
            "I hereby sell you my house. I am the first who ever did. It has twenty-one floors. Eighteen of them are cardboard.",
            "You were good. I was first. Both can be true.",
        ];
        var pad = Sheet("A letter", "by hand, in a hurry");
        int y = 27;
        foreach (string part in letter)
        {
            foreach (string row in GeraldArt.Rows(part, SheetWide - 28))
            {
                pad.Put(GeraldArt.Ink(row), 14, y);
                y += 12;
            }
            y += 3;
        }
        var name = GeraldArt.Ink("Hortensia Furst", s_violet);
        pad.Put(name, SheetWide - 16 - name.Width, SheetHigh - 20);
        var house = House;
        var end = Sheet("The keys to both houses", $"Day {house.Day}");
        for (int k = 0; k < 5; k++)
        {
            end.Put(s_bigStar, SheetWide / 2 - 58 + k * 24, 34);
        }
        y = 66;
        foreach (var (what, much) in new (string, string)[] { ("Days", house.Day.ToString()), ("Guests", house.Guests.ToString()), ("Falls", house.Notes.GetValueOrDefault("falls").ToString()), ("Carried out", house.Notes.GetValueOrDefault("fainted").ToString()), ("Rupees in the till", house.Till.ToString()) })
        {
            var sum = GeraldArt.Ink(much, s_ink);
            end.Put(GeraldArt.Ink(what, s_ink), 40, y).Put(sum, SheetWide - 40 - sum.Width, y);
            y += 13;
        }
        y += 6;
        if (GeraldArt.Him() is { } him)
        {
            end.Put(him.Head, 14, y);
        }
        foreach (string row in GeraldArt.Rows("That is the end of it. Normally I would dust now. But tomorrow there are guests, in two houses. I will need a second broom.", SheetWide - 50))
        {
            end.Put(GeraldArt.Ink(row, s_violet), 34, y);
            y += 12;
        }
        return [pad.Image(), end.Image()];
    }

    private static readonly ModImage s_bigStar = MakeBigStar();

    private static ModImage MakeBigStar()
    {
        string[] rows = ["..........oo..........", ".........oggo.........", ".........oggo.........", "........oghggo........", "........oghggo........", ".......oghgggdo.......", "oooooooghgggggdooooooo", "oghhhhhhgggggggggggddo", ".oghhggggggggggggggdo.", "..oghggggggggggggddo..", "...ogggggggggggggdo...", "....oggggggggggddo....", ".....oggggggggddo.....", ".....oggggggggddo.....", "....oggggggggggddo....", "....oggggggggggddo....", "...oggggggddgggggdo...", "...oggggddoodgggddo...", "..ogggddoo..oodgddo...", "..oddoo.......ooddo...", "..ooo...........ooo..."];
        uint line = GardenArt.C(104, 56, 16), gold = GardenArt.C(240, 176, 48), light = GardenArt.C(255, 232, 144), deep = GardenArt.C(200, 120, 32);
        return new ModImage(22, rows.Length, [.. rows.SelectMany(r => r).Select(c => c switch { 'o' => line, 'g' => gold, 'h' => light, 'd' => deep, _ => 0u })]);
    }
}
