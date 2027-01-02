using Triforge.Api;

namespace HyruleBelow;

/// Who walks through the small jokes (Umbrella, LiftGuests, Occupied, IdleChicken, Dizzy, SecretCode): pictures of the player's
/// own game, taken as they are needed, and a few little things drawn here.
internal static class Extras
{
    private static readonly Dictionary<(SpriteId, int, int, bool, bool), ModImage> s_looks = new();

    /// A picture of somebody; null: the game has none. flip: looks the other way. down: upside down.
    public static ModImage Look(SpriteId who, int frame = 0, int direction = 0, bool flip = false, bool down = false)
    {
        if (s_looks.TryGetValue((who, frame, direction, flip, down), out var look))
        {
            return look;
        }
        try
        {
            look = Game.Sprites[who].Pictures.Frame(frame, direction)?.Image;
            if (look != null && flip)
            {
                look = look.Crop(0, 0, look.Width, look.Height, flipX: true);
            }
            if (look != null && down)
            {
                var from = look.GetPixels();
                int w = look.Width, h = look.Height;
                look = new ModImage(w, h, Enumerable.Range(0, w * h).Select(i => from[(h - 1 - i / w) * w + i % w]).ToArray());
            }
        }
        catch (Exception e)
        {
            Tower.Say($"no picture of {who}: {e.Message}");
        }
        return s_looks[(who, frame, direction, flip, down)] = look;
    }

    private static uint C(int r, int g, int b) => GardenArt.C(r, g, b);

    private static readonly uint s_line = C(32, 24, 40);

    /// 29 x 30: open, its stick's lower end is where a hand holds it (14, 29).
    public static readonly ModImage Umbrella = MakeUmbrella();

    private static ModImage MakeUmbrella()
    {
        var pad = new GardenArt.Pad(29, 30);
        pad.Box(13, 10, 3, 19, s_line).Box(14, 10, 1, 18, C(232, 200, 136)).Box(11, 27, 3, 3, s_line).Box(12, 27, 1, 2, C(232, 200, 136));
        var red = C(216, 48, 56);
        for (int y = 0; y < 14; y++)
        {
            for (int x = 0; x < 29; x++)
            {
                float dx = (x - 14) / 14.4f, dy = (13 - y) / 12f, far = dx * dx + dy * dy;
                // the lower edge hangs in four small arches
                float hem = 13 - 3 * MathF.Abs(MathF.Sin((x + .5f) / 29 * 4 * MathF.PI));
                if (far > 1 || y > hem)
                {
                    continue;
                }
                bool edge = far > .84f || y > hem - 1.2f;
                float panel = MathF.Asin(Math.Clamp(dx / MathF.Sqrt(Math.Max(.05f, 1 - dy * dy)), -1, 1)) / MathF.PI + .5f;
                uint color = (int)(panel * 5) % 2 == 0 ? red : C(248, 240, 216);
                pad.Box(x, y, 1, 1, edge ? s_line : x > 19 ? Numbers.Mix(color, s_line, .22f) : color);
            }
        }
        return pad.Box(13, 0, 3, 2, s_line).Box(14, 0, 1, 2, C(248, 216, 96)).Image();
    }

    /// 9 x 11.
    public static readonly ModImage Egg = new GardenArt.Pad(9, 11).Round(4.5f, 6, 4.5f, 5, s_line).Round(4.5f, 4.5f, 3.6f, 4.5f, s_line)
        .Round(4.5f, 6, 3.5f, 4, C(248, 240, 224)).Round(4.5f, 4.6f, 2.6f, 3.6f, C(248, 240, 224)).Box(3, 3, 1, 2, C(255, 255, 255)).Box(6, 7, 1, 2, C(216, 200, 184)).Image();

    /// 10 x 12: a slip with lines on it.
    public static readonly ModImage Paper = new GardenArt.Pad(10, 12).Box(0, 0, 10, 12, s_line).Box(1, 1, 8, 10, C(248, 244, 224)).Box(2, 3, 6, 1, C(120, 112, 120)).Box(2, 5, 6, 1, C(120, 112, 120))
        .Box(2, 7, 3, 1, C(120, 112, 120)).Box(6, 7, 2, 2, C(208, 48, 48)).Image();

    /// 8 x 14: a green rupee of ours. (The game keeps no picture of its own ones for us.)
    public static readonly ModImage Coin = MakeCoin();

    private static ModImage MakeCoin()
    {
        string[] rows = ["  ####  ", " #wggd# ", "#wgggdd#", "#wgwgdd#", "#wgwgdd#", "#wgwgdd#", "#wgwgdd#", "#wgwgdd#", "#wgwgdd#", "#wgwgdd#", "#wgggdd#", " #ggdd# ", "  #### ", ""];
        return new ModImage(8, 14, Enumerable.Range(0, 112).Select(i => (i % 8 < rows[i / 8].Length ? rows[i / 8][i % 8] : ' ') switch
        {
            '#' => s_line, 'w' => C(200, 248, 192), 'g' => C(72, 200, 88), 'd' => C(24, 128, 64), _ => 0u,
        }).ToArray());
    }

    /// 7 x 7.
    public static readonly ModImage Star = MakeStar();

    private static ModImage MakeStar()
    {
        string[] rows = ["   y   ", "   y   ", "yyywyyy", " ywwwy ", "  yyy  ", " yy yy ", " y   y "];
        return new ModImage(7, 7, Enumerable.Range(0, 49).Select(i => rows[i / 7][i % 7] switch { 'y' => C(248, 208, 64), 'w' => C(255, 252, 216), _ => 0u }).ToArray());
    }

    public static readonly ModImage Feather = new(4, 2, [0xfffffafa, 0xfffffafa, 0xfffffafa, 0xfffffafa, 0, 0xffe2bec4, 0xffe2bec4, 0]);

    /// A bubble over a place of the room (its middle and its lower edge), kept inside the picture.
    public static void Bubble(Floor floor, string text, float x, float bottom, uint color = Numbers.White)
    {
        if (Tower.Now.Part<Visitors>().IsOn)
        {
            return;   // (who stands there is played by the computer)
        }
        var sign = GardenArt.Sign(text, color);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX((int)x - sign.Width / 2), sign.Width), floor.ToWorldY((int)bottom - sign.Height), 3);
    }

    /// A foe is near enough that nothing should be funny now. (Traps and the like count too.)
    public static bool Danger(int far = 130)
    {
        var link = Game.Link;
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.IsAlive && foe.Kind == ActorKind.Enemy && Math.Abs(foe.X - link.X) < far && Math.Abs(foe.Y - link.Y) < far)
            {
                return true;
            }
        }
        return false;
    }

    /// One more of this in the climb; how many it are now.
    public static int Count(string note) => Tower.Now.Climb.Notes[note] = Tower.Now.Climb.Notes.GetValueOrDefault(note) + 1;
}
