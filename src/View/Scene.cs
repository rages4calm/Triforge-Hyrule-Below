using System.Diagnostics;
using Triforge.Api;

namespace HyruleBelow;

/// The picture behind and between the rooms: Hyrule far below, the tower's body, the clouds, for one height at a time.
/// The Tower calls, each frame: Clear, Eye, then Stand (or the trip's own Look), Render, Draw.
/// The view's pixels are the tower's: a room pixel plus the floor's OffX and OffY.
internal sealed class Scene
{
    /// The picture that is drawn, from the left upper corner of the game's own 256 x 224 (room for the wide screen's sides).
    /// With several Links it is larger: the room's picture stands back to show them all, or each of them has one of his own
    /// somewhere in the room. Then there is still one eye only, over the middle of all that is seen (Fit).
    public static int Width { get; private set; } = 576;
    public static int Height { get; private set; } = 256;
    public static int Left { get; private set; } = -160;
    public static int Top { get; private set; } = -8;
    private const int Strip = 32;

    /// How wide the picture of several Links can get on this screen: it stands back to twice as much. 832 at 16:9, 1152 at 21:9.
    /// (Only the columns that are seen are worked out, See: a wide picture costs its time while it is one.)
    public static int Widest
    {
        get
        {
            int wide = 2 * (256 + 2 * Game.Graphics.View.Current.Sides);
            // (at 16:9 the last ten pixels on each side show only to one who watches from afar: a landlord, or the tower's hand)
            return wide <= 864 ? s_afar || Tower.Now?.Part<Visitors>() is { IsOn: true } ? 864 : 832 : wide + Strip - 1 & ~(Strip - 1);
        }
    }

    // the tower's place on the land: beside the castle's front garden at the bottom, over the middle of Hyrule at the top
    private const float TowerX = 2048, HighTowerY = 2900;
    public const float LowTowerY = 1730;

    /// How far under the middle of the picture everything runs together: standing, and on the way down beside the wall.
    public const float Vanish = 170, VanishBeside = 70;

    // layers of clouds: their height in floors, their size, how much of the sky they cover
    private static readonly (float High, float Size, float Much)[] s_clouds = [(16, 7f, .16f), (31, 9f, .20f), (46, 12f, .30f)];

    // how many times smaller the land is than the game's own picture, by floor: the storeys' true depth at first, then
    // about the same share more on every floor, at the top all of Hyrule
    private static readonly (float High, float Times)[] s_far =
    [
        (0, 1.08f), (1, 1.22f), (2, 1.37f), (4, 1.66f), (6, 1.95f), (8, 2.20f), (10, 2.42f), (15, 2.85f), (20, 3.22f), (30, 3.86f),
        (40, 4.55f), (50, 5.30f), (60, 6.10f), (70, 6.98f), (80, 7.90f), (90, 8.82f), (100, 9.75f), (110, 10.6f),
    ];

    private uint[] _pixels = new uint[576 * 256];
    private uint[] _part = new uint[576 * Strip];
    private byte[] _kind = new byte[576 * Strip];
    private int _shift;
    private bool _stands;              // the picture lies under the floor they stand on (else it is a ride's)
    private int _apart;                // frames since each of them has a picture of his own again
    private static bool s_afar;        // one of them has a picture of his own that stands back (the tower's hand)
    private (int X, int Y, int Width, int Height) _seen;   // of several Links: all that is seen of the room, world pixels
    private (int X, int Y) _before;   // the game's camera when that was seen
    private (int X, int Y) _away;     // the middle of it from the game's camera

    public Scene()
    {
        Land = new LandView(World(0), World(0x40));
        View = new TowerView(Land);
    }

    public LandView Land { get; }
    public TowerView View { get; }

    /// How far the wide camera has moved this frame's picture.
    public int Shift => Many ? _away.X : _shift;

    // several Links, each with a view of his own or all in one that stands back (not on a ride or in a scene: there it is as with one)
    // Several Links, or a landlord who sees the whole floor from above: the picture is as large as the game can show it.
    public static bool Wide => Crew.IsMany || Tower.Now?.Part<Visitors>() is { IsOn: true };
    private static bool Many => Wide && !Company.IsOnePicture;

    /// Several players, and each has a picture of his own. (A landlord's guests are several too, and he sees them all in his.)
    public static bool EachHisOwn => Crew.IsMany && !Game.Players.InOnePicture && Tower.Now?.Part<Visitors>() is not { IsOn: true };

#if LAB
    internal static (float X, float Y) Pan;   // HB_PAN=1: the eye wanders by itself
#endif

