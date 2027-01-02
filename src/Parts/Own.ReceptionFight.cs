using Triforge.Api;

namespace HyruleBelow;

/// The Front Desk, floor 10: a reception desk in rabbit slippers. Nobody is served, and nobody hurts it, before his number
/// is called. First its board counts up to Link's ticket while it works (stamps, paper planes, drawers); then one hand comes
/// off the bell: "Next!". When a third of it is gone it takes its break: the shutter is down and it hops about, but whoever
/// strikes when it lands rings the bell, and that opens the shutter. At last Link's ticket is 9,812 and the board spins:
/// other people's tickets lie about, and he needs the one that is called.
/// What is seen of it: Own.ReceptionFight.Look.cs. All drawings: Content/Art/frontdesk*, made by tools/art/desk.py.
internal sealed partial class ReceptionFight : OwnFight
{
    private const int BreakAt = 8, QueueAt = 4;       // blows left when its break begins, and the long queue
    private static int StampFalls => StampLands - 10;
    private static int StampLands => Fair(44, 54);
    private static int StampLifts => StampLands + 16;
    private static int StampGone => StampLands + 30;
    private const int DrawersOut = 42, DrawersBack = 72, DrawersIn = 86, DrawerLong = 56;
    private const int High = 80;                      // where its words begin: over the hand on the bell, and over the board
    private const int Flight = 46;                    // frames of a hop

    private enum Does { Waits, Gives, Sighs, Stamps, Planes, Drawers, Opens, Reels, Lowers, Shut, Crouches, Flies, Squats, Rings, Raises, Spins, Calls }

    private sealed class Press { public float X, Y; public int Age, Ticket; public string Word; }
    private sealed class Ink { public float X, Y; public int Age; public string Word; }
    private sealed class Plane { public float X, Y, Z, Way, Turn; public int Age; }
    // Fresh: Link has just put it down himself; first he has to walk off
    private sealed class Ticket { public float X, Y; public int Age, Number; public bool Fresh; }

    private readonly List<Press> _presses = new();
    private readonly List<Ink> _inks = new();
    private readonly List<Plane> _planes = new();
    private readonly List<Ticket> _tickets = new();
    private readonly Queue<string> _said = new();
    private Does _does;
    private int _lasts, _step, _hop, _minutes, _wag, _missed, _longest;
    private int _board, _mine, _given, _called;       // the board's number, Link's, the one on its way to him, the one that will be called
    private int[] _numbers = [];
    private bool _dizzy, _home;                       // _home: this hop takes it back to its place
    private float _fromX, _fromY, _toX, _toY;

    // tickets of the last act: easy to tell apart at first, then one has to read
    private static readonly int[][] s_lost = [[7, 512, 88], [68, 86, 99], [13, 31, 130], [606, 660, 66]];
    private static readonly string[] s_work = ["One moment, please.", "Sign here. And here.", "You need form B, not A.", "Not my department.", "Please stay behind the line.", "Is it urgent? It is not urgent."];
    private static readonly string[] s_lunch = ["Closed.", "Still closed.", "Nobody is in here.", "That bell is for emergencies."];
    private static readonly string[] s_early = ["Is that your number? No.", "There is a queue.", "I can see you. Please wait.", "Please do not scratch the wood."];

    public override int[] Floors => [10];
    public override (string File, double Again) Song => (Phase == 3 ? "hold_late" : "hold", 0);
    public override string Name => "The Front Desk";
    public override int BlowsOn(int floor) => 12;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 10. Please take a number." : "Floor 10. Your number has expired.";

    protected override bool IsOpen => _does == Does.Opens && Age > 6;
    protected override int MostHits => 2;
    protected override int SpeaksAside => 50;
    protected override bool Bites => false;           // (furniture: one walks into it, and that is all)
    protected override (int X, int Y, int Wide, int High) Flesh => (-37, -36, 74, 38);

