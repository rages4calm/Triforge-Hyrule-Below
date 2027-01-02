using Triforge.Api;

namespace HyruleBelow;

/// Somebody who was at home there when it was taken: his picture, what he says one after the other, and what he says once the
/// floor's foes are gone.
internal sealed record Resident(SpriteId Look, int Frame, string[] Says, string Later);

/// A piece of Hyrule that may stand on a floor (Special.Stolen): where it is cut out, what its edges are closed with, who lives
/// there. The maps themselves are never in here: they are read from the player's own game. Pure, for any thread, but Draw.
internal sealed class StolenPlace
{
    public string Name { get; init; }

    /// What the thief wrote on the label.
    public string Label { get; init; }

    public bool Dark { get; init; }

    /// "x,y,w,h" in map tiles of 16 pixels of the whole world (256 x 256), then what is changed so that every edge is closed and nothing is
    /// cut in two: "C sx,sy,w,h > x,y" lays other tiles of the same world there, "F sx,sy > x,y,w,h" fills with one of them.
    public string Cut { get; init; }

    /// The map tiles it was composed of, as one number: another map (a changed game) has other things there, and then it stays where it is.
    public uint Sum { get; init; }

    public SpriteId[] Foes { get; init; }
    public Resident[] Residents { get; init; }

    private readonly Lazy<Map> _map;
    private TilePatch _patch;
    private uint[] _pixels;

    private sealed record Map(int X, int Y, int W, int H, (int X, int Y)[] From, ushort[] Blocks, bool Same);

    public StolenPlace() => _map = new(Read);

    /// Where it is missing in the land, in pixels.
    public (int X, int Y, int W, int H) Hole => (_map.Value.X * 16, _map.Value.Y * 16, _map.Value.W * 16, _map.Value.H * 16);

    /// The hole with what stands round it, on the land's grid of 64 (LandView.Change wants it so): all of this is drawn again.
    public (int X, int Y, int W, int H) Ground
    {
        get
        {
            const int Edge = 28;
            var (x, y, w, h) = Hole;
            int left = Math.Max(0, (x - Edge) / 64 * 64), top = Math.Max(0, (y - Edge) / 64 * 64);
            return (left, top, Math.Min(LandView.Side, (x + w + Edge + 63) / 64 * 64) - left, Math.Min(LandView.Side, (y + h + Edge + 63) / 64 * 64) - top);
        }
    }

    private bool Touches(StolenPlace other)
    {
        var (x, y, w, h) = Ground;
        var (ox, oy, ow, oh) = other.Ground;
        return x < ox + ow && ox < x + w && y < oy + oh && oy < y + h;
    }

    /// Not in one tower with that one: the same spot on the other side, or its neighbour (two holes in one another are no neat holes).
    public bool Forbids(StolenPlace other) => other == this || Touches(other);

    /// Its size in tiles of 8 pixels.
    public int Width => _map.Value.W * 2;
    public int Height => _map.Value.H * 2;

    /// It is there in this game as it was when it was chosen.
    public bool IsThere => _map.Value.Same;

    /// What one of its tiles does outdoors.
    public int KindAt(int x, int y)
    {
        var map = _map.Value;
        return Game.World.Overworld.Map16Behaviors(map.Blocks[y / 2 * map.W + x / 2])[y % 2 * 2 + x % 2];
    }

    private Map Read()
    {
        var parts = Cut.Split('|');
        int[] Numbers(string text) => text.Split(',').Select(int.Parse).ToArray();
        var size = Numbers(parts[0]);
        int w = size[2], h = size[3];
        var from = new (int X, int Y)[w * h];
        for (int i = 0; i < from.Length; i++)
        {
            from[i] = (size[0] + i % w, size[1] + i / w);
        }
        foreach (string part in parts.Skip(1))
        {
            var (a, b) = (Numbers(part[1..part.IndexOf('>')]), Numbers(part[(part.IndexOf('>') + 1)..]));
            bool fill = part[0] == 'F';
            int cw = fill ? b[2] : a[2], ch = fill ? b[3] : a[3];
            for (int i = 0; i < cw * ch; i++)
            {
                int x = b[0] + i % cw, y = b[1] + i / cw;
                if (x < w && y < h)
                {
                    from[y * w + x] = fill ? (a[0], a[1]) : (a[0] + i % cw, a[1] + i / cw);
                }
            }
        }
        var blocks = new ushort[from.Length];
        var screens = new Dictionary<AreaId, int[,]>();
        uint sum = 2166136261;
        for (int i = 0; i < from.Length; i++)
        {
            var area = AreaOf(from[i]);
            if (!screens.TryGetValue(area, out var screen))
            {
                screens[area] = screen = Game.World.Overworld.GameScreenMap(area);
            }
            blocks[i] = (ushort)screen[from[i].Y % 32, from[i].X % 32];
            sum = unchecked((sum ^ blocks[i]) * 16777619);
        }
        return new Map(size[0], size[1], w, h, from, blocks, sum == Sum);
    }

