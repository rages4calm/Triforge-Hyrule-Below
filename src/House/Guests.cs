using Triforge.Api;

namespace HyruleBelow;

/// Who comes on a day. The same day of the same house has the same guests, however often that morning is begun again.
internal static class Guests
{
    private static readonly string[] s_names =
    [
        "Berta", "Old Pim", "Tilda", "Mr. Crumb", "Olwin", "Mrs. Fenn", "Rusk", "Hobart", "Lune", "Agatha", "Dr. Bell", "Nils", "Wanda", "Ferris", "Mr. Plum", "Ottilie", "Bram", "Cousin Ed",
        "Sir Loin", "Petra", "Gus", "Aunt Vera", "Milo", "Mr. Nod", "Hedda", "Jasper", "Rosalind", "Uncle Bo", "Pippa", "Mr. Gray", "Tobias", "Lady Moss", "Kit", "Ignatz", "Marta", "Young Pim",
        "Cleo", "Mr. Ash", "Dora", "Finn", "Mrs. Oak", "Waldo", "Zelma", "Basil", "Greta", "Mr. Still", "Nora", "Rufus",
    ];

    private static readonly string[] s_pupils = ["Bo", "Ida", "Tim", "Little Oak", "Flo", "Max", "Lotte", "Ben", "Wim", "Ella", "Small Ed", "Pia"];

    public const string Furst = "H. Furst";

    // what each of them wears: two of one tour never wear the same
    private static PlayerColor ColorOf(TemperKind kind) => kind switch
    {
        TemperKind.Tourist => PlayerColor.Gold, TemperKind.Hero => PlayerColor.Red, TemperKind.Hurried => PlayerColor.White, TemperKind.Collector => PlayerColor.Teal,
        TemperKind.Scholar => PlayerColor.Purple, TemperKind.Unlucky => PlayerColor.Blue, TemperKind.Critic => PlayerColor.Pink, _ => PlayerColor.Green,
    };

    public static List<Visit> Of(ulong seed, House house, int floors, int crowd = -1)
    {
        var dice = new Rng(seed, 900 + house.Day, Rng.Purpose("guests"));
        int count = crowd >= 0 ? crowd : Events.Crowd(house, floors), most = HouseBooks.Most(house.Day, house.Said, floors);
        var all = new List<Visit>();
        var names = new HashSet<string>();
        for (int tour = 0; all.Count < count; tour++)
        {
            // (the very first guest comes alone: then there is one to look at)
            bool school = house.Today == Happening.School && tour < 2;
            int together = school ? 4 : tour == 0 && house.Day == 1 ? 1 : dice.Range(1, most);
            var colors = new HashSet<PlayerColor>();
            for (int k = 0; k < together && all.Count < count; k++)
            {
                // (the class: a teacher, and seven who are not)
                bool boss = k == 0 && tour == 0;
                var kind = school ? boss ? TemperKind.Scholar : TemperKind.Pupil : KindOf(house, dice, boss);
                string name;
                do
                {
                    name = kind == TemperKind.Pupil ? dice.Of(s_pupils) : school ? "Miss Ink" : dice.Of(s_names);
                }
                while (!names.Add(name));
                if (house.IsWon && boss && !school && house.Day % 5 == 0)
                {
                    (name, kind) = (Furst, TemperKind.Hurried);   // (she wants to see what he does with her house)
                }
                var color = ColorOf(kind);
                while (!colors.Add(color))
                {
                    color = (PlayerColor)(((int)color + 1) % 8);
                }
                var temper = Temper.Of(kind);
                int rich = Math.Max(0, house.Said - 300) / 4;
                all.Add(new Visit(kind) { Name = name, Color = (int)color, Purse = dice.Range(temper.Purse.From, temper.Purse.To) * (100 + rich) / 100, Hearts = temper.Hearts * 8, Tour = tour });
            }
        }
        return all;
    }

    private static TemperKind KindOf(House house, Rng dice, bool first)
    {
        if (first && house.Day == 1)
        {
            return TemperKind.Tourist;   // (he stops and looks: so does the landlord)
        }
        int roll = dice.Below(100);
        if (house.Day % 4 == 0 && first)
        {
            return TemperKind.Critic;
        }
        return roll switch { < 22 => TemperKind.Tourist, < 40 => TemperKind.Hero, < 52 => TemperKind.Hurried, < 64 => TemperKind.Collector, < 75 => TemperKind.Scholar, < 88 => TemperKind.Unlucky, < 92 => TemperKind.Critic, _ => TemperKind.Reader };
    }
}
