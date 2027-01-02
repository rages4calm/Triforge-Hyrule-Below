using System.Text.RegularExpressions;
using Triforge.Api;

namespace HyruleBelow;

/// Which music each place in the tower has, as the player likes it (SoundtrackPage), and all there is to choose from. Only
/// what is heard: it is kept in the mod's settings and no floor ever asks for it.
///
/// A choice is a short text: "" as it comes, "tune:16" one of the game's, "song:disco" one of ours, "pack:12" a recording of
/// the player's active music pack by its number, "file:Folder/name-12.pcm" a file of the player's own, from the Music folder.
internal static class Soundtrack
{
    public sealed record Place(string Id, string Name, string Looks);
    public sealed record Track(string Choice, string Title);
    public sealed record Source(string Name, List<Track> Tracks);

    /// Where the player puts music of his own: every folder in it is a pack.
    public const string Folder = "Music";

    private static readonly string[] s_formats = [".pcm", ".ogg", ".mp3", ".wav"];   // (what the game can loop)
    private const int LongEnough = 30;   // seconds: shorter ones are fanfares, no mix wants them

    private static readonly string[] s_looks =
    [
        "Yellow stone", "Green stone", "Red and teal", "Blue carpets", "Brown wood", "Grey stone", "Dark slate", "The ice", "Rusty halls", "The last ten",
    ];

    // our own songs by name; one that is missing here goes by its file's name
    private static readonly Dictionary<string, (string Title, double Again)> s_songs = new()
    {
        ["hold"] = ("Please Hold", 0), ["hold_late"] = ("Still Holding", 0), ["tidy"] = ("Housework", 0), ["tidy_bag"] = ("Bag Change", 1.5), ["hen"] = ("Mother Cluck", 0),
        ["hen_bare"] = ("Cluck, Undressed", 0), ["disco"] = ("Saturday Knight", 0), ["audit"] = ("The Audit", 0), ["audit_fat"] = ("The Audit, Well Fed", 0), ["dud"] = ("Side B", 0),
    };

    private static readonly (MusicTrack Tune, string Title)[] s_tunes =
    [
        (MusicTrack.HyruleCastle, "Hyrule Castle"), (MusicTrack.LightWorldDungeon, "Light dungeon"), (MusicTrack.DarkWorldDungeon, "Dark dungeon"), (MusicTrack.Cave, "Cave"),
        (MusicTrack.Sanctuary, "Sanctuary"), (MusicTrack.SecretWay, "Secret way"), (MusicTrack.ZeldaRescue, "Zelda's escape"), (MusicTrack.Boss, "Boss"),
        (MusicTrack.GanonFight, "Ganon"), (MusicTrack.GanonsMessage, "Ganon speaks"), (MusicTrack.FairyFountain, "Fairy fountain"), (MusicTrack.FortuneTeller, "Fortune teller"),
        (MusicTrack.CrystalMaiden, "Crystal maiden"), (MusicTrack.Pyramid, "Pyramid"), (MusicTrack.LightWorld, "Light World"), (MusicTrack.DarkWorld, "Dark World"),
        (MusicTrack.DeathMountain, "Death Mountain"), (MusicTrack.LostWoods, "Lost Woods"), (MusicTrack.Kakariko, "Kakariko"), (MusicTrack.RainyNight, "Rainy night"),
        (MusicTrack.Soldiers, "Soldiers"), (MusicTrack.Shop, "Shop"), (MusicTrack.Bunny, "Bunny"), (MusicTrack.Prologue, "Prologue"), (MusicTrack.FileSelect, "File select"),
        (MusicTrack.Credits, "Credits"),
    ];

    private static ModContext s_context;
    private static readonly Dictionary<string, string> s_chosen = new();
    private static readonly HashSet<string> s_silent = new();   // what gave no sound ("tune:16" is the tune as it comes from his pack): passed over, until it is looked at again

    public static List<Place> Places { get; private set; } = [];

    /// How loud the player's own files are, in percent.
    public static int Volume { get; private set; } = 100;

