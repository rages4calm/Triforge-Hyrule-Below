using Triforge.Api;

namespace HyruleBelow;

/// The seller of the gardens sells umbrellas to people who fall. From Link's second fall on he hangs beside him under his own and
/// asks less every time; the sixth time he gives it away, and has none himself then. Who has it lands softly.
internal sealed class Umbrella : Part
{
    private const string Holes = "gags.holes", Pitch = "gags.umbrella", Told = "gags.umbrella.told";   // Pitch: 1 to 5 asked, 6 given

    private static readonly string[] s_asks = ["Umbrella? Only 90!", "70! It has a handle!", "50! You fall a LOT!", "30! I have children!", "TEN! I beg you! TEN!", "FINE. Take it."];
    private static readonly string[] s_after = ["You're welcome!", "Worth it!", "How's the view?", "Tell your friends!", "No regrets!"];

    private const SpriteId Seller = SpriteId.BottleVendor;

    private enum Scene_ { None, Asks, Gives, Sails, Passes }

    private Scene_ _scene;
    private string _text;
    private int _side, _still;
    private float _x, _y;      // where he was last, in the picture

    public static bool Has => Tower.Climb?.Notes.GetValueOrDefault(Pitch) >= 6;

    /// What he says in his garden, once, after he has given it away; null: the usual.
    public static string Greets() => Has && Tower.Climb.Notes.TryAdd(Told, 1) ? "It suits you. I take the stairs now." : null;

    public override void Begin(bool resumed) => Forget();
    public override void End() => Forget();

    private void Forget() => (_scene, _text, _still) = (Scene_.None, null, 0);

    public override void Leave(Floor floor, Way way)
    {
        Forget();
        if (way is not (Way.Hole or Way.Thrown) || Tower.Stage || BossRush.Is)
        {
            return;
        }
        int fall = Extras.Count(Holes), pitch = Tower.Climb.Notes.GetValueOrDefault(Pitch);
        _side = Game.Link.X - floor.ToWorldX(0) > 330 ? -1 : 1;
        if (pitch >= 6)
        {
            bool passes = fall % 3 == 0;
            (_scene, _text) = passes ? (Scene_.Passes, s_after[fall / 3 % s_after.Length]) : (Scene_.Sails, null);
        }
        else if (fall >= 2)
        {
            Tower.Climb.Notes[Pitch] = pitch + 1;
            (_scene, _text) = (pitch == 5 ? Scene_.Gives : Scene_.Asks, s_asks[pitch]);
        }
    }

    /// He stands under it in the air instead of turning over.
    public bool Holds(int frame) => _scene is Scene_.Sails or Scene_.Passes || _scene == Scene_.Gives && frame >= Hands;

    private const int Hands = 40;

    /// In the fall (StairTrip), before Link himself is drawn: x, y his body's left upper corner in the picture.
    public void Paint(Scene scene, int t, float x, float y, float size)
    {
        if (_scene == Scene_.None)
        {
            return;
        }
        var umbrella = Extras.Umbrella;
        float In(float from, float to) => Scene.Smooth((t - from) / (to - from));
        void Shade(float bx, float by, float big) => scene.Put(umbrella.GetPixels(), umbrella.Width, umbrella.Height, bx + 8 - 14 * big, by + 11 - 29 * big, big);
        void He(float bx, float by, bool down = false)
        {
            if (Extras.Look(Seller, t / 6 % 2, 0, _side > 0, down) is { } look)
            {
                scene.Put(look.GetPixels(), look.Width, look.Height, bx + 8 - look.Width / 2, by + 16 - look.Height / 2, 1);
            }
        }
        float hx = x + _side * 34, hy = y + 2 * MathF.Sin(t * .2f);
        switch (_scene)
        {
            case Scene_.Asks:
                // under an umbrella one falls slower: he comes from below, and stays behind above
                hy += 150 * (1 - In(0, 16)) - 190 * In(58, 80);
                Shade(hx, hy, 1);
                He(hx, hy);
                break;
            case Scene_.Gives:
                hy += 150 * (1 - In(0, 16)) + 260 * In(Hands + 4, 72);
                float over = In(Hands - 10, Hands);
                He(hx, hy, t > Hands + 6 && t / 5 % 2 == 0);
                Shade(hx + (x - hx) * over, over < 1 ? hy + (y - hy) * over : y, over < 1 ? 1 : size);
                break;
            default:
                Shade(x, y, size);
                if (_scene == Scene_.Passes)
                {
                    hy = y - 150 + 330 * t / 76f;
                    He(hx, hy, t / 7 % 2 == 0);
                }
                break;
        }
        (_x, _y) = (hx, hy);
        if (_text != null && t > 6)
        {
            // (his words keep to the picture, also when he does not)
            var sign = GardenArt.Sign(_text, Numbers.Gold);
            float sx = Math.Clamp(hx + 8 - sign.Width / 2, 4, 252 - sign.Width), sy = Math.Clamp(y - 44, 34, 190);
            scene.Put(sign.GetPixels(), sign.Width, sign.Height, sx, sy, 1);
        }
    }

    public override void Frame(Floor floor)
    {
        var link = Game.Link;
        if (Tower.Frame % 12 == 0 && link.State == LinkState.Ground && link.SwordFrames == 0 && link.Z == 0 && !link.IsDashing)
        {
            LinkPicture.Remember();
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_scene == Scene_.None)
        {
            return;
        }
        if (Holds(999))
        {
            var link = Game.Link;
            Crew.Each(_ =>
            {
                var m = Game.Memory;
                if (m.link_health_current < m.link_health_capacity)
                {
                    m.link_health_current = (byte)Math.Min(m.link_health_capacity, m.link_health_current + 8);
                }
            });
            Tower.Part<Numbers>().Show("SOFT LANDING", Numbers.Green, link.X + 8, link.Y - 12);
            Game.Sound.PlayEffect(SoundEffect.WingFlap);
        }
        if (_scene == Scene_.Gives)
        {
            Tower.Announce("One umbrella, hardly used. He seemed upset.");
        }
        (_scene, _still) = (Scene_.None, _text != null ? 70 : 0);
    }

    // his last words hang in the air a little longer than he does
    public override void Always()
    {
        if (_still > 0 && Tower.Here is { } floor && !Tower.Riding)
        {
            var (x, y) = floor.LinkAt;
            Extras.Bubble(floor, _text, x + 8 + _side * 26, y - 24 - (70 - _still) / 4, Numbers.Gold);
            _still--;
        }
    }
}
