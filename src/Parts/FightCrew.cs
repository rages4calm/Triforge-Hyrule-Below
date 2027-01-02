using Triforge.Api;

namespace HyruleBelow;

/// A boss against several Links. He goes for one of them at a time (Boss.Aimed: everybody in turn) and is that one's while he
/// acts, so "feet" in a fight is where that one stands. What he throws, lays and burns meets whoever is there: ask here. With
/// one player alone every question is the plain one about Game.Link.
internal static class FightCrew
{
    /// From here on one stands in the hall before the stairs: there he is left alone (room pixels, his feet).
    public const int Hall = 224;

    /// So much a whole blow costs, and each blow of theirs is worth two: half as many again for each further player. What
    /// somebody does after so many blows, and when he shuts himself again, stays as it is.
    public static int Costs => Crew.Count + 1;

    /// So many whole ones these blows make; part keeps what is left over for the next time. One player alone: all of them.
    public static int Whole(ref int part, int blows)
    {
        part += 2 * blows;
        int whole = part / Costs;
        part %= Costs;
        return whole;
    }

    /// Where this one's feet are, without his turn.
    public static (int X, int Y) FeetOf(Floor floor, LinkPlayer one) => (one.X - floor.ToWorldX(0) + 8, one.Y - floor.ToWorldY(0) + 18);

    /// What meets this place hurts him, whoever he is. hall: it does not reach those in the hall. True: somebody was hurt.
    public static bool Hurt(Floor floor, float x, float y, float halfWide, float halfHigh, int amount, bool hall = false)
    {
        if (Crew.IsMany)
        {
            return HurtMany(floor, x, y, halfWide, halfHigh, amount, hall);
        }
        if (Game.Link.Blinking != 0 || !BossArt.Meets(floor, x, y, halfWide, halfHigh) || hall && FightTools.Feet(floor).Y < Hall)
        {
            return false;
        }
        Game.Link.Damage(amount);
        return true;
    }

    private static bool HurtMany(Floor floor, float x, float y, float halfWide, float halfHigh, int amount, bool hall)
    {
        bool any = false;
        foreach (var one in Crew.All)
        {
            var (fx, fy) = FeetOf(floor, one);
            if (Crew.Stands(one) && Math.Abs(fx - x) < halfWide + 6 && Math.Abs(fy - 4 - y) < halfHigh + 7 && !(hall && fy < Hall))
            {
                one.Do(link =>
                {
                    if (link.Blinking == 0 && link.Z < 12)
                    {
                        link.Damage(amount);
                        any = true;
                    }
                });
            }
        }
        return any;
    }

    /// Does this place meet somebody who can be hurt just now? (For what breaks on him, whether it hurts him or not.)
    public static bool IsMet(Floor floor, float x, float y, float halfWide, float halfHigh)
    {
        if (!Crew.IsMany)
        {
            return Game.Link.Blinking == 0 && BossArt.Meets(floor, x, y, halfWide, halfHigh);
        }
        foreach (var one in Crew.All)
        {
            var (fx, fy) = FeetOf(floor, one);
            if (Crew.Stands(one) && Math.Abs(fx - x) < halfWide + 6 && Math.Abs(fy - 4 - y) < halfHigh + 7 && CanBeHurt(one))
            {
                return true;
            }
        }
        return false;
    }

    private static bool CanBeHurt(LinkPlayer one)
    {
        bool can = false;
        one.Do(link => can = link.Blinking == 0 && link.Z < 12);
        return can;
    }

    /// Hurts everybody of whose feet this is true. (meets is static and gets what it needs from with: nothing for the clean-up.)
    /// highest: from this height on it goes by under him.
    public static bool HurtWhere<T>(Floor floor, T with, Func<T, (int X, int Y), bool> meets, int amount, bool hall = false, int highest = int.MaxValue)
    {
        if (Crew.IsMany)
        {
            return HurtManyWhere(floor, with, meets, amount, hall, highest);
        }
        var feet = FightTools.Feet(floor);
        if (Game.Link.Blinking != 0 || Game.Link.Z >= highest || hall && feet.Y < Hall || !meets(with, feet))
        {
            return false;
        }
        Game.Link.Damage(amount);
        return true;
    }

