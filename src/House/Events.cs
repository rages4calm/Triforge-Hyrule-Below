namespace HyruleBelow;

/// What is special about a day. (In this order in the saved climbs: new ones at the end.)
internal enum Happening { None, Rain, Coupons, School, Audit, Strike }

/// The days on which something happens: which, what Gerald says of it, what the landlord can answer, and what that costs.
/// No game types and nothing kept (House.Today, House.Answer): the lab plays years with it.
internal static class Events
{
    /// Every third day there is something: each of them once in this order, then as it comes, but never the same twice.
    public static Happening Of(ulong seed, House house, int day, int wages)
    {
        if (day < 3 || day % 3 != 0)
        {
            return Happening.None;
        }
        var what = day <= 15 ? (Happening)(day / 3) : Roll(seed, day);
        if (day > 18 && what == Roll(seed, day - 3))
        {
            what = (Happening)((int)what % 5 + 1);
        }
        // (nobody audits an empty till, and nobody strikes where nobody works)
        return what == Happening.Audit && house.Till < 250 || what == Happening.Strike && wages < 20 ? Happening.School : what;
    }

    private static Happening Roll(ulong seed, int day) => (Happening)(1 + new Rng(seed, 3000 + day, Rng.Purpose("events")).Below(5));

    /// Said the evening before.
    public static string Warning(Happening what) => what switch
    {
        Happening.Rain => "Tomorrow it rains. People like a roof when it rains. We have one.",
        Happening.Coupons => "Hortensia is printing coupons. I hear the machine.",
        Happening.School => "A school class comes tomorrow. I have tied down the plants.",
        Happening.Audit => "Exact Change audits us tomorrow. He counts everything. Also me.",
        Happening.Strike => "The Cleaning Staff wants to talk about wages. All of them want to. Tomorrow.",
        _ => null,
    };

    /// Said in the morning.
    public static string Morning(Happening what) => what switch
    {
        Happening.Rain => "Rain. I put out umbrellas. What do we ask for one?",
        Happening.Coupons => "She gives out coupons. I have one. I did not want it.",
        Happening.School => "There are eight of them. They are small. They are fast.",
        Happening.Audit => "He wants to see the books. We have two kinds.",
        Happening.Strike => "They want a quarter more, for a week. Or they stay in the canteen today.",
        _ => null,
    };

    public static string Question(Happening what) => what switch
    {
        Happening.Rain => "Umbrellas", Happening.Coupons => "Her coupons", Happening.School => "The class", Happening.Audit => "The audit", Happening.Strike => "The staff", _ => null,
    };

    public static string[] Answers(Happening what) => what switch
    {
        Happening.Rain => ["lend them", "sell them"], Happening.Coupons => ["let her", "half price here"], Happening.School => ["half price", "full price"],
        Happening.Audit => ["the real books", "the other books"], Happening.Strike => ["pay a quarter more", "let them strike"], _ => [],
    };

    /// So many come today.
    public static int Crowd(House house, int floors)
    {
        int crowd = HouseBooks.Crowd(house.Day, house.Said, floors, house.Today == Happening.Coupons && house.Answer == 1 ? house.Door / 2 : house.Door);
        return house.Today switch
        {
            Happening.Rain => Math.Min(12, crowd + 2 + crowd / 4),
            // (who likes this house better than hers is not bought with paper)
            Happening.Coupons when house.Answer == 0 => Math.Max(1, crowd - (int)MathF.Ceiling(crowd * Math.Clamp(.45f + (house.Rival - house.Said) / 400f, .2f, .75f))),
            Happening.School => 8 + Math.Max(0, crowd - 4) / 2,
            _ => crowd,
        };
    }

    /// What this one pays at the door.
    public static int DoorOf(House house, TemperKind kind) => house.Today switch
    {
        Happening.Coupons when house.Answer == 1 => house.Door / 2,
        Happening.School when house.Answer == 0 && kind == TemperKind.Pupil => house.Door / 2,
        _ => house.Door,
    };

    public const int Umbrella = 4;

    /// The staff's wages today. (Until: the last day of the rise.)
    public static int Wages(House house, int wages) =>
        house.Today == Happening.Strike && house.Answer == 1 ? 0 : house.Notes.GetValueOrDefault("rise") >= house.Day ? wages + (wages + 3) / 4 : wages;

    /// A strike: the same house, and nobody is at work in it. Doors that wait for somebody's defeat are open.
    public static Blueprint Empty(Blueprint blue)
    {
        var empty = blue.Copy();
        foreach (var floor in empty.Floors)
        {
            floor.Things.RemoveAll(t => t.What is Thing.Foe or Thing.Captain or Thing.Boss);
            if (floor.Goal is Goal.Foes or Goal.Captain or Goal.Boss)
            {
                floor.Goal = Goal.Open;
            }
        }
        return empty;
    }

    /// What Exact Change takes along. He is easier on a house with one of his family in it.
    public static (int Takes, string Says) Audit(ulong seed, House house, bool family)
    {
        int real = Math.Max(0, house.Till - 100) * (family ? 4 : 8) / 100;
        if (house.Answer == 0)
        {
            return (real, family ? "He talked to our machine for an hour. Then he was nice." : "The books were right. He was sad about it.");
        }
        return new Rng(seed, 3500 + house.Day, Rng.Purpose("audit")).Chance(45) ? (Math.Max(20, house.Till * 22 / 100), "He found the real books. Behind the other books.") : (0, "He read the other books. He cried a little. He laughed twice.");
    }
}
