using Triforge.Api;

namespace HyruleBelow;

/// Everything he finds: the chests and what is in them, what pots hide and foes drop, the great chest, the drop chest and
/// the chest on legs. A chest's content is in Floor.Plan.Loot as "chest.WHAT"; Record.Taken remembers it.
internal sealed class Loot : Part
{
    private const string Mark = "chest.";
    private readonly Dictionary<int, int> _extra = new();   // by floor: which of the room's chests is our first own one
    private readonly Dice _dice = new();
    private LegChest _legs;
    private string _say;
    private int _sayAt;
    private readonly Dictionary<int, ushort> _pots = new();   // by tile: what a pot still standing looks like; 0: lifted
    private Floor _opened;   // its picture from above still shows a closed chest

    /// How many chests of this floor he has not opened yet (the drop chest counts).
    public int Left(Floor floor) => Enumerable.Range(0, floor.Plan.Loot.Count).Count(i => floor.Plan.Loot[i].What.StartsWith(Mark) && (floor.Record.Taken >> i & 1) == 0);

    /// The floor whose drop chest lies under a hole of the floor above; 0: none in this block.
    public int DropFloor(Floor floor) => Tower.DropOf(floor.Block).Low;

    public override void Load()
    {
        _legs = new LegChest(this);
        Tower.Context.RegisterSprite(_legs);
        Game.Events.Player.ItemGiving.Subscribe(Giving);
        Game.Events.Sprites.PickingUp.Subscribe(Picking);
        Game.Events.Text.Showing.Subscribe(Telling);
    }

    public override void Begin(bool resumed)
    {
        _extra.Clear();
        _say = null;
        _opened = null;
        _told = false;
    }

    public override void End()
    {
        _say = null;
        _told = false;
    }

    private bool _told;   // what he holds up now is ours: a word or a line of ours says what it is

    // The game's own box about the thing he holds up: one text is enough. (With the tower's voice off, a tool keeps it.)
    private void Telling(MessageShowingArgs text)
    {
        if (_told && Tower.Climbing && Game.Memory.link_receiveitem_index + Game.Memory.link_pose_for_item != 0 && !text.HasChoice)
        {
            _told = false;
            text.Skip = true;
        }
    }

    // ---- the plan

    public override void Plan(Floor floor)
    {
        var r = floor.Random("loot");
        var storey = floor.Storey;
        bool treasure = floor.Kind == FloorKind.Treasure;
        for (int i = 0; i < storey.Chests.Count; i++)
        {
            int n = r.Below(100);
            bool blue = treasure && i == 0 && floor.Number is 24 or 44 or 64 or 84 && Tower.Climb.Rules >= 2;
            string what = floor.Blue is { } built ? BuildItems.Chests[built.At(Thing.Chest, storey.Chests[i])?.Kind ?? 0]
                : blue ? "blue"
                : treasure && i == storey.Chests.Count - 1 && Hearts(floor.Number) ? "container"
                : treasure ? n < 50 ? "supplies" : "rupees50"
                : n < 25 ? "rupees5" : n < 60 ? "rupees20" : n < 74 ? "rupees50" : n < 86 ? "heart" : "supplies";
            floor.Plan.Loot.Add(new PlannedFind { What = Mark + what, X = storey.Chests[i].X * 8, Y = storey.Chests[i].Y * 8 });
        }
        foreach (var (x, y, _) in storey.Finds)
        {
            floor.Plan.Loot.Add(new PlannedFind { What = Mark + "tool", X = x * 8, Y = y * 8 });
        }
        if (floor.Number == LegFloor())
        {
            PlanLegs(floor);
        }
    }

    // The hearts come slowly: a blue treasure's floor has none, a hard climb only two in all. (The bosses' are certain.)
    private static bool Hearts(int number) => Modes.IsHard ? number is 34 or 74 : Tower.Climb.Rules < 2 || number is not (24 or 44 or 64 or 84);

    private static int First(Floor floor) => Math.Max(0, floor.Plan.Loot.FindIndex(l => l.What.StartsWith(Mark)));

