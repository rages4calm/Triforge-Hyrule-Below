namespace HyruleBelow;

/// A landing of a cloud at an edge: where his feet's box stands on it (left upper tile), and where the sky is from there
/// (0 north, 1 east, 2 south, 3 west). Color: its flag on the riddle's floor, -1: none.
internal readonly record struct Dock(int X, int Y, int Way, int Color = -1)
{
    /// The middle of a cloud that lies there, in room pixels.
    public (float X, float Y) Rest => Way switch
    {
        0 => (X * 8 + 8, Y * 8 - 15),
        1 => (X * 8 + 38, Y * 8 + 8),
        2 => (X * 8 + 8, Y * 8 + 31),
        _ => (X * 8 - 22, Y * 8 + 8),
    };

    public (int X, int Y) Out => Way switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
}

/// A bell on its post (left upper tile of 2 x 2). It calls the cloud of this way, to that end of it (0 From, 1 To).
internal readonly record struct Bell(int X, int Y, int Way, int End);

/// A way of a cloud from dock to dock: its middle, one place for each pixel. Stands: clouds lie on all of it, a bridge.
internal sealed class Skyway
{
    public Dock From, To;
    public bool Stands;
    public List<(float X, float Y)> Path = new();

    /// Small thunderclouds that go to and fro across it: how far along the way (0 to 1), and at which moment.
    public readonly List<(float At, int Turn)> Storms = new();
}

// What the clouds' trick puts into a storey.
internal sealed partial class Storey
{
    public readonly List<Skyway> Skyways = new();
    public readonly List<Bell> Bells = new();

    /// The riddle's lights, and where each of them is (left upper tile).
    public readonly List<(int X, int Y)> Lights = new();

    /// What opens the stairs has to be here (tiles): over there, where only a cloud goes. Empty: anywhere.
    public readonly HashSet<int> Yonder = new();

    /// Here a cloud lands (left upper tile of 2 x 2): nothing else has its place there.
    public bool IsLanding(int x, int y) => Skyways.Exists(w => Math.Abs(w.From.X - x) < 4 && Math.Abs(w.From.Y - y) < 4 || Math.Abs(w.To.X - x) < 4 && Math.Abs(w.To.Y - y) < 4);
}

// Block 4: a band of sky lies between him and where he has to go. A bell at the edge calls a cloud, and it carries him over.
// All own plans are made for stairs down on the left and turned round when they are on the right.
internal static partial class TrickPlan
{
    private const int CloudTop = Storeys.Top + 4;   // the first row inside a hall

    /// Which way a bell's cloud goes on the riddle's floor: the docks' colours, as the gems of the lamps. 4: white, the stairs.
    public const int White = 4;

    private static Storey CloudOwn(ulong seed, int floor, Storeys.Section q)
    {
        int step = (floor - 1) % 10 + 1, block = (floor - 1) / 10;
        var r = new Rng(seed, floor, Rng.Purpose("clouds"));
        // (in the later blocks some floors are ordinary ones with a cloud in them, where such a gap fits: CloudFit)
        int card = Storeys.Card(seed, floor);
        bool wide = card < 100 ? q.Kind is Storeys.Shape.Twin or Storeys.Shape.Quad or Storeys.Shape.Cross : (Storeys.More)(card - 100) is Storeys.More.Chasm or Storeys.More.Zigzag;
        if (block > 3 && step is 1 or 2 or 3 or 9 && wide)
        {
            return null;
        }
        for (int turn = 0; turn < 40; turn++)
        {
            var c = new Sky(q, r) { Step = step };
            string name = step switch
            {
                1 => new[] { "piers", "shaft" }[(int)((seed + (ulong)block) % 2)],
                2 => new[] { "isle", "lookout" }[(int)((seed / 2 + (ulong)block) % 2)],
                3 => new[] { "houses", "balcony" }[(int)((seed / 3 + (ulong)block) % 2)],
                6 => "flags",
                7 => new[] { "bridge", "footbridge" }[(int)((seed / 2 + (ulong)block) % 2)],
                8 => "corner",
                _ => "chain",
            };
            c.S.Name = name;
            switch (name)
            {
                case "piers": Piers(c); break;
                case "shaft": Shaft(c); break;
                case "isle": Isle(c); break;
                case "lookout": Lookout(c); break;
                case "houses": Houses(c); break;
                case "balcony": Gallery(c); break;
                case "flags": Flags(c); break;
                case "bridge": Bridge(c); break;
                case "footbridge": Footbridge(c); break;
                case "corner": Corner(c); break;
                default: Chain(c); break;
            }
            if (c.Good(out string why))
            {
                return c.S;
            }
            Debug?.Invoke($"floor {floor} {name}: {why}");
        }
        return null;
    }

