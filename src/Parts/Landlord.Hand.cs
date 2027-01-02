using Triforge.Api;

namespace HyruleBelow;

// The tower's hand in the landlord's own house: he points with the cross or the mouse, A does it, Y and B turn to another act.
// He pays for it from the till; what his guests think of it depends on what came down, and on them.
internal sealed partial class Landlord
{
    private static readonly HandAct[] s_acts = [HandAct.Fairy, HandAct.Rope, HandAct.Sign, HandAct.Light, HandAct.Gerald, HandAct.Hen, HandAct.Pot, HandAct.Loosen, HandAct.Machine, HandAct.Lamps, HandAct.Door, HandAct.Foe];

    private TowerHand _hand;
    private int _handOn = -1, _handKeys;     // the floor it is over; so long its buttons are still written there
    private (int X, int Y)? _mouse;          // where it was on the screen
    private ModImage _plate, _plateKeys;
    private (HandAct Act, string Name, int Price, int Tired, HandNo No) _plateOf;

    private void BeginHand()
    {
        _hand = new TowerHand(s_acts, Numbers.Gold) { Before = Buttons.Y, After = Buttons.B, Within = (40, 40, 432, 432) };
        _hand.Begin();
        _hand.Put(_pointX, _pointY);
        (_handOn, _handKeys) = (-1, House.Notes.GetValueOrDefault("hand") < 12 ? 900 : 300);
    }

    private bool HandIsOut => _hand != null && IsDay && Tower.Here is { Number: > 0, IsCalmRoof: false } && Visitors.Here.Count > 0;

    // once a frame of the day
    private void HandOn(Floor floor)
    {
        if (!HandIsOut || !Tower.Playing)
        {
            return;
        }
        if (_handOn != floor.Number)
        {
            _handOn = floor.Number;
            _hand.Arrive();
        }
        _hand.Pays = Pays;
        var pressed = FreePressed;
        var mouse = Game.Mouse;
        if (mouse.IsOver && _book == null)
        {
            var at = ((int)mouse.PictureX, (int)mouse.PictureY);
            bool clicks = mouse.Left.IsPressed;
            pressed |= (clicks ? Buttons.A : 0) | (mouse.Right.IsPressed || mouse.Wheel < 0 ? Buttons.B : 0) | (mouse.Wheel > 0 ? Buttons.Y : 0);
            _mouse ??= at;
            if (clicks || Far(at, _mouse.Value) > 2)
            {
                // (it was moved: he points there; the cross goes on from there)
                var (x, y) = InWorld(mouse.PictureX, mouse.PictureY);
                (_pointX, _pointY) = (Math.Clamp(x - floor.ToWorldX(0), 40, 472), Math.Clamp(y - floor.ToWorldY(0), 40, 472));
                _mouse = at;
            }
        }
        if (!_far)
        {
            // (from near the guest walks on, and the hand comes with the picture)
            var seen = Game.World.View;
            _pointX = Math.Clamp(Math.Clamp(_pointX, seen.X - floor.ToWorldX(0) + 24, seen.X + seen.Width - floor.ToWorldX(0) - 24), 40, 472);
            _pointY = Math.Clamp(Math.Clamp(_pointY, seen.Y - floor.ToWorldY(0) + 48, seen.Y + seen.Height - floor.ToWorldY(0) - 24), 40, 472);
        }
        _handKeys = Math.Max(0, _handKeys - 1);
        var act = _hand.Act;
        if (!_hand.FrameAt(floor, _pointX, _pointY, pressed))
        {
            return;
        }
        House.Notes["hand"] = House.Notes.GetValueOrDefault("hand") + 1;
        Tower.Say($"HAND: {act} at {_pointX:F0},{_pointY:F0} on floor {floor.Number}, till {House.Till}");
        Did(floor, act);
    }

    private static int Far((int X, int Y) a, (int X, int Y) b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private bool Pays(int rupees)
    {
        if (House.Till < rupees)
        {
            return false;
        }
        House.Till -= rupees;
        Other("Your own hand", -rupees);
        return true;
    }

    // whom it was about: the nearest, or everybody where the whole floor feels it
    private void Did(Floor floor, HandAct act)
    {
        bool helps = act is HandAct.Fairy or HandAct.Rope or HandAct.Sign or HandAct.Light, all = act is HandAct.Machine or HandAct.Lamps or HandAct.Door;
        int reach = act switch { HandAct.Pot => 52, HandAct.Fairy or HandAct.Rope or HandAct.Light => 130, _ => 90 };
        var near = all ? null : Pointed(reach);
        foreach (var who in Visitors.Here)
        {
            if (!all && who != near)
            {
                continue;
            }
            (who.Helped, who.Teased) = helps ? (who.Helped + 1, who.Teased) : (who.Helped, who.Teased + 1);
            if (!all || who == (Pointed(500) ?? who))
            {
                who.Say(Thoughts.Hand(who, act, who.Dice), 110);
            }
        }
    }

    private void DrawHand(Floor floor)
    {
        if (_pointed > 0 && HandIsOut && _handOn == floor.Number)
        {
            _hand.Draw(floor);
        }
    }

    // at the bottom right: what it would do, and what that costs
    private int HandPlateHigh()
    {
        if (!HandIsOut || _book != null)
        {
            return 0;
        }
        const int High_ = 28;
        int right = 250 + Game.Graphics.View.Current.Sides;
        var of = (_hand.Act, _hand.Name, _hand.Price, (int)(_hand.Resting * 14), _hand.No == HandNo.Rest ? HandNo.None : House.Till < _hand.Price ? HandNo.Purse : _hand.No);
        if (_plate == null || _plateOf != of)
        {
            _plateOf = of;
            var name = GeraldArt.Ink(of.Name, of.Item5 is HandNo.None ? 0xfff8f8f8 : 0xff9890a0);
            var price = GeraldArt.Ink(of.Item5 switch { HandNo.Purse => "the till is empty", HandNo.Place => "not there", HandNo.Enough => "that is enough", HandNo.Floor => "not here", _ => of.Price == 1 ? "1 rupee" : of.Price + " rupees" }, of.Item5 is HandNo.None ? Numbers.Green : 0xff8080f0);
            int wide = 30 + Math.Max(name.Width, price.Width);
            var pad = new GardenArt.Pad(wide, High_).Box(1, 0, wide - 2, High_, 0xff281810).Box(0, 1, wide, High_ - 2, 0xff281810).Box(4, 5, 18, 18, 0xff503828).Put(HandArt.Icons[(int)of.Act], 5, 6);
            if (of.Item4 > 0)
            {
                pad.Box(5, 21 - of.Item4, 16, 1, Numbers.Gold);   // (it rests: the line comes down)
            }
            _plate = pad.Put(name, 26, 2).Put(price, 26, 13).Image();
        }
        int y = High - 6 - High_;
        Draw(_plate, right - _plate.Width, y);
        if (_handKeys == 0)
        {
            return High_ + 4;
        }
        if (_plateKeys == null)
        {
            var words = GeraldArt.Ink("A: do it   Y B: another   L: near   R: who   X: faster", 0xffd0c8c0);
            _plateKeys = new GardenArt.Pad(words.Width + 8, 14).Box(1, 0, words.Width + 6, 14, 0xff281810).Box(0, 1, words.Width + 8, 12, 0xff281810).Put(words, 4, 1).Image();
        }
        Draw(_plateKeys, right - _plateKeys.Width, y - 16);
        return High_ + 20;
    }
}
