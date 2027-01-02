using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace HyruleBelow;

/// The short codes: seven letters for a tower somebody built, so that a friend can type them in. With Ranks the only place in this
/// mod that goes on the Internet, and it does so only at the moment the player presses a button that says so: no switch, no
/// message by itself, nothing in the background. What is sent stands in the five calls below, all of it; the player's key is the
/// random one of the rankings. Of an answer only the tower is used, and Blueprint.Code.cs reads that as it reads any text.
///
/// The long code on the clipboard does without all of this.
internal static class TowerPost
{
#if LAB
    private static string Address => Lab.Lab.Text("TOWERS");
#else
    private const string Address = "https://carl-prewitt.com/mods/hyrule-below/towers-api.php";
#endif

    /// The letters of a short code. No vowels: no words.
    public const string Letters = "BCDFGHJKLMNPQRSTVWXZ";
    public const int Length = 7;

    /// What those who climbed it and told it say: how many, how many got to the top, their falls, their stars (ten times the average).
    public readonly record struct Word(int Climbs, int Won, int Falls, int Stars);

    public sealed record Found(string Id, string Code, string Name, string Author, int Floors, Word Word);

    public sealed record Mine(string Id, string Name, int Floors, int Fetched, Word Word);

    private static readonly ConcurrentQueue<Action> s_answers = new();
    private static HttpClient s_client;

    /// There is a post office (a lab build has one only when it is told where).
    public static bool IsThere => !string.IsNullOrEmpty(Address);

    /// A letter is on its way.
    public static bool IsBusy { get; private set; }

    /// Gives the answers out, in the game's own time. Whoever waits for one calls it each frame.
    public static void Take()
    {
        while (s_answers.TryDequeue(out var answer))
        {
            IsBusy = false;
            answer();
        }
    }

    /// Seven letters for this tower. done: the letters, or why not.
    public static void Share(string code, string name, string author, int floors, Action<string, string> done) =>
        Send(new() { ["do"] = "share", ["key"] = Ranks.Key(), ["code"] = code, ["name"] = name, ["author"] = author, ["floors"] = floors, ["version"] = Ranks.Version },
            root => Id(root), done);

    /// The tower of seven letters. Nothing is sent but these.
    public static void Fetch(string id, Action<Found, string> done) =>
        Send(new() { ["do"] = "fetch", ["id"] = id },
            root => new Found(Id(root), Text(root, "code", 9000), Text(root, "name", 90), Text(root, "author", 60), Number(root, "floors"), WordOf(root)), done);

    /// His review for whoever built it.
    public static void Tell(string id, int floor, int falls, int stars, bool won, Action<Word?, string> done) =>
        Send(new() { ["do"] = "told", ["key"] = Ranks.Key(), ["id"] = id, ["floor"] = floor, ["falls"] = falls, ["stars"] = stars, ["won"] = won },
            root => (Word?)WordOf(root), done);

    /// What became of the towers he shared.
    public static void Ask(Action<Mine[], string> done) =>
        Send(new() { ["do"] = "mine", ["key"] = Ranks.Key() },
            root => root.GetProperty("towers").EnumerateArray().Take(40).Select(t => new Mine(Id(t), Text(t, "name", 90), Number(t, "floors"), Number(t, "fetched"), WordOf(t))).ToArray(), done);

    /// Takes all his towers and reviews away.
    public static void Forget(string key, Action<string, string> done) =>
        Send(new() { ["do"] = "forget", ["key"] = key }, _ => "", done);

    /// Seven letters as somebody may have typed them; null: these are none.
    public static string Tidy(string text)
    {
        string plain = new((text ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').Take(40).Select(char.ToUpperInvariant).ToArray());
        return plain.Length == Length && plain.All(Letters.Contains) ? plain : null;
    }

    private static void Send<T>(Dictionary<string, object> message, Func<JsonElement, T> understood, Action<T, string> done)
    {
        if (IsBusy || string.IsNullOrEmpty(Address))
        {
            done(default, IsBusy ? "One letter at a time." : "There is no post office here.");
            return;
        }
        IsBusy = true;
        string text = JsonSerializer.Serialize(message);
        Task.Run(async () =>
        {
            T answer = default;
            string why = null;
            try
            {
                s_client ??= new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 65536 };
                using var body = new StringContent(text, Encoding.UTF8, "application/json");
                using var reply = await s_client.PostAsync(Address, body);
                using var json = JsonDocument.Parse(await reply.Content.ReadAsStringAsync());
                if (reply.IsSuccessStatusCode)
                {
                    answer = understood(json.RootElement);
                }
                else
                {
                    why = json.RootElement.GetProperty("why").GetString() switch
                    {
                        "unknown" or "code" => "No tower has these letters.",
                        "slow down" => "Too many letters. Try again in an hour.",
                        "many" => "You have shared forty towers. That is a town.",
                        "banned" => "The post office does not know you any more.",
                        "closed" => "The post office is closed just now.",
                        _ => "The post office did not take it.",
                    };
                }
            }
            catch (Exception)
            {
                (answer, why) = (default, "No answer. Is this PC on the Internet?");
            }
            s_answers.Enqueue(() => done(answer, why));
        });
    }

    private static string Id(JsonElement root) => Tidy(root.GetProperty("id").GetString()) ?? throw new JsonException();

    private static string Text(JsonElement root, string name, int most) => root.GetProperty(name).GetString() is { } text && text.Length <= most ? text : throw new JsonException();

    private static int Number(JsonElement root, string name) => root.TryGetProperty(name, out var n) && n.TryGetInt32(out int value) ? Math.Clamp(value, 0, 9_999_999) : 0;

    private static Word WordOf(JsonElement root) => new(Number(root, "climbs"), Number(root, "won"), Number(root, "falls"), Number(root, "stars"));
}
