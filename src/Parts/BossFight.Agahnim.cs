using Triforge.Api;

namespace HyruleBelow;

/// STUB: Agahnim, to be filled by whoever builds this boss (then IsBuilt goes).
internal sealed class AgahnimFight : BossFight
{
    public override bool IsBuilt => false;
    public override int[] Floors => [50];
    public override string Name => "Agahnim";
    public override SpriteId Id => SpriteId.Agahnim;
    public override int Room => 32;
}
