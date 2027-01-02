using Triforge.Api;

namespace HyruleBelow;

/// The one shared object: the climb, the floor he is on, the view. It follows the game frame by frame and calls the parts.
internal sealed class Tower
{
    public static Tower Now { get; } = new();

    private static readonly string[] s_looks = Storeys.TenLooks.Split(',');

    private readonly Floor[] _floors = new Floor[Rooms.Count];
    private readonly List<IDisposable> _listening = new();
    private readonly Sprite[] _beaten = new Sprite[16];   // by slot: told to the parts already
    private Trip _next;
    private (Floor Floor, int X, int Y)? _going;          // onto this floor without a ride, as soon as the game lets him
    private int _goingFor;
    private Way? _arriving;
    private Action _done;                                 // of the journey that brought him here
    private bool _left;
    private bool _save;
    private int _waits = -1;                              // this floor's room is drawn, and its foes are still to come (Ready)
    private bool _putBack;                                // by a replay's state, and no room was drawn since
    private readonly int[] _hurtAt = new int[Crew.Most];   // (each of them for himself)

    private Tower() { }

    /// The mod's own things: settings, the file's data, the log.
    public ModContext Context { get; internal set; }

    /// The climb that runs; null: none.
    public Climb Climb { get; private set; }

    public bool Climbing => Climb != null;

    /// The floor he is on; null on the way between two floors and outside.
    public Floor Here { get; private set; }

    /// He stands on a floor and the player has him: no menu, no text, no stairs, no fall.
    public bool Playing => Here != null && !_left && !Riding && Game.World.IsPlaying;

    /// On the way between two floors: stairs, a pit, or a Journey.
    public bool Riding => Trip != null || _next != null;

    /// The way he is on; null: none.
    public Trip Trip { get; private set; }

    /// A scene has the tower for itself (the opening): only the parts that say OnStage go on, and nothing of it counts for
    /// the climb or is saved.
    public bool Stage { get; internal set; }

    /// Frames since the climb began or was loaded, menus and rides too.
    public int Frame { get; private set; }

    /// How high the eye is: 0 on the lawn, 12 on floor 12, 11.5 between two floors.
    public float Height { get; private set; }

    /// The floor the eye is at now, falls and rides too: what the lift's display says. 0: the courtyard.
    public int FloorShown => (int)MathF.Round(Height);

    /// Everything that is drawn behind the rooms.
    public Scene Scene { get; private set; }

    /// The tower and the land as they are drawn: a part may add to View.Things each frame.
    public TowerView View => Scene?.View;

    public Builder Builder { get; private set; }
    internal Plans Plans { get; private set; }

    /// The player's buttons: down now, and pressed since the frame before. On a ride the game does not get them. With several
    /// players: of the one Game.Link is now, and on a ride of any of them.
    public Buttons Held => Riding && Crew.IsMany ? _held[0] | _held[1] | _held[2] | _held[3] : _held[Crew.Now];
    public Buttons Pressed => Riding && Crew.IsMany ? _pressed[0] | _pressed[1] | _pressed[2] | _pressed[3] : _pressed[Crew.Now];
    /// Of any of them: a page that is for everybody.
    /// What anybody holds.
    public Buttons HeldByAny => Crew.IsMany ? HeldBy(0) | HeldBy(1) | HeldBy(2) | HeldBy(3) : Held;

    public Buttons PressedByAny => Crew.IsMany ? _pressed[0] | _pressed[1] | _pressed[2] | _pressed[3] : _pressed[0];
    internal Buttons PressedBy(int who) => _pressed[who];
    internal Buttons HeldBy(int who) => _held[who];
    private readonly Buttons[] _held = new Buttons[Crew.Most], _pressed = new Buttons[Crew.Most];

    /// The floor whose room the game has loaded now.
    internal Floor Shown { get; private set; }

    /// Known without making it: null when nobody has asked for it yet.
    internal Floor Known(int number) => (uint)number < (uint)_floors.Length ? _floors[number] : null;

    /// The tower somebody built that is climbed now (Climb.Blue); null: the hundred floors of the seed.
    public Blueprint Blue { get; private set; }

    /// The number of its roof: 100, or one more than a built tower has floors.
    public int Top => Blue?.Roof ?? 100;

