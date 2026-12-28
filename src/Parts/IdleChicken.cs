using Triforge.Api;

namespace HyruleBelow;

/// Who stands still long enough is furniture: a chicken comes and sits down on his head.
internal sealed class IdleChicken : Part
{
    private const string Sat = "gags.chicken";
    private const int Hop = 26;

    /// So many frames he has to stand still.
    public int Patience = 35 * 60;

    private enum Does { Nothing, Comes, Looks, Hops, Sits, Rides, Flies }

    private Does _does;
    private int _still, _age, _side, _x, _y, _flyX, _flyY;
    private bool _loyal;

    public override void Begin(bool resumed) => Forget();
    public override void End() => Forget();
    public override void Leave(Floor floor, Way way) => Forget();
    public override void Hurt(DamageArgs blow) => Off();

    private void Forget() => (_does, _still, _age) = (Does.Nothing, 0, 0);

    private void Do(Does what) => (_does, _age) = (what, 0);

    private void Off()
    {
        if (_does is Does.Nothing or Does.Flies)
        {
            _still = 0;
            return;
        }
        (_flyX, _flyY) = Where();
        Do(Does.Flies);
        _still = 0;
        Game.Sound.PlayEffect(SoundEffect.Cucco);
        Game.Sound.PlayEffect(SoundEffect.BigFlap);
    }

    public override void Frame(Floor floor)
    {
        var at = floor.LinkAt;
        bool still = Tower.Held == 0 && at == (_x, _y) && Game.Link.State == LinkState.Ground;
        (_x, _y) = at;
        _still = still ? _still + 1 : 0;
        if (_does == Does.Nothing)
        {
            if (_still < Patience || _still % 30 != 0 || floor.Number == 100 && !floor.Record.Open || Extras.Danger() || !floor.Stand(_x, _y + 8))
            {
                return;
            }
            _side = floor.Stand(_x + 40, _y + 8) ? 1 : -1;
            _loyal = Tower.Climb.Notes.GetValueOrDefault(Sat) >= 3;
            Do(Does.Comes);
            return;
        }
        _age++;
        if (_does != Does.Flies && Extras.Danger(80))
        {
            Off();
            return;
        }
        if (!still && _does is not (Does.Flies or Does.Rides))
        {
            if (_does == Does.Sits && _loyal)
            {
                Do(Does.Rides);   // (by now they know each other)
            }
            else
            {
                Off();
            }
            return;
        }
        switch (_does)
        {
            case Does.Comes when _age >= 100:
                Do(Does.Looks);
                Game.Sound.PlayEffect(SoundEffect.Cucco);
                break;
            case Does.Looks when _age >= 70:
                Do(Does.Hops);
                Game.Sound.PlayEffect(SoundEffect.WingFlap);
                break;
            case Does.Hops when _age >= Hop:
                Do(Does.Sits);
                if (Extras.Count(Sat) == 1)
                {
                    Tower.Announce("Do not move. It thinks you are a perch.");
                }
                break;
            case Does.Sits when _age == 900:
                Tower.Announce("It has started a nest. Take your time.");
                break;
            case Does.Rides when _age >= 600:
                Off();
                break;
            case Does.Flies when _age > 70:
                Forget();
                break;
        }
    }

    // the middle under its feet, in room pixels
    private (int X, int Y) Where()
    {
        int x = _x + 8, foot = _y + 23, head = _y + 2;
        switch (_does)
        {
            case Does.Comes:
                return (x + _side * (20 + (int)((100 - _age) * 1.3f)), foot);
            case Does.Looks:
                return (x + _side * 20, foot);
            case Does.Hops:
                float t = _age / (float)Hop;
                return (x + (int)(_side * 20 * (1 - t)), (int)(foot + (head - foot) * t - 26 * MathF.Sin(t * MathF.PI)));
            case Does.Flies:
                return (_flyX + _side * _age * 2, _flyY - (int)(_age * 1.2f + _age * _age * .03f));
            default:
                return (x, head + (Game.Link.IsWalking ? _age / 6 % 2 : 0));
        }
    }

    public override void Always()
    {
        if (_does == Does.Nothing || Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        var (x, y) = Where();
        bool walks = _does is Does.Comes or Does.Flies or Does.Hops;
        bool right = _does == Does.Flies ? _side > 0 : _does is Does.Sits or Does.Rides ? _age / 110 % 2 == 0 : _side < 0;
        int nod = _does == Does.Looks && _age % 24 < 8 ? 1 : 0;
        if (Extras.Look(SpriteId.Cucco, walks ? _age / (_does == Does.Comes ? 6 : 3) % 2 : 0, 0, right) is { } look)
        {
            int px = floor.ToWorldX(x - look.Width / 2), py = floor.ToWorldY(y - look.Height + nod);
            if (_does is Does.Comes or Does.Looks)
            {
                Game.Graphics.DrawWorldStanding(look, 0, px, py, floor.ToWorldY(y));
            }
            else
            {
                Game.Graphics.DrawWorldInFront(look, 0, px, py, 2);
            }
        }
        for (int k = 0; k < 6 && _does == Does.Flies && _age < 64; k++)
        {
            Game.Graphics.DrawWorldInFront(Extras.Feather, 0, floor.ToWorldX(_flyX - 12 + k * 5 + (int)(4 * MathF.Sin(_age * .12f + k))), floor.ToWorldY(_flyY - 12 + k * 7 % 11 + _age / 2), 2);
        }
        if (_does == Does.Looks && _age > 24)
        {
            Extras.Bubble(floor, "?", x, y - 20);
        }
    }
}
