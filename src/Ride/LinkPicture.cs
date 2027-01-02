using Triforge.Api;

namespace HyruleBelow;

/// Link as a picture of our own, for the time in which the game's room and its sprites are hidden.
internal static class LinkPicture
{
    /// How large he is in the air: a little smaller than on the ground.
    public const float InTheAir = .935f;

    private static ActorPicture s_last;
    private static LinkPlayer s_whose;   // of several: the one these pictures are of

    /// Keeps how the game draws him now. air: without the shadow under his feet.
    public static void Take(bool air)
    {
        if (Now(air) is { } now)
        {
            (s_last, s_whose) = (now, Game.Players.Current);
        }
    }

    /// How the game draws him now; null: not at all. air: without the shadow under his feet.
    public static ActorPicture Now(bool air) => air ? Without(shadow: true) : Crew.PictureOf(Game.Players.Current);

    /// Only the shadow under his feet; null: he has none now.
    public static ActorPicture ShadowNow() => Without(shadow: false);

    // the pieces that are not wanted are out only while the picture is put together
    private static ActorPicture Without(bool shadow)
    {
        var m = Game.Memory;
        var hidden = new List<(int At, byte Y)>();
        for (int e = 0; e < 128; e++)
        {
            int o = 0x800 + e * 4;
            bool isShadow = m.Byte(o + 2) is 0x6c or 0x28 && (m.Byte(o + 3) & 1) == 0 && (m.Byte(0xa20 + e) & 2) == 0;
            if (isShadow == shadow && m.Byte(o + 1) < 0xf0)
            {
                hidden.Add((o + 1, m.Byte(o + 1)));
                m.SetByte(o + 1, 0xf0);
            }
        }
        var picture = Crew.PictureOf(Game.Players.Current);
        foreach (var (at, y) in hidden)
        {
            m.SetByte(at, y);
        }
        return picture;
    }

    /// In the air he turns over and over and kicks; standing: his own way again. Set Link.Pose to null in the end.
    public static void Tumble(int frame, bool landed)
    {
        var link = Game.Link;
        link.Pose = BodyPose.Walking;
        link.PoseStep = landed ? 0 : frame / 5 % 8;
        link.Facing = landed ? Facing.Down : (frame / 8 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right };
        Take(!landed);
    }

    private static readonly ActorPicture[] s_ways = new ActorPicture[4];   // as he last stood there, down, left, up, right

    /// While he stands about on a floor: keeps how he looks to each side. In a pit the game itself does not draw him.
    public static void Remember()
    {
        int way = Game.Link.Facing switch { Facing.Down => 0, Facing.Left => 1, Facing.Up => 2, _ => 3 };
        if (Crew.IsMany && s_whose != null && !s_whose.IsCurrent)
        {
            Array.Clear(s_ways);
        }
        s_ways[way] = Now(true) ?? s_ways[way];
        s_whose = Game.Players.Current;
    }

    /// In a pit he turns round and round (upright: he hangs quietly), as he was remembered.
    public static void InPit(int frame, bool upright)
    {
        var ways = s_ways.Where(way => way != null).ToArray();
        if (ways.Length > 0)
        {
            s_last = upright ? s_ways[0] ?? ways[0] : ways[frame / 6 % ways.Length];
        }
    }

    /// Into the view's picture; x, y: his body's left upper corner on the screen; size: 1 as the game draws him.
    /// With several Links the others are beside him. frame: since they set off; end: 1 as they arrive.
    public static void Paint(Scene scene, float x, float y, float size, int frame, float end)
    {
        if (s_last == null)
        {
            return;
        }
        if (Crew.IsMany)
        {
            var ways = s_ways.Where(way => way != null).ToArray();
            foreach (var (number, who, one) in Company.Others)
            {
                var (ox, oy) = Company.InTheAir(number, who, frame, end);
                var look = ways.Length > 1 && end < .97f ? ways[(frame / 7 + number + 1) % ways.Length] : s_last;
                look = Company.Dressed(look, one, s_whose);
                scene.Put(look.Image.GetPixels(), look.Image.Width, look.Image.Height, x + ox + 8 + (look.OffsetX - 8) * size, y + oy + 12 + (look.OffsetY - 12) * size, size);
            }
        }
        var image = Crew.IsMany && s_whose != null ? Company.Dressed(s_last.Image, Game.Players.Current, s_whose) : s_last.Image;
        scene.Put(image.GetPixels(), image.Width, image.Height, x + 8 + (s_last.OffsetX - 8) * size, y + 12 + (s_last.OffsetY - 12) * size, size);
    }
}
