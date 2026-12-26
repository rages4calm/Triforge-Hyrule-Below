using System.Diagnostics;
using Triforge.Api;

// Many towers as pure logic: is every floor whole, how often does each plan come, how different are two towers?
public sealed partial class HyruleBelowMod
{
    void Check()
    {
        int from = ArgI("TP_SEED", 1), n = ArgI("TP_TOWERS", 100), bad = 0, floors = 0, most = 0; var looks = "31,8B,0E,C9,61".Split(','); var kinds = new Dictionary<string, int>(); var seen = new Dictionary<ulong, int>(); int twice = 0; long reach = 0; double worst = 0; var all = Stopwatch.StartNew();
        for (int t = from; t < from + n; t++) for (int f = 1; f <= 100; f++)
        {
            var w = Stopwatch.StartNew(); Storey s; try { s = Storeys.Make((ulong)t, f, looks); } catch (Exception e) { Say($"BAD tower {t} floor {f}: {e.Message}"); bad++; continue; } if (floors > 100) worst = Math.Max(worst, w.Elapsed.TotalMilliseconds); floors++; most = Math.Max(most, s.Tries); kinds[s.Name] = kinds.GetValueOrDefault(s.Name) + 1;
            if (!s.Whole(out int r)) { Say($"BAD tower {t} floor {f} ({s.Name}): not whole"); bad++; } reach += r; var below = f > 1 ? Storeys.Make((ulong)t, f - 1, looks) : null;
            if (below != null && below.Up.X != s.Down.X) { Say($"BAD tower {t} floor {f}: stairs {s.Down.X} over {below.Up.X}"); bad++; }
            for (int i = 0; i < 4096; i++) if (s.M[i] != Storey.Air && (i % 64 is < 4 or > 59 || i / 64 is < 2 or > 57)) { Say($"BAD tower {t} floor {f} ({s.Name}): drawn at {i % 64},{i / 64}"); bad++; break; }
            for (int i = 0; i < 4096; i++) if (s.M[i] == Storey.Air) { int x = i & 63, y = i >> 6, a = 1, b = 1; for (int k = x - 1; k >= 0 && s.At(k, y) == 0; k--) a++; for (int k = x + 1; k < 64 && s.At(k, y) == 0; k++) a++; for (int k = y - 1; k >= 0 && s.At(x, k) == 0; k--) b++; for (int k = y + 1; k < 64 && s.At(x, k) == 0; k++) b++; if (Math.Min(a, b) == 1 && Math.Max(a, b) > 2) { Say($"BAD tower {t} floor {f} ({s.Name}): a slot at {x},{y}"); bad++; break; } }
            if (f % 5 != 0) { ulong h = 14695981039346656037; foreach (byte b in s.M) h = (h ^ b) * 1099511628211; foreach (var (x, y) in s.Chests) h = (h ^ (ulong)(x * 64 + y)) * 1099511628211; foreach (int b in s.Body.OrderBy(q => q)) h = (h ^ (ulong)b) * 1099511628211; if (!seen.TryAdd(h, 1)) twice++; }
        }
        Say($"CHECK towers {from}-{from + n - 1}: {floors} floors, {bad} bad, most tries {most}, worst {worst:F1} ms, mean {all.Elapsed.TotalMilliseconds / floors / 2:F2} ms, places to stand {reach / Math.Max(1, floors)}; random floors {seen.Count + twice}, the very same floor again {twice}; {string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"))}"); Finished = true;
    }
}
