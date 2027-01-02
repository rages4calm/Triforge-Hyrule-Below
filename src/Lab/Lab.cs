using System.Diagnostics;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// The tests' switches: --HB_NAME=value on the command line, all of them in tools/README.md. Only in the lab build
/// (-p:Lab=true). It drives the tower from outside: no part of the mod knows of it.
internal static class Lab
{
    public static string Text(string name, string otherwise = "") => Game.Launch.Get("HB_" + name) is { Length: > 0 } value ? value : otherwise;
    public static int Number(string name, int otherwise) => int.TryParse(Text(name), out int value) ? value : otherwise;
    public static bool Has(string name) => Text(name) != "";

    /// "120:7:-1,300:12:4:5" as numbers.
    public static int[][] List(string name) => Text(name).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(entry => entry.Split(':').Select(int.Parse).ToArray()).ToArray();

    public static void Load()
    {
        SpeedTest.Early();
        BuildTest.OwnClipboard();
        Parts.All.Add(new Switches());
        Parts.All.Add(new GoalSwitches());
        Parts.All.Add(new Walker());
        Parts.All.Add(new Fighter());
        Parts.All.Add(new Duel());
        Parts.All.Add(new YardTests());
        Parts.All.Add(new Heroics());
        Parts.All.Add(new Sheet());
        Parts.All.Add(new LootCheck());
        Parts.All.Add(new TextTest());
        Parts.All.Add(new EdgeTest());
        Parts.All.Add(new GiftTests());
        Parts.All.Add(new GagTests());
        Parts.All.Add(new GardenTest());
        Parts.All.Add(new LastTest());
        Parts.All.Add(new Mage());
        Parts.All.Add(new BossTests());
        Parts.All.Add(new MenuTest());
        Parts.All.Add(new WonTest());
        Parts.All.Add(new ArtSheet());
        Parts.All.Add(new Grounds());
        Parts.All.Add(new SpeedTest());
        Parts.All.Add(new Alike());
        Parts.All.Add(new GeraldTest());
        Parts.All.Add(new AuditTest());
        Parts.All.Add(new RivalTest());
        Parts.All.Add(new BedTest());
        Parts.All.Add(new SizeTest());
        Parts.All.Add(new FloorTruth());
        Parts.All.Add(new ModesTest());
        Parts.All.Add(new RanksTest());
        Parts.All.Add(new SoundTest());
        Parts.All.Add(new LandTest());
        Parts.All.Add(new BlueTest());
        Parts.All.Add(new BuildTest());
        Parts.All.Add(new BlueWinner());
        Parts.All.Add(new StolenTest());
        Parts.All.Add(new TricksTest());
        if (Has("CHECK"))
        {
            Check.Run();
            return;
        }
        if (Has("REPEATS"))
        {
            Repeats.Run();
            return;
        }
        StolenPlaces.Only = Has("PLACE") ? Text("PLACE", "") : null;
        if (Has("STOLEN"))
        {
            int ready = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++ready == 3)
                {
                    StolenTest.Run();
                }
            });
            return;
        }
        if (Has("PROVE"))
        {
            int wait = 0;
            Game.Events.Frame.Ended.Subscribe(_ =>
            {
                if (++wait == 3)
                {
                    Prove.Run();
                }
            });
            return;
        }
        if (Has("DUMP"))   // HB_DUMP=folder: the whole memory in the 660 frames after every 1800th on a floor, to compare a recording with its replay
        {
            Game.Events.Frame.Starting.Subscribe(_ =>
            {
                if (Tower.Now.Here != null && Tower.Now.Frame % 1800 < 660)
                {
                    System.IO.Directory.CreateDirectory(Text("DUMP"));
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Text("DUMP"), Tower.Now.Frame + ".bin"), [.. Game.Memory.g_ram, .. Game.Memory.sram]);
                }
            });
        }
        if (Has("REPLAY"))
        {
            ReplayTest.Load();
        }
        if (Has("REPLAYOPEN"))
        {
            ReplayTest.Open();
        }
        if (Has("PAGES"))
        {
            PageHost.Load();
            BuildTest.Early();
        }
        int frames = 0;
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            ++frames;
            foreach (var key in List("KEYS"))   // HB_KEYS=frame:buttons,... or frame:buttons:frames: pressed for four frames (or so many), counted from the program's start (also in menus)
            {
                if (frames == key[0] || frames - key[0] == (key.Length > 2 ? key[2] : 4))
                {
                    int now = frames == key[0] ? key[1] : 0;
                    (PageHost.Keys, Robot.Keys) = PageHost.IsOpen ? (now, 0) : (0, now);
                }
            }
            if (List("TITLE").Any(t => t[0] == frames))
            {
                Tower.Say($"{frames} frames after the start: to the title");
                Game.Ui.Title.Show();
            }
        });
        if (Text("BEGIN", "1") == "1")
        {
            Game.Events.Frame.Ended.Subscribe(_ => Start());
        }
        Game.Events.Input.Read.Subscribe(input => input.Held |= ReplayTest.Again ? 0 : (Buttons)Robot.Keys);   // (the recording has its own)
    }

    private static int s_wait;
    private static bool s_started;

    // the climb begins by itself, half a second after Link stands somewhere
    private static void Start()
    {
        if (s_started || !Game.World.IsPlaying || ++s_wait < 30)
        {
            return;
        }
        s_started = true;
        Before.Take();
        var climb = new Climb
        {
            Name = Text("NAME", "LAB"),
            Seed = ulong.Parse(Text("SEED", "1")),
            Floor = Number("FLOOR", 1),
            Garden = Number("GARDEN", 0),
            Level = Number("LEVEL", 1),
            Rules = Number("RULES", Climb.NewestRules),
        };
        Modes.Set(climb, (Mode)Number("MODE", 0), Number("DAY", 0));
        climb.Floor = Number("FLOOR", climb.Floor);
        if (BlueTest.Tower_() is { } blue)
        {
            climb.Blue = blue.ToCode();
            climb.BlueId = Text("BUILTID") is { Length: > 0 } letters ? letters : null;
            if (Has("BUILTCHECK"))
            {
                BlueTest.Told(blue);
            }
        }
        Puzzles.Only = Enum.TryParse(Text("PUZZLE"), out Puzzle only) ? only : Puzzle.None;
        Puzzles.OnlyHard = Number("PUZZLEHARD", -1);
        OddOnes.Only = Number("ODD", 0);
        var watch = Stopwatch.StartNew();
        bool begun = Tower.Now.Begin(climb, false);
        Tower.Say($"LAB: the climb {(begun ? "begins" : "does NOT begin")} on floor {climb.Floor}, seed {climb.Seed}, {watch.Elapsed.TotalMilliseconds:F0} ms");
    }
}

/// What the lab's runner reads: the robot's buttons, and whether the test is over.
public static class Robot
{
    public static int Keys;
    public static bool Finished;
}
