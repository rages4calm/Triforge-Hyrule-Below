using Triforge.Api;

namespace HyruleBelow;

/// Experience and levels: sparks fly from a beaten foe to Link, a full bar is a level, without a stop.
internal sealed class Levels : Part
{
    private sealed class Orb { public float X, Y, Dx, Dy; public int Age; }

    private readonly List<Orb> _orbs = new();
    private readonly Random _dice = new();
    private int _burst = -1;

    /// How much a normal blow does now.
    public int Attack => 9 + Tower.Climb.Level;

    /// How much experience the next level needs.
    public static int Need(int level) => 6 + 4 * level;

    public override void Begin(bool resumed)
    {
        _orbs.Clear();
        _burst = -1;
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (foe.Kind != ActorKind.Enemy)
        {
            return;
        }
        for (int k = 0; k < 7; k++)
        {
            float way = _dice.NextSingle() * MathF.Tau;
            _orbs.Add(new Orb { X = foe.X + 8, Y = foe.Y + 8, Dx = 1.6f * MathF.Cos(way), Dy = 1.6f * MathF.Sin(way) });
        }
    }

    /// He gets experience, from wherever.
    public void Give(int xp)
    {
        var climb = Tower.Climb;
        climb.Xp += xp;
        while (climb.Xp >= Need(climb.Level))
        {
            climb.Xp -= Need(climb.Level);
            climb.Level++;
            _burst = 0;
            var m = Game.Memory;
            m.link_health_current = (byte)Math.Min(m.link_health_capacity, m.link_health_current + 8);
            Tower.Say($"level {climb.Level}");
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        Give(_orbs.Count);   // (what was still in the air is his)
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
            orb.Age++;
            if (orb.Age < 14)
            {
                orb.X += orb.Dx;
                orb.Y += orb.Dy;
                orb.Dx *= .9f;
                orb.Dy *= .9f;
            }
            else
            {
                float pull = .08f + .5f * Math.Min(1, (orb.Age - 14) / 22f);
                float dx = lx + 8 - orb.X, dy = ly + 8 - orb.Y;
                orb.X += dx * pull;
                orb.Y += dy * pull;
                if (dx * dx + dy * dy < 30)
                {
                    orb.Age = 999;
                    caught++;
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

    // LEVEL UP: a ring of sparks and two words over his head
    private void Burst(int lx, int ly)
    {
        if (_burst < 0)
        {
            return;
        }
        int t = _burst++;
        if (t >= 90)
        {
            _burst = -1;
            return;
        }
        for (int k = 0; k < 16 && t < 46; k++)
        {
            float way = k * MathF.Tau / 16 + t * .05f, far = 6 + 34 * (1 - MathF.Exp(-t / 12f));
            Game.Graphics.DrawWorldInFront(Numbers.Spark(t + k * 3), 0, (int)(lx + 6 + far * MathF.Cos(way)), (int)(ly + 6 + far * .8f * MathF.Sin(way)), 3);
        }
        int rise = Math.Min(16, t);
        var level = Numbers.Words("LEVEL " + Tower.Climb.Level, Numbers.Gold);
        Game.Graphics.DrawWorldInFront(level, 0, lx + 8 - level.Width / 2, ly - 14 - rise, 3);
        if (t > 14)
        {
            var attack = Numbers.Words("ATTACK " + Attack, Numbers.White);
            Game.Graphics.DrawWorldInFront(attack, 0, lx + 8 - attack.Width / 2, ly - 4 - rise, 3);
        }
    }
}
