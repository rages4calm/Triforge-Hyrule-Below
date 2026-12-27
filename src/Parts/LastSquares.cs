using Triforge.Api;

namespace HyruleBelow;

/// The slabs of floor 100: nine columns, seven rows. One cracks and shakes, falls a moment later, and comes up again when it
/// is told to. Everything on this roof is the same on both sides of the middle column.
internal sealed class LastSquares(Floor floor)
{
    public const int Left = 112, Top = 224, Size = 32, Columns = 9, Rows = 7;

    /// So many frames a slab warns before it falls.
    public const int Warns = 60;

    private sealed class Slab { public int X, Y, Age, Back; }

    private readonly List<Slab> _cracks = new(), _gone = new();
    private readonly List<(int X, int Y)> _before = new();
    private int _heard = -99;

    public static (int X, int Y) Corner(int c, int r) => (Left + c * Size, Top + r * Size);

    /// The slab under this point (room pixels); null: none.
    public static (int C, int R)? At(float x, float y)
    {
        int c = (int)MathF.Floor((x - Left) / Size), r = (int)MathF.Floor((y - Top) / Size);
        return (uint)c < Columns && (uint)r < Rows ? (c, r) : null;
    }

    /// One that can fall at all.
    public bool MayFall(int c, int r) => (uint)c < Columns && (uint)r < Rows && floor.Storey.Squares.Contains(Corner(c, r));

    public bool IsThere(int c, int r) => !floor.Platform.Missing.Contains(Corner(c, r));

    public bool IsCracking(int c, int r)
    {
        var at = Corner(c, r);
        return _cracks.Exists(s => (s.X, s.Y) == at);
    }

    /// Nothing falls and nothing comes up.
    public bool IsCalm => _cracks.Count == 0 && _gone.Count == 0 && !floor.Platform.IsRising;

    /// It cracks now and falls after its warning. back: so many frames later it comes up by itself (0: not).
    public void Crack(int c, int r, int back = 0)
    {
        if (!MayFall(c, r) || !IsThere(c, r) || IsCracking(c, r))
        {
            return;
        }
        var (x, y) = Corner(c, r);
        _cracks.Add(new Slab { X = x, Y = y, Back = back });
        Sound(SoundEffect.Thud, 14);
    }

    /// It comes up again after so many frames.
    public void Rise(int c, int r, int after)
    {
        var (x, y) = Corner(c, r);
        _gone.RemoveAll(s => s.X == x && s.Y == y);
        if (!IsThere(c, r))
        {
            floor.Rise(x, y, after);
        }
    }

    /// All that are missing, one after the other.
    public void RiseAll(int after = 10, int between = 4)
    {
        _cracks.Clear();
        _gone.Clear();
        foreach (var (x, y) in floor.Platform.Missing.ToArray())
        {
            floor.Rise(x, y, after);
            after += between;
        }
    }

    public void Frame()
    {
        // where one has fallen or come up the ones beside it were drawn anew, without their cracks
        var changed = _before.Except(floor.Platform.Missing).Concat(floor.Platform.Missing.Except(_before)).ToArray();
        if (changed.Length > 0)
        {
            _before.Clear();
            _before.AddRange(floor.Platform.Missing);
            foreach (var slab in _cracks.Where(s => s.Age > 0 && Array.Exists(changed, c => Math.Abs(c.X - s.X) <= Size && Math.Abs(c.Y - s.Y) <= Size)))
            {
                Cracked(slab);
            }
        }
        for (int k = _cracks.Count - 1; k >= 0; k--)
        {
            var slab = _cracks[k];
            slab.Age++;
            if (slab.Age == 1 || slab.Age == Warns / 2)
            {
                Cracked(slab);
            }
            if (slab.Age < Warns)
            {
                continue;
            }
            _cracks.RemoveAt(k);
            floor.Break(slab.X, slab.Y);
            Sound(SoundEffect.Shatter, 7);
            if (slab.Back > 0)
            {
                slab.Age = 0;
                _gone.Add(slab);
            }
        }
        for (int k = _gone.Count - 1; k >= 0; k--)
        {
            if (++_gone[k].Age >= _gone[k].Back)
            {
                floor.Rise(_gone[k].X, _gone[k].Y);
                _gone.RemoveAt(k);
            }
        }
    }

    private void Cracked(Slab slab) => TrickArt.Brittle(floor.Storey, floor.Storey.M, floor.Level.Px, slab.X, slab.Y, slab.Age < Warns / 2 ? 1 : 2);

    private void Sound(SoundEffect effect, int pause)
    {
        if (Tower.Now.Frame - _heard > pause)
        {
            _heard = Tower.Now.Frame;
            Game.Sound.PlayEffect(effect);
        }
    }
}
