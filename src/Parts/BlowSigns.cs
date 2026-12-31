using Triforge.Api;

namespace HyruleBelow;

/// What one hears and sees of every blow on a boss, the same with all of them, so that nobody has to look at the bar: it
/// counted, and he cries out (the game's own pain of a boss) under a yellow star; it did nothing, a dull clink and a small grey
/// cross; it was no wound but the right thing to do, a green tick. All three at the spot that was struck.
internal sealed class BlowSigns
{
    private enum Kind { Counted, Nothing, Right }

    private sealed class Sign { public Kind Is; public float X, Y; public int Age; }

    private const int StarLasts = 15, CrossLasts = 34, TickLasts = 46;
    private const float Loud = .75f, Quiet = .3f;   // the clink: the first one, and one of many in a row

    private readonly List<Sign> _signs = new();
    private readonly PictureStyle _style = new();
    private float _loud = Loud;

    public void Clear()
    {
        _signs.Clear();
        _loud = Loud;
    }

    /// A blow has counted. heard: the game itself has let him cry out already.
    public void Counted(float x, float y, bool heard)
    {
        _signs.Add(new Sign { Is = Kind.Counted, X = x, Y = y });
        if (!heard)
        {
            Game.Sound.PlayEffect(SoundEffect.BossHit);
        }
    }

    /// A blow has done nothing.
    public void Nothing(float x, float y)
    {
        _signs.RemoveAll(s => s.Is == Kind.Nothing);
        _signs.Add(new Sign { Is = Kind.Nothing, X = x, Y = y });
        if (!Game.Sound.PlayEffectFile(Tower.Now.Context, "Content/Sounds/thunk.wav", 0, _loud))
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
        }
        _loud = Math.Max(Quiet, _loud * .8f);
    }

    /// That was right, though it is no wound.
    public void Right(float x, float y) => _signs.Add(new Sign { Is = Kind.Right, X = x, Y = y });

    public void Draw(Floor floor)
    {
        if (Tower.Now.Playing)
        {
            _loud = Math.Min(Loud, _loud + .003f);
            foreach (var sign in _signs)
            {
                sign.Age++;
            }
            _signs.RemoveAll(s => s.Age > s.Is switch { Kind.Counted => StarLasts, Kind.Nothing => CrossLasts, _ => TickLasts });
        }
        foreach (var sign in _signs)
        {
            int age = sign.Age;
            switch (sign.Is)
            {
                case Kind.Counted:
                    Put(floor, HelpArt.Star[Math.Min(2, age / 5)], sign.X, sign.Y, 1, 1);
                    break;
                case Kind.Nothing:
                    // it jumps up, and falls
                    Put(floor, HelpArt.Nothing, sign.X, sign.Y - 5 * MathF.Min(1, age / 5f) + Math.Max(0, age - 18) * .7f, age < 24 ? 1 : 1 - (age - 24) / 10f, age < 4 ? .5f + age * .125f : 1);
                    break;
                default:
                    Put(floor, HelpArt.Right, sign.X, sign.Y - 6 - MathF.Min(10, age * .7f), age < 34 ? 1 : 1 - (age - 34) / 12f, age < 5 ? 1.5f - age * .1f : 1);
                    break;
            }
        }
    }

    private void Put(Floor floor, ModImage picture, float x, float y, float opacity, float scale)
    {
        (_style.Opacity, _style.Scale, _style.FootY) = (opacity, scale, 420);
        Game.Graphics.DrawWorld(picture, 0, floor.ToWorldX(0) + MathF.Round(x - picture.Width / 2f), floor.ToWorldY(0) + MathF.Round(y - picture.Height / 2f), _style);
    }
}
