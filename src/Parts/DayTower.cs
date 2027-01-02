using System.Globalization;
using Triforge.Api;

namespace HyruleBelow;

/// The tower of the day: whoever begins one on the same day climbs the same tower, wherever he lives. The day is the one in
/// Greenwich (UTC), read once when the climb is made and kept in it; no floor ever asks what day it is. What lies about,
/// what is sold and which gifts are offered is the same for everybody too: nothing of it looks at the name, at what other
/// climbs have left behind, or at what he has taken so far. (The hands decide the rest: foes move by chance.)
/// Best floor, best day and the days in a row are kept in the settings, never from a climb with help or a replay.
internal sealed class DayTower : Part
{
    public override bool OnlyInHundred => true;

    private const string Note = "day", Played = "day.played", Won = "day.won";                // of the climb
    private const string Last = "day.last", Floor_ = "day.floor", Best = "day.best", BestDay = "day.bestday", Row = "day.row";   // settings
    private const string Bought = "day.cards", Drops = "day.drops";                          // of the climb, of a floor

    private const int Slides = 20, Stays = 660, AfterTheEnd = 270;

    private static readonly CultureInfo s_plain = CultureInfo.InvariantCulture;

    private static ModSettings Kept => Tower.Now.Context.Settings;

    // ---- the day

    /// Today in Greenwich as a number: 20261229.
    public static int Today
    {
        get
        {
            var now = DateTime.UtcNow;
            return now.Year * 10000 + now.Month * 100 + now.Day;
        }
    }

    /// The seed of a day's tower. NEVER change this line (nor Rng.SeedOf): two players with different versions of the mod would
    /// climb different towers on the same day. The words are longer than a file's name can be, so no name makes this tower.
    public static ulong SeedOf(int day) => Rng.SeedOf("TOWER OF THE DAY " + day.ToString(s_plain));

    /// A new climb becomes this day's.
    public static void Prepare(Climb climb, int day)
    {
        climb.Notes[Note] = day;
        climb.Seed = SeedOf(day);
    }

    /// The day this climb belongs to; 0: it is no tower of the day.
    public static int Of(Climb climb) => climb != null && Modes.Of(climb) == Mode.Day ? climb.Notes.GetValueOrDefault(Note) : 0;

    /// The climb that runs is one: everybody finds the same.
    public static bool Is => Of(Tower.Now.Climb) > 0;

    private static DateTime Date(int day) => DateTime.TryParseExact(day.ToString(s_plain), "yyyyMMdd", s_plain, DateTimeStyles.None, out var date) ? date : DateTime.UnixEpoch;

    /// "29 December"
    public static string Long(int day) => Date(day).ToString("d MMMM", s_plain);

    /// "29 Dec"
    public static string Short(int day) => Date(day).ToString("d MMM", s_plain);

    // ---- the same for everybody

    // One find for each great chest and each drop chest, from below to above, as if every one before it had been opened. So a
    // chest somebody walks past changes nothing further up.
    private static List<(int Floor, Treasures.Find What)> s_finds;
    private static (ulong Seed, int Block) s_findsOf;

    // (only up to this block: where a drop chest lies takes a moment to work out)
    private static List<(int Floor, Treasures.Find What)> Finds(int most)
    {
        var tower = Tower.Now;
        if (s_finds != null && s_findsOf == (tower.Climb.Seed, most))
        {
            return s_finds;
        }
        var finds = new List<(int, Treasures.Find)>();
        var left = Treasures.All.ToList();
        for (int k = 0; k < 2 * (most + 1); k++)
        {
            int block = k / 2, floor = k % 2 == 0 ? block * 10 + 4 : tower.DropOf(block).Low;
            // (the red coat comes after the blue one, silver arrows after the bow)
            var can = left.Where(find => find.From <= block && !(find.Name == "RED MAIL" && left.Exists(f => f.Name == "BLUE MAIL")) && !(find.Name == "SILVER ARROWS" && left.Exists(f => f.Name == "BOW"))).ToList();
            if (floor == 0 || can.Count == 0)
            {
                continue;
            }
            int oldest = can[0].From;
            can.RemoveAll(find => find.From > oldest + 1);
            var what = new Rng(tower.Climb.Seed, k, Rng.Purpose("day find")).Of(can);
            left.Remove(what);
            finds.Add((floor, what));
        }
        (s_finds, s_findsOf) = (finds, (tower.Climb.Seed, most));
        return finds;
    }

