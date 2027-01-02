using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_BUILTPLAY=1: does on every floor of a built tower what its goal wants (Link is put where it is done), and goes on to the next:
/// so every goal is seen to open its stairs. In the log: after how many frames.
internal sealed class BlueWinner : Part
{
    private int _n, _open;

    public override void Arrive(Floor floor, Way way) => (_n, _open) = (0, 0);

    public override void Always()
    {
        if (!Lab.Has("BUILTPLAY") || Tower.Blue == null)
        {
            return;
        }
        if (Tower.Part<Gifts>().IsOffering)
        {
            Robot.Keys = Tower.Frame % 20 < 4 ? (int)Buttons.A : 0;
            return;
        }
        if (!Tower.Playing || Tower.Here is not { Number: > 0 } floor)
        {
            Robot.Keys = 0;
            return;
        }
        int n = ++_n;
        Robot.Keys = 0;
        var goals = Tower.Part<Goals>();
        var (upX, _) = (floor.Storey.Up.X * 8 + 8, 0);
        if (floor.Kind == FloorKind.Roof)
        {
            Put(floor, GuestTower.PoleX - 8, GuestTower.PoleY + 4);
            Robot.Finished = n > 260;
            return;
        }
        if (!goals.IsShut(floor))
        {
            if (++_open == 1)
            {
                Tower.Say($"WON: floor {floor.Number} {floor.Kind} {floor.Plan.Goal}{(goals.SetupOf(floor) is { Carried: true } ? " carried" : "")} after {n} frames");
            }
            if (_open == 90)
            {
                var (x, y) = Tower[floor.Number + 1].Entry;
                Tower.Go(floor.Number + 1, x, y);
            }
            return;
        }
        if (n > 4000)
        {
            Tower.Say($"NOT WON: floor {floor.Number} {floor.Plan.Goal}: {goals.Wanted().Count()} foes left, key {goals.KeyPlace}");
            Robot.Finished = true;
            return;
        }
        if (floor.Kind == FloorKind.Boss)
        {
            // (who can beat him is tested elsewhere: here he falls by himself, and the garden has to grow)
            if (n == 260)
            {
                typeof(Boss).GetMethod("EndHim", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(Tower.Part<Boss>(), [floor]);
            }
            return;
        }
        var setup = goals.SetupOf(floor);
        switch (floor.Plan.Goal)
        {
            case Goal.Lamps:
                var lamp = setup.Lamps[n / 24 % setup.Lamps.Count];
                Put(floor, lamp.X * 8, lamp.Y * 8 + 8);
                Robot.Keys = n % 24 < 6 ? (int)Buttons.Up : n % 24 is > 12 and < 16 ? (int)Buttons.A : 0;
                break;
            case Goal.Switch:
                var plate = setup.Plates[n / 90 % setup.Plates.Count];
                Put(floor, plate.X * 8, plate.Y * 8 - 8);
                break;
            case Goal.Key when floor.Record.Notes.ContainsKey("goals.key"):
                Put(floor, upX, 90);
                break;
            case Goal.Key when goals.KeyPlace is { } key:
                Put(floor, key.X - 4, key.Y - 8);
                break;
            default:
                if (n % 20 == 0 && Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Kind is ActorKind.Boss or ActorKind.Enemy).OrderBy(s => s.Kind == ActorKind.Boss ? 0 : 1).FirstOrDefault() is { } foe)
                {
                    foe.PendingDamage = 60;
                    foe.HitFlash = 25;
                }
                break;
        }
    }

    private static void Put(Floor floor, int x, int y) => (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(x), floor.ToWorldY(y));
}
