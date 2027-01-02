using Triforge.Api;

namespace HyruleBelow;

/// Four people sit in cages on the way up (floors 17, 37, 57 and 77). Whoever is free stands in every garden from then on, in
/// every climb, and helps; and one light more burns in the land below at night.
internal sealed class Captives : Part
{
    public override bool OnlyInHundred => true;

    private sealed record Captive(string Id, int Floor, SpriteId Look, string Thanks, string[] Says);

    private static readonly Captive[] s_all =
    [
        new("fletcher", 17, SpriteId.RunningMan, "Free! I make arrows. Look for me in the gardens.", ["Arrows and bombs are full again. No, really, take them.", "I sleep better near the edge now."]),
        new("banker", 37, SpriteId.Innkeeper, "Free! I had an inn once. In every garden I owe you something.", ["Fifty rupees for my rescuer. Once per garden.", "I count the floors. It helps me sleep."]),
        new("priest", 57, SpriteId.UncleAndPriest, "Bless you. Bring me an empty bottle in the gardens.", ["A fairy for your bottle. She likes the view.", "One fairy per garden. She has friends."]),
        new("trader", 77, SpriteId.SweepingLady, "At last! I know that seller. He'll give you a fair price now.", ["I told him: a fifth less for you. He cried.", "He still thinks he makes the rules here."]),
    ];

    private const string Is = "captives.";
    private static readonly (int X, int Y)[] s_places = [(144, 264), (208, 264), (288, 384), (112, 328)];   // in a garden
    private readonly Dictionary<string, ModImage> _looks = new();
    private string _bubble;
    private int _bubbleAge, _open;
    private readonly bool[] _near = new bool[Crew.Most];
    private IDisposable _listening;

    /// The seller asks a fifth less.
    public static bool Haggles => Keepsakes.IsFreed("trader");

    /// He was let out in this very climb (a tower in which nobody has friends from other climbs).
    public static bool IsFreedHere(string who) => Array.Find(s_all, c => c.Id == who) is { } captive && Tower.Climb.Floors.TryGetValue(captive.Floor, out var record) && record.Notes.ContainsKey(Is + "opened");

    /// How many lights more there are below.
    public static int Freed => s_all.Count(c => Keepsakes.IsFreed(c.Id));

    private static Captive At(Floor floor) => Array.Find(s_all, c => c.Floor == floor.Number);

    private static PlannedFind Cage(Floor floor) => floor.Plan.Loot.Find(l => l.What == "captive");

    private static bool Sits(Floor floor, Captive who) => who != null && !floor.Record.Notes.ContainsKey(Is + "free");

    public override void Begin(bool resumed)
    {
        Forget();
        _listening = Crew.Listen((input, _, who) =>
        {
            if (_near[who] && Tower.Playing)
            {
                input.Held &= ~Buttons.A;
            }
        });
    }

    public override void End()
    {
        Forget();
        _listening?.Dispose();
        _listening = null;
    }

    private void Forget()
    {
        (_bubble, _open) = (null, 0);
        Array.Clear(_near);
    }

