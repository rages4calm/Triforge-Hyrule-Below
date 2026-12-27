using Triforge.Api;

namespace HyruleBelow;

/// STUB: Lanmolas, to be filled by whoever builds this boss (then IsBuilt goes).
internal sealed class LanmolasFight : BossFight
{
    public override bool IsBuilt => false;
    public override int[] Floors => [20];
    public override string Name => "Lanmolas";
    public override SpriteId Id => SpriteId.Lanmolas;
    public override int Room => 51;
}
