using Triforge.Api;

namespace HyruleBelow;

/// A tower somebody built (Climb.Blue): its floors, its top, its end.
internal sealed class GuestTower : Part
{
    public override string Refuse(Climb climb) => climb.Blue != null && Blueprint.FromCode(climb.Blue, out string why) == null ? "This built tower cannot be read. " + why : null;
}
