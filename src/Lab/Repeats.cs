using System.Diagnostics;

namespace HyruleBelow.Lab;

/// HB_REPEATS=n: the floors he plays several times in n towers (from HB_SEED on), as pure logic: can each be done, how long is
/// the longest walk, how many tries and how much time did the plan take? HB_MAP=23:23 with it draws them as letters.
internal static class Repeats
{
    public static void Run()
    {
        Specials.On = Storey.FirmChests = Storey.SureChests = true;
        ulong first = ulong.Parse(Lab.Text("SEED", "1"));
        Specials.Plain = Lab.Has("PLAIN");
        int towers = Lab.Number("REPEATS", 300), bad = 0;
        var looks = Storeys.TenLooks.Split(',');
        foreach (int f in new[] { 23, 43, 63, 83 })
        {
            var names = new SortedDictionary<string, int>();
            int tries = 0, most = 0, longest = 0, plain = 0, foes = 99;
            double worst = 0, all = 0;
            for (int t = 0; t < towers; t++)
            {
                ulong seed = first + (ulong)t;
                if (Specials.Of(seed, f) != Special.Repeat)
                {
                    continue;
                }
                var watch = Stopwatch.StartNew();
                var s = LootPlaces.Furnish(Storeys.Make(seed, f, looks), seed, f, looks);
                double ms = watch.Elapsed.TotalMilliseconds;
                worst = Math.Max(worst, ms);
                all += ms;
                tries += s.Tries;
                most = Math.Max(most, s.Tries);
                names[s.Name] = names.GetValueOrDefault(s.Name) + 1;
                if (s.Again is not { } again || Specials.Prove(s, again) is not { } order)
                {
                    bad++;
                    Tower.Say($"REPEATS BAD {seed}/{f} {s.Name}: cannot be done");
                    continue;
                }
                plain += s.Name == "repeat" ? 1 : 0;
                longest = Math.Max(longest, again.Longest);
                if (again.Foes)
                {
                    foes = Math.Min(foes, FoePlan.Make(s, f, seed).Count);
                }
                if (Lab.List("MAP") is [[var from, var to], ..] && f >= from && f <= to)
                {
                    Draw(s, seed, f, order);
                }
            }
            Tower.Say($"REPEATS floor {f}: {string.Join(" ", names.Select(n => $"{n.Key}:{n.Value}"))}; tries {tries / (float)towers:F1}, most {most}; plain hall {plain}; longest walk {longest * 16 / 3} of {Again.Length} frames{(foes < 99 ? $"; foes at least {foes}" : "")}; {all / towers:F1} ms, worst {worst:F0}");
        }
        Tower.Say($"REPEATS {towers} towers from {first}: {bad} bad");
        Robot.Finished = true;
    }

    private static void Draw(Storey s, ulong seed, int f, int[] order)
    {
        Tower.Say($"REPEATS {seed}/{f} {s.Name}, order {string.Join(" ", order)}, longest {s.Again.Longest}");
        for (int y = Storeys.Top; y < 58; y++)
        {
            var line = new char[64];
            for (int x = 0; x < 64; x++)
            {
                int i = y * 64 + x;
                line[x] = s.At(x, y) switch { Storey.Wall => '#', Storey.Pit => '~', Storey.Floor => s.Body.Contains(i) || s.Solid.Contains(i) ? 'o' : '.', _ => ' ' };
            }
            void Put(int x, int y0, int w, int h, char c)
            {
                for (int k = 0; k < w * h; k++)
                {
                    if (y0 + k / w == y)
                    {
                        line[x + k % w] = c;
                    }
                }
            }
            foreach (var bar in s.Again.Grilles)
            {
                Put(bar.X, bar.Y, bar.W, bar.H, '=');
            }
            Put(s.Again.Bell.X, s.Again.Bell.Y, 2, 2, 'B');
            for (int k = 0; k < s.Again.Takes; k++)
            {
                Put(s.Again.Marks[k].X, s.Again.Marks[k].Y, 2, 2, (char)('a' + k));
                Put(s.Again.Plates[k].X, s.Again.Plates[k].Y, 2, 2, (char)('1' + k));
            }
            Tower.Say(new string(line));
        }
    }
}
