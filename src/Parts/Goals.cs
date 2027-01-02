using System.Numerics;
using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// What opens the stairs up (Floor.Plan.Goal), the grille before them, the sign, the stairs down that close behind him.
/// GoalsPlan.cs works out what stands where, GoalsArt.cs holds the pictures.
internal sealed class Goals : Part
{
    private const int Burns = 20 * 60, Late = 5 * 60;

    /// For the tests: 1 the order below, 2 the block through the hole, 3 the echo, on every floor. All: this goal everywhere.
    public int Riddle;
    public Goal? All;

    /// For the tests: after so many frames of a visit the stairs open. (For a player they never do: Knock.)
    public int Patience = int.MaxValue;

    private readonly ConditionalWeakTable<Floor, GoalSetup> _setups = new();
    private readonly List<(int X, int Y, ActorPicture Look)> _trail = new();
    private readonly Dictionary<ModImage, Pic> _echoes = new();
    private int[] _lit = [];          // frames each lamp still burns
    private bool[] _pressed = [];
    private int _next, _quiet, _here, _gateUp, _gateDown, _count, _done;
    private bool _open;
    private Pic _sign;
    private (int, int, int) _signOf;
    private ActorPicture _look;
    // the block
    private float _bx, _by, _deep, _speed;
    private int _slide, _push, _idle;
    private (int X, int Y) _way;
    private bool _falls, _gone;
    // the key
    private (int X, int Y)? _key;
    private int _carrier = -1;

    /// What stands there for the goal; null: nothing.
    /// What a robot (and a sign) may ask: does lamp i burn, where does the key lie, where is the block.
    public bool IsLit(int i) => i < _lit.Length && _lit[i] > 0;
    public (int X, int Y)? KeyPlace => _key;
    public (float X, float Y)? BlockPlace => _gone ? null : (_bx, _by);

    public GoalSetup SetupOf(Floor floor) => _setups.TryGetValue(floor, out var setup) ? setup : null;

    public override void Begin(bool resumed) => Clear();
    public override void End() => Clear();

    private void Clear()
    {
        _trail.Clear();
        _echoes.Clear();
        _sign = null;
        _look = null;
        _key = null;
        _carrier = -1;
        _lit = [];
        _pressed = [];
    }

    public override void Plan(Floor floor)
    {
        if (floor.Kind is not (FloorKind.Rooms or FloorKind.Captain or FloorKind.Boss))
        {
            floor.Plan.Goal = Goal.Open;
            return;
        }
        if (floor.Blue is { } built)
        {
            floor.Plan.Goal = built.Goal;   // (Captain and Boss set their own)
            if (Tower.Blue.SetupOf(floor.Number, floor.Storey) is { } his)
            {
                _setups.Add(floor, his);
            }
            return;
        }
        var goal = GoalSetup.For(Tower.Climb.Seed, floor.Number);
        if (floor.Storey.Puzzle != Puzzle.None)
        {
            goal = Goal.Trick;
        }
        else if (All is { } all && floor.Kind == FloorKind.Rooms)
        {
            goal = all;
        }
        if (floor.Kind == FloorKind.Rooms && goal != Goal.Open)
        {
            var setup = GoalSetup.Make(floor, Tower.StoreyOf(floor.Number - 1), ref goal, Riddle);
            _setups.Add(floor, setup);
            var taken = setup.Lamps.Concat(setup.Plates).ToList();
            if (setup.Block is { } block)
            {
                taken.Add(block);
            }
            floor.Plan.Places.RemoveAll(p => taken.Any(t => Math.Abs(t.X * 8 - p.X) < 24 && Math.Abs(t.Y * 8 - p.Y) < 24));
        }
        floor.Plan.Goal = goal;
    }

    // ---- a visit

    public override void Drawn(Floor floor)
    {
        var record = floor.Record;
        _open = record.Open || floor.Plan.Goal == Goal.Open;
        _gateUp = _open ? GoalsArt.GateSteps * 3 : 0;
        _gateDown = Tower.Trip is { Way: Way.Stairs } ? 0 : 24;   // (it shuts once he has come out)
        floor.OpenStairs(true, true);   // (Arrive shuts them: first the game says what its stairs do)
        floor.OpenStairs(false, false);
        var setup = SetupOf(floor);
        _lit = new int[setup?.Lamps.Count ?? 0];
        _pressed = new bool[setup?.Plates.Count ?? 0];
        Flame = 0;
        _next = _quiet = _here = _push = _slide = _idle = 0;
        _trail.Clear();
        _key = null;
        _carrier = -1;
        _falls = false;
        _gone = setup?.Below == true && _open;
        if (_open)
        {
            Array.Fill(_lit, int.MaxValue);
        }
        if (setup == null)
        {
            return;
        }
        foreach (var (x, y) in setup.Lamps)
        {
            Solid(floor, x, y, true);
        }
        if (setup.Block is { } block)
        {
            var at = _open && !setup.Below ? setup.Target : block;
            Solid(floor, block.X, block.Y, false);
            (_bx, _by) = (at.X * 8, at.Y * 8);
            if (!_gone)
            {
                Solid(floor, at.X, at.Y, true);
            }
        }
    }

