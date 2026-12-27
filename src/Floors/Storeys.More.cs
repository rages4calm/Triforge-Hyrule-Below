namespace HyruleBelow;

// The second set of floors: sixteen plans that do not follow the block's outline, and the order in which plans come.
internal static partial class Storeys
{
    public enum More { Wheel, Chasm, Spiral, Islands, Pillars, Balcony, Plus, Keep, Zigzag, Chess, Broken, Hourglass, Terrace, Window, Horseshoe, Blocks }

    /// The plan of a floor: 0-99 one of the block's own, 100 on one of More. No plan comes again within eight floors.
    public static int Card(ulong seed, int floor)
    {
        var r = new Rng(seed, 0, 77);
        int kinds = Enum.GetValues<More>().Length;
        var last = new List<int>();
        for (int f = 1; ; f++)
        {
            int section = (f - 1) / 10, step = f % 10;
            if (step is 0 or 5)
            {
                continue;
            }
            int own = Plan(seed, section, [""]).Kind switch { Shape.Twin or Shape.Cross => 3, Shape.Quad => 4, _ => 6 };
            var free = new List<int>();
            // floor 1 has solid ground under it and no holes: one of the block's own; later about every third
            if (f == 1 || r.Below(3) == 0)
            {
                free.AddRange(Enumerable.Range(0, own).Where(k => !last.TakeLast(own - 1).Contains(k)));
                free.RemoveAll(k => last.TakeLast(7).Contains(k) && free.Count > 1);
            }
            if (free.Count == 0)
            {
                free.AddRange(Enumerable.Range(100, kinds).Where(k => !last.TakeLast(9).Contains(k)));
            }
            int card = free[r.Below(free.Count)];
            if (f == floor)
            {
                return card;
            }
            last.Add(card);
        }
    }

    private sealed class Draft
    {
        public readonly List<(int X, int Y, int W, int H)> Holes = new(), Lands = new();
        public readonly List<(int X, int Y)> Chests = new(), Columns = new();
        public void Hole(int x, int y, int w, int h) => Holes.Add((x, y, w, h));
        public void Land(int x, int y, int w, int h) => Lands.Add((x, y, w, h));
        public void Holes2(int x, int y, int w, int h) { Hole(x, y, w, h); Hole(64 - x - w, y, w, h); }
        public void Lands2(int x, int y, int w, int h) { Land(x, y, w, h); Land(64 - x - w, y, w, h); }
        public void Columns2(int x, int y) { Columns.Add((x, y)); Columns.Add((62 - x, y)); }
    }

