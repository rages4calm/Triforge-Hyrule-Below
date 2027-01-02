namespace HyruleBelow;

/// What the building page does to a tower: every change is a new floor in the place of the old one, so each of them can be
/// taken back. Plain logic; what it costs goes through the job.
internal sealed class BuildWork(BuildJob job)
{
    private const int MostSteps = 400;

    // Before null: a floor came. After null: it went. Stroke: one press of the button, however many squares it painted.
    // Name: what the house was called before and after (then nothing else).
    private readonly record struct Step(int Floor, BlueFloor Before, BlueFloor After, int Stroke, (string Was, string Is)? Name = null);

    private readonly List<Step> _done = new(), _undone = new();
    private int _stroke;

    public Blueprint Tower => job.Tower;

    /// Goes up with every change: whoever shows something of the tower makes it again.
    public int Count { get; private set; }

    public bool CanUndo => _done.Count > 0;
    public bool CanRedo => _undone.Count > 0;

    /// Everything until the next one is taken back together.
    public void NewStroke() => _stroke++;

    public bool IsFree => job.Rupees == null;

    /// Why he may not build or hire this at all; null: he may.
    public string Refusal(BuildItem item) => job.Refuse?.Invoke(item);

    // ---- one piece

    /// Puts it there (half squares), or does what it stands for (an outline, a look, a goal, the wind). Null: done; else why not.
    public string Put(int number, BuildItem item, int x, int y)
    {
        string why = Plan(number, item, x, y, null, out var next);
        return why ?? Change(number, next);
    }

    /// What the floor would be like with it; why not, in one line. storey: the floor as it is, if it is known (for what must not stand in a wall).
    public string Plan(int number, BuildItem item, int x, int y, Storey storey, out BlueFloor next)
    {
        next = null;
        if (Tower[number] is not { } floor)
        {
            return "There is no floor here.";
        }
        if (Refusal(item) is { } no)
        {
            return no;
        }
        next = floor.Copy();
        string why = item switch
        {
            { Shape: { } shape } => Outline(next, number, shape),
            { Look: { } look } => Look(next, look),
            { Goal: { } goal } => Aim(next, goal),
            { Ground: { } ground } => Paint(next, number, ground, x / 2, y / 2, storey),
            { Thing: Thing.Captain or Thing.Boss } => Hire(next, item),
            { Thing: not Thing.None } => Stand(next, number, item, x, y, storey),
            { Machine: Trick.Edge } => Wind(next),
            _ => "Nobody knows what this is.",
        };
        if (why != null)
        {
            return why;
        }
        Settle(next);
        return Cost(floor, next) is var cost && cost > 0 && job.Rupees != null && job.Rupees() < cost ? $"It costs {cost}. You have {job.Rupees()}." : null;
    }

    private static bool IsAlone(BlueFloor floor) => floor.Find(Thing.Captain) != null || floor.Find(Thing.Boss) != null;

    private const string HisRoom = "He needs the whole floor. B sends him home.";

    private string Outline(BlueFloor next, int number, BlueShape shape)
    {
        if (IsAlone(next))
        {
            return HisRoom;
        }
        if (next.Shape == shape)
        {
            return "It has this outline already.";
        }
        next.Shape = shape;
        if (shape != BlueShape.Platform && next.Machine == Trick.Edge)
        {
            next.Machine = Trick.None;
        }
        // (what would stand in a wall or in the air now goes, and is paid back)
        var good = Blueprint.SquaresOf(shape);
        for (int k = 0; k < good.Length; k++)
        {
            next.Squares[k] = good[k] ? next.Squares[k] : Ground.Floor;
        }
        var bare = With(next, number).Make(number);
        next.Things.RemoveAll(t => Tower.WhyNot(next, bare, t) != null);
        return null;
    }

    private static string Look(BlueFloor next, byte look)
    {
        if (next.Look == look)
        {
            return "It looks like this already.";
        }
        next.Look = look;
        return null;
    }

    private static string Aim(BlueFloor next, Goal goal)
    {
        if (IsAlone(next))
        {
            return "Who gets past him gets up. That is the goal.";
        }
        if (next.Goal == goal)
        {
            return "It is the goal already.";
        }
        next.Goal = goal;
        return null;
    }

    private static string Wind(BlueFloor next)
    {
        if (next.Machine == Trick.Edge)
        {
            next.Machine = Trick.None;   // (once more: off)
            return null;
        }
        if (next.Shape != BlueShape.Platform || IsAlone(next))
        {
            return "No wind indoors. It wants the outline Platform.";
        }
        if (next.Machine != Trick.None)
        {
            return OneMachine(next.Machine);
        }
        next.Machine = Trick.Edge;
        return null;
    }

