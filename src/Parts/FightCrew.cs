using Triforge.Api;

namespace HyruleBelow;

/// A boss against several Links. He goes for one of them at a time (Boss.Aimed: everybody in turn) and is that one's while he
/// acts, so "feet" in a fight is where that one stands. What he throws, lays and burns meets whoever is there: ask here. With
/// one player alone every question is the plain one about Game.Link.
internal static class FightCrew
{
    /// From here on one stands in the hall before the stairs: there he is left alone (room pixels, his feet).
    public const int Hall = 224;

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

    /// Hurts everybody of whose feet this is true. (meets is static and gets what it needs from with: nothing for the clean-up.)
    public static bool HurtWhere<T>(Floor floor, T with, Func<T, (int X, int Y), bool> meets, int amount, bool hall = false)
    {
        if (Crew.IsMany)
        {
            return HurtManyWhere(floor, with, meets, amount, hall);
        }
        var feet = FightTools.Feet(floor);
        if (Game.Link.Blinking != 0 || hall && feet.Y < Hall || !meets(with, feet))
        {
            return false;
        }
        Game.Link.Damage(amount);
        return true;
    }

    private static bool HurtManyWhere<T>(Floor floor, T with, Func<T, (int X, int Y), bool> meets, int amount, bool hall)
    {
        bool any = false;
        foreach (var one in Crew.All)
        {
            var feet = FeetOf(floor, one);
            if (Crew.Stands(one) && !(hall && feet.Y < Hall) && meets(with, feet))
            {
                one.Do(link =>
                {
                    if (link.Blinking == 0)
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
