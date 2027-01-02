using Triforge.Api;

namespace HyruleBelow;

/// Exact Change, floor 20: the vending machine of the staff canteen. Its glass is thick, and nobody gets into it from the
/// front.
/// 1. Three buttons in the floor. Who orders something sees it get stuck, as always, at one side of the glass; a blow
///    against that side frees it, and the door flies open. What is sold out it cannot throw any more: Link chooses.
/// 2. Sold out, it comes walking, one corner after the other. Pushed when it leans away it swings further, and falls over.
/// 3. One button is left: E5, the sandwich from the opening day. It likes Link and hops after him; the machine is afraid of
///    it. Who leads it there needs no sword before.
/// The end: it falls over by itself, and then, at last, the stuck bag drops out. With the exact change.
/// What flies about and how it looks: Own.VendFight.Goods.cs, Own.VendFight.Look.cs. Drawings: tools/art/vend.py.
internal sealed partial class VendFight : OwnFight, IWished
{
    private const int TiltAt = 8, LastAt = 4;          // blows left when it begins to walk, and when only E5 is left
    private const float HomeX = 256, HomeY = 296;
    private const int PadY = 344, PadWide = 24, PadHigh = 14;       // (so near that his bar never lies over them)
    private const int High = 84;                       // where its words begin
    private const int Half = 36;                       // frames of a swing to one side
    private const float Rest = 3, Tumbles = 10;           // how far it swings by itself, and when it falls
    private const int JetWarns = 46, JetLasts = 44, JetLong = 158;

    private enum Does { Waits, Loads, Spits, Aims, Tosses, Shakes, Sprays, Vends, Jams, Frees, Opens, Slams, Rocks, Tips, Lies, Rises, Goes, Begs, Brings, Flees, Faints, Gulps }

    private static readonly int[] s_padX = [176, 256, 336];
    private static readonly string[] s_goods = ["can", "chips", "bar"];
    private static readonly string[] s_stuck = ["It is stuck. Do not hit that side!", "Stuck. At that side, as always.", "It always does that. That side."];
    private static readonly string[] s_glass = ["Please do not tap the glass.", "The glass is thicker than you.", "That is my front.", "No refunds."];
    private static readonly string[] s_front = ["Fingerprints! And read the sign.", "The front is fine. My side is not.", "You are leaning on the menu."];
    private static readonly string[] s_begs = ["Anything but E5.", "It blinks at night.", "It paid rent once.", "We do not say its name.", "I am not even plugged in!"];

    private readonly bool[] _sold = new bool[3];
    private Does _does;
    private int _lasts, _turn, _order, _said, _paid, _tips;
    private readonly int[] _pressed = new int[Crew.Most], _stands = new int[Crew.Most];   // (each Link's own feet)
    private int _wag;                                  // its finger says no for so long
    private bool _right;                               // the side it is stuck at, or it falls to
    private bool _pushed, _late;                       // (late: only E5 is left)
    private float _swing, _lean;                       // how far it swings, and how far it leans now (to the right: more than 0)
    private int _beat;                                 // of its walk
    private float _jet;                                // the way of the foam
    private float _toX, _toY;

    public override int[] Floors => [20];
    public override (string File, double Again) Song => (_late ? "vend_late" : "vend", 0);
    public override string Name => "Exact Change";
    public override int BlowsOn(int floor) => 14;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 20. The canteen. Exact change only." : "Floor 20. It kept your money.";

    protected override bool IsOpen => _does is Does.Opens or Does.Faints && Age > 4 || _does == Does.Lies && Age > 6;
    protected override int MostHits => 2;
    protected override int SpeaksAside => 46;
    protected override bool Bites => false;            // (furniture: one walks into it, and that is all)
    protected override (int X, int Y, int Wide, int High) Flesh => _does == Does.Lies ? (-44, -40, 88, 42) : (-30, -40, 60, 42);

    private int Phase => Left > TiltAt ? 1 : Left > LastAt ? 2 : 3;

