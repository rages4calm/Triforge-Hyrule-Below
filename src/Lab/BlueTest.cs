using Triforge.Api;

namespace HyruleBelow.Lab;

/// A tower somebody built: HB_BUILT=every, small, cruel (the examples), plain, or a file with a code in it. HB_BUILTCHECK=1: what
/// the inspector says of it, and whether its code comes back as the same tower.
internal sealed class BlueTest : Part
{
    public static Blueprint Tower_()
    {
        string name = Lab.Text("BUILT");
        return name switch
        {
            "" => null,
            "plain" => Plain(),
            "house" => House(),
            _ when System.IO.File.Exists(name) => Blueprint.FromCode(System.IO.File.ReadAllText(name), out _),
            _ => Blueprints.Of(name),
        };
    }

    // one hall with everything a visitor can use, in a row
    private static Blueprint House()
    {
        var tower = new Blueprint { Name = "House", Author = "" };
        var floor = new BlueFloor { Shape = BlueShape.Hall, Look = 2 };
        int x = 3;
        foreach (var what in new[] { Thing.Vending, Thing.Bed, Thing.Gerald, Thing.Bench, Thing.Jukebox })
        {
            floor.Things.Add(new BlueThing { What = what, X = (byte)x, Y = 9 });
            x += 4;
        }
        tower.Floors.Add(floor);
        return tower;
    }

    // the outlines alone, one after the other
    private static Blueprint Plain()
    {
        var tower = new Blueprint { Name = "Plain", Author = "LAB" };
        foreach (var shape in Enum.GetValues<BlueShape>())
        {
            tower.Floors.Add(new BlueFloor { Shape = shape, Look = (byte)((int)shape * 3 % 10) });
        }
        return tower;
    }

