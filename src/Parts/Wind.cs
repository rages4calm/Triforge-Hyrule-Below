using Triforge.Api;

namespace HyruleBelow;

/// Block 5: the open floors, and a wind. It is seen and heard coming, then it blows for a moment and takes along what has no
/// shelter: Link a little, the small foes over the edge. Behind a wall or a low wall the streaks part and it is calm; the
/// sand that lies there shows it all the time. On the riddle's floor it blows only when he strikes the weathercock, and
/// there it rolls a ball of dry twigs: that has to stop on the plate.
internal sealed class Wind : Part
{
    private const int Quiet = 150, Coming = 90, Blowing = 150;

    private sealed class Streak { public float X, Y, Aside, Speed; public int Age, Lasts, Look; public bool Leaf; }

    private enum Ball { Rests, Rolls, Falls, Comes }

    private readonly List<Streak> _streaks = new();
    private readonly Dictionary<(int, int), bool[]> _calm = new();
    private readonly Dice _dice = new();     // (only for what is seen)
    private Floor _floor;
    private int _at, _turn;                    // frames in this wind, and which one it is
    private float _force;                      // 0 to 1: how hard it blows now
    private readonly float[] _x = new float[Crew.Most], _y = new float[Crew.Most];   // what is left of a pixel: of each Link's
    private float _fx, _fy;                    // and the foes'
    private bool _sounds;
    private SoundBus _bus;
    private volatile float _loud = 1;

    // the riddle
    private (int X, int Y) _way = (1, 0);      // where the weathercock points
    private int _gust, _struck = -99, _tries, _pause;
    private readonly bool[] _swung = new bool[Crew.Most];
    private Ball _ball;
    private float _bx, _by, _speed, _deep, _rolled;
    private (int X, int Y) _cell;
    private readonly List<(int X, int Y)> _solid = new();
    private bool[] _pressed = [];

    /// The wind blows now (1), it is coming (0.5), it is calm (0).
    public float Now => _floor == null ? 0 : _force > 0 ? 1 : IsComing ? .5f : 0;

    /// Frames until the next one blows (0: it does).
    public int Until => _force > 0 ? 0 : Math.Max(0, Start - _at);

    private int Start => _turn == 0 ? Quiet + Coming : Pause + Coming;
    private int Pause => _floor.Step switch { 1 => 280, 8 or 9 => 200, _ => 240 };
    private bool IsComing => _floor.Storey.IsRiddle ? _gust is > 0 and < 30 : _at >= Start - Coming;

    /// Where it blows, one step.
    public (int X, int Y) Direction => _floor == null ? default : _floor.Storey.IsRiddle ? _way : _floor.Storey.Winds[_turn % _floor.Storey.Winds.Count];

    /// Does the wind reach nobody here now? (room pixels)
    public bool IsCalm(int x, int y) => (uint)x > 511 || (uint)y > 511 || Calm()[(y >> 3) * 64 + (x >> 3)];

    /// For the robot: the ball's cell while it lies still, and the plates that are done.
    public (int X, int Y)? BallCell => _floor?.Storey.IsRiddle == true && _ball == Ball.Rests && _gust == 0 && _pause == 0 ? _cell : null;
    /// The riddle: where the weathercock points, and for how many frames the gust it called has blown (0: none).
    public ((int X, int Y) Way, int Age) Called => (_way, _gust);
    public bool IsDone(int plate) => plate < _pressed.Length && _pressed[plate];

    private static bool Is(Floor floor) => floor.Storey.Winds.Count > 0;

    // how far it takes him in a frame, in pixels
    private float Push => _floor.Step switch { 1 => .2f, 2 => .24f, 3 => .27f, 5 => .16f, 6 => .1f, 7 => .3f, 8 => .38f, _ => .35f };

    public override void Begin(bool resumed)
    {
        Forget();
        // the game's own wind, made softer and louder by us; without a bus it is as loud as it is
        _bus = Game.Sound.CreateBus(Tower.Context, "tower wind");
        if (_bus != null)
        {
            _bus.SetAmbient(AmbientSound.Wind, 1);
            _bus.Process = b =>
            {
                float k = _loud - 1;
                var i = b.Input;
                var o = b.Output;
                for (int n = 0; n < i.Length; n++)
                {
                    o[n] = k * i[n];
                }
            };
        }
    }

