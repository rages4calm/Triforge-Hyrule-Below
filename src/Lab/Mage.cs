using Triforge.Api;

namespace HyruleBelow.Lab;

/// Agahnim and the first ending. HB_CAST=n: he throws only this (0 light, 2 seeker, 5 lightning). HB_BALLS=1: his lights in the
/// log. HB_ENDING=frame: floor 50 is won, his gift chosen, the scene begins. HB_SPELL=1: the spell was cast before.
internal sealed class Mage : Part
{
    public override void Begin(bool resumed)
    {
        if (Lab.Has("ENDING"))
        {
            Tower.Climb.Of(50).Open = true;
        }
        if (Lab.Has("SPELL") && !resumed)
        {
            Tower.Climb.Notes["ending.credits"] = Tower.Climb.Notes["ending.spell"] = 1;
        }
    }

    public override void Frame(Floor floor)
    {
        if (Lab.Has("ENDING") && Tower.Frame == Lab.Number("ENDING", 0))
        {
            floor.Record.Notes[Gifts.Chosen] = 1;
            Tower.Part<FirstEnding>().Start(floor);
        }
        if (Lab.Has("CAST") && Tower.Part<Boss>().Fight is AgahnimFight fight)
        {
            fight.Turn = Lab.Number("CAST", 0);
        }
        if (!Lab.Has("BALLS"))
        {
            return;
        }
        foreach (var s in Game.Actors.Sprites.Where(s => s.Exists && s.GameType == SpriteId.AgahnimBalls && s.AiState == 0))
        {
            var he = Game.Actors.Sprites.First(a => a.GameType == SpriteId.Agahnim);
            Tower.Say($"ball {Tower.Frame} at {s.X - floor.ToWorldX(0)},{s.Y - floor.ToWorldY(0)} v {s.VelocityX},{s.VelocityY} back {s.VarA} link {floor.LinkAt} he {he.X - floor.ToWorldX(0)},{he.Y - floor.ToWorldY(0)} slot {he.Slot} recoil {he.RecoilTimer} ign {Game.Memory.Get_sprite_ignore_projectile(he.Slot)}");
        }
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (Lab.Has("BALLS"))
        {
            Tower.Say($"hit {Tower.Frame} {target.GameType} amount {blow.Amount}");
        }
    }
}