    // the cage: on firm, bare ground with room all round it, away from the stairs
    public override void Plan(Floor floor)
    {
        if (At(floor) == null || Tower.Climb.Rules < 2)
        {
            return;
        }
        var storey = floor.Storey;
        var reach = LootPlaces.Reach(storey);
        var r = floor.Random("captive");
        (int X, int Y)? found = null;
        for (int k = 0; k < 900 && found == null; k++)
        {
            int x = r.Range(9, 52), y = r.Range(Storeys.Top + 12, 54);
            bool free = Math.Abs(x - storey.Down.X) + Math.Abs(y - storey.Down.Y) > 14;
            for (int i = 0; i < 48 && free; i++)
            {
                int tx = x - 2 + i % 6, ty = y - 2 + i / 6;   // 6 x 8 tiles
                free = storey.At(tx, ty) == Storey.Floor && !storey.Body.Contains(ty * 64 + tx) && !storey.Rim.Contains(ty * 64 + tx) && !storey.Solid.Contains(ty * 64 + tx) && storey.Kind[ty * 64 + tx] == 0;
            }
            free = free && reach[(y + 3) * 64 + x] && floor.Plan.Loot.TrueForAll(l => Math.Abs(l.X / 8 - x) + Math.Abs(l.Y / 8 - y) > 6)
                && (Tower.Part<Goals>().SetupOf(floor) is not { } set || set.Lamps.Concat(set.Plates).Append(set.Key).Append(set.Target).Append(set.Block ?? (0, 0)).All(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) > 6));
            if (free)
            {
                found = (x, y);
            }
        }
        if (found is { } at)
        {
            floor.Plan.Loot.Add(new PlannedFind { What = "captive", X = at.X * 8, Y = at.Y * 8 });
            floor.Plan.Places.RemoveAll(p => Math.Abs(p.X - at.X * 8) < 28 && Math.Abs(p.Y - at.Y * 8) < 28);
        }
    }

    public override void Drawn(Floor floor)
    {
        Forget();
        if (Sits(floor, At(floor)) && Cage(floor) is { } cage)
        {
            Bars(floor, cage.X, cage.Y, true);
        }
        for (int k = 0; k < s_all.Length && Garden.StandsOn(floor); k++)
        {
            if (Keepsakes.IsFreed(s_all[k].Id))
            {
                Bars(floor, s_places[k].X, s_places[k].Y, true);   // (nobody walks through his friends)
            }
        }
    }

    private static void Bars(Floor floor, int x, int y, bool on)
    {
        for (int k = 0; k < 4; k++)
        {
            floor.Tile((y / 8 + k / 2) * 64 + x / 8 + k % 2, on ? TileBehavior.Solid : null);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        _bubble = null;
        if (Sits(floor, At(floor)) && Cage(floor) != null && Tower.Climb.Notes.TryAdd(Is + "told", 1))
        {
            Tower.Announce("Somebody up here did not take the stairs by choice.");
        }
    }

    private static bool Close(Floor floor, int x, int y, int far)
    {
        var (lx, ly) = floor.LinkAt;
        return Math.Abs(lx - x) < far && Math.Abs(ly + 8 - y) < far;
    }

    private bool Asks(Floor floor, string hint, int x, int y)
    {
        if (Tower.Part<FirstEnding>().IsShown || Tower.Part<Garden>().IsBusy || Tower.Part<Gifts>().IsOffering)
        {
            return false;
        }
        _near[Crew.Now] = true;
        var sign = GardenArt.Sign("A: " + hint, Numbers.White);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(x + 8 - sign.Width / 2), sign.Width), floor.ToWorldY(y - 30), 3);
        return (Tower.Pressed & Buttons.A) != 0;
    }

    public override void Frame(Floor floor)
    {
        Array.Clear(_near);
        if (At(floor) is { } captive && Sits(floor, captive) && Cage(floor) is { } cage)
        {
            if (_open > 0)
            {
                if (++_open > 110)
                {
                    floor.Record.Notes[Is + "free"] = 1;
                    Bars(floor, cage.X, cage.Y, false);
                    Tower.SaveSoon();
                }
            }
            else if (Crew.Is(() => Crew.IsGuest && Close(floor, cage.X, cage.Y, 27) && Asks(floor, "Open the cage", cage.X, cage.Y)))
            {
                _open = 1;
                Game.Sound.PlayEffect(SoundEffect.Secret);
                Keepsakes.Free(captive.Id);
                floor.Record.Notes[Is + "opened"] = 1;
                Tower.Announce(captive.Thanks);
                Tower.Part<Garden>().Puff(floor);
            }
        }
        if (Garden.StandsOn(floor))
        {
            Crew.Each(Help, floor);
        }
    }

    private void Help(Floor floor)
    {
        if (!Crew.IsGuest)
        {
            return;
        }
        for (int k = 0; k < s_all.Length; k++)
        {
            var who = s_all[k];
            var (x, y) = s_places[k];
            if (!Keepsakes.IsFreed(who.Id) || !Close(floor, x, y, 24) || Jukebox.IsFaced(floor))
            {
                continue;
            }
            if (Asks(floor, "Talk", k == 0 ? x - 16 : x, y))   // (the jukebox stands to his right)
            {
                bool first = floor.Record.Notes.TryAdd(Is + who.Id, 1);
                if (first && !Gives(who.Id))
                {
                    floor.Record.Notes.Remove(Is + who.Id);
                    first = false;
                    Say("Come back with an empty bottle.");
                    return;
                }
                Say(who.Says[first ? 0 : 1]);
                Tower.SaveSoon();
            }
            return;
        }
    }

    private static bool Gives(string who)
    {
        switch (who)
        {
            case "fletcher":
                Game.Link.Arrows = Game.Items[ItemId.Bow].Has ? Math.Max(Game.Link.Arrows, Wares.MostArrows) : Game.Link.Arrows;
                Game.Link.Bombs = Math.Max(Game.Link.Bombs, Wares.MostBombs);
                break;
            case "banker":
                Game.Link.Rupees += 50;
                break;
            case "priest":
                if (Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.Empty) is not { } bottle)
                {
                    return false;
                }
                bottle.Content = BottleContent.Fairy;
                break;
        }
        Game.Sound.PlayEffect(SoundEffect.ItemGet);
        return true;
    }

    private void Say(string text) => (_bubble, _bubbleAge) = (text, 0);

    // ---- what is seen

    private ModImage Look(Captive who)
    {
        if (!_looks.TryGetValue(who.Id, out var look))
        {
            try
            {
                look = Game.Sprites[who.Look].Pictures.Frame(0)?.Image;
            }
            catch (Exception e)
            {
                Tower.Say($"no picture of {who.Look}: {e.Message}");
            }
            _looks[who.Id] = look;
        }
        return look;
    }

    private void Stand(Floor floor, Captive who, int x, int y)
    {
        if (Look(who) is { } look)
        {
            int nod = (Tower.Frame + x) % 140 < 8 ? 1 : 0;
            Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX(x + 8 - look.Width / 2), floor.ToWorldY(y + 15 - look.Height + nod), floor.ToWorldY(y) + 14);
        }
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        if (At(floor) is { } captive && Sits(floor, captive) && Cage(floor) is { } cage)
        {
            // open: he hops twice and is off to the gardens
            int hop = _open > 0 ? (int)(7 * Math.Abs(MathF.Sin(_open * .16f))) : 0;
            if (_open < 90 || _open % 4 < 2)
            {
                Stand(floor, captive, cage.X, cage.Y - hop);
            }
            var bars = s_cage[_open > 0 ? 1 : 0] ??= MakeCage(_open > 0);
            Game.Graphics.DrawWorldStanding(bars, 0, floor.ToWorldX(cage.X - 4), floor.ToWorldY(cage.Y - 12), floor.ToWorldY(cage.Y) + 15);
        }
        if (!Garden.StandsOn(floor))
        {
            return;
        }
        for (int k = 0; k < s_all.Length; k++)
        {
            if (Keepsakes.IsFreed(s_all[k].Id))
            {
                Stand(floor, s_all[k], s_places[k].X, s_places[k].Y);
                if (_bubble != null && Crew.Is(f => Close(f, s_places[k].X, s_places[k].Y, 60), floor))
                {
                    var sign = GardenArt.Sign(_bubble, Numbers.Gold);
                    Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(s_places[k].X + 8 - sign.Width / 2), sign.Width), floor.ToWorldY(s_places[k].Y - 46), 3);
                }
            }
        }
        if (++_bubbleAge > 170)
        {
            _bubble = null;
        }
    }

    private static readonly ModImage[] s_cage = new ModImage[2];

    // 24 x 28: a roof, a floor and bars between; open: the middle ones are gone
    private static ModImage MakeCage(bool open)
    {
        uint line = GardenArt.C(32, 28, 40), iron = GardenArt.C(128, 128, 152), shine = GardenArt.C(208, 208, 224), gold = GardenArt.C(232, 184, 72);
        var pad = new GardenArt.Pad(24, 28);
        pad.Box(10, 0, 4, 3, gold).Box(1, 3, 22, 5, line).Box(2, 4, 20, 2, shine).Box(2, 6, 20, 1, iron).Box(1, 24, 22, 4, line).Box(2, 25, 20, 2, iron);
        for (int x = 2; x < 22; x += 4)
        {
            if (!open || x is 2 or 18)
            {
                pad.Box(x, 8, 2, 16, line).Box(x, 8, 1, 16, shine);
            }
        }
        if (!open)
        {
            pad.Box(10, 14, 4, 4, gold).Box(11, 16, 1, 1, line);
        }
        return pad.Image();
    }
}