    private static string OneMachine(Trick has) => $"One machine on a floor. This one has {has switch { Trick.Crumble => "crumbling stone", Trick.Star => "a star", Trick.Belts => "belts", Trick.Ice => "ice", Trick.Blocks => "blocks", _ => "wind" }}.";

    private string Paint(BlueFloor next, int number, Ground ground, int c, int r, Storey storey)
    {
        int k = r * Blueprint.Wide + c;
        if (IsAlone(next))
        {
            return HisRoom;
        }
        if (c is < 0 or >= Blueprint.Wide || r is < 0 or >= Blueprint.High || !Blueprint.SquaresOf(next.Shape)[k])
        {
            return "There is no floor here.";
        }
        if (next.Squares[k] == ground)
        {
            return "It is there already.";
        }
        if (Blueprint.IsStairs(c, r) && ground is not (Ground.Floor or Ground.Grass))
        {
            return "The stairs need this square.";
        }
        next.Squares[k] = ground;
        if (Blueprint.MachineOf(ground) is not Trick.None and var machine)
        {
            Settle(next);   // (the last stone of another machine may just have gone)
            if (next.Machine != Trick.None && next.Machine != machine)
            {
                return OneMachine(next.Machine);
            }
            next.Machine = machine;
        }
        // (does everything that stands here still stand?)
        foreach (var thing in next.Things)
        {
            var (w, h) = Solids.Board(thing.What);
            int near = thing.What is Thing.Star ? 1 : 0;
            if (thing.X / 2 - near <= c && (thing.X + w - 1) / 2 + near >= c && thing.Y / 2 - near <= r && (thing.Y + h - 1) / 2 + near >= r)
            {
                storey = With(next, number).Make(number);
                if (Tower.WhyNot(next, storey, thing) != null)
                {
                    return near > 0 ? "A star wants firm floor all round." : "Something stands here. B takes it away.";
                }
            }
        }
        return null;
    }

    private static string Hire(BlueFloor next, BuildItem item)
    {
        if (next.Things.Exists(t => t.What == item.Thing && t.Kind == item.Kind))
        {
            return "He works here already.";
        }
        // (he brings his own platform, and everything else goes: one step back brings it again)
        Array.Clear(next.Squares);
        next.Things.Clear();
        next.Things.Add(new BlueThing { What = item.Thing, Kind = item.Kind, X = 11, Y = 10 });
        (next.Shape, next.Machine, next.Goal) = (BlueShape.Hall, Trick.None, item.Thing == Thing.Boss ? Goal.Boss : Goal.Captain);
        return null;
    }

    private string Stand(BlueFloor next, int number, BuildItem item, int x, int y, Storey storey)
    {
        if (IsAlone(next))
        {
            return HisRoom;
        }
        var thing = new BlueThing { What = item.Thing, Kind = item.Kind, X = (byte)x, Y = (byte)y };
        var (w, h) = Solids.Board(item.Thing);
        foreach (var other in next.Things)
        {
            var (ow, oh) = Solids.Board(other.What);
            if (x < other.X + ow && other.X < x + w && y < other.Y + oh && other.Y < y + h)
            {
                return "Something stands here. B takes it away.";
            }
        }
        if (item.Machine != Trick.None && next.Machine != item.Machine)
        {
            if (next.Machine != Trick.None)
            {
                return OneMachine(next.Machine);
            }
            next.Machine = item.Machine;
        }
        if (Full(next, item) is { } full)
        {
            return full;
        }
        storey = storey != null && next.Machine == Tower[number].Machine ? storey : With(next, number).Make(number);
        if (Tower.WhyNot(next, storey, thing) is { } why)
        {
            return why;
        }
        next.Things.Add(thing);
        return null;
    }

    // no room for one more of it
    private static string Full(BlueFloor floor, BuildItem item)
    {
        int Count(params Thing[] any) => floor.Things.Count(t => any.Contains(t.What));
        switch (item.Thing)
        {
            case Thing.Foe:
                return Count(Thing.Foe) >= Blueprint.MostFoes ? $"{Blueprint.MostFoes} foes. The staff room is full."
                    : floor.Things.Where(t => t.What == Thing.Foe).Sum(t => BlueFoes.Of(t.Kind).Places) + BlueFoes.Of(item.Kind).Places > Blueprint.MostPlaces ? "Too much going on at once for this one." : null;
            case Thing.Pot or Thing.Torch or Thing.Lamp:
                return item.Thing == Thing.Lamp && Count(Thing.Lamp) >= Blueprint.MostLamps ? $"{Blueprint.MostLamps} lamps. Each burns for twenty seconds."
                    : Count(Thing.Pot, Thing.Torch, Thing.Lamp) >= Blueprint.MostLoose ? $"{Blueprint.MostLoose} pots, torches and lamps are enough." : null;
            case Thing.Chest:
                return Count(Thing.Chest) >= Blueprint.MostChests ? $"{Blueprint.MostChests} chests. Think of the rupees." : null;
            case Thing.Stone:
                return Count(Thing.Stone) >= Blueprint.MostStones ? $"{Blueprint.MostStones} stones. Think of the beams." : null;
            case Thing.Plate:
                return Count(Thing.Plate) >= 2 ? "Two plates. He has one echo." : null;
            case Thing.Key:
                return Count(Thing.Key) >= 1 ? "One key. There is one door." : null;
        }
        return floor.Things.Count >= Blueprint.MostThings ? "The floor is full." : null;
    }

