using Triforge.Api;

namespace HyruleBelow.Lab;

/// The haunted floors, the dark ones, and the tricks outside of the game's picture (2.0).
internal sealed class TricksTest : Part
{
    /// Is the furniture of a haunted floor in nobody's way?
    public static void Look(Floor floor, ulong seed, Action<string> count, Action<string, ulong, int> bad)
    {
        var s = floor.Storey;
        if (Haunted.Is(floor))
        {
            var spots = Tower.Part<Haunted>().SpotsOf(floor);
            count($"haunted {s.Trick}");
            count($"haunted with {spots.Count / 4 * 4,2}+ pieces");
            if (spots.Count == 0)
            {
                count("haunted, but no room for it");
                return;
            }
            if (spots.Count < 6)
            {
                bad("little furniture", seed, floor.Number);
            }
            if (!s.Whole(out _))
            {
                bad("furniture shuts a way", seed, floor.Number);
            }
            int rooms = s.Rooms();
            var all = spots.SelectMany(p => new[] { p.Y * 64 + p.X, p.Y * 64 + p.X + 1, p.Y * 64 + p.X + 64, p.Y * 64 + p.X + 65 }).ToList();
            if (all.Distinct().Count() != all.Count)
            {
                bad("furniture in furniture", seed, floor.Number);
            }
            s.Body.ExceptWith(spots.Where(p => !p.Ordinary).SelectMany(p => new[] { p.Y * 64 + p.X, p.Y * 64 + p.X + 1, p.Y * 64 + p.X + 64, p.Y * 64 + p.X + 65 }));
            if (rooms > s.Rooms())
            {
                bad("furniture makes a way narrow", seed, floor.Number);
            }
            s.Body.ExceptWith(all);
            if (all.Exists(t => s.Body.Contains(t) || s.M[t] != Storey.Floor || StoreyDraw.Own(s, t) || s.Kind[t] != 0))
            {
                bad("furniture on something else", seed, floor.Number);
            }
            s.Body.UnionWith(all);
            s.Whole(out _);
        }
    }

    private bool _drawn;
    private int _hits;

    public override void Begin(bool resumed)
    {
        Haunted.Only = Lab.Number("HAUNT", 0);
        if (Lab.Has("TRICKSAY"))
        {
            Tower.Say("TRICK floors: " + string.Join(", ", Enumerable.Range(1, 99).Where(f => Specials.Of(Tower.Climb.Seed, f) != Special.None).Select(f => $"{f} {Specials.Of(Tower.Climb.Seed, f)}")));
        }
    }

    // HB_BAT=1: he stands and sends the furniture back
    public override void Frame(Floor floor)
    {
        var haunted = Tower.Part<Haunted>();
        if (Lab.Has("NOFOES"))
        {
            foreach (var foe in Game.Actors.Sprites.Where(s => s.Exists && s.ModType == null && s.Kind == ActorKind.Enemy && (int)s.GameType != 0xec).ToArray())
            {
                foe.Remove();
            }
        }
        if (Lab.Number("TRICKSAY", 0) is > 0 and var every && Tower.Frame % every == 0)
        {
            Tower.Say($"TRICK {Tower.Frame} {floor.Number} {floor.Storey.Trick}: {haunted.Told}, ghost {haunted.Ghost}, Link {floor.LinkAt}, hearts {Game.Link.Health}, free {Enumerable.Range(0, 16).Count(k => Game.Memory.Get_sprite_state(k) == 0)}, can {string.Join(" ", haunted.SpotsOf(floor).Select(p => $"{p.X},{p.Y}:{(Game.World.CanLift(floor.ToWorldX(p.X * 8 + 8), floor.ToWorldY(p.Y * 8 + 8)) ? 1 : 0)}{Game.Memory.Get_dung_bg2_attr_table(p.Y * 64 + p.X):X2}"))}");
        }
        if (!Lab.Has("BAT"))
        {
            return;
        }
        Robot.Keys = 0;
        var (lx, ly) = floor.LinkAt;
        foreach (var (x, y, dx, dy, flies) in haunted.Coming)
        {
            float fx = x - lx, fy = y - ly - 6, far = MathF.Sqrt(fx * fx + fy * fy);
            int way = Math.Abs(fx) > Math.Abs(fy) ? fx > 0 ? 128 : 64 : fy > 0 ? 32 : 16;
            if (far < 90 && flies)
            {
                Game.Link.Facing = way switch { 128 => Facing.Right, 64 => Facing.Left, 32 => Facing.Down, _ => Facing.Up };
                if (far < 38 && Lab.Number("BAT", 1) == 1 && Game.Link.SwordFrames == 0)
                {
                    Robot.Keys = 1;
                    _hits++;
                }
            }
        }
    }

    public override void Always()
    {
        if (_drawn || !Lab.Has("TRICKART") || Tower.Here is not { } floor)
        {
            return;
        }
        _drawn = true;
        Write("pot", HauntedArt.Pot(floor.Storey.Look));
        Write("bush", HauntedArt.Bush);
        Write("stone", HauntedArt.Stone);
        for (int k = 0; k <= 3; k++)
        {
            Write("him" + k, HauntedArt.Him(floor.Storey.Look, k, 3, (HauntedArt.Face)k, k));
            Write("shards" + k, HauntedArt.Shards(floor.Storey.Look, k, 3));
        }
        Write("whole", HauntedArt.Whole(floor.Storey.Look));
    }

    public static void Write(string name, Pic pic) => Write(name, pic.Image);

    // (the game saves pictures only when it has a window: a PNG by hand)
    public static void Write(string name, ModImage image)
    {
        var px = image.SoftPixels();
        using var raw = new MemoryStream();
        using (var zip = new System.IO.Compression.ZLibStream(raw, System.IO.Compression.CompressionLevel.Fastest, true))
        {
            for (int y = 0; y < image.Height; y++)
            {
                zip.WriteByte(0);
                zip.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan(y * image.Width, image.Width)));
            }
        }
        using var to = File.Create(Path.Combine(Game.Launch.Get("OUT") ?? ".", "trick_" + name + ".png"));
        to.Write([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
        Chunk("IHDR", [.. Big(image.Width), .. Big(image.Height), 8, 6, 0, 0, 0]);
        Chunk("IDAT", raw.ToArray());
        Chunk("IEND", []);

        byte[] Big(int n) => [(byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n];

        void Chunk(string kind, byte[] data)
        {
            byte[] all = [.. System.Text.Encoding.ASCII.GetBytes(kind), .. data];
            uint crc = 0xffffffff;
            foreach (byte b in all)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++)
                {
                    crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1;
                }
            }
            to.Write(Big(data.Length));
            to.Write(all);
            to.Write(Big((int)~crc));
        }
    }
}