    /// A storey of clouds while it is planned: everything is said for "stairs down on the left".
    private sealed class Sky
    {
        public readonly Storey S;
        public readonly Rng R;
        public int Step;
        private readonly bool _turned;
        private readonly int _up, _down;
        private readonly List<(int X, int Y, int W, int H)> _places = new();   // where lamps, pots and chests may stand

        public Sky(Storeys.Section q, Rng r)
        {
            S = new Storey { Look = q.Look, Trick = Trick.Cloud };
            R = r;
            (_down, _up) = (q.A, q.B);
            _turned = q.A > q.B;
        }

        public int F(int x, int w) => _turned ? N - x - w : x;
        public void Hall(int x, int y, int w, int h, int cut = 0) => S.Hall(F(x, w), y, w, h, cut);
        public void Gate(int x, int y, int w = 8) => S.Way(F(x, w), y, w, 8);
        public void Open(int x, int y, int w, int h, bool dress = true)
        {
            S.Open(F(x, w), y, w, h);
            if (dress)
            {
                _places.Add((F(x, w), y, w, h));
            }
        }

        public void Hole(int x, int y, int w, int h) => S.Hole(F(x, w), y, w, h, true);
        public Dock Dock(int x, int y, int way, int color = -1) => new(F(x, 2), y, _turned && way is 1 or 3 ? 4 - way : way, color);
        public (int X, int Y) At(int x, int y) => (F(x, 2), y);

        /// The walls, the stairs. After the halls and platforms, before holes.
        public void Build()
        {
            S.Walls();
        }

        public void Stairs()
        {
            S.StairsUp(_up, Storeys.Top);
            S.StairsDown(_down, Storeys.Top);
            S.Ledge();
        }

        /// A cloud between two docks, with a bell at each: (x, y) of the bells.
        public Skyway Fly(Dock from, Dock to, (int X, int Y) bell, (int X, int Y) other, float bow = 0)
        {
            var way = new Skyway { From = from, To = to, Path = Way(S, from, to, bow) };
            S.Skyways.Add(way);
            S.Ferries.Add(((from.X, from.Y), (to.X, to.Y)));
            Ring(bell, S.Skyways.Count - 1, 0);
            Ring(other, S.Skyways.Count - 1, 1);
            return way;
        }

        public void Ring((int X, int Y) bell, int way, int end)
        {
            S.Bells.Add(new Bell(bell.X, bell.Y, way, end));
            S.Put(bell.X, bell.Y, 2, 2);
        }

        public void Yonder(int x, int y, int w, int h)
        {
            x = F(x, w);
            for (int k = 0; k < w * h; k++)
            {
                S.Yonder.Add((y + k / w) * N + x + k % w);
            }
        }

        /// Lamps, pots, a chest, places for foes: where they leave the ways free. And is all of it as it has to be?
        public bool Good(out string why)
        {
            why = "a way of a cloud";
            if (S.Skyways.Exists(w => w.Path == null))
            {
                return false;
            }
            why = "not whole";
            if (!S.Whole(out _))
            {
                return false;
            }
            Furnish(S, R, _places);
            why = "not whole after all";
            if (!S.Whole(out _) || !S.Roomy() || S.Pockets() > 0)
            {
                why += $" ({S.Whole(out _)} {S.Roomy()} {S.Pockets()})";
                return false;
            }
            why = "too few places";
            return S.Foes.Count >= 3;
        }
    }

    // two by two tiles are free here, with so much floor around them, and no dock is near
    private static bool Free(Storey s, int x, int y, int room)
    {
        for (int j = y - room; j < y + 2 + room; j++)
        {
            for (int i = x - room; i < x + 2 + room; i++)
            {
                int t = j * N + i;
                if (s.At(i, j) != Storey.Floor || s.Rim.Contains(t) || s.Body.Contains(t) || s.Taken.Contains(t))
                {
                    return false;
                }
            }
        }
        bool Near((int X, int Y) stairs) => y < Storeys.Top + 11 && x > stairs.X - 4 && x < stairs.X + 6;
        if (Near(s.Down) || Near(s.Up))
        {
            return false;
        }
        foreach (var way in s.Skyways)
        {
            foreach (var dock in new[] { way.From, way.To })
            {
                if (Math.Abs(x - dock.X) < 6 && Math.Abs(y - dock.Y) < 6)
                {
                    return false;
                }
            }
        }
        return s.Lights.All(l => Math.Abs(x - l.X) > 3 || Math.Abs(y - l.Y) > 3);
    }

