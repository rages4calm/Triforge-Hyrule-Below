namespace HyruleBelow;

// A floor somebody drew becomes one the tower can run: outline, holes, stairs, the machine's squares as its part wants them,
// and what stands there. Pure logic, on any thread; the same floor always gives the same storey.
internal sealed partial class Blueprint
{
    /// The columns of the two stairwells, in squares. The stairs up of one floor are the stairs down of the next: they change sides.
    public const int StairsLeft = 3, StairsRight = 8;

    private const int N = Storey.N;
    private static readonly string[] s_looks = Storeys.TenLooks.Split(',');
    private static readonly Storeys.Section s_section = new(Storeys.Shape.Broad, 8, 40, 0, Left + 4 * StairsLeft, Left + 4 * StairsRight, "61");

    /// The roof with the flag: one more than there are floors.
    public int Roof => Floors.Count + 1;

    /// The floor of this number (1 is the lowest); null: the lawn, the roof, the sky.
    public BlueFloor this[int number] => number >= 1 && number <= Floors.Count ? Floors[number - 1] : null;

    /// The squares of the top row the stairs of this floor stand over.
    public static (int Up, int Down) Stairs(int number) => (number & 1) != 0 ? (StairsRight, StairsLeft) : (StairsLeft, StairsRight);

    /// The left upper tile of a thing (2 x 2 tiles).
    public static (int X, int Y) TileOf(BlueThing thing) => (Left + 2 * thing.X, TopRow + 2 * thing.Y);

    public Blueprint Copy() => new() { Name = Name, Author = Author, Floors = [.. Floors.Select(f => f.Copy())] };

    /// What this floor is for the rest of the tower.
    public FloorKind KindOf(int number) => this[number] is not { } floor ? FloorKind.Roof : floor.Find(Thing.Boss) != null ? FloorKind.Boss : floor.Find(Thing.Captain) != null ? FloorKind.Captain : FloorKind.Rooms;

    /// The building of a floor, or of the roof. Never null; what cannot stand is left out (the inspector says so).
    public Storey Make(int number)
    {
        var (up, down) = Stairs(number);
        int a = Left + 4 * down, b = Left + 4 * up;
        var floor = this[number];
        if (floor == null)
        {
            // (the look of the last floor goes on to the roof)
            var top = Storeys.Arena(s_section with { A = b, B = a, Look = s_looks[Floors.Count > 0 ? Floors[^1].Look % 10 : 0] }, true);
            Wall(top, GuestTower.PoleX / 8 - 1, GuestTower.PoleY / 8 - 2, 2, 2);   // the flag's stone
            top.AsAtFirst();
            return top;
        }
        var section = s_section with { Look = s_looks[floor.Look % s_looks.Length] };
        if (floor.Find(Thing.Boss) != null)
        {
            return Storeys.Roof(section with { B = a }, section with { A = b });
        }
        if (floor.Find(Thing.Captain) is { } captain)
        {
            return Storeys.Arena(section with { A = a, B = b }, false, captain.Kind == 0 ? 0 : captain.Kind % 3);
        }
        return Rooms(floor, section.Look, a, b);
    }

    private static Storey Rooms(BlueFloor floor, string look, int down, int up)
    {
        var s = new Storey { Beds = true, Look = look, Name = "blue " + floor.Shape.ToString().ToLowerInvariant(), Trick = floor.Machine is Trick.Crumble or Trick.Star or Trick.Belts or Trick.Ice or Trick.Blocks or Trick.Edge ? floor.Machine : Trick.None };
        Outline(s, floor.Shape).Walls();
        var good = SquaresOf(floor.Shape);
        for (int k = 0; k < Wide * High; k++)
        {
            if (good[k] && floor.Squares[k] == Ground.Hole)
            {
                s.Hole(Left + k % Wide * 4, TopRow + k / Wide * 4, 4, 4, true);
            }
        }
        s.StairsUp(up, Storeys.Top);
        s.StairsDown(down, Storeys.Top);
        s.Ledge();
        for (int k = 0; k < Wide * High; k++)
        {
            if (good[k] && floor.Squares[k] == Ground.Grass)
            {
                s.Grass(Left + k % Wide * 4, TopRow + k / Wide * 4, 4, 4);
            }
        }
        foreach (var thing in floor.Things)
        {
            Stand(s, thing);
        }
        TrickPlan.Build(s, floor, good);
        foreach (var thing in floor.Things)
        {
            var (x, y) = TileOf(thing);
            if (thing.What == Thing.Star && s.Trick == Trick.Star && s.IsFirm(x, y) && s.Inside(x, y, 2, 2))
            {
                s.Star(x, y);
            }
            else if (thing.What == Thing.Orb && s.Trick == Trick.Blocks && s.Inside(x, y, 2, 2))
            {
                s.AddOrb(x, y);
            }
        }
        Furnish(s, floor);
        if (s.Fields.Count > 0 || s.Orbs.Count > 0)
        {
            s.SetBlocks(0);
        }
        s.AsAtFirst();
        return s;
    }

