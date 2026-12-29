using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_BED=1 (with HB_MODE=4 HB_PUZZLE=Bed HB_FLOOR=3): he comes onto the floor of the bed right in one of its crates, one after
/// the other; is he out of it again, and are the crates and the bed solid, and nothing else? Then the bed is somewhere else,
/// he leaves the floor and comes again. HB_BED=2: the same when it is solved.
/// HB_LATE=1 (with HB_FLOOR=90): a minute goes by in every half second and nothing hurts him: how long does the receipt get?
internal sealed class BedTest : Part
{
    private const int Every = 150;
    private int _bad, _runs;

    public override void Frame(Floor floor)
    {
        if (Lab.Has("LATE") && floor.Number == 90)
        {
            Tower.Climb.Frames += 120;
            Game.Link.Health = Game.Link.MaxHealth;
            if (Tower.Frame == 400 && Tower.Part<Boss>().Fight is AuditFight now)
            {
                for (int k = 0; k < 60; k++)   // sixty of his numbers at once, five minutes between two of them
                {
                    Tower.Climb.Frames += 18000;
                    typeof(AuditFight).GetMethod("Read", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(now, []);
                }
            }
            if (Tower.Frame % 100 == 0 && Tower.Frame is >= 300 and <= 1500)
            {
                Tower.Say($"LATE {Tower.Frame}: {Tower.Climb.Frames / 3600} minutes, he is there: {Tower.Part<Boss>().Fight is AuditFight}, open {floor.Record.Open}, receipt [{(Tower.Part<Boss>().Fight is AuditFight f ? string.Join("|", (List<string>)typeof(AuditFight).GetField("_printed", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(f)) : "")}]");
            }
            return;
        }
        if (!Lab.Has("BED") || Tower.Part<Riddles>().Of(Tower[3]) is not BedRiddle bed)
        {
            return;
        }
        T Get<T>(string name) => (T)typeof(BedRiddle).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bed);
        var stone = Get<bool[]>("_stone");
        var crates = Enumerable.Range(0, 36).Where(c => stone[c]).ToArray();
        int turn = Tower.Frame / Every, at = Tower.Frame % Every;
        var (x, y) = floor.LinkAt;
        if (at == 0)
        {
            int c = crates[turn % crates.Length];
            Tower.Go(3, 160 + c % 6 * 32 + 8, 176 + c / 6 * 32);
        }
        else if (at == 100 && floor.Number == 3)
        {
            var (bx, by) = Get<(int X, int Y)>("_at");
            var full = crates.Append(by * 6 + bx).ToHashSet();
            var solid = floor.Changed.Where(t => t.Value == TileBehavior.Solid).Select(t => t.Key).Select(t => (X: t % 64 - 20, Y: t / 64 - 22)).Where(t => t.X is >= 0 and < 24 && t.Y is >= 0 and < 24).Select(t => t.Y / 4 * 6 + t.X / 4).ToHashSet();
            var ghosts = solid.Where(c => !full.Contains(c)).ToArray();
            var soft = full.Where(c => !solid.Contains(c)).ToArray();
            bool stuck = full.Any(c => Math.Abs(x + 8 - (176 + c % 6 * 32)) < 24 && Math.Abs(y + 16 - (192 + c / 6 * 32)) < 24);
            _runs++;
            _bad += stuck || ghosts.Length + soft.Length > 0 ? 1 : 0;
            Tower.Say($"BED {turn}: he {(x, y)} stuck {stuck}, solid for nothing [{string.Join(",", ghosts)}], not solid [{string.Join(",", soft)}], won {bed.Won}. Bad {_bad} of {_runs}");
            // pushed until it stops, as Link would
            var way = Enumerable.Range(0, 4).Select(w => ((int X, int Y))typeof(BedRiddle).GetMethod("Roll", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(bed, [(bx, by), w])).FirstOrDefault(t => t != (bx, by), (bx, by));
            var block = typeof(BedRiddle).GetMethod("Block", BindingFlags.NonPublic | BindingFlags.Instance);
            block.Invoke(bed, [bx, by, false]);
            block.Invoke(bed, [way.Item1, way.Item2, true]);
            if (Lab.Number("BED", 1) == 2)
            {
                floor.Record.Notes.TryAdd("riddle.done", 1);
            }
        }
        else if (at == 104)
        {
            Tower.Go(4, Tower[4].Entry.X, Tower[4].Entry.Y);
        }
    }
}