    /// Any floor of this tower, 0 to Top; null outside of that. Its plan is there at once, its picture when it is asked for.
    public Floor this[int number]
    {
        get
        {
            if (!Climbing || number < 0 || number > Top)
            {
                return null;
            }
            if (_floors[number] == null)
            {
                var storey = StoreyOf(number);
                var floor = _floors[number] = new Floor(this, number, storey);
                Parts.Each("Plan", part => part.Plan(floor));
            }
            return _floors[number];
        }
    }

    /// The drop chest of a block (0-9): its island and the hole above it.
    public LootPlaces.Drop DropOf(int block) => Blue != null ? default : LootPlaces.DropOf(Climb.Seed, block, s_looks);

    /// The part of this kind: Tower.Part<Levels>().
    public T Part<T>() where T : Part
    {
        foreach (var part in Parts.All)
        {
            if (part is T found)
            {
                return found;
            }
        }
        return null;
    }

    /// A line in the mod's log.
    public static void Say(string text) => Now.Context?.Log(text);

    /// The lift's voice says a line: short, friendly, once per tower, never in the middle of a fight.
    public void Announce(string text)
    {
        if (Options.Announcements)
        {
            Part<Voice>()?.Announce(text);
        }
    }

    /// A line he needs to get on: whoever switched the polite voice off reads it over Link.
    public void Hint(string text)
    {
        if (Options.Announcements)
        {
            Announce(text);
        }
        else
        {
            Part<OddOnes>()?.SayAt(text, Game.Link.X + 8, Game.Link.Y - 12, 200);
        }
    }

    /// The plan of a floor, without the floor itself.
    internal Storey StoreyOf(int number) => number == 0 ? Yard.Make() : Plans[number];

    // ---- a climb begins and ends

    /// Starts a climb, new or saved. He is taken onto Climb.Floor as soon as he can walk about. False: it may not start,
    /// and the player has been told why. loading: his game file is loading, and the game itself puts him there (Files).
    public bool Begin(Climb climb, bool resumed, bool loading = false)
    {
        if (Climbing)
        {
            End();
        }
        string reason = Parts.Refusal(climb);
        if (reason != null)
        {
            Say("no climb: " + reason);
            Game.Sound.PlayEffect(SoundEffect.Error);
            Game.Texts.Show(reason);
            return false;
        }
        Climb = climb;
        Blue = climb.Blue == null ? null : Blueprint.FromCode(climb.Blue, out _) ?? new Blueprint();   // (GuestTower.Refuse has looked at it)
        climb.Floor = Math.Min(climb.Floor, Top);
        Frame = 0;
        Height = climb.Floor;
        Array.Fill(_hurtAt, -1000);
        // (this one stays until the program closes: the reason why nothing of it happens before a climb)
        Game.Rules.Enemies.LetSpritesWorkAnywhere();
        Scene = new Scene();
        TrickPlan.Old = climb.Rules < 2;
        Puzzles.On = Modes.Of(climb) == Mode.Puzzles;
        Storey.FirmChests = climb.Rules >= 3;
        Storey.SureChests = climb.Rules >= 4;
        Specials.On = climb.Rules >= 5 && climb.Blue == null && Modes.Of(climb) != Mode.Rush;
        LootPlaces.Forget();
        Plans = Blue != null ? new Plans(Blue, climb.Floor) : new Plans(climb.Seed, s_looks, climb.Floor);
        Builder = new Builder(this);
        Listen();
        Parts.Each("Begin", part => part.Begin(resumed));
        // a new climb begins with the opening
        if (resumed || climb.Floor != 0 || Blue != null || !Part<Opening>().Play())
        {
            var floor = this[climb.Floor];
            Go(climb.Floor, floor.Entry.X, floor.Entry.Y);
        }
        if (loading)
        {
            Builder.Finish(_going.Value.Floor, true);
            Builder.Around(_going.Value.Floor.Number);
            _goingFor = 1;   // (the file that loads brings him there: see Files.Aim)
        }
        return true;
    }

    /// Every floor as if nobody had ever been there (the next guests of a landlord's house). Somebody has to go somewhere next (Go).
    internal void AllNew(Blueprint blue = null)
    {
        if (Here is { } here)
        {
            Parts.Each("Leave", part => part.Leave(here, Way.Load));
        }
        Here = Shown = null;
        for (int n = 1; n < _floors.Length; n++)
        {
            if (_floors[n] != null)
            {
                Builder.Drop(n);
                _floors[n] = null;
            }
        }
        Climb.Floors.Clear();
        if (blue != null)
        {
            (Climb.Blue, Blue) = (blue.ToCode(), blue);
            Plans.Stop();
            Plans = new Plans(blue, 0);
        }
    }

