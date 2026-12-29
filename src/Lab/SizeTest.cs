using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_SIZE=1 (with HB_NOBODY=1 HB_ODD=1..6 HB_NUMBERS=0): is a creature of another size touched where it stands? One is held before Link and he
/// strikes ten times; then every hit box is compared with the place of its creature.
internal sealed class SizeTest : Part
{
    private Sprite _foe;
    private int _hits, _last, _x, _y;

    public override void Frame(Floor floor)
    {
        if (!Lab.Has("SIZE") || Tower.Frame < 120 || Tower.Frame > 540)
        {
            return;
        }
        int n = Tower.Frame - 120;
        if (n == 0)
        {
            (_x, _y) = (Game.Link.X, Game.Link.Y);
            _foe = Game.Actors.Sprites.FirstOrDefault(q => q.State == SpriteState.Active && q.Traits.Any(t => t.Scale != 1));
            Tower.Say($"SIZE foe {_foe?.Name} scale {_foe?.Traits.First(t => t.Scale != 1).Scale}, own body {_foe?.Body}");
        }
        if (_foe == null)
        {
            return;
        }
        if (_foe.State != SpriteState.Active)
        {
            Tower.Say($"SIZE gone ({_foe.State}) after {n / 40 + 1} strikes, {_hits + 1} hit");
            _foe = null;
            return;
        }
        (Game.Link.X, Game.Link.Y) = (_x, _y);
        Game.Link.Health = Game.Link.MaxHealth;
        if (n % 40 == 0)
        {
            _foe.Health = 200;
            _last = 200;
        }
        (_foe.X, _foe.Y) = (_x, _y + 26);
        Robot.Keys = n < 6 ? (int)Buttons.Down : n % 40 is >= 10 and < 14 ? (int)Buttons.B : 0;
        if (_foe.Health < _last)
        {
            _hits += _last == 200 ? 1 : 0;
            _last = _foe.Health;
        }
        if (n is 30 or 419)
        {
            var box = _foe.HitBox;
            Tower.Say($"SIZE at {_foe.X},{_foe.Y}: hit box {box}, off by {box.X - _foe.X},{box.Y - _foe.Y}; {_hits} of {n / 40 + (n % 40 > 20 ? 1 : 0)} strikes hit");
        }
    }
}