    private static void Solid(Floor floor, int x, int y, bool on)
    {
        for (int k = 0; k < 4; k++)
        {
            floor.Tile((y + k / 2) * 64 + x + k % 2, on ? TileBehavior.Solid : null);
        }
    }

    // what the game itself makes of the stairs' tiles in the room he is in (it numbers them as it loads the room)
    private readonly List<(int Tile, byte Kind)> _stairs = new();

    private void Shut(Floor floor)
    {
        if (_open || !floor.Storey.HasUp)
        {
            return;
        }
        var (x, y) = floor.Storey.Up;
        if (_stairs.Count > 0 && _stairs[0].Tile == (y - 1) * 64 + x && Game.Memory.Get_dung_bg2_attr_table((y + 2) * 64 + x + 1) == (byte)TileBehavior.Solid)
        {
            return;   // (shut already: a state of this same floor was loaded)
        }
        _stairs.Clear();
        for (int k = 0; k < 20; k++)
        {
            int tile = (y - 1 + k / 4) * 64 + x + k % 4;
            _stairs.Add((tile, Game.Memory.Get_dung_bg2_attr_table(tile)));
        }
        floor.OpenStairs(true, false);
    }

    internal void Unshut(Floor floor)
    {
        floor.OpenStairs(true, true);
        foreach (var (tile, kind) in _stairs)
        {
            Machine.SetTileKind(tile, kind);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        Shut(floor);
        if (floor.Number > 1 && way == Way.Stairs)
        {
            _gateDown = 0;
            Game.Sound.PlayEffect(SoundEffect.DoorShut);
        }
        else
        {
            _gateDown = 24;
        }
        if (SetupOf(floor) is { Riddle: true } setup && !_open)
        {
            Once("goals.told" + (setup.Fire ? "f" : setup.Echo ? "e" : setup.Below ? "b" : setup.Order != null ? "o" : "p"), setup.Fire ? "These lamps are picky. They only take fire from the one that burns."
                : setup.Echo ? Crew.IsMany ? "Two plates. For once there are enough of you." : "Two plates, one of you. Luckily you echo in here."
                : setup.Below ? "One block, one hole. The plate is a floor further down."
                : setup.Order != null ? "The lights below know the order. Look before you strike."
                : "Two plates. The block doesn't mind standing on one.");
        }
    }

    private void Once(string note, string line)
    {
        if (Tower.Climb.Notes.TryAdd(note, 1))
        {
            Tower.Announce(line);
        }
    }

    public override void Frame(Floor floor)
    {
        _here++;
        _gateDown = Math.Min(24, _gateDown + 1);
        if (_open)
        {
            _gateUp++;
        }
        else if (floor.Record.Open)
        {
            Open(floor);
        }
        var setup = SetupOf(floor);
        if (setup != null)
        {
            Echo(setup);
            Push(floor, setup);
            if (!_open)
            {
                Work(floor, setup);
            }
        }
        if (_here >= Patience && IsShut(floor))
        {
            Open(floor);   // (a robot has had enough)
        }
    }

    // ---- for Knock: he is stuck, or something is broken

    /// For the tower's hand: the gate shakes (pixels), and how long it is shut again although it was open.
    internal int Shakes { get; set; }
    private bool _slammed;

    /// The stairs up are open, and may be shut for a while.
    internal bool MaySlam(Floor floor) => Tower.Shown == floor && floor.Storey.HasUp && floor.Storey.Up != floor.Storey.Down && !_slammed && (_open && _gateUp > 60 || floor.Plan.Goal == Goal.Open);

    /// The gate falls. False: somebody is in the doorway.
    internal bool Slam(Floor floor)
    {
        var (x, y) = (floor.ToWorldX(floor.Storey.Up.X * 8), floor.ToWorldY(floor.Storey.Up.Y * 8));
        if (!MaySlam(floor) || Crew.Standing.Any(p => p.X > x - 14 && p.X < x + 30 && p.Y < y + 30))
        {
            return false;
        }
        _slammed = true;
        _stairs.Clear();
        for (int k = 0; k < 20; k++)
        {
            int tile = (floor.Storey.Up.Y - 1 + k / 4) * 64 + floor.Storey.Up.X + k % 4;
            _stairs.Add((tile, Game.Memory.Get_dung_bg2_attr_table(tile)));
        }
        floor.OpenStairs(true, false);
        Game.Sound.PlayEffect(SoundEffect.DoorShut);
        return true;
    }

    /// It goes up again.
    internal void Unslam(Floor floor)
    {
        if (!_slammed)
        {
            return;
        }
        _slammed = false;
        _gateUp = 0;
        Unshut(floor);
        Game.Sound.PlayEffect(SoundEffect.DoorOpen);
    }

    public bool IsShut(Floor floor) => !_open && floor.Plan.Goal != Goal.Open && floor.Storey.HasUp;

    public void OpenFor(Floor floor)
    {
        if (!_open)
        {
            _given = true;
            Open(floor);
        }
    }

    /// The foes he still has to beat here.
    public IEnumerable<Sprite> Wanted() => Alive();

    /// A hint for a floor without a riddle of the new kind, and a better one.
    public string Help(Floor floor) => floor.Plan.Goal switch
    {
        Goal.Foes => "Somebody is still here. They don't leave by themselves.",
        Goal.Key => "There is a key on this floor. Keys like company.",
        Goal.Trick when floor.Storey.Again != null => "All plates at once. Ring the bell: whatever you do then, you will do again. Beside yourself.",
        Goal.Trick => "The sign beside the stairs counts what is still missing.",
        _ => "Look at the sign beside the stairs. It knows what they want.",
    };

    public string More(Floor floor)
    {
        var setup = SetupOf(floor);
        return floor.Plan.Goal switch
        {
            Goal.Foes => "Walk along all the walls once. The last one always stands in the corner you skipped.",
            Goal.Key when floor.Record.Notes.ContainsKey("goals.key") => "You have the key already. Take it to the stairs.",
            Goal.Key => setup?.Carried == true ? "Somebody walks around with the key over his head. Take it from him." : "The key lies on the floor. Walk through every room once.",
            Goal.Lamps when setup?.Fire == true => "Touch the burning lamp: now you carry fire. Take it straight to the next one. No detours.",
            Goal.Lamps when setup?.Order != null => "Look down through a hole. The lights blink one by one, then they pause. Strike the lamps in that order.",
            Goal.Lamps => "A lamp burns for twenty seconds. Begin with the one that is farthest from the others.",
            Goal.Switch when setup?.Echo == true => "Stand on one plate for a moment, then walk to the other. Five seconds later your echo stands on the first.",
            Goal.Switch when setup?.Below == true => "Push the block into the hole right above the plate.",
            Goal.Switch => "Push the block onto one plate. Then stand on the other one yourself.",
            _ when floor.Storey.Again is { Grilles.Count: > 0 } => "First walk: stand on the green plate and stay. Second walk: another plate. Last walk: the one behind the bars.",
            _ when floor.Storey.Again != null => "One plate for each walk. Stand still on it and the clock hurries. Then take another one.",
            _ => "Do what the floor does best, and watch the sign beside the stairs. Every step counts there.",
        };
    }

    /// The stairs up open, with the game's own door sound.
    private bool _given;   // (Knock opens, not he)

    private void Open(Floor floor)
    {
        if (!_given && floor.Plan.Goal is Goal.Lamps or Goal.Switch or Goal.Trick)
        {
            Tower.Part<PerkCards>().Solved();
        }
        _given = false;
        _open = true;
        _gateUp = 0;
        floor.Record.Open = true;
        Unshut(floor);
        Game.Sound.PlayEffect(SoundEffect.DoorOpen);
        Tower.SaveSoon();
    }

    private void Work(Floor floor, GoalSetup setup)
    {
        bool done = false;
        switch (floor.Plan.Goal)
        {
            case Goal.Foes:
                {
                    var foes = floor.Plan.Foes;
                    int alive = Alive().Count(), all = 0;
                    ulong every = 0;
                    for (int i = 0; i < foes.Count && i < 64; i++)
                    {
                        if (!IsTrap(foes[i].Kind))
                        {
                            all++;
                            every |= 1ul << i;
                        }
                    }
                    _count = Math.Max(1, Math.Min(6, Math.Max(all, alive)));
                    _quiet = alive == 0 ? _quiet + 1 : 0;
                    _done = Math.Clamp(_count - alive, 0, _count);
                    done = _quiet >= 60 && _here > 90 || every != 0 && (floor.Record.Beaten & every) == every;
                    break;
                }
            case Goal.Lamps:
                Lamps(floor, setup);
                _count = setup.Lamps.Count;
                _done = setup.Order != null ? _next : _lit.Count(l => l > 0);
                done = _done == _count;
                if (done)
                {
                    Array.Fill(_lit, int.MaxValue);
                }
                break;
            case Goal.Switch:
                if (setup.Below)
                {
                    _count = 1;
                    _done = _gone ? 1 : 0;
                }
                else
                {
                    Plates(floor, setup);
                    _count = _pressed.Length;
                    _done = _pressed.Count(p => p);
                }
                done = _done == _count;
                break;
            case Goal.Key:
                done = Key(floor, setup);
                break;
            case Goal.Trick:
                (_count, _done) = (Math.Max(1, floor.Plan.Count), floor.Plan.Done);
                done = _done >= _count;
                break;
        }
        if (done)
        {
            _done = _count;
            Game.Sound.PlayEffect(SoundEffect.Secret);
            Open(floor);
        }
    }

    // (the Chain Chomp is an enemy for the game, but nobody can beat him: like every trap he does not count)
    private static IEnumerable<Sprite> Alive() => Game.Actors.Sprites.Where(s => s.Kind == ActorKind.Enemy && s.ModType == null && s.State is SpriteState.Active or SpriteState.Stunned && !IsTrap((int)s.GameType));

    private static bool IsTrap(int kind) => Bestiary.Of(kind) is { Role: FoeRole.Trap };

    // ---- lamps

    private readonly bool[] _swung = new bool[Crew.Most];

    private void Lamps(Floor floor, GoalSetup setup)
    {
        if (setup.Fire)
        {
            Carry(floor, setup);
            return;
        }
        for (int i = 0; i < _lit.Length; i++)
        {
            if (setup.Order == null && _lit[i] > 0 && --_lit[i] == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Error);
            }
        }
        Crew.Each(Strike, floor, setup);
    }