    // what is a piece of the building, or stands in somebody's way
    private static void Stand(Storey s, BlueThing thing)
    {
        var (x, y) = TileOf(thing);
        if (!s.Inside(x, y, 2, 2))
        {
            return;
        }
        switch (thing.What)
        {
            case Thing.Torch:
                s.Torches.Add((x, y));
                s.Put(x, y, 2, 2);
                break;
            case Thing.Pot:
                s.Pots.Add((x, y));
                s.Put(x, y, 2, 2);
                break;
            case Thing.Chest:
                s.Chests.Add((x, y));
                s.Put(x, y, 2, 2);
                break;
            case Thing.Stone:
                // (the game's own stone block of this house; it keeps the wind off, too)
                s.Piece(1, 0x5e, x, y);
                s.Breaks.Add((x, y, 2, 2));
                s.Put(x, y, 2, 2);
                break;
            case Thing.Bush:
                // (a piece of a hedge, as it stands outside)
                for (int k = 0; k < 4; k++)
                {
                    s.Lawn.Add((y + k / 2) * N + x + k % 2);
                }
                s.Stamps.Add((2112, 1936, 16, 16, x * 8, y * 8));
                Wall(s, x, y, 2, 2);
                break;
            case Thing.Lamp when s.Torches.All(t => t != (x, y)):
                s.Put(x, y, 2, 2);
                break;
            case Thing.Foe:
                s.Foes.Add((x, y));
                break;
            default:
                if (Solids.Of(thing) is { } size)
                {
                    Wall(s, x, y, size.W, size.H);
                }
                break;
        }
    }

    // what stands there is in nobody's plan, and nobody walks through it
    private static void Wall(Storey s, int x, int y, int w, int h)
    {
        s.Put(x, y, w, h);
        for (int k = 0; k < w * h; k++)
        {
            s.Solid.Add((y + k / w) * N + x + k % w);
        }
    }

    // the tiles that the view draws because something of the house reaches over them
    private static void Furnish(Storey s, BlueFloor floor)
    {
        foreach (var thing in floor.Things)
        {
            if (HouseArt.Of(thing.What) is var (pad, dx, dy))
            {
                s.Built = floor;
                var (x, y) = TileOf(thing);
                for (int j = (y * 8 + dy) / 8; j <= (y * 8 + dy + pad.H - 1) / 8; j++)
                {
                    for (int i = (x * 8 + dx) / 8; i <= (x * 8 + dx + pad.W - 1) / 8; i++)
                    {
                        s.Furnished.Add(j * N + i);
                    }
                }
            }
        }
    }

    // ---- the outlines

    private static Storey Outline(Storey s, BlueShape shape)
    {
        const int x = Left, y = TopRow, w = 4 * Wide, h = 4 * High;
        return shape switch
        {
            BlueShape.Octagon => s.Hall(x, y, w, h, 12),
            // (two halls, and a door in the middle of the wall between them)
            BlueShape.Twin => s.Hall(x, y, 20, h, 8).Hall(x + 28, y, 20, h, 8).Way(x + 20, y + 16, 8, 8),
            BlueShape.Cross => s.Hall(x + 8, y, 32, 12).Hall(x, y + 12, w, 16).Hall(x + 8, y + 28, 32, 12),
            // (the walls of the shaft stand on its four middle squares, and in their middle is open air)
            BlueShape.Ring => s.Hall(x, y, w, h).Block(x + 16, y + 12, 16, 16),
            BlueShape.Platform => s.Hall(x, y, w, 8).Way(x + 20, y + 8, 8, 8).Open(x, y + 16, w, h - 16),
            _ => s.Hall(x, y, w, h),
        };
    }

