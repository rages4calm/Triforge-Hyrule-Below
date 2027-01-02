using Triforge.Api;

namespace HyruleBelow;

/// Block 4: a bell at the edge calls a cloud. It comes sailing, lies at the dock for a moment and carries him over the
/// open sky to the other dock. What carries him are the tiles under it, lent for as long as it is there: he may walk about
/// on it, and who walks off it falls. On the 7th floor clouds lie as a bridge, and the bell sends them away with everybody on them.
/// On the riddle's floor one cloud serves five docks, and every bell's colour says to which flag it goes.
internal sealed class Ferry : Part
{
    private enum Doing { Away, Comes, Waits, Rides, Lies, Goes }

    /// One cloud, or a bridge of them.
    private sealed class Cloud
    {
        public Skyway Way;
        public Doing Doing;
        public int Age;
        public int End;               // the dock it lies at or goes to: 0 From, 1 To
        public float X, Y;            // its middle now, and where it will be in the next frame
        public float NextX, NextY;
        public float FromX, FromY;    // it comes from there
        public float Grown;           // 0 nothing ... 1 all of it
        public int On, Off;           // how long he has stood well on it, how long he has not been on it (several players: one of them, nobody)
        public bool All;              // everybody who stands is on it
        public bool Left;             // he has stepped off since it landed
        public int Turn;              // its own beat
        public Dock Dock => End == 0 ? Way.From : Way.To;
        public bool Carries => Way.Stands ? Doing is Doing.Lies : Doing is Doing.Waits or Doing.Rides or Doing.Lies || Doing == Doing.Comes && Age > ComesFor - 10 || Doing == Doing.Goes && Age < 14;
    }

    private sealed class Wisp { public float X, Y, R, DX, DY; public int Age, Lasts; public float Storm; }

    private const int PatientFor = 240;
    private const int ComesFor = 56, WaitsFor = 130, StaysFor = 110, GoesFor = 50;
    private const int BridgeAway = 300, BridgeGrows = 46, BridgeGoes = 34;
    private const float Wide = 31, High = 21;   // a cloud's half axes, for feet

    // the puffs of one cloud: flat on top, where one stands, and full at its lower edge
    private static readonly (float X, float Y, float R, float High)[] s_puffs =
    [
        (-9, -9, 13, 0), (9, -10, 13, 0), (0, -4, 17, 1), (-20, -3, 13, 1), (20, -4, 13, 1), (0, 4, 17, 3), (-14, 5, 14, 3), (15, 5, 14, 3),
        (-28, 4, 8.5f, 4), (29, 3, 9, 4), (-20, 12, 8.5f, 6), (-7, 13, 10.5f, 7), (8, 13, 11, 7), (21, 12, 8, 6),
    ];

    private static readonly (float X, float Y, float R, float High)[] s_thunder =
    [
        (-9, -4, 7, 0), (-1, -8, 8, 0), (8, -5, 7.5f, 0), (-15, 2, 5.5f, 2), (15, 1, 6, 2), (-8, 3, 7, 3), (1, 1, 8.5f, 3), (9, 4, 6.5f, 4), (-2, 7, 6, 5), (-12, 7, 4, 5), (13, 7, 4, 5),
    ];

    private readonly List<Cloud> _clouds = new();
    private readonly List<Wisp> _wisps = new();
    private readonly Dictionary<Bell, int> _swings = new();      // how long a bell still swings
    private readonly Dictionary<(int, int), int> _struck = new();   // thunderclouds that are gone, by way and number: until this frame
    private static readonly PropertyKey<bool> s_guest = new("HyruleBelow.CloudGuest");
    private static readonly HashSet<int> s_lent = new();
    private readonly HashSet<int> _wanted = new();
    private Floor _floor;
    private readonly bool[] _swung = new bool[Crew.Most];
    private int _guestsCame, _guestsLeave, _here;

    private static bool Is(Floor floor) => floor.Storey is { Trick: Trick.Cloud, Bells.Count: > 0 };

    /// A cloud lies under this place now (room pixels), so nobody falls there.
    public static bool Carries(int x, int y) => s_lent.Contains((y >> 3) * 64 + (x >> 3));

    public override void Begin(bool resumed) => Forget();

    public override void End()
    {
        Forget();
        Tower.View?.Cumuli.Clear();
    }

    private void Forget()
    {
        _clouds.Clear();
        _wisps.Clear();
        _swings.Clear();
        _quiet = 0;
        _struck.Clear();
        s_lent.Clear();
        _floor = null;
        Array.Clear(_swung);
        _guestsCame = _here = 0;
    }

    // ---- a visit

