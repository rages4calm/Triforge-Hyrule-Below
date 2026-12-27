using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_FIGHT=1: goes to the nearest foe and cuts. HB_MOVES=1: records Link's moves for the gifts' cards (frames 60 to 372).
internal sealed class Fighter : Part
{
    public override bool OnStage => true;

    private int _rest;

    public override void Frame(Floor floor)
    {
        if (Lab.Text("MOVES") == "1")
        {
            Record();
        }
        else if (Lab.Text("FIGHT") == "1" && !Tower.Part<Gifts>().IsOffering)
        {
            Fight();
        }
    }

    private void Fight()
    {
        var link = Game.Link;
        var foe = Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Kind is ActorKind.Enemy or ActorKind.Boss).OrderBy(s => Math.Abs(s.X - link.X) + Math.Abs(s.Y - link.Y)).FirstOrDefault();
        if (foe == null)
        {
            Robot.Keys = 0;
            return;
        }
        int dx = foe.X - link.X, dy = foe.Y - link.Y;
        bool sideways = Math.Abs(dx) > Math.Abs(dy);
        int far = sideways ? Math.Abs(dx) : Math.Abs(dy), off = sideways ? dy : dx;
        int toX = (int)(dx > 0 ? Buttons.Right : Buttons.Left), toY = (int)(dy > 0 ? Buttons.Down : Buttons.Up), way = sideways ? toX : toY;
        _rest = Math.Max(0, _rest - 1);
        if (far < 30 && Math.Abs(off) < 12)
        {
            Robot.Keys = _rest == 0 ? way | (int)Buttons.B : _rest < 3 ? way : 0;
            _rest = _rest == 0 ? 17 : _rest;
        }
        else
        {
            Robot.Keys = Math.Abs(off) > 7 ? sideways ? toY : toX : way;
        }
    }

    // a cut, the spin, the dash
    private void Record()
    {
        int n = Tower.Frame;
        Robot.Keys = n is > 60 and < 64 or > 100 and < 175 ? (int)Buttons.B : n is > 240 and < 318 ? (int)(Buttons.A | Buttons.Down) : n is > 334 and < 372 ? (int)Buttons.Up : 0;
        Take("cut", 62, 84);
        Take("spin", 176, 204);
        Take("dash", 292, 316);

        void Take(string name, int from, int to)
        {
            if (n < from || n > to || Game.Link.Picture() is not { } picture)
            {
                return;
            }
            var moves = Tower.Part<Gifts>().Moves;
            if (!moves.TryGetValue(name, out var list))
            {
                moves[name] = list = new();
            }
            list.Add(picture);
        }
    }
}
