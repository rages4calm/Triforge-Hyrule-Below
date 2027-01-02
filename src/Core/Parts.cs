using Triforge.Api;

namespace HyruleBelow;

/// All parts, in the order they are called. Every part is in the list already, so nobody has to touch it: fill the file.
internal static class Parts
{
    public static readonly List<Part> All =
    [
        new CheatsLock(), new Files(), new Opening(), new FirstEnding(), new LastMorning(), new Crumble(), new Star(), new Ferry(), new Slips(), new Wind(), new Belts(), new Ice(), new Riddles(), new Blocks(), new Goals(), new Knock(), new OddOnes(), new Foes(), new Loot(), new Levels(),
        new Gifts(), new PerkCards(), new Captain(), new Boss(), new Prizes(), new Garden(), new Keepsakes(), new Captives(), new Gerald(), new Reviews(), new Complaints(), new BossTips(), new Rival(), new FloorJokes(), new Losing(), new Shadow(), new LastFight(), new BossRush(), new DayTower(), new Ranks(), new Outside(), new Numbers(),
        new Umbrella(), new LiftGuests(), new Occupied(), new IdleChicken(), new Dizzy(), new SecretCode(),
        new Companions(), new GuestTower(), new Landlord(), new Visitors(), new Hand(), new Repeat(), new Stolen(), new Haunted(), new LightsOut(), new Crooked(), new GeraldCalls(),
        new Hud(), new HeroPage(), new TowerMap(), new Jukebox(), new Tunes(), new MusicClimbs(), new Voice(),
    ];

    private static readonly HashSet<string> s_told = new();

    /// How often a part has failed in this run (for the tests).
    public static int Failures { get; private set; }

    private static readonly HashSet<(int Floor, string Part)> s_failed = new();

    /// One of these parts has failed while he was on this floor; null: none.
    public static string FailedOn(int floor, HashSet<string> parts) => s_failed.FirstOrDefault(f => f.Floor == floor && parts.Contains(f.Part)).Part;

    public static void Load()
    {
        foreach (var part in All)
        {
            Guard(part, "Load", part.Load);
        }
    }

    /// The first reason against this climb, or null.
    public static string Refusal(Climb climb)
    {
        foreach (var part in All)
        {
            string reason = null;
            Guard(part, "Refuse", () => reason = part.Refuse(climb));
            if (reason != null)
            {
                return reason;
            }
        }
        return null;
    }

    // while a scene has the tower for itself nothing happens to the others, but they are there for the floors that are made
    private static readonly HashSet<string> s_forAll = ["Begin", "Plan", "Define"];

    private static bool Waits(Part part) => Tower.Now.Stage && !part.OnStage || IsAway(part);

    private static bool IsAway(Part part) => part.OnlyInHundred && Tower.Now.Blue != null;

    /// Calls one hook of every part. (The two hooks of every frame have their own loops below: no garbage.)
    public static void Each(string hook, Action<Part> call)
    {
        foreach (var part in All)
        {
            if (Waits(part) && (IsAway(part) || !s_forAll.Contains(hook)))
            {
                continue;
            }
            try
            {
                call(part);
            }
            catch (Exception e)
            {
                Failed(part, hook, e);
            }
        }
    }

    public static void Frame(Floor floor)
    {
        bool many = Crew.IsMany;
        foreach (var part in All)
        {
            if (Waits(part))
            {
                continue;
            }
            try
            {
                if (many)
                {
                    FrameOfMany(part, floor);
                }
                else
                {
                    part.Frame(floor);
                }
            }
            catch (Exception e)
            {
                Failed(part, "Frame", e);
            }
        }
    }

    // with the one it is about as Game.Link
    private static void FrameOfMany(Part part, Floor floor) =>
        Crew.As(part.IsTalking && part.With < Crew.Count ? Crew.All[part.With] : part.About(floor) is { } at ? Crew.NearestGuest(at.X, at.Y) : Crew.First, () => part.Frame(floor));

    public static void Always()
    {
        foreach (var part in All)
        {
            if (Waits(part))
            {
                continue;
            }
            try
            {
                part.Always();
            }
            catch (Exception e)
            {
                Failed(part, "Always", e);
            }
        }
    }

    private static void Guard(Part part, string hook, Action call)
    {
        try
        {
            call();
        }
        catch (Exception e)
        {
            Failed(part, hook, e);
        }
    }

    /// Once for each part and hook, with the place; the climb goes on without what failed.
    public static void Failed(Part part, string hook, Exception e)
    {
        Failures++;
        if (Tower.Now.Here is { } floor)
        {
            s_failed.Add((floor.Number, part.GetType().Name));
        }
        if (s_told.Add(part.GetType().Name + "." + hook))
        {
            Tower.Say($"PART FAILED: {part.GetType().Name}.{hook}: {e}");
        }
    }
}
