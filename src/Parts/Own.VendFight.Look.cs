using Triforge.Api;

namespace HyruleBelow;

/// What is seen of Exact Change: itself, what stands behind the glass, the buttons in the floor, foam, and its last sale.
internal sealed partial class VendFight
{
    private const uint Gold = 0xff48d0ff, GoldDark = 0xff2084d0, Light = 0xffe4faff, Dust = 0xff7c96bc, Foam = 0xffe4faff, FoamDark = 0xffacdcf0, Leaf = 0xff50d8a8, LeafDark = 0xff389048;   // 0xAABBGGRR
    private const int SwaysAt = 56, FallsAt = 104, ClunkAt = 186, GoneAt = 292;      // of its end

    private static ModImage[] s_crumbs;

    private static ModImage[] Crumbs => s_crumbs ??= [Crisp(false), Crisp(true)];

    private static OwnArt Him => OwnArt.Of("vend", 3);

    // one crisp, curled
    private static ModImage Crisp(bool turned)
    {
        var px = new uint[81];
        for (int k = 0; k < 81; k++)
        {
            int x = turned ? k / 9 : k % 9, y = turned ? k % 9 : k / 9;
            float far = (x - 4) * (x - 4) / 16f + (y - 4) * (y - 4) / 7f;
            px[k] = far > 1.05f ? 0 : far > .62f ? 0xff1c3470 : x < 4 && y < 5 ? 0xffa0f6ff : Gold;
        }
        return new ModImage(9, 9, px);
    }

    protected override void Paint(Floor floor)
    {
        Pads();
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        Marks(floor);
        bool lies = _does == Does.Lies;
        BossArt.Shadow(floor, X, Y - 1, lies ? 84 : 70, 14, 110);
        var (tag, age, flip) = Pose();
        bool shakes = _does == Does.Jams && Age < 8 || _does == Does.Frees && Age < 10;
        Him.Draw(floor, tag, age, X + (shakes ? Age / 2 % 2 * 4 - 2 : 0), Y, 0, flip, flash: Hurt > 18);
        PaintShelf(floor);
        PaintGoods(floor);
        PaintE5(floor);
        if (_does == Does.Sprays)
        {
            PaintFoam(floor);
        }
        if (_does == Does.Aims && Age > 6)
        {
            // (what is in its hand)
            OwnArt.Of("vend_big", 12).Draw(floor, _kind == Goods.Bag ? "chips" : "bar", 0, X + 48, Y + 1, 67);
        }
    }

    private (string Tag, int Age, bool Flip) Pose()
    {
        if (Hurt > 6)
        {
            return _does == Does.Lies ? ("liehurt", 24 - Hurt, !_right) : ("hurt", 24 - Hurt, false);
        }
        switch (_does)
        {
            case Does.Waits:
                return _wag > 0 ? ("wag", 60 - _wag, false) : (Age > 20 && _order < 0 ? "choose" : "idle", Age, false);
            case Does.Loads: return ("load", Age, false);
            case Does.Spits: return ("spit", Age, false);
            case Does.Aims: return ("aim", Age, false);
            case Does.Tosses: return ("toss", Age, false);
            case Does.Shakes: return ("shake", Age, false);
            case Does.Sprays: return ("spray", Age, false);
            case Does.Vends: return ("vend", Age, false);
            case Does.Jams: return (_right ? "stuckr" : "stuckl", Age, false);
            case Does.Frees: return (Age < 14 ? "shake" : "vend", Age, false);
            case Does.Opens: return ("open", Age, false);
            case Does.Slams: return ("slam", Age, false);
            case Does.Rocks: return ("lean", LeanFrame * 6 + 1, false);
            case Does.Tips: return ("tip", Age, !_right);
            case Does.Lies: return ("lie", Age, !_right);
            case Does.Rises: return Age < 16 ? ("lie", Age, !_right) : Age < 30 ? ("tip", Age < 23 ? 8 : 0, !_right) : ("lean", (Age < 37 ? _right ? 7 : 1 : _right ? 3 : 5) * 6 + 1, false);
            case Does.Goes: return ("run", Age, false);
            case Does.Begs: return _wag > 0 ? ("wag", 60 - _wag, false) : ("beg", Age, false);
            case Does.Brings: return Age < 60 ? ("vend", Age, false) : ("run", 0, false);
            case Does.Flees: return ("run", Age, false);
            case Does.Faints: return ("faint", Age, false);
            case Does.Gulps: return Age < 36 ? ("spit", 0, false) : ("slam", Age - 36, false);
            default: return ("idle", Age, false);
        }
    }

    // the three things behind the glass; one of them where it should not be
    private void PaintShelf(Floor floor)
    {
        if (Hurt > 6 || Phase > 1 || _does is Does.Opens or Does.Slams or Does.Shakes || _does == Does.Frees && Age < 14)
        {
            return;
        }
        var art = OwnArt.Of("vend_small", 3);
        for (int k = 0; k < 3; k++)
        {
            float x = X - 16 + 12 * k, z = 34;
            if (_sold[k])
            {
                continue;
            }
            if (k == _order && _does is Does.Vends or Does.Jams or Does.Frees && k == _order)
            {
                // to the front it goes, over the edge, and hangs
                (x, z) = _does == Does.Vends ? (x, z - Math.Min(3, Age / 16)) : (X + (_right ? 8 : -18) + (Age / 5 % 2), 26);
                if (_does == Does.Frees)
                {
                    z = Math.Max(8, 26 - (Age - 14) * 2);
                }
            }
            art.Draw(floor, s_goods[k], 0, x, Y, z, foot: Y + 1);
        }
    }