    // HB_BUILTSHARE=frame: seven letters for it from the post office on this PC (HB_TOWERS), and back again; HB_BUILTBAD=1: what nobody should send
    public override void Always()
    {
        int frame = Lab.Number("BUILTSHARE", -1);
        if (frame >= 0 && Tower.Frame > frame)
        {
            TowerPost.Take();
        }
        if (Tower.Frame == frame && Tower.Blue is { } tower)
        {
            TowerPost.Share(tower.ToCode(), tower.Name, tower.Author, tower.Floors.Count, (id, why) =>
            {
                Tower.Say($"POST: shared as {id}, {why ?? "fine"}");
                Tower.Climb.BlueId = id;
                if (id != null)
                {
                    TowerPost.Fetch(id, (found, no) =>
                    {
                        Tower.Say($"POST: back {found?.Name} by {found?.Author}, {found?.Floors} floors, {no ?? "fine"}, tower {(Blueprint.FromCode(found?.Code, out string bad) is { } again && again.ToCode() == tower.ToCode() ? "the same" : "NOT THE SAME " + bad)}");
                        TowerPost.Tell(id, 3, 2, 4, true, (word, not) => Tower.Say($"POST: told, {word}, {not ?? "fine"}"));
                    });
                }
            });
        }
        if (Lab.Number("BUILTTELL", 0) is > 0 and var stars && Tower.Frame > 20)
        {
            // HB_BUILTTELL=stars: a review of the tower with the letters of HB_BUILTID (another key than the builder's: another run)
            TowerPost.Take();
            if (Tower.Frame == 21)
            {
                TowerPost.Tell(Tower.Climb.BlueId, Tower.Blue.Floors.Count, 2, stars, true, (word, not) => Tower.Say($"POST: told, {word}, {not ?? "fine"}"));
            }
        }
        foreach (var map in Lab.List("BUILTMAP").Where(m => m[0] == Tower.Frame && Tower.Here != null))
        {
            // HB_BUILTMAP=frame:floor: the page of the map button, at this floor
            const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            int wide = Lab.Number("WIDE", 426);
            var canvas = (Canvas)Activator.CreateInstance(typeof(Canvas), own, null, [wide, 240], null);
            var page = new TowerMapPage(Tower);
            typeof(TowerMapPage).GetField("_at", own).SetValue(page, map[1]);
            page.Draw(canvas);
            var px = (Microsoft.Xna.Framework.Color[])typeof(Canvas).GetField("Pixels", own).GetValue(canvas);
            File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"page_{map[0]}.raw"), px.SelectMany(c => new[] { c.R, c.G, c.B }).ToArray());
        }
        if (Tower.Frame == 5 && Lab.Has("BUILTBAD"))
        {
            Bad();
        }
    }

    private static void Bad()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long before = GC.GetAllocatedBytesForCurrentThread();
        string good = Blueprints.Of("every").ToCode();
        var dice = new Dice();
        int read = 0, tried = 0;
        var why = new Dictionary<string, int>();
        void Try(string text)
        {
            tried++;
            var tower = Blueprint.FromCode(text, out string no);
            read += tower != null ? 1 : 0;
            why[no ?? "read"] = why.GetValueOrDefault(no ?? "read") + 1;
            if (tower != null && tower.ToCode() != good)
            {
                GuestTower.WhyNot(tower, null, true);
            }
        }
        foreach (string text in new[] { null, "", "HB1.", "HB1..", "HB1.A.AAAAAA", "HB1.....", "hello", new string('A', 1_000_000), "HB1." + new string('A', 1_000_000), "HB1." + new string('_', 8990) + ".AAAAAA", "HB9" + good[3..] })
        {
            Try(text);
        }
        for (int k = 0; k < good.Length; k++)
        {
            Try(good[..k]);
            Try(good[..k] + (char)dice.Next(32, 126) + good[(k + 1)..]);
        }
        // bytes that are packed well and have the right sum, and mean nothing: chance, and far too many of them
        for (int k = 0; k < 300; k++)
        {
            var bytes = new byte[k < 290 ? dice.Next(1, 3000) : 6_000_000];
            for (int i = 0; i < bytes.Length && k < 290; i++)
            {
                bytes[i] = (byte)(k % 2 == 0 ? dice.Next(256) : dice.Next(7));
            }
            bytes[0] = 1;
            Try(Blueprint.Pack(bytes));
        }
        // a real tower with any of its bytes changed: read or refused, and the inspector stands it
        var plain = Blueprints.Of("every").Bytes();
        for (int k = 0; k < 400; k++)
        {
            var bytes = (byte[])plain.Clone();
            for (int n = dice.Next(1, 4); n > 0; n--)
            {
                bytes[dice.Next(1, bytes.Length)] = (byte)dice.Next(20);
            }
            Try(Blueprint.Pack(bytes));
        }
        // the longest there can be
        var full = new Blueprint { Name = "WWWWWWWWWWWWWWWWWWWWWWWW", Author = "MMMMMMMMMMMMMMMMMMMMMMMM" };
        for (int f = 0; f < Blueprint.MostFloors; f++)
        {
            var floor = new BlueFloor { Shape = (BlueShape)dice.Next(6), Look = (byte)dice.Next(10), Goal = Goal.Foes, Machine = Trick.Belts };
            for (int k = 0; k < floor.Squares.Length; k++)
            {
                floor.Squares[k] = (Ground)dice.Next(13);
            }
            for (int k = 0; k < Blueprint.MostThings; k++)
            {
                var item = BuildItems.All.Where(i => i.Thing != Thing.None).ElementAt(dice.Next(60));
                floor.Things.Add(new BlueThing { What = item.Thing, Kind = item.Kind, X = (byte)dice.Next(24), Y = (byte)dice.Next(20) });
            }
            full.Floors.Add(floor);
        }
        string longest = full.ToCode();
        var back = Blueprint.FromCode(longest, out string broken);
        Tower.Say($"BLUE: bad codes: {tried} tried, {read} read, {string.Join("; ", why.Select(w => $"{w.Value} {w.Key}"))}; {watch.Elapsed.TotalMilliseconds:F0} ms, {(GC.GetAllocatedBytesForCurrentThread() - before) / 1_000_000} MB; the fullest: {longest.Length} letters, {(back != null && back.ToCode() == longest ? "the same" : "NOT THE SAME " + broken)}");
    }

    public static void Told(Blueprint tower)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string code = tower.ToCode();
        var again = Blueprint.FromCode(code, out string why);
        bool same = again != null && again.Floors.Count == tower.Floors.Count && again.Floors.Select((f, i) => f.IsLike(tower.Floors[i])).All(s => s);
        Tower.Say($"BLUE: {tower.Name} by {tower.Author}, {tower.Floors.Count} floors, {code.Length} letters, back: {(same ? "the same" : "NOT THE SAME " + why)}, {watch.Elapsed.TotalMilliseconds:F1} ms");
        for (int n = 1; n <= tower.Floors.Count; n++)
        {
            watch.Restart();
            var words = tower.Check(n);
            double ms = watch.Elapsed.TotalMilliseconds;
            var floor = tower[n];
            Tower.Say($"BLUE: floor {n} {floor.Shape} {floor.Machine} {floor.Goal}, {BuildItems.PriceOf(floor)} rupees, {BuildItems.WageOf(floor)} a day, {Blueprint.Tempers[Blueprint.TemperOf(floor)]}, {ms:F1} ms: {(words.Count == 0 ? "fine" : string.Join(" | ", words.Select(w => $"{(w.Bad ? "BAD" : "well")} {w.X},{w.Y} {w.Text}")))}");
        }
    }
}
