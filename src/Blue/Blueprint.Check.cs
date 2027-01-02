namespace HyruleBelow;

/// One sentence of the inspector, and the half square it is about (-1: the whole floor). Bad: the floor stays shut until it is
/// put right; else it is only his opinion.
internal readonly record struct BlueWord(string Text, int X, int Y, bool Bad);

// The inspector: nobody pays for a floor that cannot be done. He walks it with Storey's own steps (every state of a star, every
// blow on an orb) and asks: does everybody get to the stairs, can the goal be met, does nobody who lands here stay for ever,
// and can the engine carry it. Pure logic, some milliseconds a floor.
internal sealed partial class Blueprint
{
    /// What one floor can hold. (The engine has sixteen places for sprites, and our foes leave five of them free: Foes.)
    public const int MostFoes = 10, MostPlaces = 16, MostLoose = 16, MostChests = 6, MostStones = 24, MostLamps = 5;

    private const int FirstSteps = 10, WarmUp = 16;   // tiles from the stairs, along his way: no foe; no shooter in a straight line

    /// What a built tower is called that has none, and may it be climbed?
    public bool IsSound => Floors.Count is > 0 and <= MostFloors && Enumerable.Range(1, Floors.Count).All(f => !Check(f).Exists(w => w.Bad));

    /// Everything he has to say about this floor, the bad things first. None: he is content.
    public List<BlueWord> Check(int number)
    {
        var words = new List<BlueWord>();
        void Bad(string text, int x = -1, int y = -1) => words.Add(new(text, x, y, true));
        void Well(string text, int x = -1, int y = -1) => words.Add(new(text, x, y, false));
        if (this[number] is not { } floor)
        {
            return words;
        }

        // ---- his papers: is it a floor at all?
        int bosses = floor.Things.Count(t => t.What == Thing.Boss), captains = floor.Things.Count(t => t.What == Thing.Captain);
        if (bosses + captains > 0)
        {
            if (bosses + captains > 1)
            {
                Bad("One of them on a floor. They do not share.");
            }
            if (floor.Things.Count > bosses + captains)
            {
                Bad("He works alone. Everything else goes.");
            }
            return words;
        }
        var good = SquaresOf(floor.Shape);
        for (int k = 0; k < Wide * High; k++)
        {
            var ground = floor.Squares[k];
            if (ground == Ground.Floor)
            {
                continue;
            }
            int c = k % Wide, r = k / Wide;
            if (!good[k])
            {
                if (words.Count < 4)
                {
                    Bad("There is no floor here.", 2 * c, 2 * r);
                }
            }
            else if (IsStairs(c, r) && ground != Ground.Grass)
            {
                Bad("The stairs need this square.", 2 * c, 2 * r);
            }
            else if (MachineOf(ground) is not Trick.None and var machine && machine != floor.Machine)
            {
                Bad("One machine on a floor. House rule.", 2 * c, 2 * r);
            }
        }
        var s = Make(number);
        var taken = new Dictionary<(int, int), Thing>();
        foreach (var t in floor.Things)
        {
            if (WhyNot(floor, s, t) is { } why)
            {
                Bad(why, t.X, t.Y);
            }
            var (w, h) = Solids.Board(t.What);
            for (int k = 0; k < w * h; k++)
            {
                var at = (t.X + k % w, t.Y + k / w);
                if (!taken.TryAdd(at, t.What))
                {
                    Bad("Two things in one place.", t.X, t.Y);
                    break;
                }
            }
        }
        if (words.Count > 0)
        {
            return words;   // (walking it makes no sense before that is right)
        }

        // ---- what the engine carries
        var foes = floor.Things.Where(t => t.What == Thing.Foe).ToList();
        int Count(Thing what) => floor.Things.Count(t => t.What == what);
        if (foes.Count > MostFoes)
        {
            Bad($"{foes.Count} foes. Ten have room in the staff room.");
        }
        if (foes.Sum(f => BlueFoes.Of(f.Kind).Places) > MostPlaces)
        {
            Bad("Too much going on at once. Fewer of the big ones.");
        }
        if (Count(Thing.Pot) + Count(Thing.Torch) + Count(Thing.Lamp) > MostLoose)
        {
            Bad($"{MostLoose} pots, torches and lamps on a floor, no more.");
        }
        if (Count(Thing.Chest) > MostChests)
        {
            Bad($"{MostChests} chests on a floor, no more. Think of the rupees.");
        }
        if (Count(Thing.Stone) > MostStones)
        {
            Bad($"{MostStones} stones on a floor, no more. The beams.");
        }

        // ---- he walks it. Pots do not count: whoever wants past one lifts it.
        var body = s.Body.ToArray();
        foreach (var (x, y) in s.Pots)
        {
            for (int k = 0; k < 4; k++)
            {
                s.Body.Remove((y + k / 2) * N + x + k % 2);
            }
        }
        var far = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        bool There(int x, int y) => (uint)x < N && (uint)y < N && far[y * N + x] >= 0;
        bool Airy(int x, int y) => Enumerable.Range(0, 16).Any(k => s.At(x - 1 + k % 4, y - 1 + k / 4) is Storey.Air or Storey.Pit);
        bool Beside(int x, int y, int w = 2, int h = 2)
        {
            for (int k = -1; k <= w; k++)
            {
                if (There(x + k, y + h) || There(x + k, y - 2))
                {
                    return true;
                }
            }
            for (int k = -1; k <= h; k++)
            {
                if (There(x - 2, y + k) || There(x + w, y + k))
                {
                    return true;
                }
            }
            return false;
        }
        if (!There(s.Up.X + 1, s.Up.Y + 6))
        {
            Bad("Nobody can reach the stairs up.", 2 * Stairs(number).Up, 1);
        }
        else if (Stuck(s, far) is { } place)
        {
            Bad("Who stands here never gets out again.", (place.X - Left) / 2, (place.Y - TopRow) / 2);
        }
        foreach (var t in floor.Things)
        {
            var (x, y) = TileOf(t);
            switch (t.What)
            {
                case Thing.Chest when !There(x, y + 2):
                    Bad("Nobody can open this chest. It opens from below.", t.X, t.Y);
                    break;
                case Thing.Chest when !s.IsSure(x, y):
                    Bad("A chest wants firm floor around it, two squares deep in front.", t.X, t.Y);
                    break;
                case Thing.Lamp when floor.Goal == Goal.Lamps && !Beside(x, y):
                    Bad("Nobody gets near this lamp.", t.X, t.Y);
                    break;
                case Thing.Plate when floor.Goal == Goal.Switch && !There(x, y):
                    Bad("Nobody gets to this plate.", t.X, t.Y);
                    break;
                case Thing.Plate when floor.Goal == Goal.Switch && Airy(x, y):
                    Well("One step beside this plate is a hole. Charming.", t.X, t.Y);
                    break;
                case Thing.Key when floor.Goal == Goal.Key && !There(x, y) && Carrier(floor) < 0:
                    Bad("Nobody gets to this key.", t.X, t.Y);
                    break;
                case Thing.Star when !There(x, y):
                    Well("Nobody gets to this star.", t.X, t.Y);
                    break;
                case Thing.Orb when !Beside(x, y):
                    Well("Nobody gets near this orb.", t.X, t.Y);
                    break;
                case Thing.Foe:
                    var kind = BlueFoes.Of(t.Kind);
                    int way = far[y * N + x];
                    if (way is >= 0 and < FirstSteps)
                    {
                        Bad("Too near to the stairs. Let them come in first.", t.X, t.Y);
                    }
                    else if (way < 0 && floor.Goal == Goal.Foes && kind.Role != FoeRole.Trap && kind.Gait != FoeGait.Flies && !Enumerable.Range(0, 121).Any(k => There(x - 5 + k % 11, y - 5 + k / 11)))
                    {
                        Bad($"Nobody gets to this {kind.Name}, and it has to be beaten.", t.X, t.Y);
                    }
                    break;
                case Thing.Vending or Thing.Bed or Thing.Gerald or Thing.Bench or Thing.Jukebox or Thing.Sign when Solids.Of(t) is { } size && !Beside(x, y, size.W, size.H):
                    Well("Nobody gets to this. Nobody pays, then.", t.X, t.Y);
                    break;
            }
        }

        // ---- the goal
        int lamps = Count(Thing.Lamp), plates = Count(Thing.Plate);
        switch (floor.Goal)
        {
            case Goal.Foes when foes.All(f => BlueFoes.Of(f.Kind).Role == FoeRole.Trap):
                Bad("Beat them all: there is nobody to beat.");
                break;
            case Goal.Lamps when lamps == 0:
                Bad("Light them all: there is no lamp.");
                break;
            case Goal.Lamps when lamps > MostLamps:
                Bad($"{MostLamps} lamps, no more: each burns for twenty seconds.");
                break;
            case Goal.Lamps when lamps > 1 && Round(s, floor) > 130:
                Bad("The lamps are too far apart. The first is out before the last one burns.");
                break;
            case Goal.Switch when plates == 0:
                Bad("The goal is Plates, and there is none.");
                break;
            case Goal.Switch when plates > 2:
                Bad("Two plates, no more. He has one echo.");
                break;
            case Goal.Switch when plates == 2:
                var (a, b) = (TileOf(floor.Things.First(t => t.What == Thing.Plate)), TileOf(floor.Things.Last(t => t.What == Thing.Plate)));
                var steps = s.Explore(a.X, a.Y);
                int between = steps[b.Y * N + b.X];
                if (between is < 0 or > 26)
                {
                    Bad("The two plates are too far apart. His echo is five seconds late.");
                }
                else if (between < 6)
                {
                    Bad("The two plates are too close together.");
                }
                break;
            case Goal.Key when Count(Thing.Key) != 1:
                Bad(Count(Thing.Key) == 0 ? "Find the key: there is none." : "One key. There is one door.");
                break;
            case Goal.Captain or Goal.Boss:
                Bad("The goal is somebody who does not work here.");
                break;
        }
        foreach (var (what, goal, text) in new[] { (Thing.Plate, Goal.Switch, "A plate, and nobody asks for it."), (Thing.Key, Goal.Key, "A key, and no lock for it."), (Thing.Lamp, Goal.Lamps, "These lamps open nothing.") })
        {
            if (floor.Goal != goal && floor.Find(what) is { } useless)
            {
                Well(text, useless.X, useless.Y);
            }
        }
        // ---- the machine
        bool Has(params Ground[] any) => floor.Squares.Any(any.Contains);
        if (floor.Machine == Trick.Edge && floor.Shape != BlueShape.Platform)
        {
            Bad("There is no wind indoors. It wants the platform.");
        }
        if (Has(Ground.StarFloor, Ground.StarSky) && Count(Thing.Star) == 0)
        {
            Well("Star floor, and no star. It just stays as it is.");
        }
        if (Has(Ground.BlockRed, Ground.BlockBlue) && Count(Thing.Orb) == 0)
        {
            Well("Blocks, and no orb. They stay as they are.");
        }
        s.Body.Clear();
        s.Body.UnionWith(body);
        if (!words.Exists(w => w.Bad) && !s.Roomy())
        {
            Well("It is tight. Somebody will complain.");
        }
        return [.. words.OrderByDescending(w => w.Bad)];
    }