    // a machine is there as long as a piece of it is
    private static void Settle(BlueFloor floor)
    {
        if (floor.Machine is Trick.None or Trick.Edge)
        {
            return;
        }
        if (!floor.Squares.Any(g => Blueprint.MachineOf(g) == floor.Machine) && !floor.Things.Exists(t => Blueprint.MachineOf(t.What) == floor.Machine))
        {
            floor.Machine = Trick.None;
        }
    }

    // ---- away with it

    /// Takes away what is there: the thing, else what the square is made of. taken: what it was; null: there was nothing.
    public string Take(int number, int x, int y, out BuildItem taken)
    {
        taken = null;
        if (Tower[number] is not { } floor)
        {
            return null;
        }
        var next = floor.Copy();
        int at = ThingAt(floor, x, y);
        int k = y / 2 * Blueprint.Wide + x / 2;
        if (at >= 0)
        {
            taken = BuildItems.Of(floor.Things[at]);
            next.Things.RemoveAt(at);
            if (taken.Thing is Thing.Captain or Thing.Boss)
            {
                next.Goal = Goal.Open;
            }
        }
        else if (floor.Squares[k] != Ground.Floor)
        {
            taken = BuildItems.Of(floor.Squares[k]);
            next.Squares[k] = Ground.Floor;
            // (a star on its last square, an orb without a block: they stay, and so does their machine)
        }
        else
        {
            return null;
        }
        Settle(next);
        return Change(number, next);
    }

    /// Which of the floor's things is there; -1: none. (A captain is everywhere.)
    public static int ThingAt(BlueFloor floor, int x, int y) => floor.Things.FindIndex(t =>
    {
        var (w, h) = Solids.Board(t.What);
        return t.What is Thing.Captain or Thing.Boss || x >= t.X && x < t.X + w && y >= t.Y && y < t.Y + h;
    });

    /// The next one of this kind in its place: another line on the sign, something else in the chest. Null: there is nothing to turn.
    public BuildItem Turn(int number, int x, int y)
    {
        if (Tower[number] is not { } floor || ThingAt(floor, x, y) is var at && at < 0 || floor.Things[at] is not { What: Thing.Sign } sign)
        {
            return null;
        }
        var next = floor.Copy();
        sign.Kind = (byte)((sign.Kind + 1) % BuildItems.Signs.Length);
        next.Things[at] = sign;
        Change(number, next);
        return BuildItems.Of(sign);
    }

    // ---- whole floors

    /// Another floor on top of this one. like: a copy of it, else an empty hall in the same look. Null: done.
    public string Add(int above, bool like)
    {
        if (Tower.Floors.Count >= Blueprint.MostFloors)
        {
            return $"{Blueprint.MostFloors} floors. The neighbours have a lawyer.";
        }
        if (Refusal(BuildItems.AnotherFloor) is { } no)
        {
            return no;
        }
        var floor = like && Tower[above] is { } same ? same.Copy() : new BlueFloor { Shape = BlueShape.Hall, Look = Tower[above]?.Look ?? 0, Goal = Goal.Open };
        if (like && Tower[above] != null)
        {
            foreach (var item in BuildItems.On(floor))
            {
                if (Refusal(item) is { } not)
                {
                    return $"{item.Name}: {not}";
                }
            }
        }
        return Do(new Step(above + 1, null, floor, _stroke));
    }

    public string Remove(int number) => Tower[number] is not { } floor ? "There is no floor here." : Do(new Step(number, floor, null, _stroke));

    /// One floor up (1) or down (-1): it changes places with its neighbour.
    public string Move(int number, int by)
    {
        if (Tower[number] is not { } floor || Tower[number + by] is not { } other)
        {
            return by > 0 ? "It is the highest already." : "It is the lowest already.";
        }
        _ = Do(new Step(number, floor, other, _stroke));
        return Do(new Step(number + by, other, floor, _stroke));
    }

    public string Clear(int number) => Tower[number] is not { } floor ? "There is no floor here." : Change(number, new BlueFloor { Shape = IsAlone(floor) ? BlueShape.Hall : floor.Shape, Look = floor.Look, Goal = Goal.Open });