    /// How long the last picture took to make, and to give to the game (for the tests, in ticks).
    internal long[] Cost { get; } = new long[2];

    /// The last picture (Width x Height, 0xAABBGGRR), for the tests.
    public uint[] Pixels => _pixels;

    private static uint[] World(int first)
    {
        var px = new uint[4096 * 4096];
        for (int id = 0; id < 64; id++)
        {
            var area = Game.Graphics.AreaPicture((AreaId)(first + id), 0, 0, 32, 32).GetPixels();
            for (int y = 0; y < 512; y++)
            {
                Array.Copy(area, y * 512, px, (id / 8 * 512 + y) * 4096 + id % 8 * 512, 512);
            }
        }
        return px;
    }

    public void Clear(int frame)
    {
        View.Things.Clear();
        View.Simple = Options.Simple;
        View.Time = frame / 60f;
        _stands = false;
        Fit(Wide);
        ShiftAgain();
    }

    // one size for one Link and one for several: a new one costs a frame
    private void Fit(bool many)
    {
        if (many)
        {
            _seen = Game.World.View;
            _apart = Company.IsOnePicture ? 0 : _apart + 1;
            if (_apart is > 0 and < 5 && !Game.Players.InOnePicture && Tower.Now is { Shown: { } floor } tower && tower.Part<Hand>().IsAfar)
            {
                Opens(floor);
            }
            s_afar = _seen.Width > 640 && !Game.Players.InOnePicture;
            _away = (_seen.X + _seen.Width / 2 - 128 - _before.X, _seen.Y + _seen.Height / 2 - 112 - _before.Y);
        }
        int widest = Widest, high = EachHisOwn ? 576 : 480;   // (each with a picture of his own: one is at the upper wall, one at the lower)
        (Width, Height, Left, Top) = many ? (widest, high, 128 - widest / 2, 112 - high / 2) : (576, 256, -160, -8);
        if (_pixels.Length != Width * Height)
        {
            (_pixels, _part, _kind) = (new uint[Width * Height], new uint[Width * Strip], new byte[Width * Strip]);
        }
    }

    // A ride is over, and one of them watches from afar again: at once, a frame before the game says how much that is.
    private void Opens(Floor floor)
    {
        int wide = 2 * (256 + 2 * Game.Graphics.View.Current.Sides), high = 480;
        if (_seen.Width < wide * 7 / 8 || _seen.Height < high * 7 / 8)
        {
            int y = Math.Clamp(_seen.Y + _seen.Height / 2 - high / 2, floor.ToWorldY(-40), floor.ToWorldY(48));
            _seen = (floor.ToWorldX(256) - wide / 2, y, wide, high);
        }
    }

    // where the game's own 256 x 224 would be, were the middle of all that is seen in its middle
    private (int X, int Y) Middle => Many ? (_seen.X + _seen.Width / 2 - 128, _seen.Y + _seen.Height / 2 - 112) : (Game.Camera.X + _shift, Game.Camera.Y);

    /// After the game's camera was moved in this frame.
    public void ShiftAgain() => _shift = Many ? 0 : Machine.CameraShift();

    /// How far the land is, how thick the air, where the clouds hang: one formula from the lawn to the roof, climbing and
    /// falling, so nothing jumps where a ride ends. Below floor 3 the land comes up to the game's own size and sharpness.
    public void Eye(float h)
    {
        var v = View;
        float near = Math.Clamp(h / 3, 0, 1);
        float away = Smooth(h / 60);
        float inside = Smooth((h - 29.5f) / 2.5f) * (1 - Smooth((h - 41) / 3));   // 31 to 40: in the middle of the clouds
        float shut = Math.Clamp((v.Air.Cover - .22f) / .78f, 0, 1);
        v.Depth = h < 1 ? v.F * .22f * Math.Max(0, h) : (Far(h) - 1) * v.F;
        v.Haze = (.30f + .10f * inside) * near;
        v.HazeMore = .30f * near;
        v.Soft = near;
        v.Grey = .14f * near;
        v.Vp = Vanish;
        Land.TowerX = TowerX;
        Land.TowerY = LowTowerY * (1 - away) + HighTowerY * away;

        var clouds = new List<(float High, float Size, float Much)>();
        foreach (var (high, size, much) in s_clouds)
        {
            if (high < h - .3f && (!v.Simple || high == 31))
            {
                clouds.Add((high, size, much + (high is 16 or 31 ? .30f * inside : 0)));
            }
        }
        if (inside > 0)
        {
            clouds.Add((h - 3.1f, 8f, .30f * inside));
            clouds.Add((h - 1.6f, 6.5f, .34f * inside));
        }
        clouds.Sort((a, b) => a.High.CompareTo(b.High));
        v.Clouds = clouds.Select((c, i) => ((h - c.High) * v.Step, c.Size, c.Much + ((i == 0 ? .55f : i == 1 ? .80f : .96f) - c.Much) * shut)).ToArray();
    }

