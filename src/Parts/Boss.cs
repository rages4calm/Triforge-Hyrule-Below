using Triforge.Api;

namespace HyruleBelow;

/// The big bosses of the 10th floors; what each does in his own way is a BossFight. They count whole blows and keep them in the floor's record. Every second blow a
/// piece of the platform's rim breaks away: it cracks first, never falls under Link or the boss, and what is left always
/// hangs together. Whoever falls off comes back to a wounded boss and a whole platform. After the last blow the squares
/// come back, and the garden grows from where he fell.
internal sealed class Boss : Part
{
    // (one for every tenth floor; should one be missing, Moldorm stands in)
    private static readonly BossFight[] s_fights = [new ReceptionFight(), new VendFight(), new VacuumFight(), new CriticFight(), new HenFight(), new LiftFight(), new DiscoFight(), new ChefFight(), new AuditFight(), new MoldormFight(), new LanmolasFight(), new HelmasaurFight(), new AgahnimFight(), new ArrghusFight(), new BlindFight(), new KholdstareFight(), new VitreousFight()];

    private const int Rim = 32;                                               // one square
    internal const int Left = 96, Top = 208, Columns = 10, Rows = 8;           // the platform of a roof, in squares
    private const int CracksFor = 56;                                         // so long it warns

    // Back: so many frames later it is there again (0: not in this fight). Told: he was warned long enough, it falls under him too.
    private sealed class Crack { public int X, Y, Age, Waited, Back, Lasts = CracksFor; public bool Told; public uint[] Px; }

    private readonly List<Crack> _cracks = new();
    private readonly List<int> _ring = new();                                 // the platform's outermost tiles
    private StoreyDraw.Drawn _drawn;
    private int _missing;                                                     // so many squares when the ring was drawn
    private readonly Dice _dice = new();
    private BossFight _fight;
    private int _blows;                                                       // so many he takes on this floor
    private int _part;                                                        // what has been struck towards the next whole one (several Links)
    private int _after, _afterFor, _since;                                    // the place of the one he goes for, for so long, and how long ago he began what he does
    private Floor _floor;

    /// His end has begun: no blow counts any more.
    public bool IsDying { get; private set; }

    /// He lives and Link is on his floor: for the tune, the bar on the screen.
    public bool IsFighting => _fight != null && !_floor.Record.Open && Tower.Here == _floor;

    /// The boss of the floor he is on, while he lives.
    public BossFight Fight => IsFighting ? _fight : null;

    /// The boss who waits on this floor, or fights there; null: none, or he is beaten.
    public static BossFight Waiting(Floor floor) => floor.Record.Open ? null : Of(floor);

    /// The bosses of our own that are there, from the lowest floor up.
    public static IEnumerable<OwnFight> OurOwn => s_fights.OfType<OwnFight>().Where(f => f.IsBuilt).OrderBy(f => f.Floors[0]);

    /// His name and how much of him is left, 0 to 1; null: nobody fights.
    public (string Name, float Left)? Bar => IsFighting ? (_fight.Name, 1 - (_floor.Record.Wounds + _part / (float)FightCrew.Costs) / _blows) : null;

    /// The boss of this floor, alive or not; null: it has none.
    public static BossFight Of(Floor floor) => floor.Kind != FloorKind.Boss ? null : Array.Find(s_fights, f => f.IsBuilt && f.Floors.Contains(floor.Like)) ?? s_fights.First(f => f is MoldormFight);

    // ---- several Links

    /// So many whole ones the last blow made: none or one, as a rule.
    public int Units { get; private set; }

    /// The one he goes for now: each of them in turn. Another one when he begins something new (since: how long he has been
    /// at it; free: he may look for another one then), and at once when this one lies there or waits in the hall.
    /// guest: none whom the computer plays, if there is another.
    public LinkPlayer Aimed(Floor floor, int since, bool free = true, bool guest = false)
    {
        bool begins = since <= _since;
        (_since, _afterFor) = (since, _afterFor + 1);
        if (!Fits(floor, _after, false) || begins && free && (_afterFor > 150 || !Fits(floor, _after, guest)))
        {
            _ = guest && Turns(floor, true) || Turns(floor, false);
        }
        return _after < Crew.Count && Crew.Stands(Crew.All[_after]) ? Crew.All[_after] : Crew.First;
    }