    /// What this floor's great or drop chest holds; null: only money, or he has it already.
    public static Treasures.Find FindOn(Floor floor) => Finds(floor.Block).Find(f => f.Floor == floor.Number).What is { } what && !what.Has() ? what : null;

    /// The blue treasure of a chest (24, 44, 64, 84): each floor its own, whatever he has at home.
    public static T Turn<T>(Floor floor, IReadOnlyList<T> all)
    {
        var left = all.ToList();
        var chance = new Rng(Tower.Climb.Seed, 0, Rng.Purpose("day blue"));
        for (int k = 24; k < floor.Number; k += 20)
        {
            left.Remove(chance.Of(left));
        }
        return chance.Of(left);
    }

    /// The seller has things for a bow in every garden above the chest with the bow.
    public static bool SellsArrows(Floor floor) => Finds(floor.Block).Exists(f => f.Floor <= floor.Number && f.What.Name == "BOW");

    /// What a beaten foe may drop, 0 to 99 for the heart and for the rest: the first one he beats on this floor gives the same
    /// as anybody's first one, and so on.
    public static (int Heart, int Other) Drop(Floor floor)
    {
        var notes = floor.Record.Notes;
        int n = notes[Drops] = notes.GetValueOrDefault(Drops) + 1;
        var chance = floor.Random("day drop " + n);
        return (chance.Below(100), chance.Below(100));
    }

    /// The three gifts of this floor (or the next three he has paid for): not chosen by what he has, only one he has three
    /// times makes room for another.
    public static List<Gifts.Card> Cards(Floor floor, bool bought, IReadOnlyList<Gifts.Card> all, Func<string, int> count)
    {
        var chance = floor.Random("gifts");
        if (bought)
        {
            // (he may choose it on another floor than he paid: it is his n-th, wherever)
            chance = new Rng(Tower.Climb.Seed, 0, Rng.Purpose("day bought " + Tower.Climb.Notes.GetValueOrDefault(Bought)));
        }
        var left = all.Where(card => PerkCards.Comes(card.Id)).ToList();
        var cards = new List<Gifts.Card>();
        while (cards.Count < 3 && left.Count > 0)
        {
            var card = chance.Of(left);
            left.Remove(card);
            if (count(card.Id) < Gifts.Most)
            {
                cards.Add(card);
            }
        }
        return cards;
    }

    /// He has taken one he paid for: the next three are others.
    public static void Took(bool bought)
    {
        if (bought && Is)
        {
            Tower.Climb.Notes[Bought] = Tower.Climb.Notes.GetValueOrDefault(Bought) + 1;
        }
    }

    // ---- what is kept

    /// The best floor on this day; 0: none.
    public static int BestOn(int day) => Kept.Get(Last, 0) == day ? Kept.Get(Floor_, 0) : 0;

    /// The best floor of all days, and the day.
    public static (int Floor, int Day) BestEver => (Kept.Get(Best, 0), Kept.Get(BestDay, 0));

    /// So many days in a row he has begun one, the last of them this day or the day before.
    public static int InARow(int day)
    {
        int last = Kept.Get(Last, 0);
        return last != 0 && (last == day || Follows(last, day)) ? Kept.Get(Row, 0) : 0;
    }

    private static bool Follows(int day, int next) => Date(day).AddDays(1) == Date(next);

    /// One line for the question at a new file.
    public static string Asked(int day)
    {
        int today = BestOn(day), row = InARow(day);
        var (best, bestDay) = BestEver;
        string days = row > 1 ? $", {row} days in a row" : "";
        return best == 0 ? "Everybody gets this one today"
            : today > 0 ? today >= best ? $"Today floor {today}, your best{days}" : $"Today floor {today}, best {best}{days}"
            : $"Best: floor {best}, {Short(bestDay)}{days}";
    }

    public override void Begin(bool resumed) => (_slip, _age, _wait) = (null, 0, 0);
    public override void End() => (_slip, _age, _wait) = (null, 0, 0);

    public override void Arrive(Floor floor, Way way)
    {
        var climb = Tower.Climb;
        int day = Of(climb);
        if (day == 0)
        {
            return;
        }
        if (floor.Number > 0)
        {
            bool first = climb.Notes.TryAdd(Played, 1);
            if (!Game.Replay.IsPlaying)
            {
                Keep(climb, day, first);
            }
        }
        else if (climb.Notes.GetValueOrDefault(Won) > 0 && climb.Notes.TryAdd(Won + ".told", 1))
        {
            _wait = AfterTheEnd;   // (first the end itself)
        }
    }