    private void Strike(Floor floor, GoalSetup setup)
    {
        if (setup.Order != null && _next >= setup.Order.Length)
        {
            return;   // (another one has just struck the last)
        }
        bool order = setup.Order != null;
        ref bool swung = ref _swung[Crew.Now];
        bool swing = Game.Link.IsSwingingSword || (Tower.Pressed & Buttons.A) != 0;
        if (!swing)
        {
            swung = false;
            return;
        }
        if (swung && order)
        {
            return;   // (one lamp for each blow)
        }
        var (lx, ly) = floor.LinkAt;
        bool spin = Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;
        bool Reaches(int i)
        {
            int dx = setup.Lamps[i].X * 8 - lx, dy = setup.Lamps[i].Y * 8 - ly - 8;
            return spin ? dx * dx + dy * dy < 34 * 34 : Game.Link.Facing switch
            {
                Facing.Up => dy is < 0 and > -32 && Math.Abs(dx) < 16,
                Facing.Down => dy is > 0 and < 32 && Math.Abs(dx) < 16,
                Facing.Left => dx is < 0 and > -32 && Math.Abs(dy) < 16,
                _ => dx is > 0 and < 32 && Math.Abs(dy) < 16,
            };
        }
        for (int i = 0; i < _lit.Length; i++)
        {
            if (!Reaches(i) || order && _lit[i] > 0)
            {
                continue;
            }
            swung = true;
            if (order && setup.Order[_next] != i && Reaches(setup.Order[_next]))
            {
                continue;   // (one blow over two lamps: the right one takes it)
            }
            if (order && setup.Order[_next] != i)
            {
                Array.Clear(_lit);
                _next = 0;
                Game.Sound.PlayEffect(SoundEffect.Error);
                return;
            }
            if (_lit[i] < Burns - 30)
            {
                Game.Sound.PlayEffect(SoundEffect.Flame);
            }
            _lit[i] = order ? int.MaxValue : Burns;
            if (order)
            {
                _next++;
                return;
            }
        }
    }