    private void Pads()
    {
        var art = OwnArt.Of("vend_pad");
        for (int k = 0; k < 3; k++)
        {
            bool sells = !Dying && Sells(k), e5 = Phase == 3 && k == 1;
            string state = sells ? _pressed == k || _order == k ? "down" : "lit" : _order == k && Phase == 1 ? "down" : "dark";
            art.Lie($"{(e5 ? "e5" : s_goods[k])}_{state}", 0, s_padX[k], PadY);
        }
    }

    // what is going to happen, on the floor
    private void Marks(Floor floor)
    {
        var mark = OwnArt.Of("vend_mark");
        foreach (var good in _goods.Where(g => g.Kind == Goods.Bag))
        {
            mark.Lie("mark", good.Age, good.Dx, good.Dy);
            BossArt.Shadow(floor, good.X, good.Y, 14, 6, 80);
        }
        if (_does == Does.Jams && Age > 100)
        {
            mark.Lie("mark", Age, X + (_right ? 50 : -50), Y - 4);   // (here)
        }
        if (_does == Does.Shakes && Age > 14)
        {
            for (int far = 44; far < JetLong; far += 22)
            {
                float x = X + far * MathF.Cos(_jet), y = Y + far * MathF.Sin(_jet);
                if (y > 212 && FightTools.IsFloor(floor, x, y) && Age / 5 * 22 > far - 44 - 44)
                {
                    BossArt.Shadow(floor, x, y, 22, 12, 70 + Age / 4 % 2 * 40);
                }
            }
        }
    }

