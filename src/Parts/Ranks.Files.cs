using System.Collections.Concurrent;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Triforge.Api;

namespace HyruleBelow;

/// Are the mods of this climb the ones of the mod browser, unchanged? An id is only a name a mod gives itself, so the files
/// are looked at: every installed mod keeps its package (.tfmod) in the Mods folder. The package's checksum must be one the
/// browser has, and the libraries that run must be the ones in it. That goes for this mod, too.
///
/// All of it happens on this PC. The list of the checksums comes from the rankings' server; asking for it says nothing about
/// the player or his mods. A climb with something else in it is on no board: neither the ordinary one nor the one with mods.
///
/// What this cannot see: a copy of THIS mod that was built to lie. The server and Crono's eye are for that.
///
/// (No class of its own and nothing kept in an instance: see Ranks.Mods.cs.)
internal sealed partial class Ranks
{
    /// The climb's notes: "rank.file.ID.CHECKSUM" = its version, for each mod that ran in it; "none" when it has no package that fits.
    private const string Ran2 = "rank.file.", NoPackage = "none";

    /// Which board a climb belongs on. (Not an enum: see above.)
    private const int NotKnown = 0, Ordinary = 1, WithMods = 2, NoBoard = 3;

    private const int AskAgain = 6 * 60_000;   // a mod that came out a minute ago is not in the server's list yet

    private static Task<(string Id, int Version, string Sum)[]> s_reading;
    private static volatile Dictionary<string, (string Id, bool Fair)> s_known;   // the browser's packages, by checksum
    private static long s_askAt;
    private static (uint Climb, int Notes, object Known, int Board) s_board;

