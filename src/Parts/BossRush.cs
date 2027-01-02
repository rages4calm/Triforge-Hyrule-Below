using Triforge.Api;

namespace HyruleBelow;

/// The boss rush: the nine big bosses and the one on the roof, one after the other, with a clock. The floors and the fights
/// are the ordinary ones. What is his own here:
///  - he comes to each boss as a climber would: level, hearts and sword of that floor (Fit);
///  - after each one the garden, a gift, some of his hearts, and the lift goes straight to the next (GardenRush.cs);
///  - the clock runs while a boss can be fought, and waits everywhere else: the garden is a breath, not a loss of time;
///  - out of hearts he is back before the same boss in two seconds, with all hearts, and the boss is whole again. The clock
///    has not stopped: the time of the lost fight is the price, and nobody walks anywhere for it. (On the roof only the act
///    begins again: fourteen blows from the start would punish the one mistake that comes last.)
///  - who falls off lands in a net, pays a heart and stands before a boss who has kept his wounds, as in the climb.
/// What belongs to the story of a climb stays out: no captives, no purse, no ending. Best times are in the settings, never
/// from a rush with help or a replay. BossRush.Page.cs: the clock's plate and the page at the end.
internal sealed partial class BossRush : Part
{
    public const int First = 10, Roof = 100;

    // so good is a climber when he gets there (the fights were proven with these)
    private static readonly int[] s_levels = [5, 7, 10, 12, 14, 16, 18, 20, 23, 25];

    // the climb's notes: the frames he has fought on each of the ten floors
    private static readonly string[] s_time = [.. Enumerable.Range(1, 10).Select(k => "rush.time." + k * 10)];
    private const string Begun = "rush.begun", Won = "rush.won", Told = "rush.told", BestAll = "rush.best";

    private static readonly string[] s_net =
    [
        "We keep a net down there. It keeps you.", "The net says hello again.", "One heart. The net is not free.", "Bouncing is included.", "He waited for you. Politely.",
    ];

    private static readonly string[] s_lost =
    [
        "He feels much better now. So do you.", "Again. He has washed his face.", "New hearts for everybody. For him, too.", "The clock did not look away.", "Same boss, same floor. You know the way.",
    ];

    private bool _goes;          // he wants to go on as soon as he has his gift
    private int _was;            // the best time for the split that is shown (0: there was none)
    private int _split;          // the floor of the last split
    private int _over;           // frames since the last one was beaten, until the page comes
    private bool _away;          // he has gone away from the place where the page opens by itself
    private bool _runs;          // the clock, in this frame
    private int _paid;           // the net has taken a heart: told when he stands again
    private IDisposable _reading;

    private static ModSettings Kept => Tower.Now.Context.Settings;

    /// The climb that runs is one.
    public static bool Is => Tower.Now.Climb is { } climb && Modes.Of(climb) == Mode.Rush;

    /// A new climb becomes one: it begins with the first boss.
    public static void Prepare(Climb climb)
    {
        climb.Floor = First;
        climb.Level = s_levels[0];
    }

    private static int Place(int floor) => floor / 10 - 1;

    /// The frames he has fought on this floor, and on all of them.
    public static int TimeOn(Climb climb, int floor) => climb.Notes.GetValueOrDefault(s_time[Place(floor)]);
    public static int Total(Climb climb) => s_time.Sum(climb.Notes.GetValueOrDefault);

    /// The ten times, 0 for a boss who still stands: for the online rankings.
    public static int[] Beaten(Climb climb) =>
        [.. Enumerable.Range(1, 10).Select(k => climb.Floors.TryGetValue(k * 10, out var record) && record.Notes.ContainsKey(Won) ? TimeOn(climb, k * 10) : 0)];

    /// In frames; 0: never.
    public static int Best => Kept.Get(BestAll, 0);
    public static int BestOn(int floor) => Kept.Get(BestAll + "." + floor, 0);

    /// "12:34.5"
    public static string Clock(int frames) => $"{frames / 3600}:{frames / 60 % 60:D2}.{frames % 60 / 6}";

    /// One line for the question at a new file.
    public static string Asked() => Best > 0 ? $"Every big boss. Your best: {Clock(Best)}" : Modes.Words(Mode.Rush).Text;

    public override void Begin(bool resumed)
    {
        Forget();
        _reading = Crew.Listen((input, _, _) =>
        {
            if (IsShowing)
            {
                input.Held = Buttons.None;
            }
        });
    }

    public override void End()
    {
        ClosePage();
        _reading?.Dispose();
        _reading = null;
        Forget();
    }

    private void Forget() => (_goes, _was, _split, _over, _away, _runs, _paid, _page) = (false, 0, 0, 0, false, false, 0, null);

    // ---- a visit

    public override void Arrive(Floor floor, Way way)
    {
        if (!Is)
        {
            return;
        }
        (_goes, _away) = (false, false);
        if (_paid > 0)
        {
            Crew.Each(link => Tower.Part<Numbers>().Show("ONE HEART", Numbers.Red, link.X + 8, link.Y - 14));
            _paid = 0;
        }
        if (floor.Number == Roof && floor.Record.Open)
        {
            _over = Math.Max(_over, 1);
        }
        else if (floor.Number >= First && floor.Number % 10 == 0 && !floor.Record.Open)
        {
            Fit(floor.Number);
            _split = 0;
        }
    }

