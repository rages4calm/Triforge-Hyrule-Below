using Triforge.Api;

namespace HyruleBelow;

/// The Links who climb: one, or up to four (players of this device, of others on the network, and those the computer plays).
/// Game.Link is one of them at a time: in an event about a Link the one it happens to, else the one the game follows.
/// Everything that looks for Link by itself (a trap, a boss's aim, a plate) asks here. With one player alone every call in
/// here is the plain thing it says, with Game.Link, so nothing changes for him.
internal static class Crew
{
    /// So many at most.
    public const int Most = 4;

    /// Everybody, those who lie there or watch too. One player alone: a list of one.
    public static IReadOnlyList<LinkPlayer> All => s_all is { } all && all[^1].IsPlaying ? all : Game.Players.Links;

    public static int Count => All.Count;

    public static bool IsMany => All.Count > 1;

    // (Triforge makes the list anew for everybody who asks: while a climb runs once a frame is enough)
    private static IReadOnlyList<LinkPlayer> s_all;

    /// Who is there now: as a frame begins, and as the tower's own turn does. Forget: a climb is over.
    public static void Look() => s_all = Game.Players.Links;

    public static void Forget() => s_all = null;

    /// The place in an array of four of the one Game.Link is now: what a part remembers about each of them by himself.
    public static int Now => IsMany ? Game.Players.Current.Number - 1 : 0;

    /// He is there and on his feet: he does not lie there, watch, or hang on Gerald's line in a hole.
    public static bool Stands(LinkPlayer one) => !one.IsDown;

    /// Those who stand.
    public static IEnumerable<LinkPlayer> Standing => All.Where(Stands);

    /// The one standing nearest to this world place: who a foe goes for.
    public static LinkPlayer Nearest(int worldX, int worldY)
    {
        var here = Game.Players.Current;
        if (!IsMany)
        {
            return here;
        }
        LinkPlayer best = null;
        double least = double.MaxValue;
        for (int k = 0; k < Count; k++)
        {
            var one = All[k];
            double far = Stands(one) ? one.DistanceTo(worldX, worldY) : double.MaxValue;
            if (far < least)
            {
                (best, least) = (one, far);
            }
        }
        return best ?? here;
    }

    /// Where that one is (world pixels, his body's left upper corner).
    public static (int X, int Y) NearestAt(int worldX, int worldY) => IsMany && Nearest(worldX, worldY) is { } one ? (one.X, one.Y) : (Game.Link.X, Game.Link.Y);

    /// The hearts of the one who has the fewest.
    public static int FewestHearts => IsMany ? Standing.Select(p => p.Health).DefaultIfEmpty(Game.Link.Health).Min() : Game.Link.Health;

    /// The nearest one who can be asked something: not one whom the computer plays.
    public static LinkPlayer NearestGuest(int worldX, int worldY) => Standing.Where(p => !p.IsComputer).MinBy(p => p.DistanceTo(worldX, worldY)) ?? Nearest(worldX, worldY);

    /// Everybody's buttons before the game gets them, after the tower's own look at them: what(the input, those pressed just now, whose: his place in an array).
    public static IDisposable Listen(Action<InputArgs, Buttons, int> what)
    {
        var first = Game.Events.Input.Read.Subscribe(Hear);
        var others = Game.Events.Input.ReadOther.Subscribe(Hear);
        return new Both(first, others);

        void Hear(InputArgs input)
        {
            int who = input.Player == null ? 0 : input.Player.Number - 1;
            what(input, Tower.Now.PressedBy(who), who);
        }
    }

    private sealed class Both(IDisposable one, IDisposable other) : IDisposable
    {
        public void Dispose()
        {
            one.Dispose();
            other.Dispose();
        }
    }

    /// Who is meant when it is about one of them and no place says which: the one the game follows, or the first who stands.
    public static LinkPlayer First => Game.Players.Current is var here && Stands(here) ? here : Standing.FirstOrDefault() ?? here;

    /// What they call each other: the name, where they gave one, else the colour.
    public static string NameOf(LinkPlayer one) => one.Name is { Length: > 0 } name ? name : one.Color.ToString();