    private static void Furnish(Storey s, Rng r, List<(int X, int Y, int W, int H)> places)
    {
        void Take(int x, int y, int more)
        {
            for (int j = y - more; j < y + 2 + more; j++)
            {
                for (int i = x - more; i < x + 2 + more; i++)
                {
                    s.Taken.Add(j * N + i);
                }
            }
        }
        int rooms = s.Rooms();
        bool Stand(int x, int y)
        {
            var own = Enumerable.Range(0, 4).Select(k => (y + k / 2) * N + x + k % 2).ToArray();
            s.Body.UnionWith(own);
            if (s.Rooms() <= rooms && s.Whole(out _))
            {
                return true;
            }
            s.Body.ExceptWith(own);
            return false;
        }
        // lamps in the corners of the platforms, two or four in all, mirrored on each of them
        int lamps = 0;
        foreach (var (x, y, w, h) in places.OrderBy(p => p.X))
        {
            foreach (int row in r.Chance(50) ? new[] { y + 1, y + h - 3 } : [y + h - 3, y + 1])
            {
                var pair = new[] { (X: x + 1, Y: row), (X: x + w - 3, Y: row) };
                if (lamps < 6 && w >= 10 && pair.All(p => Free(s, p.X, p.Y, 1)))
                {
                    foreach (var p in pair)
                    {
                        if (Stand(p.X, p.Y))
                        {
                            s.Torches.Add(p);
                            Take(p.X, p.Y, 1);
                            lamps++;
                        }
                    }
                    break;
                }
            }
        }
        // a chest, on a platform and in its middle if there is room
        for (int k = 0; k < 80 && s.Chests.Count == 0 && places.Count > 0; k++)
        {
            var (x, y, w, h) = places[^1];
            int cx = k < 8 ? x + w / 2 - 1 : x + r.Range(2, w - 4), cy = k < 8 ? y + h / 2 - 1 + k / 2 : y + r.Range(2, h - 5);
            if ((!Storey.SureChests || s.IsSure(cx, cy)) && Free(s, cx, cy, 1) && Free(s, cx, cy + 2, 0) && s.Stand(cx, cy + 2) && Stand(cx, cy))
            {
                s.Chests.Add((cx, cy));
                Take(cx, cy, 1);
                Take(cx, cy + 2, 1);
            }
        }
        // pots along the walls
        for (int k = 0, left = 2 * r.Range(1, 2); k < 60 && left > 0; k++)
        {
            int x = r.Range(8, 54), y = CloudTop + r.Range(0, 34);
            bool gate = s.NearWall(x - 4, y, 3) && s.NearWall(x + 4, y, 3) && y > CloudTop + 4;   // (none in a gate)
            if (!gate && Free(s, x, y, 0) && s.NearWall(x, y, 1) && !Enumerable.Range(0, 16).Any(n => s.At(x - 1 + n % 4, y - 1 + n / 4) is Storey.Air or Storey.Pit) && Stand(x, y))
            {
                s.Pots.Add((x, y));
                Take(x, y, 0);
                left--;
            }
        }
        for (int k = 0; k < 900 && s.Foes.Count < 6; k++)
        {
            int x = r.Range(5, 57), y = CloudTop + r.Range(4, 44);
            if (Free(s, x, y, 1))
            {
                s.Foes.Add((x, y));
                Take(x, y, 2);
            }
        }
    }

    // ---- the plans

    // A gatehouse, its middle broken: the way from one stair to the other leads outside. (The platforms begin at row 28.)
    private static void Gatehouse(Sky c, bool broken = true)
    {
        c.Hall(8, CloudTop, 48, 8);
        c.Gate(14, CloudTop + 8);
        if (broken)
        {
            c.Gate(42, CloudTop + 8);
        }
    }

    // two piers, and nothing but sky from one to the other
    private static void Piers(Sky c)
    {
        Gatehouse(c);
        int a = c.R.Even(12, 18), b = c.R.Even(12, 18);
        c.Open(8, 28, 18, a);
        c.Open(38, 28, 18, b);
        c.Build();
        c.Hole(28, CloudTop, 8, 8);
        c.Stairs();
        c.Fly(c.Dock(16, 26 + a, 2), c.Dock(46, 26 + b, 2), c.At(20, 25 + a), c.At(42, 25 + b), 20);
    }

    // one great hall, and a shaft right through it: the cloud comes up from below
    private static void Shaft(Sky c)
    {
        c.Hall(8, CloudTop, 48, 42, 6);
        c.Build();
        c.Hole(28, CloudTop, 8, 8);
        c.Hole(22, CloudTop + 8, 20, 34);
        c.Stairs();
        int a = c.R.Range(38, 44), b = c.R.Range(24, 28);
        c.Fly(c.Dock(20, a, 1), c.Dock(42, b, 3), c.At(19, a - 4), c.At(43, b + 4));
    }

    // the stairs are here, what opens them lies on an island over there
    private static void Isle(Sky c)
    {
        Gatehouse(c, false);
        int h = c.R.Even(10, 14), y = c.R.Even(40, 42);
        c.Open(8, 28, 18, h);
        Land(c, 36, y, 22, 56 - y, c.R.Below(3));
        c.Build();
        c.Stairs();
        c.Yonder(36, y, 22, 56 - y);
        c.Fly(c.Dock(24, 31, 1), c.Dock(46, y, 0), c.At(23, 35), c.At(50, y + 1), 0);
    }

