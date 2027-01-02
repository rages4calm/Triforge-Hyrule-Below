namespace HyruleBelow;

/// What kind of guest climbs there. (In this order in the saved climbs: new ones at the end.)
internal enum TemperKind { Tourist, Hero, Hurried, Collector, Scholar, Unlucky, Critic, Reader, Pupil }

/// How a guest plays: numbers only, what he does with them is in Brain.
internal sealed class Temper
{
    public TemperKind Kind { get; init; }

    /// What the landlord reads beside the name.
    public string Name { get; init; }

    /// Frames until he notices something new, and how often he thinks again about where to go.
    public int React { get; init; } = 10;

    /// 0: seeks no fight and keeps away; 1: beats everybody on the floor before he does anything else.
    public float Courage { get; init; } = .5f;

    /// 1: steps out of every shot he can; 0: into it.
    public float Skill { get; init; } = .6f;

    /// How wide a way he makes round a hole: 0 none.
    public float Care { get; init; } = 1;

    /// How often he stops for a look (once in so many frames, about), and for how long.
    public int Stops { get; init; } = 900;
    public int Looks { get; init; } = 40;

    /// Percent of the chests and the pots he goes for.
    public int Chests { get; init; } = 70;
    public int Pots { get; init; } = 10;

    /// Frames without getting any further until he has had enough.
    public int Patience { get; init; } = 3000;

    /// Percent of the riddles' answers he finds at once; else he looks at it for a while first.
    public int Wits { get; init; } = 60;

    /// Hearts at the door, and the level he says he has (the floor's own plus this).
    public int Hearts { get; init; } = 4;
    public int Level { get; init; }

    /// Rupees in his purse: from, to.
    public (int From, int To) Purse { get; init; } = (60, 140);

    /// What he wears (his tunic, 0xAABBGGRR).
    public uint Color { get; init; } = 0xff58a830;

    /// His review counts so many times.
    public int Weight { get; init; } = 1;

    private static readonly Temper[] s_all =
    [
        new() { Kind = TemperKind.Tourist, Name = "tourist", React = 22, Courage = .25f, Skill = .35f, Care = 1.5f, Stops = 420, Looks = 110, Chests = 60, Pots = 8, Patience = 4200, Wits = 40, Hearts = 4, Purse = (80, 200), Color = 0xff30b8e8 },
        new() { Kind = TemperKind.Hero, Name = "hero", React = 5, Courage = 1, Skill = .95f, Care = 1, Stops = 1500, Looks = 24, Chests = 80, Pots = 10, Patience = 3600, Wits = 55, Hearts = 5, Purse = (40, 110), Color = 0xff3038d0 },
        new() { Kind = TemperKind.Hurried, Name = "in a hurry", React = 8, Courage = .1f, Skill = .7f, Care = .7f, Stops = 4000, Looks = 8, Chests = 0, Pots = 0, Patience = 1700, Wits = 50, Hearts = 4, Purse = (90, 190), Color = 0xff707070 },
        new() { Kind = TemperKind.Collector, Name = "collector", React = 10, Courage = .5f, Skill = .6f, Care = 1, Stops = 1300, Looks = 30, Chests = 100, Pots = 100, Patience = 3600, Wits = 60, Hearts = 4, Purse = (30, 90), Color = 0xff20a0f0 },
        new() { Kind = TemperKind.Scholar, Name = "scholar", React = 12, Courage = .3f, Skill = .55f, Care = 1.3f, Stops = 800, Looks = 60, Chests = 40, Pots = 0, Patience = 5400, Wits = 100, Hearts = 4, Purse = (70, 160), Color = 0xffc05888 },
        new() { Kind = TemperKind.Unlucky, Name = "unlucky", React = 20, Courage = .5f, Skill = .15f, Care = 0, Stops = 1100, Looks = 36, Chests = 70, Pots = 30, Patience = 3800, Wits = 30, Hearts = 4, Purse = (60, 150), Color = 0xff8ab0a0 },
        new() { Kind = TemperKind.Critic, Name = "critic", React = 11, Courage = .45f, Skill = .65f, Care = 1.3f, Stops = 360, Looks = 70, Chests = 50, Pots = 4, Patience = 2800, Wits = 70, Hearts = 4, Purse = (100, 180), Color = 0xff302828, Weight = 3 },
        new() { Kind = TemperKind.Reader, Name = "read about it", React = 15, Courage = .45f, Skill = .5f, Care = 1, Stops = 700, Looks = 50, Chests = 75, Pots = 15, Patience = 3600, Wits = 80, Hearts = 4, Purse = (60, 150), Color = 0xffd8a050 },
        new() { Kind = TemperKind.Pupil, Name = "pupil", React = 7, Courage = .7f, Skill = .4f, Care = .1f, Stops = 700, Looks = 26, Chests = 90, Pots = 70, Patience = 2600, Wits = 45, Hearts = 4, Purse = (40, 90), Color = 0xff58a830 },
    ];

    public static Temper Of(TemperKind kind) => s_all[(int)kind];

    public static IReadOnlyList<Temper> All => s_all;
}
