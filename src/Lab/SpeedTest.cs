using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_SPEED=from:to: how long the mod's own part of a frame takes between these frames, in the middle (median), piece by piece.
/// HB_SAME=from:to:every: one number for all view pictures of these frames, to compare two builds; every n-th picture as a raw file.
internal sealed class SpeedTest : Part
{
    private static long s_start, s_bytes;
    private readonly List<double[]> _times = new();
    private readonly long[] _cost = new long[3];
    private ulong _sum = 14695981039346656037;
    private int _pictures;

    public override bool OnStage => true;

    // (heard before the tower: what lies between the two is the mod's)
    public static void Early() => Game.Events.Frame.Ended.Subscribe(_ => (s_start, s_bytes) = (Stopwatch.GetTimestamp(), GC.GetTotalAllocatedBytes(false)));

    public override void Begin(bool resumed)
    {
        if (Lab.Has("SIMPLE"))
        {
            Options.Simple = Lab.Number("SIMPLE", 0) == 1;
        }
        if (Lab.Has("SPEED"))
        {
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                // (of a slow frame: how much of it is the mod's own)
                double all = Stopwatch.GetElapsedTime(s_start).TotalMilliseconds;
                if (Tower.Climbing && Tower.Frame > 90 && all > 20)
                {
                    Tower.Say($"SLOWMOD frame {Tower.Frame}: {all:F0} ms the mod's own, view {Tower.Scene.Cost[0] * 1000.0 / Stopwatch.Frequency:F1}, floors made {Tower.Builder.Count}, at once {Tower.Builder.AtOnce}");
                }
            });
            var spans = Lab.List("SPEED");
            Game.Events.Frame.Ended.Subscribe(_ => Measure(Array.Find(spans, s => Tower.Frame >= s[0] && Tower.Frame <= s[1])));
        }
        if (Lab.Has("SAME"))
        {
            var spans = Lab.List("SAME");
            Game.Events.Frame.Ended.Subscribe(_ => Same(Array.Find(spans, s => Tower.Frame >= s[0] && Tower.Frame <= s[1])));
        }
    }

    public override void Always()
    {
        if (Lab.Has("PAN"))   // (HB_PAN=1: the eye wanders, whatever the game's camera does; from here on the room does not fit)
        {
            Scene.Pan = (MathF.Round(40 * MathF.Sin(Tower.Frame * .031f)), MathF.Round(30 * MathF.Sin(Tower.Frame * .023f)));
        }
        if (Lab.Has("FLASH"))   // (HB_FLASH=1: lightning all the time, the same in every run)
        {
            (Tower.View.Air.Flash, Tower.View.Air.FlashX, Tower.View.Air.FlashY) = (.5f + .4f * MathF.Sin(Tower.Frame * .1f), 300, 200);
        }
        foreach (var turn in Lab.List("SIMPLEAT"))   // frame:0 or 1: the option is switched while he plays
        {
            if (turn[0] == Tower.Frame)
            {
                Options.Simple = turn[1] == 1;
            }
        }
    }

    private void Measure(int[] span)
    {
        int n = Tower.Frame;
        if (!Tower.Climbing || span == null)
        {
            return;
        }
        double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
        var view = Tower.View;
        if (n > span[0])
        {
            _times.Add([Ms(Stopwatch.GetTimestamp() - s_start), Ms(Tower.Scene.Cost[0]), Ms(Tower.Scene.Cost[1]), Ms(view.Cost[0] - _cost[0]), Ms(view.Cost[1] - _cost[1]), Ms(view.Cost[2] - _cost[2]), (GC.GetTotalAllocatedBytes(false) - s_bytes) / 1024.0]);
        }
        else
        {
            _times.Clear();
        }
        view.Cost.CopyTo(_cost, 0);
        if (n == span[1])
        {
            double Mid(int k, double at = .5) => _times.Select(t => t[k]).Order().ElementAt((int)(_times.Count * at));
            Tower.Say($"SPEED floor {Tower.FloorShown} {Tower.Shown?.Storey.Name}, {view.Threads} threads: all {Mid(0):F2} ms (tenth {Mid(0, .1):F2}, ninetieth {Mid(0, .9):F2}); view {Mid(1):F2} = tower {Mid(3):F2} + land and sky {Mid(4):F2} + together {Mid(5):F2}; given {Mid(2):F2}; the rest {Mid(0) - Mid(1) - Mid(2):F2}; {Mid(6):F0} kB; open {view.Room.Count(b => b == 0) * 100 / view.Room.Length} %, floors {view.Levels.Count}, clouds {view.Clouds.Length}, things {view.Things.Count}");
        }
    }

    private void Same(int[] span)
    {
        int n = Tower.Frame;
        if (!Tower.Climbing || span == null)
        {
            return;
        }
        if (n == span[0])
        {
            (_sum, _pictures) = (14695981039346656037, 0);
        }
        // (only what can be on the screen)
        int sides = Math.Min(Game.Graphics.View.Current.Sides, -Scene.Left);
        for (int y = 0; y < 240; y++)
        {
            foreach (uint c in Tower.Scene.Pixels.AsSpan(y * Scene.Width - Scene.Left - sides, 256 + 2 * sides))
            {
                _sum = (_sum ^ (c & 0xffffff)) * 1099511628211;
            }
        }
        _pictures++;
        if ((n - span[0]) % span[2] == 0)
        {
            File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"view{n}.raw"), MemoryMarshal.AsBytes<uint>(Tower.Scene.Pixels).ToArray());
            File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"room{n}.raw"), Tower.View.Room);
        }
        if (n == span[1])
        {
            Tower.Say($"SAME floor {Tower.FloorShown}, {_pictures} pictures: {_sum:X16}, camera {Tower.View.CamX},{Tower.View.CamY}");
        }
    }
}