    /// The built tower was changed (the building page), or it is another one now: every floor that is not as it was is made
    /// anew, and nothing is known of it any more. Who stands on such a floor comes in by its stairs again.
    public void Rebuild(Blueprint blue)
    {
        string code = blue.ToCode();
        var (old, now) = (Blue, Blueprint.FromCode(code, out _));
        if (!Climbing || old == null || now == null || Riding)
        {
            return;
        }
        int at = (Here ?? Shown ?? _going?.Floor)?.Number ?? 0;
        bool[] same = new bool[Math.Max(old.Roof, now.Roof) + 1];
        for (int n = 1; n < same.Length; n++)
        {
            same[n] = n <= old.Floors.Count && n <= now.Floors.Count ? old[n].IsLike(now[n]) : n == old.Roof && n == now.Roof && old[n - 1]?.Look == now[n - 1]?.Look;
        }
        Climb.Blue = code;
        Blue = now;
        Plans.Stop();
        Plans = new Plans(now, Math.Min(at, now.Roof));
        bool his = at > 0 && !same[at];
        if (his)
        {
            Parts.Each("Leave", part => part.Leave(_floors[at], Way.Load));
            Here = Shown = null;
        }
        for (int n = 1; n < same.Length; n++)
        {
            if (!same[n])
            {
                Builder.Drop(n);
                _floors[n] = null;
                Climb.Floors.Remove(n);
            }
        }
        Climb.Highest = Math.Min(Climb.Highest, Top);
        if (his)
        {
            int to = Math.Min(at, Top);
            Go(to, this[to].Entry.X, this[to].Entry.Y);
        }
        else
        {
            Builder.Around(at);
        }
        SaveSoon();
    }

    /// Where he is going without a ride: right after Begin the place where the climb begins or goes on.
    public (Floor Floor, int X, int Y)? Bound => _going;

    /// The climb is over, by whatever way: everything is as it was before Begin. It does not move Link: take him out
    /// first (or show the title). Called by itself when he is seen anywhere else, at the title and at a reset.
    public void End()
    {
        if (!Climbing)
        {
            return;
        }
        // (the ride first: the last one hands its scene over to a part, and only that part's End shows the HUD again)
        Try("the ride", () => Trip?.Stop());
        Trip = null;
        for (int i = Parts.All.Count - 1; i >= 0; i--)
        {
            try
            {
                Parts.All[i].End();
            }
            catch (Exception e)
            {
                Parts.Failed(Parts.All[i], "End", e);
            }
        }
        if (Opening.IsHudAway)
        {
            Try("the HUD", () => Opening.ShowHud(true));
        }
        foreach (var token in _listening)
        {
            token.Dispose();
        }
        _listening.Clear();
        Crew.Forget();
        Machine.ShowSprites();
        // (a climb that failed while it began may have neither of them)
        Try("the floors", () => Builder?.Clear());
        Plans?.Stop();
        Array.Clear(_floors);
        Array.Clear(_beaten);
        Builder = null;
        Plans = null;
        Scene = null;
        Climb = null;
        Blue = null;
        Here = Shown = null;
        _next = null;
        _going = null;
        _arriving = null;
        _done = null;
        _left = _save = Stage = _putBack = false;
        _waits = -1;
    }

    // whatever fails here, the rest goes on all the same
    private static void Try(string what, Action step)
    {
        try
        {
            step();
        }
        catch (Exception e)
        {
            Say($"FAILED: {what}: {e}");
        }
    }

    private void Listen()
    {
        var on = Game.Events;
        _listening.Add(on.Input.Read.Subscribe(ReadButtons));
        _listening.Add(on.Input.ReadOther.Subscribe(ReadButtons));
        _listening.Add(on.Frame.Starting.Subscribe(_ => Crew.Look()));
        _listening.Add(on.Frame.Starting.Subscribe(_ => RoomNumbers.Restore()));   // (first: see there)
        _listening.Add(on.Frame.Starting.Subscribe(_ => StairTrip.FrameStarts()));
        _listening.Add(on.Frame.Ended.Subscribe(_ => EachFrame()));
        _listening.Add(on.Frame.Ended.Subscribe(_ => RoomNumbers.Keep()));
        _listening.Add(on.World.RoomDrawn.Subscribe(e => RoomDrawn((int)e.Room.Id)));
        _listening.Add(on.World.RoomReady.Subscribe(e => RoomReady((int)e.Room.Id)));
        _listening.Add(on.Sprites.Damaging.Subscribe(Hit));
        _listening.Add(on.Sprites.Died.Subscribe(e => Beaten(e.Sprite, false)));
        _listening.Add(on.Player.Damaging.Subscribe(Hurt));
        _listening.Add(on.Game.StateLoaded.Subscribe(_ => StateLoaded()));
        _listening.Add(on.Game.Reset.Subscribe(_ => End()));
        _listening.Add(on.Title.Shown.Subscribe(_ => End()));
    }

