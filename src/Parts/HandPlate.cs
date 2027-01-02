using Triforge.Api;

namespace HyruleBelow;

/// The small display of whoever is the tower, in the lower right corner: what the hand would do, what that costs, what is in the
/// purse; and for the first seconds on a floor his own buttons. Where the tower's voice or the hand itself needs the corner it
/// slides up under the hearts.
internal static class HandPlate
{
    public const int Width = 124, Height = 30;
    private const int Left = 23, Bar = Width - Left - 6;

    private static readonly uint s_back = GardenArt.C(28, 20, 40), s_dark = GardenArt.C(60, 44, 72), s_grey = GardenArt.C(136, 128, 144), s_pale = GardenArt.C(200, 192, 208);

    private static ModImage s_plate, s_keys;
    private static (string Name, HandAct Act, int Purse, int Price, int Tired, bool Can, bool Waits, uint Color, int Leaves) s_of;
    private static string s_keysOf;
    private static float s_lift;   // (only the picture: nothing hangs on it)

    public static void Draw(ModHudPart part, LinkPlayer who, TowerHand hand, bool rests, int age, float leaves, bool speaks, int handX, int handY)
    {
        var view = Game.Graphics.View.Current;
        var seen = Game.World.View;
        int x = 256 + view.Sides - 6 - Width, y = (view.Taller ? 240 : 224) - 6 - Height;
        float back = Math.Max(1, seen.Height / (view.Taller ? 240f : 224f));   // (the picture stands back, the display does not)
        bool under = !rests && handX + 30 > seen.X + seen.Width - (Width + 6) * back && handY + (s_lift > 0 ? 50 : 34) > seen.Y + seen.Height - (Height + 24) * back;
        s_lift = Math.Clamp(s_lift + (speaks || under ? .125f : -.125f), 0, 1);
        y -= (int)((y - 62) * s_lift * s_lift * (3 - 2 * s_lift));
        part.Area = new Box(x, y, Width, Height);
        var at = part.Place;
        int up = view.Taller ? 8 : 0;
        var of = (hand.Name, hand.Act, hand.Purse, hand.Price, (int)(hand.Resting * 16), hand.No is HandNo.None or HandNo.Rest or HandNo.Purse, rests, hand.Color, (int)(leaves * 20));
        if (s_plate == null || s_of != of)
        {
            s_of = of;
            s_plate = Make();
        }
        Machine.InFront(s_plate, at.X, at.Y - up);
        if (age > 420 && leaves == 0 && !rests)
        {
            return;
        }
        string keys = rests ? $"{who.ButtonName(Buttons.B)}: get up" : $"{who.ButtonName(Buttons.L)} {who.ButtonName(Buttons.R)}: turn   {who.ButtonName(Buttons.A)}: do   {who.ButtonName(Buttons.B)}, held: get up";
        if (s_keysOf != keys)
        {
            var words = Letters.Picture(keys, Numbers.White);
            s_keysOf = keys;
            s_keys = new GardenArt.Pad(words.Width + 8, 15).Box(1, 0, words.Width + 6, 15, s_back).Box(0, 1, words.Width + 8, 13, s_back).Put(words, 4, 0).Image();
        }
        Machine.InFront(s_keys, at.X + Width - s_keys.Width, at.Y - s_keys.Height - 1 - up);
    }

    private static ModImage Make()
    {
        var px = Pixels.Plate(Width, Height, s_back);
        var pad = new GardenArt.Pad(Width, Height);
        Array.Copy(px, pad.Px, px.Length);
        pad.Box(3, 4, 18, 18, s_dark);
        if (s_of.Waits)
        {
            // in the chair: it begins on the next floor
            return pad.Put(HandArt.Small, 4, 5).Put(Letters.Picture("You are the tower", s_of.Color), Left, 1).Put(Letters.Picture("from upstairs on.", s_pale), Left, 13).Image();
        }
        pad.Put(HandArt.Icons[(int)s_of.Act], 4, 5);
        // what still rests comes up from below
        for (int y = 5; y < 5 + s_of.Tired; y++)
        {
            for (int x = 4; x < 20; x++)
            {
                int k = y * Width + x;
                pad.Px[k] = LandView.Mix(pad.Px[k], s_back, 176) | 0xff000000;
            }
        }
        pad.Put(Letters.Picture(s_of.Name, s_of.Can && s_of.Purse >= s_of.Price ? Numbers.White : s_grey), Left, 1);
        int full = s_of.Purse * Bar / TowerHand.Full, price = s_of.Price * Bar / TowerHand.Full;
        pad.Box(Left, 18, Bar, 6, s_dark).Box(Left, 18, full, 6, s_of.Purse >= s_of.Price ? s_of.Color : s_grey).Box(Left, 18, full, 1, Numbers.White).Box(Left + price, 16, 1, 10, Numbers.White);
        if (s_of.Leaves > 0)
        {
            pad.Box(3, Height - 5, (Width - 6) * s_of.Leaves / 20, 2, Numbers.Red);
        }
        return pad.Image();
    }
}