    // a lookout before the gate; the island lies far out in the south
    private static void Lookout(Sky c)
    {
        c.Hall(8, CloudTop, 48, 8);
        c.Gate(28, CloudTop + 8);
        c.Open(20, 28, 24, 8);
        int w = c.R.Even(22, 28);
        Land(c, 32 - w / 2, 45, w, 12, c.R.Below(2) * 2);
        c.Build();
        c.Stairs();
        c.Yonder(32 - w / 2, 45, w, 12);
        c.Fly(c.Dock(42, 31, 1), c.Dock(30 + w / 2, 50, 1), c.At(41, 33), c.At(29 + w / 2, 46), 16);
    }

    // two houses with a hall each
    private static void Houses(Sky c)
    {
        int h = c.R.Even(16, 20), y = CloudTop + h + 8;
        c.Hall(8, CloudTop, 20, h, 0);
        c.Hall(36, CloudTop, 20, h, 0);
        c.Gate(14, CloudTop + h);
        c.Gate(42, CloudTop + h);
        c.Open(8, y, 18, 10);
        c.Open(38, y, 18, 10);
        c.Build();
        c.Stairs();
        c.Fly(c.Dock(16, y + 8, 2), c.Dock(46, y + 8, 2), c.At(20, y + 7), c.At(42, y + 7), 14);
    }

    // a small house, a long one, and its balcony deep in the south
    private static void Gallery(Sky c)
    {
        int h = c.R.Even(22, 26), y = CloudTop + h + 8;
        c.Hall(8, CloudTop, 20, 8);
        c.Hall(36, CloudTop, 20, h);
        c.Gate(14, CloudTop + 8);
        c.Gate(42, CloudTop + h);
        c.Open(6, 28, 20, 12);
        c.Open(38, y, 20, Math.Min(12, 57 - y));
        c.Build();
        c.Stairs();
        c.Fly(c.Dock(15, 38, 2), c.Dock(38, y + 4, 3), c.At(19, 37), c.At(39, y + 8), 10);
    }

    // clouds lie from pier to pier as a bridge, and the foes come over it. The bell sends them away.
    private static void Bridge(Sky c)
    {
        Gatehouse(c);
        int a = c.R.Even(20, 24), b = c.R.Even(20, 24), y = 28 + c.R.Range(8, 10);
        c.Open(8, 28, 18, a);
        c.Open(38, 28, 18, b);
        c.Build();
        c.Hole(28, CloudTop, 8, 8);
        c.Stairs();
        Stand(c, c.Dock(24, y, 1), c.Dock(38, y, 3), c.At(23, y - 4), c.At(39, y - 4));
    }

    private static void Footbridge(Sky c)
    {
        c.Hall(8, CloudTop, 48, 8);
        c.Gate(28, CloudTop + 8);
        c.Open(16, 28, 32, 8);
        c.Open(12, 46, 40, 11);
        c.Build();
        c.Stairs();
        c.Yonder(12, 46, 40, 11);
        int x = c.R.Of(new[] { 20, 30, 40 });
        Stand(c, c.Dock(x, 34, 2), c.Dock(x, 46, 0), c.At(x + (x > 30 ? -4 : 4), 33), c.At(x + (x > 30 ? -4 : 4), 47));
    }

    private static void Stand(Sky c, Dock from, Dock to, (int X, int Y) bell, (int X, int Y) other)
    {
        var way = c.Fly(from, to, bell, other);
        way.Stands = true;
        way.Path = Straight((from.X * 8 + 8 + from.Out.X * 8, from.Y * 8 + 8 + from.Out.Y * 8), (to.X * 8 + 8 + to.Out.X * 8, to.Y * 8 + 8 + to.Out.Y * 8));
    }

    // the brave floor: around the tower's corner, and thunder on the way
    private static void Corner(Sky c)
    {
        c.Hall(8, CloudTop, 48, 8);
        c.Hall(30, CloudTop + 8, 4, 24);
        c.Gate(12, CloudTop + 8, 6);
        c.Gate(46, CloudTop + 8, 6);
        int a = c.R.Even(8, 10);
        c.Open(6, 28, 16, a);
        c.Open(42, 28, 16, a);
        c.Build();
        c.Hole(28, CloudTop, 8, 8);
        c.Hole(30, CloudTop + 8, 4, 24);
        c.Stairs();
        var way = c.Fly(c.Dock(12, 26 + a, 2), c.Dock(50, 26 + a, 2), c.At(16, 25 + a), c.At(46, 25 + a), 0);
        int turn = c.R.Below(200);
        foreach (float at in new[] { .24f, .42f, .60f, .78f })
        {
            way.Storms.Add((at + c.R.Below(5) / 100f, turn += 70));
        }
    }

