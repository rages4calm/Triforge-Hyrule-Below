using Triforge.Api;

namespace HyruleBelow;

/// A chicken knows the way over the squeaking slabs, and shows it once. More or less.
internal sealed class FollowRiddle : Riddle
{
    private const int Cell = 32, Rows = 5;
    private readonly List<(int X, int Y)> _way = new();
    private readonly int[] _at = [-1, -1, -1, -1];   // how far each of them is
    private bool _nobody;
    private int _wide, _show, _bad = -1, _badFor, _fails;
    private float _hx, _hy;       // the chicken
    private bool _right;

    public override string Hello => Hard == 0 ? "Some of these slabs squeak. The chicken knows which." : Hard == 1 ? "The chicken has a new way. She found it herself." : "She is in a hurry today.";
    public override string Help => "Stand beside the slabs and watch where she walks. Then take the same ones, from the top.";
    public override string More => "Remember only left, middle or right for each row. Walk off the slabs and she shows it again.";
    public override string Bravo => Hard == 0 ? "She says you walk like a cow. But a quiet one." : null;

    private float OriginX => 256 - _wide * Cell / 2;
    private const float OriginY = 196;
    private int PerStep => Hard switch { 0 => 22, 1 => 18, 2 => 15, _ => 12 };

    public override void Start()
    {
        var r = Floor.Random("follow");
        _wide = Hard switch { 0 => 4, 1 => 5, _ => 6 };
        int least = 7 + 2 * Hard;
        while (_way.Count == 0 || _way[^1].Y < Rows - 1 || _way.Count < least)
        {
            _way.Clear();
            _way.Add((r.Below(_wide), 0));
            while (_way[^1].Y < Rows - 1 && _way.Count < 20)
            {
                var (x, y) = _way[^1];
                // (a slab touches only the one before it: so there is one way, not two)
                var free = new List<(int X, int Y)>();
                foreach (var to in new[] { (X: x - 1, Y: y), (X: x + 1, Y: y), (X: x, Y: y + 1), (X: x, Y: y - 1) })
                {
                    if (to.X >= 0 && to.X < _wide && to.Y is > 0 and < Rows && _way.Count(p => Math.Abs(p.X - to.X) + Math.Abs(p.Y - to.Y) == 1) == 1 && !_way.Contains(to))
                    {
                        free.Add(to);
                    }
                }
                if (free.Count == 0)
                {
                    break;
                }
                _way.Add(r.Of(free));
            }
        }
        Count = 1;
        Home();
    }

    private void Home() => (_hx, _hy, _show) = (OriginX + _way[0].X * Cell + 16, OriginY - 12, -40);

    private (float X, float Y) Middle(int k) => (OriginX + _way[k].X * Cell + 16, OriginY + _way[k].Y * Cell + 20);

    protected override void Work()
    {
        _badFor = Math.Max(0, _badFor - 1);
        _nobody = true;
        Everybody(Step);
        if (_nobody)
        {
            Walk();
        }
    }

    // one of them on the field
    private void Step()
    {
        ref int at = ref _at[Crew.Now];
        int col = (int)MathF.Floor((Cx - OriginX) / Cell), row = (int)MathF.Floor((Cy - OriginY) / Cell);
        bool on = col >= 0 && col < _wide && row is >= 0 and < Rows;
        if (!on)
        {
            at = -1;   // (off it again: from the beginning)
            return;
        }
        _nobody = false;
        int k = _way.IndexOf((col, row));
        // (a little inside before it counts: nobody loses by a toe)
        float ix = Cx - OriginX - col * Cell, iy = Cy - OriginY - row * Cell;
        if (k == at || k >= 0 && k < at)
        {
            at = k;
            return;
        }
        if (ix is < 5 or > Cell - 5 || iy is < 5 or > Cell - 5)
        {
            return;
        }
        if (k == at + 1)
        {
            at = k;
            Game.Sound.PlayEffect(SoundEffect.Tink);
            if (k == _way.Count - 1)
            {
                Done = 1;
            }
            return;
        }
        (_bad, _badFor, at) = (row * _wide + col, 70, -1);
        _fails++;
        Slip("SQUEAK!");
        Game.Sound.PlayEffect(SoundEffect.Cucco);
        Throw(Floor.Storey.Down.X * 8 + 16, 150);
        Home();
    }

    // she walks it, while he waits above
    private void Walk()
    {
        int end = (_way.Count - 1) * PerStep + PerStep;
        _show++;
        if (_show < 0)
        {
            return;
        }
        if (_show > end + 160)
        {
            Home();
            return;
        }
        float part = Math.Min(_way.Count - 1, _show / (float)PerStep - 1);
        if (part < 0)
        {
            (_hx, _hy) = (Middle(0).X, OriginY - 12 + 32 * (part + 1));
            return;
        }
        int k = (int)part;
        var (x, y) = Middle(k);
        var (tx, ty) = Middle(Math.Min(_way.Count - 1, k + 1));
        float f = part - k;
        (_hx, _hy) = (x + (tx - x) * f, y + (ty - y) * f);
        _right = tx > x || tx == x && _right;
        if (_show % PerStep == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
            if (k == _way.Count / 2 && _fails == 0)
            {
                Say("...left. No. Yes.", _hx, _hy - 20, 50);
            }
        }
        if (_show == end)
        {
            Say(_fails > 1 ? "BAWK. (Watch my feet.)" : "Bawk!", _hx, _hy - 20, 70);
        }
    }

    public override void Draw(bool here)
    {
        int seen = Won > 0 ? _way.Count : _at.Max() + 1;
        for (int i = 0; i < _wide * Rows; i++)
        {
            int x = i % _wide, y = i / _wide, k = _way.IndexOf((x, y));
            bool bad = here && _badFor > 0 && _bad == i, trod = k >= 0 && k < seen;
            // after two mistakes her feet leave marks
            bool mark = here && _fails >= 2 && k >= 0 && _show > 0 && _show / PerStep > k && _show / PerStep < k + 6 + 2 * _fails;
            Put(RiddleArt.Slab(30, 30, bad ? 0xc84038 : trod ? 0x50a858 : mark ? 0xa8a090 : 0x7c7890, bad || trod), OriginX + x * Cell + 1, OriginY + y * Cell + 1);
        }
        bool walks = here && _show > 0 && _show < _way.Count * PerStep;
        Stand(RiddleArt.Chicken(walks ? Age / 5 : 0, _right), _hx, _hy, walks ? Math.Abs(3 * MathF.Sin(Age * .4f)) : 0);
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        if (_at[0] < 0 && _show < _way.Count * PerStep)
        {
            return Cy < OriginY - 4 ? 0 : walk(Middle(0).X, OriginY - 12, null);
        }
        var (x, y) = Middle(Math.Min(_way.Count - 1, _at[0] + 1));
        return walk(x, y - 4, (i, j) =>
        {
            int col = (int)MathF.Floor((i - OriginX) / Cell), row = (int)MathF.Floor((j - OriginY) / Cell);
            int k = _way.IndexOf((col, row));
            return col >= 0 && col < _wide && row is >= 0 and < Rows && (k < 0 || k > _at[0] + 1);
        });
    }
#endif
}
