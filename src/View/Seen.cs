using System.Diagnostics;
using System.Numerics;
using System.Threading.Tasks;

namespace HyruleBelow;

// The order in which a picture is made, and what need not be made at all: first the tower, then the land and the sky only where
// one sees past it, and nothing beyond the screen's sides. No game types in here.
internal sealed partial class TowerView
{
    /// The part of the picture that can be on the screen: its columns, and its rows from the top on. The rest of it is not drawn.
    public int From, To = int.MaxValue, Bottom = int.MaxValue;

    /// And from which row on (a multiple of 16).
    public int Begin;

    // one level and what is under it, down to the next one
    private struct Stage
    {
        public Level Level, Below, Wall;
        public float Down, Tall, Slab;             // its depth under the plane Link is on, how tall its storey is, how thick its slab
        public float Under, Next, NextDown;        // as shares of the sight line: its slab's lower side, the next level; that one's depth
        public Light In, Out;                      // the light down there: inside of the tower, outside
        public int Plain;                          // how much of the next level is only its color (0-256)
        public float[] Reach;                      // by direction: how far from the vanishing point the tower still reaches, from here on down
    }

    // how deep the levels lie, for one eye: the same for every sight line of a picture
    private sealed class Path
    {
        public float Base;   // the first level's depth under the plane Link is on
        public int Much;     // how much air lies before it (0-256)
        public Stage[] Stages = [];
    }

    private readonly Path _on = new(), _under1 = new();   // from Levels[0] on; from Levels[1] on (between two floors)
    private readonly List<Level> _known = new();
    private float[][] _clear = [];   // by level: pixels to the outside of everything from the wall under it down to the ground, at a quarter
    private readonly float[] _outline = new float[128 * 128];   // the same of all levels together
    private byte[] _want = [];       // by half-size place: 1 where land or sky is seen
    private uint[] _upper = [];      // between two floors: the picture with the upper one
    private ParallelOptions _all = new();

    private (float At, float Size, float Q, float Over, int Low)[] _veils = [];   // the clouds under him, as Veil wants them
    private int _veiled;
    private Light _open;   // the light on the outer walls

    private void Ways()
    {
        _open = new Light(this, 0, false, _haze, 0);
        _veiled = 0;
        if (_veils.Length < Clouds.Length)
        {
            _veils = new (float, float, float, float, int)[Clouds.Length + 4];
        }
        for (int n = 0; n < Clouds.Length; n++)
        {
            if (Clouds[n].At > 0)
            {
                _veils[_veiled++] = (Clouds[n].At, Clouds[n].Size, 1 + Clouds[n].At / F, Over(Clouds[n].At), _low[n]);
            }
        }
        Fill(_on, 0, Moving ? -Lift : 0);
        if (Moving)
        {
            Fill(_under1, 1, Step - Lift);
        }
        bool same = _known.Count == Levels.Count;
        for (int i = 0; same && i < _known.Count; i++)
        {
            same = ReferenceEquals(_known[i], Levels[i]);
        }
        if (same)
        {
            return;
        }
        _known.Clear();
        _known.AddRange(Levels);
        int have = _clear.Length;
        if (have < _known.Count)
        {
            Array.Resize(ref _clear, _known.Count + 8);
            for (int i = have; i < _clear.Length; i++)
            {
                _clear[i] = new float[128 * 128];
            }
        }
        Array.Fill(_outline, 1e6f);
        foreach (var level in _known)
        {
            Least(_outline, _outline, level.Far, level.Far);
        }
        for (int j = _known.Count - 1; j >= 0; j--)
        {
            bool last = j == _known.Count - 1;
            var next = last ? _known[j] : _known[j + 1];
            Least(_clear[j], next.Far, (_known[j].Wall ?? next).Far, last ? next.Far : _clear[j + 1]);
        }
    }

    private void Fill(Path path, int first, float down)
    {
        int n = Levels.Count;
        path.Base = down;
        path.Much = (int)(256 * (.04f * Math.Min(1, down / 20) + (1 - MathF.Exp(-down / 1100)) * .8f));
        if (path.Stages.Length < n)
        {
            path.Stages = new Stage[n + 8];
        }
        for (int j = first; j < n; j++)
        {
            bool last = j == n - 1;
            var next = last ? Levels[j] : Levels[j + 1];
            float d = down + _down[j] - _down[first], slab = MathF.Min(Slab, _tall[j] * .22f), dn = last ? Depth : down + _down[j + 1] - _down[first], qe = 1 + dn / F;
            path.Stages[j] = new Stage
            {
                Level = Levels[j], Below = next, Wall = Levels[j].Wall ?? next,
                Down = d, Tall = _tall[j], Slab = slab, Under = 1 + (d + slab) / F, Next = qe, NextDown = dn,
                In = new Light(this, dn, true, _haze, j - first + 1), Out = new Light(this, dn, false, _haze, j - first + 1),
                Plain = (int)(256 * Math.Clamp((qe - 1.7f) / 1.1f, 0, .92f)),
                Reach = _reaches[Group(j)],
            };
        }
    }

