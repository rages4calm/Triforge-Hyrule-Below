using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_MENU=when:long: he opens the item menu so many frames after he came to the floor, stays in it so long and closes it.
/// Says how far each creature moved and what it cost him meanwhile: nothing may happen at all.
internal sealed class MenuTest : Part
{
    private int _age, _open, _hearts, _moves, _most;
    private bool _done;
    private Dictionary<int, (int X, int Y, int Z)> _places = new();

    private static int Module => (int)Game.World.Module;

    public override void Always()
    {
        if (Lab.List("MENU") is not [[var when, var length], ..] || _done || Tower.Here is not { } floor)
        {
            return;
        }
        if (Tower.Playing && _open == 0)
        {
            _age++;
            _hearts = Game.Memory.link_health_current;
            _places = Places();
            if (_age == 60 && floor.Kind == FloorKind.Boss)
            {
                (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(248), floor.ToWorldY(280));   // (onto the platform: the fight begins)
            }
            if (_age >= when)
            {
                Robot.Keys = _age % 8 < 3 ? (int)Buttons.Start : 0;
            }
            return;
        }
        if (Game.World.Module == GameModule.Interface && _open < length)
        {
            Robot.Keys = 0;
            _open++;
            var now = Places();
            int far = now.Where(p => _places.ContainsKey(p.Key)).Select(p => Math.Abs(p.Value.X - _places[p.Key].X) + Math.Abs(p.Value.Y - _places[p.Key].Y)).DefaultIfEmpty(0).Max();
            _moves += far > 0 || now.Count != _places.Count ? 1 : 0;
            _most = Math.Max(_most, far);
            if (_open % 100 == 0)
            {
                Tower.Say($"MENU floor {floor.Number}: open for {_open}, hearts {_hearts / 8f} -> {Game.Memory.link_health_current / 8f}");
            }
            _places = now;
            return;
        }
        if (Game.World.Module == GameModule.Interface)
        {
            Robot.Keys = _open++ % 16 < 3 ? (int)Buttons.Start : 0;
            return;
        }
        if (_open == 0)
        {
            return;   // (not there yet)
        }
        _done = true;
        Robot.Keys = 0;
        Tower.Say($"MENU floor {floor.Number} DONE: {Math.Min(_open, length)} frames in the menu, somebody moved in {_moves} of them (at most {_most} pixels at once), hearts {_hearts / 8f} -> {Game.Memory.link_health_current / 8f}, a blow of {Game.Memory.link_give_damage / 8f} waits, riding {Tower.Riding}");
    }

    private static Dictionary<int, (int X, int Y, int Z)> Places() => Game.Actors.Sprites.Where(s => s.Exists).ToDictionary(s => s.Slot, s => (s.X, s.Y, s.Z));
}