    // to the next one in the row
    private bool Turns(Floor floor, bool guest)
    {
        for (int k = 1; k <= Crew.Count; k++)
        {
            int next = (_after + k) % Crew.Count;
            if (Fits(floor, next, guest))
            {
                _afterFor = next == _after ? _afterFor : 0;
                _after = next;
                return true;
            }
        }
        return false;
    }

    private static bool Fits(Floor floor, int place, bool guest) => place < Crew.Count && Crew.Stands(Crew.All[place]) && !(guest && Crew.All[place].IsComputer) && FightCrew.FeetOf(floor, Crew.All[place]).Y >= FightCrew.Hall;

    /// The one he goes for, and since when (frames): the mark over his head shows it for a moment.
    public (LinkPlayer One, int For) GoesFor => (_after < Crew.Count ? Crew.All[_after] : Crew.First, _afterFor);

    // ----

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
        (_part, _after, _afterFor, _since, Units) = (0, 0, 0, 0, 0);
        _cracks.Clear();
        _fight?.End();
        _fight = null;
        _floor = null;
    }

    public override void Plan(Floor floor)
    {
        if (Of(floor) is { } fight)
        {
            floor.Plan.Goal = Goal.Boss;
            fight.Plan(floor);
        }
    }

    // a boss is a sprite of the room itself: the engine gives him the first places, which his code counts on
    public override void Define(Floor floor, RoomDefinition room)
    {
        if (Of(floor) is not { } fight || floor.Record.Open)
        {
            return;
        }
        room.SpriteGraphics = Game.World.Rooms[(RoomId)fight.Room].Definition.SpriteGraphics;
        foreach (var (x, y, subtype) in fight.Places.Reverse())
        {
            room.Sprites.Insert(0, new RoomSprite(fight.Id, x, y, subtype: subtype));
        }
        fight.Define(floor, room);
    }

    // The platform's outermost ring is drawn by the game itself, the rest by our view. Where squares shall fall out of it,
    // all of it is ours: the game's own tiles would stay hanging in the air.
    public override void Drawn(Floor floor)
    {
        _ring.Clear();
        _missing = 0;
        if (Of(floor) != null && !floor.Record.Open)
        {
            // (whoever has taken the game's own heart container here has marked the room as won: then no boss comes any more, and the door stays shut)
            Game.Memory.dung_savegame_state_bits &= 0x7fff;
        }
        if (Of(floor) == null || floor.Platform == null)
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
        if (Of(floor) is not { } fight)
        {
            return;
        }
        if (floor.Record.Open)
        {
            // (the room was made while he still lived)
            RemoveAll();
            return;
        }
        _fight = fight;
        _floor = floor;
        _blows = fight.BlowsOn(floor.Number);
        // (Link left while he was going down: the floor is not open yet, so one blow is left to give)
        floor.Record.Wounds = Math.Min(floor.Record.Wounds, _blows - 1);
        fight.Ready(floor, this);
    }

    public override void Resume(Floor floor) => Ready(floor);

    public override void Arrive(Floor floor, Way way)
    {
        if (_fight == null && Of(floor) != null && !floor.Record.Open)
        {
            Ready(floor);   // (the climb began again in the very room he stands in: the game did not make it anew)
        }
        if (floor == _floor && _fight.Greeting(floor) is { } line)
        {
            // (in a built tower he works on another floor than at home)
            Tower.Announce(floor.Blue == null ? line : line.Replace(" Half way.", "").Replace($"Floor {_fight.Floors[0]}.", $"Floor {floor.Number}."));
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
        if (_fight == null || !_fight.IsHis(foe))
        {
            return;
        }
        if (IsDying)
        {
            blow.Cancel = true;
            return;
        }
        int whole = _fight.Count(_floor, foe, blow);
        if (whole == 0)
        {
            blow.Amount = 0;
            _fight.Missed(_floor, foe, blow);
            return;
        }
        if (Wound(foe, whole, Blows.Of(blow).ToString()))
        {
            blow.Cancel = true;
            return;
        }
        if (Units == 0)
        {
            _fight.Grazed(_floor, foe, blow);
            return;
        }
        _fight.Wounded(_floor, foe, blow, _blows - _floor.Record.Wounds);
    }

    /// So many whole blows on him, by whatever means. True: that was the last one, his end has begun.
    public bool Wound(Sprite foe, int whole, string how)
    {
        var record = _floor.Record;
        int before = record.Wounds;
        Units = FightCrew.Whole(ref _part, whole);
        record.Wounds = Math.Min(_blows, before + Units);
        Blows.Tell(foe, record.Wounds, false);
        Tower.Say($"floor {_floor.Number}: blow {record.Wounds} of {_blows} on {_fight.Name} ({how})");
        if (record.Wounds >= _blows)
        {
            Fell(foe);
            return true;
        }
        // every second blow takes a piece of the floor: one, then two, then three
        for (int blows = before + 1; blows <= record.Wounds && _fight.BreaksTheFloor; blows++)
        {
            for (int k = 0; blows % 2 == 0 && k < Math.Min(3, blows / 2); k++)
            {
                CrackOne(_floor);
            }
        }
        return false;
    }

    // ---- the platform

    // a square of the rim that may go: seen by Link, not under anybody, and the rest hangs together
    private void CrackOne(Floor floor)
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
                if (HasLamp(floor, x, y, Rim) || !MayGo(platform, x, y) || IsUnder(floor, x, y, 12))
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

    // ---- for a fight that opens the floor in its own way

    /// May this square (its left upper corner) fall out now, wherever it lies?
    public bool MayOpen(int x, int y) => _floor?.Platform is { } platform && !HasLamp(_floor, x, y, Rim) && Holds(platform, x, y);

    /// The square cracks and shakes for so many frames, then it falls, whoever stands on it. back: it returns after so many.
    public void Open(int x, int y, int lasts, int back) => _cracks.Add(new Crack { X = x, Y = y, Lasts = lasts, Back = back, Told = true });

    /// Up to so many squares of the rim near this place (room pixels), none further than that, crack and fall; they stay
    /// away. How many it were.
    public int CrackRim(int px, int py, int most, int lasts = CracksFor, int within = 999)
    {
        if (_floor?.Platform is not { } platform)
        {
            return 0;
        }
        int count = 0;
        for (; count < most; count++)
        {
            (int X, int Y)? best = null;
            int least = within * within;
            for (int k = 0; k < Rows * Columns; k++)
            {
                int x = Left + k % Columns * Rim, y = Top + k / Columns * Rim, far = (x + 16 - px) * (x + 16 - px) + (y + 16 - py) * (y + 16 - py);
                if (far < least && !HasLamp(_floor, x, y, Rim) && MayGo(platform, x, y) && !IsUnder(_floor, x, y, 6))
                {
                    (least, best) = (far, (x, y));
                }
            }
            if (best is not { } at)
            {
                break;
            }
            _cracks.Add(new Crack { X = at.X, Y = at.Y, Lasts = lasts });
        }
        return count;
    }

    /// The square is there and will not fall soon.
    public bool IsThere(int x, int y) => _floor?.Platform is { } platform && Carries(platform, x, y);

    // a lamp stands there (the game's own torch: its square stays)
    private static bool HasLamp(Floor floor, int x, int y, int size) => floor.Storey.Torches.Exists(t => t.X * 8 + 15 >= x && t.X * 8 < x + size && t.Y * 8 + 15 >= y && t.Y * 8 < y + size);

    private static bool IsOn(int x, int y) => x >= Left && x < Left + Columns * Rim && y >= Top && y < Top + Rows * Rim;

    private bool IsGone(Platform platform, int x, int y) => IsOn(x, y) && (platform.Missing.Contains((x, y)) || _cracks.Exists(c => c.X == x && c.Y == y));

    private bool Carries(Platform platform, int x, int y) => IsOn(x, y) && !IsGone(platform, x, y);

    private bool MayGo(Platform platform, int x, int y)
    {
        // at the rim
        if (Carries(platform, x - Rim, y) && Carries(platform, x + Rim, y) && Carries(platform, x, y - Rim) && Carries(platform, x, y + Rim))
        {
            return false;
        }
        return Holds(platform, x, y);
    }

    // Would the platform still hang together without this square?
    private bool Holds(Platform platform, int x, int y)
    {
        // it is there, and it is not the way to the stairs
        if (!Carries(platform, x, y) || y == Top && x is >= 160 and <= 320)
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
    private bool IsUnder(Floor floor, int x, int y, int beside)
    {
        bool Touches(int px, int py, int size) => px + size > x - beside && px < x + Rim + beside && py + size > y - beside && py < y + Rim + beside;
        foreach (var one in Crew.All)
        {
            if (Touches(one.X - floor.ToWorldX(0), one.Y - floor.ToWorldY(0) + 8, 16))
            {
                return true;
            }
        }
        return _fight != null && _fight.Bodies(floor).Any(b => Touches(b.X, b.Y, 16));
    }

    public override void Frame(Floor floor)
    {
        // (squares also come back after the fight)
        if (_ring.Count > 0 && floor.Platform is { } platform && platform.Open.Count() != _missing)
        {
            _missing = platform.Open.Count();
            DrawRing(floor);
        }
        if (floor != _floor || _fight == null)
        {
            return;
        }
        if (!IsDying && !floor.Record.Open && _fight.HasFallen)
        {
            EndHim(floor);
            return;
        }
        _fight.Frame(floor, IsDying);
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
            if (crack.Told)
            {
                Shake(floor, crack);
            }
            if (crack.Age < crack.Lasts)
            {
                continue;
            }
            if (!crack.Told && IsUnder(floor, crack.X, crack.Y, 4))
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
            if (crack.Back > 0)
            {
                floor.Rise(crack.X, crack.Y, crack.Back);
            }
            Game.Sound.PlayEffect(SoundEffect.Shatter);
            Tower.Say($"floor {floor.Number}: the square {crack.X},{crack.Y} falls, {floor.Platform.Missing.Count} are missing");
        }
    }

    // the stone rattles in its place, and pales until it falls: one sees from far away where it will be
    private void Shake(Floor floor, Crack crack)
    {
        int beside = (crack.Age / 2 % 4) switch { 0 => 1, 2 => -1, _ => 0 };
        var px = crack.Px ??= new uint[Rim * Rim];
        for (int line = 0; line < Rim; line++)
        {
            Array.Copy(floor.Level.Px, (crack.Y + line) * 512 + crack.X, px, line * Rim, Rim);
        }
        Tower.View.Things.Add(new(px, Rim, Rim, crack.X + beside, crack.Y + (crack.Age / 3 & 1), 0, 1, Math.Min(80, crack.Age * 80 / crack.Lasts), 0xffe8dcc0));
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

    // what he looks like when a fight draws him itself: also in the moments in which nobody can act
    public override void Always()
    {
        if (_fight != null && _floor != null && Tower.Here == _floor && !Tower.Riding)
        {
            _fight.Draw(_floor);
        }
    }

    // ---- his end: ours and not the story's (no heart container, no pendant)

    private void Fell(Sprite foe)
    {
        IsDying = true;
        var floor = _floor;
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
        _fight.Die(floor, foe, (x, y) => Gone(floor, x, y));
    }

    // The game has beaten him, and nobody has told us: then that was the last blow. Else his bar and the shut door stay for good.
    private void EndHim(Floor floor)
    {
        Tower.Say($"floor {floor.Number}: {_fight.Name} fell without his last blow, at {floor.Record.Wounds} of {_blows}");
        if (_fight.Rescue() && Game.Actors.Sprites.FirstOrDefault(s => s.Exists && _fight.IsHis(s)) is { } foe)
        {
            Wound(foe, _blows, "the game");
            return;
        }
        floor.Record.Wounds = _blows;
        _fight.End();
        Gone(floor, 256, 344);
    }

    // x, y: the middle of the place where he fell
    private void Gone(Floor floor, int x, int y)
    {
        IsDying = false;
        if (Tower.Here != floor)
        {
            return;
        }
        x = Math.Clamp(x, 130, 382);
        y = Math.Clamp(y, 240, 432);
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
