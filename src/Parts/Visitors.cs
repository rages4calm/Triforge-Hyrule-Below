using Triforge.Api;

namespace HyruleBelow;

/// The Links the computer plays in a landlord's house: who is in, whose buttons are whose, and what happens to each of them.
/// The first of a tour is the game's own first Link: his buttons are the brain's then, and the player's go to the landlord
/// (Held, Pressed). The others are players of the computer (Game.Players.AddComputer).
internal sealed class Visitors : Part
{
    private readonly List<Visit> _here = new();                       // in the order of their Links
    private readonly ComputerPlayer[] _bodies = new ComputerPlayer[Crew.Most];   // [0]: none, he is the first Link
    private readonly bool[] _placed = new bool[Crew.Most];
    private readonly List<(Visit Who, Leaves How)> _going = new();
    private readonly List<IDisposable> _listening = new();
    private Buttons _first;
    private bool _plays;

    /// The player's own buttons while guests play.
    public Buttons Held { get; private set; }
    public Buttons Pressed { get; private set; }

    /// Guests have the house: the player only watches.
    public bool IsOn => _plays;

    public IReadOnlyList<Visit> Here => _here;

    /// What happened, for the landlord: who, what, the rupees in it.
    public event Action<Visit, string, int> Happened;

    /// One has left: his diary is full.
    public event Action<Visit> Left;

    public override void Load()
    {
        // (before the tower looks at the buttons)
        Game.Events.Input.Read.Subscribe(input =>
        {
            if (!_plays)
            {
                return;
            }
            Pressed = input.Held & ~Held;
            Held = input.Held;
            input.Held = Tower.Playing ? _first : Buttons.None;
        });
    }

    public override void Begin(bool resumed)
    {
        Stop();
        if (Landlord.Is)
        {
            // (a save state made while guests were in brings their Links along, and nobody is in them now)
            foreach (var left in Game.Players.Computers)
            {
                left.Leave();
            }
        }
        _listening.Add(Game.Events.Player.FallingBelow.Subscribe(fall =>
        {
            if (_plays && Of(fall.Player) is { } who && Tower.Here is { } floor)
            {
                who.FellOff(floor.Number);
                Happened?.Invoke(who, "fell", floor.Number);
            }
        }));
    }

    public override void End()
    {
        Stop();
        foreach (var one in _listening)
        {
            one.Dispose();
        }
        _listening.Clear();
    }

    /// From now on the first Link's buttons are not the player's.
    public void Start()
    {
        _plays = true;
        _first = Buttons.None;
        Held = Pressed = Buttons.None;
    }

    public void Stop()
    {
        Clear();
        _plays = false;
        if (Crew.Count > 0)
        {
            Crew.All[0].Disguise = null;
        }
    }

    /// Nobody is in any more, and nobody writes anything.
    public void Clear()
    {
        for (int k = 0; k < _bodies.Length; k++)
        {
            _bodies[k]?.Leave();
            _bodies[k] = null;
            _placed[k] = false;
        }
        _here.Clear();
        _going.Clear();
        _first = Buttons.None;
    }

    /// They come in, where the first Link stands.
    public void Bring(IReadOnlyList<Visit> tour)
    {
        Clear();
        for (int k = 0; k < tour.Count && k < Crew.Most; k++)
        {
            var who = tour[k];
            who.Brain.Seat = k;
            if (k > 0 && (_bodies[k] = Game.Players.AddComputer((PlayerColor)who.Color, who.Name)) == null)
            {
                Tower.Say($"VISITORS: no place for {who.Name}");
                break;
            }
            _here.Add(who);
        }
        Dress(_here[0]);
        Game.Memory.link_health_capacity = (byte)_here.Max(v => v.Hearts);
        Game.Link.Health = _here[0].Hearts;
    }

    private static void Dress(Visit who) => Crew.All[0].Disguise = (PlayerColor)who.Color;

    /// Him, once he is there.
    public LinkPlayer LinkOf(Visit who)
    {
        int k = _here.IndexOf(who);
        return k < 0 ? null : k == 0 ? Crew.All[0] : _bodies[k]?.Link;
    }

    public Visit Of(LinkPlayer link)
    {
        for (int k = 0; link != null && k < _here.Count; k++)
        {
            if (LinkOf(_here[k]) is { } one && one.Number == link.Number)
            {
                return _here[k];
            }
        }
        return null;
    }

    // ---- what happens

