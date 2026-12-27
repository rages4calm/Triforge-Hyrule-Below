using Triforge.Api;

namespace HyruleBelow;

/// Somebody climbs below him: he walks the floor Link has just left, step for step as Link walked it, from floor 52 on.
/// STUB: only that. To come: he looks up, he stands still, his steps, the roof.
internal sealed class Shadow : Part
{
    private sealed record Step(int X, int Y, ActorPicture Look);

    /// The first floor on which he is seen (below it).
    public int From = 52;

    /// How long after Link he comes: he does what Link did in the last so many frames there.
    public int Behind = 900;

    private const int Most = 3600;

    private readonly Dictionary<int, List<Step>> _trails = new();
    private static readonly Dictionary<ModImage, uint[]> s_dark = new();
    private ActorPicture _look;
    private int _at;

    public override void Begin(bool resumed)
    {
        _trails.Clear();
        s_dark.Clear();
        _look = null;
    }

    public override void Arrive(Floor floor, Way way)
    {
        _at = 0;
        foreach (int old in _trails.Keys.Where(f => f < floor.Number - 1 || f > floor.Number).ToArray())
        {
            _trails.Remove(old);
        }
        _trails[floor.Number] = new List<Step>();
    }

    public override void Frame(Floor floor)
    {
        if (floor.Number < From - 1 || !_trails.TryGetValue(floor.Number, out var trail))
        {
            return;
        }
        if (Tower.Frame % 3 == 0)
        {
            _look = Game.Link.Picture() ?? _look;
        }
        if (_look != null && trail.Count < Most)
        {
            var (x, y) = floor.LinkAt;
            trail.Add(new Step(x, y, _look));
        }
        _at++;
        if (floor.Number < From || floor.Number > 90 || !_trails.TryGetValue(floor.Number - 1, out var below) || below.Count < 30)
        {
            return;
        }
        int now = Math.Max(0, below.Count - Behind) + _at;
        if (now < below.Count - 1)
        {
            var step = below[now];
            var image = step.Look.Image;
            Tower.View.Things.Add(new(Dark(image), image.Width + 2, image.Height + 2, step.X + step.Look.OffsetX - 1, step.Y + step.Look.OffsetY - 1, Tower.View.Step, 1, 0, 0));
        }
    }

    // Link's own picture as a shadow: nearly black, a thin violet light around it
    public static uint[] Dark(ModImage image)
    {
        if (s_dark.TryGetValue(image, out var known))
        {
            return known;
        }
        int w = image.Width, h = image.Height, wide = w + 2;
        var px = image.GetPixels();
        var dark = new uint[wide * (h + 2)];
        bool On(int x, int y) => (uint)x < w && (uint)y < h && px[y * w + x] >> 24 != 0;
        for (int y = -1; y <= h; y++)
        {
            for (int x = -1; x <= w; x++)
            {
                int i = (y + 1) * wide + x + 1;
                if (On(x, y))
                {
                    uint c = px[y * w + x];
                    int light = (int)((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29 >> 8);
                    dark[i] = LandView.Rgb(22 + light * 34 / 256, 8 + light * 16 / 256, 40 + light * 66 / 256);
                }
                else if (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1))
                {
                    dark[i] = LandView.Rgb(150, 84, 232);
                }
            }
        }
        if (s_dark.Count > 400)
        {
            s_dark.Clear();
        }
        return s_dark[image] = dark;
    }
}
