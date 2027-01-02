namespace HyruleBelow;

/// The pages of the palette.
internal enum BuildGroup { Floor, Ground, Machine, Foes, Things, House }

/// One thing that can be built, hired or chosen.
internal sealed class BuildItem
{
    /// Never changes: what is unlocked is kept under it.
    public string Key { get; init; }
    public string Name { get; init; }

    /// Once, in rupees: for one piece (a square of ground, a thing, a foe), or for the whole floor (an outline, a look, a goal).
    public int Price { get; init; }

    /// In rupees, each day.
    public int Wage { get; init; }

    public BuildGroup Group { get; init; }

    /// One dry line under the palette.
    public string Text { get; init; } = "";

    // what it is in a BlueFloor: just one of these
    public BlueShape? Shape { get; init; }
    public byte? Look { get; init; }
    public Goal? Goal { get; init; }
    public Ground? Ground { get; init; }
    public Thing Thing { get; init; }
    public byte Kind { get; init; }

    /// The machine it belongs to (a floor has room for one).
    public Trick Machine { get; init; }

    public override string ToString() => Key;
}

/// Everything there is to build, and what a floor costs.
internal static partial class BuildItems
{
    /// Null: no such thing.
    public static BuildItem Of(string key) => key == AnotherFloor.Key ? AnotherFloor : s_byKey.GetValueOrDefault(key ?? "");

    public static BuildItem Of(BlueShape shape) => Array.Find(All, i => i.Shape == shape);
    public static BuildItem OfLook(int look) => Array.Find(All, i => i.Look == look);
    public static BuildItem Of(Goal goal) => Array.Find(All, i => i.Goal == goal);
    public static BuildItem Of(Ground ground) => Array.Find(All, i => i.Ground == ground);
    public static BuildItem Of(BlueThing thing) => Array.Find(All, i => i.Thing == thing.What && thing.What != Thing.None && i.Kind == thing.Kind) ?? Array.Find(All, i => i.Thing == thing.What && thing.What != Thing.None);
    public static BuildItem OfWind => Of("machine.wind");

    /// A new floor on top: not in the palette, but it has its price, and the job may refuse it.
    public static readonly BuildItem AnotherFloor = new() { Key = "floor.new", Name = "Another floor", Price = 100, Group = BuildGroup.Floor, Text = "More house, more stairs." };

    /// What is in a chest: BlueThing.Kind is the place in this list.
    public static readonly string[] Chests = ["rupees5", "rupees20", "rupees50", "heart", "supplies"];

    /// What is on a sign: BlueThing.Kind is the place in this list. New ones only at the end.
    public static readonly string[] Signs =
    [
        "No running. Falling is allowed.", "Mind the step. There is none.", "Free view. Jumping costs extra.", "Lost property: one floor down.", "The stairs are that way. Or were.",
        "Please do not feed the foes.", "Staff only. You look like staff.", "Smile. Somebody is watching.", "Almost there. This sign is on every floor.", "Ring for service. There is no bell.",
        "Wet floor. Also: no floor.", "Turn back? Now?", "He who reads this stands still.", "Best floor in the house. Ask the floor.",
    ];

    public static readonly BuildItem[] All = Make().ToArray();   // (after the lists above: it is made from them)

    private static readonly Dictionary<string, BuildItem> s_byKey = All.ToDictionary(i => i.Key);

    /// How many kinds of a thing there are.
    public static int KindsOf(Thing thing) => thing switch
    {
        Thing.Foe => BlueFoes.All.Length,
        Thing.Captain => BlueBosses.Captains.Length,
        Thing.Boss => BlueBosses.Bosses.Length,
        Thing.Chest => Chests.Length,
        Thing.Sign => Signs.Length,
        _ => 1,
    };

    /// All that stands on this floor, each piece of it. (The bare floor is free.)
    public static IEnumerable<BuildItem> On(BlueFloor floor)
    {
        yield return Of(floor.Shape);
        yield return OfLook(floor.Look);
        if (Of(floor.Goal) is { } goal)
        {
            yield return goal;
        }
        if (floor.Machine == Trick.Edge)
        {
            yield return OfWind;
        }
        foreach (var ground in floor.Squares)
        {
            if (ground != Ground.Floor && Of(ground) is { } item)
            {
                yield return item;
            }
        }
        foreach (var thing in floor.Things)
        {
            if (Of(thing) is { } item)
            {
                yield return item;
            }
        }
    }

    public static int PriceOf(BlueFloor floor) => On(floor).Sum(i => i.Price);

    /// Each day.
    public static int WageOf(BlueFloor floor) => On(floor).Sum(i => i.Wage);
    public static int WageOf(Blueprint tower) => tower.Floors.Sum(WageOf);

