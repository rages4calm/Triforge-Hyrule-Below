using Triforge.Api;

namespace HyruleBelow;

/// The Head Chef, floor 80, in his walk-in freezer. He is proud, so he tastes everything himself.
/// 1. Soup. He throws whatever lies about, and now and then that is not food. The pot in the middle catches what comes its way:
///    stand behind it when he holds the boot up. Then he has to taste that.
/// 2. Seasoning. He comes himself, behind the lid of a pot. Two pepper mills stand there; a blow on one sends a cloud the way
///    the blow went, and nobody can hold a lid while he sneezes.
/// 3. The guest is served. A dish follows Link, and a dome comes down on it. Whether somebody is under it he cannot see: fresh
///    food knocks. So knock.
/// The end: he understands what he has cooked.
/// How it looks: Own.ChefFight.Look.cs. All drawings: Content/Art/chef*, made by tools/art/kitchen.py.
internal sealed partial class ChefFight : OwnFight, ITaught
{
    private const int Second = 12, Third = 6;         // so many blows are left when the second and the third part begin
    private const int Tall = 92;
    private const float PotX = 256, PotY = 336;
    private const float MillX = 112, MillY = 344;     // a mill from the middle
    private const int HoldLasts = 46, SwingWarns = 27, PinWarns = 48, DishLocks = 34, SouffleLasts = 96;
    private const int MillFills = 240;

    private enum Does { Waits, Stands, Strolls, Holds, Throws, Rolls, Comes, Sniffs, Tastes, Ill, Stalks, Swings, Hits, Deals, Itches, Sneezes, Serves, Listens, Runs, Lifts, Bakes, Reels }

    private enum Food { Tomato, Carrot, Fish, Boot, Sock, Clock }

    private sealed class Thing { public Food Is; public float X, Y, Dx, Dy; public int Age, Lasts; public bool GoesIn; }
    private sealed class Slick { public float X, Y; public bool Ice; public int Age; }
    private sealed class Pepper { public float X, Y, Dx, Dy; public int Age; }
    private sealed class Souffle { public float X, Y, FromX, FromY; public int Age; }

    private readonly List<Thing> _things = new();
    private readonly List<Slick> _slicks = new();
    private readonly List<Pepper> _clouds = new();
    private readonly List<Souffle> _souffles = new();
    private readonly int[] _mills = new int[2];       // so long each one is empty
    private Does _does;
    private Food _food;                               // what he holds up
    private Food[] _menu = [];                        // what he throws from here
    private int _lasts, _step, _said, _dish, _spot, _boils, _patience;
    private bool _foul, _flip, _spared, _saidSalt, _boilsAgain;
    private float _toX, _toY;
    private readonly float[] _slideX = new float[Crew.Most], _slideY = new float[Crew.Most], _lastX = new float[Crew.Most], _lastY = new float[Crew.Most];
    private readonly int[] _slides = new int[Crew.Most];   // (each Link by himself)
    private float _pinX, _pinY, _pinWay;              // the rolling pin; its way 0: there is none
    private int _pinAge;
    private float _domeX, _domeY, _domeZ;             // dish and dome
    private int _domeAge, _rings;                     // 0: no dish
    private bool _domeDown, _again, _twice;             // (twice: his ladle comes back once more)
    private int _most;                                // blows that count this time

    public override int[] Floors => [80];
    public override (string File, double Again) Song => (Phase == 3 ? "kitchen_late" : "kitchen", 0);
    public override string Name => "The Head Chef";
    public override int BlowsOn(int floor) => 18;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Kitchen. Staff only. Are you staff, or are you FOOD?" : "You are back. The soup is still warm.";

    protected override bool IsOpen => _does is Does.Ill or Does.Sneezes && Age > 6 || _does == Does.Lifts && Age > 14;
    protected override int MostHits => Phase == 1 ? 3 : 2;
    protected override bool Bites => false;
    protected override (int X, int Y, int Wide, int High) Flesh => (-22, -48, 44, 50);

    protected override bool LooksRound => _does is Does.Stands or Does.Strolls or Does.Stalks or Does.Serves or Does.Bakes or Does.Rolls;

    private int Phase => Left > Second ? 1 : Left > Third ? 2 : 3;
    private bool IsLate => Left <= (Phase == 1 ? All - 3 : Phase == 2 ? Second - 3 : 3);

    protected override void Begin(Floor floor)
    {
        Leave();
        (X, Y, Z) = (256, 262, 0);
        (_boilsAgain, _twice) = (false, false);
        (_does, _lasts, _step, _said, _dish, _spot, _boils, _patience) = (Does.Waits, 40, 0, 0, 0, 0, 0, 0);
        (_foul, _flip, _spared, _saidSalt) = (Phase > 1, false, false, false);
        Array.Clear(_slides);
        Crew.Each(Stands, floor);
        Array.Clear(_mills);
    }

