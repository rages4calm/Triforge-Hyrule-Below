using Triforge.Api;

namespace HyruleBelow;

/// Block 6: belts in the floor. They are the game's own (what its tiles 68 to 6b do): it carries Link, foes and bombs half a
/// pixel in a frame, minds walls and holes, and lets him walk against them. The quick ones of the higher steps get the rest
/// from here. Their picture runs just as fast.
internal sealed class Belts : Part
{
    private const float Slow = .5f;

    private readonly float[] _x = new float[Crew.Most], _y = new float[Crew.Most];   // what is left of a pixel, for each of them
    private float _run, _fx;
    private int _shown = -1;
    private TowerView.Level _on;

    public override void Begin(bool resumed) => Forget();

    public override void End() => Forget();

    private void Forget()
    {
        _run = _fx = 0;
        Array.Clear(_x);
        Array.Clear(_y);
        _shown = -1;
        _on = null;
    }

    public override void Drawn(Floor floor)
    {
        _fx = 0;
        Array.Clear(_x);
        Array.Clear(_y);
        Game.Memory.link_on_conveyor_belt = 0;
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (floor.Storey.Bands.Count > 0 && !floor.Record.Open && Tower.Climb.Notes.TryAdd("belts.told", 1))
        {
            Tower.Announce("The floor will do some of the walking. It didn't ask where you're going.");
        }
    }

    /// The way of the belt under his feet: 0 north, 1 south, 2 west, 3 east; -1: none.
    private static int Under(Storey s, int x, int y) => (uint)x < 512 && (uint)y < 512 && s.Runs.TryGetValue((y >> 3) * Storey.N + (x >> 3), out int way) ? way : -1;

    private static readonly Buttons[] s_against = [Buttons.Down, Buttons.Up, Buttons.Right, Buttons.Left];

    private static (int X, int Y) Step(int way) => way switch { 0 => (0, -1), 1 => (0, 1), 2 => (-1, 0), _ => (1, 0) };

    public override void Frame(Floor floor)
    {
        var s = floor.Storey;
        if (s.Bands.Count == 0)
        {
            return;
        }
        Crew.Each(Carry, floor);
        // the foes: what the game's own belts do not give them
        _fx += s.Haste;
        if (_fx < 1)
        {
            return;
        }
        _fx -= 1;
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind == ActorKind.Enemy && foe.ModType == null && foe.Z <= 0 && foe.State is SpriteState.Active or SpriteState.Stunned && Bestiary.Of(foe.GameType) is { CanFall: true }
                && Under(s, foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 10) is >= 0 and var under)
            {
                var (dx, dy) = Step(under);
                foe.Push(dx, dy, true);
            }
        }
    }

    private void Carry(Floor floor)
    {
        var s = floor.Storey;
        ref float ox = ref _x[Crew.Now], oy = ref _y[Crew.Now];
        var m = Game.Memory;
        var link = Game.Link;
        var (lx, ly) = floor.LinkAt;
        int way = Under(s, lx + 8, ly + 17);
        // over the edge: the game would let him hang there, a few pixels out, for as long as he presses nothing
        bool edge = link.State == LinkState.FallingIntoHole && m.player_near_pit_state < 2;
        if (edge)
        {
            way = Enumerable.Range(0, 4).FirstOrDefault(k => Under(s, lx + 8 - 14 * Step(k).X, ly + 17 - 14 * Step(k).Y) == k, -1);
            if (way >= 0 && (Tower.Held & s_against[way]) != 0)
            {
                way = -1;   // (he pulls himself up again)
            }
        }
        if (way < 0 || link.Z > 0 || !edge && link.State is not (LinkState.Ground or LinkState.SpinAttacking or LinkState.SpinAttackMotion or LinkState.StopDash))
        {
            ox = oy = 0;
        }
        else
        {
            if (m.link_on_conveyor_belt == 0)
            {
                m.link_on_conveyor_belt = (byte)(way + 1);   // (who lands on one and stands still: the game looks only when he moves)
            }
            var (dx, dy) = Step(way);
            ox += dx * s.Haste;
            oy += dy * s.Haste;
            int px = (int)ox, py = (int)oy;
            ox -= px;
            oy -= py;
            if (px != 0 || py != 0)
            {
                m.drag_player_x = (ushort)(short)(m.drag_player_x + px);
                m.drag_player_y = (ushort)(short)(m.drag_player_y + py);
            }
        }
    }

    // the picture: of the floor he is on, and while he comes or goes of the one that is seen
    public override void Always()
    {
        if (!Tower.Playing && !Tower.Riding || Tower.Shown is not { HasPicture: true } floor || floor.Storey.Bands.Count == 0)
        {
            return;
        }
        _run = (_run + Slow + floor.Storey.Haste) % TrickArt.BeltPeriod;
        int now = (int)_run;
        if (now != _shown || _on != floor.Level)
        {
            _shown = now;
            _on = floor.Level;
            TrickArt.Run(floor.Storey, _on.Px, now);
        }
    }
}