    private void ReadButtons(InputArgs input)
    {
        int of = input.Player == null ? 0 : input.Player.Number - 1;
        for (int k = Crew.Count; of == 0 && k < Crew.Most; k++)
        {
            _held[k] = _pressed[k] = Buttons.None;   // (who has left holds nothing)
        }
        _pressed[of] = input.Held & ~_held[of];
        _held[of] = input.Held;
        if (Riding)
        {
            input.Held = Buttons.None;   // (no menu opens in the middle of a fall)
        }
    }

    // ---- where he goes

    /// The long way to another floor with our own picture (a fall, the lift, the castle's door). It begins with the next
    /// frame. False: he is on a way already.
    public bool Ride(Trip trip)
    {
        if (!Climbing || Riding || _going != null)
        {
            return false;
        }
        _next = trip;
        return true;
    }

    /// Onto a floor at once, without a ride: a loaded file, the tests. x, y: where he stands, in room pixels.
    public void Go(int floor, int x, int y)
    {
        _going = (this[floor], x, y);
        _goingFor = 0;
        Trip?.Stop();
        Trip = null;
        _next = null;
        _done = null;
        Here = null;
    }

    /// He is on this floor already, as a state of a replay has it: no way in, nothing begins (Files.GoOn).
    internal bool StandHere(int number, string snapshot)
    {
        var floor = this[number];
        _going = null;
        Builder.Finish(floor, true);
        Builder.Around(number);
        Here = Shown = floor;
        _putBack = true;
        Parts.Each("Resume", part => part.Resume(floor));
        Snapshot.Restore(this, snapshot);
        floor.Platform?.Repaint();
        Part<Hand>().Restored(floor);
        return true;
    }

    /// Writes the climb into the game file at the next moment he can act.
    public void SaveSoon() => _save = true;

    // true: he is there
    private bool Going(int at)
    {
        var (floor, x, y) = _going.Value;
        if (Shown == floor && at == floor.Number && _goingFor > 0)
        {
            _going = null;
            Here = floor;
            _left = false;
            _arriving = Way.Load;
            return true;
        }
        if (_goingFor == 0 && !Game.World.IsPlaying)
        {
            return Shown != null && at >= 0;
        }
        if (_goingFor++ % 120 == 0)
        {
            Shown = null;
            Builder.Finish(floor, true);
            Builder.Around(floor.Number);
            Machine.WakeLink();
            Game.World.Rooms.Enter(floor.Room, x + 8 >> 4, y + 8 >> 4);
        }
        return false;
    }

    private void RoomDrawn(int room)
    {
        int number = Rooms.FloorOf(room);
        if (number < 0)
        {
            return;
        }
        var floor = this[number];
        Builder.Finish(floor, true);
        Shown = floor;
        (_waits, _putBack) = (number, false);
        Array.Clear(_beaten);
        var m = Game.Memory;
        Machine.EmptyUpperLayer();
        if (number == 0)
        {
            Machine.EmptyLowerLayer();
        }
        else
        {
            StoreyDraw.Tiles(floor.Storey, i => m.Get_dung_bg2(i), (i, tile) => m.Set_dung_bg2(i, tile));
        }
        Parts.Each("Drawn", part => part.Drawn(floor));
    }

    private void RoomReady(int room)
    {
        if (Rooms.FloorOf(room) is >= 0 and var number && (!_putBack || number == _waits))
        {
            FloorReady(number);
        }
    }

    private void FloorReady(int number)
    {
        _waits = -1;
        Parts.Each("Ready", part => part.Ready(this[number]));
    }

    // Triforge forgets, with a state, which room was still waiting for its foes and its holes, and may tell of the one before it was
    // loaded: that one is not heard (RoomReady), and the floor of the state gets its own in the same frame as in the recording
    private void ReadyAgain()
    {
        if (_putBack && _waits >= 0 && Game.World.Module == GameModule.Dungeon && Game.Memory.submodule_index == 0)
        {
            this[_waits].KindsAgain();
            FloorReady(_waits);
        }
    }

