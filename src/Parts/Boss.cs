using Triforge.Api;

namespace HyruleBelow;

/// The big bosses of the 10th floors. Here already: the end of any boss, ours and not the story's (no heart container, no
/// pendant), the squares that come back, the garden that grows from where he fell.
internal sealed class Boss : Part
{
    /// His end has begun: no blow counts any more.
    public bool IsDying { get; private set; }

    public override void Begin(bool resumed) => IsDying = false;

    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (foe.Kind != ActorKind.Boss)
        {
            return;
        }
        if (IsDying)
        {
            blow.Cancel = true;
            return;
        }
        if (blow.Amount < foe.Health)
        {
            return;
        }
        blow.Cancel = true;
        IsDying = true;
        var floor = Tower.Here;
        Engine.FixExplosions();
        // the winner is safe: the holes close
        if (floor.Platform is { } platform)
        {
            int after = 4;
            foreach (var (x, y) in platform.Missing)
            {
                floor.Rise(x, y, after);
                after += 3;
            }
        }
        Tower.Say($"floor {floor.Number}: the last blow on {foe.Name}");
        Game.Effects.DefeatBoss(foe, heartContainer: false, died: () => Gone(foe, floor));
    }

    private void Gone(Sprite boss, Floor floor)
    {
        IsDying = false;
        if (Tower.Here != floor)
        {
            return;
        }
        foreach (var other in Game.Actors.Sprites.ToArray())
        {
            if (other.Exists && other.Kind == ActorKind.Boss)
            {
                other.Remove();
            }
        }
        Game.Memory.flag_block_link_menu = 0;   // (the game shuts the Start menu when a boss falls)
        int x = Math.Clamp(boss.X - floor.ToWorldX(0) + 8, 130, 382);
        int y = Math.Clamp(boss.Y - floor.ToWorldY(0) + 8, 240, 432);
        floor.Grow(x, y);
        floor.OpenStairs(true, true);
        Tower.Climb.Garden = Math.Max(Tower.Climb.Garden, floor.Number);
        Tower.SaveSoon();
    }

    public override void End()
    {
        if (IsDying)
        {
            Game.Memory.flag_block_link_menu = 0;
        }
        IsDying = false;
    }
}
