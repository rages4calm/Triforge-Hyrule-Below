using Triforge.Api;

namespace HyruleBelow;

/// The first minute: the roof, the figure, the great fall, the lawn, the door. STUB: only the castle's door works, from
/// the courtyard up to floor 1.
internal sealed class Opening : Part
{
    /// A new climb begins with it. False: it is not shown.
    public bool Play() => false;

    public override void Frame(Floor floor)
    {
        if (floor.Number != 0 || Game.Link.Facing != Facing.Up)
        {
            return;
        }
        var (x, y) = floor.LinkAt;
        if (Math.Abs(x - Yard.Door.X) < 12 && y < Yard.Door.Y + 8)
        {
            Tower.Ride(new Journey(1, Way.Door) { Tumble = false, Frames = 90 });
        }
    }
}
