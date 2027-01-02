using Triforge.Api;

namespace HyruleBelow;

// The day: one tour after the other comes over the lawn, pays, climbs, falls, and writes something about it.
internal sealed partial class Landlord
{
    private const int TourMost = 60 * 60 * 3;   // frames: then it is closing time for this tour

    private List<Visit> _guests = new();   // all of today, in their order
    private List<Visit> _gone = new();     // who has left
    private int _tour = -1, _tourFor, _empty, _roof;
    private int _open;                     // so many floors the inspector lets them onto
    private Night _night;
    private bool _close;                   // no more tours
    private readonly HashSet<string> _written = new();   // the sentences of today: nobody writes what somebody else has written
    private Blueprint _dayHouse;           // what they climb: his house, or the same without staff

    public IReadOnlyList<Visit> Waiting => _guests.Where(v => v.Tour > _tour).ToList();

    /// He opens the doors. Null: they are open; else why not.
    private string OpenDoors()
    {
        var blue = Tower.Blue;
        _open = blue.Floors.Count;
        for (int n = 1; n <= blue.Floors.Count; n++)
        {
            if (blue.Check(n).Exists(w => w.Bad))
            {
                _open = n - 1;
                string why = blue.Check(n).First(w => w.Bad).Text;
                if (n == 1)
                {
                    return $"The inspector closed floor 1. {why}";
                }
                Tower.Announce($"The inspector closed floor {n}. {why}");
                break;
            }
        }
        if (_open > House.Room)
        {
            // (an example or somebody's code is as high as it is: the town looks only at the door)
            _open = House.Room;
            Tower.Announce($"The town allows {House.Room} floors. What is above stays shut.");
        }
        if (blue.Floors.Count == 0)
        {
            return "There is a lawn. People have one at home. Build a floor first.";
        }
        ClosePages();
        _keptClimb = Tower.Climb.ToText();
        _keptBlock = Block.OfGame();
        bool empty = House.Today == Happening.Strike && House.Answer == 1;
        _dayHouse = empty ? Events.Empty(Tower.Blue) : Tower.Blue;
        _guests = Guests.Of(Tower.Climb.Seed, House, _open);
        BeginEvent();
        _gone = new();
        _written.Clear();
        _night = new Night { Day = House.Day, Before = House.Said };
        (_tour, _tourFor, _empty, _close) = (-1, 0, 0, false);
        Visitors.Happened += Happens;
        Visitors.Left += Writes;
        Visitors.Start();
        BeginLook();
        To(Phase.Opens);
        Tower.Say($"HOUSE: {_guests.Count} guests: {string.Join(", ", _guests.Select(v => $"{v.Tour}:{v.Name} ({v.Temper.Name}, {v.Purse})"))}; door {House.Door}, fair {HouseBooks.Fair(_open, House.Said)}");
        NextTour();
        return null;
    }

    // the next ones come over the lawn; nobody left: the day is over
    private void NextTour()
    {
        Visitors.Clear();
        _tour++;
        _tourFor = _empty = _roof = 0;
        if (_close || !_guests.Exists(v => v.Tour == _tour))
        {
            To(Phase.Closes);
            return;
        }
        Fresh();
        Tower.Go(0, Yard.Landing.X, 430);
    }

    // everything in the house is as on the first day: foes, chests, locks
    private void Fresh()
    {
        var climb = Tower.Climb;
        Tower.AllNew(_dayHouse);
        climb.Purse = null;
        foreach (string key in climb.Notes.Keys.Where(k => k.StartsWith("crew.") || k.StartsWith("blue.")).ToList())
        {
            climb.Notes.Remove(key);
        }
        climb.Falls = climb.Losses = climb.Highest = 0;
    }

