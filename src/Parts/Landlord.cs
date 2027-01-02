using Triforge.Api;

namespace HyruleBelow;

/// He does not climb it, he runs it: the days of a house (Mode.Landlord).
/// This file: what part of the day it is, and the way from one to the next. Landlord.Lawn.cs: the morning, his desk.
/// Landlord.Day.cs: the guests, the money. Landlord.Look.cs: what he sees of it. Landlord.Evening.cs: the last page of a day.
/// What he owns is Climb.House; the floors are Climb.Blue.
internal sealed partial class Landlord : Part
{
    internal enum Phase { None, Morning, Opens, Day, Closes, Evening }

    private Phase _phase;
    private int _since;            // frames in this part of the day

    // as it was when he opened the doors: what the guests do to his own climb is taken back in the evening
    private string _keptClimb;
    private byte[] _keptBlock;

    public Phase Now => _phase;

    /// A file of this kind is played.
    public static bool Is => Tower.Climb is { House: not null } climb && Modes.Of(climb) == Mode.Landlord;

    /// Guests have the house; the player watches.
    public bool IsDay => _phase is Phase.Opens or Phase.Day or Phase.Closes;

    /// Nothing is written while guests are in: who stops in the middle of a day begins that morning again.
    public bool IsUnsaved => IsDay;

    /// That morning, as long as guests are in: what a file gets when he stops now (the climb's text, the game's block).
    public (string Climb, byte[] Block)? ToKeep => IsDay && _keptClimb != null && _keptBlock != null ? (_keptClimb, _keptBlock) : null;

    private static House House => Tower.Climb.House;

    private const string Done = "done";   // the last day whose sums are made

    private static Visitors Visitors => Tower.Part<Visitors>();

    /// A new house: three floors that were here already, the keys and a little money.
    public static void Prepare(Climb climb)
    {
        climb.House = new House();
        climb.Blue = First().ToCode();
        climb.Notes["opening.sword"] = 1;   // (he has his own)
    }

    private static Blueprint First()
    {
        var tower = Blueprints.Of("small");
        tower.Floors.RemoveRange(3, tower.Floors.Count - 3);
        (tower.Name, tower.Author) = ("The House", "");
        return tower;
    }

    public override void Begin(bool resumed)
    {
        Quit();
        if (!Is)
        {
            return;
        }
        if (House.Notes.GetValueOrDefault(Done) == House.Day)
        {
            House.Day++;   // (he stopped in the evening: that day is earned and over)
            Comes();
        }
        else if (House.Today == Happening.None)
        {
            Comes();
        }
        To(Phase.Morning);
        Game.Link.Rupees = _gave = Shown;
        Arm();
        BeginLawn(resumed);
    }

    // a landlord has a sword and a shield of his own: he tries his floors himself
    private static void Arm()
    {
        var m = Game.Memory;
        m.link_sword_type = Math.Max(m.link_sword_type, (byte)1);
        m.link_shield_type = Math.Max(m.link_shield_type, (byte)1);
        if (m.link_health_capacity < 40)
        {
            (m.link_health_capacity, m.link_health_current) = (40, 40);
        }
    }

    public override void End() => Quit();

    private void Quit()
    {
        if (_phase is not (Phase.None or Phase.Morning))
        {
            Stops();   // (nothing is put back: whatever comes now brings its own game, and the file has this morning: ToKeep)
        }
        ClosePages();
        SkyBack();
        _phase = Phase.None;
        _keptClimb = null;
        _keptBlock = null;
    }

    private void To(Phase phase)
    {
        (_phase, _since) = (phase, 0);
        Tower.Say($"HOUSE: day {House.Day}, {phase}, till {House.Till}, {House.Said / 100f:F2} stars");
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (!Is)
        {
            return;
        }
        SetDesk(floor);
        SetHers(floor);
        switch (_phase)
        {
            case Phase.Morning:
                MorningOn(floor);
                break;
            case Phase.Opens or Phase.Day:
                DayOn(floor, way);
                break;
            case Phase.Evening:
                OpenEvening();
                break;
        }
    }

    public override void Frame(Floor floor)
    {
        _since++;
        switch (_phase)
        {
            case Phase.Morning:
                Morning(floor);
                break;
            case Phase.Opens or Phase.Day or Phase.Closes:
                Day(floor);
                break;
        }
    }

    public override void Always()
    {
        if (_phase == Phase.None)
        {
            return;
        }
        Purse();
        Sky();
        Look();
    }

    // ---- his rupees: what the game shows is the till, and nothing he picks up in his own house is more than it was

    private int _gave;   // what the game has now, from the till

    private static int Shown => Math.Clamp(House.Till, 0, 999);

    private void Purse()
    {
        int more = Game.Link.Rupees - _gave;
        if (IsDay && more > 0)
        {
            Found(more);
        }
        else if (_phase == Phase.Morning && more > 0 && House.Notes.TryAdd("own.rupees", 1))
        {
            Tower.Announce("Your rupees. From your pot. You put them back.");
        }
        if (Game.Link.Rupees != Shown)
        {
            Game.Link.Rupees = Shown;
        }
        _gave = Shown;
    }

    private void Earn(int rupees) => House.Till += rupees;
}
