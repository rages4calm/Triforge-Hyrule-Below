using Triforge.Api;

namespace HyruleBelow;

/// Nobody hangs at an edge for ever. At a hole the game pulls Link in, and after half a second it asks for no button any
/// more. Where the hole is narrower than he is (the rim beside a bridge of clouds), he never falls and never gets away.
/// So: the buttons come back, and who still hangs there a second later is set on firm ground.
internal sealed class Slips : Part
{
    private const int Slipping = 1, Falls = 2;       // the game's own numbers
    private const int Long = 45, TooLong = 100;

    private int _for;

    public override void Begin(bool resumed) => _for = 0;

    public override void Frame(Floor floor)
    {
        var m = Game.Memory;
        if (Game.Link.State == LinkState.Electrocution)
        {
            m.mosaic_level = m.mosaic_inc_or_dec = 0;   // (the game's coarse pixels tear black patches into an open floor)
        }
        if (m.link_player_handler_state != Slipping || m.player_near_pit_state >= Falls || m.main_module_index != 7 || m.submodule_index != 0)
        {
            _for = 0;
            return;
        }
        _for++;
        if (_for >= Long)
        {
            m.fallhole_var1 = m.fallhole_var2 = 0;
        }
        if (_for >= TooLong)
        {
            var (lx, ly) = floor.LinkAt;
            var (x, y) = floor.NearestStand(lx, ly + 8);
            Game.Link.X = floor.ToWorldX(x);
            Game.Link.Y = floor.ToWorldY(y - 8);
            m.link_player_handler_state = 0;
            m.player_near_pit_state = 0;
            m.link_speed_setting = 0;
            Tower.Say($"floor {floor.Number}: he hung at an edge at {lx},{ly}, now at {x},{y - 8}");
            _for = 0;
        }
    }
}