    private void Stands(Floor floor) => (_lastX[Crew.Now], _lastY[Crew.Now]) = FightTools.Feet(floor);

    protected override void Leave()
    {
        _things.Clear();
        _slicks.Clear();
        _clouds.Clear();
        _souffles.Clear();
        (_pinWay, _domeAge, _domeDown, _again) = (0, 0, false, false);
    }

    private void Do(Does what, int lasts)
    {
        (_does, Age, _lasts) = (what, 0, lasts);
        if (what is Does.Ill or Does.Sneezes or Does.Lifts)
        {
            (Hits, _most) = (0, MostHits);
        }
    }

    private void Mutters(params string[] lines) => Says(lines[_said++ % lines.Length], Tall, 110);

    // ---- what he does

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        bool away = IsAtTheStairs(floor);
        if (Crew.IsMany)
        {
            Crew.Each(Slides, floor);
        }
        else
        {
            Slides(floor);
        }
        MoveThings(floor, feet);
        MovePot();
        MovePin(floor);
        MoveMills(floor);
        MoveClouds(floor);
        MoveSouffles(floor);
        MoveDome(floor, feet, away);
        _slicks.RemoveAll(s => ++s.Age > 1000);
        if (!away)
        {
        }
        switch (_does)
        {
            case Does.Waits or Does.Stands when Age >= _lasts && !away:
                Next(floor, feet);
                break;
            case Does.Strolls:
                if (Walks(_toX, _toY, 1.5f) || Age > 240)
                {
                    Do(Does.Stands, 14);
                    if (_spared && _patience < _menu.Length)
                    {
                        TakeNext();
                    }
                }
                break;
            case Does.Holds:
                _flip = feet.X < X;
                if (Age >= _lasts)
                {
                    Throw(feet);
                }
                break;
            case Does.Throws when Age >= _lasts:
                TakeNext();
                break;
            case Does.Rolls:
                if (Age == 26)
                {
                    LayPin(feet);
                }
                if (Age >= _lasts)
                {
                    Pause();
                }
                break;
            case Does.Comes:
                if (Walks(_toX, _toY, 1.8f) || Age > 240)
                {
                    Do(Does.Sniffs, 54);
                    _flip = X > PotX;
                    Says("...What is that SMELL?", Tall, 60);
                }
                break;
            case Does.Sniffs when Age >= _lasts:
                Do(Does.Tastes, 96);
                Says("A chef tastes EVERYTHING.", Tall, 80);
                break;
            case Does.Tastes when Age >= _lasts:
                Do(Does.Ill, Fair(230, 280));
                Game.Sound.PlayEffect(SoundEffect.Error);
                Mutters("Hints of... foot.", "It is... still ticking.", "Who... wore this?");
                break;
            case Does.Ill or Does.Sneezes when Age >= _lasts:
                Recovers();
                break;
            case Does.Stalks:
                Stalk(feet, away);
                break;
            case Does.Swings when Age >= _lasts:
                Do(Does.Hits, 46);
                Game.Sound.PlayEffect(SoundEffect.SwordSwing4);
                break;
            case Does.Hits:
                if (Age < 7)
                {
                    Hit(floor, X + (_flip ? -30 : 30), Y - 2, 23, 18);
                }
                if (Age == 16 && _twice)
                {
                    // the ladle comes back, a step nearer
                    _twice = false;
                    _flip = feet.X < X;
                    Do(Does.Swings, 34);
                }
                else if (Age is > 0 and < 12 && _twice)
                {
                    Walks(feet.X + (feet.X < X ? 24 : -24), feet.Y, 1.2f);
                }
                if (_does == Does.Hits && Age >= _lasts)
                {
                    Do(Does.Stalks, 0);
                }
                break;
            case Does.Deals:
                Deal(feet);
                break;
            case Does.Itches:
                if (Age == 24)
                {
                    Says("Ah... Aaah...", Tall, 40);
                }
                if (Age >= _lasts)
                {
                    Sneeze();
                }
                break;
            case Does.Serves:
                _flip = feet.X < X;
                break;
            case Does.Listens:
                Listen();
                break;
            case Does.Runs:
                if (Walks(_domeX, _domeY - 16, 2.4f) || Age > 200)
                {
                    Do(Does.Lifts, Fair(190, 240));
                    Says("VOILA!", Tall, 34);
                    Game.Sound.PlayEffect(SoundEffect.ItemGet);
                }
                break;
            case Does.Lifts:
                if (Age == 44)
                {
                    Mutters("...Two peas.", "...Where is the main course?", "...I am ruined.");
                }
                if (Age >= _lasts)
                {
                    Recovers();
                }
                break;
            case Does.Bakes:
                if (Age is 14 or 50 or 86)
                {
                    Bake(floor, feet.X, feet.Y);
                    if (IsLate)
                    {
                        Bake(floor, feet.X + (feet.X > PotX ? -62 : 62), feet.Y);
                    }
                }
                if (Age >= _lasts)
                {
                    Pause();
                }
                break;
            case Does.Reels when Age >= _lasts:
                Pause();
                break;
        }
        if (_does == Does.Sneezes && Age < 24 && !IsNear(X + (_flip ? 8 : -8), Y, PotX, PotY, 54, 26))
        {
            // his own wind takes him along
            (X, Y) = Carried(floor, X + (_flip ? 1 : -1) * (24 - Age) * .16f, Y, 24);
        }
        Solid.KeepOut(floor, PotX, PotY, 30, 17, 9);
        if (Phase == 2)
        {
            foreach (int side in s_sides)
            {
                Solid.KeepOut(floor, PotX + side * MillX, MillY, 15, 11, 7);
            }
        }
    }

    private static readonly int[] s_sides = [-1, 1];
    // where he likes to stand, round the pot; no farther, so that a narrow picture shows him, too
    private static readonly (float X, float Y)[] s_spots = [(338, 300), (178, 400), (172, 338), (334, 402), (176, 298), (256, 420), (342, 344)];

    private void Pause() => Do(Phase == 2 ? Does.Stalks : Does.Stands, IsLate ? 30 : 46);

    // after a pause: the next thing on the menu
    private void Next(Floor floor, (int X, int Y) feet)
    {
        if (Phase == 1 && _foul)
        {
            Come();
            return;
        }
        if (Phase == 1)
        {
            switch (_step++ % 3)
            {
                case 0:
                    _spot = (_spot + 1 + Dice.Next(s_spots.Length - 1)) % s_spots.Length;
                    (_toX, _toY) = s_spots[_spot];
                    Do(Does.Strolls, 0);
                    break;
                case 1:
                    WriteMenu();
                    if (IsLate)
                    {
                        // two things at once, as in every kitchen
                        LayPin(feet);
                    }
                    TakeNext();
                    break;
                default:
                    Do(Does.Rolls, 66);
                    Mutters("Make it THIN!", "The dough does not wait.", "Flat. I want it FLAT.");
                    break;
            }
            return;
        }
        if (Phase == 2)
        {
            if (!_saidSalt)
            {
                _saidSalt = true;
                Says("It lacks... SEASONING.", Tall, 110);
            }
            Do(Does.Stalks, 0);
            return;
        }
        switch (_step++ % 3)
        {
            case 0:
                Do(Does.Bakes, IsLate ? 130 : 150);
                Mutters("Quiet! They are RISING.", "Nobody BREATHES now.");
                break;
            case 1:
                Do(Does.Serves, 0);
                (_domeAge, _domeX, _domeY, _domeZ, _domeDown, _again, _rings) = (1, feet.X, feet.Y, 0, false, true, 0);
                Game.Sound.PlayEffect(SoundEffect.Chime);
                if (IsLate)
                {
                    LayPin(feet);
                }
                Mutters("And now... the MAIN COURSE.", "Table one is still waiting.", "Hold still. You are garnish.");
                break;
            default:
                Do(Does.Rolls, 66);
                Mutters("The crust! I forgot the CRUST!");
                break;
        }
    }

    // four things from here, and one of them has no place in a kitchen
    private void WriteMenu()
    {
        _menu = new Food[IsLate ? 5 : 4];
        for (int k = 0; k < _menu.Length; k++)
        {
            _menu[k] = (Food)Dice.Next(3);
        }
        _menu[IsLate ? _menu.Length - 1 - Dice.Next(2) : 1 + Dice.Next(_menu.Length - 1)] = Food.Boot + _dish++ % 3;
        _step = 2;
        (_patience, _spared) = (0, false);
    }

    private void TakeNext()
    {
        if (_foul && Phase == 1)
        {
            Come();
            return;
        }
        if (IsLate && _patience == _menu.Length - 2 && !_spared)
        {
            // one more thing to do before the last two: to stand somewhere else
            _spared = true;
            _spot = (_spot + 2 + Dice.Next(s_spots.Length - 3)) % s_spots.Length;
            (_toX, _toY) = s_spots[_spot];
            Do(Does.Strolls, 0);
            return;
        }
        if (_patience >= _menu.Length)
        {
            Pause();
            return;
        }
        _food = _menu[_patience++];
        Do(Does.Holds, HoldLasts);
        Game.Sound.PlayEffect(SoundEffect.Lift);
        if (_food >= Food.Boot)
        {
            Says(_food == Food.Boot ? "And... what is this? In!" : _food == Food.Sock ? "Aged cheese. No? In!" : "Something with bite. In!", Tall, 60);
        }
        else if (_patience == 1)
        {
            Mutters("Soup! It needs... THINGS.", "Fresh! From the floor!", "Catch! No? Then BURN!");
        }
    }

    private void Throw((int X, int Y) feet)
    {
        float dx = feet.X - X, dy = feet.Y - 4 - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        const float speed = 2.7f;
        _things.Add(new Thing { Is = _food, X = X, Y = Y, Dx = dx / far * speed, Dy = dy / far * speed, Lasts = (int)((far + 54) / speed), GoesIn = PassesPot(X, Y, feet.X, feet.Y) });
        Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
        Do(Does.Throws, IsLate ? 18 : 26);
    }

    // is the pot in the way from here to there?
    private static bool PassesPot(float x, float y, float toX, float toY)
    {
        for (int k = 1; k < 24; k++)
        {
            if (IsPot(x + (toX - x) * k / 24, y + (toY - y) * k / 24))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsPot(float x, float y) => Math.Abs(x - PotX) < 28 && y > PotY - 20 && y < PotY + 10;

    private void MoveThings(Floor floor, (int X, int Y) feet)
    {
        foreach (var thing in _things)
        {
            (thing.X, thing.Y) = (thing.X + thing.Dx, thing.Y + thing.Dy);
            thing.Age++;
            if (Phase == 1 && IsPot(thing.X, thing.Y))
            {
                thing.Age = 1000;
                FallsIn(thing.Is);
                continue;
            }
            Hit(floor, thing.X, thing.Y - 4, 8, 7);
            if (thing.Age >= thing.Lasts && FightTools.IsFloor(floor, thing.X, thing.Y))
            {
                thing.Age = 1000;
                Game.Sound.PlayEffect(thing.Is < Food.Boot ? SoundEffect.SmallSplash : SoundEffect.Bonk);
                Crumbs(thing.X, thing.Y, thing.Is == Food.Tomato ? Red : thing.Is == Food.Fish ? Frost : Copper);
                if (thing.Is is Food.Tomato or Food.Fish && !IsNear(thing.X, thing.Y, PotX, PotY, 50, 34))
                {
                    // whoever steps on that goes on without his feet
                    _slicks.Add(new Slick { X = thing.X, Y = thing.Y, Ice = thing.Is == Food.Fish });
                    if (_slicks.Count > 4)
                    {
                        _slicks.RemoveAt(0);
                    }
                }
            }
        }
        _things.RemoveAll(t => t.Age >= 200);
    }

    private void FallsIn(Food food)
    {
        Game.Sound.PlayEffect(SoundEffect.SmallSplash);
        Crumbs(PotX, PotY - 30, food >= Food.Boot ? Green : Copper, 26);
        if (food >= Food.Boot)
        {
            _foul = true;
            Game.Sound.PlayEffect(SoundEffect.Secret);
            return;
        }
        Mutters("YES! More of that!", "Good! It is hungry!", "In it goes!");
        _boilsAgain |= IsLate && _boils == 0;
        _boils = Math.Max(_boils, 1);
    }

    // so many frames after something good fell in, it boils over
    private void MovePot()
    {
        if (_boils == 0 && Phase > 1 && _does is not (Does.Waits or Does.Reels) && Tower.Now.Frame % (IsLate ? 210 : 230) == 0)
        {
            // (what is in there now does not need any help)
            _boils = 1;
            _boilsAgain = IsLate;
        }
        if (_boils == 0 || ++_boils < 56)
        {
            return;
        }
        // (when he is in a hurry, it comes twice)
        _boils = _boilsAgain ? 18 : 0;
        _boilsAgain = false;
        Game.Sound.PlayEffect(SoundEffect.BigSplash);
        float from = Dice.NextSingle() * MathF.Tau;
        for (int k = 0; k < 14; k++)
        {
            float to = from + k * MathF.Tau / 14;
            Shots.Add([Drop(_foul)], PotX + 26 * MathF.Cos(to), PotY - 4 + 13 * MathF.Sin(to), 32, 1.6f * MathF.Cos(to), 1.6f * MathF.Sin(to), 1.2f, 90, false);
        }
    }

    private void Come()
    {
        (_toX, _toY) = (PotX + (X < PotX ? -56 : 56), PotY + 6);
        Do(Does.Comes, 0);
    }

    // he walks, round the pot and whatever else stands about. True: he is there
    private bool Walks(float toX, float toY, float speed)
    {
        var (x, y) = Round(X, Y, toX, toY);
        float dx = x - X, dy = y - Y, far = MathF.Sqrt(dx * dx + dy * dy);
        if (far <= speed)
        {
            (X, Y) = (x, y);
            return FightTools.Far(X, Y, toX, toY) < 2;
        }
        (X, Y) = (X + dx / far * speed, Y + dy / far * speed);
        _flip = Math.Abs(dx) > 2 ? dx < 0 : _flip;
        return false;
    }

    // the next corner on the way from here to there when the pot stands between
    private static (float X, float Y) Round(float x, float y, float toX, float toY)
    {
        const float wide = 56, high = 38;
        float ax = (x - PotX) / wide, ay = (y - PotY) / high, bx = (toX - PotX) / wide, by = (toY - PotY) / high;
        float dx = bx - ax, dy = by - ay, along = Math.Clamp(-(ax * dx + ay * dy) / Math.Max(.001f, dx * dx + dy * dy), 0, 1);
        float nx = ax + dx * along, ny = ay + dy * along;
        if (nx * nx + ny * ny > .92f || along >= .999f || along <= .001f)
        {
            return (toX, toY);
        }
        float now = MathF.Atan2(ay, ax), off = MathF.IEEERemainder(MathF.Atan2(by, bx) - now, MathF.Tau), next = now + Math.Sign(off) * Math.Min(.7f, Math.Abs(off));
        return (PotX + 1.12f * wide * MathF.Cos(next), PotY + 1.12f * high * MathF.Sin(next));
    }

    private static bool IsNear(float x, float y, float atX, float atY, float wide, float high) => (x - atX) * (x - atX) / wide / wide + (y - atY) * (y - atY) / high / high < 1;

    // he has had enough of lying about
    private void Recovers()
    {
        if (_does == Does.Lifts)
        {
            _domeAge = 0;
        }
        if (Phase == 1)
        {
            _foul = false;
            Says("Again! From the START!", Tall, 80);
        }
        else if (Phase == 2)
        {
            Says("There is always another lid.", Tall, 90);
        }
        _step = 0;
        Pause();
    }

    protected override void Struck(Floor floor)
    {
        for (int k = 0; k < 8; k++)
        {
            Motes.Add(X, Y, 34, 2.6f * (Dice.NextSingle() - .5f), Dice.NextSingle() * .8f, 1.2f + Dice.NextSingle(), 46, 4, White, Copper, true);
        }
        if (Hits < _most && Left != Second && Left != Third)
        {
            return;
        }
        if (_does == Does.Lifts)
        {
            _domeAge = 0;
            Crumbs(_domeX, _domeY, White, 16);
        }
        if (Left == Second)
        {
            // (from now on it is what it is)
            _foul = true;
            Says("FINISHED! Have a taste.", Tall, 120);
            Crew.Each(_ => Sample());
        }
        else if (Left == Third)
        {
            _clouds.Clear();
            Says("Eat THIS! Then you are the DESSERT!", Tall, 120);
            Crew.Each(_ => Sample());
        }
        else
        {
            _foul = Phase > 1;
            Mutters("My HAT!", "You eat with your HANDS?", "In MY kitchen!");
        }
        _step = 0;
        Do(Does.Reels, 54);
        Game.Sound.PlayEffect(SoundEffect.Shatter);
    }

    // Nobody leaves his kitchen hungry: three hearts between two parts. (Four of his blows are ten hearts.)
    private static void Sample()
    {
        var m = Game.Memory;
        if (m.link_health_current < m.link_health_capacity)
        {
            m.link_health_current = (byte)Math.Min((int)m.link_health_capacity, m.link_health_current + 24);
            Tower.Now.Part<Numbers>().Show("YUM", Numbers.White, Game.Link.X + 8, Game.Link.Y - 10);
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (Dice.Next(4) == 0 && _does is Does.Stands or Does.Stalks or Does.Listens)
        {
            Mutters(Phase == 2 ? ["This lid has seen worse.", "Clang, clang. Dinner!"] : ["Hands off the chef.", "I have burns older than you.", "Is that a BUTTER knife?"]);
        }
    }



    // ---- the floor under his feet

    private void Slides(Floor floor)
    {
        int me = Crew.Now;
        var (x, y) = FightTools.Feet(floor);
        float dx = x - _lastX[me], dy = y - _lastY[me];
        (_lastX[me], _lastY[me]) = (x, y);
        if (Game.Link.State != LinkState.Ground)
        {
            _slides[me] = 0;
            return;
        }
        if (_slides[me] == 0)
        {
            if (!_slicks.Exists(s => s.Age > 6 && IsNear(x, y, s.X, s.Y, 24, 11)) || dx * dx + dy * dy < .5f)
            {
                return;
            }
            float far = MathF.Sqrt(dx * dx + dy * dy);
            (_slides[me], _slideX[me], _slideY[me]) = (26, dx / far * 1.9f, dy / far * 1.9f);
            Game.Sound.PlayEffect(SoundEffect.MantleSlide);
        }
        int left = --_slides[me];
        float wayX = _slideX[me], wayY = _slideY[me];
        // (it never takes him over the edge)
        if (!FightTools.IsFloor(floor, x + wayX * 9, y + wayY * 9) || IsPot(x + wayX * 4, y + wayY * 4))
        {
            _slides[me] = 0;
            return;
        }
        int stepX = (int)MathF.Round(wayX * left / 26 + (left % 2 == 0 ? .3f : -.3f)), stepY = (int)MathF.Round(wayY * left / 26 + (left % 2 == 0 ? .3f : -.3f));
        (Game.Link.X, Game.Link.Y) = (Game.Link.X + (wayX == 0 ? 0 : stepX), Game.Link.Y + (wayY == 0 ? 0 : stepY));
        (_lastX[me], _lastY[me]) = (x + stepX, y + stepY);
    }

    // ---- the rolling pin

    private void LayPin((int X, int Y) feet)
    {
        // it comes from the far side, so there is time
        _pinWay = feet.Y > 340 ? 1 : -1;
        (_pinX, _pinY, _pinAge) = (Math.Clamp(feet.X, 132, 380), _pinWay > 0 ? 222 : 458, 0);
        Game.Sound.PlayEffect(SoundEffect.Rattle);
    }

    private void MovePin(Floor floor)
    {
        if (_pinWay == 0 || ++_pinAge <= PinWarns)
        {
            return;
        }
        _pinY += _pinWay * 3f;
        if (Every(10))
        {
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
        Hit(floor, _pinX, _pinY - 5, 30, 8);
        if (Math.Abs(_pinX - PotX) < 54 && Math.Abs(_pinY - PotY) < 14)
        {
            // the pot has always been there. The pin has not
            Game.Sound.PlayEffect(SoundEffect.Crash);
            Crumbs(_pinX, _pinY, Wood, 20);
            _pinWay = 0;
        }
        else if (_pinY is < 206 or > 474)
        {
            _pinWay = 0;
        }
    }

    // ---- pepper

    private void Stalk((int X, int Y) feet, bool away)
    {
        if (away)
        {
            Walks(PotX, 262, 1);
            return;
        }
        float far = FightTools.Far(X, Y, feet.X, feet.Y);
        if (Age > 20 && far < 44)
        {
            _flip = feet.X < X;
            Do(Does.Swings, SwingWarns);
            _twice = true;
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
            return;
        }
        if (Age > (IsLate ? 100 : 150) && far > 66)
        {
            _flip = feet.X < X;
            Do(Does.Deals, IsLate ? 100 : 74);
            Mutters("Your PLATE, sir!", "Careful. It is hot.", "Do you want a FORK with that?");
            return;
        }
        // (beside him, not on top of him)
        Walks(feet.X + (feet.X < X ? 28 : -28), feet.Y, IsLate ? 1.2f : 1);
        _flip = feet.X < X;
    }

    private void Deal((int X, int Y) feet)
    {
        if (Age == 34 || Age == 60 && IsLate)
        {
            float way = MathF.Atan2(feet.Y - Y, feet.X - X);
            int wide = IsLate ? 2 : 1;
            for (int k = -wide; k <= wide; k++)
            {
                float to = way + k * (Age == 34 ? .34f : .22f);
                Shots.Add([Art("chef_plate", 0), Art("chef_plate", 5)], X + 14 * MathF.Cos(to), Y + 2, 14, 2.1f * MathF.Cos(to), 2.1f * MathF.Sin(to), .4f, 150, true);
            }
            Game.Sound.PlayEffect(SoundEffect.Throw);
        }
        if (Age >= _lasts)
        {
            Do(Does.Stalks, 0);
        }
    }

    private void MoveMills(Floor floor)
    {
        for (int k = 0; k < 2; k++)
        {
            float x = PotX + s_sides[k] * MillX;
            if (_mills[k] > 0)
            {
                if (--_mills[k] == 0)
                {
                    Game.Sound.PlayEffect(SoundEffect.Chime);
                }
                continue;
            }
            if (Phase != 2 || _does is Does.Reels or Does.Waits || FightCrew.WhoCuts(floor, x, MillY - 8, 36, 20) is not { } cutter)
            {
                continue;
            }
            _mills[k] = MillFills;
            var (dx, dy) = cutter.Facing switch { Facing.Left => (-1, 0), Facing.Right => (1, 0), Facing.Up => (0, -1), _ => (0, 1) };
            _clouds.Add(new Pepper { X = x + dx * 16, Y = MillY + dy * 12, Dx = dx * 1.7f, Dy = dy * 1.7f });
            Game.Sound.PlayEffect(SoundEffect.MagicPowder);
        }
    }

    private void MoveClouds(Floor floor)
    {
        foreach (var cloud in _clouds)
        {
            (cloud.X, cloud.Y) = (cloud.X + cloud.Dx, cloud.Y + cloud.Dy);
            cloud.Age++;
            if (Phase == 2 && _does is Does.Stalks or Does.Swings or Does.Hits or Does.Deals && IsNear(cloud.X, cloud.Y, X, Y - 4, 36, 28))
            {
                cloud.Age = 1000;
                Do(Does.Itches, 64);
                WasRight(floor, X, Y - 40);
                Says("Is that... PEPPER?", Tall, 24);
                Crumbs(X, Y - 30, Dust, 14);
            }
        }
        _clouds.RemoveAll(c => c.Age > 110);
    }

    private void Sneeze()
    {
        Says("TCHOOO!", Tall, 60);
        Game.Sound.PlayEffect(SoundEffect.Explosion);
        for (int k = 0; k < 16; k++)
        {
            Motes.Add(X, Y + 2, 44, (_flip ? -1 : 1) * (1 + 2 * Dice.NextSingle()), 1.6f * (Dice.NextSingle() - .5f), .4f * Dice.NextSingle(), 40, 6, White, Dust, true);
        }
        Do(Does.Sneezes, Fair(200, 250));
    }

    // ---- "you are served"

    private void MoveDome(Floor floor, (int X, int Y) feet, bool away)
    {
        const int follows = 66;
        if (_domeAge == 0 || _domeDown)
        {
            _rings = Math.Max(0, _rings - 1);
            return;
        }
        int locks = follows + (IsLate ? DishLocks - 5 : DishLocks);
        if (++_domeAge < follows)
        {
            var (x, y) = away ? (PotX, 400f) : (feet.X, feet.Y);
            (x, y) = (_domeX + (x - _domeX) * .12f, _domeY + (y - _domeY) * .12f);
            if (IsNear(x, y, PotX, PotY - 2, 92, 60))
            {
                // (there is a pot there already)
                float turn = MathF.Atan2((y - PotY + 2) / 60, (x - PotX) / 92);
                (x, y) = (PotX + 92 * MathF.Cos(turn), PotY - 2 + 60 * MathF.Sin(turn));
            }
            (_domeX, _domeY) = Carried(floor, x, y, 34);
            _domeZ = 190;
            if (_domeAge % 14 == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            }
            return;
        }
        if (_domeAge == follows)
        {
            Game.Sound.PlayEffect(SoundEffect.Fall);
        }
        float t = (_domeAge - follows) / (float)(locks - follows);
        _domeZ = 190 * (1 - t * t);
        if (_domeAge < locks)
        {
            return;
        }
        _domeZ = 0;
        Game.Sound.PlayEffect(SoundEffect.Clank);
        bool caught = Hit(floor, _domeX, _domeY - 5, 27, 11);
        if (caught)
        {
            Says("Too small. Send it BACK.", Tall, 100);
        }
        if (_again)
        {
            // once more, before he has got his breath back
            (_again, _domeAge) = (false, follows - 34);
            return;
        }
        if (caught)
        {
            _domeAge = 0;
            Crumbs(_domeX, _domeY, White, 16);
            _step = 1;
            Do(Does.Stands, 70);
            return;
        }
        _domeDown = true;
        _rings = 16;
        Do(Does.Listens, 460);
    }

    private void Listen()
    {
        switch (Age)
        {
            case 40:
                Says("Is it in? I hear nothing.", Tall, 110);
                break;
            case 200:
                Says("FRESH food would knock.", Tall, 130);
                break;
        }
        if (Age > 12 && FightTools.IsCut(FloorNow, _domeX, _domeY - 10, 50, 30))
        {
            _rings = 26;
            Game.Sound.PlayEffect(SoundEffect.Clank);
            LiftSign.Ring();
            WasRight(FloorNow, _domeX, _domeY - 24);
            Says("It KNOCKS! It is FRESH!", Tall, 70);
            Do(Does.Runs, 0);
            return;
        }
        if (Age >= _lasts)
        {
            _domeAge = 0;
            Crumbs(_domeX, _domeY, White, 16);
            Says("Nothing. AGAIN nothing.", Tall, 90);
            Pause();
        }
    }

    private static Floor FloorNow => Tower.Now.Here;

    // ---- they need quiet

    private void Bake(Floor floor, float x, float y)
    {
        (x, y) = Carried(floor, x + Dice.Next(-12, 13), y + Dice.Next(-8, 9), 20);
        if (IsNear(x, y, PotX, PotY, 50, 30))
        {
            y = PotY + (y < PotY ? -34 : 34);
        }
        _souffles.Add(new Souffle { X = x, Y = y, FromX = X, FromY = Y });
        Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
    }

    private void MoveSouffles(Floor floor)
    {
        foreach (var it in _souffles)
        {
            it.Age++;
            if (it.Age is > 22 and < SouffleLasts - 12 && FightTools.IsCut(floor, it.X, it.Y - 8, 36, 20))
            {
                // now it is awake
                it.Age = SouffleLasts - 12;
                Says("I said QUIET!", Tall, 60);
            }
            if (it.Age != SouffleLasts)
            {
                continue;
            }
            Game.Sound.PlayEffect(SoundEffect.Explosion);
            Hit(floor, it.X, it.Y - 3, 34, 20);
            for (int k = 0; k < 18; k++)
            {
                Motes.Add(it.X, it.Y, 14, 2.4f * MathF.Cos(k * 2.4f), 1.4f * MathF.Sin(k * 2.4f), .6f + k % 3 * .5f, 40, 9, k % 2 == 0 ? Yellow : White, Copper, true);
            }
        }
        _souffles.RemoveAll(s => s.Age >= SouffleLasts);
    }

    // (the engine's own touch takes nearly half of his hearts up here)
    private static bool Hit(Floor floor, float x, float y, float halfWide, float halfHigh) => FightCrew.Hurt(floor, x, y, halfWide, halfHigh, 8);

    private void Crumbs(float x, float y, uint of, int many = 10)
    {
        for (int k = 0; k < many; k++)
        {
            Motes.Add(x, y, 6, 1.9f * MathF.Cos(k * 2.4f), 1.1f * MathF.Sin(k * 2.4f), 1 + k % 3 * .4f, 36, 5, of, Dust, true);
        }
    }

    // ---- for the robot

    public string Now => _does.ToString();

    public (float X, float Y, (float X, float Y)? Strikes)? Wish(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        if (IsOpen || _does is Does.Tastes or Does.Runs or Does.Itches)
        {
            if (IsOpen && Hits < MostHits && (Math.Abs(fx - X) < 36 && Math.Abs(fy - Y + 2) < 14 || Math.Abs(fx - X) < 13 && fy > Y && fy < Y + 32))
            {
                return (fx, fy, (X, Y - 8));
            }
            return To(X + (fx < X ? -28 : 28), Y + 2);
        }
        if (Phase == 1)
        {
            // behind the pot, seen from him
            float dx = PotX - X, dy = PotY - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            return To(PotX + dx / far * 50, PotY + dy / far * 34 + 4);
        }
        if (Phase == 2)
        {
            int side = fx < PotX && _mills[0] < 40 || _mills[1] > 40 ? -1 : 1;
            float x = PotX + side * MillX;
            bool left = X > x;
            float standX = x + (left ? -26 : 26);
            if (FightTools.Far(fx, fy, standX, MillY + 2) > 9)
            {
                return To(standX, MillY + 2);
            }
            bool comes = Math.Abs(Y - MillY) < 26 && (left ? X > x + 14 : X < x - 14) && Math.Abs(X - x) < 130 && _mills[side < 0 ? 0 : 1] == 0;
            return comes ? (fx, fy, (x, fy - 4)) : (fx, fy, null);
        }
        if (_does == Does.Listens)
        {
            return Math.Abs(fx - _domeX) < 42 && Math.Abs(fy - _domeY) < 13 ? (fx, fy, (_domeX, _domeY - 8)) : To(_domeX + (fx < _domeX ? -36 : 36), _domeY);
        }
        return null;

        (float, float, (float, float)?) To(float x, float y)
        {
            foreach (int side in s_sides)
            {
                // (round a mill)
                float mill = PotX + side * MillX;
                if (Phase == 2 && Math.Abs(fy - MillY) < 16 && Math.Abs(fx - mill) < 30 && (x - mill) * (fx - mill) < 0)
                {
                    return (fx + (x > fx ? 8 : -8), MillY + 26, null);
                }
            }
            var (nx, ny) = Round(fx, fy, x, y);
            return (nx, ny, null);
        }
    }

    public override (int X, int Y)? Target(Floor floor) => null;

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        foreach (var thing in _things.Where(t => !t.GoesIn))
        {
            yield return ((int)(thing.X + thing.Dx * 8), (int)(thing.Y + thing.Dy * 8), 24);
        }
        if (_pinWay != 0 && (_pinY - fy) * _pinWay < 20)
        {
            yield return ((int)_pinX, fy, 48);
        }
        if (_does == Does.Swings || _does == Does.Hits && Age < 7)
        {
            yield return ((int)X + (_flip ? -24 : 24), (int)Y - 2, 44);
        }
        if (_domeAge > 40 && !_domeDown)
        {
            yield return ((int)_domeX, (int)_domeY - 5, 46);
        }
        foreach (var it in _souffles)
        {
            yield return ((int)it.X, (int)it.Y - 3, 52);
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
