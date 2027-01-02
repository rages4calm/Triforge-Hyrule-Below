using Triforge.Api;

namespace HyruleBelow;

/// A garden in a boss rush: the seller, and the lift, which goes to the next boss without asking which floor. The bed and
/// the way home are for people who climb.
internal sealed partial class Garden
{
    private void InTheRush(Floor floor)
    {
        if (!Crew.IsGuest || !StandsOn(floor) || AtShop(floor))
        {
            return;
        }
        if (Close(floor, s_bed.X - 16, s_bed.Y - 6, 62, 62))
        {
            if (Asks(floor, "Sleep", s_bed.X + 16, s_bed.Y - 16))
            {
                Game.Sound.PlayEffect(SoundEffect.Error);
                Tower.Announce("The beds are for climbers. You have an appointment.");
            }
            return;
        }
        var (x, y) = LiftAt(floor);
        if (Close(floor, x - 2, y - 2, 36, 36) && Asks(floor, "Next boss", x + 16, y - 52))
        {
            Tower.Part<BossRush>().Next(floor);
        }
    }

    /// The lift's ride to the next boss.
    public void RushTo(Floor from, int to)
    {
        Crew.Each(link => link.Facing = Facing.Down);
        Ready();
        var riders = _riders;
        if (Tower.Ride(new Journey(to, Way.Lift) { Tumble = false, SlowStart = .25f, SlowEnd = .25f, Frames = 150, Each = j => Cage(j, riders), Done = () => Game.Sound.PlayEffect(SoundEffect.Chime) }))
        {
            Tower.Part<LiftGuests>().Enter(from, to);
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
    }
}
