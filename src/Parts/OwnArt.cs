using Triforge.Api;

namespace HyruleBelow;

/// One of our own drawings: an Aseprite file in Content/Art, its tags are the animations. The foot of what is drawn is the
/// middle of the canvas's lower edge, FootUp pixels above it.
internal sealed class OwnArt
{
    private static readonly Dictionary<string, OwnArt> s_all = new();

    private readonly AsepriteFile _file;
    private readonly HashSet<string> _unknown = new();

    public int FootUp { get; private init; }
    /// The same all white: he was struck.
    private ModImage White => _white ??= _file.Image.Recolor(c => c >> 24 == 0 ? c : LandView.Mix(c, 0xffffffff, 210) | 0xff000000);

    private ModImage _white;
    public int Width => _file.Width;
    public int Height => _file.Height;

    private OwnArt(string name) => _file = Tower.Now.Context.LoadAseprite($"Content/Art/{name}.aseprite");

    /// name: the file without its ending.
    public static OwnArt Of(string name, int footUp = 2)
    {
        if (!s_all.TryGetValue(name, out var art))
        {
            s_all[name] = art = new OwnArt(name) { FootUp = footUp };
        }
        return art;
    }

    /// The frame of this animation after so many game frames (a tag that repeats once stays on its last one).
    public int At(string tag, int age)
    {
        if (_file.Tag(tag) is { } known)
        {
            return known.FrameAt(age * 1000.0 / 60);
        }
        if (_unknown.Add(tag))
        {
            Tower.Say($"{_file} has no animation {tag}");
        }
        return 0;
    }

    /// How long the animation is, in game frames.
    public int Lasts(string tag) => _file.Tag(tag) is { } known ? (int)Math.Ceiling(known.Length * 60 / 1000.0) : 0;

    /// It stands at this place of the room (its foot), z pixels up. Who stands lower than foot (else y) is in front of it.
    public void Draw(Floor floor, string tag, int age, float x, float y, float z = 0, bool flip = false, bool flash = false, float foot = float.NaN) =>
        Game.Graphics.DrawWorldStanding(flash ? White : _file.Image, At(tag, age), floor.ToWorldX((int)MathF.Round(x) - Width / 2), floor.ToWorldY((int)MathF.Round(y - z) - Height + FootUp),
            floor.ToWorldY((int)(float.IsNaN(foot) ? y : foot)), flipX: flip);

    /// Its middle at this place, over everything (words on a sign, a mark over a head).
    public void Over(Floor floor, string tag, int age, float x, float y, bool flip = false) =>
        Game.Graphics.DrawWorldInFront(_file.Image, At(tag, age), floor.ToWorldX((int)MathF.Round(x) - Width / 2), floor.ToWorldY((int)MathF.Round(y) - Height / 2), 3, flipX: flip);

    /// One frame's pixels (0xAABBGGRR), for the view: flat on the floor, or falling past the edge (Tower.View.Things).
    public uint[] Pixels(string tag, int age)
    {
        int frame = At(tag, age);
        if (!_pixels.TryGetValue(frame, out var px))
        {
            _pixels[frame] = px = _file.Image.Crop(frame % (_file.Image.Width / Width) * Width, frame / (_file.Image.Width / Width) * Height, Width, Height).GetPixels();
        }
        return px;
    }

    private readonly Dictionary<int, uint[]> _pixels = new();
    private readonly Dictionary<int, ModImage> _pictures = new();

    /// One frame as a picture of its own, without the empty edge (for a page, or the show).
    public ModImage Picture(string tag, int age)
    {
        int frame = At(tag, age);
        if (!_pictures.TryGetValue(frame, out var picture))
        {
            var px = Pixels(tag, age);
            int left = Width, top = Height, right = -1, bottom = -1;
            for (int k = 0; k < px.Length; k++)
            {
                if (px[k] >> 24 != 0)
                {
                    (left, right, top, bottom) = (Math.Min(left, k % Width), Math.Max(right, k % Width), Math.Min(top, k / Width), Math.Max(bottom, k / Width));
                }
            }
            _pictures[frame] = picture = right < 0 ? new ModImage(1, 1, [0]) : new ModImage(Width, Height, px).Crop(left, top, right - left + 1, bottom - top + 1);
        }
        return picture;
    }

    /// Flat on the floor, its middle at this place: a mark, a puddle, a carpet. Seen: 0 to 256.
    public void Lie(string tag, int age, float x, float y, int seen = 256) =>
        Tower.Now.View.Things.Add(new(Pixels(tag, age), Width, Height, x - Width / 2f, y - Height / 2f, 0, 1, 0, 0) { Seen = seen });
}