    /// Beside his saves: an update of the mod, or taking it out, leaves his music alone.
    public static string Home => Path.Combine(HyruleBelow.Files.Folder, Folder);

    public static void Load(ModContext context)
    {
        s_context = context;
        Places = [.. s_looks.Select((look, k) => new Place("block" + k, $"Floors {k * 10 + 1}-{k * 10 + 10}", look)),
            new("garden", "Gardens", "A rest"), new("captain", "Captains", "Every fifth floor"), new("boss", "Big bosses", "The game's own"), new("roof", "The roof", "The last fight"),
            .. Boss.OurOwn.Select(fight => new Place(IdOf(fight), fight.Name, "Floor " + fight.Floors[0]))];
        foreach (var place in Places)
        {
            s_chosen[place.Id] = context.Settings.Get("music." + place.Id, "");
        }
        Volume = Math.Clamp(context.Settings.Get("music.volume", 100), 10, 100);
        try
        {
            Directory.CreateDirectory(Home);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("no Music folder: " + e.Message);   // (then there is nothing of his own to choose, and that is all)
        }
    }

    public static string IdOf(OwnFight fight) => "own." + fight.GetType().Name;

    /// What was chosen for this place; "": as it comes.
    public static string For(string place) => s_chosen.GetValueOrDefault(place, "");

    public static void Choose(string place, string choice)
    {
        s_chosen[place] = choice;
        if (Game.Replay.IsPlaying)
        {
            return;
        }
        if (choice == "")
        {
            s_context.Settings.Remove("music." + place);
        }
        else
        {
            s_context.Settings.Set("music." + place, choice);
        }
    }

    public static void SetVolume(int percent)
    {
        Volume = percent;
        if (!Game.Replay.IsPlaying)
        {
            s_context.Settings.Set("music.volume", percent);
        }
    }

    public static void AllAsTheyCome() => Places.ForEach(place => Choose(place.Id, ""));

    /// A mix of everything, dealt once and then kept: his own files where he has enough of them, else the game's tunes and ours.
    public static void Shuffle()
    {
        var own = Files().SelectMany(source => source.Tracks).Where(track => Lasts(PathOf(track.Choice)) >= LongEnough).Select(track => track.Choice).ToList();
        var pool = own.Count >= 5 ? own : [.. own, .. Songs().Tracks.Select(t => t.Choice).Where(choice => choice != Jukebox.Dud), .. s_tunes.Select(t => "tune:" + (int)t.Tune)];
        var hand = new Queue<string>();
        foreach (var place in Places)
        {
            if (hand.Count == 0)
            {
                hand = new(pool.OrderBy(_ => Random.Shared.Next()));   // (chance: it is only a setting)
            }
            Choose(place.Id, hand.Dequeue());
        }
    }

    // ---- all there is

    public static List<Source> Sources()
    {
        var all = new List<Source> { new("The game", [.. s_tunes.Select(t => new Track("tune:" + (int)t.Tune, t.Title))]), Songs() };
        var numbers = Enumerable.Range(1, 254).Where(Game.Sound.HasRecording).Select(n => new Track("pack:" + n, "Recording " + n)).ToList();
        if (numbers.Count > 0)
        {
            all.Add(new("Your music pack", numbers));
        }
        all.AddRange(Files());
        return all;
    }