    public override void End()
    {
        Hush();
        Forget();
        _bus?.Close();
        _bus = null;
    }

    private void Forget()
    {
        _streaks.Clear();
        _calm.Clear();
        _solid.Clear();
        _floor = null;
        _at = _turn = _gust = _tries = _pause = 0;
        _force = _fx = _fy = 0;
        Array.Clear(_x);
        Array.Clear(_y);
        _struck = -99;
        Array.Clear(_swung);
        _pressed = [];
        _loud = 1;
    }

    private void Hush()
    {
        if (_sounds)
        {
            Game.Sound.PlayAmbient(AmbientSound.Stop);
        }
        _sounds = false;
        _loud = 1;
        Game.Memory.drag_player_x = Game.Memory.drag_player_y = 0;
    }

    /// For the tower's hand: the next gust comes now, with all its warning. False: one is coming or blowing.
    internal bool Call(Floor floor)
    {
        if (_floor != floor || floor.Storey.IsRiddle || _at >= Start - Coming - 1)
        {
            return false;
        }
        _at = Start - Coming - 1;
        return true;
    }

    private bool[] Calm()
    {
        var way = Direction;
        if (!_calm.TryGetValue(way, out var calm))
        {
            _calm[way] = calm = _floor.Storey.Lee(way);
            foreach (var (x, y) in _floor.Storey.Chests)
            {
                // who opens a chest needs both hands: around it the air stands still
                for (int k = 0; k < 7 * 8; k++)
                {
                    int i = x - 3 + k % 8, j = y - 1 + k / 8;
                    if ((uint)i < 64 && (uint)j < 64)
                    {
                        calm[j * 64 + i] = true;
                    }
                }
            }
        }
        return calm;
    }

