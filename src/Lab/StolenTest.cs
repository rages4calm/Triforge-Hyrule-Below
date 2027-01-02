using System.Diagnostics;
using System.Runtime.InteropServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_ATLAS=1: both worlds as raw pictures (4096 x 4096), what each of their tiles does (512 x 512 bytes) and their map tiles (256 x 256
/// shorts), into the shots' folder: to look for a place to steal. Only for the eye: never into the repository.
/// HB_PLACE=name: that piece on every stolen floor. HB_STOLEN=n: the stolen floors of n towers (from HB_SEED on) as pure logic: can each be
/// done, who stands there, how long did the plan take?
internal sealed class StolenTest : Part
{
    public static void Run()
    {
        Specials.On = Storey.FirmChests = Storey.SureChests = true;
        ulong first = ulong.Parse(Lab.Text("SEED", "1"));
        int towers = Lab.Number("STOLEN", 300), bad = 0;
        var looks = Storeys.TenLooks.Split(',');
        foreach (var place in StolenPlaces.All)
        {
            if (!place.IsThere)
            {
                bad++;
                Tower.Say($"STOLEN BAD {place.Name}: this game has another map");
            }
        }
        foreach (int f in new[] { 12, 32, 52, 72, 92 })
        {
            var names = new SortedDictionary<string, int>();
            int fewest = 99, most = 0, lonely = 0, under = 0, open = 0, poor = 0, blind = 0, flat = 0;
            double worst = 0, all = 0;
            for (int t = 0; t < towers; t++)
            {
                ulong seed = first + (ulong)t;
                if (Specials.Of(seed, f) != Special.Stolen)
                {
                    continue;
                }
                var watch = Stopwatch.StartNew();
                Storey s;
                List<PlannedFoe> foes;
                try
                {
                    s = LootPlaces.Furnish(Storeys.Make(seed, f, looks), seed, f, looks);
                    double ms = watch.Elapsed.TotalMilliseconds;
                    worst = Math.Max(worst, ms);
                    all += ms;
                    foes = FoePlan.Make(s, f, seed);
                }
                catch (Exception e)
                {
                    bad++;
                    Tower.Say($"STOLEN BAD {seed}/{f}: {e.Message}");
                    continue;
                }
                names[s.Name] = names.GetValueOrDefault(s.Name) + 1;
                bool whole = s.Whole(out _), roomy = s.Roomy();
                if (s.Stolen is not { } piece || !whole || !roomy || s.Pockets() != 0 || foes.Count < 3 || foes.Exists(k => !s.Reached[k.Y / 8 * 64 + k.X / 8]))
                {
                    bad++;
                    Tower.Say($"STOLEN BAD {seed}/{f} {s.Name}: whole {whole}, roomy {roomy}, pockets {s.Pockets()}, {foes.Count} foes");
                    continue;
                }
                (fewest, most) = (Math.Min(fewest, foes.Count), Math.Max(most, foes.Count));
                lonely += piece.Residents.Count < piece.Place.Residents.Length ? 1 : 0;
                under += piece.Under ? 1 : 0;
                open += !piece.Under && piece.Purse.X > 0 ? 1 : 0;
                poor += piece.Purse.X == 0 ? 1 : 0;
                blind += piece.Label.X == 0 ? 1 : 0;
                flat += s.M.Contains(Storey.Pit) ? 0 : 1;
            }
            Tower.Say($"STOLEN floor {f}: {string.Join(" ", names.Select(n => $"{n.Key.Replace("stolen ", "")}:{n.Value}"))}; foes {fewest}-{most}; somebody missing {lonely}, purse under a bush {under}, in the open {open}, none {poor}; no label {blind}, no shaft {flat}; {all / towers:F1} ms, worst {worst:F0}");
        }
        Tower.Say($"STOLEN {towers} towers from {first}: {bad} bad");
        Robot.Finished = true;
    }

    public override void Always()
    {
        if (Tower.Frame == 20 && Tower.Here?.Storey.Stolen is { } piece)
        {
            Tower.Say($"STOLEN here: {piece.Place.Name}, purse {(piece.Under ? "under" : "at")} {piece.Purse.X * 8},{piece.Purse.Y * 8}, people {string.Join(" ", piece.Residents.Select(r => $"{r.X * 8},{r.Y * 8}"))}, label {piece.Label.X * 8},{piece.Label.Y * 8}");
        }
        if (Tower.Frame == 20 && Lab.Has("PLACES"))
        {
            Places();
        }
        if (Tower.Frame == 20 && Lab.Has("FOLK"))
        {
            Folk();
        }
        if (Tower.Frame != 20 || !Lab.Has("ATLAS"))
        {
            return;
        }
        string folder = Game.Launch.Get("OUT");
        for (int world = 0; world < 2; world++)
        {
            var px = world == 0 ? Tower.Scene.Land.LightMips[0] : Tower.Scene.Land.DarkMips[0];
            File.WriteAllBytes(Path.Combine(folder, $"land{world}.raw"), MemoryMarshal.AsBytes<uint>(px).ToArray());
            var kinds = new byte[512 * 512];
            var blocks = new ushort[256 * 256];
            for (int screen = 0; screen < 64; screen++)
            {
                var map = Game.World.Overworld.GameScreenMap((AreaId)(world * 64 + screen));
                for (int i = 0; i < 1024; i++)
                {
                    int x = screen % 8 * 32 + i % 32, y = screen / 8 * 32 + i / 32, block = map[i / 32, i % 32];
                    blocks[y * 256 + x] = (ushort)block;
                    var four = Game.World.Overworld.Map16Behaviors(block);
                    for (int q = 0; q < 4; q++)
                    {
                        kinds[(y * 2 + q / 2) * 512 + x * 2 + q % 2] = (byte)four[q];
                    }
                }
            }
            File.WriteAllBytes(Path.Combine(folder, $"kinds{world}.raw"), kinds);
            File.WriteAllBytes(Path.Combine(folder, $"blocks{world}.raw"), MemoryMarshal.AsBytes<ushort>(blocks).ToArray());
        }
        Tower.Say("ATLAS written");
    }

    // HB_PLACES=1: the whole storey of every place as a raw picture, 512 x 512, with its people, its label and where the purse is
    private static void Places()
    {
        string folder = Game.Launch.Get("OUT");
        var looks = Storeys.TenLooks.Split(',');
        int k = 0;
        foreach (var place in StolenPlaces.All)
        {
            StolenPlaces.Only = place.Name;
            ulong seed = (ulong)(Lab.Number("SEED", 1) + k);
            int floor = place.Dark ? 52 + k % 3 * 20 : 12 + k % 2 * 20;
            var s = Storeys.Make(seed, floor, looks);
            long start = Stopwatch.GetTimestamp();
            place.Draw();
            double draw = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start = Stopwatch.GetTimestamp();
            Game.World.Tiles.SetPatchInRoom(RoomId.Sanctuary, 64, 160, place.Patch);
            double set = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Game.World.Tiles.ClearPictureInRoom(RoomId.Sanctuary, 0, 0, 512, 512);
            var px = StoreyDraw.Picture(s, StoreyDraw.Read(s, StoreyDraw.Define(s)), Tower.Scene.Land.LightMips[0], true);
            void Put(ModImage image, int x, int y)
            {
                var from = image.GetPixels();
                for (int i = 0; i < from.Length; i++)
                {
                    int at = (y + i / image.Width) * 512 + x + i % image.Width;
                    px[at] = from[i] >> 24 != 0 ? from[i] : px[at];
                }
            }
            for (int i = 0; i < s.Stolen.Residents.Count; i++)
            {
                var (x, y) = s.Stolen.Residents[i];
                if (Stolen.Look(place.Residents[i]) is { } look)
                {
                    Put(look, x * 8 + 8 - look.Width / 2, y * 8 + 16 - look.Height);
                }
            }
            Put(StolenArt.Label, s.Stolen.Label.X * 8, s.Stolen.Label.Y * 8 - 7);
            Put(StolenArt.Glint[2], s.Stolen.Purse.X * 8 + 4, s.Stolen.Purse.Y * 8 + 4);
            File.WriteAllBytes(Path.Combine(folder, $"{k++:000}_{place.Name}.raw"), MemoryMarshal.AsBytes<uint>(px).ToArray());
            Tower.Say($"PLACE {place.Name}: drawn in {draw:F1} ms, put into a room in {set:F1} ms");
        }
        StolenPlaces.Only = null;
        // ... and every hole in the land at half its size, 256 x 192
        foreach (var place in StolenPlaces.All)
        {
            StolenArt.Dig(Tower.Scene.Land, place);
            var (hx, hy, hw, hh) = place.Hole;
            int left = Math.Max(0, (hx + hw / 2) / 2 - 128), top = Math.Clamp((hy + hh / 2) / 2 - 96, 0, 2048 - 192);
            var land = (place.Dark ? Tower.Scene.Land.DarkMips : Tower.Scene.Land.LightMips)[1];
            var px = new uint[256 * 192];
            for (int y = 0; y < 192; y++)
            {
                Array.Copy(land, (top + y) * 2048 + left, px, y * 256, 256);
            }
            File.WriteAllBytes(Path.Combine(folder, $"hole_{place.Name}.raw"), MemoryMarshal.AsBytes<uint>(px).ToArray());
        }
    }

    // HB_FOLK=1: the first frames of everybody who could live in a piece, as raw pictures (their size is in the name)
    private static void Folk()
    {
        string folder = Game.Launch.Get("OUT");
        foreach (var id in Enum.GetValues<SpriteId>())
        {
            for (int k = 0; k < 4; k++)
            {
                try
                {
                    if (Game.Sprites[id].Pictures.Frame(k)?.Image is { Width: > 0 } image)
                    {
                        File.WriteAllBytes(Path.Combine(folder, $"folk_{(int)id:x2}_{id}_{k}_{image.Width}x{image.Height}.raw"), MemoryMarshal.AsBytes<uint>(image.GetPixels()).ToArray());
                    }
                }
                catch (Exception)
                {
                    break;
                }
            }
        }
        Tower.Say("FOLK written");
    }
}
