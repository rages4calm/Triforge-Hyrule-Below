using Triforge.Api;

namespace HyruleBelow;

/// What the HUD shows of the climb. STUB: the level and its bar, as the prototype had them. To come: the floor's sign.
internal sealed class Hud : Part
{
    /// Off: for pictures and films.
    public bool IsShown = true;

    public override void Always()
    {
        if (!IsShown || Tower.Here == null || Tower.Part<Gifts>().IsOffering)
        {
            return;
        }
        var climb = Tower.Climb;
        Game.Graphics.DrawHud(Numbers.Words("LV" + climb.Level, Numbers.Gold), 0, 160, 44);
        Game.Graphics.DrawHud(Numbers.Bar(58, climb.Xp * 56 / Levels.Need(climb.Level), Numbers.Green, 6), 0, 192, 46);
    }
}
