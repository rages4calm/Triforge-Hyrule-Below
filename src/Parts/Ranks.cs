using System.Collections.Concurrent;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Triforge.Api;

namespace HyruleBelow;

/// The online rankings: how far he came in a Tower of the day, how fast he was in a Boss rush, sent to the boards on
/// carl-prewitt.com/mods. With TowerPost the only place in this mod that goes on the Internet, and it is OFF until the player turns it on
/// (Options > Mods > Hyrule Below > Online rankings). What is sent stands in Message(), all of it: the name of the game file,
/// a random key made up for this alone, and the result. Nothing is read of the player or his computer, nothing is loaded and
/// run: of the answer only a ticket and two numbers are used.
///
/// A run gets a ticket when it begins, so that the server has seen how long it really took. Every message tells everything
/// again: one that is lost does no harm. The climb itself never waits for any of this and never changes by it.
///
/// A climb with a mod that may change the fights (Ranks.Mods.cs) is not ranked and nothing of it is sent, unless the player turns
/// "Show my mods" on, a switch of its own that is off: then the names of his mods go along, and it stands on the board with mods.
/// A climb with a mod that is not in the mod browser as it is here is on no board at all (Ranks.Files.cs).
internal sealed partial class Ranks : Part
{
#if LAB
    // (the tests have a server of their own, or none)
    private static string Address => Lab.Lab.Text("RANKS");
#else
    private const string Address = "https://carl-prewitt.com/mods/hyrule-below/rankings-api.php";
#endif
    private const string Setting = "onlineRankings", Hinted = "onlineRankings.hinted", Showing = "onlineRankings.mods";

    /// The climb's notes: the frame he won in; the frame he came to his highest floor in, and which one that was. Kept whether
    /// the rankings are on or not, so that a climb is the same either way.
    public const string WonAt = "rank.won";
    private const string At = "rank.at", High = "rank.high";

#if LAB
    private static readonly int Again = Lab.Lab.Number("RANKPAUSE", 60_000);
#else
    private const int Again = 60_000;   // milliseconds until the next message, or the next try
#endif

    /// What is kept on this PC, in the mod's folder beside the saves. (Not in the settings: those are part of a bug report.)
    private sealed class Book
    {
        public string Key { get; set; }
        public Dictionary<string, Entry> Runs { get; set; } = new();
    }

    private sealed class Entry
    {
        public string Ticket { get; set; }
        public DateTime Made { get; set; }
        public bool Done { get; set; }   // it is finished, or the server does not want it
    }

    private sealed record Answer(string Run, string Did, bool Tell, bool Arrived, string Ticket, string Why, int Rank, int Of);

    private static readonly ConcurrentQueue<Answer> s_answers = new();
    private static HttpClient s_client;
    private static Book s_book;
    private static bool s_on;
    private static bool s_show;   // his mods, too
    private static string s_status = "Nothing sent yet.";
    private static bool s_busy;
    private static long s_next;
    private static uint s_told;   // the climb (its number) he was told of that it is not ranked

    private (int Highest, int Losses, bool Won) _sent;   // of this climb, since the game was started
    private bool _new;                                   // it has just been begun: an older ticket of this file is of another run

    private static ModSettings Kept => Tower.Context.Settings;

#if LAB
    public override void Load() => (s_on, s_show) = (Kept.Get(Setting, false) || Lab.Lab.Has("RANKSON"), Lab.Lab.Has("RANKMODS"));
#else
    public override void Load() => (s_on, s_show) = (Kept.Get(Setting, false), Kept.Get(Showing, false));
#endif

    // ---- the menu

    public static ModMenu Menu() => new ModMenu("Online rankings", "Tower of the day and Boss rush")
        .Toggle("Online rankings", () => s_on, on =>
        {
            Kept.Set(Setting, s_on = on);
            s_next = 0;
        }, "On: your result goes to carl-prewitt.com/mods. For climbs you begin from now on.")
        .Toggle("Show my mods", () => s_show, on => Kept.Set(Showing, s_show = on),
            "On: the names and versions of the mods you play with are sent too and stand beside your result. Climbs with mods that may change the fights get a board of their own.", () => s_on)
        .Text(() =>
        {
            Tower.Part<Ranks>().TakeAll();   // (in the title's menu no climb runs that would do it)
            if (s_on && Why(Tower.Climb is { } climb && Ranked(climb) ? climb : null) is { } why)
            {
                var now = Tower.Climb is { } his && Ranked(his) ? his : null;
                return why + (Strange(now).Any() ? " Not ranked, nothing is sent. Install it again from Browse, or turn it off, and begin a new climb."
                    : s_show ? " Your climb goes on the board with mods. " + s_status : " Not ranked, nothing is sent. Show my mods puts it on the board with mods.");
            }
            return s_on || s_status.StartsWith("Delet") || s_status.StartsWith("Not del") ? s_status : "Off. Nothing is sent.";
        })
        .Text("Sent: your file's name, floor, time, falls, losses, level, foes, gifts, boss times, the mod's version and a random player number. With Show my mods also your mods. Nothing else.")
        .Text("The boards: carl-prewitt.com/mods, Hyrule Below, Online rankings.")
        .Button("Delete my results", Forget, "Takes everything of you off the boards, at once, with the towers you shared and your reviews, and turns this off.", () => !s_busy && Read().Key != null);