    /// He stands on a floor (or on its stairs): the picture lies exactly behind the game's room.
    public void Stand(Floor floor)
    {
        View.Lift = 0;
        View.Fade = 1;
        View.Moving = floor.Number == 0;   // (out on the lawn everything is ours: the land itself is his floor)
        _stands = true;
        var (x, y) = Many ? (Middle.X - _away.X, Middle.Y - _away.Y) : (Game.Camera.X, Game.Camera.Y);
        Camera(x - floor.ToWorldX(0) + floor.OffX, y - floor.ToWorldY(0) + floor.OffY);
        Floors(floor.Number, floor.Number, false);
    }

    /// The eye over this place: the game's camera in pixels of the tower (a room pixel plus the floor's offset).
    public void Camera(float x, float y)
    {
#if LAB
        (x, y) = (x + Pan.X, y + Pan.Y);
#endif
        View.CamX = x + 128 + Shift;
        View.CamY = y + 113 + (Many ? _away.Y : 0);
    }

    /// Between two floors: up is the higher one of the two the eye is between.
    public void Between(float h, int up)
    {
        View.Moving = true;
        View.Lift = (up - h) * View.Step;
        View.Fade = Smooth((1 - (up - h) - .08f) / .84f);
    }

    /// The whole tower under height h, from floor "up" down: the next floors one by one, the others closer and closer
    /// together down to the lawn, so nothing of it ever jumps into view. all: every floor; else, deep down, only some.
    /// levels: the floors' pictures, when it is not the tower that is climbed now.
    public void Floors(float h, int up, bool all, Func<int, TowerView.Level> levels = null)
    {
        const int near = 6;
        var tower = Tower.Now;
        var v = View;
        v.Levels.Clear();
        v.Stack.Clear();
        if (up == 0)
        {
            v.Levels.Add(Air);
            v.Stack.Add((0, v.Step));
            return;
        }
        float step = v.Step, rest = v.Depth - near * step, bend = rest > 1 ? (h - near) * step / rest : 1;
        float Down(int floor)
        {
            float k = h - floor;
            return k <= near || rest <= 1 ? k * step : near * step + rest * (1 - MathF.Pow(1 - (k - near) / (h - near), bend));
        }
        var shown = new List<int>();
        for (int f = up; f > 0; f--)
        {
            bool needed = up - f < near;
            if (needed || (all && !v.Simple || Builder.IsSample(f) && (!v.Simple || f % 10 == 1)) && (levels != null || tower.Known(f) is { HasPicture: true }))
            {
                shown.Add(f);
            }
        }
        for (int i = 0; i < shown.Count; i++)
        {
            bool last = i + 1 == shown.Count;
            float at = Down(shown[i]);
            v.Levels.Add(levels != null ? levels(shown[i]) : tower[shown[i]].Level);
            v.Stack.Add((at - Down(up), ((last ? v.Depth : Down(shown[i + 1])) - at) / (shown[i] - (last ? 0 : shown[i + 1]))));
        }
        v.EndStairwells();
    }

    // nothing at all: what lies under him on the lawn, above the land
    private static readonly TowerView.Level s_air = TowerView.Make(new uint[512 * 512], new byte[4096]);

    public static TowerView.Level Air => s_air;

    /// Laid over the picture, at a place on the screen (its upper edge is 0), for the display on a ride. The Hud fills it anew each frame.
    public List<(ModImage Picture, int X, int Y)> Over { get; } = new();

    /// seen: only the part of it that can be on the screen now (else all of Pixels).
    public void Render(bool seen = false)
    {
        if (View.Levels.Count == 0)
        {
            Floors(0, 0, false);   // (the first frame after a climb was loaded: nobody has said yet where he is)
        }
        long start = Stopwatch.GetTimestamp();
        See(seen);
        View.Render(_pixels, Width, Height, Left, Top);
        Cost[0] = Stopwatch.GetTimestamp() - start;
        foreach (var (picture, x, y) in Over)
        {
            var px = picture.GetPixels();
            for (int k = 0; k < px.Length; k++)
            {
                int sx = x - Left + k % picture.Width, sy = y - (Game.Graphics.View.Current.Taller ? 8 : 0) - Top + k / picture.Width;
                if (px[k] >> 24 != 0 && (uint)sx < Width && (uint)sy < Height)
                {
                    _pixels[sy * Width + sx] = px[k];
                }
            }
        }
    }

