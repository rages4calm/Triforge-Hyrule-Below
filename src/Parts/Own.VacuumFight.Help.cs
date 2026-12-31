using Triforge.Api;

namespace HyruleBelow;

/// How the Cleaning Staff is explained: what it says itself (it is proud, not clever), the tower's word, and the show.
internal sealed partial class VacuumFight
{
    public override int Stage => _setting;

    protected override string Why => _setting switch
    {
        1 => "Cast iron. Just keep that BUCKET out of my nozzle.",
        2 => "Cast iron. And do NOT hit those squares back at me!",
        _ => "Cast iron. And nobody touches my CORD.",
    };

    protected override string Hint => _setting switch
    {
        1 => "Please stand so that the bucket is between you and the nozzle. It will choke on it. Then strike.",
        2 => "When it shoots pieces of the floor, please strike one with the sword. It flies back, and it will choke on it.",
        _ => "Please lure it far to the left, until its cord is tight. Then cut the cord.",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        if (IsOpen)
        {
            if (Hits < MostHits)
            {
                show.Walk(X + near * 46, Y - 2).Cut(X + near * 26, Y - 18, near, 0);
            }
            return;
        }
        switch (_does)
        {
            case Does.Rolls or Does.Rests or Does.Thumps or Does.Warns or Does.Sucks when _setting == 1:
            {
                show.Shut(X, Y - 28);
                if (_bucket is { Away: 0, Eaten: false, Z: 0 })
                {
                    // behind the bucket, seen from the nozzle; and what becomes of it
                    float dx = _bucket.X - _nx, dy = _bucket.Y - _ny, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                    var (x, y) = Carried(floor, _bucket.X + dx / far * 36, _bucket.Y + dy / far * 30, 10);
                    show.Walk(x, y).Fly(Bits.Picture("bucket", 0), _bucket.X, _bucket.Y - 8, _nx, _ny - _nz);
                }
                break;
            }
            case Does.Turns or Does.Blows:
            {
                // before the nozzle; the sword falls when a square is there
                float ux = MathF.Cos(_way), uy = MathF.Sin(_way);
                bool level = Math.Abs(ux) > Math.Abs(uy);
                var (x, y) = Carried(floor, _nx + ux * 84, _ny + uy * 84, 16);
                var next = _squares.Where(s => !s.Home && !s.Eaten).OrderBy(s => FightTools.Far(s.X, s.Y, fx, fy)).FirstOrDefault();
                float at = next == null ? 0 : Math.Clamp((88 - FightTools.Far(next.X, next.Y, fx, fy - 4)) / 44, 0, 1);
                show.Shut(X, Y - 28).Walk(x, y).Cut(x - (level ? Math.Sign(ux) * 26 : 0), y - (level ? 10 : 8 + Math.Sign(uy) * 24), level ? Math.Sign(ux) : 0, level ? 0 : Math.Sign(uy), at);
                show.Fly((next?.Looks ?? _stones)[0], x - ux * 26, y - 8 - uy * 26, _nx, _ny - _nz);
                break;
            }
            case Does.Rolls or Does.Rests or Does.Shy or Does.Plugs when _setting == 3:
                show.Shut(X, Y - 28).Walk(128, 336);
                break;
            case Does.Aims or Does.Charges:
            {
                // out of his way, to the side that has floor
                float dx = _toX - X, dy = _toY - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), along = ((fx - X) * dx + (fy - Y) * dy) / far, off = ((fx - X) * dy - (fy - Y) * dx) / far;
                float px = X + dx / far * along, py = Y + dy / far * along;
                int side = off >= 0 ? 1 : -1;
                if (!FightTools.IsFloor(floor, px + side * dy / far * 60, py - side * dx / far * 60))
                {
                    side = -side;
                }
                show.Walk(px + side * dy / far * 52, py - side * dx / far * 52);
                break;
            }
            case Does.Taut:
            {
                var cord = CordPoints().ElementAt(CordParts - 9);
                int from = fy < cord.Y ? -1 : 1;
                show.Walk(cord.X, cord.Y + from * 24).Cut(cord.X, cord.Y - 2, 0, from);
                break;
            }
            case Does.Eats:
                show.Shut(X, Y - 28);
                break;
        }
    }
}
