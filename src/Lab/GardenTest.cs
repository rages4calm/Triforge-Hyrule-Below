using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RUPEES=n: so many at the start. HB_AT=frame:x:y,...: Link is put there, on the same floor (room pixels).
internal sealed class GardenTest : Part
{
    private bool _given;

    public override void Frame(Floor floor)
    {
        if (!_given && (_given = true) && Lab.Has("RUPEES"))
        {
            Game.Link.Rupees = Lab.Number("RUPEES", 0);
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
