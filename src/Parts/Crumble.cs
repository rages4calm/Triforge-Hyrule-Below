using Triforge.Api;

namespace HyruleBelow;

/// Block 2: stones that hold for a moment. A stone he steps on cracks, shakes and falls; eight seconds later it is back.
/// Foes do not break one, but where it is gone they fall like he does. On the riddle's floor the stones are large and patient:
/// one falls when he has left it, and the stairs open when every stone has carried him once.
internal sealed class Crumble : Part
{
    private const int Away = 8 * 60;      // so long a stone is gone
    private const int Again = 150;        // the riddle: on firm ground so long, then all stones are back

    private sealed class Stone { public int X, Y, Age, Holds; }

    private readonly List<Stone> _under = new();       // stepped on
    private readonly List<Stone> _gone = new();
    private readonly HashSet<(int, int)> _touched = new();
    private Floor _floor, _left;
    private int _since, _lastSound, _firm, _tries, _solved;
    private readonly (int X, int Y)?[] _on = new (int, int)?[Crew.Most];   // the riddle: the stone each of them stands on

    /// How long a stone holds after his first step: less, the higher he is.
    private static int HoldsOn(Floor floor) => floor.Step switch { 1 => 60, 2 or 3 or 5 => 50, 9 => 42, _ => 46 };

    private static bool Is(Floor floor) => floor.Storey is { Trick: Trick.Crumble, Squares.Count: > 0 };

    public override void Begin(bool resumed) => Forget();

    public override void End() => Forget();

    private void Forget()
    {
        _under.Clear();
        _gone.Clear();
        _touched.Clear();
        _floor = null;
        Array.Clear(_on);
        _since = _firm = _solved = 0;
        _lastSound = -99;
    }

