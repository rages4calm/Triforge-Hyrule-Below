using Triforge.Api;

namespace HyruleBelow;

/// Nobody hangs at an edge for ever. At a hole the game pulls Link in, and after half a second it asks for no button any
/// more. Where the hole is narrower than he is (the rim beside a bridge of clouds), he never falls and never gets away.
/// So: the buttons come back, and who still hangs there a second later is set on firm ground. So is who stands behind a
/// garden's hedge.
internal sealed class Slips : Part
{
    private const int Slipping = 1, Falls = 2;       // the game's own numbers
    private const int Long = 45, TooLong = 100;

    private readonly int[] _for = new int[Crew.Most];

    public override void Begin(bool resumed) => Array.Clear(_for);

    public override void Frame(Floor floor) => Crew.Each(Hang, floor);

    private void Hang(Floor floor)
    {
        ref int hangs = ref _for[Crew.Now];
        var m = Game.Memory;
        if (Game.Link.State == LinkState.Electrocution)
        {
            m.mosaic_level = m.mosaic_inc_or_dec = 0;   // (the game's coarse pixels tear black patches into an open floor)
        }
        if (m.link_player_handler_state != Slipping || m.player_near_pit_state >= Falls || m.main_module_index != 7 || m.submodule_index != 0)
        {
            hangs = 0;
            if (Tower.Frame % 60 == 0 && m.link_player_handler_state == 0 && m.main_module_index == 7 && m.submodule_index == 0)
            {
                FromTheLedge(floor);
            }
            return;
        }
        hangs++;
        if (hangs >= Long)
        {
            m.fallhole_var1 = m.fallhole_var2 = 0;
        }
        if (hangs >= TooLong)
        {
            var (lx, ly) = floor.LinkAt;
            var (x, y) = floor.NearestStand(lx, ly + 8);
            for (int k = 1; k < 24 && (x, y) == (lx, ly + 8) && !floor.IsFirmNow(x, y); k++)   // (made firm, and a hole now)
            {
                foreach (var (dx, dy) in new[] { (-8 * k, 0), (8 * k, 0), (0, -8 * k), (0, 8 * k) })
                {
                    if (floor.Stand(lx + dx, ly + 8 + dy) && floor.IsFirmNow(lx + dx, ly + 8 + dy))
                    {
                        (x, y) = (lx + dx, ly + 8 + dy);
                        break;
                    }
                }
            }
            Game.Link.X = floor.ToWorldX(x);
            Game.Link.Y = floor.ToWorldY(y - 8);
            m.link_player_handler_state = 0;
            m.player_near_pit_state = 0;
            m.link_speed_setting = 0;
            Tower.Say($"floor {floor.Number}: he hung at an edge at {lx},{ly}, now at {x},{y - 8}");
            hangs = 0;
        }
    }

    // Behind a garden's hedge nobody gets any more, but a file from before 1.4.3 may have him there: no way leads back.
    private void FromTheLedge(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        if (!floor.IsGarden || floor.Platform is { Grown: false } || !floor.Stand(lx, ly + 8))
        {
            return;
        }
        var (x, y) = floor.NearestStand(lx, ly + 8);
        if ((x, y) == (lx, ly + 8))
        {
            return;
        }
        Game.Link.X = floor.ToWorldX(x);
        Game.Link.Y = floor.ToWorldY(y - 8);
        Tower.Part<Garden>().Puff(floor);
        Tower.Announce("The gardener found you behind the hedge. You are not a hedge.");
        Tower.Say($"floor {floor.Number}: he stood behind the hedge at {lx},{ly}, now at {x},{y - 8}");
    }
}
