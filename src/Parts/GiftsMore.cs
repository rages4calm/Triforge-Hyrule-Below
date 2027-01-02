using Triforge.Api;

namespace HyruleBelow;

/// The second seven gifts: the light, the bang, the cold, the bad mood, the magnet, the breath, the heart for every tenth foe.
internal sealed partial class Gifts
{
    private sealed class Boom { public int X, Y, Age, Wait; public HashSet<Sprite> Struck; }

    private readonly List<Boom> _booms = new();
    private readonly Dictionary<Sprite, int> _burnt = new();
    private int _chill;
    private const int Orbit = 31, Booms = 14;

    private void CalmMore()
    {
        _booms.Clear();
        _burnt.Clear();
        _toFreeze.Clear();
    }

    // an ordinary one: no captain, no boss, nothing of another mod, no trap
    internal static bool Common(Sprite foe) => foe.Kind == ActorKind.Enemy && foe.ModType == null && !foe.IsLookout && !Captain.Is(foe) && Bestiary.Of(foe.GameType) is { Role: not FoeRole.Trap };

    private void More()
    {
        var m = Game.Memory;
        Crew.Each(Anger, m);
        Blows.Lucky = 10 + Wares.Lucky;
        Blows.Armour = Wares.Lined;
        Blows.Beam = .5f + .25f * Math.Max(0, Count("beam") - 1);
        Freeze();
        if (Has("orbit"))
        {
            Crew.Each(_ => Lights());
        }
        if (Has("magnet"))
        {
            Pull();
        }
        if (Has("breath") && Tower.Frame % (75 - 17 * Count("breath")) == 0)
        {
            Crew.Each(link => link.Magic += link.Magic < 128 ? 1 : 0);
        }
        foreach (var boom in _booms)
        {
            if (boom.Wait-- > 0)
            {
                continue;
            }
            if (boom.Age == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Explosion);
                Burst(boom.X, boom.Y, 8, 2);
            }
            float reach = BoomReach(boom.Age++) + 8;
            foreach (var foe in Foes())
            {
                float dx = foe.X + 8 - boom.X, dy = foe.Y + 8 - boom.Y;
                if (Common(foe) && dx * dx + dy * dy < reach * reach && boom.Struck.Add(foe))
                {
                    Strike(foe, dx, dy, .7f + .3f * Count("boom"));
                }
            }
        }
        _booms.RemoveAll(boom => boom.Age >= Booms);
    }

    // he is low on hearts: his blows are worth more
    private void Anger(GameMemory m)
    {
        bool low = m.link_health_current <= Math.Max(16, m.link_health_capacity / 3);
        int mood = low ? Count("anger") : 0;
        Blows.Gift = Wares.Sharp * (1 + .35f * mood);
        if (mood > 0 && Tower.Frame % 14 == 0)
        {
            _motes.Add(new Mote { X = Game.Link.X + 8 + Tower.Frame % 5 * 3 - 6, Y = Game.Link.Y, Dy = -.6f, Life = 18, Look = Ember });
        }
    }

    private float BoomReach(int t) => 8 + (18 + 9 * Count("boom")) * (1 - MathF.Pow(1 - (t + 1) / (float)Booms, 2));

    // ---- lights go round him

    private (int X, int Y) LightAt(int k, int linkX, int linkY)
    {
        float way = Tower.Frame * .065f + k * MathF.Tau / Count("orbit");
        return (linkX + 8 + (int)MathF.Round(Orbit * MathF.Cos(way)), linkY + 12 + (int)MathF.Round(Orbit * .85f * MathF.Sin(way)));
    }

    private void Lights()
    {
        foreach (var foe in Foes())
        {
            if (!Common(foe) || Tower.Frame - _burnt.GetValueOrDefault(foe, -100) < 45)
            {
                continue;
            }
            for (int k = 0; k < Count("orbit"); k++)
            {
                var (x, y) = LightAt(k, Game.Link.X, Game.Link.Y);
                if (Math.Abs(foe.X + 8 - x) < 13 && Math.Abs(foe.Y + 8 - y) < 13)
                {
                    _burnt[foe] = Tower.Frame;
                    Strike(foe, foe.X + 8 - Game.Link.X - 8, foe.Y - Game.Link.Y - 4, .6f);
                    break;
                }
            }
        }
    }

    // ---- who is beaten goes off

    private void Bang(Sprite foe, bool pushed)
    {
        if (Has("boom") && !pushed && Common(foe) && _booms.Count < 12)
        {
            _booms.Add(new Boom { X = foe.X + 8, Y = foe.Y + 8, Wait = 7, Struck = [foe] });
        }
    }

    // ---- every fifth hit is a cold one

    private void Chill(Sprite foe, DamageArgs blow)
    {
        if (!Has("frost") || blow.Cancel || !blow.BySword || !Common(foe) || foe.IsFrozen || ++_chill < 6 - Count("frost"))
        {
            return;
        }
        _chill = 0;
        _toFreeze.Add((foe, Tower.Frame + 14));   // (the blow itself comes first)
        Burst(foe.X + 8, foe.Y + 6, 6, 1.2f);
    }

    private readonly List<(Sprite Foe, int At)> _toFreeze = new();

    private void Freeze()
    {
        for (int k = _toFreeze.Count - 1; k >= 0; k--)
        {
            var (foe, at) = _toFreeze[k];
            if (Tower.Frame < at)
            {
                continue;
            }
            _toFreeze.RemoveAt(k);
            if (foe.Exists && foe.IsAlive && foe.IsActive && Game.Memory.Get_sprite_state(foe.Slot) == 9)
            {
                // as the ice rod leaves them
                Game.Memory.Set_sprite_state(foe.Slot, 11);
                foe.StunTimer = 70 + 40 * Count("frost");
                foe.IsFrozen = true;
                Game.Sound.PlayEffect(SoundEffect.Clank);
            }
        }
    }

    // ---- what lies about comes to him

    private void Pull()
    {
        int far = 40 + 45 * Count("magnet"), speed = 1 + Count("magnet");
        foreach (var thing in Game.Actors.Sprites)
        {
            if (!thing.Exists || thing.Kind != ActorKind.Pickup || thing.ModType != null)
            {
                continue;
            }
            var to = Crew.Nearest(thing.X + 8, thing.Y + 8);
            int dx = to.X - thing.X, dy = to.Y + 6 - thing.Y;
            if (dx * dx + dy * dy < far * far)
            {
                thing.X += Math.Clamp(dx, -speed, speed);
                thing.Y += Math.Clamp(dy, -speed, speed);
            }
        }
    }

    // ---- a heart for every tenth

    private void Feed(Sprite foe)
    {
        if (!Has("leech") || !Common(foe))
        {
            return;
        }
        // (with company: for the one who needs it most)
        Crew.As(Crew.IsMany ? Crew.Standing.MinBy(p => p.Health) : null, Feed);
    }

    private void Feed()
    {
        var notes = Tower.Climb.Notes;
        int fed = notes.GetValueOrDefault("gifts.fed") + 1;
        if (fed >= 12 - 2 * Count("leech"))
        {
            if (Game.Memory.link_health_current >= Game.Memory.link_health_capacity)
            {
                return;   // (it waits until he needs it)
            }
            fed = 0;
            Game.Memory.link_health_current = (byte)Math.Min(Game.Memory.link_health_current + 8, (int)Game.Memory.link_health_capacity);
            Game.Sound.PlayEffect(SoundEffect.HeartRefill);
            Tower.Part<Numbers>().Show("YUM", Numbers.Gold, Game.Link.X + 8, Game.Link.Y - 14);
        }
        notes["gifts.fed"] = fed;
    }

    // ---- what is seen of them

    private static ModImage s_light, s_ember;

    private static ModImage Light => s_light ??= Disc(4, 0xffffffff, 0xff58d0ff);

    private static ModImage Ember => s_ember ??= Disc(1, 0xff4060f0, 0xff3040e0);

    private void DrawMore()
    {
        var g = Game.Graphics;
        for (int i = 0; i < Count("orbit") * Crew.Count; i++)
        {
            int k = i / Crew.Count;
            var whose = Crew.All[i % Crew.Count];
            if (Crew.IsMany && !Crew.Stands(whose))
            {
                continue;
            }
            var (x, y) = LightAt(k, whose.X, whose.Y);
            g.DrawWorldInFront(Light, 0, x - 4, y - 4, 2);
            Game.World.Lights.Glow(x, y, 30, LightColor.Lantern, 0, .7f);
            if (Tower.Frame % 5 == 0)
            {
                _motes.Add(new Mote { X = x, Y = y, Life = 12 });
            }
        }
        foreach (var boom in _booms.Where(boom => boom.Age > 0))
        {
            var ring = Ring((int)BoomReach(boom.Age), boom.Age);
            g.DrawWorldInFront(ring, 0, boom.X - ring.Width / 2, boom.Y - ring.Height / 2, 3);
        }
    }

    // ---- their cards

    private bool SceneMore(uint[] px, string id, int t)
    {
        switch (id)
        {
            case "orbit":
                Foe(px, MidX + 22 + (t % 30 > 22 ? 3 : 0), MidY - 8, 1);
                Body(px, "Right", MidX - 8, MidY - 14, 0);
                for (int k = 0; k < 2; k++)
                {
                    float way = t * MathF.Tau / 60 + k * MathF.PI;
                    Inside(px, Light, MidX + (int)(26 * MathF.Cos(way)), MidY + (int)(21 * MathF.Sin(way)));
                }
                return true;
            case "boom":
                Swing(px, 16, MidY - 14, t < 10 ? t / 10f : 1);
                if (t < 8)
                {
                    Foe(px, 38, MidY - 8, 1);
                }
                else if (t < 24)
                {
                    Inside(px, Ring(6 + (t - 8) * 2, Math.Min(13, t - 8)), 46, MidY);
                }
                if (t < 18)
                {
                    Foe(px, MidX + 12, MidY - 14, 1);
                    Foe(px, MidX + 16, MidY + 6, 1);
                }
                else if (t < 32)
                {
                    Sparks(px, MidX + 20, MidY - 6, t - 18);
                    Sparks(px, MidX + 24, MidY + 14, t - 18);
                }
                return true;
            case "frost":
                bool cold = t is > 8 and < 50;
                Swing(px, MidX - 28, MidY - 14, t < 10 ? t / 10f : 1);
                Foe(px, MidX + 4 + (cold ? 0 : t / 3 % 2), MidY - 8, 1);
                if (cold)
                {
                    for (int y = MidY - 13; y < MidY + 11; y++)
                    {
                        for (int x = MidX + 2; x < MidX + 22; x++)
                        {
                            bool rim = x == MidX + 2 || x == MidX + 21 || y == MidY - 13 || y == MidY + 10;
                            if (rim || (x + y) % 7 == 0)
                            {
                                Dot(px, x, y, rim ? 0xfff0c070 : 0xffffffff);
                            }
                        }
                    }
                }
                return true;
            case "anger":
                Swing(px, MidX - 20, MidY - 14, t % 20 < 10 ? t % 20 / 10f : 1);
                Foe(px, MidX + 8 + (t % 20 < 6 ? 4 : 0), MidY - 8, 1);
                for (int k = 0; k < 4; k++)
                {
                    Inside(px, Ember, MidX - 18 + k * 5, MidY - 8 - (t + k * 9) % 22);
                }
                return true;
            case "magnet":
                Body(px, "Down", MidX - 8, MidY - 14, 0);
                for (int k = 0; k < 5; k++)
                {
                    float way = k * MathF.Tau / 5 + .4f, far = 36 * (1 - (t + k * 5) % 40 / 40f);
                    Diamond(px, MidX + (int)(far * MathF.Cos(way)), MidY + (int)(far * .75f * MathF.Sin(way)), 3, Numbers.Green);
                }
                return true;
            case "breath":
                Body(px, "Down", MidX - 24, MidY - 14, 0);
                for (int y = 0; y < 40; y++)
                {
                    for (int x = 0; x < 9; x++)
                    {
                        bool rim = x is 0 or 8 || y is 0 or 39;
                        Dot(px, MidX + 14 + x, MidY - 20 + y, rim ? 0xffffffff : 39 - y < t * 2 / 3 ? 0xff40d860 : 0xff302018);
                    }
                }
                return true;
            case "leech":
                Body(px, "Right", MidX - 28, MidY - 14, 0);
                if (t < 14)
                {
                    Foe(px, MidX + 14, MidY - 8, 1);
                }
                else
                {
                    float f = Math.Clamp((t - 20) / 22f, 0, 1);
                    if (f < 1)
                    {
                        Inside(px, IconOf("leech"), (int)(MidX + 22 - 42 * f), (int)(MidY - 16 * MathF.Sin(MathF.PI * f)));
                    }
                    Sparks(px, f < 1 ? MidX + 22 : MidX - 20, MidY, Math.Min(12, f < 1 ? t - 14 : t - 42));
                }
                return true;
            case "ears":
                Body(px, "Down", MidX - 22, MidY - 8, 0);
                Inside(px, IconOf("ears"), MidX - 20, MidY - 26);
                for (int k = 0; k < 3; k++)
                {
                    if (t % 30 > k * 6)
                    {
                        Diamond(px, MidX + 4 + k * 12, MidY - 2 - k * 5, 2 + k, k == 2 ? Numbers.Gold : 0xffffffff);
                    }
                }
                return true;
            case "pass":
                int walk = Math.Min(t, 40);
                for (int y = 0; y < 34; y++)
                {
                    for (int x = 0; x < 24; x++)
                    {
                        bool rim = x is 0 or 23 || y == 0, bar = x % 5 == 2 && y < 34 - Math.Max(0, t - 14) * 2;
                        Dot(px, MidX + 12 + x, MidY - 22 + y, rim ? 0xff88b8c8 : bar ? 0xffc8c8c8 : 0xff201818);
                    }
                }
                Body(px, "Right", 14 + walk, MidY - 12, t);
                Inside(px, IconOf("pass"), 16 + walk, MidY - 28);
                return true;
            case "proud":
                float big = 1 + t / 20 * .5f;
                Swing(px, MidX - 26, MidY - 14, t % 20 < 10 ? t % 20 / 10f : 1);
                Foe(px, MidX + 8 + (t % 20 < 6 ? 5 : 0), MidY - 8, 1);
                for (int k = 0; k <= t / 20; k++)
                {
                    Diamond(px, MidX - 26 + k * 10, MidY - 24, (int)(2 * big), Numbers.Gold);
                }
                return true;
            case "guard":
                Foe(px, MidX + 22 + (t % 30 > 22 ? 4 : 0), MidY - 8, 1);
                Body(px, "Right", MidX - 8, MidY - 14, 0);
                float turn = t * MathF.Tau / 60;
                Inside(px, RiddleArt.Chicken(t / 5, MathF.Sin(turn) < 0).Image, MidX + (int)(28 * MathF.Cos(turn)), MidY + (int)(20 * MathF.Sin(turn)));
                return true;
            default:
                return false;
        }
    }

    // icons by letters: . nothing, w white, y gold, r red, b blue, g green, s steel, d brown
    private static readonly Dictionary<string, string[]> s_signs = new()
    {
        ["ears"] = ["...ddddd....", "..dyyyyyd...", ".dyddddyyd..", ".dydyyydyd..", "..dydddyyd..", "...dyydyyd..", "...dydyyd...", "..dyydyyd...", "..dyyyyd....", "...dddd....."],
        ["pass"] = ["....r..r....", ".....rr.....", ".yyyyyyyyyy.", ".ywwwwwwwwy.", ".ywbbwwggwy.", ".ywbbwwwwwy.", ".ywwwwwggwy.", ".ywrrrrrrwy.", ".ywwwwwwwwy.", ".yyyyyyyyyy."],
        ["proud"] = [".....y......", ".y...y...y..", ".yy.yyy.yy..", ".yyyyyyyyy..", ".yryybyyry..", ".yyyyyyyyy..", "............", "..ww...ww...", "..w.www.w..."],
        ["guard"] = ["......rr....", ".....wwww...", ".....wbwwyy.", ".....wwww...", ".w...wwww...", ".wwwwwwww...", ".wwwsswww...", "..wwwwww....", "...y..y.....", "..yy.yy....."],
        ["orbit"] = ["....yyyy....", "..yy....yy..", ".y........y.", "y....ww...ww", "y...wwww..ww", "y...wwww....", "y....ww....y", "y..........y", ".y........y.", "..yy....yy..", "....yyyy...."],
        ["boom"] = ["y....y....y.", ".y...y...y..", "..yrryrry...", "..ryyyyyr...", ".ryywwwyyr..", "yyywwwwwyyyy", ".ryywwwyyr..", "..ryyyyyr...", "..yrryrry...", ".y...y...y..", "y....y....y."],
        ["frost"] = [".....b......", "..b..b..b...", "...b.w.b....", "....bwb.....", ".bbbwwwbbb..", "....bwb.....", "...b.w.b....", "..b..b..b...", ".....b......"],
        ["anger"] = ["..r.....r...", "..rr...rr...", ".rrrr.rrrr..", ".rrrrrrrrr..", ".rrwrrrwrr..", ".rrwwrwwrr..", ".rrrrrrrrr..", "..rrwwwrr...", "..rwrrrwr...", "...rrrrr...."],
        ["magnet"] = [".rrr...rrr..", ".rrr...rrr..", ".www...www..", ".rrr...rrr..", ".rrr...rrr..", ".rrr...rrr..", ".rrrrrrrrr..", "..rrrrrrr...", "...rrrrr...."],
        ["breath"] = [".....g......", "....ggg.....", "....ggg.....", "...ggggg....", "..ggggggg...", "..gwgggggg..", ".ggwggggggg.", ".gwwggggggg.", "..gwgggggg..", "...gggggg..."],
        ["leech"] = ["..rrr.rrr...", ".rwwrrrrrr..", ".rwrrrrrrr..", ".rrrrrrrrr..", "..rrrrrrr...", "...rrrrr....", "....rrr.....", ".....r......"],
        ["shop.Card"] = [".yyyyyyyyy..", ".y.......y..", ".y..www..y..", ".y.ww.ww.y..", ".y....ww.y..", ".y...ww..y..", ".y...w...y..", ".y.......y..", ".y...w...y..", ".y.......y..", ".yyyyyyyyy.."],
        ["shop.Edge"] = ["..........w.", ".........wws", "...w....wws.", "..www..wws..", "...w..wws...", ".....wws....", ".y..wws.....", "..ywws......", "...yy.......", "..ryyy......", ".rr..y......"],
        ["shop.Luck"] = ["..ggg.ggg...", ".ggggggggg..", ".ggggggggg..", "..ggggggg...", "...ggwgg....", "..ggggggg...", ".ggggggggg..", ".ggggggggg..", "..ggggggg...", ".....d......", "......d....."],
        ["shop.Coat"] = ["..rrr.rrr...", ".rrrrrrrrr..", "rrrrywyrrrr.", "rr.rrwrr.rr.", "rr.rrwrr.rr.", "...rrwrr....", "...yyyyy....", "...rrrrr....", "..rrrrrrr...", "..rrrrrrr..."],
        ["shop.BombBag"] = ["....yy......", "...yddy.....", "....dd......", "..dddddd....", ".dddbbddd...", ".ddbwbbdd...", ".ddbbbbdd...", ".dddbbddd...", "..dddddd...."],
        ["have.blue"] = ["....bbbb....", "..bbwbbbbb..", ".bbwwbbbbbb.", ".bwwbbbbbbb.", ".bbbbbbbbbb.", "..bbbbbbbb..", "...bbbbbb...", "....bbbb....", ".....bb....."],
        ["have.friend"] = ["....yyyy....", "...yyyyyy...", "...wwwwww...", "...wsswws...", "...wwwwww...", "....wwww....", "..gggggggg..", ".gggggggggg.", ".wgggggggww.", "...gggggg...", "...dd..dd..."],
        ["shop.Quiver"] = ["..w..w..w...", ".www.w.www..", "..w..w..w...", ".dddddddd...", ".dyyyyyyd...", ".dddddddd...", "..dddddd....", "..dddddd....", "...dddd.....", "...dddd....."],
    };

    private static uint Ink(char c) => c switch
    {
        'w' => 0xfff8f8f8, 'y' => 0xff48c8f8, 'r' => 0xff4048e0, 'b' => 0xfff0b050, 'g' => 0xff50c850, 's' => 0xffc8b0a0, 'd' => 0xff3c68a0, _ => 0,
    };
}
