using Triforge.Api;

namespace HyruleBelow;

/// Each slab sends so many chickens onto the scale. It wants an exact number, and one too many is too many.
internal sealed class ScaleRiddle : Riddle
{
    private int[] _worth = [];
    private bool[] _on = [];
    private int _want, _answer, _pile, _under = -1, _calm, _crash;   // _answer: bits of the slabs that are right

    public override string Hello => Hard == 0 ? "Weigh out the right number of chickens. Please don't ask why." : Hard == 1 ? "The chickens are back. They have eaten." : "Chickens again. Now with a fox.";
    public override string Help => "Every slab has a number. Together they must make the number on the scale. Step again to take one back.";
    public override string More => Enumerable.Range(0, _worth.Length).Where(k => (_answer >> k & 1) != 0 && !_on[k]).Select(k => $"One of the right slabs is the {_worth[k]}. You did not hear that from me.").FirstOrDefault() ?? "You stand on enough slabs. One of them is too much.";
    public override string Bravo => Hard == 0 ? "Exactly right. The chickens will be billed." : null;

    private int Columns => _worth.Length switch { <= 6 => 3, _ => 4 };

    public override void Start()
    {
        var r = Floor.Random("scale");
        int many = Hard switch { 0 => 4, 1 => 6, _ => 8 };
        while (true)
        {
            var bag = Enumerable.Range(1, 9).ToList();
            _worth = Enumerable.Range(0, many).Select(_ => { int n = r.Of(bag); bag.Remove(n); return n; }).ToArray();
            if (Hard >= 2)
            {
                _worth[r.Below(many)] = -r.Range(2, 4);
            }
            _answer = r.Range(1, (1 << many) - 1);
            int parts = System.Numerics.BitOperations.PopCount((uint)_answer);
            _want = Sum(_answer);
            // (the fox is needed, and no single slab does it)
            bool fox = Hard < 2 || Enumerable.Range(0, many).Any(k => _worth[k] < 0 && (_answer >> k & 1) != 0);
            if (parts == Math.Min(4, 2 + (Hard + 1) / 2) && _want is >= 6 and <= 21 && fox && !_worth.Contains(_want))
            {
                break;
            }
        }
        _on = new bool[many];
    }

    private int Sum(int bits)
    {
        int sum = 0;
        for (int k = 0; k < _worth.Length; k++)
        {
            sum += (bits >> k & 1) != 0 ? _worth[k] : 0;
        }
        return sum;
    }

    private (float X, float Y) Place(int k)
    {
        int row = k / Columns, inRow = Math.Min(Columns, _worth.Length - row * Columns);
        return (256 + (k % Columns - (inRow - 1) / 2f) * 48, 262 + row * 44);
    }

    private int Total => Enumerable.Range(0, _on.Length).Sum(k => _on[k] ? _worth[k] : 0);

    protected override void Work()
    {
        if (_crash > 0)
        {
            if (++_crash > 90)
            {
                (_crash, _pile) = (0, 0);
                Array.Clear(_on);
            }
            return;
        }
        int under = Under(_under, _worth.Length, Place, 15, 12);
        if (under >= 0 && under != _under)
        {
            _on[under] = !_on[under];
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
            if (_worth[under] < 0)
            {
                Say(_on[under] ? "FOX!" : "Oh. He's gone.", 300, 200, 60);
            }
        }
        _under = under;
        int total = Math.Max(0, Total);
        if (_pile != total && Age % 6 == 0)
        {
            _pile += Math.Sign(total - _pile);
            Game.Sound.PlayEffect(_pile % 4 == 1 ? SoundEffect.Cucco : SoundEffect.Tink);
            _calm = 0;
        }
        if (_pile > _want + 2 || _pile == total && _pile > _want && ++_calm > 30)
        {
            Slip();
            Say("Too... many...", 256, 190 - _pile * 5, 80);
            Game.Sound.PlayEffect(SoundEffect.Shatter);
            (_crash, _calm) = (1, 0);
            return;
        }
        if (_pile == total && Total == _want && ++_calm > 40)
        {
            Done = 1;
        }
    }

    public override void Draw(bool here)
    {
        for (int k = 0; k < _worth.Length; k++)
        {
            var (x, y) = Place(k);
            bool on = _on[k];
            Put(RiddleArt.Slab(30, 24, _worth[k] < 0 ? 0xc06028 : on ? 0x48a050 : 0x587098, on, _worth[k].ToString()), x - 15, y - 12);
        }
        Put(RiddleArt.Slab(40, 12, 0xb8a060), 236, 192, 204);
        int n = Won > 0 ? _want : _pile;
        Put(RiddleArt.Slab(64, 16, n > _want ? 0x702028 : n == _want ? 0x206028 : 0x282030, true, $"{n} of {_want}"), 224, 206);
        for (int k = n - 1; k >= 0; k--)
        {
            // the higher, the more it sways
            float sway = k * k * .035f * MathF.Sin(Age * .05f + k * .12f), x = 256 + Math.Clamp(sway, -14, 14), y = 196 - k * 5;
            if (_crash > 0)
            {
                int way = k * 37 % 17 - 8;
                x += way * _crash * .35f;
                y = Math.Min(230 + k * 29 % 60, y - 1.5f * _crash + .06f * _crash * _crash);
            }
            Put(RiddleArt.Chicken(_crash > 0 ? Age / 3 + k : Age / 20 + k, k % 2 == 0), x - 8, y - 14, _crash > 0 ? 470 : 206 + (n - k));
        }
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        bool On(int x, int y, int but)
        {
            for (int k = 0; k < _worth.Length; k++)
            {
                var (px, py) = Place(k);
                if (k != but && Math.Abs(x - px) < 18 && Math.Abs(y - py) < 15)
                {
                    return true;
                }
            }
            return false;
        }
        for (int k = 0; k < _worth.Length; k++)
        {
            if (_on[k] != ((_answer >> k & 1) != 0))
            {
                var (x, y) = Place(k);
                return _under == k ? walk(x, y + 24, null) : walk(x, y, (i, j) => On(i, j, k));
            }
        }
        return 0;
    }
#endif
}