    /// The colour the players know each other by.
    public static uint ColorOf(LinkPlayer one) => one.Color switch
    {
        PlayerColor.Blue => 0xffffa868,
        PlayerColor.Red => 0xff6878ff,
        PlayerColor.Gold => 0xff50d0ff,
        PlayerColor.Purple => 0xffff80c0,
        PlayerColor.Pink => 0xffc8a0ff,
        PlayerColor.Teal => 0xffd8e060,
        PlayerColor.White => 0xfff8f8f8,
        _ => 0xff70e878,
    };

    /// Him as the game last drew him, for where the tower draws him itself (a ride, the lift). Null: he was not drawn.
    public static ActorPicture PictureOf(LinkPlayer one) => IsMany ? one.Picture() : Game.Link.Picture();

    /// All of them so, in their order.
    public static ActorPicture[] Pictures()
    {
        var all = new ActorPicture[Count];
        for (int k = 0; k < all.Length; k++)
        {
            all[k] = PictureOf(All[k]);
        }
        return all;
    }

    // ---- each of them in turn (one player alone: no step aside, and nothing for the clean-up of memory)

    /// Does something to everybody who stands: Game.Link is each of them in turn.
    public static void Each(Action<PlayerCharacter> what)
    {
        if (!IsMany)
        {
            what(Game.Link);
            return;
        }
        for (int k = 0; k < Count; k++)
        {
            if (Stands(All[k]))
            {
                All[k].Do(what);
            }
        }
    }

    /// The same for what a part does with Link already: Each(Strike, floor).
    public static void Each<T>(Action<T> what, T with)
    {
        if (IsMany)
        {
            EachOfMany(what, with);
        }
        else
        {
            what(with);
        }
    }

    public static void Each<T, U>(Action<T, U> what, T with, U and)
    {
        if (IsMany)
        {
            EachOfMany(what, with, and);
        }
        else
        {
            what(with, and);
        }
    }

    private static void EachOfMany<T>(Action<T> what, T with) => Each(_ => what(with));

    private static void EachOfMany<T, U>(Action<T, U> what, T with, U and) => Each(_ => what(with, and));

    /// True for one of them at least; the others are not asked any more then.
    public static bool Is(Func<bool> what) => IsMany ? One(what) != null : what();

    public static bool Is<T>(Func<T, bool> what, T with) => IsMany ? OneOfMany(what, with) != null : what(with);

    public static bool Is<T, U>(Func<T, U, bool> what, T with, U and) => IsMany ? OneOfMany(what, with, and) != null : what(with, and);

    /// The first one standing of whom this is true while he is Game.Link; null: nobody.
    public static LinkPlayer One(Func<bool> what)
    {
        bool found = false;
        for (int k = 0; k < Count; k++)
        {
            if (!IsMany)
            {
                return what() ? Game.Players.Current : null;
            }
            if (Stands(All[k]))
            {
                All[k].Do(_ => found = what());
                if (found)
                {
                    return All[k];
                }
            }
        }
        return null;
    }

    private static LinkPlayer OneOfMany<T>(Func<T, bool> what, T with) => One(() => what(with));

    private static LinkPlayer OneOfMany<T, U>(Func<T, U, bool> what, T with, U and) => One(() => what(with, and));

    /// He can be asked something: he is not played by the computer.
    public static bool IsGuest => !IsMany || !Game.Players.Current.IsComputer;

    /// True for everybody who stands.
    public static bool AllAre(Func<bool> what) => IsMany ? One(() => !what()) == null : what();

    /// Game.Link is the one standing nearest to this world place while this runs.
    public static void By(int worldX, int worldY, Action what)
    {
        if (IsMany)
        {
            As(Nearest(worldX, worldY), what);
        }
        else
        {
            what();
        }
    }

    /// Game.Link is this one while this runs.
    public static void As(LinkPlayer one, Action what)
    {
        if (!IsMany || one == null || one.IsCurrent)
        {
            what();
        }
        else
        {
            one.Do(_ => what());
        }
    }
}
