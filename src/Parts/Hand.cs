using Triforge.Api;

namespace HyruleBelow;

/// The tower's own hand: what the landlord, or a player who is the tower, does to those who climb.
/// The glove and what it may do: TowerHand. What an act does on the floor: Hand.Works and the files beside it. The chair in the
/// gardens, and who sits in it: Hand.Chair.
internal sealed partial class Hand : Part
{
    public override void Begin(bool resumed)
    {
        ClearWorks();
        Chair(resumed);
    }

    public override void End()
    {
        ClearWorks();
        Unseat();
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_on != floor)
        {
            ClearWorks();   // (until now a hole could still be seen from below)
        }
        Enters(floor, way);
    }

    public override void Leave(Floor floor, Way way)
    {
        // what hangs over the floor is gone at once; a hole stays as long as they fall through it
        _things.Clear();
        _gerald.Clear();
        _dark = 0;
        if (_slam > 0)
        {
            _slam = 0;
            Tower.Part<Goals>().Shakes = 0;
            Tower.Part<Goals>().Unslam(floor);
        }
        StopMachine(floor);
        Departs(floor, way);
    }

    public override void Resume(Floor floor)
    {
        if (_on == floor)
        {
            Repaint(floor);
        }
        Back(floor);
    }

    public override void Frame(Floor floor)
    {
        Work(floor);
        Rules(floor);
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor)
        {
            return;
        }
        if (_on == floor)
        {
            DrawWorks(floor);
        }
        else if (_on is { } last && _holes.Count > 0 && Tower.Riding)
        {
            DrawHoles(last);
        }
        Seen(floor);
    }

    public override void Hurt(DamageArgs blow)
    {
        if (_mild && blow.Amount > 0)
        {
            blow.Amount = Math.Max(1, Math.Min(4, blow.Amount / 3));   // (Foes has made it as strong as a foe's: a peck is not)
        }
        if (blow.Amount > 0 && !blow.Cancel)
        {
            Felt();
        }
    }
}
