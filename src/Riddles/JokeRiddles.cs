using Triforge.Api;

namespace HyruleBelow;

/// The hardest riddle of all: one plate, right there, with arrows.
internal sealed class EasyRiddle : Riddle
{
    public override string Hello => "This riddle has defeated kings. Take all the time you need.";
    public override string Help => "The plate. The one with the arrows. All of the arrows.";
    public override string More => "Walk to the plate. Stand on it. I believe in you.";
    public override string Bravo => "INCREDIBLE. We will name this floor after you.";
    public override int Extra => 30;

    private const float X = 256, Y = 226;

    protected override void Work()
    {
        if (AnyIn(X - 13, Y - 11, 26, 22))
        {
            Done = 1;
        }
    }

    private static readonly SoundEffect[] s_noise = [SoundEffect.Secret, SoundEffect.ItemGet, SoundEffect.Cucco, SoundEffect.Chime, SoundEffect.SwordShine, SoundEffect.Cucco];

    protected override void After()
    {
        if (Won < 400 && Won % 40 == 5)
        {
            Game.Sound.PlayEffect(s_noise[Won / 40 % s_noise.Length]);
        }
        if (Won < 420 && Won % 55 == 10)
        {
            Say(new[] { "GENIUS!", "HOW?!", "BRAVO!", "A LEGEND!", "I'M CRYING!", "MARRY MY SISTER!", "ENCORE!" }[Won / 55 % 7], 190 + Won * 37 % 140, 262 + Won * 13 % 70, 70, Numbers.Gold);
        }
    }

    public override void Draw(bool here)
    {
        Put(RiddleArt.Slab(28, 24, 0xf0b838, Won > 0, Won > 0 ? "YES" : "HERE"), X - 14, Y - 12);
        for (int k = 0; k < 8 && Won == 0; k++)
        {
            float turn = k * MathF.Tau / 8;
            if (k == 6)
            {
                continue;   // (that one points down onto it, below)
            }
            Put(RiddleArt.Slab(8, 8, (Age / 12 + k) % 2 == 0 ? 0xf8f0a0 : 0xe84040), X - 4 + 34 * MathF.Cos(turn), Y - 4 + 28 * MathF.Sin(turn));
        }
        if (Won == 0)
        {
            Put(RiddleArt.Arrow[Age / 16 % 2], X - 11, Y - 46 + 4 * MathF.Sin(Age * .15f), 480);
        }
        // those who have come to see it
        for (int k = 0; k < 22; k++)
        {
            float x = 168 + k % 11 * 17.5f, y = 312 + k / 11 * 22;
            float high = Won > 0 && Won < 450 ? Math.Abs(12 * MathF.Sin(Won * .22f + k * 1.3f)) : 0;
            if (Won == 0 && !here)
            {
                continue;
            }
            Stand(RiddleArt.Chicken(high > 2 ? Age / 3 + k : 0, x < 256), x, y, high);
        }
    }

    public override int Play(Func<float, float, Func<int, int, bool>, int> walk) => walk(X, Y, null);
}

/// Please do not step on the plate.
internal sealed class DoNotRiddle : Riddle
{
    private static readonly string[] s_said =
    [
        "We said do NOT.", "It isn't even connected to anything.", "Please think of the plate.", "This is going into your file.", "The plate has asked for a lawyer.",
        "You are doing this on purpose.", "...", "FINE. Have your stairs.",
    ];

    private const float X = 256, Y = 262;
    private const int Good = 25 * 60;
    private int _steps, _quiet, _last = -999;
    private bool _on;

    public override string Hello => "Please do not step on the plate.";
    public override string Help => "You could also just not do it. Nobody has ever tried.";
    public override string More => "Just stay off the plate for a while. Or step on it. Everybody does.";
    public override string Bravo => _steps == 0 ? "You really didn't. Nobody has ever not. Here, take more money." : null;
    public override int Extra => _steps == 0 ? 70 : 0;

    public override void Start() => Count = s_said.Length;

    protected override void Work()
    {
        bool on = AnyIn(X - 13, Y - 11, 26, 22);
        _quiet = _steps == 0 ? _quiet + 1 : 0;
        if (on && !_on && Age - _last > 80)   // (what we say wants to be read)
        {
            _last = Age;
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
            Tower.Announce(s_said[_steps]);
            if (_steps == 0)
            {
                Slips++;
            }
            Done = ++_steps;
        }
        _on = on;
        if (_steps == 0 && _quiet == Good * 2 / 3)
        {
            Tower.Announce("You are still not doing it. Remarkable.");
        }
        if (_quiet >= Good)
        {
            Done = Count;
        }
    }

    public override void Draw(bool here)
    {
        Put(RiddleArt.Slab(28, 24, 0xc83838, here && _on), X - 14, Y - 12);
        // tape around it, and a sign. Then another sign
        for (int k = 0; k < 10; k++)
        {
            int color = k % 2 == 0 ? 0xf8d840 : 0x282020;
            Put(RiddleArt.Plain(8, 3, color), X - 40 + k * 8, Y - 30);
            Put(RiddleArt.Plain(8, 3, color), X - 40 + k * 8, Y + 28);
        }
        Put(s_sign, X - s_sign.W / 2, Y - 62, Y - 30);
        for (int k = 0; here && k < Math.Min(4, _steps); k++)
        {
            Put(s_more[k], X + (k % 2 == 0 ? -84 : 34), Y - 24 + k / 2 * 26, Y + k / 2 * 26);
        }
    }

    private static readonly Pic s_sign = RiddleArt.Paper(["DO NOT STEP"]);
    private static readonly Pic[] s_more = [RiddleArt.Paper(["NO"], 48), RiddleArt.Paper(["STILL NO"]), RiddleArt.Paper(["WHY"], 48), RiddleArt.Paper(["SHAME"])];

    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
#if LAB
        if (Lab.Lab.Has("GOOD"))
        {
            return 0;
        }
#endif
        return _on ? walk(X, Y + 30, null) : walk(X, Y, null);
    }
}