    public override void Define(Floor floor, RoomDefinition room)
    {
        _extra[floor.Number] = room.Chests.Count;
        foreach (var (x, y, what) in floor.Storey.Finds)
        {
            // (a great chest is an ordinary one for the game; Drawn puts the great one's picture over it)
            room.Objects[0].Add(RoomObject.Chest(what == "great" ? x + 1 : x, what == "great" ? y + 1 : y));
            room.Chests.Add(new RoomChest(ReceiptId.TwentyRupees));
        }
        if (floor.Record.Notes.ContainsKey("loot.pots"))
        {
            return;   // once per tower
        }
        var r = floor.Random("pots");
        bool heart = r.Chance(Modes.IsHard ? 15 : 40);
        foreach (var (x, y) in floor.Storey.Pots)
        {
            int n = r.Below(100);
            var kind = heart && n < 35 ? RoomSecretKind.Heart : n < 60 ? RoomSecretKind.GreenRupee : n < 72 ? RoomSecretKind.BlueRupee : n < 82 ? RoomSecretKind.SmallMagic : RoomSecretKind.Nothing;
            if (kind == RoomSecretKind.Heart)
            {
                heart = false;
            }
            if (kind != RoomSecretKind.Nothing)
            {
                room.Secrets.Add(new RoomSecret(x, y, kind));
            }
        }
    }

    // ---- chests

    public override void Drawn(Floor floor)
    {
        int first = First(floor);
        var storey = floor.Storey;
        for (int i = 0; i < storey.Chests.Count; i++)
        {
            if ((floor.Record.Taken >> first + i & 1) != 0)
            {
                Paint(storey.Chests[i].X, storey.Chests[i].Y, 2, 2, 0x14a4, 0x27);
            }
        }
        for (int i = 0; i < storey.Finds.Count; i++)
        {
            var (x, y, what) = storey.Finds[i];
            bool open = (floor.Record.Taken >> first + storey.Chests.Count + i & 1) != 0;
            if (what == "great")
            {
                Paint(x, y, 4, 3, open ? 0x14c4 : 0x14ac, (byte)(open ? 0x27 : 0x58 + Math.Min(5, _extra.GetValueOrDefault(floor.Number) + i)));
            }
            else if (open)
            {
                Paint(x, y, 2, 2, 0x14a4, 0x27);
            }
        }
    }

    /// The same for the picture from above: opened chests are open there too, the great one is great.
    public void Seen(Floor floor, ushort[] tiles)
    {
        int first = First(floor);
        var storey = floor.Storey;
        for (int i = 0; i < storey.Chests.Count + storey.Finds.Count; i++)
        {
            var (x, y, what) = i < storey.Chests.Count ? (storey.Chests[i].X, storey.Chests[i].Y, "") : storey.Finds[i - storey.Chests.Count];
            bool open = (floor.Record.Taken >> first + i & 1) != 0, great = what == "great";
            if (!open && !great)
            {
                continue;
            }
            var table = Game.Data.Assets.Get("kPredefinedTileData");
            int w = great ? 4 : 2, h = great ? 3 : 2, from = !great ? 0x14a4 : open ? 0x14c4 : 0x14ac;
            for (int k = 0; k < w * h; k++)
            {
                tiles[(y + k % h) * 64 + x + k / h] = BitConverter.ToUInt16(table, from + k * 2);
            }
        }
    }

    // tiles of the game's own table, column by column; now: also onto the screen while he stands there
    private static void Paint(int x, int y, int w, int h, int from, byte kind, bool now = false)
    {
        var table = Game.Data.Assets.Get("kPredefinedTileData");
        var m = Game.Memory;
        int at = m.vram_upload_offset >> 1;
        for (int i = 0; i < w; i++)
        {
            for (int j = 0; j < h; j++)
            {
                int tile = (y + j) * 64 + x + i;
                ushort word = BitConverter.ToUInt16(table, from + (i * h + j) * 2);
                m.Set_dung_bg2(tile, word);
                Machine.SetTileKind(tile, kind);
                if (now)
                {
                    int pos = tile * 2;
                    int to = (pos & 0x40) << 4 | (pos & 0x303f) >> 1 | (pos & 0xf80) >> 2;
                    m.Set_vram_upload_data(at++, (ushort)(to >> 8 | to << 8));
                    m.Set_vram_upload_data(at++, 0x100);
                    m.Set_vram_upload_data(at++, word);
                }
            }
        }
        if (now)
        {
            m.Set_vram_upload_data(at, 0xffff);
            m.vram_upload_offset = (ushort)(at * 2);
            m.nmi_load_bg_from_vram = 1;
        }
    }

