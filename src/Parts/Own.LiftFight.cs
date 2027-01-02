using Triforge.Api;

namespace HyruleBelow;

/// The Lift, floor 60. Link has walked past it sixty times, and it has counted.
/// 1. It sulks with its doors shut. But it is a lift: whoever presses a call button, it has to come and open. There are two
///    buttons, and it only answers the one that goes its way (the arrow that is lit on it).
/// 2. It hangs out of reach and drops the luggage. Its counterweight hangs at the other side of the platform, always opposite;
///    whoever knocks that up brings the cabin down.
/// 3. It asks him in. A sword shuts its doors at once; but who steps inside gets what it wanted all along to give: a ride. In
///    there nothing is locked.
/// The end: everybody gets out who was in there all the time.
/// How it looks: Own.LiftFight.Look.cs. All drawings: Content/Art/lift*, made by tools/art/elevator.py.
internal sealed partial class LiftFight : OwnFight, ITaught
{
    private const int Second = 10, Third = 4;         // so many blows are left when the second and the third part begin
    private const int High = 74;                      // the cabin over the floor in the second part
    private const int Tall = 92;                      // from its foot to the tip of its cap
    private const float HomeX = 256, HomeY = 296;
    private const float MiddleY = 342, WideX = 104, WideY = 74;   // the ring on which cabin and weight go round each other
    private const float PostX = 116, PostY = 356, StopX = 72;   // a call button from the middle; where the cabin stops from there
    private const int LaneWarns = 48, LaneShuts = 13, LaneStays = 14, LaneOpens = 18;
    private const int BagFlies = 50;
    private const int Up = 26, Between = 10, Down = 34;         // frames of a journey

    private enum Does { Waits, Sulks, Slams, Spits, Sinks, Hunts, Bursts, Travels, Opens, Shuts, Hoists, Hangs, Falls, Asks, Rides, Reels, Arrives }

    // two leaves of a door that meet over a lane
    private sealed class Lane { public float Y, Meet; public int Age; public uint[] Rails; }
    private sealed class Bag { public float X, Y, FromX, FromY, FromZ; public int Age, Kind; }

    private readonly List<Lane> _lanes = new();
    private readonly List<Bag> _bags = new();
    private Does _does, _then;                        // _then: what it does at the end of a journey
    private int _lasts, _step, _said, _missed, _hunts, _rides;
    private int _called;                              // -1 left, 1 right: that button was pressed; 0: none
    private int _off;                                 // so long the buttons are dead
    private bool _up, _knows;                         // which way it goes; Link has used a button already
    private float _toX, _toY, _fromX, _fromY, _sunk;
    private int _worked;                              // attacks since it was open last
    private float _way;                               // where on the ring it hangs (radians)
    private int _calm, _knock;                        // frames since the last blow on the weight, and until the next one counts
    private float _weightZ, _fall;                    // how high the weight hangs, and how fast it drops
    private bool _iron;                               // it is there
    private int _rider;                               // of several Links the one who stepped in

    public override int[] Floors => [60];
    // (while it hopes, and while he rides: what is played in such a place)
    public override (string File, double Again) Song => (_does is Does.Asks or Does.Rides or Does.Arrives ? "lift_ride" : "lift", 0);
    public override string Name => "The Lift";
    public override int BlowsOn(int floor) => 16;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 60. You could have taken the lift." : "Floor 60. You took the stairs again.";

    protected override bool IsOpen => _does == Does.Opens && Age > 8 || _does == Does.Rides && Age > 16 || _does == Does.Arrives && Age > 10;
    protected override int MostHits => 3;
    protected override bool Bites => false;           // (one walks into it, and that is all)
    protected override (int X, int Y, int Wide, int High) Flesh => _does == Does.Rides ? (-26, -56, 52, 60) : (-24, -46, 48, 48);

    protected override bool LooksRound => _does is not (Does.Hunts or Does.Bursts or Does.Rides or Does.Arrives);

    private int Phase => Left > Second ? 1 : Left > Third ? 2 : 3;
    private bool IsLate => Left <= (Phase == 1 ? All - 3 : Phase == 2 ? Second - 3 : 2);
    private float WeightX => 2 * HomeX - X;
    private float WeightY => 2 * MiddleY - Y;

