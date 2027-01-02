using Triforge.Api;

namespace HyruleBelow;

/// A picture for everything there is to build, out of the player's own game: what belongs to the floor is cut out of a small
/// sample floor in the same look, foes are taken as the game shows them. They come one after the other, a few a second.
internal static class BuildIcons
{
    private sealed record Sample(BlueFloor Floor, (BuildItem Item, int X, int Y, int W, int H, bool Half)[] Cuts);

    private static readonly Dictionary<(string Key, int Look), ModImage> s_known = new();
    private static readonly Queue<(Sample Sample, int Look)> s_wanted = new();
    private static readonly HashSet<(int Look, bool All)> s_asked = new();
    private static (Task<uint[]> Picture, Sample Sample, int Look)? s_work;

    /// The picture of it in this look (at most 32 x 32; most are 16 x 16); null: it is not ready yet.
    public static ModImage Of(BuildItem item, int look)
    {
        int of = !IsCut(item) ? 0 : item.Look ?? look;
        if (s_known.TryGetValue((item.Key, of), out var known))
        {
            return known;
        }
        if (IsCut(item))
        {
            Ask(of, item.Look == null);
            return null;
        }
        if (!s_makes.Contains(item))
        {
            s_makes.Enqueue(item);
        }
        return null;
    }

    private static readonly Queue<BuildItem> s_makes = new();

    // (cut out of a sample floor)
    private static bool IsCut(BuildItem item) => item.Look != null || item.Ground != null || item.Thing is Thing.Pot or Thing.Bush or Thing.Stone or Thing.Chest or Thing.Star or Thing.Orb;

    // all: every machine in this look. Else only what the look itself is like (the first sample).
    private static void Ask(int look, bool all)
    {
        if (!s_asked.Add((look, all)))
        {
            return;
        }
        bool first = all && s_asked.Contains((look, false));
        foreach (var sample in Samples(look).Skip(first ? 1 : 0).Take(all ? 9 : 1))
        {
            s_wanted.Enqueue((sample, look));
        }
        s_asked.Add((look, false));
    }

    /// Each frame while somebody looks at them, on the game's own thread.
    public static void Work(uint[] world)
    {
        long end = Environment.TickCount64 + 5;
        while (s_makes.TryDequeue(out var make))
        {
            s_known[(make.Key, 0)] = Make(make);
            if (Environment.TickCount64 >= end)
            {
                break;
            }
        }
        if (s_work is var (task, sample, look))
        {
            if (!task.IsCompleted)
            {
                return;
            }
            s_work = null;
            if (task.IsFaulted)
            {
                Tower.Say("no pictures for the palette: " + task.Exception?.GetBaseException().Message);
                return;
            }
            foreach (var (item, x, y, w, h, half) in sample.Cuts)
            {
                var cut = new ModImage(512, 512, task.Result).Crop(x, y, w, h);
                if (item.Ground is Ground.Hole or Ground.StarSky)
                {
                    cut = Deep(cut, world);
                }
                s_known[(item.Key, look)] = half ? Half(cut) : item.Thing == Thing.Chest ? Inside(cut, item.Kind) : cut;
            }
        }
        if (s_wanted.TryDequeue(out var next))
        {
            var storey = new Blueprint { Floors = [next.Sample.Floor] }.Make(1);
            var drawn = StoreyDraw.Read(storey, StoreyDraw.Define(storey));
            s_work = (Task.Run(() => StoreyDraw.Picture(storey, drawn, world, true)), next.Sample, next.Look);
        }
    }

    private static IEnumerable<Sample> Samples(int look)
    {
        // plain ground and what stands on it
        static (int X, int Y) Square(int c, int r) => ((Blueprint.Left + 4 * c) * 8, (Blueprint.TopRow + 4 * r) * 8);
        Sample Of(Trick machine, params (string Key, int C, int R)[] pieces)
        {
            var floor = new BlueFloor { Look = (byte)look, Machine = machine };
            var cuts = new List<(BuildItem, int, int, int, int, bool)>();
            foreach (var (key, c, r) in pieces)
            {
                var item = BuildItems.Of(key);
                var (x, y) = Square(c, r);
                if (item.Ground is { } ground)
                {
                    floor.Squares[r * Blueprint.Wide + c] = ground;
                    cuts.Add((item, x, y, 32, 32, true));
                }
                else
                {
                    floor.Things.Add(new BlueThing { What = item.Thing, Kind = item.Kind, X = (byte)(2 * c), Y = (byte)(2 * r) });
                    bool star = item.Thing == Thing.Star, orb = item.Thing == Thing.Orb;
                    cuts.Add(star ? (item, x - 8, y - 8, 32, 32, true) : orb ? (item, x - 2, y - 12, 20, 28, false) : (item, x, y, 16, 16, false));
                }
            }
            if (machine == Trick.None)
            {
                var (x, y) = Square(0, 5);
                cuts.Add((BuildItems.OfLook(look), x - 32, y, 48, 32, true));
            }
            return new Sample(floor, [.. cuts]);
        }
        yield return Of(Trick.None, ("ground.floor", 1, 3), ("ground.hole", 3, 3), ("ground.grass", 5, 3), ("thing.pot", 7, 3), ("thing.bush", 9, 3), ("thing.stone", 11, 3), ("thing.chest.rupees5", 1, 7), ("thing.chest.rupees20", 3, 7), ("thing.chest.rupees50", 5, 7),
            ("thing.chest.heart", 7, 7), ("thing.chest.supplies", 9, 7));
        yield return Of(Trick.Crumble, ("ground.brittle", 5, 4));
        yield return Of(Trick.Star, ("ground.star", 3, 4), ("ground.sky", 6, 4), ("thing.star", 9, 6));
        yield return Of(Trick.Belts, ("ground.belt.n", 2, 4), ("ground.belt.s", 4, 4), ("ground.belt.w", 6, 4), ("ground.belt.e", 8, 4));
        yield return Of(Trick.Ice, ("ground.ice", 5, 4));
        yield return Of(Trick.Blocks, ("ground.block.red", 3, 4), ("ground.block.blue", 6, 4), ("thing.orb", 9, 6));
    }

