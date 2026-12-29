using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_TRUTH=1: every frame, does each loose square look like what it is? Counts squares whose own picture is solid over a hole
/// or open over a floor, and how long a falling or rising square still looks like floor while it is a hole. Tells what was
/// under Link's feet whenever the game begins to pull him in.
internal sealed class FloorTruth : Part
{
    private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    private readonly Dictionary<string, int> _count = new();
    private bool _pulled;

    private static List<(string What, int X, int Y, int Age)> Moving(Platform platform)
    {
        var all = new List<(string, int, int, int)>();
        foreach (string list in new[] { "_loose", "_rising" })
        {
            foreach (object piece in (System.Collections.IEnumerable)typeof(Platform).GetField(list, Any).GetValue(platform))
            {
                int Of(string name) => Convert.ToInt32(piece.GetType().GetField(name, Any).GetValue(piece));
                all.Add((list == "_loose" ? "falling" : "rising", Of("X"), Of("Y"), Of("Age")));
            }
        }
        return all;
    }

    public override void Always()
    {
        // HB_STALE=floor: every 100 frames, what that floor remembers of the squares that are there at first
        if (Tower.Frame % 100 == 0 && Lab.Number("STALE", -1) is >= 0 and var f && Tower.Known(f) is { } known)
        {
            var first = known.Storey.Squares.Except(known.Storey.Gaps).SelectMany(q => known.Storey.TilesOf(q.X, q.Y)).ToHashSet();
            Tower.Say($"STALE frame {Tower.Frame} on {Tower.Here?.Number}: floor {f} picture {known.HasPicture}, remembered holes {known.Changed.Count(c => first.Contains(c.Key) && c.Value == TileBehavior.Pit)} of {first.Count}, holes on the plan {known.Storey.M.Count(c => c == Storey.Pit)}, missing {known.Platform?.Missing.Count}, gaps {known.Storey.Gaps.Count}");
        }
        // HB_FALLALL=frame: every square that is there falls
        if (Tower.Frame == Lab.Number("FALLALL", -1) && Tower.Here is { Platform: { } all } here)
        {
            foreach (var (x, y) in here.Storey.Squares.Except(all.Missing).ToArray())
            {
                here.Break(x, y);
            }
        }
        if (!Lab.Has("TRUTH") || Tower.Here is not { Platform: { } platform } floor || floor.Storey.Squares.Count == 0)
        {
            return;
        }
        var storey = floor.Storey;
        var moving = Moving(platform);
        foreach (var (x, y) in storey.Squares)
        {
            foreach (int t in storey.TilesOf(x, y))
            {
                bool hole = Game.Memory.Get_dung_bg2_attr_table(t) == (byte)TileBehavior.Pit;
                bool solid = floor.Level.Px[((t >> 6) * 8 + 4) * 512 + (t & 63) * 8 + 4] >> 24 != 0;
                if (hole == solid && !storey.Ledges.Contains(t))
                {
                    string what = hole ? "LOOKS FLOOR, IS HOLE" : "looks open, is floor";
                    _count[what] = _count.GetValueOrDefault(what) + 1;
                    if (_count[what] <= 6)
                    {
                        Tower.Say($"TRUTH floor {floor.Number} frame {Tower.Frame}: {what}, tile {t & 63},{t >> 6}, square {x},{y}, missing {platform.Missing.Contains((x, y))}");
                    }
                }
            }
        }
        var m = Game.Memory;
        bool pulled = m.player_near_pit_state != 0 && m.main_module_index == 7;
        if (pulled && !_pulled)
        {
            var (lx, ly) = floor.LinkAt;
            string under = "";
            foreach (var (dx, dy) in new[] { (4, 13), (11, 13), (4, 21), (11, 21), (8, 17) })
            {
                int px = lx + dx, py = ly + dy, t = (py >> 3) * 64 + (px >> 3);
                var over = moving.Find(p => px >= p.X && px < p.X + platform.Size && py >= p.Y && py < p.Y + platform.Size);
                under += Game.Memory.Get_dung_bg2_attr_table(t) != (byte)TileBehavior.Pit ? " floor" : over.What != null ? $" {over.What}{over.Age}" : " hole";
            }
            Tower.Say($"TRUTH floor {floor.Number} frame {Tower.Frame}: Link is pulled in at {lx},{ly}, under him:{under}");
        }
        _pulled = pulled;
        // HB_STAR=1: at frame 90 onto the first star, then onto the middle of the biggest panel that will go; again every 400 frames
        if (Lab.Number("STAR", 0) == 1 && storey.Stars.Count > 0 && Tower.Frame >= 90)
        {
            int beat = (Tower.Frame - 90) % 400;
            var (sx, sy) = storey.Stars[(Tower.Frame - 90) / 400 % storey.Stars.Count];
            if (beat == 0)
            {
                Game.Link.X = floor.ToWorldX(sx * 8);
                Game.Link.Y = floor.ToWorldY(sy * 8 - 8);
            }
            else if (beat == 3)
            {
                var goes = storey.Panels.Where(p => p.Set == 2 - Tower.Part<Star>().State).OrderByDescending(p => Math.Min(p.W, p.H) * 1000 + p.W * p.H).First();
                Game.Link.X = floor.ToWorldX(goes.X + goes.W / 2 - 8);
                Game.Link.Y = floor.ToWorldY(goes.Y + goes.H / 2 - 17);
                Tower.Say($"TRUTH frame {Tower.Frame}: on the panel {goes.X},{goes.Y} {goes.W}x{goes.H} of set {goes.Set}, state {Tower.Part<Star>().State}");
            }
        }
        // HB_STAR=2: at frame 90 onto the first star, at 150 back to where he came in; HB_UPAT=frame: onto the step below the stairs up
        if (Lab.Number("STAR", 0) == 2 && storey.Stars.Count > 0 && Tower.Frame is 90 or 150)
        {
            var (x, y) = Tower.Frame == 90 ? (storey.Stars[0].X * 8, storey.Stars[0].Y * 8 - 8) : floor.Entry;
            Game.Link.X = floor.ToWorldX(x);
            Game.Link.Y = floor.ToWorldY(y);
        }
        if (Tower.Frame == Lab.Number("UPAT", -1))
        {
            floor.OpenStairs(true, true);
            Game.Link.X = floor.ToWorldX(storey.Up.X * 8 + 8);
            Game.Link.Y = floor.ToWorldY(storey.Up.Y * 8 + 24);
        }
        if (Lab.Has("STANDAT") && Tower.Frame == Lab.Number("STANDFROM", 90))   // HB_STANDAT=k: put onto the k-th square that is there
        {
            var there = storey.Squares.Where(s => !platform.Missing.Contains(s)).ToList();
            var (sx, sy) = there[Lab.Number("STANDAT", 0) % there.Count];
            Game.Link.X = floor.ToWorldX(sx + platform.Size / 2 - 8);
            Game.Link.Y = floor.ToWorldY(sy + platform.Size / 2 - 17);
            Tower.Say($"TRUTH put onto {sx},{sy} of {storey.Name}, trick {storey.Trick}, grain {platform.Size}");
        }
    }

    public override void End() => Tower.Say("TRUTH in all: " + string.Join(", ", _count.Select(c => c.Key + " " + c.Value)));
}
