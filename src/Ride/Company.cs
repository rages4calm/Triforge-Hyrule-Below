using Triforge.Api;

namespace HyruleBelow;

/// Several Links on one ride: the one the game follows is where the ride says, the others are beside him. They come from
/// where they stood, keep a little distance on the way, and where the ground is near they stand beside each other.
internal static class Company
{
    private static readonly (float X, float Y)[] s_from = new (float, float)[Crew.Most];
    private static readonly (int X, int Y)[] s_at = new (int, int)[Crew.Most];
    private static readonly (int X, int Y)[] s_beside = [(-17, 2), (17, 2), (0, 15), (0, -15), (-17, 14), (17, 14), (-17, 0), (17, 0), (-17, -8), (17, -8), (-32, 0), (32, 0), (0, 24), (0, -24)];
    private static readonly (float X, float Y)[] s_air = [(-23, -7), (23, -3), (1, -25)];
    private static readonly Dictionary<(ModImage, PlayerColor, PlayerColor), ModImage> s_dressed = new();

    /// A ride or a scene has the picture: one for all of them, by the game's own camera, as through a door.
    public static bool IsOnePicture { get; private set; }

    /// This is the one place for it. (The game cannot do it yet: until then the scenes are drawn where all of them look.)
    public static void OnePicture(bool on)
    {
        on &= Tower.Now?.Part<Visitors>() is not { IsOn: true };   // (a landlord sees the whole floor from far away, on the stairs too)
        if (on != IsOnePicture)
        {
            Game.Players.ShareOnePicture = IsOnePicture = on;
            Tower.Now?.Scene?.ShiftAgain();
        }
    }

    /// They set off: where each of them stands now, from the one the game follows.
    /// pit: he has sunk into it already, and the game keeps his height in word 0x51.
    public static void Starts(bool pit)
    {
        if (!Crew.IsMany)
        {
            return;
        }
        int y = pit ? Game.Memory.Word(0x51) : Game.Link.Y;
        for (int k = 0; k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            s_at[k] = (one.X, one.IsCurrent ? y : one.Y);
            s_from[k] = (Math.Clamp(one.X - Game.Link.X, -240, 240), one.IsCurrent ? 0 : Math.Clamp(one.Y - y, -200, 200));
        }
    }

    /// The others, each with his number among them (0 to 2). Those who only watch stay out of it.
    public static IEnumerable<(int Number, int Who, LinkPlayer One)> Others
    {
        get
        {
            int number = 0;
            for (int k = 0; Crew.IsMany && k < Crew.Count; k++)
            {
                if (!Crew.All[k].IsCurrent && !Crew.All[k].IsSpectator)
                {
                    yield return (number++, k, Crew.All[k]);
                }
            }
        }
    }

    /// Where he stood as they set off, room pixels of that floor. One player alone: x, y.
    public static (int X, int Y) Stood(LinkPlayer one, Floor from, int x, int y) => Crew.IsMany ? (s_at[one.Number - 1].X - from.ToWorldX(0), s_at[one.Number - 1].Y - from.ToWorldY(0)) : (x, y);

    /// One of those who are in a scene beside the one it is about, as he was when it began (room pixels).
    public sealed record Fellow(int Number, LinkPlayer One, int X, int Y, Facing Way, ActorPicture First);

    public static List<Fellow> Fellows(Floor from, LinkPlayer but)
    {
        var all = new List<Fellow>();
        for (int k = 0; Crew.IsMany && k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if (one.Number != but.Number && !one.IsSpectator)
            {
                all.Add(new Fellow(all.Count, one, one.X - from.ToWorldX(0), one.Y - from.ToWorldY(0), one.Facing, Crew.PictureOf(one)));
            }
        }
        return all;
    }

    /// Who of them has walked out into the air, past the roof's edge; null: nobody.
    public static LinkPlayer OverTheEdge(Floor floor) => Crew.One(() => floor.LinkAt is var (x, y) && Opening.InTheAir(floor, x, y));

    /// Where he is in the air, from the one in the middle. frame: since they set off; end: 1 as they arrive.
    public static (float X, float Y) InTheAir(int number, int who, int frame, float end)
    {
        float t = Scene.Smooth(frame / 44f), near = 1 - Scene.Smooth((end - .8f) / .2f);
        var (sx, sy) = s_air[number];
        var (bx, by) = s_beside[number];
        (sx, sy) = (bx + (sx - bx) * near + 3 * near * MathF.Sin(frame * .17f + number * 2.1f), by + (sy - by) * near + 3 * near * MathF.Sin(frame * .13f + number * 1.3f));
        return (s_from[who].X + (sx - s_from[who].X) * t, s_from[who].Y + (sy - s_from[who].Y) * t);
    }

    private static int s_wait, s_count;

    /// Each frame: where a floor was entered without a ride, and where somebody joins, the game puts them on one spot with
    /// him, some time later.
    public static void Spread(Floor floor)
    {
        int count = Crew.Count;
        s_wait = count > s_count && count > 1 ? 90 : s_wait;
        s_count = count;
        if (s_wait <= 0 || count < 2)
        {
            return;
        }
        s_wait--;
        foreach (var one in Crew.Standing.ToList())
        {
            var (x, y) = (one.X, one.Y);
            (int X, int Y)[] places = null;
            int next = 0;
            foreach (var (_, _, other) in Others.ToList())
            {
                if (other.Number != one.Number && other.X == x && other.Y == y && Crew.Stands(other))
                {
                    places ??= Beside(floor, x - floor.ToWorldX(0), y - floor.ToWorldY(0));
                    var (dx, dy) = places[next++];
                    other.Do(link => (link.X, link.Y) = (x + dx, y + dy));
                }
            }
        }
    }