    private static readonly bool[][] s_squares = new bool[Enum.GetValues<BlueShape>().Length][];

    /// Which squares of this outline are all floor: the ones that can be anything.
    public static bool[] SquaresOf(BlueShape shape)
    {
        int at = Math.Min((int)shape, s_squares.Length - 1);
        if (s_squares[at] is { } known)
        {
            return known;
        }
        var s = Outline(new Storey(), shape).Walls();
        var good = new bool[Wide * High];
        for (int k = 0; k < good.Length; k++)
        {
            int x = Left + k % Wide * 4, y = TopRow + k / Wide * 4;
            good[k] = Enumerable.Range(0, 16).All(i => s.At(x + i % 4, y + i / 4) == Storey.Floor && !s.Seam.ContainsKey((y + i / 4) * N + x + i % 4));
        }
        return s_squares[at] = good;
    }

    /// The bare outline, for the drawing board.
    public static Storey Bare(BlueFloor floor, int number)
    {
        var (up, down) = Stairs(number);
        return Rooms(new BlueFloor { Shape = floor.Shape, Look = floor.Look }, s_looks[floor.Look % s_looks.Length], Left + 4 * down, Left + 4 * up);
    }

    /// The machine a square belongs to.
    public static Trick MachineOf(Ground ground) => ground switch
    {
        Ground.Brittle => Trick.Crumble,
        Ground.StarFloor or Ground.StarSky => Trick.Star,
        Ground.BeltNorth or Ground.BeltSouth or Ground.BeltWest or Ground.BeltEast => Trick.Belts,
        Ground.Ice => Trick.Ice,
        Ground.BlockRed or Ground.BlockBlue => Trick.Blocks,
        _ => Trick.None,
    };

    public static Trick MachineOf(Thing thing) => thing switch { Thing.Star => Trick.Star, Thing.Orb => Trick.Blocks, _ => Trick.None };

    /// The stairs need these squares: plain floor, nothing on them.
    public static bool IsStairs(int column, int row) => row < 2 && (column == StairsLeft || column == StairsRight);

    /// The foes of a floor, the one with the key first: the first one gets the place that Goals gives the key to.
    public static void Staff(BlueFloor floor, List<PlannedFoe> plan)
    {
        int first = floor.Goal == Goal.Key ? Carrier(floor) : -1;
        for (int i = -1; i < floor.Things.Count; i++)
        {
            if ((i < 0 ? first : i == first ? -1 : i) is >= 0 and var at && floor.Things[at] is { What: Thing.Foe } foe && BlueFoes.Of(foe.Kind) is { } kind)
            {
                var (x, y) = TileOf(foe);
                plan.Add(new PlannedFoe { Kind = (int)kind.Id, X = x * 8, Y = y * 8 });
            }
        }
    }

    // ---- the goal

    /// What the goal is made of, as Goals wants it; null: nothing stands there for it. Takes the goal's lamps out of the way.
    public GoalSetup SetupOf(int number, Storey s)
    {
        if (this[number] is not { } floor || KindOf(number) != FloorKind.Rooms)
        {
            return null;
        }
        var m = new GoalSetup();
        foreach (var thing in floor.Things)
        {
            var at = TileOf(thing);
            switch (thing.What)
            {
                case Thing.Lamp:
                    m.Lamps.Add(at);
                    break;
                case Thing.Plate:
                    m.Plates.Add(at);
                    break;
                case Thing.Key:
                    m.Key = at;
                    break;
            }
        }
        m.Echo = m.Plates.Count == 2;
        m.Carried = floor.Goal == Goal.Key && Carrier(floor) >= 0;
        if (floor.Goal is not (Goal.Foes or Goal.Switch or Goal.Lamps or Goal.Key))
        {
            return m.Lamps.Count > 0 ? m : null;   // (lamps that are only there to be lit)
        }
        return m;
    }

