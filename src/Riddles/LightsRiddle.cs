using Triforge.Api;

namespace HyruleBelow;

/// Bedtime: every slab has a face. A step on it turns it and its neighbours: who sleeps wakes up, who is awake falls asleep.
internal sealed class LightsRiddle : Riddle
{
    private static readonly string[] s_woken = ["Hey!", "I was asleep!", "Stop that!", "Wha...?", "Again?!", "Who turned on the light?"];
    private int _n, _under = -1;
    private bool[] _awake = [], _press = [];

    public override string Hello => Hard == 0 ? "Bedtime. Step on somebody and he goes to sleep. His neighbours are light sleepers." : Hard == 1 ? "Bedtime again. There are more of them." : "Nobody up here sleeps. Please do something.";
    public override string Help => "A step turns a slab and the four beside it. The order does not matter, and twice is like never.";
    public override string More => Enumerable.Range(0, _n * _n).Where(k => _press[k]).Select(k => $"Step on row {k / _n + 1}, number {k % _n + 1} from the left. That one helps.").FirstOrDefault() ?? Help;
    public override string Bravo => Hard == 0 ? "All asleep. Now quietly..." : null;

    public override void Start()
    {
        var r = Floor.Random("bedtime");
        _n = Hard < 2 ? 3 : 4;
        int steps = Hard switch { 0 => 2, 1 => 4, 2 => 4, _ => 6 };
        do
        {
            _awake = new bool[_n * _n];
            _press = new bool[_n * _n];
            for (int k = 0; k < steps;)
            {
                int i = r.Below(_n * _n);
                if (!_press[i])
                {
                    k++;
                    Turn(i);
                }
            }
        }
        while (_awake.Count(a => a) < 3);
    }

    private void Turn(int i)
    {
        _press[i] = !_press[i];
        int x = i % _n, y = i / _n;
        foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            if (x + dx >= 0 && x + dx < _n && y + dy >= 0 && y + dy < _n)
            {
                _awake[(y + dy) * _n + x + dx] ^= true;
            }
        }
    }

    private (float X, float Y) Place(int i) => (256 + (i % _n - (_n - 1) / 2f) * 44, 272 + (i / _n - (_n - 1) / 2f) * 44);

    protected override void Work()
    {
        int under = Under(_under, _n * _n, Place, 12, 12);
        if (under >= 0 && under != _under)
        {
            var was = (bool[])_awake.Clone();
            Turn(under);
            for (int i = 0; i < _awake.Length; i++)
            {
                if (_awake[i] && !was[i] && Dice.Next(2) == 0)
                {
                    var (x, y) = Place(i);
                    Say(s_woken[Dice.Next(s_woken.Length)], x, y - 14, 45);
                    break;
                }
            }
            Game.Sound.PlayEffect(_awake[under] ? SoundEffect.Tink : SoundEffect.HammerPeg);
        }
        _under = under;
        Done = _awake.Any(a => a) ? 0 : 1;
    }

    // the fanfare wakes everybody up
    protected override void After()
    {
        if (Won == 45)
        {
            Array.Fill(_awake, true);
            Say("WHAT NOW?!", 256, 240, 80, Numbers.Gold);
            Game.Sound.PlayEffect(SoundEffect.Cucco);
        }
        if (Won is > 170 and < 1000 && Won % 14 == 0 && Array.IndexOf(_awake, true) is >= 0 and var i)
        {
            _awake[i] = false;
        }
        if (Won > 9000)
        {
            Array.Clear(_awake);
        }
    }

    public override void Draw(bool here)
    {
        for (int i = 0; i < _n * _n; i++)
        {
            var (x, y) = Place(i);
            Put(_awake[i] ? RiddleArt.Awake : RiddleArt.Asleep, x - 12, y - 12);
        }
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        int i = Array.IndexOf(_press, true);
        if (i < 0)
        {
            return 0;
        }
        var (tx, ty) = Place(i);
        bool Slab(int x, int y)
        {
            for (int k = 0; k < _n * _n; k++)
            {
                var (px, py) = Place(k);
                if (k != i && Math.Abs(x - px) < 15 && Math.Abs(y - py) < 15)
                {
                    return true;
                }
            }
            return false;
        }
        return _under == i ? walk(tx + 22, ty, null) : walk(tx, ty, Slab);
    }
#endif
}
