using System.Diagnostics;
using System.IO;
using Triforge.Api;
using Buttons = Triforge.Api.Buttons;

// The prototype's entry: it does nothing by itself; --TP_RUN=Rise starts the climb (all arguments: tools/README.md)
public sealed partial class HyruleBelowMod : Mod
{
    public override string Id => "HyruleBelow"; public override string Name => "Hyrule Below (prototype)"; public override Version Version => new(0, 0, 1);
    public override string Author => "Crono"; public override string Description => "A tower of 100 random floors with the real Hyrule below you. Prototype: it does nothing until it is started with --TP_RUN=... (see tools/README.md)."; public override void LoadServer(ModServer server) { }
    internal static ModContext C;
    internal static string Arg(string n, string d = "") => Game.Launch.Get(n) is { Length: > 0 } v ? v : d;
    internal static int ArgI(string n, int d) => int.TryParse(Arg(n), out int v) ? v : d;
    internal static void Say(string s) => C.Log(s);

    public override void Load(ModContext context)
    {
        C = context;
        switch (Arg("TP_RUN"))
        {
            case "Dump": Dump(); break;
            case "View": View(); break;
            case "Rooms": Rooms(); break;
            case "Kit": Kit(); break;
            case "Climb": Climb(); break;
            case "Look": Look(); break;
            case "Rise": Rise(); break;
            case "Check": Check(); break;
            case "Gallery": Gallery(); break;
            case "Diagonals": Diagonals(); break;
            case "Objects": foreach (var h in Arg("TP_LIST").Split(',')) Objects(Convert.ToInt32(h, 16)); break;
        }
    }

    private void Objects(int id)
    {
        var d = Game.World.Rooms[(RoomId)id].Definition; Say($"ROOM {id:X} floors {d.Floor1}/{d.Floor2} layout {d.Layout} stairs {d.StairDestination(0)} {d.StairDestination(1)} {d.StairDestination(2)} hole {d.HoleDestination}");
        for (int l = 0; l < 3; l++) foreach (var o in d.Objects[l]) Say($"  L{l} {o.Family} {(o.Family == RoomObjectFamily.Stretchable ? $"{(int)o.StretchableId:X2} {o.StretchableId}" : o.Family == RoomObjectFamily.Single ? $"{(int)o.SingleId:X2} {o.SingleId}" : $"{(int)o.SpecialId:X2} {o.SpecialId}")} at {o.X},{o.Y} size {o.SizeX},{o.SizeY}");
        for (int l = 0; l < 3; l++) foreach (var o in d.Doors[l]) Say($"  D{l} {o.Side} {o.Position} {o.DoorType}");
    }

    // every room of the game as a raw picture, to choose the building blocks from (this PC only)
    private void Rooms()
    {
        bool done = false;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (done || !Game.World.IsPlaying) return; done = true; var t = Stopwatch.StartNew(); int n = 0;
            using var f = File.Create(Path.Combine(Arg("TP_OUT"), "rooms.rgb")); var list = new List<string>();
            for (int id = 0; id < 0x140; id++)
            {
                uint[] a; RoomDefinition d;
                try { d = Game.World.Rooms[(RoomId)id].Definition; a = Game.Graphics.RoomPicture((RoomId)id, 0, 0, 64, 64).GetPixels(); } catch (Exception e) { Say($"room {id:X}: {e.Message}"); continue; }
                var b = new byte[256 * 256 * 3]; for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { int r = 0, g = 0, l = 0; for (int k = 0; k < 4; k++) { uint c = a[(y * 2 + k / 2) * 512 + x * 2 + k % 2]; r += (int)(c & 255); g += (int)(c >> 8 & 255); l += (int)(c >> 16 & 255); } int o = (y * 256 + x) * 3; b[o] = (byte)(r / 4); b[o + 1] = (byte)(g / 4); b[o + 2] = (byte)(l / 4); }
                f.Write(b); n++;
                list.Add($"{id:X3} layout {(int)d.Layout} {d.Layout} floor {d.Floor1}/{d.Floor2} pal {d.Palette} set {d.TileSet} gfx {d.SpriteGraphics} coll {d.Collision} bg {d.Background} eff {d.Effect} tags {d.Tag1}/{d.Tag2} dark {d.LightsOut} objs {d.Objects[0].Count}/{d.Objects[1].Count}/{d.Objects[2].Count} doors {d.Doors.Sum(q => q.Count)} chests {d.Chests.Count} blocks {d.Blocks.Count} torches {d.Torches.Count} sprites {string.Join(",", d.Sprites.Select(q => q.Sprite))}");
            }
            File.WriteAllLines(Path.Combine(Arg("TP_OUT"), "rooms.txt"), list); Say($"{n} rooms in {t.ElapsedMilliseconds} ms"); Say("DONE");
        });
    }

    // the two worlds as the player's own game draws them, for trying views outside the game (this PC only)
    private void Dump()
    {
        bool done = false;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (done || !Game.World.IsPlaying) return;
            done = true;
            foreach (int world in new[] { 0, 0x40 })
            {
                var t = Stopwatch.StartNew();
                var px = new byte[4096 * 4096 * 3];
                for (int id = 0; id < 64; id++)
                {
                    uint[] a;
                    try { a = Game.Graphics.AreaPicture((AreaId)(world + id), 0, 0, 32, 32).GetPixels(); }
                    catch (Exception e) { Say($"area {world + id:X}: {e.Message}"); continue; }
                    for (int y = 0; y < 512; y++)
                        for (int x = 0; x < 512; x++)
                        {
                            uint c = a[y * 512 + x];
                            int o = ((id / 8 * 512 + y) * 4096 + id % 8 * 512 + x) * 3;
                            (px[o], px[o + 1], px[o + 2]) = ((byte)c, (byte)(c >> 8), (byte)(c >> 16));
                        }
                }
                File.WriteAllBytes(Path.Combine(Arg("TP_OUT"), world == 0 ? "light.rgb" : "dark.rgb"), px);
                Say($"world {world:X}: {t.ElapsedMilliseconds} ms");
            }
            Say("DONE");
        });
    }
}
