using Triforge.Api;

namespace HyruleBelow;

/// How the Head Chef looks: himself, his pot, all that flies and lies about, the dish with its dome, and what he understands
/// at last.
internal sealed partial class ChefFight
{
    private const uint White = 0xffffffff, Red = 0xff4434d0, Copper = 0xff3c6cd2, Green = 0xff3cb064, Frost = 0xfff0dca0, Dust = 0xffb8b0b8, Yellow = 0xff70e0ff, Wood = 0xff447cbc, Ink = 0xff200c16, Flour = 0xffe8e4f0;   // 0xAABBGGRR
    private const int TastesAt = 46, KnowsAt = 122, KissesAt = 192, WritesAt = 226, GoesAt = 290, GoneAt = 330;    // of his end

    private static readonly string[] s_foods = ["tomato", "carrot", "fish", "boot", "sock", "clock"];
    private static readonly Dictionary<(string, int), ModImage> s_images = new();
    private static readonly ModImage[] s_drops = new ModImage[2];
    private static uint[] s_round, s_lane;

    private static OwnArt Chef => OwnArt.Of("chef", 4);

    protected override void Paint(Floor floor)
    {
        Lying(floor);
        Pot(floor);
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        if (Phase == 2)
        {
            Mills(floor);
        }
        var (tag, age) = Pose();
        BossArt.Shadow(floor, X, Y - 2, 46, 14, 110);
        Chef.Draw(floor, tag, age, X + (_does == Does.Itches ? Age / 2 % 2 : 0), Y, 0, _flip, Hurt > 18);
        if (_does == Does.Holds)
        {
            // over his head, so that everybody sees what comes
            float up = Math.Min(1, Age / 10f);
            Draw(floor, "chef_food", s_foods[(int)_food], X, Y - 2, 40 + 42 * up + MathF.Sin(Age * .3f), Y + 1);
        }
        if (_does == Does.Lifts && _domeAge > 0)
        {
            Draw(floor, "chef_cloche", "dome", X, Y, 74 + Math.Min(Age, 6), Y + 1);
        }
        if (_does == Does.Sneezes && Age < 44)
        {
            // there goes the lid
            Draw(floor, "chef_lid", "lid", X + (_flip ? 1 : -1) * (14 + Age * 3), Y, 20 + Age * 2.6f - Age * Age * .07f, Y + 2);
        }
        foreach (var thing in _things)
        {
            BossArt.Shadow(floor, thing.X, thing.Y, 14, 5);
            Draw(floor, "chef_food", s_foods[(int)thing.Is], thing.X, thing.Y + 4, 10 + MathF.Abs(MathF.Sin(thing.Age * .22f)) * 5, thing.Y + 4, thing.Dx < 0);
        }
        foreach (var it in _souffles)
        {
            const int lands = 18;
            float t = Math.Min(1, it.Age / (float)lands), x = it.FromX + (it.X - it.FromX) * t, y = it.FromY + (it.Y - it.FromY) * t;
            int stage = it.Age < 40 ? 0 : it.Age < 62 ? 1 : it.Age < SouffleLasts - 12 ? 2 : 3;
            Draw(floor, "chef_souffle", "s" + stage, x + (stage > 1 ? it.Age / 2 % 2 : 0), y + 5, 60 * t * (1 - t) * 2, y + 5);
        }
        if (_pinWay != 0 && _pinAge > PinWarns)
        {
            BossArt.Shadow(floor, _pinX, _pinY + 1, 66, 9);
            OwnArt.Of("chef_pin", 1).Draw(floor, "rolls", _pinAge, _pinX, _pinY + 3);
        }
        foreach (var cloud in _clouds)
        {
            OwnArt.Of("chef_pepper", 6).Draw(floor, "drifts", cloud.Age, cloud.X, cloud.Y + 8, 4, foot: cloud.Y + 12);
        }
        Dome(floor);
    }

    private static void Draw(Floor floor, string art, string tag, float x, float y, float z, float foot, bool flip = false) => OwnArt.Of(art, 4).Draw(floor, tag, 0, x, y, z, flip, foot: foot);