    // the mods load once, when the game starts, and what is read here is read once, too
    private static (string Id, int Version, string Sum)[] Files()
    {
        if (s_reading == null)
        {
            string root = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Tower.Context.Folder)));
            var running = Mods.Select(mod => (mod.Id, mod.Version)).ToArray();
            s_reading = Task.Run(() => ReadFiles(root, running));
        }
        return s_reading.IsCompletedSuccessfully ? s_reading.Result : s_reading.IsFaulted ? [("Mods", 0, NoPackage)] : null;
    }

    private static (string Id, int Version, string Sum)[] ReadFiles(string root, (string Id, int Version)[] running)
    {
        var packages = new List<(string Id, int Version, string Sum, Dictionary<string, string> Files)>();
        foreach (string file in Directory.GetFiles(root, "*.tfmod"))
        {
            try
            {
                using var from = File.OpenRead(file);
                string sum = Sum(from);
                from.Position = 0;
                using var zip = new ZipArchive(from, ZipArchiveMode.Read);
                using var words = zip.GetEntry("mod.json").Open();
                using var json = JsonDocument.Parse(words);
                var root2 = json.RootElement;
                var files = root2.GetProperty("files").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetString(), StringComparer.OrdinalIgnoreCase);
                packages.Add((root2.GetProperty("id").GetString(), Version_(root2.GetProperty("version").GetString()), sum[..16], files));
            }
            catch (Exception)
            {
                // (one that cannot be read vouches for nobody)
            }
        }
        var found = new List<(string Id, int Version, string Sum)>();
        // every library in a folder of the Mods folder runs, also of a mod that says it has failed
        foreach (string folder in Directory.GetDirectories(root).Where(d => !Path.GetFileName(d).StartsWith('.')))
        {
            var libraries = Directory.GetFiles(folder, "*.dll");
            if (libraries.Length == 0)
            {
                continue;
            }
            var sums = new Dictionary<string, string>();
            foreach (string library in libraries)
            {
                using var from = File.OpenRead(library);
                sums[Path.GetFileName(library)] = Sum(from);
            }
            string id = Path.GetFileName(folder);
            var package = packages.Find(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)
                && sums.All(s => p.Files.TryGetValue(s.Key, out string sum) && string.Equals(sum, s.Value, StringComparison.OrdinalIgnoreCase)));
            found.Add(package.Sum == null ? (Plain(id), 0, NoPackage) : (Plain(package.Id), package.Version, package.Sum));
        }
        // one that runs from somewhere else
        foreach (var mod in running.Where(mod => !found.Exists(f => string.Equals(f.Id, mod.Id, StringComparison.OrdinalIgnoreCase))))
        {
            found.Add((Plain(mod.Id), mod.Version, NoPackage));
        }
        return [.. found];
    }

    private static string Sum(Stream from) => Convert.ToHexStringLower(SHA256.HashData(from));

    private static int Version_(string text) => System.Version.TryParse(text, out var v) ? Packed(v) : 0;

    private static string Plain(string id) => new([.. id.Where(c => char.IsAsciiLetterOrDigit(c) || c == '_').Take(64)]);

    /// Writes down which files run in this climb. True: something was new.
    private static bool LookAtFiles(Climb climb)
    {
        bool some = false;
        foreach (var (id, version, sum) in Files() ?? [])
        {
            some |= climb.Notes.TryAdd(Ran2 + id + "." + sum, version);
        }
        return some;
    }

    /// Where this climb belongs. NotKnown: his mods are still being read, or the list has not come yet.
    private static int BoardOf(Climb climb)
    {
        var known = s_known;
        if (s_board.Climb == climb.Id && s_board.Notes == climb.Notes.Count && s_board.Known == known)
        {
            return s_board.Board;
        }
        int board = Files() == null || known == null ? NotKnown : Strange(climb).Any() ? NoBoard : Spoiled(climb) ? WithMods : Ordinary;
        s_board = (climb.Id, climb.Notes.Count, known, board);
        return board;
    }

    // every mod whose files were in this climb: its id, its checksum
    private static IEnumerable<(string Id, string Sum)> FilesOf(Climb climb) => climb.Notes.Keys.Where(key => key.StartsWith(Ran2)).Select(key => (key[Ran2.Length..key.LastIndexOf('.')], key[(key.LastIndexOf('.') + 1)..]));

    private static bool IsKnown(string id, string sum) => s_known.TryGetValue(sum, out var mod) && string.Equals(mod.Id, id, StringComparison.OrdinalIgnoreCase);

    // the ids of those that are not in the browser as they are here (nothing before the list has come)
    private static IEnumerable<string> Strange(Climb climb) => s_known == null ? [] : (climb == null ? (Files() ?? []).Select(f => (f.Id, f.Sum)) : FilesOf(climb)).Where(f => !IsKnown(f.Id, f.Sum)).Select(f => f.Id).Distinct();

    // the browser's list says of this mod that it changes no fight (it may have learned that later than this version of ours)
    private static bool IsFair(string id) => s_fair.Contains(id) || s_known?.Values.Any(mod => mod.Fair && string.Equals(mod.Id, id, StringComparison.OrdinalIgnoreCase)) == true;

    /// Asks for the list when it is needed; again after a while, as long as there is a mod it does not know.
    private static void AskForMods(Climb climb)
    {
        if (!s_busy && Environment.TickCount64 >= s_askAt && Files() != null && BoardOf(climb) is NotKnown or NoBoard)
        {
            s_askAt = Environment.TickCount64 + (s_known == null ? Again : AskAgain);
            s_status = "Looking at your mods ...";
            Send(null, "mods", false, new() { ["do"] = "mods" });
        }
    }

    // {"mods": {"LivingWorld": [1, "checksum", ...]}}: 1 when it changes no fight
    private static Dictionary<string, (string Id, bool Fair)> List(JsonElement root)
    {
        var all = new Dictionary<string, (string Id, bool Fair)>();
        foreach (var mod in root.GetProperty("mods").EnumerateObject())
        {
            bool fair = mod.Value[0].GetInt32() == 1;
            foreach (var sum in mod.Value.EnumerateArray().Skip(1))
            {
                all[sum.GetString()] = (mod.Name, fair);
            }
        }
        return all.Count > 0 ? all : null;
    }
}
