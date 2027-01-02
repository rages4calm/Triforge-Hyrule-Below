using Triforge.Api;

namespace HyruleBelow;

/// Experience and levels: sparks fly from a beaten foe to Link, a full bar is a level, without a stop.
internal sealed class Levels : Part
{
    /// What a foe, a captain and a big boss are worth.
    public const int FoeWorth = 10, CaptainWorth = 80, BossWorth = 120;

    private sealed class Orb { public float X, Y, Dx, Dy; public int Age, Worth; }

    private readonly List<Orb> _orbs = new();
    private readonly Dice _dice = new();
    private int _burst = -1;
    private ModImage _word, _attack;

    /// How much a normal blow does now: 10 at first, a tenth more with each level, a quarter with each better sword.
    public int Attack => AttackAt(Tower.Climb.Level, Game.Memory.link_sword_type);

    public static int AttackAt(int level, int sword) => (int)MathF.Round(10 * MathF.Pow(1.1f, level - 1) * MathF.Pow(1.25f, Math.Clamp(sword, 1, 4) - 1));

    /// How much experience the next level needs: level 5 at about floor 11, level 25 near the roof.
    public static int Need(int level) => 10 * (level < 5 ? 4 * level + 1 : 17 + (level - 4) * 17 / 10);

    /// The moment of a level up is on.
    public bool IsRising => _burst >= 0;

    public override void Begin(bool resumed)
    {
        _orbs.Clear();
        _burst = -1;
    }