    private (string Tag, int Age) Pose()
    {
        if (Hurt > 6 && IsOpen || _does == Does.Reels && Age < 30)
        {
            return ("hurt", Age);
        }
        return _does switch
        {
            Does.Strolls or Does.Comes => ("walks", Age),
            Does.Stalks => ("stalks", Age),
            Does.Runs => ("walks", Age * 2),
            Does.Holds => ("holds", Age),
            Does.Throws => ("throws", Age),
            Does.Rolls => Age < 26 ? ("orders", Age) : ("rolls", Age),
            Does.Sniffs or Does.Listens => ("sniffs", Age),
            Does.Tastes => ("tastes", Age),
            Does.Ill => ("ill", Age),
            Does.Swings => ("swings", Age),
            Does.Deals => Age < 34 || IsLate && Age is > 44 and < 60 ? ("swings", Age) : ("hits", Math.Min(Age - 34, 20)),
            Does.Hits => ("hits", Age),
            Does.Itches => ("itches", Age),
            Does.Sneezes => Age < 30 ? ("sneezes", Age) : ("sniffles", Age),
            Does.Serves => ("points", Age),
            Does.Lifts => Age < 44 ? ("lifts", Age) : ("stares", Age),
            Does.Bakes => Age % 36 is > 6 and < 16 ? ("throws", Age % 36 - 6) : ("orders", Age),
            Does.Reels => (Phase == 2 ? "guards" : "stands", Age),
            _ => ("stands", Age),
        };
    }

    private void Pot(Floor floor)
    {
        BossArt.Shadow(floor, PotX, PotY + 1, 60, 16, 120);
        bool rattles = _boils > 0;
        OwnArt.Of("chef_pot", 3).Draw(floor, _foul ? "foul" : rattles ? "boils" : "calm", Tower.Now.Frame, PotX + (rattles ? _boils / 2 % 2 * 2 - 1 : 0), PotY + 6, 0, foot: PotY + 4);
    }

    private void Mills(Floor floor)
    {
        for (int k = 0; k < 2; k++)
        {
            float x = PotX + s_sides[k] * MillX;
            BossArt.Shadow(floor, x, MillY, 26, 8);
            OwnArt.Of("chef_mill", 3).Draw(floor, _mills[k] == 0 ? "full" : _mills[k] > MillFills - 30 ? "turns" : "empty", _mills[k], x, MillY + 3);
        }
    }

    private void Dome(Floor floor)
    {
        if (_domeAge == 0)
        {
            return;
        }
        var art = OwnArt.Of("chef_cloche", 4);
        // the dish lies at his feet, and he stands on it
        art.Draw(floor, "empty", 0, _domeX, _domeY + 2, 0, foot: _domeY - 24);
        if (_does == Does.Lifts)
        {
            return;
        }
        if (_domeDown)
        {
            art.Draw(floor, _rings > 0 ? "rings" : "stands", _rings, _domeX, _domeY + 2, 0, foot: _domeY + 4);
        }
        else if (_domeZ < 189)
        {
            art.Draw(floor, "dome", 0, _domeX, _domeY + 2, _domeZ, foot: _domeY + 6);
        }
    }

    private void Lying(Floor floor)
    {
        foreach (var slick in _slicks)
        {
            OwnArt.Of("chef_slick").Lie(slick.Ice ? "ice" : "red", 0, slick.X, slick.Y, slick.Age > 940 ? (1000 - slick.Age) * 4 : 240);
        }
        if (Dying)
        {
            return;
        }
        foreach (var it in _souffles)
        {
            Tower.Now.View.Things.Add(new(s_round ??= Round(), 76, 46, it.X - 38, it.Y - 26, 0, 1, 0, 0) { Seen = it.Age / 6 % 2 == 0 || it.Age > SouffleLasts - 12 ? 256 : 130 });
        }
        if (_domeAge > 0 && !_domeDown)
        {
            // (red as soon as it stays where it is)
            int seen = _domeAge < 66 ? 60 : _domeAge / 4 % 2 == 0 ? 256 : 140;
            Tower.Now.View.Things.Add(new(s_round ??= Round(), 76, 46, _domeX - 38, _domeY - 27, 0, 1, 0, 0) { Seen = seen });
            BossArt.Shadow(floor, _domeX, _domeY - 3, 62, 20, _domeAge < 66 ? 40 : 40 + (int)((190 - _domeZ) * .5f));
        }
        if (_pinWay != 0 && _pinAge <= PinWarns + 20)
        {
            // flour, all the way
            Tower.Now.View.Things.Add(new(s_lane ??= Lane(), 64, 256, _pinX - 32, 208, 0, 1, 0, 0) { Seen = _pinAge / 6 % 2 == 0 ? 220 : 130 });
        }
    }

