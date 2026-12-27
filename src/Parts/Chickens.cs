using Triforge.Api;

namespace HyruleBelow;

/// The chicken of the roof, which is not to be hit, and all the others, which come when it was.
internal sealed class Chickens
{
    private readonly record struct One(float X, float Y, float Speed, int Phase, bool Flip, float High);

    private const int Rows = 26, Columns = 24;

    private readonly Floor _floor;
    private readonly int _x, _y;       // the middle under its feet, in room pixels
    private readonly One[] _many = new One[Rows * Columns];
    private readonly uint[][] _wings = new uint[4][];   // 0, 1: its two pictures, looking left; 2, 3: looking right
    private readonly int _w, _h;
    private Sprite _one;
    private bool _asked;
    private int _hitAt = -1000;

    public Chickens(Floor floor, int x, int y)
    {
        (_floor, _x, _y) = (floor, x, y);
        for (int k = 0; k < 2; k++)
        {
            var image = Game.Sprites[SpriteId.Cucco].Pictures.Frame(k).Image;
            (_w, _h) = (image.Width, image.Height);
            _wings[k] = image.GetPixels();
            _wings[k + 2] = image.Crop(0, 0, _w, _h, flipX: true).GetPixels();
        }
        // close together, row after row, every roof the same
        var dice = new Random(5);
        float By(float most) => (dice.NextSingle() * 2 - 1) * most;
        for (int i = 0; i < _many.Length; i++)
        {
            int row = i / Columns, column = i % Columns;
            float up = -row * 9.5f + By(5) - (row == 0 ? 6 * Math.Abs(MathF.Sin(column * 1.7f)) : 0);
            _many[i] = new One(86 + column * 14.8f + By(5), up, row == 0 ? 7.2f : 7.2f + By(.25f), dice.Next(12), dice.Next(2) == 0, dice.NextSingle() * 9);
        }
    }

    /// Where the one stands: the middle under its feet, in room pixels.
    public (int X, int Y) At => (_x, _y);

    /// The game's own chicken: it stands there, and stays, whatever happens to it. Each frame.
    public void Stand()
    {
        int x = _floor.ToWorldX(_x - 8), y = _floor.ToWorldY(_y - 16);
        if (!_asked)
        {
            _asked = true;
            Game.Sprites[SpriteId.Cucco].Spawn(x, y, sprite => _one = sprite);
        }
        if (_one is not { Exists: true })
        {
            return;
        }
        var m = Game.Memory;
        int slot = _one.Slot;
        (_one.X, _one.Y) = (x, y);
        m.Set_sprite_ai_state(slot, 0);        // calm ...
        m.Set_sprite_delay_main(slot, 200);    // ... and never bored
        m.Set_sprite_graphics(slot, 0);
        m.Set_sprite_z(slot, 0);
        m.Set_sprite_x_vel(slot, 0);
        m.Set_sprite_y_vel(slot, 0);
        m.Set_sprite_B(slot, 0);               // (the game counts the blows here and sends its own after 35)
        Zero();
    }

    public void Remove()
    {
        if (_one is { Exists: true })
        {
            _one.Remove();
        }
        _one = null;
    }

    public bool Is(Sprite sprite) => _one != null && sprite == _one;

    /// It was hit: no harm done, a small 0, its cry.
    public void Hit(DamageArgs blow)
    {
        blow.Cancel = true;
        _hitAt = Tower.Now.Frame;
        Game.Sound.PlayEffect(SoundEffect.EnemyHit);
        Game.Sound.PlayEffect(SoundEffect.Cucco);
    }

    private ModImage _white, _zero;

    // the number of the blow, and for three frames it is white
    private void Zero()
    {
        int age = Tower.Now.Frame - _hitAt;
        if (age < 3)
        {
            _white ??= new ModImage(_w, _h, _wings[0].Select(c => c >> 24 != 0 ? 0xffffffff : 0).ToArray());
            Game.Graphics.DrawWorldInFront(_white, 0, _floor.ToWorldX(_x - _w / 2), _floor.ToWorldY(_y - _h), 3);
        }
        if (age is >= 2 and < 56)
        {
            _zero ??= Game.Texts.Picture("0", 0xffffffff);
            Game.Graphics.DrawWorldInFront(_zero, 0, _floor.ToWorldX(_x - 4), _floor.ToWorldY(_y - 32 - (int)Math.Min(9, age * .9f)), 3);
        }
    }

