namespace HyruleBelow;

/// The house's arithmetic: who comes, what it costs, what a review is worth. No game types and nothing kept: the lab plays
/// whole years with it (HB_YEARS).
internal static class HouseBooks
{
    /// What he begins with, and what everybody pays for each floor he reaches.
    public const int Begins = 180, Toll = 6;

    /// The prices he can write on the door.
    public static readonly int[] Doors = [0, 5, 10, 15, 20, 25, 30, 40, 50, 75];

    /// So many want to come on a day.
    public static int Crowd(int day, int said, int floors, int door)
    {
        float stars = said / 100f;
        float want = 1.6f + .55f * MathF.Sqrt(floors) + Math.Max(0, stars - 2) * (1 + .12f * floors);
        // (who is known for bruises waits for guests)
        want *= Math.Clamp((stars - 1.2f) / 1.6f, .35f, 1);
        // (a price is read from outside already)
        float over = door / (float)Fair(floors, said);
        want *= over > 1 ? Math.Max(.25f, 1.5f - .5f * over) : 1 + .15f * (1 - over);
        return Math.Clamp((int)MathF.Round(want), day <= 2 ? 3 : 1, 12);
    }

    /// What a house like this may ask at the door without anybody saying a word.
    public static int Fair(int floors, int said) => Math.Max(5, (int)((6 + 2.4f * floors) * (.55f + .15f * said / 100f)));

    /// How many of them come together: alone at first, later up to four.
    public static int Most(int day, int said, int floors) => day == 1 ? 2 : Math.Clamp(1 + day / 3 + (said > 380 ? 1 : 0), 2, 4);

    /// The house's stars after one more review. The first ones move it more: nobody knows it yet.
    public static int After(int said, int reviews, int stars, int weight)
    {
        float part = Math.Max(.04f, 1f / (6 + reviews)) * weight;
        return Math.Clamp((int)MathF.Round(said + (stars * 100 - said) * Math.Min(.4f, part)), 100, 500);
    }

    /// Five stars, as the town counts them.
    public const int Five = 450;

    /// Room for so many floors, with this many stars and so many guests so far.
    public static int Room(int said, int guests) => Math.Min(Blueprint.MostFloors, 3 + Math.Min(guests / 7, Math.Max(0, said - 240) / 12));
}