    public static Source Songs()
    {
        var files = Directory.GetFiles(s_context.PathOf("Content/Music"), "*.ogg").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);
        return new("The tower's", [.. files.Select(name => new Track("song:" + name, TitleOf("song:" + name)))]);
    }

    /// The player's own: one source for each folder, and one for what lies loose.
    public static List<Source> Files()
    {
        var all = new List<Source>();
        try
        {
            if (!Directory.Exists(Home))
            {
                return all;
            }
            foreach (string folder in Directory.GetDirectories(Home).Order(StringComparer.OrdinalIgnoreCase).Prepend(Home))
            {
                var tracks = Directory.EnumerateFiles(folder, "*", folder == Home ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories)
                    .Where(file => s_formats.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .Select(file => "file:" + Path.GetRelativePath(Home, file).Replace('\\', '/'))
                    .OrderBy(choice => Parts(choice).Name, StringComparer.OrdinalIgnoreCase).ThenBy(choice => Parts(choice).Number)
                    .Select(choice => new Track(choice, TitleOf(choice))).ToList();
                if (tracks.Count > 0)
                {
                    all.Add(new(folder == Home ? "Your files" : Path.GetFileName(folder), tracks));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("the Music folder cannot be read: " + e.Message);
        }
        return all;
    }

    // "name-12" is the twelfth of a pack: its name and its number
    private static (string Name, int Number) Parts(string choice)
    {
        string name = Path.GetFileNameWithoutExtension(choice[5..]);
        var match = Regex.Match(name, @"^(.*?)[-_ ]*(\d{1,4})$");
        return match.Success ? (match.Groups[1].Value, int.Parse(match.Groups[2].Value)) : (name, 0);
    }

    public static string TitleOf(string choice)
    {
        int colon = choice.IndexOf(':');
        string what = choice[(colon + 1)..];
        switch (colon < 0 ? "" : choice[..colon])
        {
            case "tune":
                return Array.Find(s_tunes, t => ((int)t.Tune).ToString() == what).Title ?? "Tune " + what;
            case "song":
                return s_songs.TryGetValue(what, out var song) ? song.Title : char.ToUpperInvariant(what[0]) + what[1..].Replace('_', ' ');
            case "pack":
                return "Recording " + what;
            case "file":
                var (name, number) = Parts(choice);
                return $"{name.Replace('_', ' ')} {(number > 0 ? number.ToString() : "")}".Trim();
            default:
                return "As it comes";
        }
    }

    // ---- playing one

    public static MusicTrack? TuneOf(string choice) => Number(choice, "tune:") is { } tune ? (MusicTrack)tune : null;

    public static int? RecordingOf(string choice) => Number(choice, "pack:");

    private static int? Number(string choice, string kind) => choice != null && choice.StartsWith(kind, StringComparison.Ordinal) && int.TryParse(choice.AsSpan(kind.Length), out int number) ? number : null;

    public static bool IsHis(string choice) => choice.StartsWith("file:", StringComparison.Ordinal);

    /// The file to play for it; null: it is none, or not there any more, or no music.
    public static string PathOf(string choice)
    {
        string path = choice.StartsWith("song:", StringComparison.Ordinal) ? s_context.PathOf($"Content/Music/{choice[5..]}.ogg") : IsHis(choice) ? Path.Combine(Home, choice[5..]) : null;
        return path != null && !IsSilent(choice) && IsMusic(path) ? path : null;
    }

    /// Where it begins again, in seconds; null: as the file says.
    public static double? AgainOf(string choice) => choice.StartsWith("song:", StringComparison.Ordinal) ? s_songs.GetValueOrDefault(choice[5..]).Again : null;

    public static void GaveNoSound(string choice) => s_silent.Add(choice);

    public static bool IsSilent(string choice) => s_silent.Contains(choice);

    /// It was not its fault: nothing at all could be heard.
    public static void Forgive(string choice) => s_silent.Remove(choice);

    /// The files may be others by now.
    public static void LookAgain() => s_silent.Clear();

    // The game takes any file by its ending and would play one it cannot read as silence. The first bytes tell.
    private static bool IsMusic(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            Span<byte> head = stackalloc byte[64];
            head.Clear();
            if (file.ReadAtLeast(head, 64, false) < 64)
            {
                return false;
            }
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".pcm" => head.StartsWith("MSU1"u8),
                ".ogg" => head.StartsWith("OggS"u8) && head.IndexOf("vorbis"u8) >= 0,
                ".wav" => head.StartsWith("RIFF"u8) && head[8..].StartsWith("WAVE"u8),
                ".mp3" => head.StartsWith("ID3"u8) || head[0] == 0xff && head[1] >= 0xe0,
                _ => false,
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // about how many seconds, by the size alone
    private static double Lasts(string path) => path == null ? 0 : new FileInfo(path).Length / (Path.GetExtension(path).ToLowerInvariant() is ".pcm" or ".wav" ? 176400.0 : 16000.0);
}