    /// The foe that holds the key: the nearest one, when it stands right beside it. Which of the things; -1: it lies on the floor.
    public static int Carrier(BlueFloor floor)
    {
        if (floor.Find(Thing.Key) is not { } key)
        {
            return -1;
        }
        int best = -1, least = 4 * 4 + 1;
        for (int i = 0; i < floor.Things.Count; i++)
        {
            var t = floor.Things[i];
            int far = (t.X - key.X) * (t.X - key.X) + (t.Y - key.Y) * (t.Y - key.Y);
            if (t.What == Thing.Foe && far < least && BlueFoes.Of(t.Kind) is { Role: not FoeRole.Trap })
            {
                (best, least) = (i, far);
            }
        }
        return best;
    }
}

internal static class BlueFloors
{
    /// The first thing of this sort; null: none.
    public static BlueThing? Find(this BlueFloor floor, Thing what)
    {
        foreach (var thing in floor.Things)
        {
            if (thing.What == what)
            {
                return thing;
            }
        }
        return null;
    }

    /// The one of this sort at this tile; null: none.
    public static BlueThing? At(this BlueFloor floor, Thing what, (int X, int Y) tile)
    {
        foreach (var thing in floor.Things)
        {
            if (thing.What == what && Blueprint.TileOf(thing) == tile)
            {
                return thing;
            }
        }
        return null;
    }

    /// The same floor, piece by piece.
    public static bool IsLike(this BlueFloor a, BlueFloor b) =>
        (a.Shape, a.Look, a.Goal, a.Machine) == (b.Shape, b.Look, b.Goal, b.Machine) && a.Squares.AsSpan().SequenceEqual(b.Squares)
        && a.Things.Count == b.Things.Count && !a.Things.Where((t, i) => (t.What, t.X, t.Y, t.Kind) != (b.Things[i].What, b.Things[i].X, b.Things[i].Y, b.Things[i].Kind)).Any();

    public static BlueFloor Copy(this BlueFloor floor) => new()
    {
        Shape = floor.Shape, Look = floor.Look, Goal = floor.Goal, Machine = floor.Machine, Squares = (Ground[])floor.Squares.Clone(), Things = [.. floor.Things],
    };
}

/// How much floor the furniture of a house takes, in tiles from its left upper one. (What is not in here stands on 2 x 2.)
internal static class Solids
{
    public static (int W, int H)? Of(BlueThing thing) => thing.What switch
    {
        Thing.Vending or Thing.Jukebox => (4, 4),
        Thing.Bed => (4, 6),
        Thing.Gerald => (4, 4),
        Thing.Bench => (4, 2),
        Thing.Plant or Thing.Sign => (2, 2),
        _ => null,
    };

    /// What a thing takes on the drawing board, in half squares.
    public static (int W, int H) Board(Thing what) => Of(new BlueThing { What = what }) is { } size ? ((size.W + 1) / 2, (size.H + 1) / 2) : (1, 1);
}