    private static uint[] Round()
    {
        var px = new uint[76 * 46];
        for (int k = 0; k < px.Length; k++)
        {
            float dx = (k % 76 - 37.5f) / 37, dy = (k / 76 - 22.5f) / 22, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) / MathF.Tau * 14 + 14;
            px[k] = far is < 1 and > .9f && turn % 1 < .66f ? Red : far is < 1.02f and > .86f && turn % 1 < .72f ? Ink : 0;
        }
        return px;
    }

    private static uint[] Lane()
    {
        var px = new uint[64 * 256];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % 64, y = k / 64, grain = (x * 7919 + y * 104729 + x * y * 31) % 97;
            bool edge = x is < 3 or > 60;
            px[k] = edge ? grain < 80 ? Flour : 0 : grain < 9 ? Flour : 0;
        }
        return px;
    }

    // one frame of a drawing, for what is thrown by the shots' own rules
    private static ModImage Art(string name, int age)
    {
        if (!s_images.TryGetValue((name, age), out var known))
        {
            var art = OwnArt.Of(name);
            s_images[(name, age)] = known = new ModImage(art.Width, art.Height, art.Pixels("spins", age));
        }
        return known;
    }

    // of the soup as it is now
    private static ModImage Drop(bool foul)
    {
        if (s_drops[foul ? 1 : 0] is not { } known)
        {
            var px = new uint[9 * 9];
            for (int k = 0; k < px.Length; k++)
            {
                int dx = k % 9 - 4, dy = k / 9 - 4, far = dx * dx + dy * dy;
                px[k] = far > 19 ? 0 : far > 11 ? Ink : dx + dy < -2 ? foul ? 0xffa8f8e0 : 0xffbce8ff : dx + dy < 2 ? foul ? 0xff6ce4c0 : 0xff64acf6 : foul ? Green : Copper;
            }
            s_drops[foul ? 1 : 0] = known = new ModImage(9, 9, px);
        }
        return known;
    }

    // ---- what he has cooked

    protected override bool Dies(Floor floor)
    {
        switch (Age)
        {
            case 0:
                Leave();
                _foul = true;
                Says("Wait. Something is... missing.", Tall, 44);
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                break;
            case TastesAt:
                Says("Boot. Pepper. Despair.", Tall, 70);
                break;
            case KnowsAt:
                Says("...It is GENIUS.", Tall, 64);
                Game.Sound.PlayEffect(SoundEffect.Secret);
                break;
            case WritesAt:
                Crumbs(X + 44, Y, White, 16);
                Game.Sound.PlayEffect(SoundEffect.PoofIn);
                Says("Soup of the day. EVERY day.", Tall, 60);
                break;
            case GoesAt:
                Says("The bill is on the house.", 40, 40);
                Crumbs(X, Y, White, 22);
                Crumbs(X, Y - 30, Dust, 22);
                Game.Sound.PlayEffect(SoundEffect.Poof);
                break;
        }
        return Age >= GoneAt;
    }

    private void PaintEnd(Floor floor)
    {
        if (Age >= WritesAt)
        {
            BossArt.Shadow(floor, X + 44, Y, 34, 8);
            Draw(floor, "chef_board", "board", X + 44, Y + 3, Math.Max(0, 10 - (Age - WritesAt) * 2), Y + 3);
        }
        if (Age < GoesAt)
        {
            var (tag, age) = Age < TastesAt ? ("hurt", Age) : Age < KnowsAt ? ("tastes", Age - TastesAt) : Age < KissesAt ? ("genius", Age - KnowsAt) : Age < WritesAt + 30 ? ("kisses", Age - KissesAt) : ("bows", Age - WritesAt - 30);
            BossArt.Shadow(floor, X, Y - 2, 46, 14, 110);
            Chef.Draw(floor, tag, age, X, Y);
            return;
        }
        // only the hat has not noticed yet
        float t = Age - GoesAt, z = Math.Max(0, 50 - t * t * .12f);
        BossArt.Shadow(floor, X, Y, 26, 8);
        Draw(floor, "chef_hat", "hat", X, Y + 3, z, Y + 3);
    }
}