    private static void Keep(Climb climb, int day, bool first)
    {
        int last = Kept.Get(Last, 0);
        // (a last day that is still to come was a wrong clock: today counts again)
        if (first && day != last && (day > last || day >= Today))
        {
            Kept.Set(Row, last != 0 && Follows(last, day) ? Kept.Get(Row, 0) + 1 : 1);
            Kept.Set(Last, day);
            Kept.Set(Floor_, 0);
        }
        if (climb.Helped)
        {
            return;
        }
        if (Kept.Get(Last, 0) == day && climb.Highest > Kept.Get(Floor_, 0))
        {
            Kept.Set(Floor_, climb.Highest);
        }
        if (climb.Highest > Kept.Get(Best, 0))
        {
            Kept.Set(Best, climb.Highest);
            Kept.Set(BestDay, day);
        }
    }

    // ---- his result, to be written down by hand

    private ModImage _slip;
    private int _age, _wait;

    /// "Tower of 29 Dec: floor 43," and "2 falls, 1 h 12 min": together one line for his friends.
    public static (string, string) Result(Climb climb)
    {
        int won = climb.Notes.GetValueOrDefault(Won);
        long minutes = won > 0 ? won : climb.Frames / 3600;
        string time = minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60} min";
        string falls = climb.Falls == 1 ? "1 fall" : $"{climb.Falls} falls";
        string losses = climb.Losses == 0 ? "" : climb.Losses == 1 ? ", lost once" : $", lost {climb.Losses} times";
        return ($"Tower of {Short(Of(climb))}: {(won > 0 ? "to the top" : "floor " + climb.Highest)},", $"{falls}{losses}, {time}{(climb.Helped ? ", with help" : "")}{(Ranks.HadHelp(climb) ? ", with mods" : "")}");
    }

    /// He is out of hearts and has landed: how far he came.
    public void Lost()
    {
        if (Is)
        {
            _wait = 40;
        }
    }

    /// The tower is won. (The clock of the result stops here.)
    public static void Finished(Climb climb)
    {
        if (Of(climb) > 0)
        {
            climb.Notes.TryAdd(Won, Math.Max(1, (int)(climb.Frames / 3600)));
            climb.Notes.TryAdd(Ranks.WonAt, (int)climb.Frames);
        }
    }

    // in from the right, over the voice's place, and out again
    public override void Always()
    {
        if (Tower.Here == null || Tower.Riding || !Tower.Playing || Quiet.IsBusy())
        {
            return;
        }
        if (_wait > 0 && --_wait == 0)
        {
            var (first, second) = Result(Tower.Climb);
            Tower.Say($"RESULT: {first} {second}");
            (_slip, _age) = (Slip(first, second), 0);
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
        }
        if (_slip == null)
        {
            return;
        }
        if (++_age > Stays)
        {
            _slip = null;
            return;
        }
        float part = Math.Min(1, Math.Min(_age, Stays - _age) / (float)Slides), away = (1 - part) * (1 - part);
        int x = Machine.KeepIn(int.MaxValue / 2, _slip.Width) + (int)(away * (_slip.Width + 12));
        Game.Graphics.DrawWorldInFront(_slip, 0, x, Game.Camera.Y + 92, 3);
    }

    // a ticket of thick paper with a torn edge at the left
    private static ModImage Slip(string first, string second)
    {
        const uint line = 0xff302028, paper = 0xffd8ecf4, edge = 0xff98b8d0, ink = 0xff483038, red = 0xff3038b8;
        ModImage[] rows = [Ink(first, red), Ink(second, ink)];
        int w = rows.Max(r => r.Width) + 34, h = 44;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % w, y = i / w, torn = 1 + Math.Abs(y % 6 - 3);
            bool rim = x == torn || x == w - 1 || y == 0 || y == h - 1;
            px[i] = x < torn ? 0 : rim ? line : y == 1 || y == h - 2 || x == w - 2 ? edge : paper;
        }
        Pixels.Lay(px, w, ModeArt.Picture(Mode.Day), 10, 8);
        Pixels.Lay(px, w, rows[0], 26, 6);
        Pixels.Lay(px, w, rows[1], 26, 22);
        return new ModImage(w, h, px);
    }

    private static ModImage Ink(string text, uint color)
    {
        var words = Letters.Picture(text, 0xffffffff);
        return new ModImage(words.Width, words.Height, words.GetPixels().Select(c => c == 0xffffffff ? color : 0).ToArray());
    }
}