    // ---- fire he carries

    /// So long a flame burns on his way: the higher, the shorter.
    public int Flame { get; private set; }

    private int _flameFull, _bearer;   // (and who carries it)

    private void Carry(Floor floor, GoalSetup setup)
    {
        _lit[0] = int.MaxValue;
        if (Flame > 0)
        {
            Flame--;
            if (Crew.IsMany)
            {
                Crew.As(Bearer, BurnDown);
            }
            else
            {
                BurnDown();
            }
        }
        Crew.Each(Light, floor, setup);
    }

    /// This one has the flame over his head.
    public bool Carries(LinkPlayer one) => Flame > 0 && (!Crew.IsMany || Bearer.Number == one.Number);

    private LinkPlayer Bearer => _bearer < Crew.Count ? Crew.All[_bearer] : Crew.First;

    private void BurnDown()
    {
        bool wet = Game.Link.State is not (LinkState.Ground or LinkState.SpinAttacking or LinkState.SpinAttackMotion) && Game.Memory.link_incapacitated_timer > 0;
        wet |= Crew.IsMany && !Crew.Stands(Bearer);
        if (Flame == 0 || wet)
        {
            Flame = 0;
            Game.Sound.PlayEffect(SoundEffect.Error);
            Tower.Part<Numbers>().Show(wet ? "BLOWN OUT" : "BURNT OUT", Numbers.White, Game.Link.X + 8, Game.Link.Y - 14);
        }
    }

