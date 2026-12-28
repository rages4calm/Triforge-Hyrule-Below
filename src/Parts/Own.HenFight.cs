using Triforge.Api;

namespace HyruleBelow;

/// Not built yet: the old boss of this floor stands in.
internal sealed class HenFight : OwnFight
{
    public override int[] Floors => [50];
    public override string Name => "Mother Cluck";
    public override bool IsBuilt => false;
    protected override bool IsOpen => false;
    protected override void Begin(Floor floor) { }
    protected override void Act(Floor floor, (int X, int Y) feet) { }
    protected override void Paint(Floor floor) { }
    protected override bool Dies(Floor floor) => true;
}