    private const string NotDeleted = "Not deleted: the server did not answer. Try again later.";

    private static void Forget()
    {
        Kept.Set(Setting, s_on = false);
        s_status = "Deleting ...";
        string key = Read().Key;
        s_busy = true;
        // (the towers he shared and his reviews first: the key belongs to both, and is thrown away only after the second)
        TowerPost.Forget(key, (_, why) =>
        {
            s_busy = false;
            if (why != null && TowerPost.IsThere)
            {
                s_status = NotDeleted;
                Tower.Say("RANKS: " + s_status);
                return;
            }
            Send(null, "forget", false, new() { ["do"] = "forget", ["key"] = key });
        });
    }

    // ---- the climb

    /// One that can be ranked: it is what it was made for, played by him, without help.
    private static bool Counts(Climb climb) => climb is { Helped: false } && !Game.Replay.IsPlaying && Ranked(climb) && BoardOf(climb) is var board && (board == Ordinary || board == WithMods && s_show);

    // a way to play that has a board
    private static bool Ranked(Climb climb) => Modes.Of(climb) is Mode.Day or Mode.Rush && !Companions.Had(climb);   // (with company it is another tower)

    // Another mod that may change the fights runs in this climb: it keeps that for good, whether the rankings are on or not.
    // (Not in a replay: it goes on with the notes it was recorded with, whatever runs here.)
    private void LookAtMods(Climb climb)
    {
        if (climb == null || !Ranked(climb) || Game.Replay.IsPlaying)
        {
            return;
        }
        if (Look(climb))
        {
            Tower.Say("RANKS: not for the ordinary board: " + Why(climb));
        }
        if (s_on && s_told != climb.Id && Tower.Here is { Number: > 0 } && BoardOf(climb) is var board && (board == NoBoard || board == WithMods && !s_show))
        {
            s_told = climb.Id;
            Tower.Announce(board == NoBoard ? "This climb is not for the world's board: a mod here is not as in the mod browser. Options, Mods, Hyrule Below says which."
                : "This climb is not for the world's board: another mod may be helping. Options, Mods, Hyrule Below says which.");
        }
    }

    private static string RunOf(Climb climb) => $"{climb.Id:x8}.{(int)Modes.Of(climb)}.{DayTower.Of(climb)}";

    private static bool HasWon(Climb climb) => Modes.Of(climb) == Mode.Rush ? BossRush.Beaten(climb).All(time => time > 0) : climb.Notes.ContainsKey(WonAt);

    public override void Begin(bool resumed) => (_sent, _new, s_next) = (default, !resumed, 0);

