namespace HyruleBelow;

/// What a landlord has, as it is saved in his climb (Climb.House; the floors themselves are Climb.Blue). Plain values only.
internal sealed class House
{
    /// The day that is about to begin.
    public int Day { get; set; } = 1;

    /// His rupees.
    public int Till { get; set; } = HouseBooks.Begins;

    /// What everybody pays at the door.
    public int Door { get; set; } = 10;

    /// What people say of it, in hundredths of a star: each new review moves it a little.
    public int Said { get; set; } = 300;

    /// All who were ever here, and how many of them wrote something.
    public int Guests { get; set; }
    public int Reviews { get; set; }

    /// The most floors he has room for: it only grows.
    public int Room { get; set; } = 3;

    /// What the last evening's reviews said, and its sums.
    public List<Told> Book { get; set; } = new();
    public Night Last { get; set; }

    /// How Hortensia's house stands, in hundredths of a star.
    public int Rival { get; set; } = 320;

    /// What is special about this day, and what he says to it.
    public Happening Today { get; set; }
    public int Answer { get; set; }

    /// best: the most hundredths of a star so far; rise: the last day of the higher wages; won: the day Hortensia sold.
    public Dictionary<string, int> Notes { get; set; } = new();

    /// Hortensia's house is his, too.
    public bool IsWon => Notes.ContainsKey("won");
}

/// One review.
internal sealed class Told
{
    public string Name { get; set; }
    public int Kind { get; set; }
    public int Color { get; set; }
    public int Stars { get; set; }
    public int Paid { get; set; }
    public string Text { get; set; }
}

/// The sums of a day.
internal sealed class Night
{
    public int Day { get; set; }
    public int Guests { get; set; }
    public int Door { get; set; }
    public int Tolls { get; set; }
    public int Things { get; set; }

    /// What else came in or went out, and for what.
    public Dictionary<string, int> Others { get; set; } = new();
    public int Wages { get; set; }
    public int Chests { get; set; }

    /// Hundredths of a star: this day alone, the house before it, and after it.
    public int Today { get; set; }
    public int Before { get; set; }
    public int After { get; set; }

    public int Total => Door + Tolls + Things + Others.Values.Sum() - Wages - Chests;
}