    // a save state holds no room of a mod: he goes onto the floor again, built from the climb
    private void StateLoaded()
    {
        if (Part<Files>().Current != null)
        {
            return;   // (a climb of a game file: Files looks what the state is, and brings him back)
        }
        Climb.Helped = true;
        int at = Rooms.FloorOf((int)(Game.World.Room ?? 0));
        if (Stage)
        {
            Stage = false;   // (a state of the opening: he is not on the roof for that, he lies in the garden)
            at = Math.Min(at, 0);
        }
        if (at < 0 || !Game.World.IsIndoors)
        {
            End();
            return;
        }
        Builder.RoomsAgain();
        var floor = this[at];
        Shown = floor;
        Go(at, floor.Entry.X, floor.Entry.Y);
    }

    // ---- every frame

    private void EachFrame()
    {
        Crew.Look();
        if (!Climbing)
        {
            return;
        }
        ReadyAgain();
        Machine.NoRoundWindow();
        if (Game.World.IsPlaying && Game.Memory.BG3VOFS_copy2 != 0)
        {
            // (a save state made in the item menu: he stands on his floor again, so the menu is over and its layer goes back up.
            // Else the next menu misses its end and runs round and round for two minutes)
            Game.Memory.BG3VOFS_copy2 = 0;
        }
        bool inside = Game.World.Here != null && Game.World.IsIndoors;
        int at = inside ? Rooms.FloorOf((int)(Game.World.Room ?? 0)) : -1;
        if (_going != null)
        {
            if (!Going(at))
            {
                Builder.Work();
                return;
            }
        }
        else if (at < 0 && Trip == null && Game.World.IsPlaying)
        {
            Say("he is out of the tower: the climb ends");
            End();
            return;
        }
        if (Shown == null)
        {
            return;
        }
        Frame++;
        Climb.Frames++;
        Machine.NoFloorNumber();
        Machine.OpenSides(Shown);
        Travel(at);
        Builder.Work();
        Look();
        bool playing = Playing;
        if (playing && _arriving is { } way)
        {
            _arriving = null;
            if (way == Way.Load)
            {
                Company.Arrive(Here, later: true);
            }
            Arrive(way);
            var done = _done;
            _done = null;
            done?.Invoke();
        }
        if (playing)
        {
            Fallen();
            Company.Spread(Here);
            Parts.Frame(Here);
        }
        Parts.Always();
        if (!Climbing || Shown == null)
        {
            return;   // (a part has ended it, or begun another one)
        }
        Scene.Render(true);
        Trip?.Paint(Scene);
        if (Trip == null && Shown.Number == 0)
        {
            Yard.Cover(Scene, Shown);
        }
        Scene.Draw(Trip == null && Shown.Number == 0);
        if (Trip == null)
        {
            Scene.CoverStairs(Shown);
        }
        if (_save && Playing)
        {
            Write();
        }
    }

    // stairs, pits and journeys: begins them, moves them on, ends them
    private void Travel(int at)
    {
        var m = Game.Memory;
        bool dungeon = Game.World.Module == GameModule.Dungeon;
        bool stairs = dungeon && m.submodule_index == 14;
        bool pit = dungeon && m.submodule_index == 7;
        if (_next != null)
        {
            Leave(_next.Way);
            (Trip, _next) = (_next, null);
            SetOff(false);
            Trip.Start(Here ?? Shown);
            Here = null;
        }
        else if (Trip == null && Here != null && (stairs || pit))
        {
            bool thrown = Frame - _hurtAt[Crew.Now] < 40;
            Leave(stairs ? Way.Stairs : thrown ? Way.Thrown : Way.Hole);
            SetOff(pit);
            if (at >= 0 && at != Here.Number && (pit || m.subsubmodule_index == 2 && m.staircase_var1 < 9))
            {
                // (in a boss rush nobody falls down a floor)
                if (pit && Part<BossRush>().Net(Here) is { } net)
                {
                    Trip = net;
                    net.Start(Here);
                }
                else
                {
                    Trip = new StairTrip(Here, this[at], pit, thrown);
                }
                Here = null;
            }
        }
        if (Trip != null && !Trip.Step())
        {
            Trip.Stop();
            Here = Trip.To;
            _arriving = Trip.Way;
            if (Trip.Way != Way.Stairs)
            {
                Company.Arrive(Here);
            }
            Company.OnePicture(false);
            _done = (Trip as Journey)?.Done;
            _left = false;
            Trip = null;
        }
        else if (Trip == null && _left && Game.World.IsPlaying)
        {
            _left = false;   // (he turned round on the first step)
            Company.OnePicture(false);
        }
    }

