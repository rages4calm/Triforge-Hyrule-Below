using Triforge.Api;

namespace HyruleBelow;

internal sealed partial class Garden
{
    private enum Good { Potion, Arrows, Bombs, Heart }

    // room pixels on a boss's platform (Storeys.Roof leaves these places free)
    private static readonly (int X, int Y) s_bed = (344, 242), s_rug = (130, 392), s_keeper = (192, 370);
    private const int GapLeft = 232, GapRight = 264, GapTop = 420;

    private static readonly string[] s_welcome = ["Everything is fresh today.", "No refunds. It is a long way down.", "I took the stairs too, once.", "Mind the edge. I never do."];
    private static readonly string[] s_thanks = ["A fine choice. The only one left.", "Pleasure doing business up here.", "Tell the others. There are no others."];
    private static readonly string[] s_nights = ["Good night. The tower stays where it is.", "Good evening. You slept through the day."];
    private static readonly string[] s_mornings = ["Good morning. Breakfast is not included.", "Good morning. The stairs are still there."];

    private readonly HashSet<TowerView.Level> _painted = new();
    private readonly List<IDisposable> _listening = new();
    private Person _keeper;
    private string _bubble;
    private int _bubbleAge, _sleep = -1, _show = -1, _push, _spoken;
    private Good _shown;
    private bool _near;          // A belongs to something of ours, not to the game
    private double _moved;       // by how many minutes he slept the clock on
    private float _fade = 1;

    /// Such a garden with everything in it stands here.
    public static bool StandsOn(Floor floor) => floor is { IsGarden: true } && (floor.Platform?.Grown ?? true);

    /// He sleeps, buys or chooses a floor: nobody else should want something from him now.
    public bool IsBusy => _sleep >= 0 || _show >= 0 || _lines != null;

    public override void Begin(bool resumed)
    {
        _painted.Clear();
        _moved = 0;
        _fade = Game.Graphics.Grade.Fade;
        Forget();
        _listening.Add(Game.Events.Input.Read.Subscribe(input =>
        {
            if (IsBusy)
            {
                input.Held = Buttons.None;
            }
            else if (_near && Tower.Playing)
            {
                input.Held &= ~Buttons.A;
            }
        }));
    }

    public override void End()
    {
        if (IsBusy)
        {
            Free();
        }
        Forget();
        foreach (var token in _listening)
        {
            token.Dispose();
        }
        _listening.Clear();
        _painted.Clear();
        Game.Time.Minutes -= _moved;
        _moved = 0;
    }

    private void Free()
    {
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Game.Graphics.Grade.Fade = _fade;
    }

    private void Forget()
    {
        _keeper = null;
        _bubble = null;
        _lines = null;
        (_sleep, _show, _push) = (-1, -1, 0);
        _near = false;
    }