    /// Why this thing cannot stand where it stands; null: it can. For the page, before it is put down. s: the floor as it is.
    public string WhyNot(BlueFloor floor, Storey s, BlueThing t)
    {
        var (x, y) = TileOf(t);
        var (w, h) = Solids.Board(t.What);
        if (t.X + w > 2 * Wide || t.Y + h > 2 * High)
        {
            return "It does not fit here.";
        }
        if (MachineOf(t.What) is not Trick.None and var machine && machine != floor.Machine)
        {
            return t.What == Thing.Star ? "A star needs a star floor." : "An orb needs blocks.";
        }
        if (t.What == Thing.Foe && BlueFoes.Of(t.Kind) == null)
        {
            return "Nobody of that name works here.";
        }
        for (int k = 0; k < w * h; k++)
        {
            int c = (t.X + k % w) / 2, r = (t.Y + k / w) / 2;
            if (IsStairs(c, r))
            {
                return "The stairs need this square.";
            }
            var ground = floor.Squares[r * Wide + c];
            bool flies = t.What == Thing.Foe && BlueFoes.Of(t.Kind).Gait == FoeGait.Flies;
            if (ground is Ground.Hole or Ground.StarSky && !flies)
            {
                return ground == Ground.Hole ? "Over a hole. Gravity says no." : "Star sky is not there at first.";
            }
            if (t.What is Thing.Foe)
            {
                if (ground is Ground.StarFloor && !flies)
                {
                    return "It would fall with the star floor.";
                }
                if (ground is Ground.BlockRed or Ground.BlockBlue)
                {
                    return "Not on a block.";
                }
            }
            else if (MachineOf(ground) != Trick.None)
            {
                return "Not on the machine. It moves.";
            }
        }
        if (t.What == Thing.Star && Around(1, k => s.At(k & 63, k >> 6) != Storey.Floor || s.Kind[k] != 0))
        {
            return "A star wants firm floor all round.";
        }
        if (t.What == Thing.Foe && BlueFoes.Of(t.Kind).Room > 1 && Around(2, k => s.At(k & 63, k >> 6) == Storey.Wall))
        {
            return "It needs more room around it.";
        }
        bool Around(int far, Func<int, bool> bad) => Enumerable.Range(0, (2 + 2 * far) * (2 + 2 * far)).Any(k => bad(Math.Clamp(y - far + k / (2 + 2 * far), 0, N - 1) * N + Math.Clamp(x - far + k % (2 + 2 * far), 0, N - 1)));
        for (int j = y; j < y + 2 * h; j++)
        {
            for (int i = x; i < x + 2 * w; i++)
            {
                byte at = s.At(i, j);
                if (at == Storey.Wall || at is Storey.Air && floor.Squares[Math.Min(High - 1, (j - TopRow) / 4) * Wide + Math.Min(Wide - 1, (i - Left) / 4)] == Ground.Floor)
                {
                    return "There is no floor here.";
                }
                if (s.Seam.ContainsKey(j * N + i) || s.Slant.ContainsKey(j * N + i))
                {
                    return "The wall is in the way.";
                }
            }
        }
        return null;
    }

