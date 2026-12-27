using System.Diagnostics;

namespace HyruleBelow.Lab;

/// HB_CHECK=n: n towers of 100 floors as pure logic: is every floor whole, do its stairs lie over those below?
internal static class Check
{
    public static void Run()
    {
        ulong first = ulong.Parse(Lab.Text("SEED", "1"));
        int towers = Lab.Number("CHECK", 10), bad = 0, floors = 0, most = 0;
        var looks = Storeys.TenLooks.Split(',');
        var kinds = new Dictionary<string, int>();
        var watch = Stopwatch.StartNew();
        for (int t = 0; t < towers; t++)
        {
            Storey below = null;
            for (int f = 1; f <= 100; f++)
            {
                var storey = Storeys.Make(first + (ulong)t, f, looks);
                floors++;
                most = Math.Max(most, storey.Tries);
                kinds[storey.Name] = kinds.GetValueOrDefault(storey.Name) + 1;
                if (!storey.Whole(out _))
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): not whole");
                }
                if (below != null && below.Up.X != storey.Down.X)
                {
                    bad++;
                    Tower.Say($"BAD tower {first + (ulong)t} floor {f}: stairs {storey.Down.X} over {below.Up.X}");
                }
                foreach (var (x, y) in storey.Torches)
                {
                    // (a floor tile beside a hole is an edge: no place for a torch)
                    int cut = Enumerable.Range(0, 16).Count(k => storey.At(x - 1 + k % 4, y - 1 + k / 4) is Storey.Air or Storey.Pit);
                    if (cut > 0)
                    {
                        bad++;
                        Tower.Say($"BAD tower {first + (ulong)t} floor {f} ({storey.Name}): a torch at {x},{y} is cut");
                    }
                }
                below = storey;
            }
        }
        Tower.Say($"CHECK: {floors} floors, {bad} bad, most tries {most}, mean {watch.Elapsed.TotalMilliseconds / floors:F2} ms; {string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"))}");
        Robot.Finished = true;
    }
}