    private void DayOn(Floor floor, Way way)
    {
        // (as strong as somebody is who came here from below: a house is not climbed twice)
        Tower.Climb.Level = Math.Max(1, 1 + floor.Number / 4);
        Tower.Climb.Xp = 0;
        if (_phase == Phase.Opens || way == Way.Load && floor.Number == 0)
        {
            if (_phase == Phase.Opens)
            {
                To(Phase.Day);
            }
            var tour = _guests.Where(v => v.Tour == _tour).ToList();
            foreach (var who in tour)
            {
                who.Floors = _open;
                who.Wants(Thoughts.Lawn(who, House, _open, House.Door, who.Dice));
            }
            Visitors.Bring(tour);
            House.Guests += tour.Count;
            _night.Guests += tour.Count;
            Follow(tour[0]);
            return;
        }
        foreach (var who in Visitors.Here)
        {
            if (way is Way.Hole or Way.Thrown)
            {
                who.Wants(Thoughts.Fell(who, who.Dice));
            }
            else if (way is Way.Stairs or Way.Door && floor.Number > 0 && who.Top == floor.Number && who.Says == null)
            {
                who.Wants(Thoughts.Floor(who, floor, who.Dice));
            }
        }
        _roof = 0;
    }

    private void Day(Floor floor)
    {
        if (_phase == Phase.Closes)
        {
            if (_since == 30)
            {
                EndDay();
                To(Phase.Evening);
                Tower.Go(0, Yard.Landing.X, Yard.Landing.Y);
            }
            return;
        }
        _tourFor++;
        foreach (var who in Visitors.Here)
        {
            Speaks(floor, who);
        }
        HandOn(floor);
        if (Visitors.Here.Count == 0)
        {
            if (++_empty > 50)
            {
                NextTour();
            }
            return;
        }
        // the top: they look about, and that was it
        if (floor.Number > _open || floor.IsCalmRoof)
        {
            if (++_roof == 200)
            {
                foreach (var who in Visitors.Here)
                {
                    Visitors.Goes(who, Leaves.Roof);
                }
            }
        }
        else if (_tourFor > TourMost)
        {
            foreach (var who in Visitors.Here)
            {
                Visitors.Goes(who, Leaves.Closing);
            }
        }
    }

    private void Speaks(Floor floor, Visit who)
    {
        who.SaysFor--;
        if (who.SaysFor <= 0)
        {
            who.Says = null;
        }
        if (who.Later != null)
        {
            // one after the other, and nobody says what somebody has just said
            int talks = 0;
            bool same = false;
            foreach (var other in Visitors.Here)
            {
                talks += other.Says != null ? 1 : 0;
                same |= other != who && (other.Says == who.Later || other.Said == who.Later);
            }
            if (same || --who.LaterFor <= 0)
            {
                who.Later = null;
            }
            else if (talks == 0 || talks == 1 && who.LaterFor < 260)
            {
                who.Say(who.Later, 120);
            }
        }
        if (who.Quiet > 0 || who.Later != null)
        {
            who.Quiet--;
            return;
        }
        var brain = who.Brain;
        if (brain.Now == Brain.Doing.Lost || brain.Now == Brain.Doing.Goal && brain.Age > 1500)
        {
            who.Wants(Thoughts.Lost(who, who.Dice));
        }
        else if (who.Hurt > who.HurtTold + 7)
        {
            who.Say(Thoughts.Hurts(who, who.HurtBy, who.Dice), 100);
        }
        who.HurtTold = who.Hurt;
    }

    // ---- money

    private void Happens(Visit who, string what, int number)
    {
        switch (what)
        {
            case "higher" when number == 1:
                // the door: it is paid inside
                int door = Events.DoorOf(House, who.Kind);
                bool dear = Opinion.IsDear(who.Kind, door, _open, House.Said);
                who.Door = door;
                if (!who.Pays(door))
                {
                    who.Say(Thoughts.TooDear(door, who.Dice));
                    Visitors.Goes(who, Leaves.Broke);
                    return;
                }
                who.Wants(Thoughts.AtDoor(who, door, dear, who.Dice));
                _night.Door += door;
                Gets(who, door);
                Umbrella(who);
                break;
            case "higher" when number > 1 && number <= _open:
                if (!who.Pays(HouseBooks.Toll))
                {
                    Visitors.Goes(who, Leaves.Broke);
                    return;
                }
                _night.Tolls += HouseBooks.Toll;
                Gets(who, HouseBooks.Toll);
                break;
            case "used":
                _night.Things += number;
                Gets(who, number);
                break;
            case "fell" when Visitors.Here.Count > 1:
                who.Say(Thoughts.Fell(who, who.Dice));
                break;
        }
    }

    private void Gets(Visit who, int rupees)
    {
        if (rupees <= 0)
        {
            return;
        }
        Earn(rupees);
        Coins(who, rupees);
    }