    // ---- where nobody gets out again

    // Every place where somebody may stand: he came by the stairs, or he fell from above to wherever it was (the squares as at
    // first then). From all of them a way has to lead to the stairs, or over an edge: down is a way out too.
    private static (int X, int Y)? Stuck(Storey s, int[] far)
    {
        const int all = N * N;
        int states = s.Stars.Count + s.Orbs.Count > 0 ? 2 : 1;
        var back = new List<int>[all * states];
        var stand = new bool[all * states];
        for (int n = 0; n < stand.Length; n++)
        {
            stand[n] = s.StandIn(n % all % N, n % all / N, n / all);
        }
        void Edge(int from, int to) => (back[to] ??= new List<int>(5)).Add(from);
        var open = new Queue<int>();
        var gets = new bool[all * states];
        void Out(int n)
        {
            if (!gets[n])
            {
                gets[n] = true;
                open.Enqueue(n);
            }
        }
        for (int n = 0; n < stand.Length; n++)
        {
            if (!stand[n])
            {
                continue;
            }
            int x = n % all % N, y = n % all / N, state = n / all;
            if (x == s.Up.X + 1 && y == s.Up.Y + 6)
            {
                Out(n);
            }
            for (int k = 0; k < 4; k++)
            {
                int i = x + (k == 0 ? -1 : k == 1 ? 1 : 0), j = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                if ((uint)i >= N || (uint)j >= N)
                {
                    continue;
                }
                int to = s.Stars.Count > 0 && s.OnStar(i, j) && !s.OnStar(x, y) ? 1 - state : state;
                if (stand[to * all + j * N + i])
                {
                    Edge(n, to * all + j * N + i);
                }
                else if (Drops(s, i, j, state))
                {
                    Out(n);
                }
            }
            if (s.Orbs.Count > 0 && s.BesideOrb(x, y) && stand[(1 - state) * all + y * N + x])
            {
                Edge(n, (1 - state) * all + y * N + x);
            }
        }
        while (open.TryDequeue(out int n))
        {
            foreach (int from in back[n] ?? [])
            {
                Out(from);
            }
        }
        // (who falls lands where the first state stands; the second one only where a way leads to it)
        for (int n = 0; n < all; n++)
        {
            if (stand[n] && !gets[n])
            {
                return (n % N, n / N);
            }
        }
        for (int n = all; n < stand.Length; n++)
        {
            if (stand[n] && !gets[n] && far[n - all] >= 0 && (back[n]?.Count ?? 0) > 0)
            {
                return (n % all % N, n % all / N);
            }
        }
        return null;
    }

