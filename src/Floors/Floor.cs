using Triforge.Api;

namespace HyruleBelow;

/// One floor of the tower that is climbed now: Tower.Now[number]. Its plan is there at once, its picture and its room
/// when the builder has made them (or at the moment they are asked for).
///
/// Three ways to say where something is:
///  - a tile: 0-4095, y * 64 + x, 8 x 8 pixels each (the storey's own map);
///  - a room pixel: 0-511, from the room's left upper corner (everything in here that takes x and y);
///  - a world pixel: what Link and the sprites use (Game.Link.X). ToWorldX and ToWorldY give them.
internal sealed class Floor
{
    private readonly Tower _tower;
    private readonly Dictionary<int, TileBehavior?> _changed = new();
    private TowerView.Level _level;
    private bool[] _stand;

    public Floor(Tower tower, int number, Storey storey)
    {
        _tower = tower;
        Number = number;
        Storey = storey;
        Blue = tower.Blue?[number];
        Room = Rooms.Of(number);
        if (number == 0)
        {
            (OffX, OffY) = (Yard.OffX, Yard.OffY);
        }
        foreach (var (x, y) in storey.Foes)
        {
            Plan.Places.Add((x * 8, y * 8));
        }
        Kind = tower.Blue != null && number > 0 ? tower.Blue.KindOf(number) : KindOf(number, storey);
        House = tower.Blue is { } built ? (built[number] ?? built[number - 1])?.Look % 10 ?? 0 : Block;
        Like = Kind == FloorKind.Boss && Blue?.Find(Thing.Boss) is { } boss ? BlueBosses.Bosses[boss.Kind] : Kind == FloorKind.Captain && Blue?.Find(Thing.Captain) is { } captain ? BlueBosses.Captains[captain.Kind] : number;
    }

    /// What somebody built here (Climb.Blue); null: a floor of the seed, the lawn, the roof.
    public BlueFloor Blue { get; }

    /// 0: the courtyard, 1 to 100.
    public int Number { get; }

    /// 0 for the floors 1-10 (and the courtyard), 1 for 11-20 ... 9 for 91-100.
    public int Block => Math.Max(0, Number - 1) / 10;

    /// Whose walls and whose music it has, 0 to 9: its block's, or what the builder chose.
    public int House { get; }

    /// The floor whose captain or boss waits here. (Only a built tower has them anywhere else.)
    public int Like { get; }

    /// 1 to 10 inside its block; 0: the courtyard. In a built tower always 2: nothing of the block's rhythm.
    public int Step => Number == 0 ? 0 : _tower.Blue != null ? 2 : (Number - 1) % 10 + 1;

    public FloorKind Kind { get; }

    /// The building: walls, pits, stairs, torches, as tiles. Pure data.
    public Storey Storey { get; }

    public RoomId Room { get; }

    /// What the parts put here.
    public FloorPlan Plan { get; } = new();

    /// What is known and saved of it.
    public FloorRecord Record => _tower.Climb.Of(Number);

    /// A place to rest: a floor that always was one, or a boss's platform since he is beaten.
    public bool IsGarden => Kind == FloorKind.Garden || Kind == FloorKind.Boss && Record.Open;

    /// On top of a tower somebody built: nobody fights there, a flag waits (GuestTower).
    public bool IsCalmRoof => Kind == FloorKind.Roof && Blue == null && Tower.Now.Blue != null;

    /// Its picture for the view (from the floors above, in a fall). Built now when it is missing.
    public TowerView.Level Level
    {
        get
        {
            if (_level == null)
            {
                _tower.Builder.Finish(this);
            }
            return _level;
        }
    }

    public bool HasPicture => _level != null;

    /// The open platform's squares and its garden; null on a floor with walls all round.
    public Platform Platform { get; internal set; }

    /// The room as it was given to the game; null: not yet.
    public RoomDefinition Definition { get; internal set; }

    /// Where this room lies against the tower's rooms: a room pixel plus this is a pixel of the tower (the view's CamX,
    /// Things ...). Only the courtyard is somewhere else.
    public int OffX { get; }
    public int OffY { get; }

