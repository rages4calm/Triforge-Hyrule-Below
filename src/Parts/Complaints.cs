using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// Thirty complaints to the management lie about in the tower, one on a floor. Everybody waits while one is read, and none
/// can be picked up in a fight.
internal sealed class Complaints : Part
{
    public override bool OnlyInHundred => true;

    private sealed record Letter(int Floor, string Text, string From);

    private static readonly Letter[] s_all =
    [
        new(2, "The new hero does not knock. He has a sword and a hat, and he still does not knock.", "A rat"),
        new(6, "My broom is gone again. It was here. Now it is not here, and it smells of magic.", "Gerald"),
        new(7, "One chicken has been delivered. We did not order a chicken. Please advise.", "Front desk"),
        new(9, "The desk upstairs rings its own bell all night. Then it says: next, please. There is nobody.", "Floor 9"),
        new(12, "I did not steal the broom. I borrowed it, quickly, through a wall.", "A wizzrobe"),
        new(14, "Two more chickens. Still not ours. One of them signed for the other.", "Front desk"),
        new(18, "The floor is falling down. We put up a sign to warn people. It stood on the floor.", "Safety officer"),
        new(19, "The machine upstairs kept my coin and gave me a look. I would like one of them back.", "Floor 19"),
        new(22, "Whoever keeps stepping on the stars: my desk was on that square. So was my lunch.", "Accounting"),
        new(24, "Whoever ordered E5: it has been seen on the stairs. It was wearing my slippers.", "The neighbours"),
        new(26, "My broom is back. It is faster than me now. It does not wait at corners.", "Gerald"),
        new(28, "Nine chickens. They have formed a queue. We do not know what for, but we have joined it.", "Front desk"),
        new(32, "The cloud was six minutes late. Then it rained. On me. From below.", "A commuter"),
        new(39, "The Reviewer gave my door two stars. It opens AND shuts. What more does he want?", "Floor 39"),
        new(41, "My picture hooks have arrived. Where are the walls?", "Floor 41"),
        new(43, "Day three without walls. I used to have a hat.", "Floor 43"),
        new(47, "The beach is lovely. Nobody breaks anything. The gulls are like chickens with worse manners.", "Gerald (postcard)"),
        new(48, "Found: one hat. Also one colleague. Both were passing by quite fast.", "Floor 12"),
        new(52, "The belt took me to work, past work, and home again. Do I get paid for that?", "A stalfos"),
        new(56, "Forty chickens. One of them has my chair. She is better at it than I was.", "Front desk"),
        new(59, "I took the stairs once. ONCE. The Lift has not said good morning since.", "Floor 59"),
        new(62, "Who blew out the lamps? I have shaken hands with four people. One was a pillar.", "Floor 62"),
        new(66, "Welcome back, Gerald. Your broom is well. We have decided to see each other on weekends.", "The wizzrobe"),
        new(68, "Somebody is dancing upstairs. In armour. The plaster has started to come down in time.", "Floor 68"),
        new(73, "I slipped on the ice. Then I slipped on the one who came to help. We are eleven now. Send nobody.", "The pile"),
        new(76, "Cluck. Cluck cluck. Cluck, CLUCK. Kind regards.", "Front desk"),
        new(89, "The Count upstairs asked for my receipts. All of them. I am four hundred years old.", "Floor 89"),
        new(93, "I have ten rupees on the hero. I work here, so please tell nobody.", "Somebody with a broom"),
        new(97, "We have looked for you on every floor. Is there a management?", "Everybody"),
        new(99, "There is no management. There is only me, and I also do the pots.", "Gerald"),
    ];

    private const string Is = "complaints.";
    private const int Rest = 24;      // so long no button closes it: he was still running
    private const int Near = 48;

    private (int X, int Y)? _place;   // tiles
    private Letter _here, _open;
    private int _age, _stood;
    private (ushort X, ushort Y) _at;
    private bool _close;
    private IDisposable _listening;

    public static int All => s_all.Length;

    public static bool Has(int floor) => Array.Exists(s_all, l => l.Floor == floor);

    /// How many he has read in this climb.
    public static int Read => s_all.Count(l => IsRead(l));

    /// He has read every one.
    public bool IsManagement => Read == All;

    public bool IsOpen => _open != null;

    protected internal override bool IsTalking => IsOpen;
    public override (int X, int Y)? About(Floor floor) => _place is { } at ? (floor.ToWorldX(at.X * 8), floor.ToWorldY(at.Y * 8)) : null;