    private void Light(Floor floor, GoalSetup setup)
    {
        if (Flame > 0 && Crew.IsMany && _bearer != Crew.Now)
        {
            return;   // (one flame at a time)
        }
        var (lx, ly) = floor.LinkAt;
        for (int i = 0; i < _lit.Length; i++)
        {
            int dx = Math.Abs(setup.Lamps[i].X * 8 - lx), dy = Math.Abs(setup.Lamps[i].Y * 8 - ly - 8);
            if (dx > 21 || dy > 21)
            {
                continue;
            }
            if (i == 0 ? Flame < _flameFull - 40 || Flame == 0 : Flame > 0 && _lit[i] == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Flame);
                if (i == 0)
                {
                    _bearer = Crew.Now;
                    Flame = _flameFull = GoalSetup.Burns(setup.FireWay(floor.Storey), floor.Number);
                }
                else
                {
                    _lit[i] = int.MaxValue;
                }
            }
        }
    }

    // the flame over his head gets smaller
    private void ShowFlame()
    {
        if (Flame <= 0 || Tower.Here == null || Tower.Riding || _open)
        {
            Flame = Tower.Riding || _open ? 0 : Flame;
            return;
        }
        var look = GoalsArt.Flames[Flame < 150 ? Flame / 6 % 2 == 0 ? 2 : 0 : Tower.Frame / 7 % 2].Image;
        var (x, y) = Crew.IsMany ? (Bearer.X, Bearer.Y) : (Game.Link.X, Game.Link.Y);
        Game.Graphics.DrawWorldInFront(look, 0, x + 8 - look.Width / 2, y - look.Height + 1, 2);
        Game.World.Lights.Glow(x + 8, y, 60, LightColor.Lantern, 0, .9f);
    }

    // ---- plates, his echo, the block

    private void Plates(Floor floor, GoalSetup setup)
    {
        for (int i = 0; i < _pressed.Length; i++)
        {
            int x = setup.Plates[i].X * 8, y = setup.Plates[i].Y * 8;
            bool On(float fx, float fy) => Math.Abs(fx - x) < 11 && Math.Abs(fy - y) < 11;
            bool on = Crew.Is(static (f, plate) => Math.Abs(f.LinkAt.X - plate.x) < 11 && Math.Abs(f.LinkAt.Y + 8 - plate.y) < 11, floor, (x, y)) || setup.Block != null && !_falls && On(_bx, _by);
            if (setup.Echo && _trail.Count >= Late)
            {
                on |= On(_trail[0].X, _trail[0].Y + 8);
            }
            if (on != _pressed[i])
            {
                _pressed[i] = on;
                if (on)
                {
                    Game.Sound.PlayEffect(SoundEffect.Switch);
                }
            }
        }
    }

    private void Echo(GoalSetup setup)
    {
        if (!setup.Echo || _open && _gateUp > 60)
        {
            _trail.Clear();
            return;
        }
        if (Tower.Frame % 3 == 0)
        {
            _look = Game.Link.Picture() ?? _look;
        }
        if (_look != null && Tower.Here is { } here)
        {
            var (x, y) = here.LinkAt;
            _trail.Add((x, y, _look));
            if (_trail.Count > Late)
            {
                _trail.RemoveAt(0);
            }
        }
    }

    private void Push(Floor floor, GoalSetup setup)
    {
        if (setup.Block is not { } home || _gone)
        {
            return;
        }
        int tx = (int)_bx / 8, ty = (int)_by / 8;
        if (_falls)
        {
            _deep += _speed;
            _speed += .13f;
            if (_deep >= Tower.View.Step)
            {
                _falls = false;
                if ((tx, ty) == setup.Target)
                {
                    _gone = true;
                    Game.Sound.PlayEffect(SoundEffect.Switch);
                }
                else
                {
                    Home(floor, home);
                }
            }
            return;
        }
        if (_slide > 0)
        {
            _bx += _way.X / 8f;
            _by += _way.Y / 8f;
            if (--_slide == 0)
            {
                (tx, ty) = ((int)MathF.Round(_bx / 8), (int)MathF.Round(_by / 8));
                (_bx, _by) = (tx * 8, ty * 8);
                Solid(floor, tx - _way.X / 8 * 1, ty - _way.Y / 8 * 1, false);
                Solid(floor, tx - _way.X / 4, ty - _way.Y / 4, false);
                if (floor.Storey.At(tx, ty) == Storey.Pit)
                {
                    Solid(floor, tx, ty, false);
                    _falls = true;
                    _deep = 1;
                    _speed = .4f;
                    Game.Sound.PlayEffect(SoundEffect.Fall);
                }
                else
                {
                    Solid(floor, tx, ty, true);
                }
            }
            return;
        }
        if (!setup.Below && (tx, ty) == setup.Target)
        {
            return;   // (it has sunk into its plate: nobody pushes it too far)
        }
        var (lx, ly) = floor.NearestLink((int)_bx, (int)_by);
        float dx = _bx - lx, dy = _by - ly - 8;
        var way = Crew.IsMany ? PushedByOne(floor) : Pushed(floor);
        if (way == (0, 0) || way != _way && _push > 0)
        {
            _push = 0;
            _way = way;
            // forgotten in a corner: it goes home while nobody is near
            _idle = (tx, ty) != home && !_open && Math.Abs(dx) + Math.Abs(dy) > 44 ? _idle + 1 : 0;
            if (_idle > 480)
            {
                Solid(floor, tx, ty, false);
                Home(floor, home);
            }
            return;
        }
        _way = way;
        if (++_push < 14)
        {
            return;
        }
        _push = 0;
        int nx = tx + way.X / 4, ny = ty + way.Y / 4;
        var s = floor.Storey;
        bool free = true, air = true;
        for (int k = 0; k < 4; k++)
        {
            int x = nx + k % 2, y = ny + k / 2, t = y * 64 + x;
            bool isHome = x - home.X is 0 or 1 && y - home.Y is 0 or 1;
            free &= s.At(x, y) == Storey.Floor && !s.Rim.Contains(t) && !s.Solid.Contains(t) && (isHome || !s.Body.Contains(t));
            air &= s.At(x, y) == Storey.Pit;
        }
        if (!free && !air)
        {
            return;
        }
        if (free)
        {
            Solid(floor, nx, ny, true);
        }
        _slide = 16;
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    // the way he pushes the block
    private (int X, int Y) Pushed(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = _bx - lx, dy = _by - ly - 8;
        var held = Tower.Held & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right);
        return held switch
        {
            Buttons.Up when dy is < 0 and >= -20 && Math.Abs(dx) < 9 => (0, -8),
            Buttons.Down when dy is > 0 and <= 20 && Math.Abs(dx) < 9 => (0, 8),
            Buttons.Left when dx is < 0 and >= -20 && Math.Abs(dy) < 10 => (-8, 0),
            Buttons.Right when dx is > 0 and <= 20 && Math.Abs(dy) < 10 => (8, 0),
            _ => (0, 0),
        };
    }

    private (int X, int Y) PushedByOne(Floor floor)
    {
        (int X, int Y) way = (0, 0);
        Crew.Each(_ => way = way == (0, 0) ? Pushed(floor) : way);
        return way;
    }

    private void Home(Floor floor, (int X, int Y) home)
    {
        if (Crew.Is(static (f, at) => Math.Abs(f.LinkAt.X - at.X * 8) < 18 && Math.Abs(f.LinkAt.Y + 8 - at.Y * 8) < 18, floor, home))
        {
            _falls = _deep > 0;   // (he stands there: a moment later)
            return;
        }
        (_bx, _by) = (home.X * 8, home.Y * 8);
        _idle = 0;
        _deep = 0;
        Solid(floor, home.X, home.Y, true);
        Game.Sound.PlayEffect(SoundEffect.KeyClink);
    }

    // ---- the key

    private bool Key(Floor floor, GoalSetup setup)
    {
        var notes = floor.Record.Notes;
        _count = 1;
        _done = notes.ContainsKey("goals.key") ? 1 : 0;
        if (_done == 1)
        {
            var (x, y) = floor.NearestLink(floor.Storey.Up.X * 8 + 8, 88);
            int dx = floor.Storey.Up.X * 8 + 8 - x, dy = 88 - y;
            return dx * dx + dy * dy < 30 * 30;
        }
        if (_key == null && _here >= 20)
        {
            if (setup.Carried && _carrier < 0)
            {
                _carrier = Alive().Where(f => f.Slot < 16).Select(f => f.Slot).DefaultIfEmpty(-1).Max();
            }
            if (_carrier < 0)
            {
                _key = (setup.Key.X * 8 + 4, setup.Key.Y * 8 + 1);
            }
            else if (!Alive().Any(f => f.Slot == _carrier) && ++_quiet > 60)
            {
                _key = (setup.Key.X * 8 + 4, setup.Key.Y * 8 + 1);   // (gone in a way nobody told us)
            }
        }
        Crew.Each(TakeKey, floor);
        return false;
    }

    private int _holder;   // who has the key over his head

    private void TakeKey(Floor floor)
    {
        var notes = floor.Record.Notes;
        var (lx, ly) = floor.LinkAt;
        if (_key is { } key && Math.Abs(key.X - lx - 4) < 13 && Math.Abs(key.Y - ly - 8) < 15)
        {
            _key = null;
            _holder = Crew.Now;
            notes["goals.key"] = 1;
            Game.Sound.PlayEffect(SoundEffect.KeyPickup);
            Tower.SaveSoon();
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (foe.Slot != _carrier || _key != null || floor.Plan.Goal != Goal.Key)
        {
            return;
        }
        // (where he can walk to: not on an island in a hole)
        int fx = foe.X - floor.ToWorldX(0), fy = foe.Y - floor.ToWorldY(0);
        var reach = LootPlaces.Reach(floor.Storey);
        int at = Enumerable.Range(0, 4096).Where(t => reach[t] && floor.StandTile(t & 63, t >> 6)).DefaultIfEmpty(-1)
            .MinBy(t => ((t & 63) * 8 - fx) * ((t & 63) * 8 - fx) + ((t >> 6) * 8 - fy) * ((t >> 6) * 8 - fy));
        var (x, y) = at < 0 ? floor.NearestStand(fx, fy) : ((at & 63) * 8, (at >> 6) * 8);
        _key = (x + 4, y + 2);
        _carrier = 99;
        Game.Sound.PlayEffect(SoundEffect.KeyClink);
    }

    // ---- what is seen of all this

    public override void Always()
    {
        ShowFlame();
        if (Tower.View == null)
        {
            return;
        }
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f >= 1 && f <= Tower.Top && Tower.Known(f) is { } floor)
            {
                Show(floor);
            }
        }
    }

    private void Show(Floor floor)
    {
        bool here = Tower.Here == floor, visit = here || Tower.Here == null && Tower.Shown == floor;
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (!here && deep < 1 && (Tower.Here != null || !visit && Tower.Trip is not { Way: Way.Stairs } || deep < -7))
        {
            return;   // (a floor above him)
        }
        var s = floor.Storey;
        bool open = floor.Record.Open || floor.Plan.Goal == Goal.Open;
        void Put(Pic pic, float x, float y, float z = 0, int foot = int.MinValue)
        {
            if (here && z < .5f)
            {
                int wx = floor.ToWorldX((int)x), wy = floor.ToWorldY((int)y);
                if (foot == int.MinValue)
                {
                    Game.Graphics.DrawWorldStanding(pic.Image, 0, wx, wy, wy - 8);   // (flat: he walks over it)
                }
                else
                {
                    Game.Graphics.DrawWorldStanding(pic.Image, 0, wx, wy, floor.ToWorldY(foot));
                }
            }
            else if (Tower.Here != null || deep + z < 32 || Tower.Known(floor.Number + 1) is not { } over
                || over.Storey.At((int)x + pic.W / 2 >> 3, (int)y + pic.H / 2 >> 3) is Storey.Pit or Storey.Air)   // (on a ride: only what a hole shows)
            {
                Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep + z, 1, 0, 0) { Behind = Tower.Here != null });   // (his own floor hides what is below, in the first ending too)
            }
        }
        if (floor.Number > 1 && s.HasDown)
        {
            int step = here ? Math.Clamp(9 - _gateDown / 2, 0, 9) : Tower.Trip is { Way: Way.Stairs } && deep < 1 ? 9 : 0;
            Put(GoalsArt.Gate[step], s.Down.X * 8 + 4, s.Down.Y * 8 + 7);
        }
        if (s.HasUp && s.Up != s.Down)
        {
            int step = here ? _open && !_slammed ? Math.Clamp(_gateUp / 3, 0, 9 - Shakes) : 0 : open ? 9 : 0;
            if (step < 9)
            {
                Put(GoalsArt.Gate[step], s.Up.X * 8 + 4, s.Up.Y * 8 + 7);
            }
        }
        var goal = floor.Plan.Goal;
        var setup = SetupOf(floor);
        if (here && goal != Goal.Open)
        {
            bool captain = goal is Goal.Captain or Goal.Boss;
            int count = captain ? 1 : Math.Max(1, _count), done = _open ? count : captain ? 0 : Math.Min(count, _done);
            var of = (floor.Number, count, done);
            if (_sign == null || _signOf != of)
            {
                _sign = GoalsArt.Sign(goal, floor.Storey.Trick, setup?.Block != null, setup?.Echo == true || floor.Storey.Again != null, count, done, false);
                _signOf = of;
            }
            Put(_sign, SignX(s), s.Up.Y * 8 + 7);
        }
        if (Tower.Known(floor.Number + 1) is { } upper && SetupOf(upper) is { } above)
        {
            Below(upper, above, Put);
        }
        if (setup == null)
        {
            return;
        }
        for (int i = 0; i < setup.Lamps.Count; i++)
        {
            int x = setup.Lamps[i].X * 8, y = setup.Lamps[i].Y * 8;
            Put(GoalsArt.Lamps[setup.Order != null ? i + 1 : 0], x, y, 0, y + 14);
            int left = visit && i < _lit.Length ? _lit[i] : open ? int.MaxValue : 0;
            if (left > 0)
            {
                int beat = (Tower.Frame + i * 5) / 7 % 2;
                Put(GoalsArt.Flames[left < 300 && (left < 120 || left / 8 % 2 == 0) ? 2 : beat], x + 3, y - 4, 0, y + 15);
            }
        }
        for (int i = 0; i < setup.Plates.Count; i++)
        {
            bool down = visit && i < _pressed.Length ? _pressed[i] || _open : open;
            Put(down ? GoalsArt.PlateDown : GoalsArt.PlateUp, setup.Plates[i].X * 8, setup.Plates[i].Y * 8);
        }
        if (setup.Block is { } home)
        {
            if (visit && !_gone)
            {
                Put(GoalsArt.Block, _bx, _by, _falls ? _deep : 0, (int)_by + 14);
            }
            else if (!visit && !(open && setup.Below))
            {
                var at = open ? setup.Target : home;
                Put(GoalsArt.Block, at.X * 8, at.Y * 8, 0, at.Y * 8 + 14);
            }
        }
        if (!here)
        {
            return;
        }
        if (setup.Echo && _trail.Count >= Late)
        {
            var step = _trail[0];
            if (!_echoes.TryGetValue(step.Look.Image, out var pic))
            {
                if (_echoes.Count > 300)
                {
                    _echoes.Clear();
                }
                _echoes[step.Look.Image] = pic = GoalsArt.Echo(step.Look.Image);
            }
            Put(pic, step.X + step.Look.OffsetX, step.Y + step.Look.OffsetY, 0, step.Y + 22);
        }
        if (_key is { } key)
        {
            Put(GoalsArt.Key, key.X, key.Y + (Tower.Frame / 24 % 2));
        }
        else if (goal == Goal.Key && _carrier is >= 0 and < 16 && Alive().FirstOrDefault(f => f.Slot == _carrier) is { } foe)
        {
            Game.Graphics.DrawWorld(GoalsArt.Key.Image, 0, foe.X + 4, foe.Y - 20 + (Tower.Frame / 16 % 2), 2);
        }
        if (floor.Record.Notes.ContainsKey("goals.key") && !_open)
        {
            var (lx, ly) = Crew.IsMany && _holder < Crew.Count ? (Crew.All[_holder].X - floor.ToWorldX(0), Crew.All[_holder].Y - floor.ToWorldY(0)) : floor.LinkAt;
            Put(GoalsArt.Key, lx + 4, ly - 16, 0, ly + 40);
        }
    }

    // what the riddle of the floor above has on this floor: the lights of the order, the plate under the hole
    private void Below(Floor over, GoalSetup above, Action<Pic, float, float, float, int> put)
    {
        bool solved = over.Record.Open;
        if (above.Order != null)
        {
            int n = above.Glass.Count, beat = Tower.Frame / 36 % (n + 2);
            for (int i = 0; i < n; i++)
            {
                bool on = solved || beat < n && above.Order[beat] == i;
                var pic = (on ? GoalsArt.Shining : GoalsArt.Glass)[i];
                put(pic, above.Glass[i].X * 8 + 8 - pic.W / 2, above.Glass[i].Y * 8 + 8 - pic.H / 2, 0, int.MinValue);
            }
        }
        if (above.Below)
        {
            bool down = solved || Tower.Shown == over && _gone;
            put(down ? GoalsArt.PlateDown : GoalsArt.PlateUp, above.Target.X * 8, above.Target.Y * 8, 0, int.MinValue);
            if (down)
            {
                put(GoalsArt.Block, above.Target.X * 8, above.Target.Y * 8, 0, int.MinValue);
            }
        }
    }

    // on the wall beside the stairs, on the side where there is wall enough
    private static int SignX(Storey s)
    {
        bool Wall(int from) => from > 0 && Enumerable.Range(from, 4).All(x => s.At(x, s.Up.Y + 1) == Storey.Wall && s.At(x, s.Up.Y) == Storey.Wall) && (from + 4 <= s.Down.X || from >= s.Down.X + 4);
        return Wall(s.Up.X + 4) || !Wall(s.Up.X - 4) ? s.Up.X * 8 + 34 : s.Up.X * 8 - 30;
    }
}
