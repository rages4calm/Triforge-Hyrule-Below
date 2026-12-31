using Triforge.Api;

namespace HyruleBelow;

/// How Mother Cluck is explained: what she says herself, the tower's word, and the show.
internal sealed partial class HenFight
{
    public override int Stage => Left > Standing + Bare ? 1 : Left > Bare ? 2 : 3;

    protected override string Why => Stage switch
    {
        1 => "Feathers. Nothing gets through. And do NOT hit my EGGS back at me!",
        2 => "Feathers. Nothing gets through. Unless my BEAK is stuck.",
        _ => "There is nobody here. Only FURNITURE. Do not touch it!",
    };

    protected override string Hint => Stage switch
    {
        1 => "Please strike her egg back at her with the sword. She falls over. Then strike her!",
        2 => "Please step aside when she pecks. After the third peck her beak is stuck. Then strike!",
        _ => "Please cut down the furniture she hides behind. Then strike her!",
    };

    protected override void Shows(Floor floor, Show show)
    {
        var (fx, fy) = FightTools.Feet(floor);
        if (_does == Does.Stuck && Hits < MostHits)
        {
            show.Walk(BeakAt.X, Y + 24).Cut(BeakAt.X, Y - 4, 0, 1);
        }
        else if (_behind is { Stands: true } cover && Stage == 3)
        {
            StrikeAt(show, fx, fy, cover.X, cover.Y - 6, 12);
        }
        else if (IsOpen)
        {
            if (Hits < MostHits)
            {
                StrikeAt(show, fx, fy, X, Y - 18, _does == Does.Flops ? 34 : 24);
            }
        }
        else if (Stage == 1 && _does is not (Does.Waits or Does.Bowled or Does.GetsUp))
        {
            show.Shut(X, Y - 26);
            if (_eggs.Where(e => e.Does is EggDoes.Rolls or EggDoes.Rests or EggDoes.Cracks).OrderBy(e => FightTools.Far(e.X, e.Y, fx, fy)).FirstOrDefault() is { } egg)
            {
                // from its far side, so that it goes to her
                float dx = egg.X - X, dy = egg.Y - Y;
                bool level = Math.Abs(dx) > Math.Abs(dy);
                float sx = level ? Math.Sign(dx) : 0, sy = level ? 0 : dy < 0 ? -1 : 1;
                show.Walk(egg.X + sx * 26, egg.Y + sy * 26, false).Cut(egg.X, egg.Y - 8, sx, sy).Fly(OwnArt.Of("henegg", 5).Picture("roll", 0), egg.X, egg.Y - 8, X, Y - 20);
            }
        }
        else if (_does is Does.Rears or Does.Pecks)
        {
            // out from under her beak
            float y = BeakAt.Y > 380 ? BeakAt.Y - 36 : BeakAt.Y + 36;
            show.Walk(BeakAt.X, y);
        }
        else if (Stage == 2)
        {
            show.Shut(X, Y - 26);
        }
    }
}