    public override void End()
    {
        // (he goes back to the title: what the last minute has brought)
        if (s_on && Counts(Tower.Climb) && New(Tower.Climb) is not News.None)
        {
            Tell(Tower.Climb, false);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        var climb = Tower.Climb;
        if (Modes.Of(climb) is not (Mode.Day or Mode.Rush))
        {
            return;
        }
        if (climb.Highest > climb.Notes.GetValueOrDefault(High))
        {
            (climb.Notes[High], climb.Notes[At]) = (climb.Highest, (int)climb.Frames);
        }
        if (!s_on && floor.Number > 0 && !climb.Helped && !Game.Replay.IsPlaying && !Spoiled(climb) && !Kept.Get(Hinted, false))
        {
            Kept.Set(Hinted, true);
            Tower.Announce("There is a board for the whole world. Options, Mods, Hyrule Below. Only if you like.");
        }
    }

    private enum News { None, Some, Big }

    // what the server does not know yet
    private News New(Climb climb)
    {
        bool won = HasWon(climb);
        return won && !_sent.Won || climb.Losses > _sent.Losses ? News.Big
            : climb.Highest > _sent.Highest ? climb.Highest / 10 > _sent.Highest / 10 ? News.Big : News.Some
            : News.None;
    }

    public override void Always()
    {
        Guard();
        TakeAll();
        LookAtMods(Tower.Climb);
        if (!s_on || s_busy || Tower.Here == null)
        {
            return;
        }
        if (Tower.Climb is { Helped: false } his && Ranked(his) && !Game.Replay.IsPlaying)
        {
            AskForMods(his);
        }
        if (s_busy || !Counts(Tower.Climb))
        {
            return;
        }
        long now = Environment.TickCount64;
        var climb = Tower.Climb;
        var entry = _new ? null : Read().Runs.GetValueOrDefault(RunOf(climb));
        if (entry == null)
        {
            if (now >= s_next)
            {
                Start(climb);
            }
        }
        else if (!entry.Done && New(climb) is var news && news != News.None && now >= s_next - (news == News.Big ? Again - Math.Min(Again, 3000) : 0))
        {
            Tell(climb, news == News.Big);
        }
    }

    private void Start(Climb climb)
    {
        bool rush = Modes.Of(climb) == Mode.Rush;
        s_next = Environment.TickCount64 + Again;
        if (climb.Highest > 9 && !rush || rush && (BossRush.Total(climb) > 0 || climb.Highest > BossRush.First))
        {
            s_status = "This climb was begun without the server. It is not ranked.";
            s_next = long.MaxValue;
            return;
        }
        Key();
        var message = Message(climb, "start");
        message["mode"] = rush ? "rush" : "day";
        message["day"] = DayTower.Of(climb);
        message["frames"] = rush ? 0 : climb.Frames;
        message["floor"] = rush ? 0 : climb.Highest;
        Send(RunOf(climb), "start", false, message);
    }

    private void Tell(Climb climb, bool tell)
    {
        var entry = Read().Runs.GetValueOrDefault(RunOf(climb));
        if (entry == null || entry.Done || s_busy)
        {
            return;
        }
        bool won = HasWon(climb);
        var message = Message(climb, "result");
        message["ticket"] = entry.Ticket;
        message["floor"] = climb.Highest;
        message["frames"] = won && climb.Notes.TryGetValue(WonAt, out int at) ? at : climb.Frames;
        message["at"] = climb.Notes.GetValueOrDefault(At);
        message["won"] = won;
        message["falls"] = climb.Falls;
        message["losses"] = climb.Losses;
        message["level"] = climb.Level;
        message["foes"] = climb.Foes;
        message["gifts"] = climb.Gifts.Take(120).ToArray();
        message["splits"] = BossRush.Beaten(climb);
        if (s_show)
        {
            message["mods"] = ModsOf(climb);
        }
        s_next = Environment.TickCount64 + Again;
        _sent = (climb.Highest, climb.Losses, won);
        Send(RunOf(climb), "result", tell, message);
    }

    /// His random number, made up when it is needed for the first time. (For TowerPost, too.)
    public static string Key()
    {
        var book = Read();
        if (book.Key == null)
        {
            book.Key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            Write();
        }
        return book.Key;
    }

    // what every message has
    private static Dictionary<string, object> Message(Climb climb, string what) => new()
    {
        ["do"] = what, ["key"] = Read().Key, ["name"] = climb.Name, ["version"] = Version,
    };

    public static readonly string Version = new HyruleBelowMod().Version.ToString(3);

    // ---- the answers, in the game's own time

    private void TakeAll()
    {
        TowerPost.Take();
        while (s_answers.TryDequeue(out var answer))
        {
            Take(answer);
        }
    }

    private void Take(Answer answer)
    {
        s_busy = false;
        var book = Read();
        if (answer.Did == "forget")
        {
            if (answer.Why == null && answer.Arrived)
            {
                (book.Key, book.Runs) = (null, new());
                Write();
            }
            s_status = answer.Why == null && answer.Arrived ? "Deleted." : NotDeleted;
            if (!s_on)
            {
                Tower.Say("RANKS: " + s_status);
            }
            return;
        }
        if (answer.Did == "mods")
        {
            s_status = answer.Arrived ? "Your mods are looked at." : "No connection. It tries again.";
            Tower.Say($"RANKS: mods: {s_status}");
            return;
        }
        bool his = Tower.Climb is { } climb && RunOf(climb) == answer.Run;
        if (his && answer.Did == "start" && answer.Arrived)
        {
            _new = false;
        }
        if (!answer.Arrived)
        {
            s_status = "No connection. It tries again.";
            if (his && answer.Did == "result")
            {
                _sent = default;   // (all of it once more)
            }
        }
        else if (answer.Why != null)
        {
            // (it says no to this run: asked again it would say the same)
            s_status = "Not ranked: " + answer.Why + ".";
            book.Runs[answer.Run] = new Entry { Ticket = book.Runs.GetValueOrDefault(answer.Run)?.Ticket, Made = DateTime.UtcNow, Done = true };
            Write();
        }
        else if (answer.Did == "start")
        {
            s_status = "This climb is ranked.";
            foreach (string old in book.Runs.Where(r => r.Value.Made < DateTime.UtcNow.AddDays(-14)).Select(r => r.Key).ToList())
            {
                book.Runs.Remove(old);
            }
            book.Runs[answer.Run] = new Entry { Ticket = answer.Ticket, Made = DateTime.UtcNow };
            Write();
            s_next = 0;
        }
        else
        {
            s_status = answer.Rank > 0 ? $"Place {answer.Rank} of {answer.Of}{(his && Spoiled(Tower.Climb) ? " with mods" : "")}." : "Sent. The board shows whoever has beaten all ten.";
            if (his && _sent.Won)
            {
                book.Runs[answer.Run].Done = true;
                Write();
            }
            if (his && answer.Tell && answer.Rank > 0)
            {
                Tower.Announce(answer.Rank == 1 ? $"Online: first of {answer.Of}. The others can see you from down there." : $"Online: place {answer.Rank} of {answer.Of}. Somebody up there is looking down.");
            }
        }
        Tower.Say($"RANKS: {answer.Did}: {s_status}");
    }

    // ---- the line. One message at a time; everything here runs beside the game.

    private static void Send(string run, string what, bool tell, Dictionary<string, object> message)
    {
        if (string.IsNullOrEmpty(Address))
        {
            return;
        }
        s_busy = true;
        Task.Run(async () =>
        {
            Answer answer;
            try
            {
                s_client ??= new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 65536 };
                using var body = new StringContent(JsonSerializer.Serialize(message), Encoding.UTF8, "application/json");
                using var reply = await s_client.PostAsync(Address, body);
                answer = Understood(run, what, tell, (int)reply.StatusCode, await reply.Content.ReadAsStringAsync());
            }
            catch (Exception)
            {
                answer = new(run, what, tell, false, null, null, 0, 0);
            }
            s_answers.Enqueue(answer);
        });
    }