    // The halls go into s, what is cut out and put back into d. The two stairs are in the north wall at p.A and p.B
    // (14 to 22 and 38 to 46): between them the short way is always broken.
    private static void Build(More kind, Storey s, Section p, Rng r, Draft d)
    {
        const int y0 = Top + 4;   // 12
        bool flip = r.Chance(50);
        int F(int x, int w) => flip ? 64 - x - w : x;
        void Open2(int x, int y, int w, int h) => s.Open(x, y, w, h).Open(64 - x - w, y, w, h);
        // a gatehouse with two gates, its middle broken: the way from one stair to the other leads outside
        void Gates(int height = 8)
        {
            s.Hall(8, y0, 48, height).Way(14, y0 + height, 8, 8).Way(42, y0 + height, 8, 8);   // (the platforms begin at row 28)
            d.Hole(28, y0, 8, height);
        }
        switch (kind)
        {
            case More.Wheel:   // a gallery round a great hole, an island as its hub
                s.Hall(8, y0, 48, 42, 6);
                d.Hole(16, 20, 32, 26);
                d.Hole(29, y0, 6, 8);
                d.Land(25, 27, 14, 12);
                d.Land(30, 39, 4, 7);
                if (r.Chance(60)) d.Lands2(16, 31, 9, 4); else d.Land(F(16, 9), 31, 9, 4);
                d.Chests.Add((31, 31));
                break;
            case More.Chasm:   // split in three by a chasm, two bridges
            {
                s.Hall(8, y0, 48, 42, 8);
                int y = r.Even(24, 28), a = r.Even(12, 22), b = r.Even(38, 48), w = r.Even(8, 10);
                d.Hole(8, y, 48, w);
                d.Hole(28, y0, 8, y - y0);
                d.Land(a, y, 4, w);
                d.Land(b, y, 4, w);
                d.Columns2(17, y + w + 6);
                d.Chests.Add((31, 49));
                break;
            }
            case More.Spiral:   // the arm inside winds to a chest
                s.Hall(8, y0, 48, 42, 6);
                d.Hole(8, y0, 48, 42);
                d.Lands2(8, y0, 20, 8);
                d.Lands2(8, y0, 8, 42);
                d.Land(8, 46, 48, 8);
                d.Land(F(16, 26), 25, 26, 6);
                d.Land(F(36, 6), 25, 6, 17);
                d.Land(F(21, 21), 35, 21, 7);
                d.Chests.Add((F(23, 2), 37));
                break;
            case More.Islands:   // far out over the land, joined by narrow ways
            {
                Gates();
                s.Open(4, 28, 56, 8);
                Open2(12, 36, 4, 8);
                Open2(6, 44, 16, 12);
                s.Open(26, 36, 12, 9).Open(F(16, 10), 39, 10, 4).Open(22, 50, 20, 4);
                d.Hole(26, 28, 12, 8);
                d.Chests.Add((31, 38));
                break;
            }
            case More.Pillars:   // pillars and holes take turns
                s.Hall(8, y0, 48, 42, 8);
                d.Hole(30, y0, 4, 8);
                int turn = r.Below(2);
                for (int j = 0; j < 3; j++)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        int x = 12 + 9 * i, y = 23 + 9 * j;
                        if ((i + j + turn) % 2 == 0) d.Hole(x, y, 4, 4);
                        else if (i <= 2) d.Columns2(x + 1, y);
                    }
                }
                d.Chests.Add((31, 50));
                break;
            case More.Balcony:   // two halls; from one to the other only outside, along the wall
            {
                int h = r.Even(16, 20), g = r.Even(12, 18);
                s.Hall(8, y0, 48, h).Way(g, y0 + h, 8, 8).Way(56 - g, y0 + h, 8, 8).Open(4, y0 + h + 8, 56, 14);
                d.Hole(27, y0, 10, h);
                d.Chests.Add((31, y0 + h + 10));
                break;
            }
            case More.Plus:   // a great cross under the open sky
                Gates();
                s.Open(8, 28, 48, 8).Open(4, 36, 56, 10).Open(26, 46, 12, 10);
                d.Hole(26, 28, 12, 5);
                d.Hole(30, 38, 4, 6);
                d.Chests.Add((31, 51));
                break;
            case More.Keep:   // a room within the building
            {
                s.Hall(8, y0, 48, 42, 6).Block(14, 19, 36, 28).Hall(22, 27, 20, 12);
                int side = r.Below(3);
                if (side == 0) s.Way(28, 39, 8, 8); else if (side == 1) s.Way(F(14, 8), 31, 8, 4); else s.Way(14, 31, 8, 4).Way(42, 31, 8, 4);
                d.Hole(30, y0, 4, 7);
                d.Hole(30, 33, 4, 3);
                d.Chests.Add((31, 28));
                break;
            }
            case More.Zigzag:   // to and fro along the edge
                Gates();
                s.Open(4, 28, 56, 6).Open(22, 34, 20, 4).Open(4, 38, 56, 19);
                d.Hole(28, 28, 8, 16);
                d.Hole(12, 44, 40, 4);
                d.Chests.Add((31, 51));
                break;
            case More.Chess:   // a board of holes
            {
                s.Hall(8, y0, 48, 42, 6);
                d.Hole(30, y0, 4, 5);
                int turn2 = r.Below(2);
                for (int j = 0; j < 4; j++)
                {
                    for (int x = (j + turn2) % 2 == 0 ? 14 : 18; x + 4 <= 52; x += 8)
                    {
                        if (x + 4 <= 64 - ((j + turn2) % 2 == 0 ? 14 : 18)) d.Hole(x, 21 + 8 * j, 4, 4);
                    }
                }
                d.Chests.Add((31, 50));
                break;
            }
            case More.Broken:   // one corner of the hall has fallen out of the sky
            {
                s.Hall(8, y0, 48, 42, 6).Block(F(34, 22), 32, 22, 22);
                foreach (var (x, y, w, h) in new[] { (34, 32, 22, 5), (34, 37, 14, 4), (34, 41, 9, 5), (34, 46, 5, 8) }) s.Open(F(x, w), y, w, h);
                d.Hole(28, y0, 8, 11);
                d.Hole(F(16, 7), 31, 7, 6);
                d.Chests.Add((F(12, 2), 49));
                break;
            }
            case More.Hourglass:   // two halls and a waist
                s.Hall(8, y0, 48, 18, 6).Way(24, 30, 16, 8).Hall(12, 38, 40, 16, 8);
                d.Hole(28, y0, 8, 9);
                d.Hole(29, 32, 6, 4);
                d.Holes2(20, 43, 6, 6);
                d.Chests.Add((31, 50));
                break;
            case More.Terrace:   // a gallery without walls, a lookout in its middle
                Gates();
                s.Open(4, 28, 56, 29);
                d.Hole(18, 35, 28, 15);
                d.Hole(27, 28, 10, 7);
                d.Land(27, 37, 10, 9);
                d.Land(30, 46, 4, 4);
                if (r.Chance(50)) d.Land(F(18, 9), 40, 9, 4);
                d.Chests.Add((31, 40));
                break;
            case More.Window:   // four great panes of sky
            {
                s.Hall(8, y0, 48, 42, 6);
                int w = r.Even(10, 12), m = r.Even(14, 16);
                d.Hole(29, y0, 6, 9);
                d.Holes2(m, 21, w, 11);
                d.Holes2(m, 38, w, 10);
                d.Chests.Add((31, 34));
                break;
            }
            case More.Horseshoe:   // two piers and a round place at their end
                Gates();
                s.Open(8, 28, 48, 6).Open(12, 34, 40, 8).Open(16, 42, 32, 7).Open(20, 49, 24, 5).Open(24, 54, 16, 3);
                d.Hole(26, 28, 12, 6);
                d.Hole(23, 34, 18, 7);
                d.Hole(30, 47, 4, 4);
                d.Chests.Add((31, 53));
                break;
            default:   // two solid blocks, holes between them
                s.Hall(8, y0, 48, 42, 6).Block(16, 24, 10, 12).Block(38, 24, 10, 12);
                d.Hole(30, y0, 4, 8);
                d.Hole(29, 24, 6, 12);
                d.Holes2(16, 43, 8, 5);
                d.Chests.Add((31, 45));
                break;
        }
    }
}
