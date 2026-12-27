using Triforge.Api;

namespace HyruleBelow;

/// The big bosses of the 10th floors. They count whole blows and keep them in the floor's record. Every second blow a
/// piece of the platform's rim breaks away: it cracks first, never falls under Link or the boss, and what is left always
/// hangs together. Whoever falls off comes back to a wounded boss and a whole platform. After the last blow the squares
/// come back, and the garden grows from where he fell.
internal sealed class Boss : Part
{
    /// One boss: which floor, who, how many blows in all, where he is put (16-pixel steps, as the game's rooms have it).
    private sealed class Rank
    {
        public int Floor;
        public string Name;
        public SpriteId Id;
        public int Blows;
        public (int X, int Y, int Subtype)[] Places = [];

        /// The game's room whose graphics he needs.
        public int Room;
    }

    private static readonly Rank[] s_ranks =
    [
        // (Armos Knights in 1.0)
        new() { Floor = 10, Name = "Moldorm", Id = SpriteId.Moldorm, Blows = 8, Room = 7, Places = [(16, 21, 0)] },
    ];

    private const int Rim = 32;                                               // one square
    private const int Left = 96, Top = 208, Columns = 10, Rows = 8;           // the platform of a roof, in squares
    private const int CracksFor = 56;                                         // so long it warns
    private const int Fast = 2;                                               // so many blows before the end he gets angry

    private sealed class Crack { public int X, Y, Age, Waited; }

    private readonly List<Crack> _cracks = new();
    private readonly List<int> _ring = new();                                 // the platform's outermost tiles
    private StoreyDraw.Drawn _drawn;
    private int _missing;                                                     // so many squares when the ring was drawn
    private readonly Random _dice = new();
    private Rank _rank;
    private Floor _floor;
    private bool _angry;
    private (int X, int Y) _last;
    private int _still;

    /// His end has begun: no blow counts any more.
    public bool IsDying { get; private set; }

    /// He lives and Link is on his floor: for the tune, the bar on the screen.
    public bool IsFighting => _rank != null && !_floor.Record.Open && Tower.Here == _floor;

    /// His name and how much of him is left, 0 to 1; null: nobody fights.
    public (string Name, float Left)? Bar => IsFighting ? (_rank.Name, 1 - _floor.Record.Wounds / (float)_rank.Blows) : null;

    private static Rank RankOf(Floor floor)
    {
        if (floor.Kind != FloorKind.Boss)
        {
            return null;
        }
        // (until every tenth floor has its own: Moldorm, a little tougher each time)
        return Array.Find(s_ranks, r => r.Floor == floor.Number)
            ?? new Rank { Floor = floor.Number, Name = "Moldorm", Id = SpriteId.Moldorm, Blows = 8 + floor.Number / 10, Room = 7, Places = [(16, 21, 0)] };
    }

    public override void Begin(bool resumed) => Forget();

    public override void End()
    {
        if (IsDying)
        {
            Game.Memory.flag_block_link_menu = 0;
        }
        Forget();
    }

    private void Forget()
    {
        IsDying = false;
        _cracks.Clear();
        _rank = null;
        _floor = null;
        _angry = false;
    }

    public override void Plan(Floor floor)
    {
        if (RankOf(floor) != null)
        {
            floor.Plan.Goal = Goal.Boss;
        }
    }

    // a boss is a sprite of the room itself: the engine gives him the first places, which his code counts on
    public override void Define(Floor floor, RoomDefinition room)
    {
        if (RankOf(floor) is not { } rank || floor.Record.Open)
        {
            return;
        }
        room.SpriteGraphics = Game.World.Rooms[(RoomId)rank.Room].Definition.SpriteGraphics;
        foreach (var (x, y, subtype) in rank.Places.Reverse())
        {
            room.Sprites.Insert(0, new RoomSprite(rank.Id, x, y, subtype: subtype));
        }
    }

    // The platform's outermost ring is drawn by the game itself, the rest by our view. Where squares shall fall out of it,
    // all of it is ours: the game's own tiles would stay hanging in the air.
    public override void Drawn(Floor floor)
    {
        _ring.Clear();
        _missing = 0;
        if (RankOf(floor) == null || floor.Platform == null)
        {
            return;
        }
        _drawn = StoreyDraw.Read(floor.Storey, floor.Definition);
        for (int y = Top / 8; y < Top / 8 + Rows * 4; y++)
        {
            for (int x = Left / 8; x < Left / 8 + Columns * 4; x++)
            {
                int tile = y * 64 + x;
                if (!StoreyDraw.Own(floor.Storey, tile) && !HasLamp(floor, x * 8, y * 8, 8))
                {
                    _ring.Add(tile);
                    floor.Level.Own[tile] = 1;
                    Game.Memory.Set_dung_bg2(tile, Machine.NoTile);
                }
            }
        }
        DrawRing(floor);
    }