internal static partial class TrickPlan
{
    /// The machine of a built floor: its squares, as the machine's own part knows them.
    public static void Build(Storey s, BlueFloor floor, bool[] good)
    {
        bool Is(int c, int r, Ground ground) => c is >= 0 and < Blueprint.Wide && r is >= 0 and < Blueprint.High && good[r * Blueprint.Wide + c] && floor.Squares[r * Blueprint.Wide + c] == ground;
        static IEnumerable<int> Tiles(int x, int y, int w, int h) => Enumerable.Range(0, w * h).Select(k => (y + k / w) * N + x + k % w);
        switch (s.Trick)
        {
            case Trick.Crumble:
                s.Grain = 16;
                foreach (var (c, r) in Squares(Ground.Brittle))
                {
                    for (int k = 0; k < 4; k++)
                    {
                        int x = Blueprint.Left + c * 4 + k % 2 * 2, y = Blueprint.TopRow + r * 4 + k / 2 * 2;
                        s.Square(x, y, Tiles(x, y, 2, 2).Where(t => s.M[t] == Storey.Floor), 3);
                    }
                }
                break;
            case Trick.Star:
                foreach (var ground in new[] { Ground.StarFloor, Ground.StarSky })
                {
                    foreach (var (c, r) in Squares(ground))
                    {
                        int x = Blueprint.Left + c * 4, y = Blueprint.TopRow + r * 4;
                        s.Square(x, y, Tiles(x, y, 4, 4).Where(t => s.M[t] == Storey.Floor), (byte)(ground == Ground.StarFloor ? 1 : 2));
                    }
                }
                break;
            case Trick.Ice:
                foreach (var (c, r) in Squares(Ground.Ice))
                {
                    foreach (int t in Tiles(Blueprint.Left + c * 4, Blueprint.TopRow + r * 4, 4, 4))
                    {
                        if (s.M[t] == Storey.Floor && !s.Rim.Contains(t))
                        {
                            s.Kind[t] = Storey.Frozen;
                        }
                    }
                }
                break;
            case Trick.Belts:
                s.Haste = .1f;
                for (int way = 0; way < 4; way++)
                {
                    foreach (var (c, r, w, h) in Pieces((Ground)((int)Ground.BeltNorth + way), way < 2))
                    {
                        Belt(s, Blueprint.Left + c * 4, Blueprint.TopRow + r * 4, w * 4, h * 4, way);
                    }
                }
                break;
            case Trick.Blocks:
                foreach (var ground in new[] { Ground.BlockRed, Ground.BlockBlue })
                {
                    foreach (var (c, r, w, h) in Pieces(ground, false))
                    {
                        s.AddField(Tiles(Blueprint.Left + c * 4, Blueprint.TopRow + r * 4, w * 4, h * 4).Where(t => s.M[t] == Storey.Floor && !s.Body.Contains(t)), (byte)(ground == Ground.BlockRed ? 5 : 6));
                    }
                }
                break;
            case Trick.Edge:
                // (two winds that take turns, from the sides: the one from below would blow everybody back to the stairs)
                s.Winds.Add((1, 0));
                s.Winds.Add((-1, 0));
                break;
        }

        IEnumerable<(int C, int R)> Squares(Ground ground)
        {
            for (int k = 0; k < Blueprint.Wide * Blueprint.High; k++)
            {
                if (Is(k % Blueprint.Wide, k / Blueprint.Wide, ground))
                {
                    yield return (k % Blueprint.Wide, k / Blueprint.Wide);
                }
            }
        }

        // whole rectangles of one sort, the long side first along its way
        List<(int C, int R, int W, int H)> Pieces(Ground ground, bool upright)
        {
            var all = new List<(int C, int R, int W, int H)>();
            var left = Squares(ground).ToHashSet();
            while (left.Count > 0)
            {
                var (c, r) = upright ? left.MinBy(q => q.C * 100 + q.R) : left.MinBy(q => q.R * 100 + q.C);
                int w = 1, h = 1;
                bool Row(int rows) => Enumerable.Range(c, w).All(i => left.Contains((i, r + rows)));
                bool Column(int columns) => Enumerable.Range(r, h).All(j => left.Contains((c + columns, j)));
                for (int turn = 0; turn < 2; turn++)
                {
                    if (upright == (turn == 0))
                    {
                        while (Row(h))
                        {
                            h++;
                        }
                    }
                    else
                    {
                        while (Column(w))
                        {
                            w++;
                        }
                    }
                }
                left.RemoveWhere(q => q.C >= c && q.C < c + w && q.R >= r && q.R < r + h);
                all.Add((c, r, w, h));
            }
            return all;
        }
    }

    // A band that may touch an edge: its frame keeps one tile from it, and where it runs to one it carries over it.
    private static void Belt(Storey s, int x, int y, int w, int h, int way)
    {
        bool Gone(int i, int j) => s.At(i, j) is Storey.Pit or Storey.Air || s.Rim.Contains(j * N + i);
        bool[] any = new bool[4], all = new bool[4];   // north, south, west, east
        for (int k = 0; k < 4; k++)
        {
            int n = k < 2 ? w : h;
            var side = Enumerable.Range(0, n).Select(i => k switch { 0 => Gone(x + i, y - 1), 1 => Gone(x + i, y + h), 2 => Gone(x - 1, y + i), _ => Gone(x + w, y + i) }).ToArray();
            (any[k], all[k]) = (side.Any(g => g), side.All(g => g));
        }
        if (any[0]) { y++; h--; }
        if (any[1]) { h--; }
        if (any[2]) { x++; w--; }
        if (any[3]) { w--; }
        if (w >= 2 && h >= 2)
        {
            var foes = s.Foes.ToArray();
            Lay(s, new Storey.Band(x, y, w, h, way, all[way]));
            s.Foes.Clear();
            s.Foes.AddRange(foes);   // (the builder put them there)
        }
    }
}