    // near the hall: who arrives sees its face, and the room is in front of it. With the queue it stands nearer to the tickets
    private int HomeY => Phase == 3 ? 326 : 292;
    private int Phase => Left > BreakAt ? 1 : Left > QueueAt ? 2 : 3;
    protected override bool LooksRound => _does is not (Does.Flies or Does.Squats);
    private int _holder;                               // whose head the ticket is over: of several Links the one who got it. It counts for all of them

    private bool IsShut => !_home && _does is Does.Shut or Does.Crouches or Does.Flies or Does.Squats or Does.Rings;

    protected override void Begin(Floor floor)
    {
        Leave();
        (X, Y) = (256, HomeY);
        (_does, _lasts, _step, _hop, _wag, _missed) = (Does.Waits, 40, 0, 0, 0, 0);
        (_board, _mine, _given, _called) = (Phase == 3 ? 3 : 41, 0, 0, 0);
        (_minutes, _longest, _dizzy, _home) = (5, 9812, false, false);
    }

    protected override void Leave()
    {
        _presses.Clear();
        _inks.Clear();
        _planes.Clear();
        _tickets.Clear();
        _said.Clear();
    }

    private void Do(Does what, int lasts) => (_does, Age, _lasts) = (what, 0, lasts);

    /// One of these lines, and none of the last three again.
    private void Mutters(string[] lines, int high = High)
    {
        string line = lines[Dice.Next(lines.Length)];
        if (_said.Contains(line))
        {
            return;
        }
        _said.Enqueue(line);
        if (_said.Count > 3)
        {
            _said.Dequeue();
        }
        Says(line, high, 90);
    }

