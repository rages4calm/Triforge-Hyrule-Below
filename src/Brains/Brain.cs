using Triforge.Api;

namespace HyruleBelow;

/// Plays one Link by his buttons, like a person of a certain temper: it looks at the floor, decides, walks, fights, stops now and
/// then, and has enough one day. It gets nothing for free: no hearts, no walls it could pass, no secrets but the riddles' answers.
///
/// This file: what it wants to do now. Brain.Walk.cs: how it gets there. Brain.Fight.cs: foes and shots. Brain.Tasks.cs: what opens
/// the stairs, chests and pots. Brain.Tricks.cs: the floors' tricks. What is known about ways is shared (Ways), what hurts too (Sight).
internal sealed partial class Brain
{
    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B, Act = (int)Buttons.A;

    /// What it is at. For the balloons, the landlord's list and the lab.
    public enum Doing { Arrives, Looks, Fights, Dodges, Goal, Chest, Pot, Heart, Reads, Stairs, Waits, Lost, Rides, Leaves, House }

    private readonly Dice _dice = new();
    private int _number = -1;      // the floor it thinks about
    private int _age;              // frames since it came here
    private int _x, _y;            // his body's left upper corner, room pixels (his feet's box is 8 lower)
    private int _tx, _ty;          // the tile his feet's box is nearest to
    private int _hearts;           // eighths
    private Facing _facing;
    private int _pause, _nextStop; // he stands for so long; so long until he wants to look about again
    private int _gaze;             // the way he turns while he stands
    private int _still, _lastX, _lastY;
    private int _hereX, _hereY, _hereFor;   // he presses on and gets no further than this
    private int _pressed;          // the buttons of the frame before
    private int _progress;         // frames since he got any further with what he wants
    private int _wonder;           // he tries something in character for so long
    private int _wonderKeys;
    private int _wonders;
    private uint _skip;            // chests and pots he does not care for (bits: chests 0-7, pots 8-31)
    private readonly List<int> _goals = new();

    public Brain(TemperKind kind) => Kind = kind;

    public TemperKind Kind { get; }
    public Temper Temper => Temper.Of(Kind);

    /// What he is at now.
    public Doing Now { get; private set; }

    /// He has had enough: whoever has invited him takes him out.
    public bool GivesUp { get; private set; }

    /// One of his party is still at a machine, a bed, a chest: who takes the stairs takes all along, so he waits for him.
    public bool IsHeld { get; set; }

    /// Wishes to be gone, whatever the reason (the house closes): he walks to the stairs down and out.
    public bool IsLeaving { get; set; }

    /// His place among those who play here: they do not all go for the same foe, nor onto the same spot.
    public int Seat { get; set; }

    /// A thing of the house he would like to use (its place in BlueFloor.Things): he goes there, stands before it and waits. -1: nothing.
    public int Wish { get; set; } = -1;

    /// He stands before it.
    public bool IsAtWish { get; private set; }

    /// Frames since he came to this floor.
    public int Age => _age;

    private static Tower Tower => Tower.Now;

    /// How far it is from there to what he wants (for the lab); -1: no way.
    public int FarAt(Floor floor, int x, int y) => Ways.To(floor, _goals, _blocks, Sight.Zones).At(Ways.State(floor), x, y) is < Trail.Never and var far ? far : -1;

    /// A line for the lab.
    public string Tell => $"want {(Buttons)_want} stand {Tower.Here?.Stand(_x, _y + 8)}, far {(_far == int.MaxValue ? -1 : _far)}, foe {_target}, still {_still}, no progress for {_progress}, state {(Tower.Here == null ? 0 : Ways.State(Tower.Here))}{(Tower.Part<Star>().IsOn ? "*" : "")}, bump {_bump}, pause {_pause}, wonders {_wonders}";