    // ---- a visit

    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        _floor = floor;
        var s = floor.Storey;
        if (!s.IsRiddle)
        {
            return;
        }
        bool open = floor.Record.Open;
        floor.Plan.Count = s.Plates.Count;
        floor.Plan.Done = 0;
        _pressed = new bool[s.Plates.Count];
        Array.Fill(_pressed, open);
        _way = s.Winds[new Rng(Tower.Climb.Seed, floor.Number, Rng.Purpose("cock")).Below(4)];
        _cell = open ? s.Plates[^1] : s.Basket;
        (_bx, _by) = (_cell.X * 8, _cell.Y * 8);
        _ball = Ball.Rests;
        _deep = 0;
        // (whatever an earlier visit has left)
        foreach (var plate in s.Plates.Append(s.Basket))
        {
            Tiles(floor, plate, false);
        }
        Tiles(floor, s.Cock, true);
        Lies(floor);
    }

    private static void Tiles(Floor floor, (int X, int Y) cell, bool solid)
    {
        for (int k = 0; k < 4; k++)
        {
            floor.Tile((cell.Y + k / 2) * 64 + cell.X + k % 2, solid ? TileBehavior.Solid : null);
        }
    }

    // the ball lies in its cell: he cannot walk through it (as soon as he does not stand in it)
    private void Lies(Floor floor)
    {
        if (_solid.Count == 0 && _ball == Ball.Rests && (Tower.Here != floor || !Overlaps(floor, _cell, 0)))
        {
            Tiles(floor, _cell, true);
            _solid.Add(_cell);
        }
    }

    private void Loosen(Floor floor)
    {
        foreach (var cell in _solid)
        {
            Tiles(floor, cell, false);
        }
        _solid.Clear();
    }

    private static bool Overlaps(Floor floor, (int X, int Y) cell, int more) => Crew.Is(static (f, at) => Touches(f, at.cell, at.more), floor, (cell, more));

    private static bool Touches(Floor floor, (int X, int Y) cell, int more)
    {
        var (lx, ly) = floor.LinkAt;
        return Math.Abs(lx - cell.X * 8) < 16 + more && Math.Abs(ly + 8 - cell.Y * 8) < 16 + more;
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_floor == null && Is(floor))
        {
            Drawn(floor);   // (a staircase ends with a Leave of its own, after the room was drawn)
        }
        if (_floor != floor || floor.Record.Open && floor.Storey.IsRiddle)
        {
            return;
        }
        var (note, line) = floor.Storey.IsRiddle ? ("wind.riddle", "Hit the weathercock. The wind obeys it. The ball doesn't.")
            : floor.Kind == FloorKind.Captain ? ("wind.captain", floor.Number == 45 ? "Blows only push this one. The edge does the rest." : "The wind pushes everybody. The captain, too.")
            : ("wind.told", "We ran out of walls. Mind the wind.");
        if (Tower.Climb.Notes.TryAdd(note, 1))
        {
            Tower.Announce(line);
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (_floor == floor)
        {
            Loosen(floor);
            Hush();
            _streaks.Clear();
            _force = 0;
            _floor = null;
        }
    }

    public override void Frame(Floor floor)
    {
        if (_floor != floor)
        {
            return;
        }
        if (floor.Storey.IsRiddle)
        {
            Cock(floor);
            Roll(floor);
        }
        else
        {
            _at++;
            if (_at == Start - Coming && !(floor.Kind == FloorKind.Captain && floor.Record.Open))
            {
                Sound(true);
            }
            if (_at >= Start + Blowing)
            {
                _at = 0;
                _turn++;
                _force = 0;
                Sound(false);
            }
            _force = Swell(_at - Start, Blowing);
            // (the wind goes on for whoever stays: but the captain's platform is a garden now)
            if (floor.Kind == FloorKind.Captain && floor.Record.Open)
            {
                _at = 0;
                _force = 0;
                Sound(false);
            }
            _loud = Math.Clamp((_at - (Start - Coming)) / (float)Coming, .12f, 1);
        }
        Carry(floor);
        BringBack(floor);
        Blow(floor);
    }

    // soft at both ends
    private static float Swell(int age, int lasts) => age < 0 || age >= lasts ? 0 : Math.Min(1, Math.Min((age + 1) / 24f, (lasts - age) / 24f));

    private void Sound(bool on)
    {
        if (on && !_sounds)
        {
            Game.Sound.PlayAmbient(AmbientSound.Wind);
            _sounds = true;
        }
        else if (!on && _sounds)
        {
            Game.Sound.PlayAmbient(AmbientSound.Stop);
            _sounds = false;
        }
    }

    // ---- what it takes along

    private void Carry(Floor floor)
    {
        if (_force <= 0)
        {
            _fx = _fy = 0;
            Array.Clear(_x);
            Array.Clear(_y);
            return;
        }
        var way = Direction;
        Crew.Each(CarryLink, floor);
        if (floor.Storey.IsRiddle)
        {
            return;
        }
        float hard = (floor.Step == 7 ? .8f : .3f + Push) * _force;
        _fx += way.X * hard;
        _fy += way.Y * hard;
        int fx = (int)_fx, fy = (int)_fy;
        _fx -= fx;
        _fy -= fy;
        if (fx == 0 && fy == 0)
        {
            return;
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind != ActorKind.Enemy || foe.ModType != null || foe.Z > 0 || foe.State is not (SpriteState.Active or SpriteState.Stunned) || !Light(foe)
                || IsCalm(foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 10))
            {
                continue;
            }
            if (Captain.Is(foe))
            {
                Tower.Part<Captain>().Shove(floor, foe, fx, fy);
                continue;
            }
            foe.Push(fx, fy, true);
        }
    }

    private void CarryLink(Floor floor)
    {
        ref float ox = ref _x[Crew.Now], oy = ref _y[Crew.Now];
        var way = Direction;
        var link = Game.Link;
        var (lx, ly) = floor.LinkAt;
        if (link.State is LinkState.Ground or LinkState.SpinAttacking or LinkState.SpinAttackMotion or LinkState.StopDash && link.Z == 0 && !IsCalm(lx + 8, ly + 16))
        {
            // against it he comes forward slowly, with it he flies along
            var held = Tower.Held;
            bool east = (held & Buttons.Right) != 0, west = (held & Buttons.Left) != 0, south = (held & Buttons.Down) != 0, north = (held & Buttons.Up) != 0;
            int along = way.X != 0 ? (east ? way.X : 0) - (west ? way.X : 0) : (south ? way.Y : 0) - (north ? way.Y : 0);
            float push = Push * _force * (along < 0 ? 2.4f : along > 0 ? 1.5f : 1);
            ox += way.X * push;
            oy += way.Y * push;
            int dx = (int)ox, dy = (int)oy;
            ox -= dx;
            oy -= dy;
            Game.Memory.drag_player_x = (ushort)(short)dx;
            Game.Memory.drag_player_y = (ushort)(short)dy;
        }
    }

    // a flyer who went out over the land, too far for the camera, stands still out there for ever: then he can neither be beaten nor come back
    private static void BringBack(Floor floor)
    {
        const int edge = 16;
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind == ActorKind.Enemy && foe.ModType == null && foe.State == SpriteState.Active && Bestiary.Of(foe.GameType) is { Role: FoeRole.Flyer })
            {
                int x = foe.X - floor.ToWorldX(0), y = foe.Y - floor.ToWorldY(0);
                foe.X += x < edge ? 1 : x > 496 - edge ? -1 : 0;
                foe.Y += y < edge ? 1 : y > 496 - edge ? -1 : 0;
            }
        }
    }

    // the small ones that walk; and the captain whom only the edge beats, once he fights
    private static bool Light(Sprite foe) => Captain.Is(foe) ? Tower.Part<Captain>().IsFighting
        : Bestiary.Of(foe.GameType) is { Role: FoeRole.Small, CanFall: true } && !Tower.Part<Foes>().IsElite(foe);

    // ---- the streaks: sand and leaves

    private void Blow(Floor floor)
    {
        var s = floor.Storey;
        var way = Direction;
        float near = floor.Storey.IsRiddle ? _gust == 0 ? 0 : Math.Min(1, _gust / 20f) : IsComing ? Math.Clamp((_at - (Start - Coming)) / (float)Coming, 0, 1) : 0;
        if (_at >= Start + Blowing - 24)
        {
            near = _force;
        }
        int cx = Game.Camera.X - floor.ToWorldX(0), cy = Game.Camera.Y - floor.ToWorldY(0);
        int side = 110, high = 224;   // (a wide picture shows more on both sides)
        int want = (int)(near * 120);
        if (Crew.IsMany)
        {
            // (all that the several Links see)
            var seen = Game.World.View;
            (side, high) = (Math.Max(0, (seen.Width - 256) / 2), seen.Height);
            (cx, cy) = (seen.X + side - floor.ToWorldX(0), seen.Y - floor.ToWorldY(0));
            want = Math.Min(240, want * (256 + 2 * side) / 476);
        }
        for (int k = 0; k < 10 && _streaks.Count < want; k++)
        {
            int x = cx - side + _dice.Next(256 + 2 * side), y = cy + _dice.Next(high);
            if (!Blows(s, x, y))
            {
                continue;
            }
            _streaks.Add(new Streak { X = x, Y = y, Speed = 3.4f + 2.6f * (float)_dice.NextDouble(), Lasts = 26 + _dice.Next(30), Look = _dice.Next(8), Leaf = _dice.Next(7) == 0 });
        }
        for (int k = _streaks.Count - 1; k >= 0; k--)
        {
            var a = _streaks[k];
            a.Age++;
            float speed = a.Speed * (.35f + .65f * near) * (a.Leaf ? .7f : 1);
            // before something that stands there they part
            float aside = 0;
            for (int d = 0; d < 5; d++)
            {
                int tx = ((int)a.X >> 3) + way.X * d, ty = ((int)a.Y >> 3) + way.Y * d;
                if (s.IsBlocked(tx, ty) && s.At(tx, ty) != Storey.Wall)
                {
                    int left = 1, right = 1;
                    while (left < 6 && s.IsBlocked(tx - way.Y * left, ty - way.X * left)) left++;
                    while (right < 6 && s.IsBlocked(tx + way.Y * right, ty + way.X * right)) right++;
                    aside = (left == right ? (a.Look & 1) == 0 : left < right) ? -1 : 1;
                    aside *= 2.6f - d * .25f;
                    break;
                }
            }
            a.Aside += (aside - a.Aside) * .5f;
            a.X += way.X * speed + way.Y * a.Aside;
            a.Y += way.Y * speed + way.X * a.Aside + (a.Leaf ? MathF.Sin(a.Age * .3f + a.Look) * .7f : 0);
            if (a.Age > a.Lasts || near <= 0 && a.Age > 8 || !Blows(s, (int)a.X, (int)a.Y))
            {
                _streaks.RemoveAt(k);
            }
        }
    }

    private bool Blows(Storey s, int x, int y) => (uint)x < 512 && (uint)y < 512 && s.At(x >> 3, y >> 3) != Storey.Wall && !s.IsBlocked(x >> 3, y >> 3) && !IsCalm(x, y);

    // ---- the riddle: the weathercock and the ball

    private void Cock(Floor floor)
    {
        var s = floor.Storey;
        if (_gust > 0)
        {
            _gust++;
            int blows = _gust - 30;
            _force = blows < 0 ? 0 : Math.Min(1, blows / 16f);
            _loud = Math.Clamp(_gust / 30f, .2f, 1);
            if (blows == 6 && _ball == Ball.Rests)
            {
                _ball = Ball.Rolls;
                _speed = .3f;
                Loosen(floor);
            }
            if (blows > 70 && _ball == Ball.Rests)
            {
                _gust = 0;
                _force = 0;
                Sound(false);
            }
        }
        Crew.Each(StrikeCock, floor);
    }

    private void StrikeCock(Floor floor)
    {
        var s = floor.Storey;
        ref bool swung = ref _swung[Crew.Now];
        bool swing = Game.Link.IsSwingingSword || (Tower.Pressed & Buttons.A) != 0;
        if (!swing || swung)
        {
            swung = swing && swung;
            return;
        }
        var (lx, ly) = floor.LinkAt;
        int dx = s.Cock.X * 8 - lx, dy = s.Cock.Y * 8 - ly - 8;
        (int X, int Y) way = Game.Link.Facing switch
        {
            Facing.Up when dy is < 0 and > -34 && Math.Abs(dx) < 17 => (0, -1),
            Facing.Down when dy is > 0 and < 34 && Math.Abs(dx) < 17 => (0, 1),
            Facing.Left when dx is < 0 and > -34 && Math.Abs(dy) < 17 => (-1, 0),
            Facing.Right when dx is > 0 and < 34 && Math.Abs(dy) < 17 => (1, 0),
            _ => (0, 0),
        };
        if (way == (0, 0))
        {
            return;
        }
        swung = true;
        Game.Sound.PlayEffect(SoundEffect.Clank);
        if (_gust > 0 || _ball != Ball.Rests || floor.Record.Open)
        {
            return;   // (one wind after the other; and in the end it has done its work)
        }
        _way = way;
        _struck = Tower.Frame;
        _gust = 1;
        _tries++;
        Sound(true);
    }

    private void Roll(Floor floor)
    {
        var s = floor.Storey;
        switch (_ball)
        {
            case Ball.Rests:
                Lies(floor);
                if (_pause > 0 && --_pause == 0)
                {
                    New(floor);   // (it lay where no wind helps)
                }
                break;
            case Ball.Rolls:
                _speed = Math.Min(2.7f, _speed + .09f);
                for (float left = _speed; left > 0 && _ball == Ball.Rolls;)
                {
                    float to = Math.Abs(_cell.X * 8 - _bx) + Math.Abs(_cell.Y * 8 - _by);
                    if (to > 0)
                    {
                        float step = Math.Min(left, to);
                        _bx += _way.X * step;
                        _by += _way.Y * step;
                        _rolled += (_way.X + _way.Y) * step;
                        left -= step;
                        if (step == to)
                        {
                            (_bx, _by) = (_cell.X * 8, _cell.Y * 8);
                        }
                        continue;
                    }
                    if (_deep > 0)
                    {
                        _ball = Ball.Falls;
                        Game.Sound.PlayEffect(SoundEffect.Fall);
                        break;
                    }
                    // the next cell: something stands there, he stands there, nothing is there
                    (int X, int Y) next = (_cell.X + 2 * _way.X, _cell.Y + 2 * _way.Y);
                    var (end, rests) = s.Roll(_cell, _way);
                    if (rests && end == _cell || Overlaps(floor, next, -3))
                    {
                        Stops(floor);
                        break;
                    }
                    _deep = !rests && end == next ? 1 : 0;
                    _cell = next;
                }
                Knock(floor);
                break;
            case Ball.Falls:
                _speed += .13f;
                _deep += _speed * .6f;
                _bx += _way.X * .5f;
                _by += _way.Y * .5f;
                if (_deep > Tower.View.Step)
                {
                    New(floor);
                }
                break;
            case Ball.Comes:
                if (_deep > 1 || !Overlaps(floor, s.Basket, 2))
                {
                    _deep = Math.Max(0, _deep - 3);
                }
                if (_deep == 0)
                {
                    _ball = Ball.Rests;
                    Game.Sound.PlayEffect(SoundEffect.GrassRustle);
                    Lies(floor);
                }
                break;
        }
    }

    // a new one falls into the basket (_deep: how high it still is)
    private void New(Floor floor)
    {
        Loosen(floor);
        _ball = Ball.Comes;
        _cell = floor.Storey.Basket;
        (_bx, _by) = (_cell.X * 8, _cell.Y * 8);
        _deep = 90;
        _speed = 0;
    }

    private void Stops(Floor floor)
    {
        var s = floor.Storey;
        _ball = Ball.Rests;
        _speed = 0;
        Game.Sound.PlayEffect(SoundEffect.GrassRustle);
        Lies(floor);
        int plate = s.Plates.IndexOf(_cell);
        if (plate >= 0 && !_pressed[plate])
        {
            _pressed[plate] = true;
            _tries = 0;
            Game.Sound.PlayEffect(SoundEffect.Switch);
            floor.Plan.Done = _pressed.Count(p => p);
            return;
        }
        // (he stood in its way and now it lies where nothing helps: no way to a plate, and none over an edge)
        var on = TrickPlan.Rolls(s, _cell);
        if (!s.Plates.Where((_, k) => !_pressed[k]).Any(on.ContainsKey) && !on.Keys.Any(p => s.Winds.Any(w => !s.Roll(p, w).Rests)) && floor.Plan.Done < floor.Plan.Count)
        {
            _pause = 100;
        }
    }

    // what is small does not stop it
    private void Knock(Floor floor)
    {
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind == ActorKind.Enemy && foe.ModType == null && foe.State == SpriteState.Active && Light(foe)
                && Math.Abs(foe.X - floor.ToWorldX((int)_bx)) < 16 && Math.Abs(foe.Y - floor.ToWorldY((int)_by)) < 16)
            {
                foe.Push(_way.X * 3, _way.Y * 3, true);
            }
        }
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.View == null)
        {
            return;
        }
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f is >= 1 and <= 100 && Tower.Known(f) is { } floor && Is(floor))
            {
                Show(floor);
            }
        }
        if (_floor == null || Tower.Here != _floor)
        {
            return;
        }
        var way = Direction;
        foreach (var a in _streaks)
        {
            int x = _floor.ToWorldX((int)a.X), y = _floor.ToWorldY((int)a.Y);
            if (a.Leaf)
            {
                Game.Graphics.DrawWorldInFront(TrickArt.Leaves[(a.Look & 1) * 4 + a.Age / 5 % 4], 0, x - 3, y - 3);
                continue;
            }
            var image = TrickArt.Streaks[(way.X != 0 ? 0 : 3) + Math.Min(a.Look % 3, Math.Min(a.Age, a.Lasts - a.Age) / 3)];
            Game.Graphics.DrawWorld(image, 0, x - image.Width / 2, y - image.Height / 2, 2, way.X < 0, way.Y < 0);
        }
    }

    private void Show(Floor floor)
    {
        bool here = Tower.Here == floor, visit = _floor == floor;
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (!here && deep < 1 && (Tower.Here != null || !visit && Tower.Trip is not { Way: Way.Stairs } || deep < -7))
        {
            return;   // (a floor above him)
        }
        void Put(Pic pic, float x, float y, int foot = int.MinValue, float z = 0)
        {
            if (here && z < .5f)
            {
                int wy = floor.ToWorldY((int)y);
                Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX((int)x), wy, foot == int.MinValue ? wy - 8 : floor.ToWorldY(foot));
            }
            else if (Tower.Here != null || deep + z < 32 || Tower.Known(floor.Number + 1) is not { } over
                || over.Storey.At((int)x + pic.W / 2 >> 3, (int)y + pic.H / 2 >> 3) is Storey.Pit or Storey.Air)
            {
                Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep + z, 1, 0, 0));
            }
        }
        var s = floor.Storey;
        // the sand behind the low walls: there it is calm
        if (!s.IsRiddle)
        {
            s.Sand ??= s.Breaks.SelectMany(at => s.Winds.Select(wind => TrickArt.Drift(s, wind, at, floor.House == 7))).ToList();
            foreach (var (pic, x, y) in s.Sand)
            {
                Put(pic, x, y);
            }
            return;
        }
        // the riddle
        bool open = floor.Record.Open;
        var way = visit ? _way : (0, 0);
        int turning = visit ? Tower.Frame - _struck : 99, cx = s.Cock.X * 8 + 8, cy = s.Cock.Y * 8 + 8;
        if (turning < 20)
        {
            way = s.Winds[turning / 4 % 4];
        }
        // after many tries it leans to the right side by itself, a moment every two seconds
        else if (here && _tries >= 9 && _gust == 0 && _ball == Ball.Rests && !open && Tower.Frame % 120 < 34 && Hint(s) is { } hint)
        {
            way = hint;
        }
        Put(TrickArt.Compass(open ? (0, 0) : turning < 20 ? (9, 9) : way), cx - 30, cy - 30);
        for (int k = 0; k < s.Plates.Count; k++)
        {
            bool down = visit ? _pressed[k] : open;
            Put(down ? GoalsArt.PlateDown : GoalsArt.PlateUp, s.Plates[k].X * 8, s.Plates[k].Y * 8);
            if (here && !down && Tower.Frame / 24 % 2 == 0)
            {
                Put(TrickArt.PlateShine, s.Plates[k].X * 8 - 3, s.Plates[k].Y * 8 - 3);
            }
        }
        Put(TrickArt.Basket, s.Basket.X * 8 - 3, s.Basket.Y * 8 - 1);
        Put(TrickArt.Cock(way == (0, 0) ? (1, 0) : way), cx - 11, cy - 22, cy + 7);
        if (!visit)
        {
            var at = open ? s.Plates[^1] : s.Basket;
            Put(TrickArt.Tumbleweed(0, true), at.X * 8 - 3, at.Y * 8 - 7, at.Y * 8 + 15);
            return;
        }
        var ball = TrickArt.Tumbleweed(_rolled, _way.X != 0);
        float bx = _bx - 3, by = _by - 7;
        switch (_ball)
        {
            case Ball.Falls:
                Put(ball, bx, by, 0, _deep);
                break;
            case Ball.Comes:
                Put(TrickArt.BallShade, _bx - 1, _by + 4);
                Put(ball, bx, by - _deep, (int)_by + 60);
                break;
            default:
                // (it hops a little as it rolls)
                float hop = _ball == Ball.Rolls ? MathF.Abs(MathF.Sin(_rolled * .09f)) * _speed * 1.6f : 0;
                Put(TrickArt.BallShade, _bx - 1, _by + 4);
                Put(ball, bx, by - hop, (int)_by + 15);
                break;
        }
    }

    private (int X, int Y)? Hint(Storey s)
    {
        for (int k = 0; k < s.Plates.Count; k++)
        {
            if (!_pressed[k])
            {
                return TrickPlan.NextWind(s, _cell, s.Plates[k]);
            }
        }
        return null;
    }
}