    // ---- what it does

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        _wag = Math.Max(0, _wag - 1);
        MovePresses(floor);
        MovePlanes(floor);
        PickUp(floor);
        foreach (var ink in _inks)
        {
            ink.Age++;
        }
        _inks.RemoveAll(i => i.Age > 420);
        switch (_does)
        {
            case Does.Waits when Age >= _lasts && !IsAtTheStairs(floor):
                Start();
                break;
            case Does.Gives:
                Give();
                break;
            case Does.Sighs:
                // so far, so slow: three, four, five... of 9,812
                if (Every(44) && Age < 140)
                {
                    Count();
                }
                if (Age == 50)
                {
                    Says("This may take a while.", High, 100);
                }
                if (Age >= _lasts)
                {
                    Spin();
                }
                break;
            case Does.Stamps:
                if (Age == 8 || Age == 30 && Left <= All - 2)
                {
                    Stamp(floor, feet);
                }
                Go(floor);
                break;
            case Does.Planes:
                if (Age == 38)
                {
                    Throw(feet, Left <= All - 2 ? Fair(5, 4) : Fair(3, 2));
                }
                Go(floor);
                break;
            case Does.Drawers:
                Pull(floor);
                Go(floor);
                break;
            case Does.Opens when Age >= _lasts:
                Close(_dizzy ? "Where was I? Ah. Lunch." : "Not here? Then a new number.");
                break;
            case Does.Reels when Age >= _lasts:
                Start();
                break;
            case Does.Lowers:
                if (Age is 10 or 16 or 22)
                {
                    Game.Sound.PlayEffect(SoundEffect.Rattle);
                }
                if (Age == 28)
                {
                    Game.Sound.PlayEffect(SoundEffect.DoorShut);
                }
                if (Age >= _lasts)
                {
                    _hop = 0;
                    Do(Does.Shut, 24);
                }
                break;
            case Does.Shut when Age >= _lasts && !IsAtTheStairs(floor):
                Do(Does.Crouches, Fair(28, 36));
                break;
            case Does.Crouches when Age >= _lasts:
                Hop(floor, feet);
                break;
            case Does.Flies:
                Fly(floor);
                break;
            case Does.Squats when Age >= _lasts:
                Do(Does.Shut, _hop % 3 == 0 ? 46 : 10);
                if (_hop % 3 == 0)
                {
                    Mutters(s_lunch, 72);
                }
                break;
            case Does.Rings when Age >= _lasts:
                Game.Sound.PlayEffect(SoundEffect.DoorOpen);
                Do(Does.Raises, 22);
                break;
            case Does.Raises when Age >= _lasts:
                Open(true);
                break;
            case Does.Spins:
                Turn(floor, feet);
                break;
            case Does.Calls:
                Call(floor, feet);
                break;
        }
        if (_does != Does.Flies)
        {
            if (Crew.IsMany)
            {
                Crew.Each(KeepOut, floor);
            }
            else
            {
                KeepOut(floor);
            }
        }
    }

    // the next thing after a rest: what its state of health asks for
    private void Start()
    {
        _dizzy = false;
        Hits = 0;
        switch (Phase)
        {
            case 1:
                Hand(_board + (Left == All ? Fair(6, 5) : Fair(5, 4)));
                break;
            case 2:
                (_mine, _given) = (0, 0);
                Do(Does.Lowers, 74);
                Says(_minutes == 5 ? "It is my break now." : "I was not finished.", High, 80);
                break;
            case 3 when FightTools.Far(X, Y, 256, HomeY) > 20:
                // the queue forms where the desk belongs
                (_fromX, _fromY, _toX, _toY, _home) = (X, Y, 256, HomeY, true);
                Do(Does.Flies, 64);
                Game.Sound.PlayEffect(SoundEffect.BigFlap);
                break;
            default:
                _board = _longest == 9812 ? 3 : Math.Min(_board, 5);
                Hand(_longest++);
                break;
        }
    }

    // a ticket out of its mouth, for Link
    private void Hand(int number)
    {
        _mine = 0;
        _given = number;
        _holder = Crew.Now;
        Do(Does.Gives, 84);
    }

    private void Give()
    {
        if (Age == 10)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuOpen);
            Says(_given == 9812 ? "Here is your number." : _given == 47 ? "Your number, please keep it." : "Your new number.", High, 80);
        }
        if (Age == 64)
        {
            (_mine, _given) = (_given, 0);
            Game.Sound.PlayEffect(SoundEffect.ItemPickup);
        }
        if (Age < _lasts)
        {
            return;
        }
        if (Phase == 3 && _mine == 9812)
        {
            Do(Does.Sighs, 160);
        }
        else if (Phase == 3)
        {
            Spin();
        }
        else
        {
            Next();
        }
    }

    // the work goes on; behind each piece of it the board counts one further
    private void Go(Floor floor)
    {
        if (Age < _lasts)
        {
            return;
        }
        if (IsAtTheStairs(floor))
        {
            Age = _lasts - 10;   // (who stands at the stairs is not in the queue)
            return;
        }
        Next();
    }

    private void Next()
    {
        Count();
        if (_board >= _mine)
        {
            Open(false);
            return;
        }
        switch (_step++ % 5)
        {
            case 0 or 3:
                Do(Does.Stamps, Left <= All - 2 ? 100 : 84);
                break;
            case 1 or 4:
                Do(Does.Planes, 88);
                Game.Sound.PlayEffect(SoundEffect.MantleSlide);
                break;
            default:
                Do(Does.Drawers, 104);
                break;
        }
        if (Dice.Next(5) < 2)
        {
            Mutters(s_work);
        }
    }

    private void Count()
    {
        _board++;
        _flip = 8;
        Game.Sound.PlayEffect(SoundEffect.Switch);
    }

    private void Open(bool dizzy)
    {
        (_dizzy, Hits, _missed) = (dizzy, 0, 0);
        Do(Does.Opens, dizzy ? Fair(190, 240) : Fair(230, 280));
        if (!dizzy)
        {
            LiftSign.Ring();
            Says("Next!", High, 70);
        }
        _planes.Clear();
        _presses.RemoveAll(p => p.Age < StampFalls);
    }

    private void Close(string words)
    {
        Says(words, High, 90);
        Do(Does.Reels, 50);
    }

    protected override void Struck(Floor floor)
    {
        for (int k = 0; k < 7; k++)
        {
            Motes.Add(X, Y, 44, 2.2f * (Dice.NextSingle() - .5f), Dice.NextSingle() - .4f, 1.4f + Dice.NextSingle(), 50, 5, Paper, PaperDark, true);
        }
        if (Hits < MostHits)
        {
            return;
        }
        Do(Does.Reels, 56);
        Game.Sound.PlayEffect(SoundEffect.Chime);
        if (Left == QueueAt)
        {
            Says("Break is over. Oh. The queue.", High, 90);
        }
        else if (Left == BreakAt)
        {
            Says("I need to sit down.", High, 80);
        }
        else
        {
            Says(Phase == 2 ? "That was not five minutes." : "Please take a new number.", High, 90);
        }
        if (Phase == 2)
        {
            _minutes += _dizzy ? 1 : 0;
        }
        _tickets.Clear();
    }

    protected override void Clinked(Floor floor)
    {
        if (_does == Does.Squats)
        {
            // the bell is down where the sword is: everything in there rings with it
            LiftSign.Ring();
            Game.Sound.PlayEffect(SoundEffect.Rattle);
            Says("WHO RANG?", 72, 80);
            Do(Does.Rings, 46);
            WasRight(floor);
            return;
        }
        if (_does is Does.Opens or Does.Reels or Does.Rings or Does.Raises)
        {
            return;
        }
        if (_wag == 0)
        {
            Mutters(IsShut ? s_lunch : s_early, IsShut ? 72 : High);
        }
        _wag = 54;
    }


    // ---- stamps

    private void Stamp(Floor floor, (int X, int Y) feet, int ticket = 0)
    {
        float x = Math.Clamp(feet.X, 118, 394), y = Math.Clamp(feet.Y, 234, 446);
        if (ticket > 0)
        {
            // a ticket has to lie where one can get at it: on floor, not in the desk, not on another one
            (x, y) = Free(floor, x, y);
        }
        _presses.Add(new Press { X = x, Y = y, Ticket = ticket, Word = Dice.Next(6) switch { 0 => "void", 1 => "late", 2 => "no", _ => "denied" } });
        Game.Sound.PlayEffect(SoundEffect.Blip);
    }

    private (float X, float Y) Free(Floor floor, float x, float y)
    {
        bool Good(float px, float py) => px is > 124 and < 388 && py is > 248 and < 428 && FightTools.IsFloor(floor, px - 14, py) && FightTools.IsFloor(floor, px + 14, py) && (py > Y + 24 || px < X - 74)   // (never behind the board or its pole)
           
            && _presses.TrueForAll(p => p.Ticket == 0 || FightTools.Far(px, py, p.X, p.Y) > 46) && _tickets.TrueForAll(t => FightTools.Far(px, py, t.X, t.Y) > 46);
        for (int k = 0; k < 160; k++)
        {
            float px = x + k * MathF.Cos(k * 2.4f), py = y + k * MathF.Sin(k * 2.4f);
            if (Good(px, py))
            {
                return (px, py);
            }
        }
        return (x, y);
    }

    private void MovePresses(Floor floor)
    {
        foreach (var press in _presses)
        {
            press.Age++;
            if (press.Age == StampLands)
            {
                Game.Sound.PlayEffect(SoundEffect.HammerPound);
                for (int k = 0; k < 8; k++)
                {
                    float turn = k * MathF.Tau / 8;
                    Motes.Add(press.X + 16 * MathF.Cos(turn), press.Y + 7 * MathF.Sin(turn), 2, 1.1f * MathF.Cos(turn), .6f * MathF.Sin(turn), .4f, 20, 5, Paper, PaperDark);
                }
                if (press.Ticket > 0)
                {
                    _tickets.Add(new Ticket { X = press.X, Y = press.Y, Number = press.Ticket });
                }
                else
                {
                    _inks.RemoveAll(i => Math.Abs(i.X - press.X) < 44 && Math.Abs(i.Y - press.Y) < 24);   // (one on top of another nobody can read)
                    _inks.Add(new Ink { X = press.X, Y = press.Y, Word = press.Word });
                }
            }
            if (press.Age >= StampLands && press.Age < StampLands + 5)
            {
                FightCrew.Hurt(floor, press.X, press.Y - 2, 14, 7, 8);
            }
        }
        _presses.RemoveAll(p => p.Age > StampGone);
    }

    // ---- paper planes

    private void Throw((int X, int Y) feet, int count)
    {
        Game.Sound.PlayEffect(SoundEffect.Swish);
        float way = MathF.Atan2(feet.Y - Y, feet.X - X - 40);
        for (int k = 0; k < count; k++)
        {
            float off = (k - (count - 1) / 2f) * .5f;
            _planes.Add(new Plane { X = X + 40, Y = Y, Z = 48, Way = way + off, Turn = -off * .006f });
        }
    }

    private void MovePlanes(Floor floor)
    {
        foreach (var plane in _planes)
        {
            plane.Age++;
            plane.Way += plane.Turn;
            float fast = Fair(1.8f, 1.6f);
            (plane.X, plane.Y) = (plane.X + fast * MathF.Cos(plane.Way), plane.Y + fast * MathF.Sin(plane.Way));
            plane.Z = 7 + 41 * MathF.Max(0, 1 - plane.Age / 26f) + 1.5f * MathF.Sin(plane.Age * .15f);
            if (plane.Age > 20 && FightTools.IsCut(floor, plane.X, plane.Y - 4, 34, 18))
            {
                // cut in two: that is what a sword is for in an office
                Game.Sound.PlayEffect(SoundEffect.GrassRustle);
                for (int k = 0; k < 6; k++)
                {
                    Motes.Add(plane.X, plane.Y, 8, 2 * (Dice.NextSingle() - .5f), 2 * (Dice.NextSingle() - .5f), .8f, 34, 5, Paper, PaperDark, true);
                }
                plane.Age = 9999;
            }
            else if (plane.Z < 16 && FightCrew.Hurt(floor, plane.X, plane.Y - 4, 3, 3, 4))
            {
                plane.Age = 9999;
            }
        }
        _planes.RemoveAll(p => p.Age > 190 || p.Y < 212);   // (none of them into the hall)
    }

    // ---- drawers

    /// So far they stand out at both sides.
    private float DrawerOut => _does != Does.Drawers || Age < DrawersOut ? 0
        : Age < DrawersBack ? Math.Min(DrawerLong, (Age - DrawersOut + 1) * 11)
        : DrawerLong * Math.Max(0, 1 - (Age - DrawersBack) / (float)(DrawersIn - DrawersBack));

    private void Pull(Floor floor)
    {
        if (Age < DrawersOut && Every(9))
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (Age == DrawersOut)
        {
            Game.Sound.PlayEffect(SoundEffect.Bonk);
        }
        if (Age >= DrawersOut && Age < DrawersBack && DrawerOut is var far)
        {
            Strike(floor, X - 37 - far / 2, Y - 6, far / 2, 7);
            Strike(floor, X + 37 + far / 2, Y - 6, far / 2, 7);
        }
    }

    // ---- its break

    private void Hop(Floor floor, (int X, int Y) feet)
    {
        var (x, y) = IsAtTheStairs(floor) ? (256, HomeY) : feet;
        float far = Math.Max(1, FightTools.Far(x, y, X, Y)), way = Math.Min(far, 130) / far;
        (_fromX, _fromY) = (X, Y);
        // (never so near to an edge that one cannot walk round it)
        (_toX, _toY) = Carried(floor, Math.Clamp(X + (x - X) * way, 156, 340), Math.Clamp(Y + (y - Y) * way, 284, 380), 34);
        Do(Does.Flies, Flight);
        Game.Sound.PlayEffect(SoundEffect.BigFlap);
    }

    private void Fly(Floor floor)
    {
        float t = Math.Min(1, Age / (float)_lasts);
        (X, Y, Z) = (_fromX + (_toX - _fromX) * t, _fromY + (_toY - _fromY) * t, 4 * 44 * t * (1 - t));
        if (t < 1)
        {
            return;
        }
        Z = 0;
        _hop++;
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Game.Sound.PlayEffect(SoundEffect.Chime);   // (the bell says where it is)
        for (int k = 0; k < 10; k++)
        {
            float turn = k * MathF.Tau / 10 + .3f;
            Motes.Add(X + 34 * MathF.Cos(turn), Y + 8 * MathF.Sin(turn), 2, 1.3f * MathF.Cos(turn), .7f * MathF.Sin(turn), .3f, 26, 6, Paper, PaperDark);
        }
        Strike(floor, X, Y - 5, 34, 8);
        if (_home)
        {
            _home = false;
            Start();
            return;
        }
        // what was lying about in there comes out at the sides
        int many = Left <= QueueAt + 2 ? 6 : 4;
        float fast = Fair(1, .75f);
        for (int k = 0; k < many; k++)
        {
            float turn = MathF.PI / 4 + k * MathF.Tau / many;
            Shots.Add(Balls, X + 34 * MathF.Cos(turn), Y + 8 * MathF.Sin(turn), 6, 1.5f * fast * MathF.Cos(turn), 1.1f * fast * MathF.Sin(turn), 1.6f, 130, true);
        }
        Do(Does.Squats, _hop % 3 == 0 ? 130 : Fair(56, 84));
    }

    // ---- the queue

    private void Spin()
    {
        _numbers = s_lost[Left > QueueAt - 2 && _missed == 0 ? 0 : 1 + Dice.Next(s_lost.Length - 1)];
        int at = Dice.Next(_numbers.Length);
        _called = _numbers[at];
        _tickets.Clear();
        Do(Does.Spins, 262);
        Game.Sound.PlayEffect(SoundEffect.Spin);
    }

    // the board runs wild; each stamp leaves somebody's ticket
    private void Turn(Floor floor, (int X, int Y) feet)
    {
        if (Every(Age < 190 ? 3 : 9))
        {
            _board = Dice.Next(1, 1000);
            _flip = 4;
            if (Every(Age < 190 ? 12 : 9))
            {
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            }
        }
        if (Age is 12 or 82 or 152)
        {
            if (Age == 12 && _missed == 0 && _longest == 9813)
            {
                Says("People lose their tickets.", High, 90);
            }
            Stamp(floor, feet, _numbers[Age / 70]);
        }
        else if (Age == 117 || Modes.IsHard && Age is 47 or 187)
        {
            Stamp(floor, feet);
        }
        if (Age < _lasts)
        {
            return;
        }
        _board = _called;
        _flip = 8;
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Says($"Number {_called}, please.", High, 110);
        Do(Does.Calls, Fair(420, 540));
    }

    private static int Bothers => Fair(130, 180);     // while it calls: a stamp and two planes in so many frames

    private void Call(Floor floor, (int X, int Y) feet)
    {
        if (_mine == _called)
        {
            Open(false);
            return;
        }
        if (Age % Bothers == 90)
        {
            Game.Sound.PlayEffect(SoundEffect.MantleSlide);
        }
        if (Age % Bothers == 128)
        {
            Throw(feet, 2);
        }
        if (Age % Bothers == 40)
        {
            Stamp(floor, feet);
        }
        if (Age >= _lasts)
        {
            _missed++;
            Says("Nobody? Next, then.", High, 80);
            Spin();
        }
    }

    // walked over, or fetched with the sword; his old one stays there (not the 9,812: nobody wants it)
    private void PickUp(Floor floor)
    {
        if (_does is not (Does.Spins or Does.Calls))
        {
            return;
        }
        foreach (var ticket in _tickets)
        {
            ticket.Age++;
            ticket.Fresh = ticket.Fresh && FightCrew.Who(floor, ticket, static (t, at) => FightTools.Far(t.X, t.Y, at.X, at.Y) < 26) != null;
            if (ticket.Age < 24 || ticket.Fresh || (FightCrew.Who(floor, ticket, static (t, at) => FightTools.Far(t.X, t.Y, at.X, at.Y) <= 15) ?? FightCrew.WhoCuts(floor, ticket.X, ticket.Y - 6, 34, 16)) is not { } finder)
            {
                continue;
            }
            _holder = Crew.IsMany ? finder.Number - 1 : 0;
            Game.Sound.PlayEffect(SoundEffect.ItemPickup);
            int old = _mine;
            _mine = ticket.Number;
            if (old is 0 or > 9000)
            {
                _tickets.Remove(ticket);
            }
            else
            {
                (ticket.Number, ticket.Fresh, ticket.Age) = (old, true, 0);
            }
            if (_does == Does.Calls && _mine != _called)
            {
                Game.Sound.PlayEffect(SoundEffect.Error);
            }
            return;
        }
    }

    // ---- it is furniture: nobody walks through it

    private void KeepOut(Floor floor)
    {
        if (Game.Link.State != LinkState.Ground || Game.Memory.link_incapacitated_timer > 0)
        {
            return;
        }
        var (lx, ly) = FightTools.Feet(floor);
        float left = lx - (X - 43), right = X + 43 - lx, back = ly - (Y - 18), front = Y + 8 - ly;
        float least = Math.Min(Math.Min(left, right), Math.Min(back, front));
        if (least <= 0)
        {
            return;
        }
        // out at the nearest side that has floor
        int step = (int)Math.Ceiling(Math.Min(3, least));
        foreach (var (far, dx, dy) in new[] { (left, -1, 0), (right, 1, 0), (back, 0, -1), (front, 0, 1) }.OrderBy(s => s.Item1))
        {
            if (FightTools.IsFloor(floor, lx + dx * (far + 8), ly + dy * (far + 8)))
            {
                (Game.Link.X, Game.Link.Y) = (Game.Link.X + dx * step, Game.Link.Y + dy * step);
                return;
            }
        }
    }

    // ---- for the robot: it plays like somebody who has understood it

    public override (int X, int Y)? Target(Floor floor)
    {
        var (x, y) = FightTools.Feet(floor);
        if (IsOpen && Hits < MostHits || _does == Does.Squats)
        {
            return ((int)Math.Clamp(x, X - 30, X + 30), (int)Y - 8);
        }
        if (IsAtTheStairs(floor))
        {
            return (256, 240);
        }
        // from behind it round its corner to the front: there is the room, and the tickets
        if (y < Y - 4 && Math.Abs(x - X) < 100 && _does != Does.Flies)
        {
            int side = x < X ? -1 : 1;
            return Math.Abs(x - X) < 56 ? ((int)X + side * 88, Math.Max(y, 236)) : (x, Math.Min((int)Y + 44, 440));
        }
        return _does == Does.Calls && _tickets.Find(t => t.Number == _called) is { } right ? ((int)right.X, (int)right.Y) : null;
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_does == Does.Flies)
        {
            yield return ((int)_toX, (int)_toY - 6, 62);
        }
        else if (_does is not (Does.Waits or Does.Gives or Does.Opens or Does.Squats or Does.Calls))
        {
            yield return ((int)X, (int)Y - 6, 54);
        }
        foreach (var press in _presses.Where(p => p.Age < StampLands + 5))
        {
            yield return ((int)press.X, (int)press.Y, 34);
        }
        if (_does == Does.Drawers && Age < DrawersBack)
        {
            yield return ((int)X - 66, (int)Y - 6, 44);
            yield return ((int)X + 66, (int)Y - 6, 44);
        }
        foreach (var plane in _planes.Where(p => p.Z < 24))
        {
            yield return ((int)(plane.X + 10 * MathF.Cos(plane.Way)), (int)(plane.Y + 10 * MathF.Sin(plane.Way)), 20);
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
