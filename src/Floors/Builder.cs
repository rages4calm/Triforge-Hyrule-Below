using System.Diagnostics;
using Triforge.Api;

namespace HyruleBelow;

/// Makes the floors before they are needed. A floor is made in steps: its plan (Tower[number]), the game's drawing of its
/// room (the game's own thread, about a millisecond), its picture (a thread of our own), its room (the game's thread again).
/// Each frame Work does what fits into about 3 ms. Finish does all of it at once: only where something is missing.
internal sealed class Builder
{
    private const double FrameMs = 3;
    private const int Below = 9, Above = 2;

    private sealed class Job
    {
        public Floor Floor;
        public RoomDefinition Room;
        public Task<Made> Picture;
    }

    // what the thread hands back
    // (Stone: the bare floor; Whole: the floor with all the squares it can have; Garden: with what grows there)
    private sealed record Made(TowerView.Level Level, StoreyDraw.Drawn Drawn, uint[] Stone, uint[] Garden, uint[] Whole);

    private readonly Tower _tower;
    private readonly uint[] _world;
    private readonly List<Job> _jobs = new();
    private readonly List<int> _wanted = new();
    private readonly HashSet<int> _rooms = new();   // floors whose room the game has now
    private int _around = -1;
    private bool _all;
    private long _notBefore;
    private int _failures;
#if LAB
    internal static volatile bool LabFails;   // HB_FAIL=frame: from then on no picture can be made
#endif

    public Builder(Tower tower)
    {
        _tower = tower;
        _world = tower.Scene.Land.LightMips[0];
    }

    /// For the tests: floors made, the longest time a frame had to spend on it, how often something had to be made at once.
    public int Count { get; private set; }
    public double WorstMs { get; private set; }
    public int AtOnce { get; private set; }
    public Dictionary<string, double> Worst { get; } = new();   // by step

    private T Timed<T>(string step, Func<T> work)
    {
        long start = Stopwatch.GetTimestamp();
        var result = work();
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Worst[step] = Count > 3 ? Math.Max(Worst.GetValueOrDefault(step), ms) : 0;   // (the first ones wake the code up)
        return result;
    }

    /// How much of what was asked for is there: 0 to 1.
    public float Progress
    {
        get
        {
            int missing = _wanted.Count(f => _tower.Known(f) is not { HasPicture: true });
            return _wanted.Count == 0 ? 1 : 1 - missing / (float)_wanted.Count;
        }
    }

    /// Deep down only these floors are drawn: two of every five show the whole outline of the tower.
    public static bool IsSample(int floor) => floor % 5 < 2;

    /// He is on this floor (or on his way to it, from alsoFrom): what is near is made next, what is far is forgotten.
    public void Around(int floor, int alsoFrom = -1)
    {
        _around = floor;
        int low = floor - Below;
        int high = Math.Min(_tower.Top, Math.Max(floor + Above, alsoFrom));
        _wanted.Clear();
        for (int f = 0; f <= _tower.Top; f++)
        {
            bool near = f >= low && f <= high;
            bool sample = f > 0 && f < low && IsSample(f);
            if (_all || near || sample)
            {
                _wanted.Add(f);
            }
            else
            {
                Forget(f);
            }
        }
        // the next floor up first, then what lies under him
        _wanted.Sort((a, b) => Order(a).CompareTo(Order(b)));
        int Order(int f) => f > floor ? (f - floor) * 2 - 1 : (floor - f) * 2;
    }

    /// All hundred pictures, for the great fall. Progress says how far it is; about 100 frames in all.
    public void WantAll()
    {
        _all = true;
        Around(Math.Max(0, _around));
    }

    /// Only what is near again.
    public void WantNear()
    {
        _all = false;
        Around(Math.Max(0, _around));
    }

    /// The game's own room of this floor is made (he is on it, or it is the next one).
    public bool HasRoom(int number) => _rooms.Contains(number);