    private static bool HurtManyWhere<T>(Floor floor, T with, Func<T, (int X, int Y), bool> meets, int amount, bool hall, int highest)
    {
        bool any = false;
        foreach (var one in Crew.All)
        {
            var feet = FeetOf(floor, one);
            if (Crew.Stands(one) && !(hall && feet.Y < Hall) && meets(with, feet))
            {
                one.Do(link =>
                {
                    if (link.Blinking == 0 && link.Z < highest)
                    {
                        link.Damage(amount);
                        any = true;
                    }
                });
            }
        }
        return any;
    }

    /// The first one standing of whose feet this is true (who stands on a button, picks something up); null: nobody.
    public static LinkPlayer Who<T>(Floor floor, T with, Func<T, (int X, int Y), bool> meets)
    {
        if (!Crew.IsMany)
        {
            return meets(with, FightTools.Feet(floor)) ? Game.Players.Current : null;
        }
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one) && meets(with, FeetOf(floor, one)))
            {
                return one;
            }
        }
        return null;
    }

    /// Whose blade goes through this place just now (FightTools.IsCut); null: nobody's. What the cutter did is his: Crew.As(him, ...).
    public static LinkPlayer WhoCuts(Floor floor, float x, float y, int reach = 36, int wide = 18)
    {
        if (!Crew.IsMany)
        {
            return FightTools.IsHisCut(floor, x, y, reach, wide) ? Game.Players.Current : null;
        }
        int near = reach + wide + 8;
        foreach (var one in Crew.All)
        {
            var (fx, fy) = FeetOf(floor, one);
            if (Crew.Stands(one) && Math.Abs(fx - x) < near && Math.Abs(fy - 4 - y) < near && Cuts(one, floor, x, y, reach, wide))
            {
                return one;
            }
        }
        return null;
    }

    private static bool Cuts(LinkPlayer one, Floor floor, float x, float y, int reach, int wide)
    {
        bool cuts = false;
        one.Do(_ => cuts = FightTools.IsHisCut(floor, x, y, reach, wide));
        return cuts;
    }

    private static readonly ModImage[] s_marks = new ModImage[Crew.Most];
    private static readonly uint[] s_colors = new uint[Crew.Most];

    /// "You": a small arrow in his colour over the head of the one who is meant now, age frames after it has become his turn.
    public static void Mark(LinkPlayer one, int age)
    {
        if (age > 70 || !Crew.Stands(one) || age > 50 && age / 3 % 2 == 0)
        {
            return;
        }
        int who = Math.Clamp(one.Number - 1, 0, Crew.Most - 1);
        uint color = Crew.ColorOf(one);
        if (s_marks[who] == null || s_colors[who] != color)
        {
            const uint ink = 0xff181018;
            string[] rows = ["#########", "#ooooooo#", ".#ooooo#.", "..#ooo#..", "...#o#...", "....#...."];
            (s_marks[who], s_colors[who]) = (new ModImage(9, rows.Length, string.Concat(rows).Select(c => c switch { '#' => ink, 'o' => color, _ => 0u }).ToArray()), color);
        }
        int hop = age < 24 ? (int)MathF.Round(8 * MathF.Abs(MathF.Cos(age * .26f)) * (1 - age / 24f)) : 0;
        Game.Graphics.DrawWorldInFront(s_marks[who], 0, one.X + 4, one.Y - 13 - hop, 3);
    }

    /// Everybody waits in the hall: nobody is there to fight with.
    public static bool AllInTheHall(Floor floor)
    {
        if (!Crew.IsMany)
        {
            return FightTools.Feet(floor).Y < Hall;
        }
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one) && FeetOf(floor, one).Y >= Hall)
            {
                return false;
            }
        }
        return true;
    }
}