    private void Giving(ItemGivingArgs gift)
    {
        _told = false;
        if (!Tower.Climbing || Tower.Here is not { Number: > 0 } floor || gift.Source.Kind != ItemSourceKind.Chest)
        {
            return;
        }
        var storey = floor.Storey;
        int chest = gift.Source.ChestIndex, own = chest - _extra.GetValueOrDefault(floor.Number, storey.Chests.Count);
        int i = chest < storey.Chests.Count ? chest : own >= 0 && own < storey.Finds.Count ? storey.Chests.Count + own : -1;
        i = i < 0 ? -1 : First(floor) + i;
        if (i < 0 || i >= floor.Plan.Loot.Count || !floor.Plan.Loot[i].What.StartsWith(Mark))
        {
            return;   // (somebody else's chest)
        }
        floor.Record.Taken |= 1ul << i;
        _opened = floor;
        if (floor.Platform is { } platform)
        {
            // (a floor that changes keeps its picture for good: the open chest goes into it at once)
            var (cx, cy) = i - First(floor) < storey.Chests.Count ? storey.Chests[i - First(floor)] : (storey.Finds[own].X, storey.Finds[own].Y);
            bool wide = i - First(floor) >= storey.Chests.Count && storey.Finds[own].What == "great";
            platform.Again(tiles => Seen(floor, tiles), Enumerable.Range(0, wide ? 12 : 4).Select(k => (cy + k / (wide ? 4 : 2)) * 64 + cx + k % (wide ? 4 : 2)));
        }
        if (own >= 0 && own < storey.Finds.Count && storey.Finds[own].What == "great")
        {
            Paint(storey.Finds[own].X, storey.Finds[own].Y, 4, 3, 0x14c4, 0x27, true);
        }
        string word, what = floor.Plan.Loot[i].What[Mark.Length..];
        (gift.Item, word) = what switch
        {
            "rupees5" => (ReceiptId.FiveRupees, "+5"),
            "rupees50" => (ReceiptId.FiftyRupees, "+50"),
            "heart" => (ReceiptId.Heart, "HEART"),
            "container" => (ReceiptId.HeartContainer, "+1 HEART"),
            "supplies" => Supplies(),
            "tool" => Tool(floor),
            "blue" => Blue(floor),
            _ => (ReceiptId.TwentyRupees, "+20"),
        };
        _told = what != "tool" || Options.Announcements;
        Word(word, what is "tool" or "container" or "blue");
        Tower.SaveSoon();
        Tower.Say($"chest {i} on floor {floor.Number}: {what} -> {word}");
    }

    private static (ReceiptId, string) Supplies()
    {
        bool arrows = Game.Items[ItemId.Bow].Has && (Game.Link.Bombs > 5 || Game.Link.Arrows < 10);
        return arrows ? (ReceiptId.TenArrows, "+10 ARROWS")
            : (ReceiptId.ThreeBombs, "+3 BOMBS");
    }

    // (the blue rupee's picture: a blue thing he holds up)
    private (ReceiptId, string) Blue(Floor floor)
    {
        if (Keepsakes.Find(floor) is not { } blue)
        {
            return (ReceiptId.OneHundredRupees, "+100");
        }
        (_say, _sayAt) = (blue.Line, Tower.Frame + 30);
        return (ReceiptId.FiveRupees, blue.Name);
    }

    private (ReceiptId, string) Tool(Floor floor)
    {
        if (Treasures.Of(floor) is { } find)
        {
            find.Extra?.Invoke();
            Game.Link.Magic = Math.Max(Game.Link.Magic, 128);   // (most of them want some: he can try it at once)
            (_say, _sayAt) = (find.Good, Tower.Frame + 30);
            return (find.Receipt, find.Name);
        }
        (_say, _sayAt) = ("You have everything already. So here is money.", Tower.Frame + 30);
        return (ReceiptId.OneHundredRupees, "+100");
    }

    private static void Word(string text, bool great = false)
    {
        Tower.Part<Numbers>().Show(text, great ? Numbers.Gold : Numbers.White, Game.Link.X + 8, Game.Link.Y - (great ? 20 : 14));
    }

    // ---- what lies on the floor