    // the columns and rows that can be on the screen; more around them where the pictures between two frames move them
    private void See(bool only)
    {
        var shape = Game.Graphics.View.Current;
        const int more = 48;
        View.Begin = 0;
        if (Many && only)
        {
            var (x, y) = Middle;
            View.From = Math.Clamp(_seen.X - x - more - Left, 0, Width - 64) & ~7;
            View.To = Math.Clamp(_seen.X + _seen.Width - x + more - Left + 7 & ~7, View.From + 64, Width);
            View.Begin = Math.Clamp(_seen.Y - y - more - Top, 0, Height - 64) & ~(Strip - 1);
            View.Bottom = Math.Clamp(_seen.Y + _seen.Height - y + more - Top, View.Begin + 64, Height);
            return;
        }
        // (a ride may begin in a picture that stood back: it is as large until the room is another)
        int sides = Wide ? Math.Max(shape.Sides, (_seen.Width - 256) / 2) : shape.Sides, rows = Wide ? Math.Max(0, (_seen.Height - 240) / 2) : 0;
        View.From = only ? Math.Clamp(-sides - more - Left, 0, Width - 64) & ~7 : 0;
        View.To = only ? Math.Clamp(256 + sides + more - Left + 7 & ~7, View.From + 64, Width) : Width;
        View.Bottom = only ? Math.Min(Height, (shape.Taller ? 232 : 224) + rows + more - Top) : Height;
        View.Begin = only ? Math.Max(0, -8 - rows - Top) & ~(Strip - 1) : 0;
    }

    /// Gives the picture to the game, behind its room, for this frame. In the pictures between two frames the floor's own
    /// parts go with the room, so they are given once more by themselves, before the rest; out on the lawn that is everything.
    public void Draw(bool lawn = false)
    {
        long start = Stopwatch.GetTimestamp();
        int from = View.From, wide = View.To - from;
        var part = _part.AsSpan(0, wide * Strip);
        var kind = _kind.AsSpan(0, wide * Strip);
        bool many = Wide;
        var (left, high) = Middle;
        _before = (Game.Camera.X, Game.Camera.Y);
        for (int k = View.Begin / Strip; k < Height / Strip && (!many || k * Strip < View.Bottom); k++)
        {
            for (int y = 0; y < Strip; y++)
            {
                int at = (k * Strip + y) * Width + from;
                _pixels.AsSpan(at, wide).CopyTo(part[(y * wide)..]);
                View.Room.AsSpan(at, wide).CopyTo(kind[(y * wide)..]);
            }
            var whole = new ModImage(wide, Strip, _part);   // (it keeps a copy of its own)
            int x = Left + from, top = Top + k * Strip;
            if (lawn || Many)
            {
                Game.Graphics.DrawBackdropWorld(whole, 0, left + x, high + top);
                if (!lawn && Tower.Now?.Shown is { } floor)
                {
                    Beside(k, left + Left, high + top, floor.ToWorldX(0));
                }
                continue;
            }
            Game.Graphics.DrawBackdropStill(whole, 0, x + _shift, top);
            if (kind.IndexOfAnyExcept((byte)0) < 0)
            {
                continue;
            }
            for (int i = 0; i < part.Length; i++)
            {
                part[i] = kind[i] == 0 ? 0 : kind[i] == 1 ? part[i] : 0xff000000;   // (what shows through the game's own tiles is black)
            }
            var own = new ModImage(wide, Strip, _part);
            Game.Graphics.DrawBackdropWorld(own, 0, left + x, high + top);
        }
        Cost[1] = Stopwatch.GetTimestamp() - start;
    }

    // The game's map of a room is 512 pixels wide: where the picture of several reaches further past the room than its air, it
    // would show the room once more. left: where a row of the picture begins, room: the room, both world pixels.
    private void Beside(int strip, int left, int y, int room)
    {
        const int air = 32, more = 16;
        if (_seen.X < room - air)
        {
            Piece(_seen.X - more, room - air);
        }
        if (_seen.X + _seen.Width > room + 512 + air)
        {
            Piece(room + 512 + air, _seen.X + _seen.Width + more);
        }

        void Piece(int from, int to)
        {
            from = Math.Max(from, left);
            int wide = Math.Min(to, left + Width) - from;
            if (wide <= 0)
            {
                return;
            }
            var part = new uint[wide * Strip];
            for (int j = 0; j < Strip; j++)
            {
                _pixels.AsSpan((strip * Strip + j) * Width + from - left, wide).CopyTo(part.AsSpan(j * wide));
            }
            Game.Graphics.DrawWorldInFront(new ModImage(wide, Strip, part), 0, from, y, 3);
        }
    }