    // every visit begins with all its stones (Drawn: before anything of it is seen)
    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        floor.Platform?.Restore();
        _floor = floor;
        if (_left != floor)
        {
            _tries = 0;
        }
        floor.Plan.Count = floor.Storey.IsRiddle ? 6 : 0;
        floor.Plan.Done = 0;
    }

    public override void Arrive(Floor floor, Way way)
    {
        // the floor he came from is whole again when he looks down on it
        if (_left != null && _left != floor && _left.HasPicture)
        {
            _left.Platform?.Restore();
        }
        _left = null;
        if (_floor == floor && !floor.Record.Open)
        {
            string note = floor.Storey.IsRiddle ? "crumble.riddle" : "crumble.told";
            if (Tower.Climb.Notes.TryAdd(note, 1))
            {
                Tower.Announce(floor.Storey.IsRiddle ? "Every stone wants to carry you. Once." : "Please keep walking. The floor has a weak moment.");
            }
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (_floor == floor)
        {
            _left = floor;
        }
    }

    public override void Frame(Floor floor)
    {
        if (_floor != floor || floor.Platform is not { } platform)
        {
            return;
        }
        _since++;
        if (floor.Storey.IsRiddle)
        {
            Riddle(floor, platform);
        }
        else
        {
            Crew.Each(Step, floor, platform);
        }
        Fall(floor, platform);
        Return(floor);
    }

    // ---- ordinary floors

    private void Step(Floor floor, Platform platform)
    {
        if (Game.Link.Z > 0)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        // the four corners of his feet, a little inside
        for (int k = 0; k < 4; k++)
        {
            int x = lx + (k % 2 == 0 ? 4 : 11), y = ly + (k < 2 ? 13 : 21);
            int tile = (y >> 3) * 64 + (x >> 3);
            if ((uint)tile > 4095 || floor.Storey.Kind[tile] != 3)
            {
                continue;
            }
            var at = (X: x / 16 * 16, Y: y / 16 * 16);
            if (platform.Missing.Contains(at) || !_touched.Add(at))
            {
                continue;
            }
            // (who has just come down here gets a moment to find his feet)
            _under.Add(new Stone { X = at.X, Y = at.Y, Holds = HoldsOn(floor) + (_since < 40 ? 40 : 0) });
            if (Tower.Frame - _lastSound > 14)
            {
                _lastSound = Tower.Frame;
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
        }
    }

    /// For the tower's hand: a brittle stone lies under this square of so many pixels (its left upper corner), and holds yet.
    internal bool CanLoosen(Floor floor, int x, int y, int side) => _floor == floor && floor.Platform != null && !floor.Storey.IsRiddle && Under(x, y, side).Any(at => Waits(floor, at));

    /// They give way after so many frames, without anybody on them, and come back as they always do.
    internal void Loosen(Floor floor, int x, int y, int side, int holds)
    {
        foreach (var at in Under(x, y, side).Where(at => Waits(floor, at)))
        {
            _touched.Add(at);
            _under.Add(new Stone { X = at.X, Y = at.Y, Holds = holds });
        }
    }

    private bool Waits(Floor floor, (int X, int Y) at) => floor.Storey.TilesOf(at.X, at.Y).Any(t => floor.Storey.Kind[t] == 3) && !_touched.Contains(at) && !floor.Platform.Missing.Contains(at);

    // the stones (16 x 16) that lie in it with more than half of them
    private static IEnumerable<(int X, int Y)> Under(int x, int y, int side)
    {
        for (int j = (y + 7) / 16 * 16; j < y + side - 7; j += 16)
        {
            for (int i = (x + 7) / 16 * 16; i < x + side - 7; i += 16)
            {
                yield return (i, j);
            }
        }
    }

    private void Fall(Floor floor, Platform platform)
    {
        for (int k = _under.Count - 1; k >= 0; k--)
        {
            var stone = _under[k];
            stone.Age++;
            if (stone.Age == 1 || stone.Age == stone.Holds / 2)
            {
                TrickArt.Brittle(floor.Storey, floor.Storey.M, floor.Level.Px, stone.X, stone.Y, stone.Age == 1 ? 1 : 2);
            }
            if (stone.Age < stone.Holds)
            {
                continue;
            }
            _under.RemoveAt(k);
            floor.Break(stone.X, stone.Y);
            _gone.Add(new Stone { X = stone.X, Y = stone.Y });
            if (Tower.Frame - _lastSound > 7)
            {
                _lastSound = Tower.Frame;
                Game.Sound.PlayEffect(SoundEffect.Shatter);
            }
        }
    }

    private void Return(Floor floor)
    {
        for (int k = _gone.Count - 1; k >= 0; k--)
        {
            var stone = _gone[k];
            if (floor.Storey.IsRiddle && _solved == 0 || ++stone.Age < Away)
            {
                continue;
            }
            _gone.RemoveAt(k);
            _touched.Remove((stone.X, stone.Y));
            floor.Rise(stone.X, stone.Y);
        }
    }

    // ---- the riddle

    private void Riddle(Floor floor, Platform platform)
    {
        if (_solved > 0 || floor.Record.Open)
        {
            return;
        }
        var storey = floor.Storey;
        for (int k = 0; k < Crew.Most; k++)
        {
            if (k > 0 && (k >= Crew.Count || !Crew.Stands(Crew.All[k])))
            {
                _on[k] = null;   // (who is not there carries nothing down)
            }
        }
        Crew.Each(Walk, floor, platform);
        if (_touched.Count == storey.Squares.Count)
        {
            _solved = Tower.Frame;
            floor.Plan.Done = floor.Plan.Count;
            foreach (var stone in _gone.Concat(_under))
            {
                stone.Age = Math.Max(stone.Age, Away - 70 - storey.Answer.Count * 4);   // (soon they are all back, and stay)
            }
            return;
        }
        // on firm ground, and some are gone while others are not: once more from the beginning
        _firm = Array.TrueForAll(_on, at => at == null) && _touched.Count > 0 && _under.Count == 0 && Crew.AllAre(() => IsFirm(floor)) ? _firm + 1 : 0;
        if (_firm > Again)
        {
            _firm = 0;
            _tries++;
            floor.Plan.Done = 0;
            int after = 0;
            foreach (var stone in _gone)
            {
                floor.Rise(stone.X, stone.Y, after += 3);
            }
            _gone.Clear();
            _touched.Clear();
            Game.Sound.PlayEffect(SoundEffect.Error);
        }
    }

    private static bool IsFirm(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        return floor.Stand(lx, ly + 8);
    }

    // one of them, from stone to stone
    private void Walk(Floor floor, Platform platform)
    {
        var storey = floor.Storey;
        ref var on = ref _on[Crew.Now];
        var (lx, ly) = floor.LinkAt;
        int cx = lx + 8, cy = ly + 16;
        // the stone under him: he has to be well over a new one before the old one counts as left
        (int X, int Y)? now = null;
        foreach (var (x, y) in storey.Squares)
        {
            int inside = on == (x, y) ? -3 : 5;
            if (cx >= x + inside && cx < x + 32 - inside && cy >= y + inside && cy < y + 32 - inside && !platform.Missing.Contains((x, y)))
            {
                now = (x, y);
                break;
            }
        }
        bool between = now == null && on is { } old && cx > old.X - 6 && cx < old.X + 38 && cy > old.Y - 6 && cy < old.Y + 38;
        if (now != on && !between)
        {
            if (on is { } left && Array.FindAll(_on, at => at == left).Length == 1 && _touched.Add(left))   // (nobody else stands on it)
            {
                _under.Add(new Stone { X = left.X, Y = left.Y, Holds = 6 });
                if (Tower.Climb.Notes.ContainsKey("crumble.riddle"))
                {
                    floor.Plan.Done = Math.Min(5, _touched.Count * 6 / storey.Squares.Count);
                }
            }
            if (now is { } to)
            {
                TrickArt.Brittle(storey, storey.M, floor.Level.Px, to.X, to.Y, 1);
                Game.Sound.PlayEffect(SoundEffect.Tink);
            }
            on = now;
        }
    }

    // after two failed tries the next right stone shines, as long as he has done all right so far
    public override void Always()
    {
        if (_floor is not { Storey.IsRiddle: true } floor || Tower.Here != floor || _solved > 0 || floor.Record.Open || _tries < 2 || Tower.Frame / 20 % 2 == 0)
        {
            return;
        }
        var answer = floor.Storey.Answer;
        int k = _touched.Count + _on.Distinct().Count(at => at != null);
        if (k >= answer.Count)
        {
            return;
        }
        for (int i = 0; i < k; i++)
        {
            var (px, py) = Place(answer[i]);
            if (i < _touched.Count ? !_touched.Contains((px, py)) : !_on.Contains((px, py)))
            {
                return;
            }
        }
        var (x, y) = Place(answer[k]);
        Game.Graphics.DrawWorldStanding(TrickArt.Shine, 0, floor.ToWorldX(x), floor.ToWorldY(y), floor.ToWorldY(y) - 8);
    }

    /// The left upper corner of a stone of the riddle's answer, in room pixels.
    public static (int X, int Y) Place((int X, int Y) stone) => TrickPlan.FieldPlace(stone);

    /// For the robot: how many stones he has left behind, and the one he is on.
    public int Walked => _touched.Count;
    /// So many frames until a stone under feet at this tile falls (2 x 2 tiles); 999: none of them has been stepped on.
    public int HoldsFor(int x, int y)
    {
        int least = 999;
        foreach (var stone in _under)
        {
            if (stone.X / 8 - x is > -2 and < 2 && stone.Y / 8 - y is > -2 and < 2)
            {
                least = Math.Min(least, stone.Holds - stone.Age);
            }
        }
        return least;
    }

    public (int X, int Y)? Standing => _on[0];
}
