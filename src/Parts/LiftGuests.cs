using Triforge.Api;

namespace HyruleBelow;

/// Sometimes somebody else takes the garden's lift too. Both look straight ahead, as one does.
internal sealed class LiftGuests : Part
{
    private const string Next = "gags.lift.next", Met = "gags.lift.met";

    private const SpriteId Guard = SpriteId.GreenSwordSoldier, Bones = SpriteId.Stalfos, Hen = SpriteId.Cucco, Seller = SpriteId.BottleVendor;

    // who, and what is said (the second line answers the first one)
    private static readonly (SpriteId Who, string First, string Then)[] s_bits =
    [
        (Guard, "...", "..."),
        (Hen, null, null),
        (Bones, "UP", "Oh. Wrong lift."),            // UP: the way it does not go
        (Guard, "You look like that poster.", "Taller on the poster."),
        (Bones, "Always this slow?", "I had skin when I got in."),
        (Seller, "Tight squeeze.", "50 and I breathe in."),
        (Guard, "I'm on my break.", "I saw nothing."),
        (Bones, "Nice weather.", "Below."),
        (Hen, "...", "Bawk."),
        (Guard, "That was my floor.", "It's fine."),
        (Bones, "Did you take the last ham?", "Asking for a friend."),
        (Guard, "Please don't tell the boss.", "Oh. You met the boss."),
        (Bones, "Is that a real sword?", "Cool. Cool cool cool."),
    ];

    private readonly Dice _dice = new();
    private int _bit = -1, _gone;
    private bool _up;
    private Floor _to;

    /// For the tests: this guest on every ride.
    public int? Always_;

    public SpriteId? Who => _bit < 0 ? null : s_bits[_bit].Who;

    public override void Begin(bool resumed) => (_bit, _gone, _to) = (-1, 0, null);
    public override void End() => Begin(false);

    /// A ride begins.
    public void Enter(Floor from, int to)
    {
        var notes = Tower.Climb.Notes;
        (_bit, _gone, _to, _up) = (-1, 0, null, to > from.Number);
        int left = notes.GetValueOrDefault(Next, 1);   // (the second ride has the first one)
        if (Always_ is { } always)
        {
            _bit = always % s_bits.Length;
            return;
        }
        if (left > 0)
        {
            notes[Next] = left - 1;
            return;
        }
        notes[Next] = _dice.Next(1, 4);
        _bit = (Extras.Count(Met) - 1) % s_bits.Length;
    }

    /// The guest's picture on this frame of the ride; null: he is alone.
    public ModImage Look(int frame)
    {
        if (_bit < 0)
        {
            return null;
        }
        var who = s_bits[_bit].Who;
        bool turned = frame % 150 is > 96 and < 126;   // (a quick look to the side)
        return who == Hen ? Extras.Look(Hen, turned ? 1 : 0, 0, !turned) : who == Guard ? Extras.Look(Guard) : Extras.Look(who, 0, 0, turned);
    }

    /// What he says over the cage. x, y: the middle of the cage's upper edge, in the tower's pixels.
    public void Speak(Journey ride, float x, float y)
    {
        if (_bit < 0)
        {
            return;
        }
        var (_, first, then) = s_bits[_bit];
        float t = ride.Part;
        string text = t is > .1f and < .48f ? first : t is > .54f and < .97f ? then : null;
        if (text == null)
        {
            return;
        }
        var sign = GardenArt.Sign(text == "UP" ? _up ? "Going down?" : "Going up?" : text, Numbers.White);
        Tower.View.Things.Add(new(sign.GetPixels(), sign.Width, sign.Height, x - sign.Width / 2, y - sign.Height - 3, -1, 1, 0, 0));
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_bit >= 0 && way == Way.Lift && (floor.Number == 0 || floor.IsGarden))   // (elsewhere he rides on: no place to get out politely)
        {
            (_to, _gone) = (floor, 1);
            if (Who == Hen)
            {
                Game.Sound.PlayEffect(SoundEffect.Cucco);
            }
        }
        else
        {
            _bit = -1;
        }
    }

    // he gets out and goes his way; the chicken leaves something behind
    public override void Always()
    {
        if (_gone == 0 || Tower.Here != _to || Tower.Riding || _bit < 0)
        {
            return;
        }
        int t = _gone++;
        var (lx, ly) = Garden.LiftAt(_to);
        bool hen = Who == Hen;
        if (t < 80 && (t < 60 || t % 4 < 2) && (hen ? Extras.Look(Hen, t / 5 % 2) : Extras.Look(Who.Value)) is { } look)
        {
            int x = lx + 2 - (int)(t * .9f), y = ly + 26 - (hen ? (int)(4 * Math.Abs(MathF.Sin(t * .3f))) : t / 5 % 2);
            Game.Graphics.DrawWorldStanding(look, 0, _to.ToWorldX(x + 8 - look.Width / 2), _to.ToWorldY(y - look.Height), _to.ToWorldY(ly + 26));
        }
        if (hen)
        {
            int wobble = t < 60 ? (int)MathF.Round(1.4f * MathF.Sin(t * .5f)) : 0;
            Game.Graphics.DrawWorldStanding(Extras.Egg, 0, _to.ToWorldX(lx - 9 + wobble), _to.ToWorldY(ly + 15), _to.ToWorldY(ly + 26));
            if (t == 40)
            {
                Tower.Announce("Somebody forgot an egg.");
            }
        }
        if (t > (hen ? 900 : 80))
        {
            (_gone, _bit) = (0, -1);
        }
    }
}