    private static IEnumerable<BuildItem> Make()
    {
        BuildItem Shape(BlueShape shape, string name, int price, string text) => new() { Key = "shape." + shape, Name = name, Price = price, Text = text, Group = BuildGroup.Floor, Shape = shape };
        yield return Shape(BlueShape.Hall, "Hall", 0, "Four walls. It has worked before.");
        yield return Shape(BlueShape.Octagon, "Octagon", 60, "Nobody stands in a corner here.");
        yield return Shape(BlueShape.Twin, "Two halls", 80, "One door between them. Choose its guard well.");
        yield return Shape(BlueShape.Cross, "Cross", 80, "Four arms and a middle.");
        yield return Shape(BlueShape.Ring, "Ring", 80, "Once around the shaft. There is no other way.");
        yield return Shape(BlueShape.Platform, "Platform", 120, "No walls. The view is included.");

        string[] looks = ["Castle", "Eastern", "Hera", "Bones", "Desert", "Dark", "Thieves", "Ice house", "Lava", "Ganon's"];
        for (int k = 0; k < looks.Length; k++)
        {
            yield return new() { Key = "look." + k, Name = looks[k], Price = k == 0 ? 0 : 30, Group = BuildGroup.Floor, Look = (byte)k, Text = "Walls, floor and music of this house." };
        }

        BuildItem Goal(Goal goal, string key, string name, int price, string text) => new() { Key = "goal." + key, Name = name, Price = price, Group = BuildGroup.Floor, Goal = goal, Text = text };
        yield return Goal(HyruleBelow.Goal.Open, "open", "Open", 0, "The stairs are open. Generous.");
        yield return Goal(HyruleBelow.Goal.Foes, "foes", "Beat them all", 20, "The stairs open when nobody is left.");
        yield return Goal(HyruleBelow.Goal.Switch, "plates", "Plates", 20, "One plate: stand on it. Two: be quick.");
        yield return Goal(HyruleBelow.Goal.Lamps, "lamps", "Light them all", 20, "All lamps have to burn at once.");
        yield return Goal(HyruleBelow.Goal.Key, "key", "Find the key", 20, "On the floor, or somebody has it on him.");

        BuildItem Ground(Ground ground, string key, string name, int price, string text, Trick machine = Trick.None) =>
            new() { Key = "ground." + key, Name = name, Price = price, Text = text, Ground = ground, Machine = machine, Group = machine == Trick.None ? BuildGroup.Ground : BuildGroup.Machine };
        yield return Ground(HyruleBelow.Ground.Floor, "floor", "Floor", 0, "Plain and honest.");
        yield return Ground(HyruleBelow.Ground.Hole, "hole", "Hole", 4, "The way down. Everybody finds it.");
        yield return Ground(HyruleBelow.Ground.Grass, "grass", "Grass", 3, "Does nothing. Visitors like it.");
        yield return Ground(HyruleBelow.Ground.Brittle, "brittle", "Crumbling stone", 8, "Holds for a moment. Then it remembers.", Trick.Crumble);
        yield return Ground(HyruleBelow.Ground.StarFloor, "star", "Star floor", 8, "There, until somebody steps on the star.", Trick.Star);
        yield return Ground(HyruleBelow.Ground.StarSky, "sky", "Star sky", 8, "Not there, until somebody steps on the star.", Trick.Star);
        yield return Ground(HyruleBelow.Ground.BeltNorth, "belt.n", "Belt, up", 10, "Takes everybody along. It does not ask.", Trick.Belts);
        yield return Ground(HyruleBelow.Ground.BeltSouth, "belt.s", "Belt, down", 10, "Takes everybody along. It does not ask.", Trick.Belts);
        yield return Ground(HyruleBelow.Ground.BeltWest, "belt.w", "Belt, left", 10, "Takes everybody along. It does not ask.", Trick.Belts);
        yield return Ground(HyruleBelow.Ground.BeltEast, "belt.e", "Belt, right", 10, "Takes everybody along. It does not ask.", Trick.Belts);
        yield return Ground(HyruleBelow.Ground.Ice, "ice", "Ice", 6, "Starting is easy.", Trick.Ice);
        yield return Ground(HyruleBelow.Ground.BlockRed, "block.red", "Orange block", 8, "Up at first. The orb lowers it.", Trick.Blocks);
        yield return Ground(HyruleBelow.Ground.BlockBlue, "block.blue", "Blue block", 8, "Down at first. The orb lifts it.", Trick.Blocks);
        yield return new() { Key = "machine.wind", Name = "Wind", Price = 120, Group = BuildGroup.Machine, Machine = Trick.Edge, Text = "Only on a platform. It blows in turns." };

        for (int k = 0; k < BlueFoes.All.Length; k++)
        {
            var foe = BlueFoes.All[k];
            yield return new()
            {
                Key = "foe." + foe.Id, Name = foe.Name, Price = 10 + foe.Danger * 8, Wage = foe.Role == FoeRole.Trap ? 1 : 1 + foe.Danger, Group = BuildGroup.Foes, Thing = Thing.Foe, Kind = (byte)k,
                Text = foe.Role switch { FoeRole.Small => "Small. One blow.", FoeRole.Soldier => "Walks up to them and strikes.", FoeRole.Shooter => "Shoots.", FoeRole.Flyer => "Holes do not stop it.", FoeRole.Big => "Big, and has a heavy hand.", _ => "Cannot be beaten. Only avoided." },
            };
        }
        string[] captains = ["Iron Ball", "Archer Captain", "Strong Hinox", "Lantern Poes", "Hinox of the Edge", "The Two Knights", "The Thief", "The Ice Guard", "Two You Know"];
        for (int k = 0; k < captains.Length; k++)
        {
            yield return new() { Key = "captain." + BlueBosses.Captains[k], Name = captains[k], Price = 240 + 30 * k, Wage = 12 + k, Group = BuildGroup.Foes, Thing = Thing.Captain, Kind = (byte)k, Text = "Brings his own platform. Opens the stairs." };
        }
        // (the nine with a personnel file, in the order of their floors)
        string[] duties = ["Front desk. Number 1 is being served.", "Sells drinks. Gives no change.", "Cleans. Everything.", "Writes about you. Counts threefold.", "Runs the kindergarten. Do not touch an egg.",
            "Second warning.", "Ballroom, seventies.", "Kitchen. Does not take complaints.", "Bookkeeping. Has read it all."];
        foreach (var fight in Boss.OurOwn)
        {
            int at = Array.IndexOf(BlueBosses.Bosses, fight.Floors[0]);
            if (at >= 0)
            {
                yield return new() { Key = "boss." + fight.Floors[0], Name = fight.Name, Price = 700 + 60 * at, Wage = 40 + 4 * at, Group = BuildGroup.Foes, Thing = Thing.Boss, Kind = (byte)at, Text = duties[at] };
            }
        }

        BuildItem Thing_(Thing thing, string key, string name, int price, string text, BuildGroup group = BuildGroup.Things, int wage = 0, byte kind = 0, Trick machine = Trick.None) =>
            new() { Key = "thing." + key, Name = name, Price = price, Wage = wage, Text = text, Group = group, Thing = thing, Kind = kind, Machine = machine };
        yield return Thing_(Thing.Pot, "pot", "Pot", 4, "Somebody will break it.");
        yield return Thing_(Thing.Bush, "bush", "Bush", 4, "Clipped every Friday.");
        yield return Thing_(Thing.Stone, "stone", "Stone", 6, "Stays where it is. Keeps the wind off.");
        yield return Thing_(Thing.Torch, "torch", "Torch", 8, "Burns from the beginning.");
        yield return Thing_(Thing.Lamp, "lamp", "Lamp", 20, "Has to be lit: for the goal Light them all.");
        yield return Thing_(Thing.Plate, "plate", "Plate", 30, "For the goal Plates.");
        yield return Thing_(Thing.Key, "key", "Key", 30, "Lies here. Beside a foe, that one carries it.");
        string[] chests = ["Chest, 5", "Chest, 20", "Chest, 50", "Chest, heart", "Chest, supplies"];
        int[] inside = [15, 30, 60, 40, 40];
        for (int k = 0; k < chests.Length; k++)
        {
            yield return Thing_(Thing.Chest, "chest." + Chests[k], chests[k], inside[k], k < 3 ? "Rupees. Your rupees." : "Somebody will be grateful.", kind: (byte)k);
        }
        yield return Thing_(Thing.Star, "star", "Star", 30, "Star floor and star sky change places.", BuildGroup.Machine, machine: Trick.Star);
        yield return Thing_(Thing.Orb, "orb", "Orb", 30, "Orange and blue blocks change places.", BuildGroup.Machine, machine: Trick.Blocks);
        yield return Thing_(Thing.Vending, "vending", "Vending machine", 120, "Visitors pay. Sometimes it does too.", BuildGroup.House);
        yield return Thing_(Thing.Bed, "bed", "Bed", 90, "By the night, or by the minute.", BuildGroup.House);
        yield return Thing_(Thing.Gerald, "gerald", "Gerald", 60, "He brings his own table. He takes his share.", BuildGroup.House, wage: 8);
        yield return Thing_(Thing.Bench, "bench", "Bench", 25, "Free to sit on. That is the trick.", BuildGroup.House);
        yield return Thing_(Thing.Plant, "plant", "Plant", 15, "Real. Almost.", BuildGroup.House);
        yield return Thing_(Thing.Sign, "sign", "Sign", 10, "People read it afterwards.", BuildGroup.House);
        yield return Thing_(Thing.Jukebox, "jukebox", "Jukebox", 110, "Three rupees a song. Everybody hears it.", BuildGroup.House);
    }
}