    /// The buttons for the coming frame.
    public Buttons Think(LinkPlayer me, Floor floor)
    {
        if (me == null || floor == null || me.IsDown)
        {
            return Buttons.None;
        }
        if (_number != floor.Number)
        {
            Arrive(floor);
        }
        _me = me;
        _age++;
        _x = me.X - floor.ToWorldX(0);
        _y = me.Y - floor.ToWorldY(0);
        (_tx, _ty) = (_x + 4 >> 3, _y + 12 >> 3);
        _hearts = me.Health;
        _facing = me.Facing;
        _still = _x == _lastX && _y == _lastY ? _still + 1 : 0;
        (_lastX, _lastY) = (_x, _y);
        if (Math.Abs(_x - _hereX) > 4 || Math.Abs(_y - _hereY) > 4 || (_pressed & (Up | Down | Left | Right)) == 0)
        {
            (_hereX, _hereY, _hereFor) = (_x, _y, 0);
        }
        _hereFor++;
        Sight.Look(floor);
        Count(floor);
        _pressed = Decide(floor);
        return (Buttons)_pressed;
    }

    private void Arrive(Floor floor)
    {
        _number = floor.Number;
        _age = _still = _progress = _wonder = _wonders = 0;
        _rest = _swing = _back = 0;
        _target = -1;
        _plate = _plateFor = 0;
        (_understands, _wish, _aim, _asked) = (false, null, null, 0);
        _left = 0;
        _leastFar = int.MaxValue;
        _pause = 14 + _dice.Next(Temper.Looks);
        _gaze = 0;
        _nextStop = Temper.Stops / 2 + _dice.Next(Temper.Stops);
        _skip = 0;
        for (int i = 0; i < 32; i++)
        {
            if (_dice.Next(100) >= (i < 8 ? Temper.Chests : Temper.Pots))
            {
                _skip |= 1u << i;
            }
        }
        _view = -1;
        (Wish, IsAtWish) = (-1, false);
        _waited = 0;
        BeginTricks();
    }

    // does he get any further?
    private void Count(Floor floor)
    {
        int left = Left_(floor);
        if (left != _left)
        {
            _left = left;
            _progress = 0;
            _leastFar = int.MaxValue;
        }
        else if (!Tower.Now.Part<Goals>().IsShut(floor) && _far < _leastFar - 4)
        {
            _leastFar = _far;
            _progress = 0;
        }
        else
        {
            _progress++;
        }
        if (_progress > Temper.Patience)
        {
            GivesUp = true;
        }
    }

    private int _left, _far = int.MaxValue, _leastFar;

    // a number that changes whenever something on this floor has been done
    private int Left_(Floor floor)
    {
        int n = floor.Record.Open ? 1 : 0;
        for (int i = 0; i < Sight.Count; i++)
        {
            n += Sight.All[i].Foe ? 64 : 0;
        }
        return n + 4096 * floor.Plan.Done + floor.Record.Wounds * 4 + Done(floor) * 65536;
    }