    // his feet go over an edge here, and not against a wall, a pot or a block
    private static bool Drops(Storey s, int x, int y, int state)
    {
        int gone = 0;
        for (int k = 0; k < 4; k++)
        {
            int i = x + (k & 1), j = y + (k >> 1), t = j * N + i;
            if (s.At(i, j) == Storey.Wall || s.Body.Contains(t) || s.Kind[t] is 5 or 6)
            {
                return false;
            }
            gone += s.At(i, j) is Storey.Pit or Storey.Air || s.Kind[t] == 1 && state == 1 || s.Kind[t] == 2 && state == 0 || s.Rim.Contains(t) ? 1 : 0;
        }
        return gone > 0;
    }

    // tiles from lamp to lamp, always to the next nearest one: as somebody does it who does not think
    private static int Round(Storey s, BlueFloor floor)
    {
        var left = floor.Things.Where(t => t.What == Thing.Lamp).Select(TileOf).ToList();
        int least = int.MaxValue;
        foreach (var first in left)
        {
            var (at, rest, sum) = (first, left.Where(l => l != first).ToList(), 0);
            while (rest.Count > 0)
            {
                // (from the lamp's own place, which is his for the moment)
                int[] far = null;
                foreach (var (dx, dy) in new[] { (0, 2), (-2, 0), (2, 0), (0, -2) })
                {
                    if (s.Stand(at.X + dx, at.Y + dy))
                    {
                        far = s.Explore(at.X + dx, at.Y + dy);
                        break;
                    }
                }
                if (far == null)
                {
                    sum = 9999;
                    break;
                }
                int Way((int X, int Y) lamp) => new[] { (0, 2), (-2, 0), (2, 0), (0, -2) }.Select(d => lamp.Y + d.Item2 is var j && lamp.X + d.Item1 is var i && (uint)i < N && (uint)j < N && far[j * N + i] >= 0 ? far[j * N + i] : 9999).Min();
                var next = rest.MinBy(Way);
                sum += Way(next);
                rest.Remove(next);
                at = next;
            }
            least = Math.Min(least, sum);
        }
        return least;
    }

    // ---- how it is

    /// How a floor treats its visitors: 0 friendly ... 4 cruel. For the page, and for who decides what it is worth.
    public static int TemperOf(BlueFloor floor)
    {
        if (floor.Find(Thing.Boss) != null)
        {
            return 4;
        }
        if (floor.Find(Thing.Captain) != null)
        {
            return 3;
        }
        float danger = floor.Things.Where(t => t.What == Thing.Foe).Sum(t => BlueFoes.Of(t.Kind)?.Danger ?? 0) / 9f;
        danger += floor.Squares.Count(g => g is Ground.Hole or Ground.StarSky or Ground.Brittle) / 22f;
        danger += floor.Machine switch { Trick.None => 0, Trick.Ice or Trick.Belts => .5f, _ => .7f };
        danger += floor.Goal is Goal.Open ? 0 : .3f;
        return Math.Clamp((int)danger, 0, 4);
    }

    public static readonly string[] Tempers = ["Friendly", "Fair", "Firm", "Mean", "Cruel"];
}