    // from cloud to cloud, an island in the middle of the sky
    private static void Chain(Sky c)
    {
        Gatehouse(c);
        c.Open(8, 28, 18, 8);
        c.Open(38, 28, 18, 8);
        int form = c.R.Below(3), w = c.R.Even(20, 24), x = 32 - w / 2;
        Land(c, x, 44, w, 13, form);
        c.Build();
        c.Hole(28, CloudTop, 8, 8);
        c.Stairs();
        c.Yonder(x, 44, w, 13);
        var one = c.Fly(c.Dock(14, 34, 2), c.Dock(x, 50, 3), c.At(18, 33), c.At(x + 1, 46), 0);
        var two = c.Fly(c.Dock(x + w - 2, 50, 1), c.Dock(48, 34, 2), c.At(x + w - 3, 46), c.At(44, 33), 0);
        one.Storms.Add((.5f, c.R.Below(200)));
        two.Storms.Add((.5f, c.R.Below(200)));
    }

    // an island: whole, with a hole in it, with its corners broken off
    private static void Land(Sky c, int x, int y, int w, int h, int form)
    {
        if (form == 2)
        {
            c.Open(x + 4, y, w - 8, h, false);
            c.Open(x, y + 2, w, h - 4);
            return;
        }
        c.Open(x, y, w, h);
    }

    // ---- the riddle: five docks, one cloud. A bell calls it here, and it goes to the dock with the flag of the bell's colour.

    private static void Flags(Sky c)
    {
        c.S.IsRiddle = true;
        c.Hall(8, CloudTop, 48, 8);
        c.Gate(28, CloudTop + 8);
        c.Open(20, 28, 24, 8);
        c.Open(4, 32, 13, 11, false);
        c.Open(47, 32, 13, 11, false);
        c.Open(12, 47, 16, 10, false);
        c.Open(36, 47, 16, 10, false);
        c.Build();
        c.Stairs();
        // the colours of the four islands by chance
        var colors = Shuffled([0, 1, 2, 3], c.R);
        Dock[] docks = [c.Dock(31, 34, 2, White), c.Dock(15, 36, 1, colors[0]), c.Dock(47, 36, 3, colors[1]), c.Dock(19, 47, 0, colors[2]), c.Dock(43, 47, 0, colors[3])];
        (int X, int Y)[][] bells = [[c.At(25, 33), c.At(37, 33)], [c.At(14, 33), c.At(14, 40)], [c.At(48, 33), c.At(48, 40)], [c.At(13, 48), c.At(25, 48)], [c.At(37, 48), c.At(49, 48)]];
        (int X, int Y)[] lights = [default, c.At(7, 37), c.At(55, 37), c.At(19, 53), c.At(43, 53)];
        for (int turn = 0; turn < 3000; turn++)
        {
            // from every place one bell or two, each to another place; three islands have a light
            var goes = new int[5][];
            for (int p = 0; p < 5; p++)
            {
                var to = Shuffled([.. Enumerable.Range(0, 5).Where(k => k != p)], c.R);
                goes[p] = [.. to.Take(p == 0 || c.R.Chance(65) ? 2 : 1)];
            }
            int dark = c.R.Range(1, 4);
            if (Rides(goes, dark) is not { } best || best.Count is < 5 or > 7)
            {
                continue;
            }
            for (int p = 0; p < 5; p++)
            {
                for (int k = 0; k < goes[p].Length; k++)
                {
                    var way = new Skyway { From = docks[p], To = docks[goes[p][k]] };
                    way.Path = Way(c.S, way.From, way.To, 0);
                    c.S.Skyways.Add(way);
                    c.S.Ferries.Add(((way.From.X, way.From.Y), (way.To.X, way.To.Y)));
                    c.Ring(bells[p][goes[p].Length == 1 ? c.R.Below(2) : k], c.S.Skyways.Count - 1, 0);
                    if (p > 0 && p != dark && k == 0)
                    {
                        c.S.Lights.Add(lights[p]);
                    }
                }
            }
            // (for the robot: the ways one after the other)
            foreach (var (p, k) in best)
            {
                c.S.Answer.Add((goes.Take(p).Sum(g => g.Length) + k, 0));
            }
            return;
        }
    }

    // The fewest rides that fetch the three lights and come back to the stairs: (place, which of its bells). Null: there is
    // a place from which he does not get everywhere.
    private static List<(int Place, int Bell)> Rides(int[][] goes, int dark)
    {
        for (int p = 0; p < 5; p++)
        {
            int seen = 1 << p;
            for (int k = 0; k < 5; k++)
            {
                for (int from = 0; from < 5; from++)
                {
                    seen |= (seen >> from & 1) != 0 ? goes[from].Aggregate(0, (bits, to) => bits | 1 << to) : 0;
                }
            }
            if (seen != 31)
            {
                return null;
            }
        }
        int all = 30 & ~(1 << dark);
        var before = new Dictionary<(int Place, int Got), (int Place, int Got, int Bell)> { [(0, 0)] = (-1, 0, 0) };
        var next = new Queue<(int Place, int Got)>([(0, 0)]);
        while (next.TryDequeue(out var at))
        {
            if (at == (0, all))
            {
                var rides = new List<(int, int)>();
                for (var step = before[at]; step.Place >= 0; step = before[(step.Place, step.Got)])
                {
                    rides.Insert(0, (step.Place, step.Bell));
                }
                return rides;
            }
            for (int k = 0; k < goes[at.Place].Length; k++)
            {
                int to = goes[at.Place][k];
                if (before.TryAdd((to, at.Got | 1 << to & all), (at.Place, at.Got, k)))
                {
                    next.Enqueue((to, at.Got | 1 << to & all));
                }
            }
        }
        return null;
    }