    /// Each frame.
    public void Work()
    {
        long start = Stopwatch.GetTimestamp();
        double Ms() => Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        for (int i = 0; i < _jobs.Count && Ms() < FrameMs; i++)
        {
            if (_jobs[i].Picture.IsCompleted)
            {
                var job = _jobs[i];
                _jobs.RemoveAt(i--);
                if (job.Picture.IsFaulted)
                {
                    Failed(job);
                    continue;
                }
                Timed("take", () => { Take(job); return 0; });
            }
        }
        foreach (int f in _wanted)
        {
            if (Ms() > FrameMs)
            {
                break;
            }
            var floor = _tower.Known(f);
            if (floor == null)
            {
                if (!_tower.Plans.IsReady(f) || f > 0 && !_tower.Plans.IsReady(f - 1))
                {
                    continue;   // (it is still being thought out)
                }
                floor = Timed("plan", () => _tower[f]);
            }
            if (!floor.HasPicture)
            {
                if (_jobs.Count < (_all ? 3 : 1) && start >= _notBefore && !_jobs.Exists(j => j.Floor == floor))
                {
                    _jobs.Add(Timed("begin", () => Begin(floor)));
                }
            }
            else if (Math.Abs(f - _around) <= 1 && !_rooms.Contains(f))
            {
                Timed("room", () => { SetRoom(floor); return 0; });
            }
        }
        WorstMs = Math.Max(WorstMs, Ms());
    }

    /// All of this floor now, whatever it takes. room: also for the game, not only for the view.
    public void Finish(Floor floor, bool room = false)
    {
        if (!floor.HasPicture)
        {
            AtOnce++;
            var job = _jobs.Find(j => j.Floor == floor);
            if (job != null)
            {
                _jobs.Remove(job);
            }
            if (job != null)
            {
                try
                {
                    Take(job);
                }
                catch (Exception)
                {
                    Failed(job);
                }
            }
            if (!floor.HasPicture)
            {
                Take(Begin(floor));
            }
        }
        if (room && !_rooms.Contains(floor.Number))
        {
            SetRoom(floor);
        }
    }

    // a picture that could not be made (not enough memory, for example): it is tried again a second later
    private void Failed(Job job)
    {
        _notBefore = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
        if (_failures++ % 60 == 0)
        {
            Tower.Say($"floor {job.Floor.Number}: its picture failed, it is made again: {job.Picture.Exception?.GetBaseException()}");
        }
    }

    // the game's part: what is in the room, drawn by the game's own code
    private Job Begin(Floor floor)
    {
        if (floor.Number == 0)
        {
            return new Job { Floor = floor, Room = Yard.Room(), Picture = Task.FromResult(new Made(Scene.Air, null, null, null, null)) };
        }
        var storey = floor.Storey;
        storey.AsAtFirst();   // (squares that fell on an earlier visit are back)
        var room = StoreyDraw.Define(storey);
        int number = floor.Number;
        if (storey.HasUp && number < _tower.Top)
        {
            room.SetStairDestination(0, Rooms.Of(number + 1));
        }
        if (storey.HasDown)
        {
            room.SetStairDestination(storey.HasUp ? 1 : 0, Rooms.Of(number - 1));
        }
        room.HoleDestination = Rooms.Of(number - 1);
        Parts.Each("Define", part => part.Define(floor, room));
        var drawn = StoreyDraw.Read(storey, room);
        _tower.Part<Loot>().Seen(floor, drawn.Tiles);
        bool open = floor.Record.Open || floor.IsGarden;
        return new Job { Floor = floor, Room = room, Picture = Task.Run(() => Picture(storey, drawn, open)) };
    }

    // pure: on a thread of its own
    private Made Picture(Storey storey, StoreyDraw.Drawn drawn, bool open)
    {
#if LAB
        if (LabFails)
        {
            throw new OutOfMemoryException("the lab wants it");
        }
#endif
        bool platform = Platform.IsOne(storey);
        bool garden = !platform || open;
        var px = StoreyDraw.Picture(storey, drawn, _world, garden);
        var level = TowerView.Make(px, storey.M, StoreyDraw.Ours(storey));
        level.Bays = storey.Well.Bays;
        if (!platform)
        {
            return new Made(level, drawn, null, null, null);
        }
        if (storey.Loose.Count > 0)
        {
            // a room whose squares come and go: nothing grows here
            var all = (byte[])storey.M.Clone();
            foreach (var (x, y) in storey.Gaps)
            {
                foreach (int t in storey.TilesOf(x, y))
                {
                    all[t] = Storey.Floor;
                }
            }
            return new Made(level, drawn, px, px, storey.Gaps.Count == 0 ? (uint[])px.Clone() : StoreyDraw.Picture(storey, drawn, _world, false, all));
        }
        var stone = garden ? StoreyDraw.Picture(storey, drawn, _world, false) : (uint[])px.Clone();
        var grown = garden ? (uint[])px.Clone() : StoreyDraw.Picture(storey, drawn, _world, true);
        return new Made(level, drawn, stone, grown, stone);
    }