    private static void SetOff(bool pit)
    {
        Company.Starts(pit);
        Company.OnePicture(Crew.IsMany);
    }

    private void Leave(Way way)
    {
        if (_left || Here == null)
        {
            return;
        }
        _left = true;
        var floor = Here;
        Parts.Each("Leave", part => part.Leave(floor, way));
        if (way is Way.Hole or Way.Thrown)
        {
            Climb.Falls++;
        }
    }

    private void Arrive(Way way)
    {
        var floor = Here;
        if (Stage)
        {
            Parts.Each("Arrive", part => part.Arrive(floor, way));
            return;
        }
        Climb.Floor = floor.Number;
        Climb.Highest = Math.Max(Climb.Highest, floor.Number);
        floor.Record.Seen = true;
        if (floor.IsGarden || floor.Number == 0)
        {
            Climb.Garden = floor.Number;
        }
        Builder.Around(floor.Number);
        Parts.Each("Arrive", part => part.Arrive(floor, way));
        SaveSoon();
        if (way == Way.Load)
        {
            Try("the first snapshot", () => Snapshot.Take(this));   // (the first one takes ten times as long: now, while the picture is still dark)
        }
        var done = _done;
        _done = null;
        try
        {
            done?.Invoke();
        }
        catch (Exception e)
        {
            Say($"JOURNEY FAILED: {way} to floor {floor.Number}, Done: {e}");
        }
    }

    private void Look()
    {
        Height = Trip?.Height ?? Shown.Number;
        Scene.Clear(Frame);
        Scene.Eye(Height);
        if (Trip != null)
        {
            Trip.Look(Scene);
            return;
        }
        Scene.Stand(Shown);
        if (Game.World.Module == GameModule.Dungeon)
        {
            Shown.Platform?.Frame(View);
        }
    }

    /// How long the last writing took (for the tests).
    internal double WriteMs { get; private set; }

    private void Write()
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        _save = false;
        if (Part<Landlord>().IsUnsaved)
        {
            return;
        }
        try
        {
            Part<Files>().SaveNow();
        }
        catch (Exception e)
        {
            Parts.Failed(Part<Files>(), "SaveNow", e);
        }
        WriteMs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (WriteMs > 250)
        {
            Say($"the climb took {WriteMs:F0} ms to write: the disk was busy");   // (a player sees the game stand still for that long)
        }
    }

    // ---- blows and foes

    private void Hit(DamageArgs blow)
    {
        if (Here != null && blow.Sprite is { } target)
        {
            Parts.Each("Hit", part => part.Hit(target, blow));
        }
    }

    private void Hurt(DamageArgs blow)
    {
        if (Here == null || Riding)
        {
            blow.Cancel = true;   // nothing hurts him on the way
            return;
        }
        Parts.Each("Hurt", part => part.Hurt(blow));
        if (!blow.Cancel)
        {
            _hurtAt[Crew.Now] = Frame;
        }
    }

    private void Beaten(Sprite foe, bool pushed)
    {
        if (Here == null || foe == null || foe.IsLookout || foe.Slot is < 0 or > 15 || _beaten[foe.Slot] == foe)
        {
            return;
        }
        _beaten[foe.Slot] = foe;
        var floor = Here;
        if (Part<Repeat>().Knows(foe, floor))   // (the bell brought him back: he was paid for already)
        {
            Parts.Each("Beaten", part =>
            {
                if (part is Foes)
                {
                    part.Beaten(foe, floor, pushed);
                }
            });
            return;
        }
        Climb.Foes++;
        Parts.Each("Beaten", part => part.Beaten(foe, floor, pushed));
    }

    // foes that went over an edge this frame
    private void Fallen()
    {
        for (int slot = 0; slot < 16; slot++)
        {
            var state = (SpriteState)Game.Memory.Get_sprite_state(slot);
            if (state is not (SpriteState.Falling or SpriteState.FallingDown))
            {
                continue;
            }
            foreach (var foe in Game.Actors.Sprites)
            {
                if (foe.Slot == slot && foe.ModType == null)
                {
                    Beaten(foe, true);
                    break;
                }
            }
        }
    }
}