    public override void End() => _orbs.Clear();

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (foe.Kind == ActorKind.Enemy && !Captain.IsHisBomb(foe, floor))
        {
            Gain(FoeWorth, foe.X + 8, foe.Y + 8);
        }
    }

    /// Experience as sparks that fly to him from a place of the world.
    public void Gain(int amount, int x, int y)
    {
        if (Tower.Part<Visitors>().IsOn)
        {
            return;   // (what a landlord's guests learn they take home)
        }
        int count = Math.Clamp(amount / 2, 1, 24);
        for (int k = 0; k < count; k++)
        {
            float way = _dice.NextSingle() * MathF.Tau, fast = 1 + _dice.NextSingle() * (count > 8 ? 2.4f : 1);
            _orbs.Add(new Orb
            {
                X = x, Y = y, Dx = fast * MathF.Cos(way), Dy = fast * MathF.Sin(way), Age = -k / 3,
                Worth = amount / count + (k < amount % count ? 1 : 0),
            });
        }
    }

    // a captain or boss is won when his floor opens: once in a tower
    public override void Frame(Floor floor)
    {
        if (floor.Kind is FloorKind.Captain or FloorKind.Boss && floor.Record.Open && !floor.Record.Notes.ContainsKey("levels.won"))
        {
            floor.Record.Notes["levels.won"] = 1;
            Gain(floor.Kind == FloorKind.Boss ? BossWorth : CaptainWorth, Game.Link.X + 8, Game.Link.Y - 24);
            Tower.SaveSoon();
        }
    }

    /// He gets experience at once, without sparks.
    public void Give(int xp)
    {
        var climb = Tower.Climb;
        int before = climb.Level;
        climb.Xp += xp;
        while (climb.Xp >= Need(climb.Level))
        {
            climb.Xp -= Need(climb.Level);
            climb.Level++;
        }
        if (climb.Level > before)
        {
            _burst = 0;
            var m = Game.Memory;
            Crew.Each(_ => m.link_health_current = (byte)Math.Min(m.link_health_capacity, m.link_health_current + 8 * (climb.Level - before)));
            Tower.Say($"level {climb.Level}, attack {Attack}");
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        Give(_orbs.Sum(orb => orb.Worth));   // (what was still in the air is his)
        _orbs.Clear();
    }

    public override void Always()
    {
        if (Tower.Here == null)
        {
            return;
        }
        int lx = Game.Link.X, ly = Game.Link.Y, caught = 0;
        foreach (var orb in _orbs)
        {
            if (++orb.Age < 0)
            {
                continue;
            }
            if (orb.Age < 14)
            {
                orb.X += orb.Dx;
                orb.Y += orb.Dy;
                orb.Dx *= .9f;
                orb.Dy *= .9f;
            }
            else
            {
                if (Crew.IsMany)
                {
                    (lx, ly) = Crew.NearestAt((int)orb.X, (int)orb.Y);
                }
                float pull = .08f + .5f * Math.Min(1, (orb.Age - 14) / 22f);
                float dx = lx + 8 - orb.X, dy = ly + 8 - orb.Y;
                orb.X += dx * pull;
                orb.Y += dy * pull;
                if (dx * dx + dy * dy < 30)
                {
                    orb.Age = 999;
                    caught += orb.Worth;
                }
            }
            if (orb.Age < 900)
            {
                Game.Graphics.DrawWorldInFront(Numbers.Spark(orb.Age), 0, (int)orb.X - 2, (int)orb.Y - 2, 3);
            }
        }
        _orbs.RemoveAll(orb => orb.Age > 900);
        if (caught > 0)
        {
            Give(caught);
        }
        Burst(lx, ly);
    }

    // LEVEL 3: a ring of light and sparks, a big word over his head
    private void Burst(int lx, int ly)
    {
        if (_burst < 0 || !Tower.Playing)
        {
            return;
        }
        int t = _burst++;
        if (t == 0)
        {
            var word = Numbers.Words("LEVEL", Numbers.Gold);
            var number = Numbers.Words(Tower.Climb.Level.ToString(), Numbers.Gold);
            int wide = word.Width + 2 + number.Width;
            var px = new uint[wide * word.Height];
            Pixels.Lay(px, wide, word, 0, 0);
            Pixels.Lay(px, wide, number, word.Width + 2, 0);
            _word = Pixels.Bigger(new ModImage(wide, word.Height, px), 2);
            _attack = Numbers.Words("ATTACK " + Attack, Numbers.White);
            Game.Sound.PlayEffect(SoundEffect.Chime);
            Game.Sound.PlayEffect(SoundEffect.SwordShine);
        }
        if (t >= 100)
        {
            _burst = -1;
            return;
        }
        for (int ring = 0; ring < 2; ring++)
        {
            int age = t - ring * 9;
            for (int k = 0; k < 20 && age is >= 0 and < 40; k++)
            {
                float way = k * MathF.Tau / 20 + (ring == 0 ? age : -age) * .04f, far = 6 + (44 - ring * 14) * (1 - MathF.Exp(-age / 9f));
                if (age < 26 || (k + age / 3) % 2 == 0)
                {
                    Game.Graphics.DrawWorldInFront(Numbers.Spark(age + k * 3), 0, (int)(lx + 6 + far * MathF.Cos(way)), (int)(ly + 8 + far * .8f * MathF.Sin(way)), 3);
                }
            }
        }
        // sparks that climb up at him
        for (int k = 0; k < 8 && t < 60; k++)
        {
            int up = (t * 2 + k * 11) % 44;
            Game.Graphics.DrawWorldInFront(Numbers.Spark(t + k * 5), 0, lx - 4 + k * 37 % 22, ly + 20 - up, 3);
        }
        if (t > 88 && t % 2 == 0)
        {
            return;
        }
        float jump = Math.Min(1, t / 10f);
        int rise = (int)(20 * (1 - (1 - jump) * (1 - jump)) + 4 * MathF.Sin(jump * MathF.PI));
        // (never above the picture's edge or on the HUD)
        int head = Math.Max(ly - 8 - rise, (Crew.IsMany ? Machine.Top : Game.Memory.BG2VOFS_copy2) + 54);
        Game.Graphics.DrawWorldInFront(_word, 0, lx + 8 - _word.Width / 2, head, 3);
        if (t > 14)
        {
            Game.Graphics.DrawWorldInFront(_attack, 0, lx + 8 - _attack.Width / 2, head + 19, 3);
        }
    }
}