    // the ring as the platform is now: nothing where a square is missing, a rim where one ends
    private void DrawRing(Floor floor)
    {
        var picture = StoreyDraw.Picture(floor.Storey, _drawn, null, false);
        foreach (int tile in _ring)
        {
            for (int line = 0; line < 8; line++)
            {
                int i = (tile / 64 * 8 + line) * 512 + tile % 64 * 8;
                Array.Copy(picture, i, floor.Level.Px, i, 8);
            }
            TowerView.Mend(floor.Level, tile, TowerView.Beyond(floor.Storey.M, tile));
        }
    }

    public override void Ready(Floor floor)
    {
        Forget();
        if (RankOf(floor) is not { } rank)
        {
            return;
        }
        if (floor.Record.Open)
        {
            // (the room was made while he still lived)
            RemoveAll();
            return;
        }
        _rank = rank;
        _floor = floor;
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (floor == _floor && floor.Number == 10)
        {
            Tower.Announce("Some floors are temporary.");
        }
        if (floor == _floor && floor.Platform is { } platform)
        {
            // he fell off, or came back: the platform is whole again
            int after = 10;
            foreach (var (x, y) in platform.Missing.ToArray())
            {
                floor.Rise(x, y, after);
                after += 6;
            }
        }
    }

    // ---- blows

    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (foe.Kind != ActorKind.Boss || _rank == null)
        {
            return;
        }
        if (IsDying)
        {
            blow.Cancel = true;
            return;
        }
        var record = _floor.Record;
        int whole = Blows.Whole(blow);
        if (whole == 0)
        {
            blow.Amount = 0;
            return;
        }
        int before = record.Wounds;
        record.Wounds = Math.Min(_rank.Blows, before + whole);
        Blows.Tell(foe, record.Wounds, false);
        Tower.Say($"floor {_floor.Number}: blow {record.Wounds} of {_rank.Blows} on {_rank.Name} ({Blows.Of(blow)})");
        if (record.Wounds >= _rank.Blows)
        {
            blow.Cancel = true;
            Fell(foe);
            return;
        }
        _angry = record.Wounds >= _rank.Blows - Fast;
        // (his own code: below 3 he is twice as fast)
        foe.Health = _angry ? 3 : 100;
        blow.Amount = 1;
        // every second blow takes a piece of the floor: one, then two, then three
        for (int blows = before + 1; blows <= record.Wounds; blows++)
        {
            for (int k = 0; blows % 2 == 0 && k < Math.Min(3, blows / 2); k++)
            {
                CrackOne(_floor, foe);
            }
        }
    }

    // ---- the platform

    // a square of the rim that may go: seen by Link, not under anybody, and the rest hangs together
    private void CrackOne(Floor floor, Sprite foe)
    {
        if (floor.Platform is not { } platform)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        (int X, int Y)? best = null;
        float most = float.MinValue;
        for (int j = 0; j < Rows; j++)
        {
            for (int i = 0; i < Columns; i++)
            {
                int x = Left + i * Rim, y = Top + j * Rim;
                if (HasLamp(floor, x, y, Rim) || !MayGo(platform, x, y) || IsUnder(floor, foe, x, y, 12))
                {
                    continue;
                }
                float far = MathF.Sqrt((x + 16 - lx - 8) * (x + 16 - lx - 8) + (y + 16 - ly - 16) * (y + 16 - ly - 16));
                // where he sees it, and rather beside a hole that is there already
                float worth = -Math.Abs(far - 72) + 30 * _dice.NextSingle() + (IsGone(platform, x - Rim, y) || IsGone(platform, x + Rim, y) ? 12 : 0);
                if (worth > most)
                {
                    most = worth;
                    best = (x, y);
                }
            }
        }
        if (best is { } at)
        {
            _cracks.Add(new Crack { X = at.X, Y = at.Y });
        }
    }

    // a lamp stands there (the game's own torch: its square stays)
    private static bool HasLamp(Floor floor, int x, int y, int size) => floor.Storey.Torches.Exists(t => t.X * 8 + 15 >= x && t.X * 8 < x + size && t.Y * 8 + 15 >= y && t.Y * 8 < y + size);

    private static bool IsOn(int x, int y) => x >= Left && x < Left + Columns * Rim && y >= Top && y < Top + Rows * Rim;

    private bool IsGone(Platform platform, int x, int y) => IsOn(x, y) && (platform.Missing.Contains((x, y)) || _cracks.Exists(c => c.X == x && c.Y == y));

    private bool Carries(Platform platform, int x, int y) => IsOn(x, y) && !IsGone(platform, x, y);

    private bool MayGo(Platform platform, int x, int y)
    {
        // it is there, it is at the rim, and it is not the way to the stairs
        if (!Carries(platform, x, y) || y == Top && x is >= 160 and <= 320)
        {
            return false;
        }
        if (Carries(platform, x - Rim, y) && Carries(platform, x + Rim, y) && Carries(platform, x, y - Rim) && Carries(platform, x, y + Rim))
        {
            return false;
        }
        // without it, is every other square still reached from the way to the stairs, on a path two squares wide?
        var seen = new HashSet<(int, int)>();
        var next = new Queue<(int X, int Y)>();
        next.Enqueue((224, Top));
        seen.Add((224, Top));
        bool There(int i, int j) => (i, j) != (x, y) && Carries(platform, i, j);
        // (a block of two by two that is whole)
        bool Wide(int i, int j) => There(i, j) && There(i + Rim, j) && There(i, j + Rim) && There(i + Rim, j + Rim);
        while (next.TryDequeue(out var at))
        {
            foreach (var (dx, dy) in new[] { (Rim, 0), (-Rim, 0), (0, Rim), (0, -Rim) })
            {
                var to = (at.X + dx, at.Y + dy);
                if (Wide(to.Item1, to.Item2) && seen.Add(to))
                {
                    next.Enqueue(to);
                }
            }
        }
        var reached = new HashSet<(int, int)>();
        foreach (var (i, j) in seen)
        {
            reached.UnionWith([(i, j), (i + Rim, j), (i, j + Rim), (i + Rim, j + Rim)]);
        }
        for (int j = Top; j < Top + Rows * Rim; j += Rim)
        {
            for (int i = Left; i < Left + Columns * Rim; i += Rim)
            {
                if (There(i, j) && !reached.Contains((i, j)))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // Link's feet or any part of the boss are over this square, or so many pixels beside it
    private static bool IsUnder(Floor floor, Sprite foe, int x, int y, int beside)
    {
        bool Touches(int px, int py, int size) => px + size > x - beside && px < x + Rim + beside && py + size > y - beside && py < y + Rim + beside;
        var (lx, ly) = floor.LinkAt;
        if (Touches(lx, ly + 8, 16))
        {
            return true;
        }
        if (foe is not { Exists: true })
        {
            return false;
        }
        for (int back = 0; back <= 48; back += 12)
        {
            var (px, py) = PartOf(floor, foe, back);
            if (Touches(px, py, 16))
            {
                return true;
            }
        }
        return false;
    }

    /// Where this part of him is (room pixels, left upper corner): 0 the head, 48 the tail. Moldorm's rings follow his
    /// head's own way, which his code keeps for 128 frames.
    public static (int X, int Y) PartOf(Floor floor, Sprite boss, int back)
    {
        int x = boss.X, y = boss.Y;
        if (boss.GameType == SpriteId.Moldorm && back > 0)
        {
            var m = Game.Memory;
            int at = m.Get_sprite_subtype2(boss.Slot) - back & 0x7f;
            // (only the low bytes: no ring is farther from the head than 128 pixels)
            x += (sbyte)(m.Get_moldorm_x_lo(at) - (x & 0xff));
            y += (sbyte)(m.Get_moldorm_y_lo(at) - (y & 0xff));
        }
        return (x - floor.ToWorldX(0), y - floor.ToWorldY(0));
    }

    public override void Frame(Floor floor)
    {
        // (squares also come back after the fight)
        if (_ring.Count > 0 && floor.Platform is { } platform && platform.Missing.Count != _missing)
        {
            _missing = platform.Missing.Count;
            DrawRing(floor);
        }
        if (floor != _floor || _rank == null)
        {
            return;
        }
        var foe = Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.Kind == ActorKind.Boss);
        if (foe != null && !IsDying)
        {
            KeepMoving(floor, foe);
        }
        for (int k = _cracks.Count - 1; k >= 0; k--)
        {
            var crack = _cracks[k];
            if (IsDying)
            {
                _cracks.RemoveAt(k);
                continue;
            }
            crack.Age++;
            if (crack.Age == 1)
            {
                Game.Sound.PlayEffect(SoundEffect.HeavyPush);
            }
            if (crack.Age is 1 or 20 or 40)
            {
                PaintCrack(floor, crack.X, crack.Y, crack.Age / 20);
            }
            if (crack.Age < CracksFor)
            {
                continue;
            }
            if (IsUnder(floor, foe, crack.X, crack.Y, 4))
            {
                // it waits until everybody is off; after four seconds it holds (cracked, but it holds)
                if (++crack.Waited > 240)
                {
                    _cracks.RemoveAt(k);
                }
                continue;
            }
            _cracks.RemoveAt(k);
            floor.Break(crack.X, crack.Y);
            Game.Sound.PlayEffect(SoundEffect.Shatter);
            Tower.Say($"floor {floor.Number}: the square {crack.X},{crack.Y} falls, {floor.Platform.Missing.Count} are missing");
        }
    }

    // In a corner he may find no way out: every direction ends at an edge or at a lamp. Then he is moved toward the middle,
    // a pixel a frame, until he goes by himself again.
    private void KeepMoving(Floor floor, Sprite foe)
    {
        bool moves = (foe.X, foe.Y) != _last || foe.RecoilTimer > 0;
        _still = moves ? 0 : _still + 1;
        if (_still > 24)
        {
            foe.X += Math.Sign(floor.ToWorldX(248) - foe.X);
            foe.Y += Math.Sign(floor.ToWorldY(328) - foe.Y);
        }
        _last = (foe.X, foe.Y);
    }

    // dark lines over the stone, more of them each time
    private void PaintCrack(Floor floor, int x, int y, int more)
    {
        const uint dark = 0xff181420, light = 0xff8c8896;   // 0xAABBGGRR
        var level = floor.Level;
        for (int line = 0; line < 2 + more; line++)
        {
            float px = x + 16, py = y + 16, way = _dice.NextSingle() * MathF.Tau;
            for (int step = 0; step < 24; step++)
            {
                int ix = (int)px, iy = (int)py;
                if (ix < x + 1 || iy < y + 1 || ix > x + Rim - 2 || iy > y + Rim - 2)
                {
                    break;
                }
                level.Px[iy * 512 + ix] = dark;
                if (step % 3 == 0)
                {
                    level.Px[(iy + 1) * 512 + ix] = light;
                }
                way += (_dice.NextSingle() - .5f) * 1.5f;
                px += MathF.Cos(way);
                py += MathF.Sin(way);
            }
        }
        for (int tile = 0; tile < 16; tile++)
        {
            int t = (y / 8 + tile / 4) * 64 + x / 8 + tile % 4;
            TowerView.Mend(level, t, TowerView.Beyond(floor.Storey.M, t));
        }
    }

    // ---- his end: ours and not the story's (no heart container, no pendant)

    private void Fell(Sprite foe)
    {
        IsDying = true;
        var floor = _floor;
        Engine.FixExplosions();
        // the winner is safe: the holes close
        if (floor.Platform is { } platform)
        {
            int after = 4;
            foreach (var (x, y) in platform.Missing)
            {
                floor.Rise(x, y, after);
                after += 3;
            }
        }
        Tower.Say($"floor {floor.Number}: the last blow on {foe.Name}");
        Game.Effects.DefeatBoss(foe, heartContainer: false, died: () => Gone(foe, floor));
    }

    private void Gone(Sprite boss, Floor floor)
    {
        IsDying = false;
        if (Tower.Here != floor)
        {
            return;
        }
        int x = Math.Clamp(boss.X - floor.ToWorldX(0) + 8, 130, 382);
        int y = Math.Clamp(boss.Y - floor.ToWorldY(0) + 8, 240, 432);
        RemoveAll();
        Game.Memory.flag_block_link_menu = 0;   // (the game shuts the Start menu when a boss falls)
        floor.Grow(x, y);   // (and Record.Open: the stairs, the gifts and the garden listen to that)
        Tower.Climb.Garden = Math.Max(Tower.Climb.Garden, floor.Number);
        Tower.SaveSoon();
    }

    private static void RemoveAll()
    {
        foreach (var other in Game.Actors.Sprites.ToArray())
        {
            if (other.Exists && other.Kind == ActorKind.Boss)
            {
                other.Remove();
            }
        }
    }
}