    protected override void Begin(Floor floor)
    {
        Leave();
        (X, Y) = (HomeX, HomeY);
        (_turn, _order, _said, _paid, _tips, _beat) = (0, -1, 0, 0, 0, 0);
        Array.Fill(_pressed, -1);
        Array.Clear(_stands);
        (_right, _pushed, _late, _swing, _lean) = (false, false, Phase == 3, Rest, 0);
        for (int k = 0; k < 3; k++)
        {
            _sold[k] = Phase > 1 || k < (All - Left) / 2;
        }
        Do(Phase switch { 1 => Does.Waits, 2 => Does.Rocks, _ => Does.Begs }, Fair(70, 150));
        MakeE5(floor);
    }

    protected override void Leave()
    {
        _goods.Clear();
        _e5.Is = Crawls.Inside;
    }

    protected override bool LooksRound => _does is not (Does.Spits or Does.Tosses or Does.Sprays);

    private void Do(Does what, int lasts = 0) => (_does, Age, _lasts) = (what, 0, lasts);

    private void Mutters(string[] lines) => Says(lines[_said++ % lines.Length], High, 96);

    private static int SideOf((int X, int Y) feet, float x) => feet.X > x + 22 ? 1 : feet.X < x - 22 ? -1 : 0;

    // ---- its day

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        bool away = IsAtTheStairs(floor);
        MoveGoods(floor);
        MoveE5(floor, feet);
        if (Crew.IsMany)
        {
            Crew.Each(Press, floor);
        }
        else
        {
            Press(floor);
        }
        switch (_does)
        {
            case Does.Waits: Wait(away); break;
            case Does.Loads: Load(feet, away); break;
            case Does.Aims: AimAt(feet, away); break;
            case Does.Shakes: Shake(feet, away); break;
            case Does.Sprays: Spray(floor); break;
            case Does.Spits or Does.Tosses when Age >= _lasts: Next(); break;
            case Does.Vends: Vend(); break;
            case Does.Jams: Jam(feet, away); break;
            case Does.Frees: Free(); break;
            case Does.Opens when Age >= _lasts: Shut("Closed again. Hygiene."); break;
            case Does.Slams when Age >= _lasts: AfterSlam(); break;
            case Does.Rocks: Rock(floor, feet, away); break;
            case Does.Tips: Tip(floor); break;
            case Does.Lies when Age >= _lasts || Hits >= MostHits && Hurt < 6: Do(Does.Rises, 44); break;
            case Does.Rises: Rise(); break;
            case Does.Goes: Go(floor); break;
            case Does.Begs: Beg(away); break;
            case Does.Brings: Bring(floor); break;
            case Does.Flees: Flee(floor); break;
            case Does.Faints when Age >= _lasts || Hits >= MostHits && Hurt < 6: StartGulp(); break;
            case Does.Gulps: Gulp(); break;
        }
        _wag = Math.Max(0, _wag - 1);
        OwnBulk.KeepOut(floor, X, Y, _does == Does.Lies ? 45 : 37);   // (nobody walks through it)
    }

    private void Next()
    {
        if (Phase == 2)
        {
            Do(Does.Rocks);
            return;
        }
        Do(Phase == 1 ? Does.Waits : Does.Begs, Phase == 1 ? Fair(74, 104) - 16 * _sold.Count(s => s) : Fair(84, 110));
    }

    // ---- the buttons in the floor

    /// The button Link stands on, 0 to 2; -1: none.
    private static int PadUnder((int X, int Y) feet) => Array.FindIndex(s_padX, x => Math.Abs(feet.X - x) < PadWide && Math.Abs(feet.Y - PadY) < PadHigh);

    private bool Sells(int pad) => Phase == 1 ? !_sold[pad] : Phase == 3 && pad == 1 && _e5.Is == Crawls.Inside && _does is not (Does.Rises or Does.Goes or Does.Lies or Does.Gulps);

    private void Press(Floor floor)
    {
        int me = Crew.Now, now = Game.Link.State == LinkState.Ground ? PadUnder(FightTools.Feet(floor)) : -1;
        if (now == _pressed[me])
        {
            // (it lit up under his feet: whoever stays on it means it)
            _stands[me] = now >= 0 && _order < 0 && Sells(now) ? _stands[me] + 1 : 0;
            if (_stands[me] < 30)
            {
                return;
            }
        }
        (_pressed[me], _stands[me]) = (now, 0);
        if (now < 0)
        {
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Switch);
        if (!Sells(now))
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        if (_order < 0 && _does is not (Does.Vends or Does.Jams or Does.Frees or Does.Opens or Does.Slams or Does.Brings))
        {
            _order = now;
            Game.Sound.PlayEffect(SoundEffect.KeyClink);
        }
    }

    // ---- one: a customer

    private void Wait(bool away)
    {
        if (Age == 24 && _turn == 0)
        {
            Says("Please choose. The buttons are in the floor.", High, 130);
        }
        if (_order >= 0)
        {
            Do(Does.Vends, 64);
            Says(Game.Link.Rupees > 0 ? "One rupee. Thank you." : "On the house. I hate that.", High, 60);
            if (Game.Link.Rupees > 0)
            {
                Game.Link.Rupees--;
                _paid++;
            }
            return;
        }
        if (Age < _lasts || away)
        {
            return;
        }
        // what is sold out it cannot throw
        while (_sold[_turn % 3])
        {
            _turn++;
        }
        Throws(_turn++ % 3);
    }

    private void Throws(int what)
    {
        Game.Sound.PlayEffect(SoundEffect.Rattle);
        if (what == 0)
        {
            Do(Does.Loads, Fair(40, 50));
        }
        else
        {
            _kind = what == 1 ? Goods.Bag : Goods.Bar;
            Do(Does.Aims, Fair(38, 48));
        }
    }

    private void Vend()
    {
        if (Every(14))
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (Age < _lasts)
        {
            return;
        }
        // never twice at the same side
        _right = !_right;
        Game.Sound.PlayEffect(SoundEffect.Bonk);
        Do(Does.Jams, Fair(420, 600));
        Mutters(s_stuck);
    }

    // it hangs there; meanwhile small change comes out of the wrong slot
    private void Jam((int X, int Y) feet, bool away)
    {
        if (Age % 136 == 84 && !away)
        {
            Game.Sound.PlayEffect(SoundEffect.RupeeCounter);
        }
        if (Age % 136 == 120 && !away)
        {
            Coins(feet, 3, .42f);
        }
        if (Age < _lasts)
        {
            return;
        }
        Says("Sorry. Please order again.", High, 90);
        _order = -1;
        Do(Does.Slams, 26);
    }

    private void Free()
    {
        if (Age == 14)
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
        }
        if (Age < _lasts)
        {
            return;
        }
        Hits = 0;
        Game.Sound.PlayEffect(SoundEffect.DoorOpen);
        Game.Sound.PlayEffect(SoundEffect.Chime);
        Do(Does.Opens, Fair(200, 260));
    }

    private void Shut(string words)
    {
        Says(words, High, 80);
        _order = -1;
        Do(Does.Slams, 30);
    }

    private void AfterSlam()
    {
        if (Phase == 1)
        {
            Next();
            return;
        }
        _swing = Rest;
        _beat = 0;
        Do(Does.Rocks);
        Says("SOLD OUT. Now I come to you.", High, 120);
    }

    // ---- blows

    protected override void Struck(Floor floor)
    {
        for (int k = 0; k < 9; k++)
        {
            Motes.Add(X + Dice.Next(-14, 14), Y, 30, 3 * (Dice.NextSingle() - .5f), Dice.NextSingle() - .3f, 1.3f + Dice.NextSingle(), 46, 4, Gold, GoldDark, true);
        }
        if (_does != Does.Opens || Hits < MostHits && Phase == 1)
        {
            if (_does == Does.Faints && Hits < MostHits)
            {
                Says("Is it gone?", High, 60);
            }
            return;
        }
        _sold[_order] = true;
        string words = Phase > 1 ? "That was the last one." : _order switch { 0 => "Drinks are SOLD OUT.", 1 => "Crisps are SOLD OUT.", _ => "Sweets are SOLD OUT." };
        Shut(words);
        Game.Sound.PlayEffect(SoundEffect.DoorShut);
    }

    protected override void Clinked(Floor floor)
    {
        int side = SideOf(FightTools.Feet(floor), X);
        switch (_does)
        {
            case Does.Jams when side == (_right ? 1 : -1):
                // that is how it is done, everywhere
                Game.Sound.PlayEffect(SoundEffect.HeavyPush);
                Game.Sound.PlayEffect(SoundEffect.EnemyHitBig);
                Spark(side);
                WasRight(floor);
                Do(Does.Frees, 30);
                return;
            case Does.Jams:
                Says(side == 0 ? "Not the front!" : "Other side.", High, 60);
                return;
            case Does.Rocks when side != 0:
                Push(floor, side);
                return;
        }
        if (_does is Does.Waits or Does.Rocks or Does.Begs && _wag == 0)
        {
            Mutters(_does == Does.Rocks ? s_front : s_glass);
            _wag = 60;
        }
    }

    private void Spark(int side)
    {
        for (int k = 0; k < 8; k++)
        {
            Motes.Add(X + side * 32, Y, 26, side * (.4f + 1.6f * Dice.NextSingle()), Dice.NextSingle() - .5f, 1.6f * Dice.NextSingle(), 26, 5, Light, Gold);
        }
    }


    // ---- two: it walks

    // never so near to an edge that nobody can stand at its side
    private static (float X, float Y) RoomFor(Floor floor, float x, float y) => Carried(floor, Math.Clamp(x, 156, 356), Math.Clamp(y, 272, 436), 34);

    private int LeanFrame => Math.Clamp((int)MathF.Round(_lean * .42f), -4, 4) + 4;

    private void Rock(Floor floor, (int X, int Y) feet, bool away)
    {
        _beat++;
        _swing = Math.Max(Rest, _swing - Fair(.016f, .008f));
        float before = _lean;
        _lean = _swing * MathF.Sin(_beat * MathF.PI / Half);
        if (_beat % Half == 0)
        {
            // the raised corner comes down
            int foot = before > 0 ? -1 : 1;
            _pushed = false;
            Game.Sound.PlayEffect(_swing > 6 ? SoundEffect.HammerPound : SoundEffect.Thud);
            for (int k = 0; k < 6; k++)
            {
                Motes.Add(X + foot * 26, Y, 1, foot * .8f * Dice.NextSingle() + (k - 2.5f) * .3f, .4f * (Dice.NextSingle() - .3f), .3f, 22, 5, Light, Dust);
            }
            // toes
            FightCrew.HurtWhere(floor, (X: X + foot * 34, Y: Y - 6), static (toes, at) => Math.Abs(at.X - toes.X) < 8 && Math.Abs(at.Y - toes.Y) < 18, 4, true);
            int steps = _beat / Half, coins = Fair(5, 7);
            if (steps % coins == coins - 3 && !away)
            {
                Game.Sound.PlayEffect(SoundEffect.RupeeCounter);   // (it counts them first)
            }
            if (steps % coins == coins - 2 && !away)
            {
                Coins(feet, 3, .5f);
            }
            if (steps % Fair(9, 12) == Fair(8, 11) && _swing < 5 && !away)
            {
                (_lean, _beat) = (0, 0);
                Do(Does.Shakes, Fair(JetWarns, 58));
                Says("I still have foam.", High, 60);
                return;
            }
        }
        if (away)
        {
            return;
        }
        // it wants to stand beside him, and pushes
        float toX = feet.X + (X < feet.X ? -44 : 44), toY = feet.Y + 4;
        float far = FightTools.Far(X, Y, toX, toY);
        if (far > 3 && Math.Abs(_lean) > .8f && _swing < 6)
        {
            float pace = .5f;
            (X, Y) = RoomFor(floor, X + (toX - X) / far * pace, Y + (toY - Y) / far * pace);
        }
    }

    private void Push(Floor floor, int side)
    {
        // it leans away from him: like a swing in a park
        if (_lean * side < Fair(-.9f, -.6f) && !_pushed)
        {
            _pushed = true;
            _swing += Fair(3.3f, 3.6f);
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
            Spark(side);
            WasRight(floor);
            if (_swing >= Tumbles)
            {
                _right = side < 0;
                Do(Does.Tips, 24);
                Game.Sound.PlayEffect(SoundEffect.Fall);
                Says(_tips++ == 0 ? "This is a violation of-" : "Not agai-", High, 40);
            }
            else if (_swing > 6)
            {
                Says(_swing > 8 ? "I am going to fall. STOP." : "Do not do that again.", High, 60);
            }
            return;
        }
        if (!_pushed)
        {
            _swing = Math.Max(Rest, _swing - Fair(1.5f, 0));
        }
    }

    private void Tip(Floor floor)
    {
        (X, Y) = RoomFor(floor, X + (_right ? 1.2f : -1.2f), Y);
        if (Age < _lasts)
        {
            return;
        }
        Hits = 0;
        (_lean, _swing, _beat) = (0, Rest, 0);
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        for (int k = 0; k < 16; k++)
        {
            float turn = k * MathF.Tau / 16;
            Motes.Add(X + 40 * MathF.Cos(turn), Y + 8 * MathF.Sin(turn), 2, 1.6f * MathF.Cos(turn), .8f * MathF.Sin(turn), .3f, 30, 7, Light, Dust);
        }
        Strike(floor, X, Y - 8, 36, 10);
        Do(Does.Lies, Fair(230, 290));
        Says(_tips == 1 ? "I can see under the counter." : "This side up.", 62, 90);
    }

    private void Rise()
    {
        if (Age == 20)
        {
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
        if (Age < _lasts)
        {
            return;
        }
        if (Phase == 3)
        {
            Do(Does.Goes, 300);
            Says("I am going back to my corner.", High, 90);
            return;
        }
        (_beat, _swing) = (0, Rest);
        Do(Does.Rocks);
    }

    private void Go(Floor floor)
    {
        float far = FightTools.Far(X, Y, HomeX, HomeY);
        if (far > 2 && Age < _lasts)
        {
            float pace = Math.Min(far, 1.5f);
            (X, Y) = (X + (HomeX - X) / far * pace, Y + (HomeY - Y) / far * pace);
            if (Every(12))
            {
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
            return;
        }
        (X, Y) = (HomeX, HomeY);
        Do(Does.Begs, Fair(120, 160));
        if (_late)
        {
            return;
        }
        _late = true;
        Says("All sold out. Except E5. Do NOT press E5.", High, 130);
    }

    // ---- three: E5

    private void Beg(bool away)
    {
        if (_order >= 0)
        {
            _order = -1;
            Do(Does.Brings, 84);
            Says("Not E5!", High, 60);
            return;
        }
        if (Age < _lasts || away)
        {
            return;
        }
        if (_turn++ % 2 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.RupeeCounter);
            Do(Does.Loads, Fair(40, 50));
        }
        else
        {
            Do(Does.Shakes, Fair(JetWarns, 58));
        }
        if (_turn % 3 == 1)
        {
            Mutters(s_begs);
        }
    }

    private void Bring(Floor floor)
    {
        if (Every(16) && Age < 60)
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
        }
        if (Age == 60)
        {
            Drop(floor);
        }
        if (Age < _lasts)
        {
            return;
        }
        Do(Does.Flees);
        Says(_e5.Times < 2 ? "Keep it away from ME!" : "It remembers me!", High, 100);
    }

    // as far from it as the floor goes; what he has in his pockets he loses on the way
    private void Flee(Floor floor)
    {
        float dx = X - _e5.X, dy = Y - _e5.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        if (far < Fair(46, 54) && _e5.Is == Crawls.Follows)
        {
            Hits = 0;
            Meet(floor);
            Do(Does.Faints, Fair(230, 280));
            Game.Sound.PlayEffect(SoundEffect.DoorOpen);
            Game.Sound.PlayEffect(SoundEffect.Chime);
            Says(_e5.Times < 2 ? "It touched me." : "Mother.", High, 70);
            return;
        }
        if (far < 120)
        {
            // along the rim when there is no way back
            float sx = Math.Clamp(X + dx / far * 30, 156, 356), sy = Math.Clamp(Y + dy / far * 30, 278, 430);
            float wx = sx - X, wy = sy - Y, long_ = MathF.Sqrt(wx * wx + wy * wy);
            if (long_ > 2)
            {
                float pace = Fair(.72f, .6f);
                (X, Y) = RoomFor(floor, X + wx / long_ * pace, Y + wy / long_ * pace);
            }
        }
        if (Every(12))
        {
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        if (Every(66))
        {
            Roll(Goods.Coin, X, Y - 4, Dice.NextSingle() * MathF.Tau, 1.2f);
        }
    }

    private void StartGulp()
    {
        Do(Does.Gulps, 70);
        Says("Back in. Stay.", High, 70);
    }

    private void Gulp()
    {
        if (Age == 40)
        {
            _e5.Is = Crawls.Inside;
            Game.Sound.PlayEffect(SoundEffect.DoorShut);
        }
        if (Age >= _lasts)
        {
            Do(Does.Begs, 90);
            if (FightTools.Far(X, Y, HomeX, HomeY) > 8)
            {
                Do(Does.Goes, 300);
            }
        }
    }

    // ---- for the robot: it plays like somebody who has understood it

    public string Now => _does + (_does == Does.Rocks ? _swing > 6 ? "!" : "" : "");

    public Wish Wish(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        switch (_does)
        {
            case Does.Jams:
                return Beside(_right ? 1 : -1, true);
            case Does.Frees:
                return Beside(_right ? 1 : -1, false);
            case Does.Opens or Does.Lies or Does.Faints when Hits < MostHits:
                return Beside(near, IsOpen);
            case Does.Rocks:
                return Beside(near, _lean * near < -1.4f && !_pushed);
            case Does.Flees when _e5.Is == Crawls.Follows:
            {
                // the machine stands between them: E5 comes straight after him
                float dx = X - _e5.X, dy = Y - _e5.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                float x = X + dx / far * 56, y = Y + dy / far * 44;
                if (!FightTools.IsFloor(floor, x, y))
                {
                    // (at the rim: past its side then)
                    (x, y) = (X - dy / far * 58 * near, Math.Clamp(Y + dx / far * 40 * near, 240, 440));
                }
                return new Wish(x, y);
            }
        }
        if (_order < 0 && Phase != 2)
        {
            int pad = Phase == 3 ? 1 : Array.FindIndex(_sold, s => !s);
            if (pad >= 0 && Sells(pad) && _pressed[Crew.Now] != pad)
            {
                // (from behind it: round its corner first)
                return fy < Y - 8 && Math.Abs(fx - X) < 46 ? new Wish(X + near * 60, fy) : new Wish(s_padX[pad], PadY);
            }
            if (pad >= 0 && Sells(pad))
            {
                return new Wish(s_padX[pad], PadY + 34);   // (off it, and on it again)
            }
        }
        return null;

        Wish Beside(int side, bool strikes)
        {
            bool there = (fx - X) * side is > 34 && (fx - X) * side < (_does == Does.Lies ? 62 : 53) && (_does != Does.Rocks || (fx - X) * side > 43) && Math.Abs(fy - Y + 4) < 14;
            if ((fx - X) * side < 30 && Math.Abs(fy - Y) < 40)
            {
                return new Wish(X + side * 56, fy > Y - 6 ? Y + 30 : Y - 34);   // (round its corner)
            }
            return new Wish(X + side * (_does == Does.Lies ? 54 : 48), Y - 4, strikes && there ? (X, Y - 8) : null);
        }
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_does is Does.Shakes && Age > 14 || _does == Does.Sprays)
        {
            for (int far = 30; far < JetLong && Y + far * MathF.Sin(_jet) > 212; far += 24)
            {
                yield return ((int)(X + far * MathF.Cos(_jet)), (int)(Y + far * MathF.Sin(_jet)), 26);
            }
        }
        if (_e5.Is == Crawls.Follows)
        {
            yield return ((int)_e5.X, (int)_e5.Y - 4, 36);
        }
        foreach (var good in GoodsDangers())
        {
            yield return good;
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