    protected override void Begin(Floor floor)
    {
        _lanes.Clear();
        _bags.Clear();
        (X, Y, Z) = (HomeX, HomeY, 0);
        (_does, _then, _lasts, _step, _said, _missed, _hunts, _rides, _refused) = (Does.Waits, Does.Sulks, 40, 0, 0, 0, 0, 0, 0);
        (_called, _off, _up, _knows, _sunk, _calm, _knock, _weightZ, _fall, _iron) = (0, 0, true, false, 0, 0, 0, 0, 0, false);
        (_toX, _toY, _fromX, _fromY, _worked, _way) = (X, Y, X, Y, 0, 0);
    }

    protected override void Leave()
    {
        _lanes.Clear();
        _bags.Clear();
    }

    private void Do(Does what, int lasts)
    {
        (_does, Age, _lasts) = (what, 0, lasts);
        if (what is Does.Opens or Does.Rides or Does.Arrives)
        {
            Hits = 0;
        }
    }

    private void Mutters(params string[] lines) => Says(lines[_said++ % lines.Length], Tall, 110);

    // ---- what it does

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        bool away = IsAtTheStairs(floor);
        _knock = Math.Max(0, _knock - 1);
        _off = Math.Max(0, _off - 1);
        MoveLanes(floor);
        MoveBags(floor);
        MoveWeight(floor);
        Buttons(floor);
        DeadButtons(floor);
        switch (_does)
        {
            case Does.Waits or Does.Sulks when Age >= _lasts && !away || _called != 0 && Age > 12:
                Next(floor);
                break;
            case Does.Slams:
                Slam(feet);
                break;
            case Does.Spits:
                Spit(feet);
                break;
            case Does.Sinks:
                _sunk = Math.Min(Tall, Age * 4);
                if (Age >= _lasts)
                {
                    Do(Does.Hunts, 78);
                    (_toX, _toY) = Spot(floor, feet);
                }
                break;
            case Does.Hunts:
                Hunt(floor, feet, away);
                break;
            case Does.Bursts:
                Burst(floor);
                break;
            case Does.Travels:
                Travel(floor);
                break;
            case Does.Opens when Age >= _lasts:
                Close();
                break;
            case Does.Shuts or Does.Reels when Age >= _lasts:
                Rest();
                break;
            case Does.Hoists:
                Z = High * Ease(Age / (float)_lasts);
                (X, Y) = (X + (_toX - X) * .08f, Y + (_toY - Y) * .08f);
                if (Age >= _lasts)
                {
                    Do(Does.Hangs, 0);
                    _calm = 41;
                }
                break;
            case Does.Hangs:
                Hang(floor, feet, away);
                break;
            case Does.Falls:
                Fall();
                break;
            case Does.Asks:
                Ask(floor);
                break;
            case Does.Rides:
                if (Crew.IsMany)
                {
                    RideOfOne(floor);
                }
                else
                {
                    Ride(floor);
                }
                break;
            case Does.Arrives when Age >= _lasts:
                Says("Come again. Please.", Tall, 90);
                Do(Does.Shuts, 40);
                break;
        }
        if (Z < 14 && _sunk < 40 && _does is not (Does.Asks or Does.Rides or Does.Arrives or Does.Bursts))
        {
            Solid.KeepOut(floor, X, Y, _does == Does.Opens ? 46 : 38, 16, 8);
        }
    }

    // after a pause: what its state of health asks for
    private void Next(Floor floor)
    {
        if (_called != 0)
        {
            Go(HomeX + _called * (PostX - StopX), PostY - 34, Does.Opens);
            Says(_knows ? "Yes. YES. I am coming." : "...You called?", Tall, 80);
            return;
        }
        if (Phase == 2)
        {
            Hoist();
            return;
        }
        if (Phase == 3 && _iron)
        {
            // the cable tears
            _iron = false;
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
            for (int k = 0; k < 16; k++)
            {
                Motes.Add(WeightX, WeightY, 6 + k, MathF.Cos(k * 2.4f) * 1.6f, MathF.Sin(k * 2.4f), .6f, 40, 7, Dust, DustDark);
            }
        }
        int turn = _step++;
        _worked++;
        if (Phase == 1)
        {
            if (_knows && turn % 3 == 0)
            {
                // now and then it changes its mind
                _up = !_up;
                Game.Sound.PlayEffect(SoundEffect.Switch);
                Says(_up ? "I am going UP." : "I am going DOWN.", Tall, 100);
            }
            switch (turn % 3)
            {
                case 0:
                    Do(Does.Slams, IsLate ? 150 : 100);
                    break;
                case 1:
                    Do(Does.Spits, IsLate ? 100 : 76);
                    break;
                default:
                    Dive(1);
                    break;
            }
            return;
        }
        switch (turn % 4)
        {
            case 0:
                Dive(IsLate ? 3 : 2);
                Says(IsLate ? "I even hung up a PICTURE." : "You never even TRIED me!", Tall, 80);
                break;
            case 1:
                Do(Does.Slams, 160);
                break;
            case 2:
                Do(Does.Spits, 100);
                break;
            default:
                Go(HomeX, HomeY, Does.Asks);
                break;
        }
    }

    private void Rest()
    {
        if (Phase == 2)
        {
            Hoist();
            return;
        }
        Do(Does.Sulks, Phase == 1 ? 74 : 46);
        if (_step % 3 == 1)
        {
            Mutters(Phase == 1 ? s_sulks : s_hurt);
        }
    }

    private static readonly string[] s_sulks = ["Sixty floors. On FOOT.", "Stairs. What do they have?", "I have music, you know.", "I am not talking to you.", "Fifty-nine times you said no."];
    private static readonly string[] s_hurt = ["Stairs do not even move.", "I polished my buttons for you.", "It is warm in here, you know."];
    private static readonly string[] s_clinks = ["Please use the button.", "Knocking does not help.", "Mind the paint."];
    private static readonly string[] s_opens = ["No! That is PRIVATE!", "Do not look at my lamp!", "Why do I always open?"];

    // ---- its buttons

    /// Where a call button stands (its foot).
    private static (float X, float Y) Post(int side) => (HomeX + side * PostX, PostY);

    private void Buttons(Floor floor)
    {
        if (Phase != 1 || IsDead || _called != 0 || _does is Does.Opens or Does.Shuts or Does.Waits || _does == Does.Travels && _then == Does.Opens)
        {
            return;
        }
        foreach (int side in s_sides)
        {
            var (x, y) = Post(side);
            if (!FightTools.IsCut(floor, x, y - 8, 34, 18))
            {
                continue;
            }
            if (_knows && side < 0 != _up)
            {
                _missed++;
                _off = 150;
                InVain(floor, x, y - 14);
                Says(_up ? "That is DOWN. I go UP." : "That is UP. I go DOWN.", Tall, 110);
                return;
            }
            _called = side;
            WasRight(floor, x, y - 14);
            Game.Sound.PlayEffect(SoundEffect.Switch);
            LiftSign.Ring();
            return;
        }
    }

    private static readonly int[] s_sides = [-1, 1];

    /// The buttons do nothing now: it still has something to say first.
    private bool IsDead => _off > 0 || _worked < (_knows ? 2 : 1);

    private void Go(float x, float y, Does then)
    {
        (_fromX, _fromY, _toX, _toY, _then) = (X, Y, x, y, then);
        Do(Does.Travels, Up + Between + Down);
        Game.Sound.PlayEffect(SoundEffect.MantleSlide);
    }

    // up its cable and out of the picture, and down again somewhere else
    private void Travel(Floor floor)
    {
        const float top = 260;
        if (Age <= Up)
        {
            Z = top * MathF.Pow(Age / (float)Up, 2);
        }
        else if (Age > Up + Between)
        {
            (X, Y) = Carried(floor, _toX, _toY, 34);
            float t = 1 - (Age - Up - Between) / (float)Down;
            Z = top * t * t;
        }
        if (Age < _lasts)
        {
            return;
        }
        Z = 0;
        Game.Sound.PlayEffect(SoundEffect.Thud);
        LiftSign.Ring();
        if (_then == Does.Opens)
        {
            Open(Fair(210, 260));
            return;
        }
        Do(_then, _then == Does.Asks ? 360 : 40);
        if (_then == Does.Asks)
        {
            Says(_rides == 0 ? "One floor. Just one." : "Once more? With hands off?", Tall, 80);
            Game.Sound.PlayEffect(SoundEffect.DoorOpen);
        }
    }

    private void Open(int frames)
    {
        Do(Does.Opens, frames);
        Game.Sound.PlayEffect(SoundEffect.DoorOpen);
        Mutters(s_opens);
        (_called, _knows, _missed, _worked) = (0, _knows || Phase == 1, 0, 0);
        _lanes.RemoveAll(l => l.Age < LaneWarns);
    }

    private void Close()
    {
        Do(Does.Shuts, 40);
        Game.Sound.PlayEffect(SoundEffect.DoorShut);
        _off = 60;
    }

    protected override void Struck(Floor floor)
    {
        for (int k = 0; k < 8; k++)
        {
            Motes.Add(X, Y + 2, 38, 2.4f * (Dice.NextSingle() - .5f), Dice.NextSingle() * .8f, 1.2f + Dice.NextSingle(), 46, 4, Spark, Brass, true);
        }
        if (Hits < MostHits && Left != Second && Left != Third)
        {
            return;
        }
        if (_does == Does.Rides)
        {
            PutHimOut(floor);
            Says("In THERE? During the MUSIC?", Tall, 120);
        }
        else if (Left == Second)
        {
            Says("I need to hang up for a while.", Tall, 110);
            foreach (int side in s_sides)
            {
                // (nobody is going to call it any more)
                var (x, y) = Post(side);
                for (int k = 0; k < 12; k++)
                {
                    Motes.Add(x, y, k * 3, MathF.Cos(k * 2.4f), MathF.Sin(k * 2.4f) * .5f, .4f, 34, 7, Dust, DustDark);
                }
            }
        }
        else if (Left == Third)
        {
            Says("Even my weight has left me.", Tall, 110);
        }
        Do(Does.Reels, 56);
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        _off = 60;
        if (Phase == 3)
        {
            _step = 0;
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (_does == Does.Asks)
        {
            Refuse();
        }
        else if (_does == Does.Sulks && Dice.Next(3) == 0)
        {
            Mutters(s_clinks);
        }
    }


    // ---- "mind the doors"

    private void Slam((int X, int Y) feet)
    {
        int pairs = Phase == 3 ? 3 : IsLate ? 2 : 1;
        if (Age % 40 == 6 && Age / 40 < pairs)
        {
            float y = Math.Clamp(feet.Y - 2, 240, 446);
            _lanes.Add(new Lane { Y = y, Meet = Math.Clamp(feet.X, 150, 362) });
            if (Phase == 3)
            {
                // and the one beside it: there is one way out, not two
                float beside = y + (y > 343 ? -50 : 50);
                _lanes.Add(new Lane { Y = beside, Meet = Math.Clamp(feet.X, 150, 362) });
            }
            Game.Sound.PlayEffect(SoundEffect.Rattle);
            if (Age < 40)
            {
                Says("Mind the doors.", Tall, 70);
            }
        }
        if (Age >= _lasts)
        {
            Rest();
        }
    }

    /// How far the leaves still are from each other's seam, 1 wide apart to 0 shut.
    private static float Gap(Lane lane) => lane.Age < LaneWarns ? 1 : lane.Age < LaneWarns + LaneShuts ? 1 - MathF.Pow((lane.Age - LaneWarns + 1) / (float)LaneShuts, 2)
        : lane.Age < LaneWarns + LaneShuts + LaneStays ? 0 : Math.Min(1, MathF.Pow((lane.Age - LaneWarns - LaneShuts - LaneStays) / (float)LaneOpens, 2));

    /// The seam of its left leaf and that of the right one.
    private static (float Left, float Right) Seams(Lane lane) => (lane.Meet + (84 - lane.Meet) * Gap(lane), lane.Meet + (428 - lane.Meet) * Gap(lane));

    private void MoveLanes(Floor floor)
    {
        foreach (var lane in _lanes)
        {
            var before = Seams(lane);
            lane.Age++;
            var (left, right) = Seams(lane);
            if (lane.Age >= LaneWarns && lane.Age < LaneWarns + LaneShuts)
            {
                // (all the way it has come in this frame)
                Hit(floor, (left + before.Left) / 2 - 18, lane.Y - 5, 19 + (left - before.Left) / 2, 6);
                Hit(floor, (right + before.Right) / 2 + 18, lane.Y - 5, 19 + (before.Right - right) / 2, 6);
            }
            if (lane.Age == LaneWarns + LaneShuts)
            {
                Game.Sound.PlayEffect(SoundEffect.Crash);
                Crooked.Heavy("the Lift's doors");
                for (int k = 0; k < 8; k++)
                {
                    Motes.Add(lane.Meet, lane.Y, 6 + k * 6, MathF.Cos(k * 2.4f) * 1.4f, .5f, .5f, 24, 5, Spark, Brass);
                }
            }
        }
        _lanes.RemoveAll(l => l.Age >= LaneWarns + LaneShuts + LaneStays + LaneOpens);
    }

    // ---- its buttons again, the small ones

    private void Spit((int X, int Y) feet)
    {
        if (Age == 2)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
            Mutters("Press one. Any one.", "Which floor? THIS one?", "Hold the button. HOLD it.");
        }
        if (Age == 40 || Age == 72 && (IsLate || Phase == 3))
        {
            Game.Sound.PlayEffect(SoundEffect.Cannon);
            int count = Age == 72 ? 6 : IsLate || Phase == 3 ? 7 : 5;
            float way = MathF.Atan2(feet.Y - Y, feet.X - X);
            for (int k = 0; k < count; k++)
            {
                float to = way + (k - (count - 1) / 2f) * .3f;
                Shots.Add([Button(Dice.Next(1, 10))], X + 10 * MathF.Cos(to), Y + 4 + 4 * MathF.Sin(to), 26, 1.75f * MathF.Cos(to), 1.75f * MathF.Sin(to), .3f, 170, true);
            }
        }
        if (Age >= _lasts)
        {
            Rest();
        }
    }

    // ---- down, and up again from below

    private void Dive(int times)
    {
        _hunts = times;
        Do(Does.Sinks, 30);
        Game.Sound.PlayEffect(SoundEffect.StairsDown);
        if (Phase == 1)
        {
            Says("Going down.", Tall, 28);
        }
    }

    // under Link, but whole on the floor and not under a button
    private (float X, float Y) Spot(Floor floor, (int X, int Y) feet)
    {
        float x = feet.X, y = feet.Y + 2;
        if (Phase == 1)
        {
            x = Math.Clamp(x, HomeX - PostX + 52, HomeX + PostX - 52);
        }
        return Carried(floor, x, y, 34);
    }

    private void Hunt(Floor floor, (int X, int Y) feet, bool away)
    {
        if (Age <= 34)
        {
            var (x, y) = away ? (HomeX, HomeY) : Spot(floor, feet);
            (_toX, _toY) = (_toX + (x - _toX) * .16f, _toY + (y - _toY) * .16f);
        }
        if (Every(12))
        {
            Game.Sound.PlayEffect(Age < 34 ? SoundEffect.MenuCursor : SoundEffect.Rattle);
        }
        if (Age < _lasts)
        {
            return;
        }
        (X, Y) = Carried(floor, _toX, _toY, 34);
        Do(Does.Bursts, 48);
        LiftSign.Ring();
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Crooked.Heavy("the Lift, from below");
        for (int k = 0; k < 14; k++)
        {
            float turn = k * MathF.Tau / 14;
            Motes.Add(X + 36 * MathF.Cos(turn), Y - 6 + 12 * MathF.Sin(turn), 2, 1.5f * MathF.Cos(turn), .8f * MathF.Sin(turn), .8f, 30, 6, Dust, DustDark);
        }
    }

    private void Burst(Floor floor)
    {
        _sunk = Math.Max(0, Tall - Age * 14);
        if (Age < 9)
        {
            Hit(floor, X, Y - 6, 33, 9);
        }
        else
        {
            Solid.KeepOut(floor, X, Y, 38, 16, 8);
        }
        if (Age < _lasts)
        {
            return;
        }
        if (--_hunts > 0)
        {
            Do(Does.Sinks, 24);
            Game.Sound.PlayEffect(SoundEffect.StairsDown);
            return;
        }
        Rest();
    }

    // ---- the other end of the cable

    private void Hoist()
    {
        if (!_iron)
        {
            Says("What goes up must have a weight.", Tall, 120);
        }
        _iron = true;
        _fall = 0;
        // to the nearest place of the ring: then the weight comes down at the other side
        _way = MathF.Atan2((Y - MiddleY) / WideY, (X - HomeX) / WideX);
        (_toX, _toY) = Ring(_way);
        Do(Does.Hoists, 80);
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    private void Hang(Floor floor, (int X, int Y) feet, bool away)
    {
        if (!away)
        {
            // it goes round to his side, and so the weight to the other; whoever cuts across the middle is faster
            float want = MathF.Atan2((feet.Y - MiddleY) / WideY, (feet.X - HomeX) / WideX), off = MathF.IEEERemainder(want - _way, MathF.Tau);
            if (_calm > 40)
            {
                _way += Math.Clamp(off, IsLate ? -.012f : -.0095f, IsLate ? .012f : .0095f);
            }
            (X, Y) = Ring(_way);
            int often = IsLate ? 54 : 70;
            if (Age % often == often - 1)
            {
                Drop(floor, feet.X, feet.Y);
                if (IsLate && Dice.Next(2) == 0)
                {
                    Drop(floor, feet.X + Dice.Next(-70, 71), feet.Y + Dice.Next(-50, 51));
                }
                if (Age % (3 * often) == often - 1)
                {
                    Mutters("Going down!", "Is this your bag?", "Lost property!", "Three persons at most. You are four.");
                }
            }
        }
        if (IsLate && Age % 216 == 120 && !away)
        {
            _lanes.Add(new Lane { Y = Math.Clamp(feet.Y - 2, 240, 446), Meet = Math.Clamp(feet.X, 150, 362) });
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (++_calm > Fair(110, 160))
        {
            Z = Math.Min(High, Z + .2f);
        }
        if (_knock > 0 || !FightTools.IsCut(floor, WeightX, WeightY - 10, 38, 26))
        {
            return;
        }
        (_knock, _calm) = (18, 0);
        Z -= High / 3f + .5f;
        WasRight(floor, WeightX, WeightY - 24);
        Game.Sound.PlayEffect(SoundEffect.Clank);
        for (int k = 0; k < 8; k++)
        {
            Motes.Add(WeightX, WeightY, 20 + k * 2, MathF.Cos(k * 2.4f) * 1.8f, MathF.Sin(k * 2.4f), .6f, 22, 4, Spark, Brass);
        }
        if (Z > 1)
        {
            Mutters("Leave him alone!", "Do NOT wake him!", "We are in BALANCE here!");
            return;
        }
        _fall = 1;
        Z = 14;
        Do(Does.Falls, 0);
    }

    private void Fall()
    {
        _fall += .5f;
        Z -= _fall;
        if (Z > 0)
        {
            return;
        }
        Z = 0;
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Crooked.Heavy("the Lift");
        for (int k = 0; k < 14; k++)
        {
            float turn = k * MathF.Tau / 14;
            Motes.Add(X + 36 * MathF.Cos(turn), Y - 2 + 10 * MathF.Sin(turn), 2, 1.5f * MathF.Cos(turn), .8f * MathF.Sin(turn), .5f, 30, 6, Dust, DustDark);
        }
        Open(Fair(270, 320));
    }

    private static (float X, float Y) Ring(float way) => (HomeX + WideX * MathF.Cos(way), MiddleY + WideY * MathF.Sin(way));

    /// How high the weight hangs when the cabin is where it is: the one goes up when the other comes down.
    private float WeightHangs => 6 + (High - Math.Clamp(Z, 0, High)) * .45f;

    private void MoveWeight(Floor floor)
    {
        if (!_iron)
        {
            _weightZ = 0;
            return;
        }
        float to = WeightHangs;
        _weightZ += Math.Clamp(to - _weightZ, -1.6f, 2.4f);
    }

    private void Drop(Floor floor, float x, float y)
    {
        (x, y) = (Math.Clamp(x, 114, 398), Math.Clamp(y, 236, 448));
        _bags.Add(new Bag { X = x, Y = y, FromX = X, FromY = Y + 4, FromZ = Z + 10, Kind = Dice.Next(8) == 0 ? 3 : Dice.Next(3) });
        Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
    }

    private void MoveBags(Floor floor)
    {
        foreach (var bag in _bags)
        {
            if (++bag.Age != BagFlies)
            {
                continue;
            }
            Game.Sound.PlayEffect(bag.Kind == 3 ? SoundEffect.Shatter : SoundEffect.HammerPound);
            if (bag.Kind == 3)
            {
                Game.Sound.PlayEffect(SoundEffect.Chime);     // (it was in tune)
            }
            Hit(floor, bag.X, bag.Y - 4, 15, 9);
            for (int k = 0; k < 12; k++)
            {
                Motes.Add(bag.X, bag.Y, 8, 2.4f * MathF.Cos(k * 2.4f), 1.2f * MathF.Sin(k * 2.4f), 1.4f + k % 3 * .4f, 44, 5, s_inside[k % s_inside.Length], k % 2 == 0 ? Dust : DustDark, true);
            }
        }
        _bags.RemoveAll(b => b.Age >= BagFlies);
    }

    // ---- "please step in"

    private bool IsInside((int X, int Y) feet) => Math.Abs(feet.X - X) < 17 && feet.Y > Y - 16 && feet.Y < Y + 5;

    private bool StepsIn(Floor floor)
    {
        if (Game.Link.State != LinkState.Ground || !IsInside(FightTools.Feet(floor)))
        {
            return false;
        }
        _rider = Crew.Now;
        return true;
    }

    private void Ask(Floor floor)
    {
        if (Age > 20 && (Crew.IsMany ? Crew.Is(StepsIn, floor) : StepsIn(floor)))
        {
            _rides++;
            Do(Does.Rides, 330);
            Game.Sound.PlayEffect(SoundEffect.DoorShut);
            LiftSign.Ring();
            Says(_rides == 1 ? "You came in. You CAME IN." : "He is back. Act normal.", Tall, 100);
            _lanes.Clear();
            return;
        }
        if (Age == 190)
        {
            Says("There is a mirror. And a rail.", Tall, 120);
        }
        if (Age >= _lasts)
        {
            Says("The stairs, then. Fine. FINE.", Tall, 90);
            Snap();
        }
    }

    // the sword goes before him: then not
    private void Refuse()
    {
        Says("Not with THAT in your hand!", Tall, 90);
        Snap();
    }

    private void Snap()
    {
        Do(Does.Shuts, 34);
        Game.Sound.PlayEffect(SoundEffect.DoorShut);
        _step = 1;       // (the doors come next, and then it asks again)
    }

    // the others wait outside
    private void RideOfOne(Floor floor)
    {
        if (_rider < Crew.Count && Crew.Stands(Crew.All[_rider]))
        {
            Crew.As(Crew.All[_rider], () => Ride(floor));
            return;
        }
        Says("He fell asleep. In ME.", Tall, 110);   // (out of hearts in there)
        Do(Does.Arrives, 190);
    }

    private void PutHimOut(Floor floor) => Crew.As(_rider < Crew.Count && Crew.Stands(Crew.All[_rider]) ? Crew.All[_rider] : null, () => PutOut(floor));

    // it stands where it stood. Nobody tells it
    private void Ride(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        Game.Link.X += (int)(Math.Clamp(lx, X - 6, X + 6) - lx);
        Game.Link.Y += (int)(Math.Clamp(ly, Y - 7, Y - 3) - ly);
        if (Age == 40)
        {
            Tower.Now.Announce("Going up.");
        }
        if (Age == 150)
        {
            Says(_rides % 2 == 1 ? "So. Do you like brass?" : "I usually ride alone.", Tall, 110);
        }
        if (Every(26) && Age < 280)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if (Age < _lasts)
        {
            return;
        }
        PutOut(floor);
        LiftSign.Ring();
        Tower.Now.Announce($"Floor {floor.Number}. We have arrived.");
        Says("Best. Ride. EVER.", Tall, 130);
        Do(Does.Arrives, 190);
    }

    // onto the carpet in front of it
    private void PutOut(Floor floor)
    {
        var stand = floor.NearestStand((int)X - 8, (int)Y + 14);
        (Game.Link.X, Game.Link.Y) = (floor.ToWorldX(stand.X), floor.ToWorldY(stand.Y - 8));
        Game.Sound.PlayEffect(SoundEffect.DoorOpen);
    }

    // (the engine's own touch takes nearly half of his hearts up here)
    private static void Hit(Floor floor, float x, float y, float halfWide, float halfHigh) => FightCrew.Hurt(floor, x, y, halfWide, halfHigh, 8);

    private static float Ease(float t) => Math.Clamp(t, 0, 1) is var c ? c * c * (3 - 2 * c) : 0;

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        // (no square goes under it, under its buttons or its weight, nor where it wants to stand)
        foreach (int k in s_sides)
        {
            yield return ((int)X + k * 26 - 8, (int)Y - 10);
            yield return ((int)HomeX + k * 26 - 8, (int)HomeY - 10);
            if (Phase == 1)
            {
                yield return ((int)Post(k).X - 8, (int)PostY - 10);
                yield return ((int)HomeX + k * (int)(PostX - StopX) - 8, (int)PostY - 44);
            }
        }
        if (_iron)
        {
            yield return ((int)WeightX - 8, (int)WeightY - 10);
        }
    }

    // ---- for the robot

    public string Now => _does.ToString();

    public (float X, float Y, (float X, float Y)? Strikes)? Wish(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        switch (_does)
        {
            case Does.Opens or Does.Arrives when Hits < MostHits:
                // (round its corner: it is as solid as a wardrobe)
                return fy < Y + 12 && Math.Abs(fx - X) > 16 ? (X + (fx < X ? -58 : 58), Y + 26, null) : Reach(X, Y + 28, X, Y - 10);
            case Does.Rides:
                return Hits < MostHits ? (fx, fy, (X, fy - 30)) : null;
            case Does.Asks:
                // round it to the carpet, then in
                return fy < Y + 14 && Math.Abs(fx - X) > 12 ? (X + (fx < X ? -56 : 56) * (fy < Y + 6 ? 1 : 0), Y + 30, null) : (X, Y - 4, null);
            case Does.Hangs:
                return Math.Abs(fx - WeightX) < 34 && Math.Abs(fy - WeightY + 4) < 32 ? (fx, fy, (WeightX, WeightY - 6)) : (WeightX, WeightY, null);
        }
        if (Phase == 1 && !IsDead && _called == 0 && _does is not (Does.Shuts or Does.Waits))
        {
            var (x, y) = Post(_up ? -1 : 1);
            return Reach(x, y + 24, x, y - 8);
        }
        return null;

        (float, float, (float, float)?)? Reach(float x, float y, float atX, float atY) => FightTools.Far(fx, fy, x, y) < 9 ? (fx, fy, (atX, atY)) : (x, y, null);
    }

    public override (int X, int Y)? Target(Floor floor) => null;

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_does is Does.Hunts or Does.Bursts && (_does == Does.Hunts || Age < 9))
        {
            yield return ((int)(_does == Does.Hunts ? _toX : X), (int)(_does == Does.Hunts ? _toY : Y) - 6, 58);
        }
        foreach (var lane in _lanes.Where(l => l.Age > 6 && l.Age < LaneWarns + LaneShuts))
        {
            yield return (FightTools.Feet(floor).X, (int)lane.Y - 2, 26);
        }
        foreach (var bag in _bags)
        {
            yield return ((int)bag.X, (int)bag.Y - 2, 32);
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