    // (a chest, and what is in it)
    private static ModImage Inside(ModImage chest, int kind)
    {
        var pad = new GardenArt.Pad(19, 19).Put(chest, 0, 0);
        if (kind < 3)
        {
            string text = kind switch { 0 => "5", 1 => "20", _ => "50" };
            return pad.Put(Numbers.Words(text, Numbers.Gold), 19 - 8 * text.Length, 11).Image();
        }
        string[] rows = kind == 3 ? [".oo.oo.", "oRRoRRo", "oRWRRRo", "oRRRRRo", ".oRRRo.", "..oRo..", "...o..."] : ["....oo.", "...oWo.", "..ooo..", ".oBBBo.", "oBWBBBo", "oBBBBBo", ".ooooo."];
        for (int i = 0; i < 49; i++)
        {
            if (rows[i / 7][i % 7] is not '.' and var c)
            {
                pad.Px[(i / 7 + 12) * 19 + i % 7 + 12] = c switch { 'R' => GardenArt.C(232, 48, 56), 'W' => GardenArt.C(255, 232, 224), 'B' => GardenArt.C(64, 96, 200), _ => s_line };
            }
        }
        return pad.Image();
    }

    // (a hole is nothing at all: one sees the land through it, and the edge's shadow)
    private static ModImage Deep(ModImage cut, uint[] world)
    {
        var px = cut.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % cut.Width, y = i / cut.Width;
            if (px[i] >> 24 == 0)
            {
                uint land = world[(1600 + y * 6) * LandView.Side + 1900 + x * 6];
                px[i] = LandView.Mix(land, 0xff401c10, y < 6 || x < 2 || x > 29 ? 200 : 110) | 0xff000000;
            }
        }
        return new ModImage(cut.Width, cut.Height, px);
    }

    // ---- what is no piece of a floor

    private static readonly uint s_line = GardenArt.C(24, 16, 24), s_paper = GardenArt.C(232, 224, 200), s_wall = GardenArt.C(136, 176, 224), s_inside = GardenArt.C(40, 72, 136);

    private static ModImage Make(BuildItem item) => item switch
    {
        { Shape: { } shape } => Outline(shape),
        { Goal: Goal.Open } => OpenDoor(),
        { Goal: { } goal } => GoalsArt.Sign(goal, Trick.None, false, false, 0, 0, false).Image.Crop(3, 3, 12, 12),
        { Machine: Trick.Edge } => Gust(),
        { Thing: Thing.Foe } => Foe(BlueFoes.Of(item.Kind).Id),
        { Thing: Thing.Captain } => Foe(Captain.IdOf(BlueBosses.Captains[item.Kind])),
        { Thing: Thing.Boss } => Smaller(BossOf(item.Kind), 28),
        { Thing: Thing.Torch } => GoalsArt.Lamps[0].Image is var lamp ? Over(GoalsArt.Flames[0].Image, lamp) : null,
        { Thing: Thing.Lamp } => GoalsArt.Lamps[0].Image,
        { Thing: Thing.Plate } => GoalsArt.PlateUp.Image,
        { Thing: Thing.Key } => GoalsArt.Key.Image,
        _ when HouseArt.Of(item.Thing) is var (pad, _, _) => item.Thing == Thing.Gerald && GeraldArt.Him() is { } him ? new GardenArt.Pad(32, 36).Put(him.Body, 8, 12).Put(him.Head, 8, 0).Put(pad.Image(), 0, 16).Image() : pad.Image(),
        _ => new ModImage(1, 1, [0]),
    };

    private static readonly string[] s_bosses = ["frontdesk", "vend", "vacuum_body", "rev", "hen", "lift", "disco_knight", "chef", "audit_count"], s_poses = ["idle", "idle", "idle", "idle1", "sit", "sulk", "idle", "stands", "idle"];

    /// The boss as he is, for a page.
    public static ModImage BossOf(int kind) => OwnArt.Of(s_bosses[kind]).Picture(s_poses[kind], 0);

    public static ModImage Foe(SpriteId id)
    {
        try
        {
            // (the walk takes the game a tenth of a second: only for who has no picture standing still)
            var pictures = Game.Sprites[id].Pictures;
            return (pictures.Frame(0, 2) ?? pictures.Frame(0) ?? pictures.WalkAt(Facing.Down, 0))?.Image ?? Unknown();
        }
        catch (Exception e)
        {
            Tower.Say($"no picture of {id}: {e.Message}");
            return Unknown();
        }
    }

    // (nobody has a picture of it: a shadow with a question)
    private static ModImage Unknown() => new GardenArt.Pad(16, 16).Round(8, 9, 7, 6, s_line).Round(8, 9, 6, 5, s_inside).Put(Numbers.Words("?", Numbers.White), 4, 5).Image();

    private static ModImage Over(ModImage flame, ModImage lamp) => new GardenArt.Pad(Math.Max(flame.Width, lamp.Width), lamp.Height + 6).Put(lamp, 0, 6).Put(flame, (lamp.Width - flame.Width) / 2, 0).Image();

    // the squares of an outline, and a wall around them: as on a drawing
    private static ModImage Outline(BlueShape shape)
    {
        const int dot = 2;
        var good = Blueprint.SquaresOf(shape);
        var pad = new GardenArt.Pad(Blueprint.Wide * dot + 4, Blueprint.High * dot + 4);
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 0; k < good.Length; k++)
            {
                // (half squares where a slanted wall cuts one: the drawing closes them)
                if (good[k])
                {
                    int x = 2 + k % Blueprint.Wide * dot, y = 2 + k / Blueprint.Wide * dot;
                    pad.Box(x - (pass == 0 ? 2 : 0), y - (pass == 0 ? 2 : 0), dot + (pass == 0 ? 4 : 0), dot + (pass == 0 ? 4 : 0), pass == 0 ? s_paper : s_inside);
                }
            }
        }
        return pad.Box(2 + Blueprint.StairsLeft * dot, 1, dot, 2, s_line).Box(2 + Blueprint.StairsRight * dot, 1, dot, 2, s_line).Image();
    }

    private static ModImage OpenDoor() => new GardenArt.Pad(16, 16).Box(1, 2, 14, 14, s_line).Round(8, 7, 7, 6, s_line).Box(2, 7, 12, 8, s_wall).Round(8, 7, 6, 5, s_wall).Box(4, 7, 8, 8, s_line).Round(8, 7, 4, 4, s_line)
        .Box(5, 12, 6, 1, s_paper).Box(5, 10, 6, 1, GardenArt.C(184, 176, 160)).Box(6, 8, 4, 1, GardenArt.C(136, 128, 128)).Box(5, 14, 6, 1, GardenArt.C(248, 244, 224)).Image();

    private static ModImage Gust()
    {
        string[] rows = ["................", "................", "......####......", ".....#....#.....", "..........#.....", ".#########......", "................", "############....", "............#...", "............#...", "...########.....", "...........#....", "...........#....", ".........##.....", "................", "................"];
        uint[] inks = [GardenArt.C(224, 240, 255), GardenArt.C(160, 200, 240)];
        return new ModImage(16, 16, Enumerable.Range(0, 256).Select(i => rows[i / 16][i % 16] == '#' ? inks[i / 16 / 7 % 2] : 0u).ToArray());
    }

    // ---- smaller

    /// Half as large: each pixel out of four.
    public static ModImage Half(ModImage of) => Shrink(of, 2);

    public static ModImage Smaller(ModImage of, int most)
    {
        int by = (Math.Max(of.Width, of.Height) + most - 1) / most;
        return by <= 1 ? of : Shrink(of, by);
    }

    private static ModImage Shrink(ModImage of, int by)
    {
        int w = Math.Max(1, of.Width / by), h = Math.Max(1, of.Height / by);
        var from = of.GetPixels();
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = Mean(from, of.Width, i % w * by, i / w * by, by);
        }
        return new ModImage(w, h, px);
    }

    /// The mean of by x by pixels; nothing where most of them are nothing.
    public static uint Mean(uint[] px, int wide, int x, int y, int by)
    {
        int r = 0, g = 0, b = 0, n = 0;
        for (int j = y; j < y + by; j++)
        {
            for (int i = x; i < x + by; i++)
            {
                uint c = i < wide && j * wide + i < px.Length ? px[j * wide + i] : 0;
                if (c >> 24 != 0)
                {
                    (r, g, b, n) = (r + (int)(c & 255), g + (int)(c >> 8 & 255), b + (int)(c >> 16 & 255), n + 1);
                }
            }
        }
        return n * 2 < by * by ? 0 : 0xff000000 | (uint)(b / n) << 16 | (uint)(g / n) << 8 | (uint)(r / n);
    }
}
