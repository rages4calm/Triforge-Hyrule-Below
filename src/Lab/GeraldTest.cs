using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_GERALDART=1: the frames of his kind, drawn beside Link. HB_GERALDGO=frame:what,... he stands before "gerald" or on the
/// "note" of this floor. HB_POTS_BROKEN=n: so many pots already. HB_NOTESREAD=n: the first n complaints are read.
/// (HB_PROVE=n counts where Gerald and the notes have a place in n towers, and whether he is ever in the way.)
internal sealed class GeraldTest : Part
{
    /// Has the floor a place for them, and is a way narrower or shut for it?
    public static void Look(Floor floor, ulong seed, Action<string> count, Action<string, ulong, int> bad)
    {
        var s = floor.Storey;
        if (Tower.Part<Gerald>().PlaceOn(floor) is { } him)
        {
            count("gerald");
            s.Whole(out int reach);
            int rooms = s.Rooms(), pockets = s.Pockets();
            int wide = Tower.Part<Gerald>().FirmOn(floor);
            count("gerald firm " + wide);
            if (Tower.Part<Gerald>().HasEaselOn(floor))
            {
                count("easel");
            }
            var solid = Enumerable.Range(0, wide * 2).Select(k => (him.Y + k / wide) * 64 + him.X + k % wide).Where(s.Solid.Add).ToList();
            if (!s.Whole(out int left) || s.Rooms() > rooms || s.Pockets() > pockets)
            {
                bad("gerald in the way", seed, floor.Number);
            }
            s.Solid.ExceptWith(solid);
            s.Whole(out _);
        }
        else if (floor.Number is 3 or 8 or 16 or 23 or 29 or 38 or 63 or 72 or 79 or 86 or 92 or 98)
        {
            bad("no place for gerald", seed, floor.Number);
        }
        if (Tower.Part<Complaints>().PlaceOn(floor) != null)
        {
            count("complaint");
        }
        else if (Complaints.Has(floor.Number))
        {
            bad("no place for a complaint", seed, floor.Number);
        }
    }

    private bool _begun;
    private int _reads;

    public override void Frame(Floor floor)
    {
        _reads = Tower.Part<Complaints>().IsOpen ? _reads + 1 : 0;
        if (Lab.Has("ROBOT") && _reads > 60)
        {
            Tower.Say($"GERALD floor {floor.Number}: complaint {Complaints.Read} read, pots {Gerald.Broken}");
            Tower.Part<Complaints>().Shut();
        }
        if (!_begun && (_begun = true))
        {
            Tower.Climb.Notes["gerald.pots"] = Lab.Number("POTS_BROKEN", 0);
            Complaints.ReadFirst(Lab.Number("NOTESREAD", 0));
        }
        foreach (string one in Lab.Text("GERALDGO").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = one.Split(':');
            if (int.Parse(w[0]) != Tower.Frame)
            {
                continue;
            }
            var at = w[1] is "note" or "by" ? Tower.Part<Complaints>().Lies : Tower.Part<Gerald>().Standing;
            Tower.Say($"GERALD floor {floor.Number}: {w[1]} at {at}, foes {floor.Plan.Foes.Count}");
            if (at is { } place)
            {
                Game.Memory.link_x_coord = (ushort)floor.ToWorldX(place.X * 8 + (w[1] == "by" ? -14 : 0));
                Game.Memory.link_y_coord = (ushort)floor.ToWorldY(place.Y * 8 + (w[1] == "note" ? -8 : w[1] == "by" ? 16 : 12));
                Game.Memory.link_direction_facing = 0;
            }
        }
    }

    public override void Always()
    {
        if (Lab.Has("GERALDART") && Tower.Here != null)
        {
            for (int d = 0; d < 4; d++)
            {
                for (int g = 0; g < 8; g++)
                {
                    if (Game.Sprites[SpriteId.Stalfos].Pictures.Frame(g, d) is { } f)
                    {
                        if (Tower.Frame == 5)
                        {
                            Tower.Say($"STALFOS {d}.{g}: {f.Image.Width} x {f.Image.Height}, origin {f.OriginX},{f.OriginY}");
                        }
                        Game.Graphics.DrawHud(f.Image, 0, 8 + g * 30, 40 + d * 40);
                    }
                }
            }
        }
    }
}