    // what a climber has on this floor
    private void Fit(int floor)
    {
        var climb = Tower.Climb;
        var m = Game.Memory;
        climb.Level = Math.Max(climb.Level, s_levels[Place(floor)]);
        Game.Link.MaxHealth = Math.Max(Game.Link.MaxHealth, 8 * (floor / 10 + 2));
        m.link_sword_type = (byte)Math.Max((int)m.link_sword_type, floor > 80 ? 4 : floor > 50 ? 3 : floor > 20 ? 2 : 1);
        if (climb.Notes.TryAdd(Begun, 1))
        {
            Garden.Refresh();
            Tower.Announce("Ten bosses, one clock. It only rests between them.");
        }
    }

    /// His hearts after a boss: the new one, and half of what was missing.
    public static byte Breath()
    {
        int most = Game.Memory.link_health_capacity, now = Game.Memory.link_health_current + 8;
        return (byte)Math.Min(most, now + (most - now + 1) / 2);
    }

    public override void Frame(Floor floor)
    {
        if (!Is)
        {
            return;
        }
        if (floor.Number % 10 != 0 || floor.Number < First)
        {
            // (he ran up the stairs faster than the lift could catch him: nobody waits on the floors between)
            Tower.Part<Garden>().RushTo(floor, floor.Number / 10 * 10 + 10);
            return;
        }
        var climb = Tower.Climb;
        bool fight = floor.Number == Roof ? Tower.Part<LastFight>().Now.Act is "Echo" or "Mirror" or "Himself" : Tower.Part<Boss>() is { IsFighting: true, IsDying: false };
        _runs = fight && !Quiet.IsBusy();
        if (_runs)
        {
            string time = s_time[Place(floor.Number)];
            climb.Notes[time] = climb.Notes.GetValueOrDefault(time) + 1;
        }
        if (floor.Number == Roof)
        {
            AtTheEnd(floor);
        }
        else if (floor.Record.Open)
        {
            if (floor.Record.Notes.TryAdd(Won, 1))
            {
                Split(floor);
            }
            GoesOn(floor);
        }
    }

    // this boss is beaten: his time
    private void Split(Floor floor)
    {
        int time = TimeOn(Tower.Climb, floor.Number);
        (_split, _was) = (floor.Number, BestOn(floor.Number));
        Tower.Say($"RUSH floor {floor.Number}: {Clock(time)}, all {Clock(Total(Tower.Climb))}, best {Clock(_was)}");
        if (Counts && time > 0 && (_was == 0 || time < _was))
        {
            Kept.Set(BestAll + "." + floor.Number, time);
        }
        Tower.SaveSoon();
    }

    private static bool Counts => !Tower.Climb.Helped && !Game.Replay.IsPlaying;

    // ---- on to the next one

    // the lift asks him (GardenRush); the stairs up lead to the same place, whoever would rather walk
    private void GoesOn(Floor floor)
    {
        if (Crew.IsMany)
        {
            Crew.Each(AtTheStairs, floor);
        }
        else
        {
            AtTheStairs(floor);
        }
        if (_goes && !Tower.Part<Gifts>().IsOffering && floor.Record.Notes.ContainsKey(Gifts.Chosen))
        {
            _goes = false;
            Tower.Part<Garden>().RushTo(floor, floor.Number + 10);
        }
        else if (floor.Record.Notes.ContainsKey(Gifts.Chosen) && Tower.Climb.Notes.TryAdd(Told, 1))
        {
            Tower.Announce($"Floor {floor.Number + 10} is next. Lift or stairs, it is the same lift.");
        }
    }

    private void AtTheStairs(Floor floor)
    {
        var (x, y) = floor.LinkAt;
        var (ux, uy) = floor.Storey.Up;
        if (Math.Abs(x - ux * 8 - 8) < 18 && y < uy * 8 + 28 && (Tower.Held & Buttons.Up) != 0)
        {
            Next(floor);
        }
    }

    /// He wants to go to the next boss: first the gift, if he was faster than the cards.
    public void Next(Floor floor)
    {
        var gifts = Tower.Part<Gifts>();
        if (gifts.IsOffering || Tower.Riding || Game.Link.State != LinkState.Ground || Game.Link.IsDashing)
        {
            return;
        }
        _goes = true;
        if (!floor.Record.Notes.ContainsKey(Gifts.Chosen))
        {
            gifts.OfferHere(floor);
        }
    }

    // ---- down, and up again