    // Only 200 and 422 are answers of the rankings; anything else is a server in trouble, and it is tried again.
    private static Answer Understood(string run, string what, bool tell, int code, string text)
    {
        var nothing = new Answer(run, what, tell, false, null, null, 0, 0);
        if (code is not (200 or 422))
        {
            return nothing;
        }
        using var json = JsonDocument.Parse(text);
        var root = json.RootElement;
        if (code == 422)
        {
            return nothing with { Arrived = true, Why = root.GetProperty("why").GetString() switch
            {
                "day" => "this PC's date is not today's",
                "closed" => "that day's board is closed", "old" => "this version of Hyrule Below is too old, please update it",
                "banned" => "this player is not on the boards any more",
                "mod" => "one of your mods is not in the mod browser",
                _ => "the server did not take it",
            } };
        }
        if (what == "mods")
        {
            s_known = List(root) ?? s_known;
            return nothing with { Arrived = s_known != null };
        }
        string ticket = root.TryGetProperty("ticket", out var t) ? t.GetString() : null;
        if (what == "start" && (ticket is not { Length: 64 } || !ticket.All(char.IsAsciiHexDigitLower)))
        {
            return nothing;
        }
        return nothing with { Arrived = true, Ticket = ticket, Rank = Number(root, "rank"), Of = Number(root, "of") };
    }

    private static int Number(JsonElement root, string name) => root.TryGetProperty(name, out var n) && n.TryGetInt32(out int value) ? Math.Clamp(value, 0, 9_999_999) : 0;

    // ---- his key and the tickets

    private static string Place => Path.Combine(Path.GetDirectoryName(GameReplay.Folder), "mods", "HyruleBelow", "rankings.json");

    private static Book Read()
    {
        if (s_book != null)
        {
            return s_book;
        }
        try
        {
            s_book = File.Exists(Place) ? JsonSerializer.Deserialize<Book>(File.ReadAllText(Place)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Tower.Say("RANKS: rankings.json cannot be read: " + e.Message);
        }
        s_book ??= new Book();
        s_book.Runs ??= new();
        return s_book;
    }

    private static void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Place));
            File.WriteAllText(Place + ".new", JsonSerializer.Serialize(s_book));
            File.Move(Place + ".new", Place, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("RANKS: rankings.json cannot be written: " + e.Message);
        }
    }
}