    private void Take(Job job)
    {
        var made = job.Picture.GetAwaiter().GetResult();
        var floor = job.Floor;
        floor.Definition = job.Room;
        floor.Built(made.Level, made.Drawn?.Kinds ?? new byte[4096]);
        if (made.Stone != null)
        {
            floor.Platform = new Platform(floor, made.Drawn, made.Stone, made.Garden, made.Whole, _world);
        }
        floor.Restand();
        Count++;
    }

    // the room and what each of its tiles is for Link
    private void SetRoom(Floor floor)
    {
        var room = Game.World.Rooms[floor.Room];
        room.Set(floor.Definition);
        room.ForgetState();
        for (int tile = 0; tile < 4096; tile++)
        {
            Game.World.Tiles.SetInRoom(floor.Room, tile & 63, tile >> 6, floor.KindFor(tile));
        }
        foreach (var (tile, behavior) in floor.Changed)
        {
            Game.World.Tiles.SetInRoom(floor.Room, tile & 63, tile >> 6, behavior ?? floor.KindFor(tile));
        }
        _rooms.Add(floor.Number);
    }

    /// The rooms once more, before the next one is entered (a save state was loaded).
    public void RoomsAgain()
    {
        foreach (int f in _rooms)
        {
            Game.World.Rooms[Rooms.Of(f)].ForgetState();
        }
    }

    /// A look at a floor's picture for the map: a quarter as wide and high. Made for the look alone, it does not stay.
    public uint[] Glance(Floor floor)
    {
        bool had = floor.HasPicture;
        var px = floor.Level?.Px;
        if (px == null)
        {
            return null;
        }
        var small = new uint[128 * 128];
        for (int i = 0; i < small.Length; i++)
        {
            uint r = 0, g = 0, b = 0, n = 0;
            for (int k = 0; k < 16; k++)
            {
                uint c = px[(i / 128 * 4 + k / 4) * 512 + i % 128 * 4 + k % 4];
                if (c >> 24 != 0)
                {
                    (r, g, b, n) = (r + (c & 255), g + (c >> 8 & 255), b + (c >> 16 & 255), n + 1);
                }
            }
            small[i] = n < 8 ? 0 : 0xFF000000 | b / n << 16 | g / n << 8 | r / n;
        }
        if (!had && !_rooms.Contains(floor.Number))
        {
            Forget(floor.Number);
        }
        return small;
    }

    private void Forget(int number)
    {
        if (_tower.Known(number) is { HasPicture: true } floor && floor != _tower.Shown)
        {
            floor.ForgetPicture();
        }
        if (_rooms.Contains(number) && _tower.Shown?.Number != number)
        {
            Unset(number);
            _rooms.Remove(number);
        }
    }

    /// This floor is another one from now on: nothing of the old one stays (Tower.Rebuild).
    internal void Drop(int number)
    {
        _jobs.RemoveAll(job => job.Floor.Number == number);
        _tower.Known(number)?.ForgetPicture();
        if (_rooms.Remove(number))
        {
            Unset(number);
        }
    }

    private static void Unset(int number)
    {
        var id = Rooms.Of(number);
        Game.World.Rooms[id].Reset();
        for (int tile = 0; tile < 4096; tile++)
        {
            Game.World.Tiles.SetInRoom(id, tile & 63, tile >> 6, null);
        }
    }

    /// Nothing of the tower is left in the game's rooms. The one he may still stand in goes last of all.
    public void Clear()
    {
        foreach (var job in _jobs)
        {
            try
            {
                job.Picture.Wait();
            }
            catch (Exception)
            {
                // (it failed: then there is nothing of it to wait for)
            }
        }
        _jobs.Clear();
        foreach (int number in _rooms)
        {
            Unset(number);
        }
        _rooms.Clear();
    }
}
