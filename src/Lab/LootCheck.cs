using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_LOOT=n: says where the special chests of this tower are, and checks n towers: has every block its drop chest, every
/// treasure floor its great chest? HB_LOOTGO=frame:what jumps to it.
internal sealed class LootCheck : Part
{
    public override void Begin(bool resumed)
    {
        if (Lab.Has("SHAKES"))   // HB_SHAKES=1: the tower cannot help against motion smoothing here
        {
            InBetween.Break();
        }
        Treasures.Only = Lab.Number("FIND", -1);   // HB_FIND=k: the chests hold the k-th find; HB_USE=frame: he takes it in hand
        // HB_FREED=1: all the captives are free; HB_BLUE=jar,lamp: blue treasures he has; HB_MODE=1 Walk, 2 One Breath
        if (Lab.Has("FREED"))
        {
            Tower.Context.Settings.Set("keep.people", "fletcher,banker,priest,trader");
        }
        if (Lab.Has("BLUE"))
        {
            Tower.Context.Settings.Set("keep.blue", Lab.Text("BLUE"));
        }
        if (Lab.Has("MODE"))
        {
            Modes.Set(Tower.Climb, (Mode)Lab.Number("MODE", 0));
        }
        int towers = Lab.Number("LOOT", 0);
        if (towers == 0)
        {
            return;
        }
        var looks = Storeys.TenLooks.Split(',');
        int none = 0, poor = 0;
        for (int t = 0; t < towers; t++)
        {
            ulong seed = Tower.Climb.Seed + (ulong)t;
            for (int block = 0; block < 1; block++)
            {
                var drop = LootPlaces.DropOf(seed, block, looks);
                none += drop.Low == 0 ? 1 : 0;
                var four = LootPlaces.Furnish(Storeys.Make(seed, block * 10 + 4, looks), seed, block * 10 + 4, looks);
                poor += four.Finds.Count == 0 ? 1 : 0;
                if (t < 6)
                {
                    Tower.Say($"LOOT seed {seed}: {drop}; floor 4 ({four.Name}) {string.Join(" ", four.Finds)}, {four.Chests.Count} small");
                }
            }
        }
        Tower.Say($"LOOT: {towers} towers, first block: {none} without a drop chest, {poor} without a great chest");
    }

    public override void Always()
    {
        if (Tower.Here is not { } here)
        {
            return;
        }
        // HB_CHASE=frame: he runs after the chest on legs
        if (Lab.Has("CHASE") && Tower.Frame > Lab.Number("CHASE", 0))
        {
            Robot.Keys = 0;
            foreach (var sprite in Game.Actors.Sprites)
            {
                if (sprite.ModType is LegChest)
                {
                    int dx = sprite.X - Game.Link.X, dy = sprite.Y - Game.Link.Y - 4;
                    Robot.Keys = (dx > 2 ? 128 : dx < -2 ? 64 : 0) | (dy > 2 ? 32 : dy < -2 ? 16 : 0);
                    if (Math.Abs(dx) + Math.Abs(dy) < 26 && Tower.Frame % 12 < 3)
                    {
                        Robot.Keys |= 1;
                    }
                }
            }
        }
        if (Treasures.Only >= 0 && Tower.Frame == Lab.Number("USE", -1))
        {
            var find = Treasures.At(Treasures.Only);
            Tower.Say($"FIND {find.Name}: has {find.Has()}, shield {Game.Memory.link_shield_type}, armour {Game.Memory.link_armor}, magic {Game.Link.Magic}, arrows {Game.Link.Arrows}");
            if (Enum.TryParse<ItemId>(find.Receipt.ToString().Replace("BowAndArrows", "Bow").Replace("BowAndSilverArrows", "Bow"), out var id))
            {
                Game.Items[id].Equip();
            }
        }
        foreach (string entry in Lab.Text("LOOTGO").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = entry.Split(':');
            if (Tower.Frame != int.Parse(w[0]))
            {
                continue;
            }
            var drop = Tower.DropOf(here.Block);
            if (w[1] == "hole" && drop.Low > 0)
            {
                var up = Tower[drop.Low + 1];
                var (x, y) = up.NearestStand(drop.HoleX * 8 + drop.HoleW * 4 - 8, (drop.HoleY + drop.HoleH + 1) * 8);
                Tower.Go(up.Number, x, y);
            }
            else if (w[1] == "up")   // one floor up; "below": the picture of the floor under him, as he sees it from up there
            {
                var (x, y) = Tower[here.Number + 1].Entry;
                Tower.Go(here.Number + 1, x, y);
            }
            else if (w[1] == "below" && Tower[here.Number - 1] is { } low)
            {
                File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"below_{low.Number}_{Tower.Frame}.raw"), System.Runtime.InteropServices.MemoryMarshal.AsBytes<uint>(low.Level.Px).ToArray());
                Tower.Say($"BELOW {low.Number} ({low.Storey.Name}, {low.Storey.Trick}, changes {low.Platform != null}): taken {low.Record.Taken:X}, chests {string.Join(" ", low.Storey.Chests)}");
            }
            else if (w[1] == "drop" && drop.Low > 0)
            {
                Tower.Go(drop.Low, (drop.X + drop.W / 2 - 1) * 8, (drop.Y + 3) * 8);
            }
            else if (w[1] == "cage")
            {
                Tower.Say("cage: " + (here.Plan.Loot.Find(l => l.What == "captive") is { } cage ? $"{cage.X},{cage.Y}" : "NONE"));
                if (here.Plan.Loot.Find(l => l.What == "captive") is { } it)
                {
                    Tower.Go(here.Number, it.X, it.Y + 16);
                }
            }
            else if (w[1] == "great")
            {
                var four = Tower[here.Block * 10 + 4];
                Tower.Go(four.Number, (four.Storey.Finds[0].X + 1) * 8, (four.Storey.Finds[0].Y + 4) * 8);
            }
            else if (w[1] == "chest" && here.Storey.Chests.Count > 0)
            {
                Tower.Go(here.Number, here.Storey.Chests[0].X * 8, (here.Storey.Chests[0].Y + 2) * 8);
            }
            else if (w[1] == "pot")
            {
                // below the first pot that hides something and has a free place under it
                foreach (var secret in here.Definition.Secrets)
                {
                    if (here.StandTile(secret.X, secret.Y + 2))
                    {
                        Tower.Say($"POT {secret.X},{secret.Y}: {secret.Kind}, of {here.Storey.Pots.Count} pots {here.Definition.Secrets.Count} hide something");
                        Tower.Go(here.Number, secret.X * 8, (secret.Y + 1) * 8);
                        break;
                    }
                }
            }
            else if (w[1] == "legs")
            {
                foreach (int f in new[] { 7, 6 })
                {
                    if (Tower[f].Plan.Loot.Find(l => l.What == "legs") is { } legs)
                    {
                        var (x, y) = Tower[f].NearestStand(legs.X, legs.Y + 64);
                        Tower.Go(f, x, y);
                        break;
                    }
                }
            }
        }
    }
}
