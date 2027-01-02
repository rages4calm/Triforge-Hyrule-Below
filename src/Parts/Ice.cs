using Triforge.Api;

namespace HyruleBelow;

/// Block 8: sheets of ice. How he slides is the game's own (its tile 0e, Floor.KindFor), but there he stops
/// dead where the ice begins and takes a second and a half to get going: here he keeps his run and is off at once. Stopping
/// takes him six tiles. And a glint now and then.
internal sealed class Ice : Part
{
    private const int Lasts = 26;
    private const ushort Full = 0x180, Start = 0x90;     // the game's speeds on ice, 256 for a pixel in a frame

    private readonly Dice _dice = new();     // (only for what is seen)
    private readonly List<(int X, int Y, int Age)> _glints = new();
    private readonly List<int> _tiles = new();
    private Floor _of;
    private readonly bool[] _on = new bool[Crew.Most];
    private readonly (int X, int Y)[] _was = new (int, int)[Crew.Most];      // where each of them was a frame ago
    private readonly (int X, int Y)[] _free = new (int, int)[Crew.Most];     // where he last stood clear of every wall

    public override void Begin(bool resumed) => Forget();

    public override void End() => Forget();

    private void Forget()
    {
        _of = null;
        Array.Clear(_on);
        _glints.Clear();
        _tiles.Clear();
    }

    public override void Arrive(Floor floor, Way way)
    {
        Forget();
        for (int t = 0; t < Storey.N * Storey.N; t++)
        {
            if (floor.Storey.Kind[t] == Storey.Frozen)
            {
                _tiles.Add(t);
            }
        }
        if (_tiles.Count == 0)
        {
            return;
        }
        _of = floor;
        Crew.Each(_ => _was[Crew.Now] = _free[Crew.Now] = floor.LinkAt);
        if (!floor.Record.Open && Tower.Climb.Notes.TryAdd("ice.told", 1))
        {
            Tower.Announce("Somebody mopped up here. In winter. Brake early.");
        }
    }

    public override void Leave(Floor floor, Way way) => Forget();

    public override void Frame(Floor floor)
    {
        if (_of != floor)
        {
            return;
        }
        Crew.Each(Slide, floor);
        if (_glints.Count < 5 && _dice.Next(14) == 0)
        {
            int t = _tiles[_dice.Next(_tiles.Count)];
            _glints.Add((t % Storey.N * 8 + _dice.Next(8), t / Storey.N * 8 + _dice.Next(8), 0));
        }
        for (int k = _glints.Count - 1; k >= 0; k--)
        {
            var (x, y, age) = _glints[k];
            if (age >= Lasts)
            {
                _glints.RemoveAt(k);
                continue;
            }
            _glints[k] = (x, y, age + 1);
            var look = TrickArt.Glint[age is < 7 or >= 19 ? 0 : 1];
            Tower.View.Things.Add(new(look, 7, 7, x - 3, y - 3, .6f, 1, Tower.View.Gloom.Much, Tower.View.Gloom.Color));
        }
    }

    /// His feet, so many pixels smaller on every side, are in a wall.
    internal static bool Walled(Floor floor, int x, int y, int less)
    {
        for (int k = 0; k < 4; k++)
        {
            if (floor.Storey.At(x + (k % 2 == 0 ? less : 15 - less) >> 3, y + 8 + (k / 2 == 0 ? less : 15 - less) >> 3) == Storey.Wall)
            {
                return true;
            }
        }
        return false;
    }

    private void Slide(Floor floor)
    {
        int me = Crew.Now;
        var m = Game.Memory;
        var (x, y) = floor.LinkAt;
        // the game lets a slide at an angle go through the corner of a wall, and there he would be stuck: back to where he was free
        if (Walled(floor, x, y, 4) && m.link_flag_moving != 0)
        {
            (x, y) = _free[me];
            Game.Link.X = floor.ToWorldX(x);
            Game.Link.Y = floor.ToWorldY(y);
            m.swimcoll_var7[0] = m.swimcoll_var7[1] = 0;
        }
        else if (!Walled(floor, x, y, 1))
        {
            _free[me] = (x, y);
        }
        int dx = x - _was[me].X, dy = y - _was[me].Y;
        _was[me] = (x, y);
        bool on = m.link_flag_moving != 0 && Game.Link.State == LinkState.Ground && m.link_is_running == 0;
        bool comes = on && !_on[me];
        _on[me] = on;
        if (!on)
        {
            return;
        }
        Go(0, dy, (Tower.Held & Buttons.Down) != 0, (Tower.Held & Buttons.Up) != 0);
        Go(1, dx, (Tower.Held & Buttons.Right) != 0, (Tower.Held & Buttons.Left) != 0);

        // axis 0: up and down, 1: left and right; what the game calls swimcoll: 7 the speed, 9 the highest, 11 the way (1: down, right)
        void Go(int axis, int moved, bool ahead, bool back)
        {
            if (comes && Math.Abs(moved) is >= 1 and <= 3)
            {
                m.swimcoll_var7[axis] = m.swimcoll_var9[axis] = Full;
                m.swimcoll_var11[axis] = (ushort)(moved > 0 ? 1 : 0);
            }
            else if (ahead != back && m.swimcoll_var7[axis] is > 0 and < Start && m.swimcoll_var11[axis] == (ahead ? 1 : 0))
            {
                m.swimcoll_var7[axis] = Start;
            }
        }
    }
}
