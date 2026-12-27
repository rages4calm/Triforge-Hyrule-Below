using Triforge.Api;

namespace HyruleBelow;

/// The number of every blow, the foes' life bars, the sparks. And, until Levels has its own table, how much a blow does.
internal sealed class Numbers : Part
{
    public const uint Gold = 0xff48c8f8, White = 0xfff8f8f8, Red = 0xff5060f8, Green = 0xff68e078;   // 0xAABBGGRR

    private sealed class Number { public ModImage Text; public float X, Y; public int Age; }
    private sealed class Life { public Sprite Foe; public int Most, Now; }

    private static readonly Dictionary<(string, uint), ModImage> s_words = new();
    private static readonly Dictionary<int, ModImage> s_sparks = new();
    private static readonly Dictionary<(int, int, uint, int), ModImage> s_bars = new();

    private readonly List<Number> _numbers = new();
    private readonly Dictionary<int, Life> _lives = new();   // by slot
    private readonly Random _dice = new();

    /// How much life a foe has at first. (To come: by its kind and the block.)
    public int LifeOfAFoe = 32;

    public override void Begin(bool resumed)
    {
        _numbers.Clear();
        _lives.Clear();
    }

    public override void Leave(Floor floor, Way way) => _lives.Clear();

    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (foe.Kind != ActorKind.Enemy || foe.ModType != null)
        {
            return;
        }
        if (!_lives.TryGetValue(foe.Slot, out var life) || life.Foe != foe)
        {
            _lives[foe.Slot] = life = new Life { Foe = foe, Most = LifeOfAFoe, Now = LifeOfAFoe };
        }
        bool great = _dice.Next(5) == 0;
        int amount = (Tower.Part<Levels>().Attack + _dice.Next(-1, 2)) * (great ? 2 : 1);
        life.Now -= amount;
        Show(great ? amount + "!" : amount.ToString(), great ? Gold : White, foe.X + 8, foe.Y - 8);
        // the game's own counting has nothing to say: he lives as long as our bar does
        if (life.Now > 0)
        {
            foe.Health = 200;
            blow.Amount = 1;
        }
        else
        {
            foe.Health = 1;
            blow.Amount = 250;
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed) => _lives.Remove(foe.Slot);

    /// A small text that rises from a place of the world and goes; x is its middle.
    public void Show(string text, uint color, int x, int y)
    {
        if (!Options.Numbers)
        {
            return;
        }
        var picture = Words(text, color);
        _numbers.Add(new Number { Text = picture, X = x - picture.Width / 2, Y = y });
    }

    public override void Always()
    {
        if (Tower.Riding)
        {
            _numbers.Clear();
            return;
        }
        foreach (var life in _lives.Values)
        {
            if (Options.Numbers && life.Foe.Exists && life.Now > 0 && life.Now < life.Most)
            {
                Game.Graphics.DrawWorldInFront(Bar(18, life.Now * 16 / life.Most, Red, 4), 0, life.Foe.X - 1, life.Foe.Y - 7, 3);
            }
        }
        foreach (var number in _numbers)
        {
            number.Age++;
            float t = Math.Min(1, number.Age / 8f);
            float up = 9 * (1 - (1 - t) * (1 - t)) + Math.Max(0, number.Age - 22) * .5f;
            Game.Graphics.DrawWorldInFront(number.Text, 0, (int)number.X, (int)(number.Y - up), 3);
        }
        _numbers.RemoveAll(number => number.Age > 40);
    }

    /// The game's own small letters as a picture.
    public static ModImage Words(string text, uint color)
    {
        if (!s_words.TryGetValue((text, color), out var picture))
        {
            s_words[(text, color)] = picture = ModImage.Text(text, color, false);
        }
        return picture;
    }

    /// A little star of 5 x 5 pixels, twinkling by its age.
    public static ModImage Spark(int age)
    {
        int k = age / 4 % 3;
        if (s_sparks.TryGetValue(k, out var known))
        {
            return known;
        }
        const uint tip = 0xff2080c8;
        var px = new uint[25];
        px[12] = 0xffffffff;
        if (k != 1)
        {
            px[11] = px[13] = px[7] = px[17] = Gold;
        }
        if (k == 2)
        {
            px[10] = px[14] = px[2] = px[22] = tip;
        }
        return s_sparks[k] = new ModImage(5, 5, px);
    }

    /// A bar with a dark edge, filled up to "full" pixels.
    public static ModImage Bar(int width, int full, uint color, int height)
    {
        var key = (width, full, color, height);
        if (s_bars.TryGetValue(key, out var known))
        {
            return known;
        }
        var px = new uint[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool edge = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                px[y * width + x] = edge ? 0xff181010 : x > full ? 0xff402828 : y == 1 ? Mix(color, White, .45f) : color;
            }
        }
        return s_bars[key] = new ModImage(width, height, px);
    }

    public static uint Mix(uint a, uint b, float t)
    {
        uint mixed = 0xff000000;
        for (int k = 0; k < 24; k += 8)
        {
            mixed |= (uint)((a >> k & 255) * (1 - t) + (b >> k & 255) * t) << k;
        }
        return mixed;
    }
}
