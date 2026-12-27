using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_BACK=1: who falls off a big boss's platform stands on it again at once (the fight goes on, no floors below in between).
/// HB_CAPACITY=n: so many hearts are his most (a hero on floor 80 has eleven).
internal sealed class BossTests : Part
{
    private int _back;

    // HB_WOUNDS=n: so many blows are done already, known before he stands there
    public override void Drawn(Floor floor)
    {
        if (floor.Kind == FloorKind.Boss && Lab.Number("WOUNDS", 0) is > 0 and var wounds && floor.Record.Wounds < wounds)
        {
            floor.Record.Wounds = wounds;
        }
    }

    public override void Leave(Floor floor, Way way) => _back = Lab.Has("BACK") && floor.Kind == FloorKind.Boss && !floor.Record.Open && way is Way.Hole or Way.Thrown ? floor.Number : 0;

    public override void Always()
    {
        if (Lab.Number("CAPACITY", 0) is > 0 and var hearts && Tower.Playing)
        {
            Game.Memory.link_health_capacity = (byte)(hearts * 8);
        }
        if (Tower.Playing && Tower.Here is { } floor && _back > floor.Number)
        {
            int to = _back;
            _back = 0;
            Tower.Go(to, 256, 400);
        }
    }
}
