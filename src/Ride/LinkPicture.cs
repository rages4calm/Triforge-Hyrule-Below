using Triforge.Api;

namespace HyruleBelow;

/// Link as a picture of our own, for the time in which the game's room and its sprites are hidden.
internal static class LinkPicture
{
    /// How large he is in the air: a little smaller than on the ground.
    public const float InTheAir = .935f;

    private static ActorPicture s_last;

    /// Keeps how the game draws him now. air: without the shadow under his feet.
    public static void Take(bool air) => s_last = Now(air) ?? s_last;

    /// How the game draws him now; null: not at all. air: without the shadow under his feet.
    public static ActorPicture Now(bool air) => air ? Without(shadow: true) : Game.Link.Picture();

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
        var picture = Game.Link.Picture();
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

    /// Into the view's picture; x, y: his body's left upper corner on the screen; size: 1 as the game draws him.
    public static void Paint(Scene scene, float x, float y, float size)
    {
        if (s_last == null)
        {
            return;
        }
        var image = s_last.Image;
        scene.Put(image.GetPixels(), image.Width, image.Height, x + 8 + (s_last.OffsetX - 8) * size, y + 12 + (s_last.OffsetY - 12) * size, size);
    }
}