    private static bool IsRead(Letter letter) => Tower.Climb.Notes.ContainsKey(Is + letter.Floor);

    /// For the tests: where it lies, in tiles.
    public (int X, int Y)? Lies => _place;

    /// For the tests: the first so many are read.
    public static void ReadFirst(int many)
    {
        foreach (var letter in s_all.Take(many))
        {
            Tower.Climb.Notes[Is + letter.Floor] = 1;
        }
    }

    public override void Begin(bool resumed)
    {
        Forget();
        _listening = Crew.Listen((input, pressed, who) =>
        {
            if (IsOpen)
            {
                _close |= _age > Rest && pressed != 0 && IsFrom(who);
                input.Held = Buttons.None;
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
        if (IsOpen)
        {
            Game.Actors.AreHeld = false;
        }
        (_place, _here, _open, _close, _stood) = (null, null, null, false, 0);
    }

    private readonly ConditionalWeakTable<Floor, object> _spots = new();

    public (int X, int Y)? PlaceOn(Floor floor) => _spots.TryGetValue(floor, out var at) ? ((int, int))at : null;

    public override void Plan(Floor floor)
    {
        if (Has(floor.Number) && Quiet.Place(floor, "complaint", 1, 1, 1, 1, []) is { } at)
        {
            _spots.AddOrUpdate(floor, at);
        }
    }

    public override void Drawn(Floor floor)
    {
        Forget();
        if (Array.Find(s_all, l => l.Floor == floor.Number) is { } letter && !IsRead(letter))
        {
            (_here, _place) = (letter, PlaceOn(floor));
        }
    }

    public override void Leave(Floor floor, Way way) => Forget();

    public override void Frame(Floor floor)
    {
        if (IsOpen)
        {
            _age++;
            // (belts and winds do not wait: he does)
            (Game.Memory.link_x_coord, Game.Memory.link_y_coord) = _at;
            if (_close)
            {
                Shut();
            }
            return;
        }
        if (_here == null || _place is not { } at)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        bool on = Math.Abs(lx - at.X * 8) < 11 && Math.Abs(ly + 8 - at.Y * 8) < 11 && Game.Link.Z <= 0;
        _stood = on ? _stood + 1 : 0;
        // (everybody waits while he reads, so only somebody right beside him is a fight)
        bool fight = on && Quiet.IsFight(Near);
        if (fight && _stood > 12)
        {
            var sign = GardenArt.Sign("Not in a fight", Numbers.White);
            Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(at.X * 8 + 8 - sign.Width / 2), sign.Width), floor.ToWorldY(at.Y * 8 - 32), 3);
        }
        if (on && Game.Link.State == LinkState.Ground && !fight && !Quiet.IsBusy())
        {
            (_open, _here, _age, _close) = (_here, null, 0, false);
            With = Crew.Now;
            _at = (Game.Memory.link_x_coord, Game.Memory.link_y_coord);
            Tower.Climb.Notes[Is + _open.Floor] = 1;
            Game.Actors.AreHeld = true;
            Game.Sound.PlayEffect(SoundEffect.MapOpen);
        }
    }

    /// As if he had pressed a button. (The robot holds his all the time.)
    public void Shut()
    {
        (_open, _close) = (null, false);
        Game.Actors.AreHeld = false;
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if (IsManagement && Tower.Climb.Notes.TryAdd(Is + "all", 1))
        {
            Tower.Announce("The suggestion box is closed. You have read everything.");
            Tower.Announce("Nobody else ever did. You are the management now.");
        }
        Tower.SaveSoon();
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        if (_open is { } letter)
        {
            var paper = GeraldArt.Letter(letter.Text, letter.From, $"{Read} of {All}");
            float t = Math.Min(1, _age / 9f);
            Machine.InFront(paper, 128 - paper.Width / 2, 206 - paper.Height + (int)(150 * (1 - t) * (1 - t) * (1 - t)));
        }
        else if (_here != null && _place is { } at)
        {
            // it lies there, and now and then a corner lifts
            int lift = Tower.Frame % 90 < 8 ? 1 : 0;
            Game.Graphics.DrawWorldStanding(GeraldArt.Note, 0, floor.ToWorldX(at.X * 8 + 1), floor.ToWorldY(at.Y * 8 + 2) - lift, floor.ToWorldY(at.Y * 8) - 8);
        }
    }
}
