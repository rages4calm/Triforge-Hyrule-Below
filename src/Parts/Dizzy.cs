using Triforge.Api;

namespace HyruleBelow;

/// Five spins one after the other: he sees stars. (He keeps every control of himself. It only looks bad.)
internal sealed class Dizzy : Part
{
    private const int Window = 10 * 60, Lasts = 180;

    private static readonly string[] s_lines =
        ["Please stay behind the line until the hero has stopped.", "Round and round. Still floor {0}.", "The stairs are up, not around.", "Somebody down there is dizzy from watching.", "Please do not feed the hero after this."];

    private readonly List<int> _spins = new();
    private readonly bool[] _spinning = new bool[Crew.Most];
    private int _left;

    public override void Begin(bool resumed) => Forget();
    public override void End() => Forget();
    public override void Leave(Floor floor, Way way) => Forget();

    private void Forget()
    {
        _spins.Clear();
        _left = 0;
        Array.Clear(_spinning);
    }

    public override void Frame(Floor floor)
    {
        Crew.Each(Turns, floor);
        _left = Math.Max(0, _left - 1);
    }

    private void Turns(Floor floor)
    {
        bool now = Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;
        if (now && !_spinning[Crew.Now])
        {
            _spins.RemoveAll(at => Tower.Frame - at > Window);
            _spins.Add(Tower.Frame);
            if (_spins.Count >= 5 && !Extras.Danger())
            {
                _spins.Clear();
                _left = Lasts + 20;
                With = Crew.Now;
                Tower.Announce(string.Format(s_lines[(Extras.Count("gags.dizzy") - 1) % s_lines.Length], floor.Number));
            }
        }
        _spinning[Crew.Now] = now;
    }

    public override void Always()
    {
        if (_left is 0 or > Lasts || Tower.Here == null || Tower.Riding)
        {
            return;
        }
        var who = Crew.IsMany && With < Crew.Count ? Crew.All[With] : Game.Players.Current;
        for (int k = 0; k < 4; k++)
        {
            float way = _left * .11f + k * MathF.Tau / 4;
            Game.Graphics.DrawWorldInFront(Extras.Star, 0, who.X + 5 + (int)(13 * MathF.Cos(way)), who.Y - 4 + (int)(4 * MathF.Sin(way)), MathF.Sin(way) < 0 ? 1 : 3);
        }
    }
}