    public string Call(string name) => Do(new Step(1, null, null, _stroke, (Tower.Name, name)));

    /// Another tower in its place (an example, somebody's code), floor for floor and paid like everything else. Null: done.
    public string Become(Blueprint other)
    {
        if (Tower.Floors.Count == 0 && other.Floors.Count > 0 && Refusal(BuildItems.AnotherFloor) is { } no)
        {
            return no;
        }
        foreach (var item in other.Floors.SelectMany(BuildItems.On))
        {
            if (Refusal(item) is { } not)
            {
                return $"{item.Name}: {not}";
            }
        }
        int cost = other.Floors.Sum(f => Cost(null, f)) - Tower.Floors.Sum(f => Cost(null, f));
        if (cost > 0 && job.Rupees != null && job.Rupees() < cost)
        {
            return $"It costs {cost}. You have {job.Rupees()}.";
        }
        NewStroke();
        while (Tower.Floors.Count > 0)
        {
            _ = Do(new Step(Tower.Floors.Count, Tower.Floors[^1], null, _stroke));   // (first what comes back, so that he can pay for the rest)
        }
        foreach (var floor in other.Copy().Floors)
        {
            _ = Do(new Step(Tower.Floors.Count + 1, null, floor, _stroke));
        }
        return other.Name == Tower.Name ? null : Call(other.Name);
    }

    // ---- steps, there and back

    private static int Price(BlueFloor floor) => floor == null ? 0 : BuildItems.PriceOf(floor);

    private static int Cost(BlueFloor before, BlueFloor after) => before == after ? 0 : Price(after) - Price(before) + (before == null ? BuildItems.AnotherFloor.Price : after == null ? -BuildItems.AnotherFloor.Price : 0);

    private string Change(int number, BlueFloor next) => Do(new Step(number, Tower[number], next, _stroke));

    private string Do(Step step)
    {
        int cost = Cost(step.Before, step.After);
        if (cost > 0 && job.Rupees != null && job.Rupees() < cost)
        {
            return $"It costs {cost}. You have {job.Rupees()}.";
        }
        Turn(step, true);
        _undone.Clear();
        // (a stroke over one floor is one step)
        if (_done.Count > 0 && _done[^1] is var last && last.Stroke == step.Stroke && last.Floor == step.Floor && last.Before != null && last.After != null && step.Before != null && step.After != null)
        {
            _done[^1] = last with { After = step.After };
        }
        else
        {
            _done.Add(step);
            if (_done.Count > MostSteps)
            {
                int oldest = _done[0].Stroke;
                _done.RemoveAll(s => s.Stroke == oldest);   // (never half of one)
            }
        }
        return null;
    }

    private void Turn(Step step, bool on)
    {
        var (before, after) = on ? (step.Before, step.After) : (step.After, step.Before);
        if (step.Name is var (was, now))
        {
            Tower.Name = on ? now : was;
        }
        else if (before == null)
        {
            Tower.Floors.Insert(step.Floor - 1, after);
        }
        else if (after == null)
        {
            Tower.Floors.RemoveAt(step.Floor - 1);
        }
        else
        {
            Tower.Floors[step.Floor - 1] = after;
        }
        if (Cost(before, after) is not 0 and var cost)
        {
            job.Pay?.Invoke(cost);
        }
        Count++;
    }

    /// The last stroke back. The floor it was on; 0: there is nothing to take back, or he cannot pay for it (why).
    public int Undo(out string why) => Back(_done, _undone, false, out why);

    public int Redo(out string why) => Back(_undone, _done, true, out why);

    private int Back(List<Step> from, List<Step> to, bool on, out string why)
    {
        why = null;
        if (from.Count == 0)
        {
            return 0;
        }
        int stroke = from[^1].Stroke, floor = from[^1].Floor;
        int cost = from.AsEnumerable().Reverse().TakeWhile(s => s.Stroke == stroke).Sum(s => on ? Cost(s.Before, s.After) : Cost(s.After, s.Before));
        if (cost > 0 && job.Rupees != null && job.Rupees() < cost)
        {
            why = $"That would cost {cost} again. You have {job.Rupees()}.";
            return 0;
        }
        while (from.Count > 0 && from[^1].Stroke == stroke)
        {
            Turn(from[^1], on);
            to.Add(from[^1]);
            from.RemoveAt(from.Count - 1);
        }
        return Math.Clamp(floor, 1, Math.Max(1, Tower.Floors.Count));
    }

    // the tower with this floor in it instead (the others as they are)
    private Blueprint With(BlueFloor floor, int number)
    {
        var tower = new Blueprint { Floors = [.. Tower.Floors] };
        tower.Floors[number - 1] = floor;
        return tower;
    }
}