    private void Picking(PickingUpArgs args)
    {
        if (!Tower.Climbing || Tower.Here == null)
        {
            return;
        }
        string word = args.Type switch
        {
            SpriteId.GreenRupee => "+1",
            SpriteId.BlueRupee => "+5",
            SpriteId.RedRupee => "+20",
            SpriteId.Heart => "HEART",
            SpriteId.SmallMagic => "MAGIC",
            _ => null,
        };
        if (word != null)
        {
            Word(word);
        }
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (target.ModType == _legs)
        {
            blow.Cancel = true;
            _legs.Struck(target);
        }
        else if (target.Kind == ActorKind.Enemy && target.ModType == null)
        {
            target.PrizePack = 0;   // what he drops is up to us
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (pushed || foe.Kind != ActorKind.Enemy || foe.ModType != null || Captain.IsHisBomb(foe, floor))
        {
            return;
        }
        int x = foe.X, y = foe.Y, link = Crew.FewestHearts, most = Game.Link.MaxHealth;
        var day = DayTower.Is ? DayTower.Drop(floor) : ((int Heart, int Other)?)null;
        if (link <= most - 8 && !floor.Record.Notes.ContainsKey("loot.heart") && (day?.Heart ?? _dice.Next(100)) < (link <= most / 2 ? 60 : 25) / (Modes.IsHard ? 2 : 1))
        {
            floor.Record.Notes["loot.heart"] = 1;   // one for each floor and tower
            Throw(PickupId.Heart, x, y);
            return;
        }
        int n = day?.Other ?? _dice.Next(100);
        if (n < 12 && Game.Link.Magic < 100)
        {
            Throw(PickupId.SmallMagic, x, y);
        }
        else if (n < 30)
        {
            Throw(PickupId.BlueRupee, x, y);
        }
        else
        {
            Coins(x, y, n < 65 ? 1 : 2);
        }
    }

    /// Green coins hop out of a place of the world.
    public void Coins(int x, int y, int count)
    {
        for (int k = 0; k < count; k++)
        {
            Throw(PickupId.GreenRupee, x + (count > 1 ? (k * 2 - count + 1) * 5 : 0), y);
        }
    }

    public void Throw(PickupId what, int x, int y)
    {
        if (Tower.Here is not { } floor)
        {
            return;
        }
        // never over an edge
        var (sx, sy) = floor.NearestStand(x - floor.ToWorldX(0), y - floor.ToWorldY(0));
        Game.Pickups[what].Spawn(floor.ToWorldX(sx) + 4, floor.ToWorldY(sy) + 2, coin => coin.VelocityZ = 24);
    }

    // ---- the chest on legs

    /// Floor 7, or its neighbour when the drop chest is there.
    private static int LegFloor()
    {
        if (Tower.Blue != null)
        {
            return -1;
        }
        int low = Tower.DropOf(0).Low;
        return low == 7 ? 6 : 7;
    }

    private static void PlanLegs(Floor floor)
    {
        var storey = floor.Storey;
        var reach = LootPlaces.Reach(storey);
        var r = floor.Random("legs");
        for (int k = 0; k < 400; k++)
        {
            int x = r.Range(9, 53), y = r.Range(Storeys.Top + 12, 56);
            int far = Math.Abs(x - storey.Down.X) + Math.Abs(y - storey.Down.Y);
            if (far > 16 && reach[y * 64 + x] && reach[y * 64 + x + 1] && reach[y * 64 + x - 1] && reach[(y + 2) * 64 + x])
            {
                floor.Plan.Loot.Add(new PlannedFind { What = "legs", X = x * 8, Y = y * 8 });
                return;
            }
        }
    }

    public override void Resume(Floor floor)
    {
        if (floor.Plan.Loot.Exists(l => l.What == "legs"))
        {
            _legs.Picture(floor);
        }
    }

    public override void Ready(Floor floor)
    {
        if (!floor.Record.Notes.ContainsKey("loot.legs") && floor.Plan.Loot.Find(l => l.What == "legs") is { } at)
        {
            _legs.Picture(floor);
            _legs.Spawn(floor.ToWorldX(at.X), floor.ToWorldY(at.Y));
        }
    }

    /// It is caught: everything falls out, once per tower.
    public void Caught(Sprite chest)
    {
        if (Tower.Here is not { } floor)
        {
            return;
        }
        floor.Record.Notes["loot.legs"] = 1;
        int x = chest.X, y = chest.Y;
        chest.Remove();
        Throw(PickupId.RedRupee, x, y);
        Throw(PickupId.BlueRupee, x - 12, y + 6);
        Throw(PickupId.BlueRupee, x + 12, y + 6);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Tower.Part<Numbers>().Show("GOT IT!", Numbers.Gold, x + 8, y - 10);
        (_say, _sayAt) = ("That chest is now out of work. And out of coins.", Tower.Frame + 60);
        Tower.SaveSoon();
    }

    // ---- each visit

    public override void Frame(Floor floor)
    {
        if (_say != null && Tower.Frame >= _sayAt)
        {
            Treasures.Later?.Invoke();
            Treasures.Later = null;
            Tower.Announce(_say);
            _say = null;
        }
        Pots(floor);
        // through the right hole he can see it: one hint, once per tower
        var drop = Tower.DropOf(floor.Block);
        if (drop.Low > 0 && floor.Number == drop.Low + 1 && !Tower.Climb.Notes.ContainsKey("loot.hint" + floor.Block))
        {
            var (x, y) = floor.NearestLink(drop.HoleX * 8 + drop.HoleW * 4, drop.HoleY * 8 + drop.HoleH * 4);
            if (Math.Abs(x + 8 - (drop.HoleX * 8 + drop.HoleW * 4)) < 52 && Math.Abs(y + 12 - (drop.HoleY * 8 + drop.HoleH * 4)) < 52)
            {
                Tower.Climb.Notes["loot.hint" + floor.Block] = 1;
                Tower.Announce("A chest right below this hole. There is no other way to it. Just saying.");
            }
        }
    }

    // where a pot was lifted the game leaves a grey plate: here the floor goes on
    private void Pots(Floor floor)
    {
        var m = Game.Memory;
        foreach (var (x, y) in floor.Storey.Pots)
        {
            int at = y * 64 + x;
            if (!_pots.TryGetValue(at, out ushort pot))
            {
                _pots[at] = m.Get_dung_bg2(at);
                continue;
            }
            if (pot == 0 || m.Get_dung_bg2(at) == pot)
            {
                continue;
            }
            _pots[at] = 0;
            int up = m.vram_upload_offset >> 1;
            for (int k = 0; k < 4; k++)
            {
                int tx = x + (k & 1), ty = y + (k >> 1), like = Like(floor.Storey, tx, ty);
                if (like < 0)
                {
                    continue;
                }
                ushort word = m.Get_dung_bg2(like);
                int tile = ty * 64 + tx, pos = tile * 2, to = (pos & 0x40) << 4 | (pos & 0x303f) >> 1 | (pos & 0xf80) >> 2;
                m.Set_dung_bg2(tile, word);
                m.Set_vram_upload_data(up++, (ushort)(to >> 8 | to << 8));
                m.Set_vram_upload_data(up++, 0x100);
                m.Set_vram_upload_data(up++, word);
            }
            m.Set_vram_upload_data(up, 0xffff);
            m.vram_upload_offset = (ushort)(up * 2);
            m.nmi_load_bg_from_vram = 1;
        }
    }

    // The floor's word at this place of its pattern (it repeats every four tiles): the one most of the game's own tiles have
    // there. Not from tiles that are drawn here (they may crumble or change): for the game they are empty, a black hole.
    private static int Like(Storey s, int x, int y)
    {
        var m = Game.Memory;
        var words = new Dictionary<ushort, (int Count, int At)>();
        for (int t = (y & 3) * 64 + (x & 3); t < 4096; t += (t & 63) + 4 < 64 ? 4 : 256 - (t & 60))
        {
            ushort word = m.Get_dung_bg2(t);
            if (s.M[t] != Storey.Floor || StoreyDraw.Own(s, t) || s.Body.Contains(t) || s.Rim.Contains(t) || word == Machine.NoTile)
            {
                continue;
            }
            words[word] = (words.GetValueOrDefault(word).Count + 1, t);
        }
        return words.Count == 0 ? -1 : words.Values.MaxBy(w => w.Count).At;
    }

    public override void Arrive(Floor floor, Way way)
    {
        _pots.Clear();
        if (_opened != null && _opened != floor)
        {
            if (_opened.Platform == null)
            {
                _opened.ForgetPicture();   // the builder makes a new one
            }
            _opened = null;
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        floor.Record.Notes["loot.pots"] = 1;
        _legs.Forget();
    }
}