    /// On the stairs the game lets Link climb higher than the wall is; there the original shows only black. Here the land
    /// lies outside, so its own pixels are drawn once more in front of him, above the wall: he goes up inside of it.
    /// Always when he is near enough for that: before the stairs begin, on them, and until he is down again.
    public void CoverStairs(Floor floor)
    {
        const int wide = 64, high = 48, wall = Storeys.Top * 8;
        if (_stands && Wide)
        {
            CoverEach(floor, wide, high, wall);
            return;
        }
        var (lx, ly) = floor.LinkAt;
        if (floor.Number == 0 || ly >= wall + 16)
        {
            return;
        }
        int x = lx - 24 - (Game.Camera.X - floor.ToWorldX(0));
        int y = wall - high - (Game.Camera.Y - floor.ToWorldY(0)) - 1;   // (the console shows a picture's rows one line higher)
        const int allWide = wide * 3, allHigh = high * 3;   // (with what is all around it: between two frames it goes with the wall, the land in it does not)
        var cover = new uint[allWide * allHigh];
        for (int j = 0; j < allHigh; j++)
        {
            for (int i = 0; i < allWide; i++)
            {
                int px = x + i - wide - Left - _shift, py = y + j - high - Top;
                if ((uint)px < Width && (uint)py < Height)
                {
                    cover[j * allWide + i] = _pixels[py * Width + px] | 0xff000000u;
                }
            }
        }
        Game.Graphics.DrawWindowInFront(new ModImage(allWide, allHigh, cover), wide, high, wide, high, x, y);
    }

    // the same for each of several Links, as a part of the room
    private void CoverEach(Floor floor, int wide, int high, int wall)
    {
        for (int k = 0; _stands && floor.Number != 0 && k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            int x = one.X - 24, y = floor.ToWorldY(wall - high);
            if (one.FellBelow || one.Y - floor.ToWorldY(0) >= wall + 16)
            {
                continue;
            }
            var cover = new uint[wide * high];
            for (int j = 0; j < high; j++)
            {
                for (int i = 0; i < wide; i++)
                {
                    int px = x + i - Middle.X - Left, py = y + j - 1 - Middle.Y - Top;
                    if ((uint)px < Width && (uint)py < Height)
                    {
                        cover[j * wide + i] = _pixels[py * Width + px] | 0xff000000u;
                    }
                }
            }
            Game.Graphics.DrawWorldInFront(new ModImage(wide, high, cover), 0, x, y, 3);
        }
    }

    /// Puts a picture into this frame's view, size times as large, its left upper corner at a place of the screen
    /// (the game's 256 x 224, the wide camera's shift not counted).
    public void Put(uint[] picture, int width, int height, float x, float y, float size)
    {
        int wide = (int)(width * size), high = (int)(height * size);
        for (int j = 0; j < high; j++)
        {
            for (int i = 0; i < wide; i++)
            {
                uint c = picture[Math.Min(height - 1, (int)((j + .5f) / size)) * width + Math.Min(width - 1, (int)((i + .5f) / size))];
                int sx = (int)x + i - Left;
                int sy = (int)y + j - Top;
                if (c >> 24 != 0 && (uint)sx < Width && (uint)sy < Height)
                {
                    _pixels[sy * Width + sx] = c;
                }
            }
        }
    }

    // a smooth curve through the points of s_far (their logarithms), without a bend at any of them
    private static float Far(float h)
    {
        h = Math.Clamp(h, 0, 109.9f);
        int i = 0;
        while (s_far[i + 1].High <= h)
        {
            i++;
        }
        int last = s_far.Length - 1;
        float Log(int j) => MathF.Log(s_far[Math.Clamp(j, 0, last)].Times);
        float At(int j) => s_far[Math.Clamp(j, 0, last)].High;
        float Slope(int j) => j == 0 ? (Log(1) - Log(0)) / (At(1) - At(0)) : j >= last ? (Log(j) - Log(j - 1)) / (At(j) - At(j - 1)) : (Log(j + 1) - Log(j - 1)) / (At(j + 1) - At(j - 1));
        float wide = At(i + 1) - At(i), t = (h - At(i)) / wide, t2 = t * t, t3 = t2 * t;
        return MathF.Exp((2 * t3 - 3 * t2 + 1) * Log(i) + (t3 - 2 * t2 + t) * wide * Slope(i) + (-2 * t3 + 3 * t2) * Log(i + 1) + (t3 - t2) * wide * Slope(i + 1));
    }

    /// 0 to 1 with a soft beginning and a soft end.
    public static float Smooth(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }
}