    public override void Drawn(Floor floor)
    {
        if (StandsOn(floor))
        {
            Furnish(floor);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (floor.Kind == FloorKind.Garden && floor.Record.Notes.TryAdd("garden.hello", 1))
        {
            Tower.Announce("Floor 95. Last beds before the roof.");
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        _petals.Clear();
        if (IsBusy)
        {
            Free();
        }
        Forget();
    }

    // bed, rug and the lift's plate in the floor's own picture; nobody can fall out of a garden
    private void Furnish(Floor floor)
    {
        if (!_painted.Add(floor.Level))
        {
            return;
        }
        Paint(floor, GardenArt.Bed, s_bed);
        Paint(floor, GardenArt.Rug, s_rug);
        Paint(floor, GardenArt.Plate, LiftAt(floor));
        var storey = floor.Storey;
        for (int y = Storeys.Top + 17; y < 62; y++)
        {
            for (int x = 2; x < 62; x++)
            {
                bool open = storey.M[y * 64 + x] is Storey.Air or Storey.Pit;
                if (storey.Rim.Contains(y * 64 + x) || storey.Foot.Contains(y * 64 + x) || open && Beside(storey, x, y))
                {
                    floor.Tile(y * 64 + x, TileBehavior.Solid);
                }
            }
        }
    }

    // two tiles or less from the platform
    private static bool Beside(Storey storey, int x, int y)
    {
        for (int k = 0; k < 25; k++)
        {
            if (storey.M[(y + k / 5 - 2) * 64 + x + k % 5 - 2] == Storey.Floor)
            {
                return true;
            }
        }
        return false;
    }

    private static void Paint(Floor floor, GardenArt.Pad pad, (int X, int Y) at)
    {
        for (int i = 0; i < pad.Px.Length; i++)
        {
            if (pad.Px[i] != 0)
            {
                floor.Level.Px[(at.Y + i / pad.W) * 512 + at.X + i % pad.W] = pad.Px[i];
            }
        }
    }

    public override void Frame(Floor floor)
    {
        _near = false;
        if (IsBusy || Tower.Part<Gifts>().IsOffering)
        {
            return;
        }
        if (StandsOn(floor))
        {
            Furnish(floor);
            Peace(floor);
            if (_keeper is not { Exists: true })
            {
                _keeper = Game.Actors.Spawn(PersonId.BottleVendor, floor.ToWorldX(s_keeper.X), floor.ToWorldY(s_keeper.Y));
            }
            if (AtBed(floor) || AtShop(floor) || AtGap(floor))
            {
                return;
            }
        }
        AtLift(floor);
    }

    // a place to rest: nobody comes in here who wants to fight
    private static void Peace(Floor floor)
    {
        floor.Record.Waiting.Clear();
        foreach (var foe in Game.Actors.Sprites.Where(s => s.Exists && s.ModType == null && s.Kind is ActorKind.Enemy or ActorKind.Boss).ToArray())
        {
            foe.Remove();
        }
    }

    private static bool Close(Floor floor, int x, int y, int w, int h)
    {
        var (lx, ly) = floor.LinkAt;
        return lx + 8 >= x && lx + 8 < x + w && ly + 16 >= y && ly + 16 < y + h;
    }

    // A pressed at this thing; else only the hint
    private bool Asks(Floor floor, string hint, int x, int y)
    {
        if (Tower.Part<FirstEnding>().IsShown)
        {
            return false;
        }
        _near = true;
        var sign = GardenArt.Sign("A: " + hint, Numbers.White);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(x - sign.Width / 2), sign.Width), floor.ToWorldY(y), 3);
        return (Tower.Pressed & Buttons.A) != 0;
    }

    // ---- the bed