    // somebody has picked up rupees here: they are his, and if they lay in a chest they were the landlord's
    private void Found(int rupees)
    {
        if (Visitors.Here.Count == 0)
        {
            return;
        }
        var who = Visitors.Of(Game.Players.Current) ?? Visitors.Here[0];
        who.Purse += rupees;
        who.Found += rupees;
        if (Tower.Here is { } floor && _chests != Opened(floor))
        {
            _chests = Opened(floor);
            who.Chests++;
            _night.Chests += rupees;
            House.Till -= rupees;
            who.Say(Thoughts.Chest(who.Dice));
        }
    }

    private int _chests;

    private static int Opened(Floor floor) => floor.Number * 64 + System.Numerics.BitOperations.PopCount(floor.Record.Taken);

    // ---- what they write

    private void Writes(Visit who)
    {
        _gone.Add(who);
        int weight = who.Temper.Weight;
        var (stars, text) = Opinion.Of(who, Tower.Blue.Floors.Take(_open).ToArray(), House.Said, new Rng(Tower.Climb.Seed, House.Day * 64 + _gone.Count, Rng.Purpose("opinion")), _written);
        (who.Stars, who.Review) = (stars, text);
        House.Said = HouseBooks.After(House.Said, House.Reviews, stars, weight);
        House.Reviews++;
        Writing(who);
        Tower.Say($"REVIEW: {who.Name} ({who.Temper.Name}), {stars} stars: {text} [house {House.Said}]");
    }

    // the last one is out: everything of his own climb is as it was in the morning, and the sums are made
    private void EndDay()
    {
        Visitors.Happened -= Happens;
        Visitors.Left -= Writes;
        Visitors.Stop();
        EndLook();
        if (_keptClimb == null || Tower.Climb == null)
        {
            return;
        }
        var (climb, kept) = (Tower.Climb, Climb.FromText(_keptClimb));
        (climb.Level, climb.Xp, climb.Floors, climb.Notes, climb.Gifts, climb.Highest, climb.Garden, climb.Falls, climb.Losses, climb.Foes, climb.Purse) =
            (kept.Level, kept.Xp, kept.Floors, kept.Notes, kept.Gifts, kept.Highest, kept.Garden, kept.Falls, kept.Losses, kept.Foes, kept.Purse);
        Tower.AllNew(Blueprint.FromCode(kept.Blue, out _));
        climb.Floors = kept.Floors;
        Block.ToGame(_keptBlock);
        (_keptClimb, _keptBlock) = (null, null);
        if (_phase != Phase.Closes)
        {
            climb.House = kept.House;   // (in the middle of a day: this morning begins again)
            return;
        }
        var house = climb.House;
        _night.Wages = Events.Wages(house, BuildItems.WageOf(Tower.Blue));
        _night.After = house.Said;
        int stars = _gone.Sum(v => v.Stars * v.Temper.Weight), count = _gone.Sum(v => v.Temper.Weight);
        _night.Today = count == 0 ? house.Said : stars * 100 / count;
        house.Till -= _night.Wages;
        house.Notes["falls"] = house.Notes.GetValueOrDefault("falls") + _gone.Sum(v => v.Falls);
        house.Notes["fainted"] = house.Notes.GetValueOrDefault("fainted") + _gone.Count(v => v.How == Leaves.Fainted);
        EndEvent(Tower.Blue.Floors.Count);
        house.Till = Math.Max(0, house.Till);
        house.Last = _night;
        house.Book = _gone.Select(v => new Told { Name = v.Name, Kind = (int)v.Kind, Color = v.Color, Stars = v.Stars, Paid = v.Spent, Text = v.Review }).ToList();
        house.Room = Math.Max(house.Room, HouseBooks.Room(house.Said, house.Guests));
        Tower.Say($"HOUSE: evening of day {house.Day}: door {_night.Door}, tolls {_night.Tolls}, things {_night.Things}, wages {_night.Wages}, chests {_night.Chests}: {_night.Total}; till {house.Till}, said {house.Said}, room for {house.Room}");
    }

    /// They have to go now: no more tours, and who is in finishes his floor.
    public void CloseEarly()
    {
        _close = true;
        foreach (var who in Visitors.Here)
        {
            Visitors.Goes(who, Leaves.Closing);
        }
    }
}
