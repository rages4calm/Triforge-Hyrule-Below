using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_GIFTS=wide,push: he has these at once. HB_OFFER=frame: three gifts of this floor. HB_OPEN=frame: the floor's stairs
/// are open (as if its captain were beaten). HB_THROW=frame:x:y: a blow throws him that way (pixels per frame x 16).
/// HB_RELOAD=frame: the climb is written, read and begun again. HB_GTELL=1: every gift's work in the log.
internal sealed class GiftTests : Part
{
    private readonly Dictionary<Sprite, (int X, int Y)> _from = new();
    private int _state = -1;
    private bool _again;

    public override void Arrive(Floor floor, Way way)
    {
        foreach (string id in Lab.Text("GIFTS").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Tower.Frame < 30 && !_again)
            {
                Tower.Part<Gifts>().Give(id);
            }
        }
    }

    public override void Frame(Floor floor)
    {
        int n = Tower.Frame;
        if (n == Lab.Number("OFFER", -1))
        {
            Tower.Part<Gifts>().OfferHere(floor);
        }
        if (n == Lab.Number("RELOAD", -1) && !_again)   // the climb as it is written, read and begun again
        {
            _again = true;
            var copy = Climb.FromText(Tower.Climb.ToText());
            Tower.Begin(copy, true);
            Tower.Say($"again from its text: owned {string.Join(",", Tower.Part<Gifts>().Owned)}; boots {Game.Items.Functions.DashWithoutBoots}, beam {Game.Items.Functions.SwordBeamFrom}");
            return;
        }
        if (n == Lab.Number("OPEN", -1))
        {
            floor.Record.Open = true;
        }
        foreach (var blow in Lab.List("THROW"))
        {
            if (n == blow[0])   // (as the game knocks him back)
            {
                Tower.Part<Gifts>().Thrown();
                Game.Memory.link_incapacitated_timer = 19;
                Game.Memory.link_auxiliary_state = 1;
                Game.Link.VelocityX = blow[1];
                Game.Link.VelocityY = blow[2];
                Game.Link.VelocityZ = 24;
            }
        }
        if (Lab.Has("GTELL"))
        {
            foreach (var foe in Game.Actors.Sprites.Where(s => s.Exists && s.Kind == ActorKind.Enemy))
            {
                if (foe.HitFlash == 0)
                {
                    if (_from.Remove(foe, out var at))
                    {
                        Tower.Say($"  {n}: {foe} pushed by {foe.X - at.X},{foe.Y - at.Y}");
                    }
                }
                else
                {
                    _from.TryAdd(foe, (foe.X, foe.Y));
                }
            }
            int state = (int)Game.Link.State * 100 + Game.Memory.player_near_pit_state;
            if (state != _state || n % 60 == 0)
            {
                Tower.Say($"  {n}: state {_state = state}, at {floor.LinkAt}, camera {Game.Camera.X - floor.ToWorldX(0)},{Game.Camera.Y - floor.ToWorldY(0)}, sword {Game.Memory.link_sword_type}, sword frames {Game.Link.SwordFrames}, charge {Game.Link.SpinCharge}");
            }
        }
    }
}