    private int Decide(Floor floor)
    {
        if (Paper() is { } reads)
        {
            Now = Doing.Reads;
            return reads;
        }
        // on a cloud, in a gust: nothing else counts
        if (Ride(floor) is { } rides)
        {
            Now = Doing.Rides;
            return rides;
        }
        bool near = Nearest(floor, 72, out _);
        if (_swing > 0)
        {
            _swing--;
            return 0;
        }
        if (Gust(floor) is { } careful)
        {
            Now = Doing.Waits;
            return careful;
        }
        // he stands and looks; only what comes near wakes him
        if (_pause > 0 && !IsBrittle(floor, _tx, _ty))
        {
            if (near)
            {
                _pause = Math.Min(_pause, Temper.React);
            }
            _pause--;
            Now = _age < 60 ? Doing.Arrives : Doing.Looks;
            return Step(floor, Gaze(), near);
        }
        if (!near && --_nextStop <= 0)
        {
            _nextStop = Temper.Stops / 2 + _dice.Next(Temper.Stops);
            _pause = Temper.Looks / 2 + _dice.Next(Temper.Looks);
            _gaze = 1 + _dice.Next(4);
        }
        if (_bell >= 0 && !floor.Storey.Skyways[floor.Storey.Bells[_bell].Way].Stands && Board(floor) is { } boards)
        {
            Now = Doing.Rides;
            return boards;
        }
        if (_wonder > 0 && !IsBrittle(floor, _tx, _ty))
        {
            _wonder--;
            Now = Doing.Lost;
            return Step(floor, _wonderKeys, near);
        }
        if (Fight(floor) is { } fights)
        {
            return fights;
        }
        if (floor.IsCalmRoof)
        {
            Now = Doing.Looks;
            return Roof(floor);
        }
        if (Errand(floor) is { } errand)
        {
            return errand;
        }
        if (Goal_(floor) is { } task)
        {
            Now = Doing.Goal;
            return Lost(floor, task);
        }
        if (View(floor) is { } view)
        {
            Now = Doing.Looks;
            return view;
        }
        Now = Doing.Stairs;
        int up = Stairs(floor);
        if (IsHeld && _far < 9 && _waited < (Kind == TemperKind.Hurried ? 240 : 600))
        {
            _waited++;
            _still = 0;
            Now = Doing.Waits;
            return Step(floor, 0, near);
        }
        return Lost(floor, up);
    }

    private int _waited;   // so long he has waited for them on this floor

    private int _paper;   // for how long he has had it open

    // a letter, a tip, the cards: everything waits until he has read it, and who loves to read takes his time
    private int? Paper()
    {
        if (!Tower.Part<Complaints>().IsOpen && !Tower.Part<BossTips>().IsOpen && !Tower.Part<Knock>().IsOpen && !Tower.Part<Gifts>().IsOffering)
        {
            _paper = 0;
            return null;
        }
        _hereFor = 0;
        return ++_paper > 50 + Temper.Looks * 2 && _paper % 30 < 3 ? Act : 0;
    }

    // nothing moves: after a while he tries something else, and stands somewhere else
    private int Lost(Floor floor, int keys)
    {
        if (_noWay || _hereFor > 90 && keys != 0 || _progress > 900 && _progress % 600 == 0)
        {
            _lost++;
        }
        else
        {
            _lost = Math.Max(0, _lost - 1);
        }
        _noWay = false;
        if (_lost < 60)
        {
            return keys;
        }
        _lost = 0;
        _wonders++;
        _wonder = 30 + _dice.Next(50);
        _wonderKeys = Firm(floor, _dice.Next(8));
        return 0;
    }

    private int _lost;
    private bool _noWay;

    // one of the eight ways, or the next one that leads over firm ground
    private int Firm(Floor floor, int k)
    {
        for (int i = 0; i < 8; i++, k++)
        {
            var (dx, dy) = s_eight[k & 7];
            if (floor.Stand(_x + dx * 24, _y + 8 + dy * 24) && !Ways.IsEdge(floor, _tx + dx * 3, _ty + dy * 3))
            {
                return KeysOf(dx, dy);
            }
        }
        return 0;
    }

    // while he stands he turns his head: a short press turns him round and moves him by a pixel
    private int Gaze()
    {
        if (_gaze == 0 || _pause % 26 != 13)
        {
            return 0;
        }
        int way = _gaze;
        _gaze = 1 + _dice.Next(4);
        return way switch { 1 => Up, 2 => Left, 3 => Right, _ => Down };
    }

    private static readonly (int X, int Y)[] s_eight = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    private static int KeysOf(int dx, int dy) => (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0);

    private static int WayX(int keys) => (keys & Right) != 0 ? 1 : (keys & Left) != 0 ? -1 : 0;
    private static int WayY(int keys) => (keys & Down) != 0 ? 1 : (keys & Up) != 0 ? -1 : 0;
}