    /// Link's own place here (left upper corner of his body), in room pixels.
    public (int X, int Y) LinkAt => (Game.Link.X - ToWorldX(0), Game.Link.Y - ToWorldY(0));

    /// The same of the one who stands nearest to a place of the room (room pixels).
    public (int X, int Y) NearestLink(int x, int y) => Crew.IsMany && Crew.Nearest(ToWorldX(x), ToWorldY(y)) is { } one ? (one.X - ToWorldX(0), one.Y - ToWorldY(0)) : LinkAt;

    /// Where he stands when he comes by a door, a lift or a loaded file: below the stairs down, in a garden in the middle.
    public (int X, int Y) Entry
    {
        get
        {
            if (Number == 0)
            {
                return Yard.Landing;
            }
            if (IsGarden)
            {
                return (248, 392);
            }
            return (Storey.Down.X * 8 + 8, 120);
        }
    }

    public int ToWorldX(int x) => Game.World.Rooms[Room].WorldX(0) + x;
    public int ToWorldY(int y) => Game.World.Rooms[Room].WorldY(0) + y;

    /// Can Link stand with his body's left upper corner here?
    public bool Stand(int x, int y)
    {
        return StandTile(x >> 3, y >> 3) && StandTile(x + 7 >> 3, y >> 3) && StandTile(x >> 3, y + 7 >> 3) && StandTile(x + 7 >> 3, y + 7 >> 3);
    }

    /// Where he lands who falls from above to this place: right there, the nearest place to stand, or the drop chest's island
    /// when he falls into its reach.
    public (int X, int Y) Landing(int x, int y)
    {
        if (Storey.Catch is not { } c || x < (c.X - 4) * 8 || y < (c.Y - 4) * 8 || x > (c.X + c.W + 3) * 8 || y > (c.Y + c.H + 3) * 8)
        {
            return NearestStand(x, y, true);
        }
        (int X, int Y) best = NearestStand(x, y);
        int least = int.MaxValue;   // (never on its very edge)
        for (int ty = c.Y; ty <= c.Y + c.H - 3; ty++)
        {
            for (int tx = c.X + 1; tx <= c.X + c.W - 3; tx++)
            {
                int far = (tx * 8 - x) * (tx * 8 - x) + (ty * 8 - y) * (ty * 8 - y);
                if (far < least && StandTile(tx, ty))
                {
                    (least, best) = (far, (tx * 8, ty * 8));
                }
            }
        }
        return best;
    }

