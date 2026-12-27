using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RUPEES=n: so many at the start. HB_AT=frame:x:y,...: Link is put there, on the same floor (room pixels).
/// HB_FAIRY=1 (with HB_RUPEES): a fairy in the first bottle. HB_WEAK=1: half a heart again and again.
internal sealed class GardenTest : Part
{
    private bool _given;

    public override void Frame(Floor floor)
    {
        if (!_given && (_given = true) && Lab.Has("RUPEES"))
        {
            Game.Link.Rupees = Lab.Number("RUPEES", 0);
            if (Lab.Has("FAIRY"))
            {
                Game.Items.Bottles[0].Content = BottleContent.Fairy;
            }
        }
        if (Lab.Has("WEAK") && Game.Memory.link_health_current > 4 && Tower.Frame % 200 == 0)
        {
            Game.Memory.link_health_current = 4;
        }
        foreach (var at in Lab.List("AT"))
        {
            if (at[0] == Tower.Frame)
            {
                Game.Memory.link_x_coord = (ushort)floor.ToWorldX(at[1]);
                Game.Memory.link_y_coord = (ushort)floor.ToWorldY(at[2]);
            }
        }
        if (Tower.Frame % 100 == 0)
        {
            var link = Game.Link;
            Tower.Say($"GARDEN {Tower.Frame}: floor {floor.Number} at {floor.LinkAt}, rupees {link.Rupees}, hearts {link.Health}/{link.MaxHealth}, bombs {link.Bombs}, bottle {Game.Items.Bottles[0].Content}, hour {Game.Time.Hour:F1}, fell {Tower.Climb.Notes.GetValueOrDefault(Garden.Fell)}, purse {Tower.Climb.Purse?.Rupees}, said: {Tower.Part<Voice>().LastLine}");
        }
    }
}
