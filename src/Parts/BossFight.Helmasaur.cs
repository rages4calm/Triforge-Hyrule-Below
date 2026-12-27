using Triforge.Api;

namespace HyruleBelow;

/// STUB: Helmasaur King, to be filled by whoever builds this boss (then IsBuilt goes).
internal sealed class HelmasaurFight : BossFight
{
    public override bool IsBuilt => false;
    public override int[] Floors => [40];
    public override string Name => "Helmasaur King";
    public override SpriteId Id => SpriteId.HelmasaurKing;
    public override int Room => 90;
}