    // a corner between things from which no way leads out: nobody lands there
    private bool Shut(int x, int y)
    {
        var seen = new List<(int X, int Y)> { (x, y) };
        for (int i = 0; i < seen.Count; i++)
        {
            if (seen.Count > 14)
            {
                return false;
            }
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                (int X, int Y) next = (seen[i].X + dx, seen[i].Y + dy);
                if (StandTile(next.X, next.Y) && !seen.Contains(next))
                {
                    seen.Add(next);
                }
            }
        }
        return true;
    }

    /// The places (tiles as in StandTile) from which a way leads to the middle of its garden, with all its hedges grown.
    /// (Behind the hedges at its sides is a ledge as long as the garden, and it leads nowhere.)
    internal HashSet<int> Inside()
    {
        int start = (Entry.Y >> 3) * 64 + (Entry.X >> 3);
        var inside = new HashSet<int> { start };
        var next = new Queue<int>(inside);
        var hedge = Storey.Solid;
        while (next.TryDequeue(out int at))
        {
            foreach (int step in new[] { 1, -1, 64, -64 })
            {
                int t = at + step;
                if (StandTile(t & 63, t >> 6) && !hedge.Contains(t) && !hedge.Contains(t + 1) && !hedge.Contains(t + 64) && !hedge.Contains(t + 65) && inside.Add(t))
                {
                    next.Enqueue(t);
                }
            }
        }
        return inside;
    }

    /// The nearest place where he can stand (open: and walk away from). In a garden never behind its hedge.
    public (int X, int Y) NearestStand(int x, int y, bool open = false)
    {
        var inside = IsGarden ? Inside() : null;
        bool Bad(int tx, int ty) => inside != null ? !inside.Contains(ty * 64 + tx) : open && Shut(tx, ty);
        if (Stand(x, y) && !Bad(x >> 3, y >> 3))
        {
            return (x, y);
        }
        (int X, int Y) best = Entry;
        int least = int.MaxValue;
        for (int ty = 0; ty < 63; ty++)
        {
            for (int tx = 0; tx < 63; tx++)
            {
                int dx = tx * 8 - x;
                int dy = ty * 8 - y;
                int far = dx * dx + dy * dy;
                if (far < least && StandTile(tx, ty) && !Bad(tx, ty))
                {
                    least = far;
                    best = (tx * 8, ty * 8);
                }
            }
        }
        return best;
    }

    /// The same by tiles: his body's left upper tile. (His feet's box: Link.Y + 8, as the game takes it for walls.)
    public bool StandTile(int x, int y)
    {
        if (_stand == null)
        {
            _ = Level;
        }
        return (uint)x < 63 && (uint)y < 63 && _stand[y * 64 + x];
    }

    /// The ground is firm now under somebody whose feet begin there and a little around him (a star, a fallen square: Stand knows only how the floor was made).
    public bool IsFirmNow(int x, int y)
    {
        for (int ty = y >> 3; ty <= y + 15 >> 3; ty++)
        {
            for (int tx = x - 4 >> 3; tx <= x + 19 >> 3; tx++)
            {
                int tile = ty * 64 + tx;
                if ((uint)tile < 4096 && (((_changed.TryGetValue(tile, out var now) ? now : null) ?? KindFor(tile)) == TileBehavior.Pit
                    || _tower.Shown == this && Game.World.IsIndoors && Game.Memory.Get_dung_bg2_attr_table(tile) == (byte)TileBehavior.Pit))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// What a tile does from now on and at every later visit; null: again what the room's own tile does.
    public void Tile(int tile, TileBehavior? behavior)
    {
        if (behavior == TileBehavior.Pit && Storey.Porch.Contains(tile))
        {
            behavior = TileBehavior.Floor;   // (before a chest he does not fall)
        }
        _changed[tile] = behavior;
        // (a floor further off has no room of the game's yet: Builder.SetRoom brings all that has changed, and Clear takes it back)
        if (_tower.Builder == null || _tower.Builder.HasRoom(Number))
        {
            Game.World.Tiles.SetInRoom(Room, tile & 63, tile >> 6, behavior ?? KindFor(tile));
        }
        if (_tower.Shown == this)
        {
            Machine.SetTileKind(tile, (byte)(behavior ?? KindFor(tile) ?? (TileBehavior)_kinds[tile]));
        }
    }

    /// Opens or shuts a staircase (up or down). A shut one is a wall; what is seen of it is the caller's.
    public void OpenStairs(bool up, bool open)
    {
        if (up ? !Storey.HasUp : !Storey.HasDown)
        {
            return;
        }
        var (x, y) = up ? Storey.Up : Storey.Down;
        for (int ty = y - 1; ty < y + 4; ty++)
        {
            for (int tx = x; tx < x + 4; tx++)
            {
                Tile(ty * 64 + tx, open ? null : TileBehavior.Solid);
            }
        }
        if (open && _tower.Shown == this)
        {
            Machine.MarkStairs(x, y);
        }
    }

    /// A square of 32 x 32 pixels of the platform falls away (left upper corner, a multiple of 8). Only on open platforms.
    public void Break(int x, int y) => Platform?.Break(x, y);

    /// Such a square comes up again (after some frames).
    public void Rise(int x, int y, int after = 0) => Platform?.Rise(x, y, after);

    /// The garden grows over the platform from this place on. Record.Open is set, so it stays.
    public void Grow(int x, int y) => Platform?.Grow(x, y);

    /// This floor's own random numbers for a purpose ("foes"): the same tower gives the same numbers, whatever others take.
    public Rng Random(string purpose) => new(_tower.Climb.Seed, Number, Rng.Purpose(purpose));

    // ---- for the builder and the platform

    private byte[] _kinds = new byte[4096];   // what the game's own tiles do, as it drew them

    internal IEnumerable<KeyValuePair<int, TileBehavior?>> Changed => _changed;

    internal void Built(TowerView.Level level, byte[] kinds)
    {
        _level = level;
        _level.Mist = Storey.Trick == Trick.Cloud && Storey.Bells.Count > 0 ? 1 : 0;
        _kinds = kinds;
    }

    /// What its tiles do, over what the game says of them: Triforge does it as the room is ready, but not after a state (Tower.ReadyAgain).
    internal void KindsAgain()
    {
        for (int tile = 0; tile < 4096; tile++)
        {
            if ((_changed.GetValueOrDefault(tile) ?? KindFor(tile)) is { } kind)
            {
                Machine.SetTileKind(tile, (byte)kind);
            }
        }
    }

    /// What a tile does when nobody has changed it; null: what the game's own tile does.
    internal TileBehavior? KindFor(int tile)
    {
        if (Number == 0)
        {
            return Yard.Kind(Storey, tile);
        }
        int x = tile & 63, y = tile >> 6;
        bool Over((int X, int Y) stairs) => x - stairs.X is >= 0 and < 4;
        if (Number == 1 && Over(Storey.Down) && y - Storey.Down.Y is >= -1 and < 4)
        {
            return TileBehavior.Solid;   // (below it is no floor, only the castle: he came in by its door)
        }
        if (y == Storeys.Top - 1 && (Over(Storey.Up) || Over(Storey.Down)))
        {
            if (Number == 1 && Over(Storey.Down))
            {
                return TileBehavior.Floor;   // (out of the castle's door: Opening)
            }
            return null;
        }
        if (Storey.Blocked.Contains(tile))
        {
            return TileBehavior.Solid;
        }
        if (Storey.M[tile] is Storey.Air or Storey.Pit || Storey.Rim.Contains(tile) || Storey.Foot.Contains(tile) && _kinds[tile] == 0)
        {
            return Storey.Porch.Contains(tile) ? TileBehavior.Floor : TileBehavior.Pit;
        }
        if (Storey.Carries(tile) is > 0 and var carries)
        {
            return (TileBehavior)carries;   // (a belt, ice)
        }
        if (Storey.Stolen?.KindAt(tile) is { } outdoors)
        {
            return outdoors;   // (bushes, water, grass of a piece of Hyrule)
        }
        if (Storey.Solid.Contains(tile) && HasGarden)
        {
            return TileBehavior.Solid;
        }
        return StoreyDraw.Own(Storey, tile) ? (TileBehavior)_kinds[tile] : null;
    }

    // trees and hedges stand here: always, or on a platform once the garden has grown
    private bool HasGarden => Platform?.Grown ?? true;

    /// Works out again where he can stand.
    internal void Restand()
    {
        var free = new bool[4096];
        for (int t = 0; t < 4096; t++)
        {
            free[t] = Number == 0
                ? Yard.IsFree(t)
                : Storey.M[t] == Storey.Floor && !Storey.Rim.Contains(t) && !(HasGarden && Storey.Solid.Contains(t)) && !Storey.Body.Contains(t) && !Storey.Blocked.Contains(t) && _kinds[t] is 0 or 0x22 or 0x3a or 0x3b;
        }
        var stand = new bool[4096];
        for (int y = 0; y < 63; y++)
        {
            for (int x = 0; x < 63; x++)
            {
                int t = y * 64 + x;
                stand[t] = free[t] && free[t + 1] && free[t + 64] && free[t + 65];
            }
        }
        _stand = stand;
        Ground++;
    }

    /// Goes up whenever the ground changes: who keeps a way over this floor looks for it again (Brains/Ways).
    public int Ground { get; private set; }

    internal void ForgetPicture()
    {
        Platform?.Whole();
        _level = null;
        Platform = null;
    }

    private static FloorKind KindOf(int number, Storey storey)
    {
        return storey.Name switch
        {
            "courtyard" => FloorKind.Courtyard,
            _ => number == 95 ? FloorKind.Garden : number == 100 ? FloorKind.Roof : number % 10 == 0 ? FloorKind.Boss : number % 10 == 5 ? FloorKind.Captain : number % 10 == 4 ? FloorKind.Treasure : FloorKind.Rooms,
        };
    }
}
