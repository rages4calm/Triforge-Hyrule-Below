using Triforge.Api;

namespace HyruleBelow.Lab;

/// The haunted floors, the dark ones, and the tricks outside of the game's picture (2.0).
internal sealed class TricksTest : Part
{
    /// Is the furniture of a haunted floor in nobody's way?
    public static void Look(Floor floor, ulong seed, Action<string> count, Action<string, ulong, int> bad)
    {
        var s = floor.Storey;
        if (LightsOut.Is(floor))
        {
            var stands = Tower.Part<LightsOut>().StandsOn(floor);
            count($"dark {s.Trick}");
            count($"dark with goal {floor.Plan.Goal}");
            count($"dark with {stands.Count} candlesticks");
            Furnished(stands);
            return;
        }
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
            Furnished(spots);
        }

        void Furnished(IReadOnlyList<Furniture.Spot> spots)
        {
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
            if (spots.Where(p => !p.Ordinary).Any(p => !s.Chests.TrueForAll(c => Math.Abs(c.X - p.X) + Math.Abs(c.Y - p.Y) > 4)))
            {
                bad("furniture at a chest", seed, floor.Number);
            }
            if (all.Exists(t => s.Body.Contains(t) || s.M[t] != Storey.Floor || StoreyDraw.Own(s, t) || s.Kind[t] != 0))
            {
                bad("furniture on something else", seed, floor.Number);
            }
            s.Body.UnionWith(all);
            s.Whole(out _);
        }
    }

    // a blow that lands on a floor without light: on whom, and how much light is there
    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (Lab.Has("TRICKSAY") && Tower.Here is { } floor && LightsOut.Is(floor))
        {
            Tower.Say($"NIGHT blow at {(int)target.GameType:X2} {target.X - floor.ToWorldX(0)},{target.Y - floor.ToWorldY(0)}, light {Tower.Part<LightsOut>().LightAt(target.X + 8 - floor.ToWorldX(0), target.Y + 10 - floor.ToWorldY(0)):0.0}, {(blow.Cancel ? "does nothing" : "counts")}");
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (Lab.Has("TRICKSAY") && LightsOut.Is(floor))
        {
            Tower.Say($"NIGHT beaten {(int)foe.GameType:X2}");
        }
    }

    private bool _drawn;
    private int _hits;

    public override void Begin(bool resumed)
    {
        Haunted.Only = Lab.Number("HAUNT", 0);
        LightsOut.Only = Lab.Number("DARK", 0);
        if (Lab.Has("TRICKS"))
        {
            Options.SetTricks(Tower.Context, Lab.Number("TRICKS", 0));
            GeraldCalls.Pretend = true;
            GeraldCalls.Always_ = Lab.Has("RING");
            Tower.Part<Crooked>().Tilts = Lab.Number("TILT", 0);
        }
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
        foreach (var at in Lab.List("HEAVY"))   // (a heavy blow at these frames)
        {
            if (at[0] == Tower.Frame)
            {
                Crooked.Heavy("the lab");
            }
        }
        if (Lab.Has("RING") && Lab.Number("CLICK", -1) is var click and > 0 && Tower.Frame % click == 0)
        {
            Tower.Part<GeraldCalls>().Click(false);
        }
        if (Lab.Number("TRICKSAY", 0) is > 0 and var every && Tower.Frame % every == 0)
        {
            Tower.Say($"TRICK {Tower.Frame} {floor.Number} {floor.Storey.Trick}: {haunted.Told}, ghost {haunted.Ghost}, Link {floor.LinkAt}, hearts {Game.Link.Health}, free {Enumerable.Range(0, 16).Count(k => Game.Memory.Get_sprite_state(k) == 0)}, can {string.Join(" ", haunted.SpotsOf(floor).Select(p => $"{p.X},{p.Y}:{(Game.World.CanLift(floor.ToWorldX(p.X * 8 + 8), floor.ToWorldY(p.Y * 8 + 8)) ? 1 : 0)}{Game.Memory.Get_dung_bg2_attr_table(p.Y * 64 + p.X):X2}"))}");
        }
        if (Tower.Here == floor && LightsOut.Is(floor) && Lab.Number("TRICKSAY", 0) is > 0 and var often && Tower.Frame % often == 0)
        {
            Tower.Say($"NIGHT {Tower.Frame} {floor.Number} {floor.Storey.Trick}: {Tower.Part<LightsOut>().Told}, Link {floor.LinkAt}, hearts {Game.Link.Health}");
        }
        if (Lab.Number("SOLVE", 0) == Tower.Frame && Tower.Frame > 0)
        {
            Tower.Part<Goals>().OpenFor(floor);
        }
        if (Lab.Number("KINDLE", 0) > 0 && Tower.Frame == Lab.Number("KINDLE", 0) && LightsOut.Is(floor))
        {
            // he stands under the first candlestick that has room there, and strikes
            var stand = Tower.Part<LightsOut>().StandsOn(floor).FirstOrDefault(p => Enumerable.Range(0, 6).All(k => floor.Storey.At(p.X + k % 2, p.Y + 2 + k / 2) == Storey.Floor));
            (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(stand.X * 8), floor.ToWorldY(stand.Y * 8 + 10));
            Game.Link.Facing = Facing.Up;
            Tower.Say($"KINDLE at {stand.X},{stand.Y}");
        }
        if (!Lab.Has("BAT"))
        {
            return;
        }
        Robot.Keys = 0;
        var (lx, ly) = floor.LinkAt;
        if (LightsOut.Is(floor) && Game.Link.SwordFrames == 0)
        {
            foreach (var foe in Game.Actors.Sprites.Where(f => f.Exists && f.Kind == ActorKind.Enemy && Math.Abs(f.X - Game.Link.X) < 34 && Math.Abs(f.Y - Game.Link.Y - 6) < 34))
            {
                int ax = foe.X - Game.Link.X, ay = foe.Y - Game.Link.Y - 6;
                Game.Link.Facing = Math.Abs(ax) > Math.Abs(ay) ? ax > 0 ? Facing.Right : Facing.Left : ay > 0 ? Facing.Down : Facing.Up;
                Robot.Keys = Tower.Frame % 12 < 3 ? 1 : 0;
            }
        }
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
        foreach (var (name, moment) in GeraldCalls.Album())
        {
            Write("call_" + name, new ModImage(GeraldCallsArt.Wide, GeraldCallsArt.High, GeraldCallsArt.Draw(moment)));
        }
        Write("fit", new ModImage(500, 300, GeraldCallsArt.Fit(GeraldCallsArt.Draw(GeraldCalls.Album().First().Moment), 500, 300)));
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