    private void PaintGoods(Floor floor)
    {
        foreach (var good in _goods)
        {
            var (name, tag, up) = good.Kind switch
            {
                Goods.Can => ("vend_can", "roll", 4), Goods.Coin => ("vend_coin", "spin", 4), Goods.Bag => ("vend_big", "chips_turns", 5), _ => ("vend_big", "bar_turns", 5),
            };
            var art = OwnArt.Of(name, up);
            if (good.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(art.Pixels(tag, good.Age), art.Width, art.Height, good.X - art.Width / 2f, good.Y - art.Height / 2f, good.Deep, 1, Math.Min(180, (int)good.Deep), 0xffb0a090));
                continue;
            }
            if (good.Kind != Goods.Bag)
            {
                BossArt.Shadow(floor, good.X, good.Y, 14, 6);
            }
            art.Draw(floor, tag, good.Kind == Goods.Bar ? good.Age * 2 : good.Age, good.X, good.Y + 2, good.Z);
        }
    }

    private void PaintE5(Floor floor)
    {
        if (_e5.Is == Crawls.Inside)
        {
            return;
        }
        float x = _e5.X, y = _e5.Y, z = _e5.Z;
        var art = OwnArt.Of("vend_e5", 3);
        if (_does == Does.Gulps)
        {
            // back through the flap
            float t = Math.Min(1, Age / 36f);
            (x, y, z) = (x + (X - x) * t, y + (Y + 2 - y) * t, 26 * MathF.Sin(t * MathF.PI));
            art.Draw(floor, "wait", 0, x, y, z, foot: Y + 3);
            return;
        }
        string tag = _e5.Is switch { Crawls.Loves => "love", Crawls.Naps => "nap", Crawls.Follows when _does == Does.Flees => "hop", _ => "wait" };
        if (z < 30)
        {
            BossArt.Shadow(floor, x, y, 30, 8);
        }
        art.Draw(floor, tag, tag == "hop" ? _e5.Age % HopLasts * 25 / HopLasts : _e5.Age, x, y, z, _e5.Flip);
        if (_e5.Is == Crawls.Loves && _e5.Age % 26 == 1 && Tower.Now.Playing)
        {
            Motes.Add(x, y, 38, .3f * (Dice.NextSingle() - .5f), 0, .5f, 44, 5, 0xff5078ff, 0xff3830d0);
        }
    }

    // round and wet, all of it moving
    private void PaintFoam(Floor floor)
    {
        float cos = MathF.Cos(_jet), sin = MathF.Sin(_jet), from = Age > JetLasts - 12 ? (Age - JetLasts + 12) * 12 : 0;
        for (float far = 22 + Age * 5 % 9; far < JetFar; far += 9)
        {
            if (far < from)
            {
                continue;
            }
            int k = (int)(far / 9), size = 9 + (int)(far / 26) + (k + Age / 3) % 3 * 2;
            float off = 3 * MathF.Sin(far * .13f + Age * .5f), x = X + far * cos - off * sin, y = Y - 2 + far * sin + off * cos, z = Math.Max(3, 14 - far * .12f);
            foreach (var (big, color, up) in new[] { (size + 2, FoamDark, 0), (size - 2, Foam, 2) })
            {
                var dot = FightTools.Dot(big, color);
                Game.Graphics.DrawWorldStanding(dot, 0, floor.ToWorldX((int)x - big / 2), floor.ToWorldY((int)(y - z - up) - big / 2), floor.ToWorldY((int)y + 6));
            }
        }
    }

    // ---- its last sale

    protected override bool Dies(Floor floor)
    {
        switch (Age)
        {
            case 0:
                _goods.Clear();
                _swing = Rest;
                Says("E5... was the special.", High, 52);
                break;
            case SwaysAt or SwaysAt + 20 or SwaysAt + 34:
                Game.Sound.PlayEffect(SoundEffect.Thud);
                break;
            case FallsAt:
                Game.Sound.PlayEffect(SoundEffect.Crash);
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                (X, Y) = RoomFor(floor, X + 14, Y);
                for (int k = 0; k < 16; k++)
                {
                    float turn = k * MathF.Tau / 16;
                    Motes.Add(X + 40 * MathF.Cos(turn), Y + 8 * MathF.Sin(turn), 2, 1.6f * MathF.Cos(turn), .8f * MathF.Sin(turn), .3f, 30, 7, Light, Dust);
                }
                if (_e5.Is != Crawls.Inside)
                {
                    (_e5.Is, _e5.Age) = (Crawls.Climbs, 0);
                    (_e5.FromX, _e5.FromY) = (_e5.X, _e5.Y);
                }
                break;
            case ClunkAt:
                // now
                Game.Sound.PlayEffect(SoundEffect.Bonk);
                Game.Sound.PlayEffect(SoundEffect.KeyClink);
                break;
            case ClunkAt + 26:
                Says("Thank you for your purchase.", 66, 100);
                break;
            case ClunkAt + 50:
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
                Game.Link.Rupees += Math.Max(1, _paid);   // (exactly)
                break;
        }
        if (Age is > SwaysAt and < FallsAt && X < 196)
        {
            X = Math.Min(196, X + 1);   // (what falls out must fall on the floor)
        }
        if (_e5.Is == Crawls.Climbs)
        {
            float t = Math.Clamp((_e5.Age - 20) / 30f, 0, 1);
            (_e5.X, _e5.Y, _e5.Z) = (_e5.FromX + (X + 2 - _e5.FromX) * t, _e5.FromY + (Y + 1 - _e5.FromY) * t, 64 * t + 4 * 26 * t * (1 - t));
            if (t >= 1)
            {
                (_e5.Is, _e5.Age) = (Crawls.Naps, 0);
                Game.Sound.PlayEffect(SoundEffect.Land);
            }
        }
        _e5.Age++;
        if (Age < GoneAt)
        {
            return false;
        }
        for (int k = 0; k < 30; k++)
        {
            float turn = k * 2.4f, fast = .4f + k % 6 * .35f;
            Motes.Add(X, Y - 4, 4 + k % 9 * 5, fast * MathF.Cos(turn), fast * .6f * MathF.Sin(turn), .5f + k % 5 * .4f, 70, 5 + k % 3, k % 3 == 0 ? Leaf : Light, k % 3 == 0 ? LeafDark : Dust);
        }
        Game.Sound.PlayEffect(SoundEffect.Poof);
        return true;
    }

    private void PaintEnd(Floor floor)
    {
        bool lies = Age >= FallsAt;
        BossArt.Shadow(floor, X, Y - 1, lies ? 84 : 70, 14, 110);
        if (Age < SwaysAt)
        {
            Him.Draw(floor, "faint", Age, X, Y);
        }
        else if (!lies)
        {
            Him.Draw(floor, "sway", Age - SwaysAt, X, Y);
        }
        else
        {
            int shake = Age is >= ClunkAt and < ClunkAt + 8 ? Age / 2 % 2 * 2 - 1 : 0;
            Him.Draw(floor, Age < ClunkAt ? "dead" : "last", 0, X + shake, Y);
        }
        PaintE5(floor);
        if (Age < ClunkAt)
        {
            return;
        }
        // out it comes, as if nothing had been
        float t = Math.Min(1, (Age - ClunkAt) / 22f), x = X - 42 - 26 * t, z = 14 * (1 - t) + 4 * 10 * t * (1 - t);
        BossArt.Shadow(floor, x, Y + 8, 18, 6);
        OwnArt.Of("vend_big", 5).Draw(floor, t < 1 ? "chips_turns" : "chips", Age, x, Y + 8, z);
        if (Age > ClunkAt + 40)
        {
            float u = Math.Min(1, (Age - ClunkAt - 40) / 40f), cx = X - 42 - 46 * u, cy = Y + 6 + 14 * u;
            BossArt.Shadow(floor, cx, cy, 12, 5);
            OwnArt.Of("vend_coin", 4).Draw(floor, u < 1 ? "spin" : "flat", Age, cx, cy + 2, 8 * MathF.Abs(MathF.Sin(u * 9)) * (1 - u));
        }
    }
}