    // the levels from 0, 1, 2, 3, 5, 9, 17, 33 on
    private const int Groups = 8;
    private readonly float[][] _reaches = Enumerable.Range(0, Groups).Select(_ => new float[Turn]).ToArray();
    private static int Group(int level) => level < 3 ? level : Math.Min(Groups - 1, 2 + BitOperations.Log2((uint)level - 1));
    private static int Start(int group) => group < 3 ? group : (1 << group - 2) + 1;

    private static void Least(float[] to, float[] a, float[] b, float[] c)
    {
        for (int i = 0; i < to.Length; i += Vector<float>.Count)
        {
            Vector.Min(Vector.Min(new Vector<float>(a, i), new Vector<float>(b, i)), new Vector<float>(c, i)).CopyTo(to, i);
        }
    }

    private void Picture()
    {
        (_from, _to, _bottom) = (Math.Clamp(From, 0, _w), Math.Clamp(To, 0, _w), Math.Clamp(Bottom, 0, _h));
        if (_from >= _to)
        {
            (_from, _to) = (0, _w);
        }
        if (_all.MaxDegreeOfParallelism != Threads)
        {
            _all = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        }
        if (_want.Length != _w2 * _h2)
        {
            _want = new byte[_w2 * _h2];
        }
        long t0 = Stopwatch.GetTimestamp();
        int rows = (_bottom + 7) / 8, half = (_bottom / 2 + 2 + 7) / 8, begin = Math.Clamp(Begin, 0, _bottom) / 16;
        Parallel.For(0, 8, _all, i => Reach(i * Turn / 8, (i + 1) * Turn / 8));
        Array.Clear(_want);
        if (Simple)
        {
            Nets();
        }
        if (Moving && _upper.Length != _w * _h)
        {
            _upper = new uint[_w * _h];
        }
        Parallel.For(begin * 2, rows, _all, i =>
        {
            int from = i * 8, to = Math.Min(_bottom, from + 8);
            if (Moving)
            {
                Both(from, to);
            }
            else
            {
                Rows(from, to);
            }
        });
        long t1 = Stopwatch.GetTimestamp();
        if (Sharp < 256)   // (else all of the land is drawn at full size)
        {
            Parallel.For(begin, half, _all, i => Half(i * 8, Math.Min(_bottom / 2 + 2, i * 8 + 8)));
        }
        long t2 = Stopwatch.GetTimestamp();
        Parallel.For(begin * 2, rows, _all, i => Beyond(i * 8, Math.Min(_bottom, i * 8 + 8)));
        long t3 = Stopwatch.GetTimestamp();
        Cost[0] += t1 - t0;
        Cost[1] += t2 - t1;
        Cost[2] += t3 - t2;
    }

    // marks the half-size places a row needs (Behind takes four around each pixel)
    private void Wanted(int row)
    {
        var line = _px.AsSpan(row * _w, _to);
        int above = (row + 1 >> 1) * _w2;
        for (int x = _from; x < _to;)
        {
            int open = line[x..].IndexOf(0u);
            if (open < 0)
            {
                return;
            }
            x += open;
            int end = line[x..].IndexOfAnyExcept(0u);
            end = end < 0 ? _to : x + end;
            int a = x + 1 >> 1, much = (end >> 1) + 2 - a;   // (the last pixel, end - 1, needs end / 2 and the one after it)
            _want.AsSpan(above + a, much).Fill(1);
            _want.AsSpan(above + _w2 + a, much).Fill(1);
            x = end;
        }
    }

    // land, its lights, clouds and the floor's shade in some rows of the half-size picture
    private void Half(int from, int to)
    {
        const int most = 64, gap = 12;   // (a short piece between two others is made with them)
        Span<int> spans = stackalloc int[most * 2], counts = stackalloc int[to - from], starts = stackalloc int[to - from];
        Span<int> all = stackalloc int[most * 2 * 8];
        var l0 = Levels[0];
        for (int j = from; j < to; j++)
        {
            int n = 0;
            var want = _want.AsSpan(j * _w2, _w2);
            for (int x = 0; x < _w2;)
            {
                int begin = want[x..].IndexOf((byte)1);
                if (begin < 0)
                {
                    break;
                }
                begin += x;
                int end = want[begin..].IndexOf((byte)0);
                end = end < 0 ? _w2 : begin + end;
                if (n > 0 && (begin - spans[n - 1] < gap || n == spans.Length))
                {
                    spans[n - 1] = end;
                }
                else
                {
                    (spans[n], spans[n + 1]) = (begin, end);
                    n += 2;
                }
                x = end;
            }
            int first = 0;
            if (n > 0 && !Moving)
            {
                float line = _top + 2 * j - 1, y = CamY + line - 112, x = CamX + _left - 1 - 128;
                int y0 = (int)y - 2, y1 = (int)y + 2;
                while (first < spans[0] && Shut(l0, x + 2 * first, y0, y1))
                {
                    first++;
                }
            }
            (counts[j - from], starts[j - from]) = (n, first);
            spans[..n].CopyTo(all[((j - from) * most * 2)..]);
            if (n > 0)
            {
                Below(j, first, spans[..n]);
            }
        }
        Lights(from, to);
        for (int j = from; j < to; j++)
        {
            if (counts[j - from] > 0)
            {
                Sky(j, starts[j - from], all.Slice((j - from) * most * 2, counts[j - from]));
            }
        }
    }
}
