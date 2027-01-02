namespace HyruleBelow;

// The world around the house: what he may build, and Hortensia across the lawn.
internal sealed partial class Landlord
{
    private string _hortensia;

    // what is on sale only later, and from how many hundredths of a star on
    private static int StarsFor(BuildItem item) => item.Group switch
    {
        BuildGroup.Machine => item.Machine switch { Trick.Crumble => 0, Trick.Blocks => 300, Trick.Star => 320, Trick.Belts => 340, Trick.Ice => 350, _ => 370 },
        _ when item.Thing == Thing.Captain => 380,
        _ when item.Thing == Thing.Boss => 420,
        _ when item.Thing == Thing.Bed => 310,
        _ when item.Thing == Thing.Jukebox => 330,
        _ when item.Look is > 3 => 300 + item.Look.Value * 12,
        _ => 0,
    };

    private static string Refuses(BuildItem item, int floors)
    {
        if (item == BuildItems.AnotherFloor)
        {
            return floors < House.Room ? null : House.Room >= Blueprint.MostFloors ? "That is as high as the town allows." : $"The town allows {House.Room} floors. Nice guests, more floors.";
        }
        int from = StarsFor(item);
        return Math.Max(House.Notes.GetValueOrDefault("best"), House.Said) < from ? $"From {from / 100}.{from / 10 % 10} stars on" : null;
    }

    private void Rivals()
    {
        var house = House;
        house.Notes["best.was"] = Math.Max(300, house.Notes.GetValueOrDefault("best"));
        house.Notes["best"] = Math.Max(house.Notes.GetValueOrDefault("best"), house.Said);
        var dice = new Rng(Tower.Climb.Seed, 2000 + house.Day, Rng.Purpose("hortensia"));
        house.Rival = Math.Clamp(house.Rival + dice.Range(-14, 16), 220, 470);
        if (house.IsWon)
        {
            _hortensia = dice.Of(["The annex did well today. Nobody leaned on it.", "The annex lost a floor in the wind. We have taped it on again.", "Somebody ate a piece of the annex. He says it was dry."]);
            return;
        }
        bool ahead = house.Said > house.Rival;
        string[] lines = ahead ? ["She looks over at us a lot.", "She painted her door in our colour.", "She says our lawn is hers. It is not."] : ["She has new curtains.", "She waves. It is not a friendly wave.", "There is a queue. She put it there herself."];
        _hortensia = $"Hortensia's house: {Stars(house.Rival)} stars. {dice.Of(lines)}";
    }
}