    public override void Arrive(Floor floor, Way way)
    {
        if (!_plays)
        {
            return;
        }
        foreach (var who in _here)
        {
            if (floor.Number > who.Top)
            {
                who.Top = floor.Number;
                Happened?.Invoke(who, "higher", floor.Number);
            }
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (!_plays || way is not (Way.Hole or Way.Thrown))
        {
            return;
        }
        foreach (var who in _here)
        {
            if (LinkOf(who) is not { FellBelow: true })   // (who hung in the hole has it in his diary already)
            {
                who.FellOff(floor.Number);
                Happened?.Invoke(who, "fell", floor.Number);
            }
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (_plays && Of(Game.Players.Current) is { } who)
        {
            who.HurtOf(blow.Attacker?.Name ?? "a shot", Math.Min(blow.Amount, Game.Link.Health));
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (_plays && foe.Kind is ActorKind.Enemy or ActorKind.Boss && Of(Crew.Nearest(foe.X, foe.Y)) is { } who)
        {
            who.Beaten++;
        }
    }

    /// No hearts left (Losing asks): he does not get up here, he is carried out.
    public void Faints(string by)
    {
        if (Of(Game.Players.Current) is { } who)
        {
            who.FaintedBy = by;
            Game.Link.Health = 1;
            Goes(who, Leaves.Fainted);
        }
    }

    /// He leaves with the next frame in which it can be done.
    public void Goes(Visit who, Leaves how)
    {
        if (!who.IsGone)
        {
            who.How = how;
            _going.Add((who, how));
        }
    }

    public override void Frame(Floor floor)
    {
        if (!_plays || _here.Count == 0)
        {
            return;
        }
        for (int k = 0; k < _here.Count; k++)
        {
            var who = _here[k];
            who.Frames++;
            if (LinkOf(who) is not { } link)
            {
                continue;
            }
            if (k > 0 && !_placed[k])
            {
                Place(floor, link, k);
                link.Do(one => one.Health = who.Hearts);
                _placed[k] = true;
            }
            who.Brain.IsHeld = IsBusyBeside(who);
            var keys = who.IsGone ? Buttons.None : who.Brain.Think(link, floor);
            who.Waited += who.Brain.Now == Brain.Doing.Lost ? 1 : 0;
            if (k == 0)
            {
                _first = keys;
            }
            else
            {
                _bodies[k].Held = keys;
            }
            if (!who.IsGone)
            {
                Wishes(floor, who, link);
                if (who.Brain.GivesUp)
                {
                    Goes(who, Leaves.Enough);
                }
                else if (who.Falls > (who.Kind == TemperKind.Unlucky ? 5 : who.Kind is TemperKind.Hurried or TemperKind.Critic ? 2 : 3))
                {
                    Goes(who, Leaves.Fell);
                }
            }
        }
        if (_going.Count > 0)
        {
            Remove();
        }
    }

    // beside the first one, where there is floor
    private static void Place(Floor floor, LinkPlayer link, int k)
    {
        var to = Company.Beside(floor, Crew.All[0].X - floor.ToWorldX(0), Crew.All[0].Y - floor.ToWorldY(0))[Math.Min(k - 1, Crew.Most - 2)];
        link.Do(one => (one.X, one.Y) = (Crew.All[0].X + to.X, Crew.All[0].Y + to.Y));
    }

    // ---- who leaves

    private void Remove()
    {
        for (int n = 0; n < _going.Count; n++)
        {
            var (who, how) = _going[n];
            int k = _here.IndexOf(who);
            if (k < 0)
            {
                _going.RemoveAt(n--);
                continue;
            }
            if (k == 0 && _here.Count > 1)
            {
                // the game's first Link stays: another one of them is he from now on
                int next = Enumerable.Range(1, _here.Count - 1).FirstOrDefault(i => LinkOf(_here[i]) is { } o && Crew.Stands(o));
                if (next == 0)
                {
                    continue;   // (nobody stands just now: a moment later)
                }
                var from = LinkOf(_here[next]);
                var (x, y, hearts, facing) = (from.X, from.Y, from.Health, from.Facing);
                if (Crew.All[0].IsDown)
                {
                    Crew.All[0].GetUp(hearts);
                }
                Crew.All[0].Do(one => (one.X, one.Y, one.Health, one.Facing) = (x, y, hearts, facing));
                _here[0] = _here[next];
                Dress(_here[0]);
                _first = Buttons.None;
                k = next;
            }
            if (k > 0)
            {
                _bodies[k]?.Leave();
                for (int i = k; i < _bodies.Length; i++)
                {
                    _bodies[i] = i + 1 < _bodies.Length ? _bodies[i + 1] : null;
                    _placed[i] = i + 1 < _bodies.Length && _placed[i + 1];
                }
            }
            _here.RemoveAt(k);
            _going.RemoveAt(n--);
            Tower.Say($"VISITORS: {who.Name} ({who.Temper.Name}) leaves: {how}, floor {Tower.Here?.Number}, highest {who.Top}, {who.Falls} falls, {who.Beaten} beaten, paid {who.Spent}, {who.Frames} frames");
            Left?.Invoke(who);
        }
    }

    // is another one of them still at a machine, a bed, a chest?
    private bool IsBusyBeside(Visit who)
    {
        foreach (var other in _here)
        {
            if (other != who && !other.IsGone && (other.Brain.Wish >= 0 || other.Brain.Now == Brain.Doing.Chest))
            {
                return true;
            }
        }
        return false;
    }

    // ---- the things of the house

    private void Wishes(Floor floor, Visit who, LinkPlayer link)
    {
        var brain = who.Brain;
        if (floor.Blue is not { } built)
        {
            return;
        }
        if (brain.Age == 30 || brain.Age > 60 && brain.Age % 240 == 0)
        {
            bool first = brain.Age == 30;
            if (brain.Wish < 0 && first)
            {
                brain.Wish = Choose(built, who, link.Health, true, true);
            }
            if (brain.Wish < 0)
            {
                brain.Wish = Choose(built, who, link.Health, first, false);
            }
        }
        if (!brain.IsAtWish)
        {
            who.Before = 0;
            return;
        }
        if (++who.Before < 24)
        {
            return;
        }
        var thing = built.Things[brain.Wish];
        who.Before = 0;
        who.Used.Add(floor.Number * 256 + brain.Wish);
        string said = null;
        if (thing.What == Thing.Sign)
        {
            who.Signs++;
            said = null;
        }
        else
        {
            int place = brain.Wish, hearts = link.Health;
            Crew.As(link, () =>
            {
                int till = Game.Link.Rupees;
                Game.Link.Rupees = who.Purse;
                said = GuestTower.Use(floor, thing, place);
                int paid = who.Purse - Game.Link.Rupees;
                Game.Link.Rupees = till;
                who.Pays(paid);
                if (paid > 0)
                {
                    Happened?.Invoke(who, "used", paid);
                }
            });
            switch (thing.What)
            {
                case Thing.Vending:
                    who.Drinks++;
                    who.Kept += link.Health == hearts && hearts < Game.Memory.link_health_capacity ? 1 : 0;
                    break;
                case Thing.Bed: who.Nights++; break;
                case Thing.Bench: who.Sits++; break;
                case Thing.Gerald: who.Talks++; break;
                default: who.Songs++; break;
            }
        }
        if (said != null)
        {
            who.Say(said);
        }
        Tower.Say($"VISITORS: {who.Name} at the {thing.What} on floor {floor.Number}, purse {who.Purse}, hearts {link.Health}{(said != null ? ": " + said : "")}");
        // (a seat and a word are free: then something for money may follow, but nobody tries everything)
        brain.Wish = IsFree(thing.What) ? Choose(built, who, link.Health, true, false) : -1;
    }

    private static bool IsFree(Thing what) => what is Thing.Sign or Thing.Bench or Thing.Gerald;

    // (first: he has just come; later only what he needs. The odds of what costs money are in Lab/YearsTest.cs, too)
    private int Choose(BlueFloor built, Visit who, int hearts, bool first, bool free)
    {
        int best = -1, most = 0;
        bool weak = hearts * 2 < who.Hearts;
        for (int k = 0; k < built.Things.Count; k++)
        {
            var what = built.Things[k].What;
            if (IsFree(what) != free || who.Used.Contains(Tower.Here.Number * 256 + k) && !(what == Thing.Vending && weak))
            {
                continue;
            }
            int wants = what switch
            {
                Thing.Vending when who.Purse >= 10 => weak ? 95 : first ? 35 : 0,
                Thing.Bed when who.Purse >= 20 => weak ? 80 : first && who.Kind == TemperKind.Tourist ? 35 : first ? 12 : 0,
                Thing.Jukebox when who.Purse >= 3 && first => who.Kind is TemperKind.Tourist or TemperKind.Reader ? 55 : 25,
                Thing.Bench when first => who.Kind == TemperKind.Tourist ? 75 : who.Kind == TemperKind.Critic ? 40 : 10,
                Thing.Gerald when first => who.Kind is TemperKind.Scholar or TemperKind.Reader or TemperKind.Critic ? 70 : 30,
                Thing.Sign when first => who.Kind is TemperKind.Scholar or TemperKind.Reader ? 75 : 20,
                _ => 0,
            };
            if (who.Kind == TemperKind.Hurried)
            {
                wants = what is Thing.Vending ? wants / 2 : 0;
            }
            if (wants > 0 && who.Dice.Next(100) < wants && wants > most)
            {
                (best, most) = (k, wants);
            }
        }
        return best;
    }
}