    // who comes over the bridge of clouds: three of the block's walkers stand on it from the beginning
    public override void Plan(Floor floor)
    {
        if (!Is(floor) || floor.Storey.Skyways.Find(w => w.Stands) is not { } bridge)
        {
            return;
        }
        var r = floor.Random("bridge");
        var kinds = Bestiary.Kinds.Where(k => k.CanFall && k.Role is FoeRole.Small or FoeRole.Soldier && k.Blocks.Contains(floor.Block) && k.Room < 2).ToList();
        if (kinds.Count == 0)
        {
            return;
        }
        var kind = r.Of(kinds);
        for (int k = 0; k < 3; k++)
        {
            var (x, y) = bridge.Path[(int)((bridge.Path.Count - 1) * (.3f + .2f * k))];
            floor.Plan.Foes.Add(new PlannedFoe { Kind = (int)kind.Id, X = (int)x - 8, Y = (int)y - 8 });
        }
    }

    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        _floor = floor;
        foreach (var bell in floor.Storey.Bells)
        {
            for (int k = 0; k < 4; k++)
            {
                floor.Tile((bell.Y + k / 2) * 64 + bell.X + k % 2, TileBehavior.Solid);
            }
        }
        foreach (var way in floor.Storey.Skyways.Where(w => w.Stands))
        {
            _clouds.Add(new Cloud { Way = way, Doing = Doing.Lies, Grown = 1 });
        }
        if (floor.Storey.IsRiddle)
        {
            floor.Plan.Count = floor.Storey.Lights.Count;
            floor.Plan.Done = Fetched(floor);
        }
    }

    public override void Ready(Floor floor)
    {
        if (_floor == floor)
        {
            Lend();   // (before the foes come: some stand on the bridge)
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_floor != floor && Is(floor))
        {
            // (the mod was loaded anew in the middle of a visit: nobody has drawn the room again)
            Drawn(floor);
            for (int t = 0; t < 4096; t++)
            {
                if (floor.Storey.M[t] is Storey.Air or Storey.Pit)
                {
                    Machine.SetTileKind(t, (byte)TileBehavior.Pit);
                }
            }
            Lend();
        }
        if (_floor != floor || floor.Record.Open)
        {
            return;
        }
        string note = floor.Kind == FloorKind.Captain ? "cloud.ghosts" : floor.Storey.IsRiddle ? "cloud.riddle" : floor.Storey.Skyways.Exists(w => w.Stands) ? "cloud.bridge" : "cloud.told";
        if (Tower.Climb.Notes.TryAdd(note, 1))
        {
            Tower.Announce(note switch
            {
                "cloud.ghosts" => "The night shift cannot stand that bell. Do not ring it.",
                "cloud.riddle" => "Five flags, one cloud. The bell's colour is its aim.",
                "cloud.bridge" => "That bridge is only weather. You may ring for less of it.",
                _ => "Transfer to the next cloud: please ring the bell.",
            });
        }
    }

    private static int Fetched(Floor floor) => System.Numerics.BitOperations.PopCount((uint)floor.Record.Notes.GetValueOrDefault("cloud.lights"));

    public override void Frame(Floor floor)
    {
        if (_floor != floor)
        {
            return;
        }
        _here++;
        Crew.Each(Strike, floor);
        if (floor.Kind == FloorKind.Captain)
        {
            Ghosts(floor);
        }
        Back(floor);
        for (int k = _clouds.Count - 1; k >= 0; k--)
        {
            var cloud = _clouds[k];
            (cloud.X, cloud.Y) = (cloud.NextX, cloud.NextY);
            cloud.Age++;
            cloud.Turn++;
            if (cloud.Way.Stands)
            {
                Stand(cloud);
            }
            else
            {
                Sail(floor, cloud);
            }
            if (cloud.Doing == Doing.Away)
            {
                _clouds.RemoveAt(k);
            }
        }
        Crew.Each(Thunder, floor);
        Lend();
        Crew.Each(Fetch, floor);
        Guests(floor);
    }

    // ---- the bells

    private void Strike(Floor floor)
    {
        bool swing = Game.Link.IsSwingingSword || (Tower.Pressed & Buttons.A) != 0;
        ref bool swung = ref _swung[Crew.Now];
        if (!swing)
        {
            swung = false;
            return;
        }
        if (swung)
        {
            return;
        }
        foreach (var bell in floor.Storey.Bells)
        {
            if (Reaches(floor, bell.X * 8 + 8, bell.Y * 8 + 4))
            {
                swung = true;
                _swings[bell] = 60;
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                Game.Sound.PlayEffect(SoundEffect.Tink);
                Call(floor, bell);
                return;
            }
        }
    }

    // his sword gets there (a place in room pixels)
    private static bool Reaches(Floor floor, float x, float y)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = x - lx - 8, dy = y - ly - 14;
        if (Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion)
        {
            return dx * dx + dy * dy < 36 * 36;
        }
        return Game.Link.Facing switch
        {
            Facing.Up => dy is < 2 and > -34 && Math.Abs(dx) < 17,
            Facing.Down => dy is > -2 and < 34 && Math.Abs(dx) < 17,
            Facing.Left => dx is < 2 and > -34 && Math.Abs(dy) < 17,
            _ => dx is > -2 and < 34 && Math.Abs(dy) < 17,
        };
    }

    private void Call(Floor floor, Bell bell)
    {
        if (bell.Way < 0)
        {
            Scatter(bell.X * 8 + 8, bell.Y * 8 - 4, 12, 0);
            _quiet = _quiet > 0 ? _quiet : QuietFor + QuietNot;
            return;
        }
        var way = floor.Storey.Skyways[bell.Way];
        if (way.Stands)
        {
            // the bridge: away with it, or here again
            if (_clouds.Find(c => c.Way == way) is { } bridge)
            {
                if (bridge.Doing == Doing.Lies)
                {
                    Now(bridge, Doing.Goes);
                    Game.Sound.PlayEffect(SoundEffect.Swish);
                }
                else if (bridge.Doing == Doing.Goes && bridge.Age > BridgeGoes)
                {
                    Now(bridge, Doing.Comes);
                }
            }
            return;
        }
        var dock = bell.End == 0 ? way.From : way.To;
        foreach (var old in _clouds)
        {
            if (old.Doing is Doing.Goes or Doing.Away || old.Way != way && !floor.Storey.IsRiddle)
            {
                continue;
            }
            if (old.Doing == Doing.Rides)
            {
                return;   // (it is on its way with him)
            }
            if ((old.Dock.X, old.Dock.Y) == (dock.X, dock.Y))
            {
                // it is here already: this is where it goes now, and at once if he stands on it
                (old.Way, old.End, old.Left) = (way, bell.End, false);
                if (old.Doing != Doing.Comes)
                {
                    Now(old, Doing.Waits);
                    old.On = Math.Max(old.On, 12);
                }
                return;
            }
            Now(old, Doing.Goes);
        }
        var cloud = new Cloud { Way = way, End = bell.End, Doing = Doing.Comes };
        var (x, y) = dock.Rest;
        var (ox, oy) = dock.Out;
        // out of the open sky, a little from the side
        float side = (bell.X + bell.Y & 1) == 0 ? 1 : -1;
        (cloud.FromX, cloud.FromY) = (x + ox * 100 + oy * 46 * side, y + oy * 84 + ox * 46 * side);
        (cloud.X, cloud.Y) = (cloud.NextX, cloud.NextY) = (cloud.FromX, cloud.FromY);
        _clouds.Add(cloud);
    }

    private static void Now(Cloud cloud, Doing doing)
    {
        cloud.Doing = doing;
        cloud.Age = 0;
        cloud.On = cloud.Off = 0;
    }

    // ---- the captain's floor: ghosts cannot stand a bell. They hang still for a moment, and then not again for a while.

    private const int QuietFor = 130, QuietNot = 170;
    private int _quiet;

    private void Ghosts(Floor floor)
    {
        _quiet = Math.Max(0, _quiet - 1);
        foreach (var ghost in Game.Actors.Sprites.Where(Captain.Is))
        {
            int x = ghost.X - floor.ToWorldX(0) + 8, y = ghost.Y - floor.ToWorldY(0) + 12;
            if (_quiet > QuietNot)
            {
                (ghost.AiState, ghost.Timer) = (0, 24);
                ghost.VelocityX = ghost.VelocityY = 0;
                if ((_here + ghost.Slot * 5) % 13 == 0)
                {
                    float way = _here * .7f;
                    _wisps.Add(new Wisp { X = x + 11 * MathF.Cos(way), Y = y - 16 + 7 * MathF.Sin(way), R = 3.6f, DY = -.18f, Lasts = 30 });
                }
            }
        }
    }

    // a ghost far out over the sky cannot be reached: it drifts back to him
    private void Back(Floor floor)
    {
        if ((_here & 1) != 0)
        {
            return;
        }
        foreach (var ghost in Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.GameType == SpriteId.Poe && s.State == SpriteState.Active))
        {
            int x = ghost.X - floor.ToWorldX(0), y = ghost.Y - floor.ToWorldY(0);
            var (lx, ly) = floor.NearestLink(x, y);
            int dx = lx - x, dy = ly - y;
            if (Math.Abs(dx) + Math.Abs(dy) > 60 && ((x | y) is < 0 or > 511 || floor.Storey.At(x + 8 >> 3, y + 12 >> 3) is Storey.Air or Storey.Pit))
            {
                ghost.X += Math.Abs(dx) > 12 ? Math.Sign(dx) : 0;
                ghost.Y += Math.Abs(dy) > 12 ? Math.Sign(dy) : 0;
            }
        }
    }

    // ---- a cloud that sails

    // how far the one Game.Link is now stands from its middle: under 1 he is on it
    private static float Far(Floor floor, Cloud cloud)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = (lx + 8 - cloud.X) / Wide, dy = (ly + 16 - cloud.Y) / High;
        return dx * dx + dy * dy;
    }

    private void Sail(Floor floor, Cloud cloud)
    {
        bool on = cloud.Carries && Crew.Is(static (f, c) => Far(f, c) < 1, floor, cloud), well = cloud.Carries && Crew.Is(static (f, c) => Far(f, c) < .62f, floor, cloud);
        cloud.All = !Crew.IsMany || Crew.AllAre(() => Far(floor, cloud) < .8f);
        cloud.On = well ? cloud.On + 1 : 0;
        cloud.Off = on ? 0 : cloud.Off + 1;
        var (rx, ry) = cloud.Dock.Rest;
        switch (cloud.Doing)
        {
            case Doing.Comes:
            {
                float t = Math.Min(1, cloud.Age / (float)ComesFor), k = 1 - (1 - t) * (1 - t) * (1 - t);
                cloud.Grown = Scene.Smooth(t * 1.6f);
                (cloud.NextX, cloud.NextY) = (cloud.FromX + (rx - cloud.FromX) * k, cloud.FromY + (ry - cloud.FromY) * k);
                if (cloud.Age % 7 == 3)
                {
                    Leave(cloud, .5f);
                }
                if (cloud.Age >= ComesFor)
                {
                    (cloud.NextX, cloud.NextY) = (rx, ry);
                    Now(cloud, Doing.Waits);
                }
                break;
            }
            case Doing.Waits:
                if (cloud.On > 22 && (cloud.All || cloud.On > PatientFor))   // (it waits for the others, but not for ever)
                {
                    Now(cloud, Doing.Rides);
                    cloud.End = 1 - cloud.End;
                    Game.Sound.PlayEffect(SoundEffect.Swish);
                    Invite(floor, cloud);
                }
                else if (cloud.Age > WaitsFor && cloud.Off > 30)
                {
                    Now(cloud, Doing.Goes);
                }
                break;
            case Doing.Rides:
                Ride(cloud);
                if (cloud.Off > 6)
                {
                    Now(cloud, Doing.Goes);   // (he has walked off it)
                }
                break;
            case Doing.Lies:
                cloud.Left |= cloud.Off > 12;
                if (cloud.Left && cloud.On > 22 && !floor.Storey.IsRiddle)
                {
                    cloud.Left = false;
                    Now(cloud, Doing.Waits);   // (he steps on again: back it goes)
                    cloud.On = 22;
                }
                else if (cloud.Off > StaysFor)
                {
                    Now(cloud, Doing.Goes);
                }
                break;
            case Doing.Goes:
                cloud.Grown = 1 - Scene.Smooth((cloud.Age - 8) / (float)(GoesFor - 8));
                cloud.NextX += cloud.Dock.Out.X * .02f * cloud.Age;
                cloud.NextY += cloud.Dock.Out.Y * .02f * cloud.Age - .012f * cloud.Age;
                if (cloud.Age < 10 && on)
                {
                    Now(cloud, Doing.Waits);   // (he has just made it)
                    cloud.Grown = 1;
                }
                else if (cloud.Age >= GoesFor)
                {
                    cloud.Doing = Doing.Away;
                }
                break;
        }
        // everybody on it goes along; what he goes in this frame, he does in the game's next one
        int mx = (int)MathF.Round(cloud.NextX) - (int)MathF.Round(cloud.X), my = (int)MathF.Round(cloud.NextY) - (int)MathF.Round(cloud.Y);
        if (cloud.Doing == Doing.Rides && (mx, my) != (0, 0))
        {
            if (on)
            {
                Crew.Each(_ =>
                {
                    if (!Crew.IsMany || Far(floor, cloud) < 1)
                    {
                        Game.Memory.drag_player_x = (ushort)(short)mx;
                        Game.Memory.drag_player_y = (ushort)(short)my;
                    }
                });
            }
            foreach (var foe in Walkers())
            {
                float fx = (foe.X - floor.ToWorldX(0) + 8 - cloud.X) / Wide, fy = (foe.Y - floor.ToWorldY(0) + 10 - cloud.Y) / High;
                if (fx * fx + fy * fy < 1.1f)
                {
                    foe.X += mx;
                    foe.Y += my;
                }
            }
        }
    }

    private static IEnumerable<Sprite> Walkers() => Game.Actors.Sprites.Where(s => s.Kind == ActorKind.Enemy && s.ModType == null && s.State is SpriteState.Active or SpriteState.Stunned && Bestiary.Of(s.GameType) is { CanFall: true });

    /// How many frames a ride takes.
    private static int Lasts(Skyway way) => way.Path.Count < 330 ? Math.Clamp((int)(way.Path.Count / 1.05f), 130, 290) : (int)(way.Path.Count / 1.45f);

    private void Ride(Cloud cloud)
    {
        const float ramp = .2f;
        float t = Math.Min(1, cloud.Age / (float)Lasts(cloud.Way)), k = t < ramp ? t * t / (2 * ramp * (1 - ramp)) : t > 1 - ramp ? 1 - (1 - t) * (1 - t) / (2 * ramp * (1 - ramp)) : (t - ramp / 2) / (1 - ramp);
        var path = cloud.Way.Path;
        float at = (cloud.End == 1 ? k : 1 - k) * (path.Count - 1);
        int i = Math.Clamp((int)at, 0, path.Count - 2);
        float part = at - i;
        (cloud.NextX, cloud.NextY) = (path[i].X + (path[i + 1].X - path[i].X) * part, path[i].Y + (path[i + 1].Y - path[i].Y) * part);
        if (cloud.Age % 9 == 4)
        {
            Leave(cloud, .75f);
        }
        if (t >= 1)
        {
            (cloud.NextX, cloud.NextY) = cloud.Dock.Rest;
            cloud.Left = false;
            Now(cloud, Doing.Lies);
        }
    }

    // a wisp stays behind
    private void Leave(Cloud cloud, float size)
    {
        int n = cloud.Turn * 7919 + (int)cloud.X;
        float away = (n % 100 / 100f - .5f) * 40;
        _wisps.Add(new Wisp { X = cloud.X + away, Y = cloud.Y + 8 + n % 9 - 4, R = (6 + n % 5) * size, DX = 0, DY = -.05f, Lasts = 70 });
    }

    // ---- a bridge of clouds

    private void Stand(Cloud cloud)
    {
        switch (cloud.Doing)
        {
            case Doing.Goes:
                cloud.Grown = Math.Max(0, 1 - cloud.Age / (float)BridgeGoes);
                if (cloud.Age > BridgeAway)
                {
                    Now(cloud, Doing.Comes);
                }
                break;
            case Doing.Comes:
                cloud.Grown = Math.Min(1, cloud.Age / (float)BridgeGrows);
                if (cloud.Age >= BridgeGrows)
                {
                    Now(cloud, Doing.Lies);
                }
                break;
            default:
                cloud.Grown = 1;
                break;
        }
    }

    // ---- what carries

    // the tiles under all clouds are floor, for him and for everybody; the ones they have left are air again
    private void Lend()
    {
        _wanted.Clear();
        foreach (var cloud in _clouds)
        {
            if (!cloud.Carries)
            {
                continue;
            }
            if (cloud.Way.Stands)
            {
                for (int k = 0; k < cloud.Way.Path.Count; k += 6)
                {
                    Lend(cloud.Way.Path[k].X, cloud.Way.Path[k].Y, 22, 20);
                }
                continue;
            }
            Lend(cloud.NextX, cloud.NextY, Wide + 1, High + 2);
            var dock = cloud.Dock;
            if (cloud.Doing is not Doing.Rides)
            {
                // from the planks onto it without a gap: their whole width and a tile more, or the corners of the hole pull him in
                for (int deep = 1; deep <= 4; deep++)
                {
                    for (int along = -2; along < 4; along++)
                    {
                        Want(dock.Way switch { 1 => dock.X + 1 + deep, 3 => dock.X - deep, _ => dock.X + along }, dock.Way switch { 2 => dock.Y + 1 + deep, 0 => dock.Y - deep, _ => dock.Y + along });
                    }
                }
            }
            Crew.Each(LendUnder, cloud);
        }
        foreach (int tile in s_lent)
        {
            if (!_wanted.Contains(tile))
            {
                Machine.SetTileKind(tile, (byte)TileBehavior.Pit);
            }
        }
        foreach (int tile in _wanted)
        {
            Machine.SetTileKind(tile, (byte)TileBehavior.Floor);
        }
        s_lent.Clear();
        s_lent.UnionWith(_wanted);
    }

    // just where he stands it is exact: his middle is on it, or it is not
    private void LendUnder(Cloud cloud)
    {
        var (lx, ly) = _floor.LinkAt;
        lx += (short)Game.Memory.drag_player_x;
        ly += (short)Game.Memory.drag_player_y;
        float dx = (lx + 8 - cloud.NextX) / Wide, dy = (ly + 16 - cloud.NextY) / High;
        if (dx * dx + dy * dy < 1.1f)
        {
            for (int y = ly + 6 >> 3; y <= ly + 25 >> 3; y++)
            {
                for (int x = lx - 2 >> 3; x <= lx + 17 >> 3; x++)
                {
                    Want(x, y);
                }
            }
        }
    }

    private void Lend(float x, float y, float wide, float high)
    {
        for (int j = (int)(y - high) >> 3; j <= (int)(y + high) >> 3; j++)
        {
            for (int i = (int)(x - wide) >> 3; i <= (int)(x + wide) >> 3; i++)
            {
                float dx = (i * 8 + 4 - x) / wide, dy = (j * 8 + 4 - y) / high;
                if (dx * dx + dy * dy < 1)
                {
                    Want(i, j);
                }
            }
        }
    }

    private void Want(int x, int y)
    {
        if ((uint)x < 64 && (uint)y < 64 && _floor.Storey.At(x, y) is Storey.Air or Storey.Pit)
        {
            _wanted.Add(y * 64 + x);
        }
    }

    // ---- small thunderclouds cross the long way: he steps aside, or strikes them

    private static (float X, float Y) StormAt(Skyway way, int k)
    {
        var (at, turn) = way.Storms[k];
        int i = Math.Clamp((int)(at * (way.Path.Count - 1)), 4, way.Path.Count - 5);
        var (x, y) = way.Path[i];
        float dx = way.Path[i + 4].X - way.Path[i - 4].X, dy = way.Path[i + 4].Y - way.Path[i - 4].Y, length = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        float far = 44 * MathF.Sin((Tower.Frame + turn) * MathF.Tau / 190);
        return (x - dy / length * far, y + dx / length * far);
    }

    private void Thunder(Floor floor)
    {
        bool swings = Game.Link.IsSwingingSword;
        var (lx, ly) = floor.LinkAt;
        for (int w = 0; w < floor.Storey.Skyways.Count; w++)
        {
            var way = floor.Storey.Skyways[w];
            for (int k = 0; k < way.Storms.Count; k++)
            {
                if (_struck.GetValueOrDefault((w, k)) > _here)
                {
                    continue;
                }
                var (x, y) = StormAt(way, k);
                float dx = lx + 8 - x, dy = ly + 14 - y;
                bool cut = swings && dx * dx + dy * dy < 40 * 40 && Reaches(floor, x, y);
                bool hit = dx * dx + dy * dy < 17 * 17;
                if (!cut && !hit)
                {
                    continue;
                }
                _struck[(w, k)] = _here + 900;
                Scatter(x, y, 10, 1);
                Game.Sound.PlayEffect(cut ? SoundEffect.Poof : SoundEffect.Thunder);
                if (!cut)
                {
                    Game.Link.Damage(Blows.AgainstLink(floor.Number, false));
                }
            }
        }
    }

    private void Scatter(float x, float y, int count, float storm)
    {
        for (int k = 0; k < count; k++)
        {
            float way = k * MathF.Tau / count + .4f, speed = .45f + k % 3 * .22f;
            _wisps.Add(new Wisp { X = x + 5 * MathF.Cos(way), Y = y + 4 * MathF.Sin(way), R = 6.5f - k % 3, DX = speed * MathF.Cos(way), DY = speed * MathF.Sin(way), Lasts = 34 + k % 4 * 5, Storm = storm });
        }
    }

    // ---- company on the way: from the 3rd floor of the block on bats come along

    private void Invite(Floor floor, Cloud cloud)
    {
        if (floor.Step is not (3 or 9) || _guestsCame >= 4 || floor.Record.Open && _guestsCame >= 2 || Game.Actors.Sprites.Count(s => s.Exists && s.Kind == ActorKind.Enemy) > 9)
        {
            return;
        }
        for (int k = 0; k < 2; k++)
        {
            _guestsCame++;
            var (x, y) = cloud.Way.Path[cloud.Way.Path.Count / 2];
            x = Math.Clamp(x + (k == 0 ? -84 : 84), 24, 480);
            y = Math.Clamp(y + (k == 0 ? 50 : -30), 60, 470);
            var bat = Game.Sprites[SpriteId.Keese].Spawn(floor.ToWorldX((int)x), floor.ToWorldY((int)y), body =>
            {
                Blows.Give(body, 1, floor.Number);
                body.Properties.Set(s_guest, true);
            });
            if (bat != null)
            {
                // up at once and at him
                Crew.By(bat.X, bat.Y, () => Wake(bat));
                bat.Properties.Set(s_guest, true);
                _guestsLeave = _here + Lasts(cloud.Way) + 420;
            }
        }
    }

    private static void Wake(Sprite bat)
    {
        var m = Game.Memory;
        double way = Math.Atan2(Game.Link.X - bat.X, bat.Y - Game.Link.Y - 8);   // (the game's own sixteen ways, from up round to the right)
        m.Set_sprite_A(bat.Slot, (byte)((int)Math.Round(way * 8 / Math.PI) & 15));
        m.Set_sprite_B(bat.Slot, 64);
        m.Set_sprite_ai_state(bat.Slot, 1);
        m.Set_sprite_delay_main(bat.Slot, 64);
    }

    // they come back to him again and again, and in the end they lose interest: nobody has to hunt one over the open sky
    private void Guests(Floor floor)
    {
        if (_guestsCame == 0)
        {
            return;
        }
        foreach (var bat in Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Properties.Get(s_guest)).ToList())
        {
            var (lx, ly) = floor.NearestLink(bat.X - floor.ToWorldX(0), bat.Y - floor.ToWorldY(0));
            int far = Math.Abs(bat.X - floor.ToWorldX(lx)) + Math.Abs(bat.Y - floor.ToWorldY(ly));
            if (_here > _guestsLeave && far > 60)
            {
                Scatter(bat.X - floor.ToWorldX(0) + 8, bat.Y - floor.ToWorldY(0) + 8, 5, 0);
                bat.Remove();
            }
            else if (bat.AiState == 0 && _here % 40 == 0)
            {
                Crew.By(bat.X, bat.Y, () => Wake(bat));
            }
        }
    }

    // ---- the riddle's lights

    private void Fetch(Floor floor)
    {
        var lights = floor.Storey.Lights;
        if (lights.Count == 0 || floor.Record.Open)
        {
            return;
        }
        var notes = floor.Record.Notes;
        var (lx, ly) = floor.LinkAt;
        for (int k = 0; k < lights.Count; k++)
        {
            int got = notes.GetValueOrDefault("cloud.lights");
            if ((got >> k & 1) == 0 && Math.Abs(lights[k].X * 8 - lx) < 15 && Math.Abs(lights[k].Y * 8 - ly - 8) < 15)
            {
                notes["cloud.lights"] = got | 1 << k;
                floor.Plan.Done = Fetched(floor);
                Game.Sound.PlayEffect(SoundEffect.KeyPickup);
                _gained = (k, Tower.Frame);
                _gainer = Crew.Now;
                Tower.SaveSoon();
            }
        }
    }

    private (int Light, int At) _gained = (-1, -999);
    private int _gainer;   // and who it was

    // ---- what is seen

    public override void Always()
    {
        if (Tower.View is not { } view)
        {
            return;
        }
        view.Cumuli.Clear();
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f is >= 1 and <= 100 && Tower.Known(f) is { } floor && Is(floor))
            {
                Show(floor);
            }
        }
        if (_floor == null || Tower.Shown != _floor)
        {
            return;
        }
        float deep = (Tower.Height - _floor.Number) * view.Step;
        for (int k = _wisps.Count - 1; k >= 0; k--)
        {
            var wisp = _wisps[k];
            wisp.Age++;
            (wisp.X, wisp.Y) = (wisp.X + wisp.DX, wisp.Y + wisp.DY);
            float left = 1 - wisp.Age / (float)wisp.Lasts;
            if (left <= 0)
            {
                _wisps.RemoveAt(k);
                continue;
            }
            var small = Add(view, deep, Math.Min(1, left * 1.6f));
            small.Storm = wisp.Storm;
            small.Puffs.Add((wisp.X, wisp.Y, wisp.R * (.5f + .5f * left), 0));
        }
        foreach (var cloud in _clouds)
        {
            Show(view, cloud, deep);
        }
        for (int w = 0; w < _floor.Storey.Skyways.Count; w++)
        {
            for (int k = 0; k < _floor.Storey.Skyways[w].Storms.Count; k++)
            {
                if (_struck.GetValueOrDefault((w, k)) > _here)
                {
                    continue;
                }
                var (x, y) = StormAt(_floor.Storey.Skyways[w], k);
                int beat = (Tower.Frame + k * 37) % 88;
                var storm = Add(view, deep, 1);
                (storm.Storm, storm.Flash) = (1, beat is < 4 or > 9 and < 12 ? 1 : 0);
                Puff(storm, s_thunder, x, y + MathF.Sin(Tower.Frame * .06f + k) * 1.5f, 1, k);
                if (beat is < 9 && Tower.Here == _floor)
                {
                    int bolt = beat / 5;
                    Game.Graphics.DrawWorldStanding(TrickArt.Bolts[bolt].Image, 0, _floor.ToWorldX((int)x - 5), _floor.ToWorldY((int)y + 6), _floor.ToWorldY((int)y + 10));
                }
            }
        }
    }

    private static TowerView.Cumulus Add(TowerView view, float deep, float seen)
    {
        // (as he falls the clouds of the floor above him go past, and are gone)
        var cloud = new TowerView.Cumulus { Z = deep, Seen = seen * Math.Clamp(1 + deep / 40, 0, 1) };
        view.Cumuli.Add(cloud);
        return cloud;
    }

    private static void Puff(TowerView.Cumulus cloud, (float X, float Y, float R, float High)[] puffs, float x, float y, float size, int beat)
    {
        for (int k = 0; k < puffs.Length; k++)
        {
            var (px, py, r, high) = puffs[k];
            float breath = MathF.Sin(Tower.Frame * .022f + k * 1.7f + beat);
            cloud.Puffs.Add((x + px * (.55f + .45f * size) + .6f * breath, y + py * (.55f + .45f * size) + .9f * breath, r * size, high));
        }
    }

    private void Show(TowerView view, Cloud cloud, float deep)
    {
        if (cloud.Grown < .03f)
        {
            return;
        }
        var shown = Add(view, deep, Math.Min(1, cloud.Grown * 2));
        var here = Tower.Here;
        float bob = MathF.Sin(cloud.Turn * .05f) * (cloud.Doing == Doing.Rides ? .6f : 1.2f);
        if (cloud.Way.Stands)
        {
            // one beside the other; when they go, each its own way
            var path = cloud.Way.Path;
            int count = Math.Max(3, path.Count / 24);
            for (int k = 0; k < count; k++)
            {
                var (x, y) = path[(int)((path.Count - 1) * (k + .5f) / count)];
                float gone = cloud.Doing == Doing.Lies ? 0 : 1 - cloud.Grown, way = k * 2.4f + .7f;
                Puff(shown, s_puffs, x + gone * gone * 60 * MathF.Cos(way), y + gone * gone * 44 * MathF.Sin(way) + MathF.Sin(Tower.Frame * .05f + k * 1.3f), .82f * (cloud.Doing == Doing.Goes ? 1 - gone : Scene.Smooth(cloud.Grown * 1.7f - k * .7f / count)), k);
            }
        }
        else
        {
            Puff(shown, s_puffs, MathF.Round(cloud.X), MathF.Round(cloud.Y) + bob, .35f + .65f * cloud.Grown, 0);
        }
        if (here == _floor && here != null)
        {
            Crew.Each(_ => shown.Feet.Add((here.LinkAt.X + 8, here.LinkAt.Y + 23)));
            foreach (var foe in Walkers())
            {
                shown.Feet.Add((foe.X - here.ToWorldX(0) + 8, foe.Y - here.ToWorldY(0) + 14));
            }
        }
    }

    // the docks, the bells, the flags, the lights: here, on the floors above and below, and on the way between
    private void Show(Floor floor)
    {
        bool here = Tower.Here == floor, visit = here || Tower.Here == null && Tower.Shown == floor;
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (!here && deep < 1 && (Tower.Here != null || !visit && Tower.Trip is not { Way: HyruleBelow.Way.Stairs } || deep < -7))
        {
            return;
        }
        void Put(Pic pic, float x, float y, int foot = int.MinValue)
        {
            if (here)
            {
                int wx = floor.ToWorldX((int)x), wy = floor.ToWorldY((int)y);
                Game.Graphics.DrawWorldStanding(pic.Image, 0, wx, wy, foot == int.MinValue ? wy - 8 : floor.ToWorldY(foot));
            }
            else if (Tower.Here != null || Tower.Known(floor.Number + 1) is not { } over || deep < 32 || over.Storey.At((int)x + pic.W / 2 >> 3, (int)y + pic.H / 2 >> 3) is Storey.Pit or Storey.Air)
            {
                Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep, 1, 0, 0));
            }
        }
        var s = floor.Storey;
        var done = new HashSet<(int, int)>();
        foreach (var way in s.Skyways)
        {
            foreach (var dock in new[] { way.From, way.To })
            {
                if (!done.Add((dock.X, dock.Y)))
                {
                    continue;
                }
                var planks = TrickArt.Landing(dock.Way, dock.Color);
                int x = dock.X * 8, y = dock.Y * 8;
                var (px, py) = dock.Way switch { 0 => (x - 9, y - 6), 1 => (x, y - 9), 2 => (x - 9, y), _ => (x - 6, y - 9) };
                Put(planks, px, py);
            }
        }
        if (s.IsRiddle)
        {
            done.Clear();
            foreach (var way in s.Skyways)
            {
                if (done.Add((way.From.X, way.From.Y)))
                {
                    var (fx, fy) = FlagAt(way.From);
                    Put(TrickArt.Flag(way.From.Color, (Tower.Frame / 9 + fx) & 3), fx, fy - 28, fy + 2);
                }
            }
            for (int k = 0; k < s.Lights.Count; k++)
            {
                var (x, y) = s.Lights[k];
                if ((floor.Record.Notes.GetValueOrDefault("cloud.lights") >> k & 1) == 0 && !floor.Record.Open)
                {
                    Put(TrickArt.Lights[Tower.Frame / 14 & 1], x * 8 - 3, y * 8 - 9 + 2 * MathF.Sin(Tower.Frame * .07f + k), y * 8 + 14);
                }
                else if (here && _gained.Light == k && Tower.Frame - _gained.At is var age and < 46)
                {
                    // it goes up over his head and is gone to the sign
                    var (lx, ly) = _gainer < Crew.Count && Crew.IsMany ? (Crew.All[_gainer].X - floor.ToWorldX(0), Crew.All[_gainer].Y - floor.ToWorldY(0)) : floor.LinkAt;
                    Put(TrickArt.Lights[age / 4 & 1], lx - 3, ly - 16 - age * age * .06f, ly + 60);
                }
            }
        }
        foreach (var bell in s.Bells)
        {
            int left = visit ? _swings.GetValueOrDefault(bell) : 0, swing = left <= 0 ? 0 : (left / 6 % 4) switch { 0 => 1, 2 => -1, _ => 0 };
            if (left > 0)
            {
                _swings[bell] = left - 1;
            }
            Put(TrickArt.Bell(swing, s.IsRiddle ? s.Skyways[bell.Way].To.Color : -1), bell.X * 8 - 4, bell.Y * 8 - 16, bell.Y * 8 + 14);
        }
    }

    // the mast of a dock's flag, where it hides no bell
    private static (int X, int Y) FlagAt(Dock dock) => dock.Way switch
    {
        0 => (dock.X * 8 + 27, dock.Y * 8 + 6),
        2 => (dock.X * 8 + 27, dock.Y * 8 + 12),
        1 => (dock.X * 8 - 32, dock.Y * 8 + 4),
        _ => (dock.X * 8 + 34, dock.Y * 8 + 4),
    };

    // ---- for the robot

    /// A cloud lies at this dock and takes him along as soon as he stands on it.
    public bool IsAt((int X, int Y) dock) => _clouds.Exists(c => (c.Doing == Doing.Waits || c.Doing == Doing.Lies && c.Left && !_floor.Storey.IsRiddle) && !c.Way.Stands && (c.Dock.X, c.Dock.Y) == dock);

    /// It is on its way to this dock.
    public bool IsComing((int X, int Y) dock) => _clouds.Exists(c => c.Doing == Doing.Comes && (c.Dock.X, c.Dock.Y) == dock);

    /// He stands on a cloud that sails.
    public bool IsRiding => _clouds.Exists(c => c.Doing == Doing.Rides);

    /// The bridge carries now.
    public bool IsOpen(Skyway way) => _clouds.Exists(c => c.Way == way && c.Way.Stands && c.Carries);

    /// The cloud he stands on: its middle, the dock it lies at or goes to, and whether it has just brought him. Null: none.
    public (float X, float Y, Dock Dock, bool Brought)? Under => _clouds.Find(c => !c.Way.Stands && c.Carries && c.Off == 0) is { } c ? (c.X, c.Y, c.Dock, c.Doing == Doing.Lies && (!c.Left || _floor.Storey.IsRiddle)) : null;

    public string Told => string.Join(", ", _clouds.Select(c => $"{c.Doing} {c.Age} at {c.X:F0},{c.Y:F0} end {c.End} on {c.On} off {c.Off}"));
}
