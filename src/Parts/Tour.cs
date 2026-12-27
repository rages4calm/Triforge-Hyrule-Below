using Triforge.Api;

namespace HyruleBelow;

/// Two floor tricks under the open sky (a star that swaps floor and sky, a bridge of cloud), and the tour of high floors.
/// STUB: the tricks work on every floor whose storey is a "star" or a "cloud" (Storeys.Fixed says which); no tour yet.
internal sealed class Tour : Part
{
    private readonly List<(int X, int Y, int After)> _falling = new();   // squares that will go
    private readonly HashSet<int> _solidCloud = new();                   // tiles of the bridge that carry now
    private readonly List<int> _cloudTiles = new();
    private bool _onStar;
    private int _cloud = -1, _cloudLasts;

    public override void Drawn(Floor floor)
    {
        _falling.Clear();
        _solidCloud.Clear();
        _cloudTiles.Clear();
        _onStar = false;
        _cloud = -1;
        if (floor.Kind != FloorKind.Cloud)
        {
            return;
        }
        for (int t = 0; t < 4096; t++)
        {
            float x = (t & 63) * 8 + 4, y = (t >> 6) * 8 + 4, along = Math.Clamp((x - 182) / 148f, 0, 1);
            if (x is > 182 and < 330 && floor.Storey.M[t] == Storey.Air && Math.Abs(y - Storeys.CloudY - 2 - 9 * MathF.Sin(MathF.PI * along)) < 19)
            {
                _cloudTiles.Add(t);
            }
        }
    }

    public override void Frame(Floor floor)
    {
        if (floor.Kind == FloorKind.Star)
        {
            Star(floor);
        }
        else if (floor.Kind == FloorKind.Cloud && _cloud >= 0)
        {
            Bridge(floor);
        }
    }

    // ---- the star

    private void Star(Floor floor)
    {
        for (int k = _falling.Count - 1; k >= 0; k--)
        {
            var (x, y, after) = _falling[k];
            if (after > 0)
            {
                _falling[k] = (x, y, after - 1);
                continue;
            }
            floor.Break(x, y);
            _falling.RemoveAt(k);
        }
        var (lx, ly) = floor.LinkAt;
        bool on = Math.Abs(lx + 8 - Storeys.Star.X) < 11 && Math.Abs(ly + 16 - Storeys.Star.Y) < 11;
        if (on && !_onStar)
        {
            Swap(floor);
        }
        _onStar = on;
    }

    /// The two sets of squares change places, from the star outward.
    public void Swap(Floor floor)
    {
        if (floor.Platform is not { } platform || _falling.Count > 0 || platform.IsRising)
        {
            return;
        }
        foreach (var (x, y) in floor.Storey.Squares)
        {
            int far = (int)(MathF.Sqrt((x + 16 - Storeys.Star.X) * (x + 16 - Storeys.Star.X) + (y + 16 - Storeys.Star.Y) * (y + 16 - Storeys.Star.Y)) * .16f);
            if (platform.Missing.Contains((x, y)))
            {
                floor.Rise(x, y, far + 6);
            }
            else
            {
                _falling.Add((x, y, far));
            }
        }
    }

    // ---- the cloud

    /// A bridge of cloud between the two platforms, for so many frames.
    public void Ring(int frames)
    {
        _cloud = 0;
        _cloudLasts = frames;
    }

    private void Bridge(Floor floor)
    {
        _cloud++;
        float grow = Math.Min(1.2f, _cloud / 46f), thin = Math.Clamp((_cloud - _cloudLasts) / 60f, 0, 1.2f);
        Tower.View.Cloud = new(186, Storeys.CloudY, 326, Storeys.CloudY, 9, grow, thin, 25);
        foreach (int tile in _cloudTiles)
        {
            float along = ((tile & 63) * 8 + 4 - 182) / 148f;
            bool carries = grow * 1.05f > along + .12f && thin * 1.05f < along + .12f;
            if (carries == _solidCloud.Contains(tile))
            {
                continue;
            }
            floor.Tile(tile, carries ? TileBehavior.Floor : TileBehavior.Pit);
            if (carries)
            {
                _solidCloud.Add(tile);
            }
            else
            {
                _solidCloud.Remove(tile);
            }
        }
        if (thin >= 1.2f)
        {
            _cloud = -1;
        }
    }
}