    private AreaId AreaOf((int X, int Y) at) => (AreaId)((Dark ? 64 : 0) + at.Y / 32 * 8 + at.X / 32);

    /// The same piece as scenery for the game, and as a picture for the view (Width * 8 pixels wide). Draw makes both, on the game's own thread.
    public TilePatch Patch => _patch;
    public uint[] Pixels => _pixels;

    public void Draw()
    {
        if (_pixels != null)
        {
            return;
        }
        var map = _map.Value;
        var patch = new TilePatch(TileLook.Of(AreaOf((map.X, map.Y))), map.W * 2, map.H * 2);
        for (int i = 0; i < map.From.Length; i++)
        {
            int x = i % map.W * 2, y = i / map.W * 2;
            var look = TileLook.Of(AreaOf(map.From[i]));
            patch.Lay(x, y, (OverworldTile)map.Blocks[i]);
            for (int q = 0; q < 4 && look != patch.Look; q++)
            {
                patch.SetLook(x + q % 2, y + q / 2, look);
            }
        }
        // what he may cut and lift stays loose; a fence, a board and the turf do not
        for (int i = 0; i < map.From.Length; i++)
        {
            int x = i % map.W * 2, y = i / map.W * 2;
            if (patch.LooseAt(x, y) is LooseKind.Sign or LooseKind.Peg or LooseKind.Soil)
            {
                patch.ClearLoose(x, y);
            }
        }
        _patch = patch;
        _pixels = patch.Picture().GetPixels();
    }
}

/// All the places, and which one stands on which floor. Pure logic: the same tower, the same places.
internal static partial class StolenPlaces
{
    public static StolenPlace Named(string name) => Array.Find(All, p => p.Name == name);

    /// From a walled floor the land is seen beside the tower, when he stands at its west or east end: these two strips of it, in its pixels
    /// (as Scene and TowerView show it). A place in there is taken more often, for then he can see where it is missing.
    private static ((int From, int To) West, (int From, int To) East, int Top, int Bottom) Seen(int floor) => floor switch
    {
        < 20 => ((1366, 1670), (2426, 2730), 1146, 2014),
        < 40 => ((1068, 1536), (2560, 3028), 1272, 2454),
        < 60 => ((747, 1390), (2705, 3348), 1319, 2837),
        < 80 => ((386, 1228), (2867, 3710), 897, 2795),
        _ => ((3, 1056), (3040, 4093), 389, 2691),
    };

    private static int Weight(StolenPlace place, int floor)
    {
        var (x, y, w, h) = place.Hole;
        var (west, east, top, bottom) = Seen(floor);
        int Wide((int From, int To) strip) => Math.Max(0, Math.Min(x + w, strip.To) - Math.Max(x, strip.From));
        int seen = Math.Max(Wide(west), Wide(east)) * Math.Max(0, Math.Min(y + h, bottom) - Math.Max(y, top)) * 100 / (w * h);
        return seen >= 50 ? 8 : seen > 20 ? 4 : 1;
    }

#if LAB
    internal static string Only;   // HB_PLACE=name: this one on every such floor
#endif

    /// The piece of a floor (12, 32: of the Light World; 52, 72, 92: of the Dark World), never the same spot twice in a tower. Null: this game has
    /// other maps. Whether the floor is one of those is not asked here (Specials.Of).
    public static StolenPlace For(ulong seed, int floor)
    {
#if LAB
        if (Only != null)
        {
            return Named(Only);
        }
#endif
        var all = All.Where(p => p.IsThere).ToList();
        for (int f = 12; ; f += 20)
        {
            var left = all.Where(p => p.Dark == f > 50).ToList();
            if (left.Count == 0)
            {
                return null;
            }
            int at = new Rng(seed, f, Rng.Purpose("stolen")).Below(left.Sum(p => Weight(p, f))), k = 0;
            while (at >= Weight(left[k], f))
            {
                at -= Weight(left[k++], f);
            }
            if (f >= floor)
            {
                return left[k];
            }
            var taken = left[k];
            all.RemoveAll(taken.Forbids);
        }
    }
}
