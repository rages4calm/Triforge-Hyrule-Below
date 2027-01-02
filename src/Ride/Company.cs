using Triforge.Api;

namespace HyruleBelow;

/// Several Links on one ride: the one the game follows is where the ride says, the others are beside him. They come from
/// where they stood, keep a little distance on the way, and where the ground is near they stand beside each other.
internal static class Company
{
    private static readonly (float X, float Y)[] s_from = new (float, float)[Crew.Most];
    private static readonly (int X, int Y)[] s_beside = [(-17, 2), (17, 2), (0, 15), (0, -15), (-17, 14), (17, 14)];
    private static readonly (float X, float Y)[] s_air = [(-23, -7), (23, -3), (1, -25)];
    private static readonly Dictionary<(ModImage, PlayerColor, PlayerColor), ModImage> s_dressed = new();

    /// A ride or a scene has the picture: one for all of them, by the game's own camera, as through a door.
    public static bool IsOnePicture { get; private set; }

    /// This is the one place for it. (The game cannot do it yet: until then the scenes are drawn where all of them look.)
    public static void OnePicture(bool on) => IsOnePicture = false;

    /// They set off: where each of them stands now, from the one the game follows.
    public static void Starts()
    {
        if (!Crew.IsMany)
        {
            return;
        }
        for (int k = 0; k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            s_from[k] = (Math.Clamp(one.X - Game.Link.X, -240, 240), Math.Clamp(one.Y - Game.Link.Y, -200, 200));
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

    /// Where he stood as they set off, from the one in the middle.
    public static (float X, float Y) Stood(int who) => s_from[who];

    /// Where he is in the air, from the one in the middle. frame: since they set off; end: 1 as they arrive.
    public static (float X, float Y) InTheAir(int number, int who, int frame, float end)
    {
        float t = Scene.Smooth(frame / 44f), near = 1 - Scene.Smooth((end - .8f) / .2f);
        var (sx, sy) = s_air[number];
        var (bx, by) = s_beside[number];
        (sx, sy) = (bx + (sx - bx) * near + 3 * near * MathF.Sin(frame * .17f + number * 2.1f), by + (sy - by) * near + 3 * near * MathF.Sin(frame * .13f + number * 1.3f));
        return (s_from[who].X + (sx - s_from[who].X) * t, s_from[who].Y + (sy - s_from[who].Y) * t);
    }

    /// They are there: each of the others beside him, where there is ground to stand on (the game puts them all on one spot).
    public static void Arrive(Floor floor)
    {
        if (!Crew.IsMany)
        {
            return;
        }
        var (x, y) = (Game.Link.X, Game.Link.Y);
        int next = 0;
        foreach (var (_, _, one) in Others.ToList())
        {
            var at = (X: 0, Y: 0);
            while (next < s_beside.Length && at == (0, 0))
            {
                var (dx, dy) = s_beside[next++];
                int rx = x + dx - floor.ToWorldX(0), ry = y + dy - floor.ToWorldY(0);
                if (floor.Stand(rx, ry + 8) && floor.Stand(rx - dx / 2, ry + 8 - dy / 2))
                {
                    at = (dx, dy);
                }
            }
            one.Do(link => (link.X, link.Y) = (x + at.X, y + at.Y));
        }
    }

    /// A picture of the one the game follows, in the clothes of another one.
    public static ModImage Dressed(ModImage image, LinkPlayer one)
    {
        var mine = Game.Players.Current;
        if (one.Color == mine.Color || one.IsCurrent)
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
        // (the same head in both colours says what becomes of each of them)
        var from = mine.Head.GetPixels();
        var to = one.Head.GetPixels();
        var map = new Dictionary<uint, uint>();
        for (int k = 0; k < Math.Min(from.Length, to.Length); k++)
        {
            if (from[k] >> 24 != 0 && from[k] != to[k])
            {
                map[Coarse(from[k])] = to[k];
            }
        }
        return s_dressed[(image, mine.Color, one.Color)] = image.Recolor(c => c >> 24 != 0 && map.TryGetValue(Coarse(c), out uint now) ? now : c);

        static uint Coarse(uint c) => c & 0xf8f8f8;
    }

    public static ActorPicture Dressed(ActorPicture look, LinkPlayer one) => look == null ? null : look with { Image = Dressed(look.Image, one) };
}