    /// Somebody gets up: the game puts him on another one's feet.
    public static void SpreadSoon() => s_wait = Math.Max(s_wait, 30);

    /// They are there: each of the others beside him, where there is ground to stand on. later: the game moves them once more.
    public static void Arrive(Floor floor, bool later = false)
    {
        if (!Crew.IsMany)
        {
            return;
        }
        s_wait = later ? 90 : 0;
        var (x, y) = (Game.Link.X, Game.Link.Y);
        var places = later ? new (int X, int Y)[Crew.Most] : Beside(floor, x - floor.ToWorldX(0), y - floor.ToWorldY(0));
        foreach (var (number, _, one) in Others.ToList())
        {
            one.Do(link => (link.X, link.Y) = (x + places[number].X, y + places[number].Y));
        }
    }

    /// Where the others stand around him there, from him.
    public static (int X, int Y)[] Beside(Floor floor, int x, int y)
    {
        var places = new (int X, int Y)[Crew.Most - 1];
        int next = 0;
        for (int k = 0; k < places.Length; k++)
        {
            while (next < s_beside.Length && places[k] == (0, 0))
            {
                var (dx, dy) = s_beside[next++];
                if (IsFree(dx, dy, k))
                {
                    places[k] = (dx, dy);
                }
            }
        }
        return places;

        // (not at a hole's very rim, and nobody on another one's feet)
        bool IsFree(int dx, int dy, int so)
        {
            for (int k = 0; k < so; k++)
            {
                if (Math.Abs(places[k].X - dx) < 12 && Math.Abs(places[k].Y - dy) < 12)
                {
                    return false;
                }
            }
            return floor.Stand(x + dx, y + dy + 8) && floor.Stand(x + dx / 2, y + 8 + dy / 2)
                && floor.IsFirmNow(x + dx, y + dy + 8);
        }
    }

    /// A picture of the one the game follows (or of another one: of), in the clothes of this one.
    public static ModImage Dressed(ModImage image, LinkPlayer one, LinkPlayer of = null)
    {
        var mine = of ?? Game.Players.Current;
        if (one.Color == mine.Color)
        {
            return image;
        }
        if (s_dressed.TryGetValue((image, mine.Color, one.Color), out var known))
        {
            return known;
        }
        if (s_dressed.Count > 400)
        {
            s_dressed.Clear();
        }
        var map = Colors(mine, one);
        return s_dressed[(image, mine.Color, one.Color)] = image.Recolor(c => c >> 24 != 0 && Becomes(map, c) is > 0 and var now ? now : c);
    }

    private static readonly Dictionary<(PlayerColor, PlayerColor), Dictionary<uint, uint>> s_colors = new();

    private static uint Coarse(uint c) => c & 0xf8f8f8;

    // (a head's colours and those of the whole Link are rounded a little differently); 0: it stays
    private static uint Becomes(Dictionary<uint, uint> map, uint c)
    {
        if (map.TryGetValue(Coarse(c), out uint now))
        {
            return now;
        }
        foreach (var (from, to) in map)
        {
            if (Math.Abs((int)(from & 255) - (int)(c & 255)) <= 16 && Math.Abs((int)(from >> 8 & 255) - (int)(c >> 8 & 255)) <= 16 && Math.Abs((int)(from >> 16 & 255) - (int)(c >> 16 & 255)) <= 16)
            {
                return to;
            }
        }
        return 0;
    }

    // what becomes of each of his colours; the same head in both says it of his cap
    private static Dictionary<uint, uint> Colors(LinkPlayer mine, LinkPlayer one)
    {
        if (!s_colors.TryGetValue((mine.Color, one.Color), out var map))
        {
            map = s_colors[(mine.Color, one.Color)] = new();
            Learn(map, mine.Head, one.Head);
        }
        return map;
    }

    private static bool Learn(Dictionary<uint, uint> map, ModImage mine, ModImage his)
    {
        if (mine.Width != his.Width || mine.Height != his.Height)
        {
            return false;
        }
        var from = mine.GetPixels();
        var to = his.GetPixels();
        for (int k = 0; k < from.Length; k++)
        {
            if (from[k] >> 24 != to[k] >> 24)
            {
                return false;
            }
        }
        int had = map.Count;
        for (int k = 0; k < from.Length; k++)
        {
            if (from[k] >> 24 != 0 && from[k] != to[k])
            {
                map.TryAdd(Coarse(from[k]), to[k]);
            }
        }
        return map.Count > had;
    }

    /// Now and then, while they stand about: two of them drawn alike say what becomes of the rest of his clothes.
    public static void Learn()
    {
        var mine = Game.Players.Current;
        if (Crew.PictureOf(mine) is not { } look)
        {
            return;
        }
        foreach (var (_, _, one) in Others)
        {
            if (one.Color != mine.Color && Crew.PictureOf(one) is { } his && Learn(Colors(mine, one), look.Image, his.Image))
            {
                s_dressed.Clear();
            }
        }
    }

    public static ActorPicture Dressed(ActorPicture look, LinkPlayer one, LinkPlayer of = null) => look == null ? null : look with { Image = Dressed(look.Image, one, of) };
}