    /// He is out of hearts. False: this is no boss rush, and the ordinary way down is the right one.
    public bool Lost(Floor floor)
    {
        if (!Is || floor.Number < First)
        {
            return false;
        }
        if (floor.Record.Open || Tower.Part<Boss>().IsDying || floor.Number == Roof && floor.Record.Wounds >= LastFight.All)
        {
            Game.Memory.link_health_current = 4;   // (the other one was down first)
            return true;
        }
        var climb = Tower.Climb;
        if (Tower.Ride(Bounce(floor, Way.Loss, () => Mend(floor), () =>
        {
            Garden.Refresh();
            Tower.Announce(s_lost[(climb.Losses - 1) % s_lost.Length]);
        })))
        {
            climb.Losses++;
            BossTips.LostOn(floor);
            Game.Sound.PlayEffect(SoundEffect.LinkDies);
            Tower.Say($"RUSH floor {floor.Number}: out of hearts at {Clock(Total(climb))}, {floor.Record.Wounds} blows were done");
        }
        return true;
    }

    // the boss is as he was at the beginning; the one on the roof begins his act again
    private static void Mend(Floor floor)
    {
        var record = floor.Record;
        Crew.Each(_ => Game.Memory.link_health_current = Game.Memory.link_health_capacity);
        if (floor.Number == Roof)
        {
            record.Wounds = record.Wounds >= LastFight.Alone ? LastFight.Alone : record.Wounds >= LastFight.Mirrors ? LastFight.Mirrors : 0;
            return;
        }
        record.Wounds = 0;
        record.Notes.Clear();   // (what the fight itself has kept)
    }

    /// He falls off: the net, for a heart (never the last one). Null: this is no boss rush.
    public Journey Net(Floor floor)
    {
        if (!Is || floor.Number < First)
        {
            return null;
        }
        var m = Game.Memory;
        if (!floor.Record.Open && m.link_health_current > 8)
        {
            m.link_health_current -= 8;
            _paid = 1;
        }
        int falls = Tower.Climb.Falls;
        return Bounce(floor, Way.Hole, null, () => Tower.Announce(s_net[Math.Max(0, falls - 1) % s_net.Length]));
    }

    // down past one floor and a half, and back up to where he was
    private static Journey Bounce(Floor floor, Way way, Action below, Action done)
    {
        const int down = 44, up = 58, there = 116;
        int n = floor.Number;
        float deep = n - 1.6f;
        return new Journey(n, way)
        {
            Heights = [(0, n), (down, deep + .12f), ((down + up) / 2, deep), (up, deep + .12f), (there, n)], Lowest = n - 2, FromPit = way == Way.Hole,
            Each = j =>
            {
                if (j.Frame == down)
                {
                    below?.Invoke();
                    Game.Sound.PlayEffect(SoundEffect.WingFlap);
                }
                if (j.Frame < up + 26)
                {
                    var net = Trampoline;
                    float sag = j.Frame is > down and < up ? 4 : 0;
                    Tower.View.Things.Add(new(net.GetPixels(), net.Width, net.Height, j.LinkAt.X + 8 - net.Width / 2, j.LinkAt.Y + 8 + sag, (j.Height - deep) * Tower.View.Step + 1, 1, 0, 0));
                }
            },
            Done = done,
        };
    }

    // ---- the end of it

    /// The last blow on the roof has fallen, there (room pixels).
    public void Finish(int x, int y)
    {
        var floor = Tower.Here;
        floor.Record.Open = true;
        Game.Sound.PlayEffect(SoundEffect.Poof);
        Tower.Part<Numbers>().Show("DONE", Numbers.Gold, floor.ToWorldX(x + 8), floor.ToWorldY(y - 8));
        Tower.Part<Garden>().Puff(floor);
        Tower.Part<Tunes>().Silence = false;
        Game.Sound.PlayMusic(MusicTrack.BossBeaten);
        if (floor.Record.Notes.TryAdd(Won, 1))
        {
            Split(floor);
            int all = Total(Tower.Climb), best = Best;
            if (Counts && (best == 0 || all < best))
            {
                Kept.Set(BestAll, all);
            }
        }
        _over = 1;
    }

    private static bool IsAway() => Tower.Here.LinkAt.Y > 210;

    private void AtTheEnd(Floor floor)
    {
        if (!floor.Record.Open || IsShowing)
        {
            return;
        }
        if (_over > 0 && ++_over > 110 && Game.Link.State == LinkState.Ground && !Quiet.IsBusy())
        {
            _over = 0;
            ShowPage();
            return;
        }
        // (later: up at the stairs once more)
        _away |= Crew.IsMany ? Crew.AllAre(IsAway) : floor.LinkAt.Y > 210;
        if (_away && (Crew.IsMany ? Crew.Is(static f => f.LinkAt.Y < 150, floor) : floor.LinkAt.Y < 150))
        {
            _away = false;
            ShowPage();
        }
    }

    // the same file once more from the first boss
    private static void Again()
    {
        var old = Tower.Climb;
        var fresh = new Climb { Name = old.Name, Seed = old.Seed };
        Modes.Set(fresh, Mode.Rush);
        Tower.Say("RUSH: once more");
        if (Tower.Part<Files>().Renew(fresh))
        {
            return;
        }
        var block = Block.OfGame();   // (a climb without a game file: only the tests have one)
        Block.EmptyHands(block);
        Block.ToGame(block);
        Tower.Begin(fresh, false);
    }
}