    private bool AtBed(Floor floor)
    {
        if (!Close(floor, s_bed.X - 16, s_bed.Y - 6, 62, 62))
        {
            return false;
        }
        if (Asks(floor, "Sleep", s_bed.X + 16, s_bed.Y - 16))
        {
            _sleep = 0;
            Game.Actors.AreHeld = true;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        return true;
    }

    private void Sleep(Floor floor)
    {
        int t = _sleep++;
        var link = Game.Link;
        if (t < 150)
        {
            link.Facing = Facing.Down;
            link.Pose = BodyPose.InBed;
            Game.Memory.link_x_coord = (ushort)floor.ToWorldX(s_bed.X + 8);
            Game.Memory.link_y_coord = (ushort)floor.ToWorldY(s_bed.Y + 6);
            Game.Graphics.DrawWorldInFront(GardenArt.Blanket, 0, floor.ToWorldX(s_bed.X + 2), floor.ToWorldY(s_bed.Y + 20), 3);
            if (t is > 16 and < 100)
            {
                int z = (t - 16) % 42;
                Game.Graphics.DrawWorldInFront(Numbers.Words("z", Numbers.White), 0, floor.ToWorldX(s_bed.X + 24 + (int)(4 * MathF.Sin(z * .15f))), floor.ToWorldY(s_bed.Y + 4 - z / 2), 3);
            }
        }
        Game.Graphics.Grade.Fade = _fade * (t < 40 ? 1 : t < 96 ? 1 - (t - 40) / 56f : t < 116 ? 0 : Math.Min(1, (t - 116) / 50f));
        if (t == 104)
        {
            Refresh();
            bool night = IsNight(out double now);
            double aim = night ? Game.Time.Sunrise + 1.2 : Game.Time.Sunset + 1;
            double minutes = ((aim - now + 24) % 24) * 60;
            Game.Time.Minutes += minutes;
            _moved += minutes;
            var words = night ? s_mornings : s_nights;
            Tower.Announce(words[_spoken++ % words.Length]);
        }
        if (t == 150)
        {
            link.Pose = null;
            var (x, y) = floor.NearestStand(s_bed.X + 8, s_bed.Y + 48);
            Game.Memory.link_x_coord = (ushort)floor.ToWorldX(x);
            Game.Memory.link_y_coord = (ushort)floor.ToWorldY(y - 8);
            Game.Sound.PlayEffect(SoundEffect.HeartRefill);
        }
        if (t >= 168)
        {
            _sleep = -1;
            Free();
            Tower.SaveSoon();
        }
    }

    private static bool IsNight(out double hour)
    {
        hour = Game.Time.Hour;
        return hour >= Game.Time.Sunset - .2 || hour < Game.Time.Sunrise;
    }

    /// All hearts and all magic.
    public static void Refresh()
    {
        Game.Memory.link_health_current = Game.Memory.link_health_capacity;
        Game.Link.Magic = Math.Max(Game.Link.Magic, 128);
    }

    // ---- the shop

    private static (Good What, int Price)[] Goods(Floor floor)
    {
        var dice = floor.Random("shop");
        int more = floor.Block * 5;
        return
        [
            (Good.Potion, dice.Range(6, 9) * 10 + more),
            dice.Chance(50) && Game.Items[ItemId.Bow].Level > 0 ? (Good.Arrows, dice.Range(3, 5) * 5 + more) : (Good.Bombs, dice.Range(4, 6) * 5 + more),
            (Good.Heart, dice.Range(14, 18) * 10 + 2 * more),
        ];
    }

    private static ModImage Picture(Good good) => Game.Items.ReceiptIcon(good switch
    {
        Good.Potion => ReceiptId.BottleWithRedPotion,
        Good.Arrows => ReceiptId.TenArrows,
        Good.Bombs => ReceiptId.TenBombs,
        _ => ReceiptId.HeartContainer,
    });

    private static string Name(Good good) => good switch { Good.Potion => "Red potion", Good.Arrows => "Ten arrows", Good.Bombs => "Ten bombs", _ => "One more heart" };

    private static bool Sold(Floor floor, int k) => (floor.Record.Notes.GetValueOrDefault("garden.sold") >> k & 1) != 0;

    private bool AtShop(Floor floor)
    {
        if (Close(floor, s_keeper.X - 14, s_keeper.Y - 14, 44, 32))
        {
            if (Asks(floor, "Talk", s_keeper.X + 8, s_keeper.Y - 16))
            {
                Speak(s_welcome[_spoken++ % s_welcome.Length]);
            }
            return true;
        }
        var goods = Goods(floor);
        for (int k = 0; k < 3; k++)
        {
            if (Sold(floor, k) || !Close(floor, s_rug.X + 4 + k * 32, s_rug.Y - 6, 32, 54))
            {
                continue;
            }
            if (Asks(floor, Name(goods[k].What), s_rug.X + 20 + k * 32, s_rug.Y + 38))
            {
                Buy(floor, k, goods[k].What, goods[k].Price);
            }
            return true;
        }
        return false;
    }

    private void Buy(Floor floor, int k, Good what, int price)
    {
        string no = Game.Link.Rupees < price ? "I also like money." : what switch
        {
            Good.Potion => Bottle() == null ? "All your bottles are full." : null,
            Good.Arrows => Game.Link.Arrows >= 30 ? "You carry enough arrows." : null,
            Good.Bombs => Game.Link.Bombs >= 10 ? "You carry enough bombs." : null,
            _ => Game.Link.MaxHealth >= 160 ? "More hearts would not fit." : null,
        };
        if (no != null)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            Speak(no);
            return;
        }
        Game.Link.Rupees -= price;
        floor.Record.Notes["garden.sold"] = floor.Record.Notes.GetValueOrDefault("garden.sold") | 1 << k;
        switch (what)
        {
            case Good.Potion:
                Bottle().Content = BottleContent.RedPotion;
                break;
            case Good.Arrows:
                Game.Link.Arrows += 10;
                break;
            case Good.Bombs:
                Game.Link.Bombs += 10;
                break;
            default:
                Game.Link.MaxHealth += 8;
                Game.Memory.link_health_current = Game.Memory.link_health_capacity;
                break;
        }
        (_shown, _show) = (what, 0);
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.ItemGet);
        Speak(s_thanks[_spoken++ % s_thanks.Length]);
        Tower.SaveSoon();
    }

    private static Bottle Bottle()
    {
        return Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.Empty) ?? Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.None);
    }

    // he holds up what he bought
    private void HoldUp()
    {
        Game.Link.Facing = Facing.Down;
        Game.Link.Pose = _shown == Good.Heart ? BodyPose.HoldingUpBothHands : BodyPose.HoldingUpOneHand;
        var picture = Picture(_shown);
        Game.Graphics.DrawWorldInFront(picture, 0, Game.Link.X + 8 - picture.Width / 2 - (_shown == Good.Heart ? 0 : 4), Game.Link.Y - picture.Height + 1, 3);
        if (++_show > 60)
        {
            _show = -1;
            Free();
        }
    }

    private void Speak(string text) => (_bubble, _bubbleAge) = (text, 0);

    // ---- the balcony

    private bool AtGap(Floor floor)
    {
        if (!Close(floor, GapLeft, GapTop, GapRight + 16 - GapLeft, 60))
        {
            _push = 0;
            return false;
        }
        bool leans = floor.LinkAt.Y >= GapTop + 8 && (Tower.Held & Buttons.Down) != 0;
        _push = leans ? _push + 1 : 0;
        if (Asks(floor, "Jump home", 256, GapTop - 16) || _push > 60)
        {
            Jump();
        }
        return true;
    }

    /// Over the edge and along his own tower down to the lawn.
    public void Jump()
    {
        Game.Sound.PlayEffect(SoundEffect.Fall);
        int high = Tower.Here.Number;
        Tower.Ride(new Journey(0, Way.Dive)
        {
            Place = Yard.Landing, Beside = true, Frames = Math.Min(420, 230 + 5 * high), SlowStart = .24f, SlowEnd = .24f,
            Done = () =>
            {
                Game.Sound.PlayEffect(SoundEffect.Land);
                Puff(Tower.Here);
                Tower.Announce(high > 10 ? "Ground floor. You skipped a few." : "Ground floor. That was quick.");
            },
        });
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.Here is { } floor)
        {
            if (_sleep >= 0)
            {
                Sleep(floor);
            }
            if (_show >= 0)
            {
                HoldUp();
            }
            if (StandsOn(floor))
            {
                Wares(floor);
                Bubble(floor);
            }
            Lift(floor);
        }
        Petals();
    }

    private void Wares(Floor floor)
    {
        var goods = Goods(floor);
        for (int k = 0; k < 3; k++)
        {
            int x = s_rug.X + 20 + k * 32;
            if (Sold(floor, k))
            {
                continue;
            }
            var picture = Picture(goods[k].What);
            Game.Graphics.DrawWorld(picture, 0, floor.ToWorldX(x - picture.Width / 2), floor.ToWorldY(s_rug.Y + 16 - picture.Height));
            var price = Numbers.Words(goods[k].Price.ToString(), Game.Link.Rupees >= goods[k].Price ? Numbers.White : 0xff9090f0);
            Game.Graphics.DrawWorld(price, 0, floor.ToWorldX(x - price.Width / 2), floor.ToWorldY(s_rug.Y + 21));
        }
    }

    private void Bubble(Floor floor)
    {
        if (_bubble == null)
        {
            return;
        }
        var sign = GardenArt.Sign(_bubble, Numbers.Gold);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(Math.Max(s_keeper.X + 8 - sign.Width / 2, 118)), sign.Width), floor.ToWorldY(s_keeper.Y - 32), 3);
        if (++_bubbleAge > 170 || !Close(floor, s_keeper.X - 90, s_keeper.Y - 70, 190, 150))
        {
            _bubble = null;
        }
    }
}