    // ---- in our own picture

    /// The one, where it stands. seen: 0 to 256.
    public void DrawOne(TowerView view, float z = 0, int seen = 256)
    {
        view.Things.Add(new(s_shadow, 12, 5, _x - 6, _y - 3, z, 1, 0, 0) { Seen = seen });
        view.Things.Add(new(_wings[0], _w, _h, _x - _w / 2, _y - _h, z, 1, 0, 0) { Seen = seen });
    }

    /// It walks somewhere: x, y the middle under its feet; beat: 0 when it stands; right: it looks that way.
    public void DrawAt(TowerView view, float x, float y, int beat, float high, bool right)
    {
        view.Things.Add(new(s_shadow, 12, 5, x - 6, y - 3, 0, 1, 0, 0));
        view.Things.Add(new(_wings[beat / 5 % 2 + (right ? 2 : 0)], _w, _h, x - _w / 2f, y - _h - high, 0, 1, 0, 0));
    }

    /// Where the first row of the wall is, u frames after it began at height "from" (room pixels).
    public static float Front(float from, float u) => from + u * 7.2f;

    /// The wall is through when its first row was at height y for so many frames.
    public const int Through = (int)(Rows * 9.5f / 7) + 6;

    /// All of them, u frames after they came in at height "from". They go over the edge and on, and leave the one alone.
    public void DrawAll(TowerView view, float from, float u, float bottom)
    {
        var seen = new List<(float Y, float X, int Look, float High, bool Ground)>();
        foreach (var one in _many)
        {
            float y = one.Y + u * one.Speed + from;
            if (y < from - 24 || y > bottom)
            {
                continue;
            }
            float x = one.X + 3 * MathF.Sin((u + one.Phase * 9) * .21f), dx = x - _x, near = MathF.Exp(-MathF.Pow((y - _y - 2) / 22, 2));
            x += (dx >= 0 ? 1 : -1) * Math.Max(0, 19 - Math.Abs(dx)) * near;
            int beat = ((int)u + one.Phase) / 3 % 2;
            seen.Add((y, x, beat + (one.Flip ? 2 : 0), one.High * .5f + 3 * beat, y < 444 && x is > 114 and < 398));
        }
        seen.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var one in seen)
        {
            if (one.Ground)
            {
                view.Things.Add(new(s_shadow, 12, 5, one.X - 6, one.Y - 3, 0, 1, 0, 0));
            }
            view.Things.Add(new(_wings[one.Look], _w, _h, one.X - _w / 2f, one.Y - _h - one.High, 0, 1, 0, 0));
        }
    }

    /// What is left of them: feathers, coming down slowly. t: frames since the first ones were in the air.
    public static void DrawFeathers(TowerView view, int t, float left, float top)
    {
        var dice = new Random(11);
        for (int i = 0; i < 26; i++)
        {
            float x = left + 60 + dice.NextSingle() * 290, y = top + 20 + dice.NextSingle() * 180, phase = dice.NextSingle() * MathF.Tau, speed = .25f + dice.NextSingle() * .25f;
            int gone = Math.Clamp((int)((230 - t) * 4 - phase * 30), 0, 256);
            if (t > phase * 4 && gone > 0)
            {
                view.Things.Add(new(s_feather, 4, 2, x + 9 * MathF.Sin(phase + t * .07f), y + speed * t, 0, 1, 0, 0) { Seen = gone });
            }
        }
    }

    private static readonly uint[] s_feather = [0xfffffafa, 0xfffffafa, 0xfffffafa, 0xfffffafa, 0, 0xffe2bec4, 0xffe2bec4, 0];
    private static readonly uint[] s_shadow = Enumerable.Range(0, 60).Select(i => MathF.Pow((i % 12 - 5.5f) / 6, 2) + MathF.Pow((i / 12 - 2) / 2.5f, 2) <= 1 ? 0xff282828 : 0).ToArray();
}
