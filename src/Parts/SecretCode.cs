using Triforge.Api;

namespace HyruleBelow;

/// Up up down down left right left right B A, in a garden.
internal sealed class SecretCode : Part
{
    private static readonly Buttons[] s_code = [Buttons.Up, Buttons.Up, Buttons.Down, Buttons.Down, Buttons.Left, Buttons.Right, Buttons.Left, Buttons.Right, Buttons.B, Buttons.A];
    private const Buttons Counts = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right | Buttons.A | Buttons.B;
    private const int Coins = 30;

    private readonly int[] _at = new int[Crew.Most], _last = new int[Crew.Most];   // (each has his own fingers)
    private int _rain = -1, _x, _y;
    private bool _hen;

    public override void Begin(bool resumed) => Forget();
    public override void End() => Forget();

    // (what is still in the air is his all the same)
    public override void Leave(Floor floor, Way way)
    {
        if (_rain >= 0 && !_hen)
        {
            Game.Link.Rupees += Coins - Landed(_rain);
        }
        Forget();
    }

    private void Forget()
    {
        _rain = -1;
        Array.Clear(_at);
        Array.Clear(_last);
    }

    private static int Landed(int t) => Math.Clamp((t - Falls) / 3 + 1, 0, Coins);
    private const int Falls = 40;

    public override void Frame(Floor floor)
    {
        if (_rain >= 0)
        {
            int before = _hen ? 0 : Landed(_rain++), now = _hen ? 0 : Landed(_rain);
            if (_hen)
            {
                _rain++;
            }
            if (now > before)
            {
                Game.Link.Rupees += now - before;
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
            }
            if (_hen && _rain == Falls)
            {
                Game.Sound.PlayEffect(SoundEffect.Thud);
                Game.Sound.PlayEffect(SoundEffect.Cucco);
            }
            if (_rain > 240)
            {
                _rain = -1;
            }
            return;
        }
        Crew.Each(Listen, floor);
    }

    private void Listen(Floor floor)
    {
        int who = Crew.Now;
        var pressed = Tower.Pressed & Counts;
        if (pressed == 0 || !Garden.StandsOn(floor))
        {
            _at[who] = pressed == 0 && Tower.Frame - _last[who] < 90 ? _at[who] : 0;
            return;
        }
        _last[who] = Tower.Frame;
        _at[who] = pressed == s_code[_at[who]] ? _at[who] + 1 : pressed == Buttons.Up ? 1 : 0;
        if (_at[who] < s_code.Length || _rain >= 0)
        {
            return;
        }
        _at[who] = 0;
        _hen = Extras.Count("gags.code") > 1;
        _rain = 0;
        (_x, _y) = floor.LinkAt;
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Tower.Announce(_hen ? "The budget is used up. Here is a chicken." : "Thirty rupees. Thirty lives were not in the budget.");
        Tower.SaveSoon();
    }

    public override void Always()
    {
        if (_rain < 0 || Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        if (_hen)
        {
            // it falls like a stone, sits there, and goes away without a word
            int down = Math.Min(_rain, Falls), walk = Math.Max(0, _rain - 130);
            var look = Extras.Look(SpriteId.Cucco, _rain < Falls || walk > 0 ? _rain / 4 % 2 : 0, 0, walk > 0);
            if (look != null && (_rain < 215 || _rain % 4 < 2))
            {
                Game.Graphics.DrawWorldInFront(look, 0, floor.ToWorldX(_x + 30 + walk), floor.ToWorldY(_y + 22 - look.Height - (int)(160 * (1 - down * down / (float)(Falls * Falls)))), 2);
            }
            if (_rain is > 60 and < 128)
            {
                Extras.Bubble(floor, "...", _x + 38, _y - 2);
            }
            return;
        }
        for (int k = 0; k < Coins; k++)
        {
            int t = _rain - k * 3;
            var coin = Extras.Coin;
            if (t is < 0 or >= Falls)
            {
                continue;
            }
            float way = k * 2.4f, far = 8 + k * 7 % 24;
            Game.Graphics.DrawWorldInFront(coin, 0, floor.ToWorldX((int)(_x + 8 - coin.Width / 2 + far * MathF.Cos(way))), floor.ToWorldY((int)(_y + 8 + far * .6f * MathF.Sin(way) - 150 * (1 - t * t / (float)(Falls * Falls)))), 2);
        }
    }
}
