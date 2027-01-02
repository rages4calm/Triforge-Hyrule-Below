using Triforge.Api;

namespace HyruleBelow.Lab;

/// A tower somebody built: HB_BLUE=every, small, cruel (the examples), plain, or a file with a code in it. HB_BLUECHECK=1: what
/// the inspector says of it, and whether its code comes back as the same tower.
internal sealed class BlueTest : Part
{
    public static Blueprint Tower_()
    {
        string name = Lab.Text("BLUE");
        return name switch
        {
            "" => null,
            "plain" => Plain(),
            _ when System.IO.File.Exists(name) => Blueprint.FromCode(System.IO.File.ReadAllText(name), out _),
            _ => Blueprints.Of(name),
        };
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