    private static int[] Shuffled(int[] all, Rng r)
    {
        for (int k = all.Length - 1; k > 0; k--)
        {
            int j = r.Below(k + 1);
            (all[k], all[j]) = (all[j], all[k]);
        }
        return all;
    }

    // ---- a cloud's way

    private static List<(float X, float Y)> Straight((float X, float Y) a, (float X, float Y) b) => Even([a, b]);

    // from dock to dock through the open, well away from walls and platforms; bow: so far it swings out of the straight line
    private static List<(float X, float Y)> Way(Storey s, Dock from, Dock to, float bow)
    {
        // tiles to the nearest stone
        var far = new int[N * N];
        Array.Fill(far, 99);
        var next = new Queue<int>();
        for (int t = 0; t < N * N; t++)
        {
            if (s.M[t] is Storey.Floor or Storey.Wall)
            {
                far[t] = 0;
                next.Enqueue(t);
            }
        }
        while (next.TryDequeue(out int t))
        {
            for (int k = 0; k < 9; k++)
            {
                int x = t % N + k % 3 - 1, y = t / N + k / 3 - 1;
                if (x is >= 0 and < N && y is >= 0 and < N && far[y * N + x] > far[t] + 1)
                {
                    far[y * N + x] = far[t] + 1;
                    next.Enqueue(y * N + x);
                }
            }
        }
        static int Tile((float X, float Y) p) => (int)(p.Y / 8) * N + (int)(p.X / 8);
        int start = Tile(from.Rest), goal = Tile(to.Rest);
        var cost = new float[N * N];
        var back = new int[N * N];
        Array.Fill(cost, float.MaxValue);
        cost[start] = 0;
        var open = new PriorityQueue<int, float>();
        open.Enqueue(start, 0);
        while (open.TryDequeue(out int t, out float at))
        {
            if (t == goal)
            {
                break;
            }
            if (at > cost[t])
            {
                continue;
            }
            for (int k = 0; k < 9; k++)
            {
                int x = t % N + k % 3 - 1, y = t / N + k / 3 - 1, n = y * N + x;
                if (k == 4 || x is < 5 or > 58 || y is < 4 or > 59 || far[n] < 2)
                {
                    continue;
                }
                float more = (k % 2 == 0 ? 1.42f : 1) * far[n] switch { 2 => 6, 3 => 2.5f, 4 => 1.3f, _ => 1 };
                if (at + more < cost[n])
                {
                    cost[n] = at + more;
                    back[n] = t;
                    open.Enqueue(n, at + more);
                }
            }
        }
        if (cost[goal] == float.MaxValue)
        {
            return null;
        }
        var way = new List<(float X, float Y)> { to.Rest, (to.Rest.X + 10 * to.Out.X, to.Rest.Y + 10 * to.Out.Y) };
        for (int t = goal; t != start; t = back[t])
        {
            way.Add((t % N * 8 + 4, t / N * 8 + 4));
        }
        way.Add((from.Rest.X + 10 * from.Out.X, from.Rest.Y + 10 * from.Out.Y));
        way.Add(from.Rest);
        way.Reverse();
        // the corners of the tiles go, the bow comes
        way = Even(way);
        for (int turn = 0; turn < 160; turn++)
        {
            var soft = way.ToArray();
            const int wide = 6;
            for (int k = 1; k < way.Count - 1; k++)
            {
                int d = Math.Min(wide, Math.Min(k, way.Count - 1 - k));
                soft[k] = ((way[k - d].X + way[k + d].X + way[k].X) / 3, (way[k - d].Y + way[k + d].Y + way[k].Y) / 3);
            }
            way = [.. soft];
        }
        var (ax, ay) = way[0];
        var (bx, by) = way[^1];
        float length = MathF.Max(1, MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay))), sx = -(by - ay) / length, sy = (bx - ax) / length;
        if (sy < 0 || sy == 0 && sx < 0)
        {
            (sx, sy) = (-sx, -sy);   // (to the south: there is the most sky)
        }
        for (; bow >= 4; bow /= 2)
        {
            var bent = way.Select((p, k) => (X: p.X + sx * bow * MathF.Sin(MathF.PI * k / (way.Count - 1)), Y: p.Y + sy * bow * MathF.Sin(MathF.PI * k / (way.Count - 1)))).ToList();
            if (bent.Skip(20).SkipLast(20).All(p => p.X is > 34 and < 478 && p.Y is > 30 and < 470 && far[Tile(p)] >= 3))
            {
                return Even(bent);
            }
        }
        return Even(way);
    }

    // the same line with a place for each pixel of its length
    private static List<(float X, float Y)> Even(List<(float X, float Y)> way)
    {
        var even = new List<(float X, float Y)> { way[0] };
        float left = 1;
        for (int k = 1; k < way.Count; k++)
        {
            var (ax, ay) = way[k - 1];
            float dx = way[k].X - ax, dy = way[k].Y - ay, length = MathF.Sqrt(dx * dx + dy * dy), at = left;
            for (; at <= length; at++)
            {
                even.Add((ax + dx * at / length, ay + dy * at / length));
            }
            left = at - length;
        }
        even.Add(way[^1]);
        return even;
    }

    // ---- an ordinary plan: a deep strip of its floor falls out of it, and clouds go over the gap

    private static bool CloudFit(Storey s, ulong seed, int floor)
    {
        var r = new Rng(seed, floor, Rng.Purpose("clouds in it"));
        var was = (byte[])s.M.Clone();
        bool[] ground = new bool[C * C], holds = new bool[C * C];
        for (int t = 0; t < N * N; t++)
        {
            int c = (t >> 7) * C + ((t & 63) >> 1);
            if (s.M[t] == Storey.Floor)
            {
                ground[c] = true;
                holds[c] |= !IsBare(s, t & 63, t >> 6);
            }
        }
        int rooms = s.Rooms();
        for (int turn = 0; turn < 9; turn++)
        {
            int deep = 6 - turn / 3;
            var gone = new HashSet<int>();
            if (!Cut(s, r, deep, ground, holds, gone))
            {
                Debug?.Invoke($"floor {floor} {s.Name}: no strip of {2 * deep}");
                continue;
            }
            foreach (int c in gone)
            {
                s.Hole(c % C * 2, c / C * 2, 2, 2);
                for (int k = 0; k < 4; k++)
                {
                    int t = (c / C * 2 + k / 2) * N + c % C * 2 + k % 2;
                    s.M[t] = s.M[t] == Storey.Floor ? Storey.Pit : s.M[t];
                }
            }
            Trim(s);
            s.Ledge();
            s.Foes.RemoveAll(f => !Enumerable.Range(0, 16).All(k => s.At(f.X - 1 + k % 4, f.Y - 1 + k / 4) == Storey.Floor && !s.Rim.Contains((f.Y - 1 + k / 4) * N + f.X - 1 + k % 4)));
            bool joined = Join(s, rooms);
            Debug?.Invoke($"floor {floor} {s.Name}, a gap of {2 * deep}: {gone.Count} stones, joined {joined}, ways {s.Skyways.Count}, docks {Docks(s).Count()}, whole {s.Whole(out _)}, roomy {s.Roomy()}, pockets {s.Pockets()}, foes {s.Foes.Count}");
            if (joined && s.Whole(out _) && s.Roomy() && s.Pockets() == 0 && s.Foes.RemoveAll(f => !s.Reached[f.Y * N + f.X]) >= 0 && s.Foes.Count >= 3)
            {
                return true;
            }
            Clear(s);
            ClearClouds(s);
            was.CopyTo(s.M, 0);
        }
        return false;
    }

    // small pieces the gap has cut off, with nothing on them, fall too
    private static void Trim(Storey s)
    {
        var seen = new bool[N * N];
        for (int i = 0; i < N * N; i++)
        {
            if (seen[i] || s.M[i] != Storey.Floor)
            {
                continue;
            }
            var piece = new List<int>();
            var next = new Stack<int>([i]);
            seen[i] = true;
            while (next.TryPop(out int t))
            {
                piece.Add(t);
                foreach (int n in new[] { t - 1, t + 1, t - N, t + N })
                {
                    if (n is >= 0 and < N * N && !seen[n] && s.M[n] == Storey.Floor)
                    {
                        seen[n] = true;
                        next.Push(n);
                    }
                }
            }
            if (piece.Count < 120 && !piece.Any(t => s.Body.Contains(t) || s.Seam.ContainsKey(t)) && !piece.Contains((s.Down.Y + 6) * N + s.Down.X + 1) && !piece.Contains((s.Up.Y + 6) * N + s.Up.X + 1))
            {
                foreach (int t in piece)
                {
                    s.M[t] = Storey.Pit;
                }
            }
        }
    }

    private static void ClearClouds(Storey s)
    {
        foreach (var bell in s.Bells)
        {
            for (int k = 0; k < 4; k++)
            {
                s.Body.Remove((bell.Y + k / 2) * N + bell.X + k % 2);
            }
        }
        s.Bells.Clear();
        s.Skyways.Clear();
        s.Rim.Clear();
        s.Foot.Clear();
        s.Ledge();
    }

    // clouds from what he can reach to what he cannot, until all of it is one
    private static bool Join(Storey s, int rooms)
    {
        for (int turn = 0; turn < 3; turn++)
        {
            s.Whole(out _);
            var here = s.Reached;
            if (here.Length > 0 && Enumerable.Range(0, N * N).All(i => here[i] || !s.Stand(i % N, i / N)))
            {
                return turn > 0;
            }
            var docks = Docks(s).ToList();
            var best = (from a in docks where here[a.Y * N + a.X] from b in docks where !here[b.Y * N + b.X]
                        let dx = Math.Abs(a.Rest.X - b.Rest.X) let dy = Math.Abs(a.Rest.Y - b.Rest.Y)
                        where dx + dy > 24
                        orderby Math.Abs(dx + dy - 130) select (a, b)).Take(12);
            bool done = false;
            foreach (var (a, b) in best)
            {
                if (Way(s, a, b, 0) is not { } path || BellAt(s, a, rooms + turn + 1) is not { } bell || BellAt(s, b, rooms + turn + 1) is not { } other)
                {
                    continue;
                }
                s.Skyways.Add(new Skyway { From = a, To = b, Path = path });
                s.Ferries.Add(((a.X, a.Y), (b.X, b.Y)));
                s.Bells.Add(new Bell(bell.X, bell.Y, s.Skyways.Count - 1, 0));
                s.Bells.Add(new Bell(other.X, other.Y, s.Skyways.Count - 1, 1));
                s.Put(bell.X, bell.Y, 2, 2);
                s.Put(other.X, other.Y, 2, 2);
                done = true;
                break;
            }
            if (!done)
            {
                return false;
            }
        }
        return false;
    }

    // straight edges, four tiles and more long, with firm ground behind them and nothing but air before them
    private static IEnumerable<Dock> Docks(Storey s)
    {
        for (int y = CloudTop + 4; y < N - 4; y++)
        {
            for (int x = 4; x < N - 4; x++)
            {
                if (!s.Stand(x, y))
                {
                    continue;
                }
                for (int way = 0; way < 4; way++)
                {
                    var dock = new Dock(x, y, way);
                    var (ox, oy) = dock.Out;
                    bool good = true;
                    for (int along = -1; along < 3 && good; along++)
                    {
                        for (int deep = -4; deep < 7 && good; deep++)
                        {
                            // (deep 0: the outermost row of the floor)
                            int i = ox != 0 ? (ox > 0 ? x + 1 + deep : x - deep) : x + along, j = oy != 0 ? (oy > 0 ? y + 1 + deep : y - deep) : y + along;
                            int t = j * N + i;
                            good = deep <= 0 ? s.At(i, j) == Storey.Floor && !s.Rim.Contains(t) && !s.Body.Contains(t) : s.At(i, j) is Storey.Air or Storey.Pit && i is > 0 and < N && j is > 0 and < N;
                        }
                    }
                    if (good)
                    {
                        yield return dock;
                    }
                }
            }
        }
    }

    // a place for a bell beside a dock, a little behind the edge
    private static (int X, int Y)? BellAt(Storey s, Dock dock, int rooms)
    {
        foreach (int side in new[] { 4, -4, 5, -5 })
        {
            foreach (int deep in new[] { 1, 2, 3 })
            {
                int x = dock.X + (dock.Out.X != 0 ? -deep * dock.Out.X : side), y = dock.Y + (dock.Out.Y != 0 ? -deep * dock.Out.Y : side);
                bool firm = Enumerable.Range(0, 16).All(k => s.At(x - 1 + k % 4, y - 1 + k / 4) == Storey.Floor) && Enumerable.Range(0, 4).All(k => IsBare(s, x + k % 2, y + k / 2));
                if (!firm)
                {
                    continue;
                }
                s.Put(x, y, 2, 2);
                bool open = s.Rooms() <= rooms;
                for (int k = 0; k < 4; k++)
                {
                    s.Body.Remove((y + k / 2) * N + x + k % 2);
                }
                if (open)
                {
                    return (x, y);
                }
            }
        }
        return null;
    }

    // the captain's platform: a bell at its far edge, nothing sails here. Who hears it stands still for a while (Parts/Ferry).
    private static void CloudArena(Storey s, ulong seed, int floor)
    {
        for (int y = N - 4; y > CloudTop + 20; y--)
        {
            if (Enumerable.Range(0, 36).All(k => s.At(29 + k % 6, y - 2 + k / 6) == Storey.Floor && !s.Rim.Contains((y - 2 + k / 6) * N + 29 + k % 6)))
            {
                s.Put(31, y, 2, 2);
                s.Bells.Add(new Bell(31, y, -1, 0));
                return;
            }
        }
    }
}
