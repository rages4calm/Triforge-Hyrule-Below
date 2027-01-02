using Triforge.Api;

namespace HyruleBelow;

// The machine a floor has, touched by the hand: its belts run the other way for a while, the next gust comes, the star's squares
// change places and back, the blocks change their colour. A cog turns over it before anything happens.
internal sealed partial class Hand
{
    private enum Machinery { None, Belts, Wind, Star, Blocks }

    private const int TurnedFor = 360, SwappedFor = 380;

    private int _machine;       // frames since it was touched; 0: it was not
    private int _after = -1;    // the star: the state the hand has brought; -1: none, or somebody has stepped on a star since
    private bool _turned;       // the belts run the wrong way

    private static Machinery MachineOf(Floor floor)
    {
        var s = floor.Storey;
        return s.Bands.Count > 0 ? Machinery.Belts
            : s.Winds.Count > 0 && !s.IsRiddle && floor.Kind != FloorKind.Captain ? Machinery.Wind
            : s.Stars.Count > 0 && !s.Restless ? Machinery.Star
            : s.Orbs.Count > 0 ? Machinery.Blocks : Machinery.None;
    }

    private void StartMachine(Floor floor)
    {
        _machine = 1;
        _after = -1;
        Game.Sound.PlayEffect(SoundEffect.Switch);
    }

    private void RunMachine(Floor floor)
    {
        if (_machine == 0)
        {
            return;
        }
        int warn = Warn(floor, 60), now = _machine++ - warn;
        switch (MachineOf(floor))
        {
            case Machinery.Belts:
                if (now == 0)
                {
                    Turn(floor);
                }
                else if (now == TurnedFor)
                {
                    Turn(floor);
                    _machine = 0;
                }
                break;
            case Machinery.Wind:
                // (the wind has a warning of its own)
                if (_machine == 2)
                {
                    Tower.Part<Wind>().Call(floor);
                }
                if (now > 200)
                {
                    _machine = 0;
                }
                break;
            case Machinery.Star:
                var star = Tower.Part<Star>();
                if (now >= 0 && _after < 0)
                {
                    if (star.Touch(floor, Warn(floor, 50)))
                    {
                        _after = star.State;
                        _machine = warn + 2;
                    }
                }
                else if (_after >= 0 && star.State != _after)
                {
                    _machine = 0;   // (somebody has stepped on a star: now it is as he wants it)
                }
                else if (_after >= 0 && now >= SwappedFor && star.Touch(floor, Warn(floor, 50)))
                {
                    _machine = 0;
                }
                break;
            case Machinery.Blocks:
                if (now == 0)
                {
                    Tower.Part<Blocks>().Swap(floor, 0);
                    _machine = 0;
                }
                break;
            default:
                _machine = 0;
                break;
        }
        if (_machine == 0)
        {
            _after = -1;
        }
    }

    // every belt the other way
    private void Turn(Floor floor)
    {
        _turned = !_turned;
        var s = floor.Storey;
        for (int k = 0; k < s.Bands.Count; k++)
        {
            s.Bands[k] = s.Bands[k] with { Way = s.Bands[k].Way ^ 1 };
        }
        foreach (int tile in s.Runs.Keys.ToArray())
        {
            s.Runs[tile] ^= 1;
            floor.Tile(tile, null);
        }
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    private void StopMachine(Floor floor)
    {
        if (_turned)
        {
            Turn(floor);
        }
        (_machine, _after, _turned) = (0, -1, false);
    }

    private void DrawMachine(Floor floor)
    {
        int warn = Warn(floor, 60);
        if (_machine == 0)
        {
            return;
        }
        var s = floor.Storey;
        var what = MachineOf(floor);
        bool before = _machine < warn, backSoon = what == Machinery.Belts && _machine > warn + TurnedFor - 50 || what == Machinery.Star && _machine > warn + SwappedFor - 40;
        if (!before && !backSoon)
        {
            return;
        }
        IEnumerable<(int X, int Y)> places = what switch
        {
            Machinery.Belts => s.Bands.Select(b => (b.X * 8 + b.W * 4, b.Y * 8 + b.H * 4)),
            Machinery.Star => s.Stars.Select(p => (p.X * 8 + 8, p.Y * 8 + 2)),
            Machinery.Blocks => s.Orbs.Select(p => (p.X * 8 + 8, p.Y * 8 - 6)),
            _ => [],
        };
        var cog = HandArt.Cogs[Tower.Frame / 6 % 2];
        int shakes = Tower.Frame % 6 < 3 ? 0 : 1;
        foreach (var (x, y) in places)
        {
            Game.Graphics.DrawWorldInFront(cog, 0, floor.ToWorldX(x - 8) + shakes, floor.ToWorldY(y - 8), 2);
        }
    }
}
