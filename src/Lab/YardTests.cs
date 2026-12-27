using System.IO;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// The courtyard's own tests. HB_COVER=n: the sky so closed (0-100; 0: no cloud's shadow, for comparing pixels).
/// HB_YARDMAP=file: what each tile is, and where he can stand. HB_YARDWALK=n: walks to n places of the garden, one after
/// the other, and in between pushes against everything for a while; says when he gets out or is stuck.
internal sealed class YardTests : Part
{
    public override bool OnStage => true;

    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right;

    private readonly Random _dice = new(7);
    private readonly HashSet<int> _been = new();
    private List<int> _places;
    private int[] _way;
    private int _goal = -1, _since, _reached, _push, _keys, _stuck, _out;
    private bool _told;

    private readonly long[] _spent = new long[60];
    private long _before;

    // HB_TIMES=1: every 60 frames how long one took, in the middle and at worst
    private void Times()
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        _spent[Tower.Frame % 60] = now - _before;
        _before = now;
        if (Tower.Frame % 60 == 59)
        {
            double Ms(double ticks) => ticks * 1000 / System.Diagnostics.Stopwatch.Frequency;
            Tower.Say($"TIMES {Tower.Frame - 59}-{Tower.Frame}: {Ms(_spent.Average()):0.0} ms, worst {Ms(_spent.Max()):0.0}; floors with a picture {Enumerable.Range(0, 101).Count(f => Tower[f].HasPicture)}");
        }
    }

    public override void Always()
    {
        if (Lab.Has("TIMES"))
        {
            Times();
        }
        if (Lab.Has("COVER"))
        {
            Tower.View.Air.Cover = Lab.Number("COVER", 0) / 100f;
        }
    }

    public override void Frame(Floor floor)
    {
        if (floor.Number != 0)
        {
            return;
        }
        if (Lab.Has("YARDMAP") && !_told)
        {
            _told = true;
            using var file = File.Create(Lab.Text("YARDMAP"));
            for (int t = 0; t < 4096; t++)
            {
                file.WriteByte((byte)Yard.Kind(floor.Storey, t));
            }
            for (int t = 0; t < 4096; t++)
            {
                file.WriteByte((byte)(floor.StandTile(t & 63, t >> 6) ? 1 : 0));
            }
        }
        if (Lab.Number("YARDWALK", 0) is > 0 and var many)
        {
            Walk(floor, many);
        }
    }

    private void Walk(Floor floor, int many)
    {
        var (lx, ly) = floor.LinkAt;
        ly += 8;   // his feet's box
        // (not into the door: that is a way of its own)
        _places ??= Enumerable.Range(0, 4096).Where(t => floor.StandTile(t & 63, t >> 6) && t >> 6 > 21).ToList();
        int here = (ly + 4 >> 3) * 64 + (lx + 4 >> 3);
        _been.Add(here);
        bool Free(int x, int y) => Yard.IsFree((y >> 3) * 64 + (x >> 3));
        if (!(Free(lx, ly) && Free(lx + 15, ly) && Free(lx, ly + 15) && Free(lx + 15, ly + 15)) && _out++ < 12)
        {
            Tower.Say($"frame {Tower.Frame}: his feet's box is over a wall at {lx},{ly}");
        }
        Robot.Keys = 0;
        if (_push > 0)
        {
            if (_push-- % 24 == 0)
            {
                int[] ways = [Up, Down, Left, Right, Up | Left, Up | Right, Down | Left, Down | Right];
                _keys = ways[_dice.Next(8)];
            }
            Robot.Keys = ly < 184 && (_keys & Up) != 0 ? Down : _keys;
            return;
        }
        if (_goal < 0 || Math.Abs((here & 63) - (_goal & 63)) + Math.Abs((here >> 6) - (_goal >> 6)) <= 1)
        {
            if (_goal >= 0)
            {
                _reached++;
                _push = 240;
            }
            if (_reached >= many)
            {
                Tower.Say($"YARD: {_reached} places reached in {Tower.Frame} frames, {_been.Count} of {_places.Count} places stood on, stuck {_stuck}, box over a wall {_out}");
                Robot.Finished = true;
                return;
            }
            _goal = _places[_dice.Next(_places.Count)];
            _way = Way(floor, _goal);
            _since = Tower.Frame;
        }
        if (Tower.Frame - _since > 1500)
        {
            _stuck++;
            Tower.Say($"STUCK at {lx},{ly} on the way to {(_goal & 63) * 8},{(_goal >> 6) * 8}");
            _goal = -1;
            return;
        }
        int from = Nearest(floor, lx, ly), next = _way[from];
        if (next < 0)
        {
            Robot.Keys = _dice.Next(2) == 0 ? Down : Left;
            return;
        }
        int tx = (next & 63) * 8, ty = (next >> 6) * 8;
        if (lx != tx)
        {
            Robot.Keys |= lx < tx ? Right : Left;
        }
        if (ly != ty)
        {
            Robot.Keys |= ly < ty ? Down : Up;
        }
    }

    private int Nearest(Floor floor, int lx, int ly)
    {
        int best = -1, least = int.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            int x = (lx >> 3) + k % 2, y = (ly >> 3) + k / 2, far = Math.Abs(x * 8 - lx) + Math.Abs(y * 8 - ly);
            if (far < least && floor.StandTile(x, y) && _way[y * 64 + x] >= 0)
            {
                (best, least) = (y * 64 + x, far);
            }
        }
        return best < 0 ? (ly + 4 >> 3) * 64 + (lx + 4 >> 3) : best;
    }

    // for every place the next one on the way to the goal
    private static int[] Way(Floor floor, int goal)
    {
        var way = new int[4096];
        Array.Fill(way, -1);
        way[goal] = goal;
        var open = new Queue<int>();
        open.Enqueue(goal);
        while (open.TryDequeue(out int t))
        {
            foreach (int d in new[] { -1, 1, -64, 64 })
            {
                int n = t + d;
                if (n is >= 0 and < 4096 && way[n] < 0 && floor.StandTile(n & 63, n >> 6))
                {
                    way[n] = t;
                    open.Enqueue(n);
                }
            }
        }
        return way;
    }
}
