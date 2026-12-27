using Triforge.Api;

namespace HyruleBelow;

/// The gardens: the petals that fly while one grows; what stands in it is in GardenPlaces.cs, the lift in GardenLift.cs.
internal sealed partial class Garden : Part
{
    private sealed class Petal { public float X, Y, Dx, Dy; public int Age, Kind; }

    // each in two poses: lying and standing
    private static readonly ModImage[] s_petals = new uint[][] { [0xffe0a0ff, 0xffb070f0], [0xfff0f0ff, 0xffc8d8ff], [0xff80e8ff, 0xff50b8f0] }
        .SelectMany(c => new[] { new ModImage(3, 2, [c[0], c[0], 0, 0, c[1], c[0]]), new ModImage(2, 3, [c[0], 0, c[0], c[1], 0, c[1]]) }).ToArray();

    private readonly List<Petal> _petals = new();
    private readonly Random _dice = new();

    /// A handful of petals from where he lands.
    public void Puff(Floor floor)
    {
        var (x, y) = floor.LinkAt;
        for (int k = 0; k < 26; k++)
        {
            float way = _dice.NextSingle() * MathF.Tau;
            _petals.Add(new Petal { X = x + 8 + 6 * MathF.Cos(way), Y = y + 20 + 3 * MathF.Sin(way), Dx = 1.4f * MathF.Cos(way), Dy = -.5f - .9f * _dice.NextSingle(), Kind = _dice.Next(3) });
        }
    }

    private void Petals()
    {
        if (Tower.Here is not { } floor)
        {
            _petals.Clear();
            return;
        }
        if (floor.Platform is { Growing: >= 0 and < 110 } platform)
        {
            for (int k = 0; k < 3; k++)
            {
                float way = _dice.NextSingle() * MathF.Tau;
                float far = Math.Min(2.3f * platform.Growing, 190) * (.7f + .3f * _dice.NextSingle());
                float x = platform.FromX + far * MathF.Cos(way), y = platform.FromY + far * .8f * MathF.Sin(way);
                if (x is > 100 and < 412 && y is > 208 and < 460)
                {
                    _petals.Add(new Petal { X = x, Y = y, Dx = .9f * MathF.Cos(way) + .3f, Dy = -.9f - .8f * _dice.NextSingle(), Kind = _dice.Next(3) });
                }
            }
        }
        foreach (var petal in _petals)
        {
            petal.X += petal.Dx + .5f * MathF.Sin(petal.Age * .11f + petal.Kind);
            petal.Y += petal.Dy;
            petal.Dx = petal.Dx * .985f + .006f;
            petal.Dy = Math.Min(.42f, petal.Dy + .022f);
            petal.Age++;
            int pose = petal.Age / 7 % 2;
            Game.Graphics.DrawWorldInFront(s_petals[petal.Kind * 2 + pose], 0, floor.ToWorldX((int)petal.X), floor.ToWorldY((int)petal.Y), 3);
        }
        _petals.RemoveAll(petal => petal.Age > 150);
    }
}
