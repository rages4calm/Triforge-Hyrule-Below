using Triforge.Api;

namespace HyruleBelow;

/// Mother Cluck: everybody in this kind of game has hit a chicken once, and she has heard about it.
/// First she sits: her feathers stop every sword, and her behind is a cannon. An egg struck back bowls her over. Then she
/// stands up: her beak sticks in the floor after a row of pecks, and that is the moment. With the last third all her
/// feathers fly off at once, and the fight turns round: she runs from cover to cover in her underwear, he hunts her.
/// What rolls, follows and lies about is in Own.HenFight.Brood.cs.
internal sealed partial class HenFight : OwnFight
{
    private const int Sitting = 7, Standing = 6, Bare = 6;      // blows in each part
    private const int Beak = 46;                                // so far before her foot it comes down
    private const int MostGone = 14;                            // squares of the rim she shakes loose at most
    private const float HomeX = 256, HomeY = 338;

    private enum Does
    {
        Waits, Sits, Huffs, Strains, Plops, Flicks, Bowled, Flops, GetsUp,
        Stands, Walks, Rears, Pecks, Stuck, Frees, Spreads, Gusts, Crouches, Flies, Hangs, Drops, Lands,
        Swells, Frozen, Shrieks, Runs, Hides, Winds, Throws, Caught, Pants, Pretends,
    }

    private static readonly string[] s_clinks = ["Excuse me?", "That tickles. Stop it.", "Forty years of good breeding.", "Do you mind?", "I felt nothing. Again."];
    private static readonly string[] s_eggs = ["Special delivery.", "Sign here, please.", "Don't look at me like that.", "Fresh today."];
    private static readonly string[] s_flops = ["This never happened!", "My own egg!", "Do NOT look at my feet!"];
    private static readonly string[] s_stuck = ["Mmmpf!", "Nmmt a wmmrd!", "Hmmlp?"];
    private static readonly string[] s_jumps = ["I CAN fly. Slightly.", "Kindly hold still.", "Make room!"];
    private static readonly string[] s_hides = ["Nobody here but us lamps.", "I am a plant.", "I came with the furniture.", "Move along. Decoration.", "Wrong floor!"];
    private static readonly string[] s_caught = ["DON'T LOOK!", "These are VINTAGE!", "Knock first!", "The dots are tasteful!"];

    private Does _does;
    private int _lasts;                    // frames of what she does now
    private bool _right;                   // she looks to the right
    private int _next, _pecks, _turn;      // what comes after this
    private int _gone;                     // squares
    private int _runs, _thrown, _said, _clinks;
    private float _fromY, _aimX, _aimY;
    private Cover _behind;
    private string _hand;                  // what she is about to throw

    private static OwnArt Hen => OwnArt.Of("hen", 3);
    private static OwnArt Plucked => OwnArt.Of("henbare", 3);

    public override int[] Floors => [50];
    public override (string File, double Again) Song => (Left <= Bare && _does is not (Does.Swells or Does.Frozen) ? "hen_bare" : "hen", 0);
    public override string Name => "Mother Cluck";
    public override int BlowsOn(int floor) => Sitting + Standing + Bare;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 50. Half way. She has heard about you and the chickens." : "Floor 50. She kept your place warm.";

    protected override bool LooksRound => _does is not (Does.Strains or Does.Plops or Does.Flicks or Does.Rears or Does.Pecks or Does.Gusts or Does.Flies or Does.Hangs or Does.Drops or Does.Winds or Does.Throws);

    private bool IsBare => Left <= Bare && _does is not Does.Swells;
    private bool IsLate => Left <= (Left > Standing + Bare ? Standing + Bare + 3 : Left > Bare ? Bare + 2 : 2);

    protected override bool IsOpen => _does is Does.Flops or Does.Stuck or Does.Caught or Does.Pants or Does.Pretends || _does == Does.Runs && Age > 10;
    protected override int MostHits => _does switch { Does.Runs => 1, Does.Caught or Does.Pretends => 2, _ => 3 };
    protected override bool Bites => !IsOpen && !IsBare && _does is not (Does.Waits or Does.Bowled or Does.GetsUp or Does.Frees or Does.Swells or Does.Lands or Does.Walks or Does.Rears or Does.Pecks);     // (while she comes to him only her beak counts)

    protected override (int X, int Y, int Wide, int High) Flesh => _does switch
    {
        Does.Stuck => _right ? (-24, -44, 82, 44) : (-58, -44, 82, 44),
        Does.Flops => (-36, -44, 72, 44),
        _ when IsBare => (-24, -44, 48, 44),
        _ => (-30, -44, 60, 44),
    };

    protected override void Begin(Floor floor)
    {
        (X, Y) = (HomeX, HomeY);
        _right = false;
        (_next, _pecks, _turn, _gone, _runs, _thrown, _said, _clinks) = (0, 0, 0, 0, 0, 0, Dice.Next(4), 0);
        _behind = null;
        _hand = null;
        Do(Does.Waits, 50);
    }

    protected override void Leave()
    {
        if (_does == Does.Gusts)
        {
            Crew.Each(_ => Drag(0, 0));
        }
        _does = Does.Waits;
        ForgetBrood();
    }

    private void Do(Does what, int lasts)
    {
        (_does, _lasts, Age) = (what, lasts, 0);
        if (IsOpen || what == Does.Runs)
        {
            Hits = 0;
        }
    }

    private bool IsOver => Age >= _lasts;

    /// One of our own four clucks, the deep ones first.
    private static void Cluck(int k, float loud = .8f)
    {
        if (!Game.Sound.PlayEffectFile(Tower.Now.Context, $"Content/Sounds/bok{k & 3}.wav", 0, loud))
        {
            Game.Sound.PlayEffect(SoundEffect.Cucco);
        }
    }

    private void Tell(string[] lines, int frames = 90) => Says(lines[_said++ % lines.Length], IsBare ? 74 : 82, frames);

    private void Tell(string line, int frames = 90) => Says(line, IsBare ? 74 : 82, frames);

    // ---- her blows

    protected override void Struck(Floor floor)
    {
        Shed(IsBare ? 1 : 5, 1.6f);
        if (Left == Standing + Bare)
        {
            Hits = 99;
            _lasts = Math.Min(_lasts, Age + 34);
        }
        else if (Left == Bare)
        {
            Do(Does.Swells, 78);
            Shots.Clear();
            Tell("That. Does. IT.", 70);
        }
        else if (Hits >= MostHits)
        {
            _lasts = Math.Min(_lasts, Age + 24);
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (IsBare || _does is Does.Swells or Does.Bowled or Does.GetsUp)
        {
            return;
        }
        Shed(2, 1);
        _clinks++;
        if (_does == Does.Sits)
        {
            Do(Does.Huffs, 22);
        }
        if (_clinks % 3 == 1)
        {
            Tell(s_clinks[_clinks / 3 % s_clinks.Length], 80);
        }
    }

    // ---- what she does

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        var (lx, ly) = feet;
        bool away = IsAtTheStairs(floor);
        Brood(floor, feet);
        if (Body == null)
        {
            return;
        }
        switch (_does)
        {
            case Does.Waits when !away && ly > 226 && IsOver:
                Greet();
                break;
            case Does.Sits:
                _right = _next > 40 ? lx > X : _right;
                if (!away && --_next <= 0)
                {
                    Shoot(lx);
                }
                break;
            case Does.Huffs:
                _next -= Fair(0, 1);   // (who strikes without a pause gets his egg all the same)
                if (IsOver)
                {
                    Do(Does.Sits, 0);
                }
                break;
            case Does.Strains:
                Strain(floor, lx, ly);
                break;
            case Does.Plops when IsOver:
                Do(Does.Sits, 0);
                _next = _turn % 3 == 2 ? 50 : IsLate ? 70 : 95;
                break;
            case Does.Flicks:
                Flick(lx, ly);
                break;
            case Does.Bowled:
                (X, Y) = Carried(floor, X + _aimX, Y + _aimY, 30);
                if (IsOver)
                {
                    Do(Does.Flops, Fair(190, 240));
                    Game.Sound.PlayEffect(SoundEffect.HammerPound);
                    Tell(s_flops);
                }
                break;
            case Does.Flops when IsOver:
                Do(Does.GetsUp, 20);
                Cluck(0);
                break;
            case Does.GetsUp:
                Shoo(floor);
                if (IsOver)
                {
                    Upright();
                }
                break;
            case Does.Stands:
                _right = lx > X;
                if (away && IsOver && FightTools.Far(X, Y, HomeX, HomeY) > 30)
                {
                    _pecks = 0;
                    Do(Does.Walks, 150);     // (back to the middle: the door stays free)
                }
                else if (!away && IsOver)
                {
                    Choose();
                }
                break;
            case Does.Walks:
                Walk(floor, lx, ly, away);
                break;
            case Does.Rears:
                Rear(floor, lx, ly);
                break;
            case Does.Pecks:
                Peck(floor);
                break;
            case Does.Stuck when IsOver:
                Do(Does.Frees, 24);
                Game.Sound.PlayEffect(SoundEffect.Pop);
                break;
            case Does.Frees:
                Shoo(floor);
                if (IsOver)
                {
                    Do(Does.Stands, 24);
                }
                break;
            case Does.Spreads:
                _right = lx > X;
                if (IsOver)
                {
                    Do(Does.Gusts, 130);
                }
                break;
            case Does.Gusts:
                Gust(floor, ly);
                Crew.Each(Drifts, floor);
                if (IsOver)
                {
                    Crew.Each(_ => Drag(0, 0));
                    Do(Does.Stands, 40);
                }
                break;
            case Does.Crouches when IsOver:
                Do(Does.Flies, IsLate ? 120 : 140);
                Game.Sound.PlayEffect(SoundEffect.BigFlap);
                break;
            case Does.Flies:
            case Does.Hangs:
            case Does.Drops:
                Fly(floor, away ? ((int)X, (int)Y) : feet);
                break;
            case Does.Lands:
                Shoo(floor);
                if (IsOver)
                {
                    Do(Does.Stands, 26);
                }
                break;
            case Does.Swells:
                Swell(floor);
                break;
            default:
                Undressed(floor, lx, ly, away);
                break;
        }
    }

    private void Greet()
    {
        if (Left > Standing + Bare)
        {
            Do(Does.Sits, 0);
            _next = Fair(80, 130);
            Tell(Left == All ? "You. The one with the chickens." : "Back for more eggs?", 130);
            Cluck(1);
        }
        else if (Left > Bare)
        {
            Do(Does.Stands, 40);
            Tell("Wipe your feet.", 90);
        }
        else
        {
            Do(Does.Frozen, 40);
            DropCovers();
            Tell("Not YOU again!", 80);
        }
    }


    // ---- she sits

    private void Shoot(int lx)
    {
        if (_turn++ % 3 == 2)
        {
            _right = lx > X;
            Do(Does.Flicks, 46);
            Cluck(2);
            return;
        }
        // (her back to him: that is where eggs come from)
        _right = lx < X;
        Do(Does.Strains, IsLate ? Fair(46, 54) : Fair(56, 66));
        Game.Sound.PlayEffect(SoundEffect.Rattle);
        if (_turn % 4 == 1)
        {
            Tell(s_eggs, 80);
        }
    }

    private float RearX => X + (_right ? -40 : 40);

    private void Strain(Floor floor, int lx, int ly)
    {
        if (Age < _lasts - 14)
        {
            float far = Math.Max(1, FightTools.Far(lx, ly, RearX, Y - 4));
            (_aimX, _aimY) = ((lx - RearX) / far, (ly - Y + 4) / far);
        }
        if (!IsOver)
        {
            return;
        }
        Do(Does.Plops, 26);
        Lay(_aimX, _aimY, IsLate ? Fair(2.3f, 2) : Fair(1.9f, 1.6f));
        if (IsLate)
        {
            // (a second one, a little beside the first)
            float turn = Dice.Next(2) == 0 ? .5f : -.5f, c = MathF.Cos(turn), s = MathF.Sin(turn);
            Lay(_aimX * c - _aimY * s, _aimX * s + _aimY * c, 1.9f);
        }
        Game.Sound.PlayEffect(SoundEffect.Pop);
        Cluck(3);
    }

    private void Flick(int lx, int ly)
    {
        if (Age == 28)
        {
            int many = _furious ? 7 : 5;
            _furious = false;
            Fan(X + (_right ? 26 : -26), Y - 6, lx, ly, many, .3f, 2.2f);
            Game.Sound.PlayEffect(SoundEffect.WingFlap);
        }
        if (IsOver)
        {
            bool sits = Left > Standing + Bare;
            Do(sits ? Does.Sits : Does.Stands, sits ? 0 : 30);
            _next = IsLate ? 50 : 70;
        }
    }

    /// Her own egg meets her.
    private void Bowl(float dx, float dy)
    {
        (_aimX, _aimY) = (dx * 1.4f, dy * .8f);
        _right = dx < 0;
        Do(Does.Bowled, 15);
        Shots.Clear();
        Shed(9, 2.2f);
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Cluck(0, 1);
    }

    private void Upright()
    {
        if (Left > Standing + Bare)
        {
            Do(Does.Sits, 0);
            _next = 60;
            return;
        }
        Do(Does.Stands, 70);
        _turn = 0;
        Tell("I am getting UP now.", 80);
        Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
    }

    /// Who stands at her side when she comes to is put aside, not bitten (never over the edge).
    private void Shoo(Floor floor) => Crew.Each(Aside, floor);

    private void Aside(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        float dx = lx - X, dy = ly - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        if (far < 58 && FightTools.IsFloor(floor, lx + 20 * dx / far, ly + 20 * dy / far) && ly >= FightCrew.Hall)
        {
            Drag((int)MathF.Round(3 * dx / far), (int)MathF.Round(3 * dy / far));
        }
    }

    private static void Drag(int dx, int dy)
    {
        Game.Memory.drag_player_x = (ushort)(short)dx;
        Game.Memory.drag_player_y = (ushort)(short)dy;
    }

    // ---- she stands

    private void Choose()
    {
        if (_furious)
        {
            _furious = false;
            Leap();
            return;
        }
        switch (_turn++ % 4)
        {
            case 1:
            case 3:
                _pecks = 0;
                Do(Does.Walks, 150);
                break;
            case 2:
                Leap();
                break;
            default:
                Do(Does.Spreads, 36);
                Tell("You are letting a draught in!", 90);
                Game.Sound.PlayEffect(SoundEffect.WingFlap);
                break;
        }
    }

    private void Leap()
    {
        Do(Does.Crouches, 28);
        Tell(s_jumps, 44);
        Cluck(1);
    }

    // where she has to stand for her beak to come down on him
    private (float X, float Y) PeckFrom(Floor floor, int lx, int ly)
    {
        // (up to the hall's own step if the floor allows it: nobody is safe just because he stands high up)
        float x = Math.Clamp(lx + (_right ? -Beak : Beak), 118, 394), y = Math.Clamp(ly + 2, 234, 448);
        bool bears = FightTools.IsFloor(floor, x - 20, y - 6) && FightTools.IsFloor(floor, x + 20, y - 6) && FightTools.IsFloor(floor, x - 20, y + 6) && FightTools.IsFloor(floor, x + 20, y + 6);
        return bears ? (x, y) : Carried(floor, x, y);
    }

    private void Walk(Floor floor, int lx, int ly, bool away)
    {
        if (Math.Abs(lx - X) > 16)
        {
            _right = lx > X;
        }
        var (toX, toY) = away ? (HomeX, HomeY) : PeckFrom(floor, lx, ly);
        float far = FightTools.Far(toX, toY, X, Y), pace = Math.Min(far, IsLate ? 1.7f : 1.4f);
        if (far > 1)
        {
            (X, Y) = (X + (toX - X) / far * pace, Y + (toY - Y) / far * pace);
        }
        if (Every(22))
        {
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        if (away)
        {
            Age = Math.Min(Age, 100);
            return;
        }
        if (far < 10 && Age > 20 || IsOver)
        {
            StartPeck();
        }
    }

    private void StartPeck()
    {
        Do(Does.Rears, _pecks == 0 ? Fair(40, 50) : IsLate ? Fair(28, 34) : Fair(32, 38));
        Cluck(2, .6f);
    }

    private (float X, float Y) BeakAt => (X + (_right ? Beak : -Beak), Y + 1);

    private void Rear(Floor floor, int lx, int ly)
    {
        // she shuffles after him, then she has made up her mind
        if (Age < _lasts - 18)
        {
            if (Age < 6 && Math.Abs(lx - X) > 16)
            {
                _right = lx > X;
            }
            var (toX, toY) = PeckFrom(floor, lx, ly);
            float far = FightTools.Far(toX, toY, X, Y), pace = Math.Min(far, 1.6f);
            if (far > 1)
            {
                (X, Y) = (X + (toX - X) / far * pace, Y + (toY - Y) / far * pace);
            }
        }
        // (a beak wants a floor to stick in)
        for (int k = 0; k < 3 && !FightTools.IsFloor(floor, BeakAt.X, BeakAt.Y); k++)
        {
            X += _right ? -1 : 1;
        }
        if (IsOver)
        {
            Do(Does.Pecks, 14);
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
        }
    }

    private void Peck(Floor floor)
    {
        var (bx, by) = BeakAt;
        if (Age is > 1 and < 9)
        {
            FightCrew.Hurt(floor, bx, by - 5, 12, 8, 8);   // (Foes says how much it is on this floor; half of what all of her weighs)
        }
        if (Age == 2)
        {
            Chips(bx, by, 7);
        }
        if (!IsOver)
        {
            return;
        }
        if (++_pecks < 3)
        {
            StartPeck();
            return;
        }
        Do(Does.Stuck, Fair(150, 190));
        Game.Sound.PlayEffect(SoundEffect.Bonk);
        Tell(s_stuck, 90);
    }

    private void Gust(Floor floor, int ly)
    {
        int way = _right ? 1 : -1;
        if (Age % 24 == 1)
        {
            Game.Sound.PlayEffect(SoundEffect.WingFlap);
        }
        if (Age % (IsLate ? 17 : 22) == 8)
        {
            float y = Math.Clamp(ly + Dice.Next(-44, 45), 216, 456);
            Shots.Add(Dart(way > 0 ? 0 : 4), X + way * 30, y, 4, way * 2.6f, 0, 0, 170, false);
        }
        Scatter(way * 2.4f);
    }

    // leaning into it one gets on slowly; who does nothing drifts to the edge
    private void Drifts(Floor floor)
    {
        if (Age > 8 && Game.Link.State == LinkState.Ground && FightTools.Feet(floor).Y >= FightCrew.Hall && Age % 5 != 0)
        {
            Drag(_right ? 1 : -1, 0);
        }
    }

    private void Fly(Floor floor, (int X, int Y) feet)
    {
        if (_does == Does.Flies)
        {
            Z = Math.Min(128, Z + 4.5f);
            float dx = feet.X - X, dy = feet.Y + 4 - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), pace = Math.Min(far, IsLate ? 2.1f : 1.8f);
            if (Age > 14)
            {
                (X, Y) = Carried(floor, X + dx / far * pace, Y + dy / far * pace, 24);
            }
            if (Math.Abs(dx) > 10)
            {
                _right = dx > 0;
            }
            if (Every(26))
            {
                Game.Sound.PlayEffect(SoundEffect.WingFlap);
            }
            if (IsOver)
            {
                Do(Does.Hangs, 30);
                Game.Sound.PlayEffect(SoundEffect.LinkFallPit);
            }
            return;
        }
        if (_does == Does.Hangs)
        {
            if (IsOver)
            {
                Do(Does.Drops, 40);
            }
            return;
        }
        Z -= 5 + Age;
        if (Z > 0)
        {
            return;
        }
        Z = 0;
        Do(Does.Lands, 44);
        Strike(floor, X, Y - 4, 32, 14);
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Game.Sound.PlayEffect(SoundEffect.Quake);
        Chips(X - 26, Y, 6);
        Chips(X + 26, Y, 6);
        Shed(6, 2);
        if (_gone < MostGone)
        {
            _gone += Boss.CrackRim((int)X, (int)Y, 2, 60);
        }
        if (IsLate)
        {
            Ring(8, 1.7f);
        }
    }

    // ---- and then it is too much

    private void Swell(Floor floor)
    {
        if (Every(12))
        {
            Cluck(Age / 12);
        }
        if (!IsOver)
        {
            return;
        }
        for (int k = 0; k < 5; k++)
        {
            BossArt.Explode(Body, floor, X - 40 + k * 20, Y - 20 - k % 2 * 20);
        }
        Game.Sound.PlayEffect(SoundEffect.Explosion);
        Burst();
        (_turn, _runs) = (0, 0);
        Do(Does.Frozen, 110);
    }

    // ---- without them

    private void Undressed(Floor floor, int lx, int ly, bool away)
    {
        switch (_does)
        {
            case Does.Frozen:
                _right = lx > X;
                if (Age == 60)
                {
                    Tell("...", 40);
                }
                if (IsOver)
                {
                    Do(Does.Shrieks, 56);
                    Tell("AAAAAAAAAAAH!", 56);
                    Game.Sound.PlayEffect(SoundEffect.Cucco);
                    if (!_covers.Exists(c => c.Stands))
                    {
                        DropCovers();
                    }
                }
                break;
            case Does.Shrieks when IsOver:
                Run(lx, ly);
                break;
            case Does.Runs:
                RunOn(floor, lx, ly);
                break;
            case Does.Hides:
                _right = lx > X;
                if (!away && IsOver)
                {
                    if (_thrown >= 3)
                    {
                        Run(lx, ly);
                        break;
                    }
                    Do(Does.Winds, 32);
                    _hand = s_throws[Dice.Next(s_throws.Length)];
                    Game.Sound.PlayEffect(SoundEffect.Lift);
                }
                break;
            case Does.Winds:
                _right = lx > X;
                if (IsOver)
                {
                    Hurl(lx, ly);
                    Do(Does.Throws, 16);
                }
                break;
            case Does.Throws when IsOver:
                Do(Does.Hides, IsLate ? 32 : 46);
                break;
            case Does.Caught when IsOver:
            case Does.Pants when IsOver:
                Run(lx, ly);
                break;
            case Does.Pretends when IsOver:
                DropCovers();
                Run(lx, ly);
                break;
        }
        if (_behind is { Stands: false } && _does is Does.Hides or Does.Winds or Does.Throws)
        {
            Uncover();
        }
    }

    private void Hurl(int lx, int ly)
    {
        _thrown++;
        float fx = X + (_right ? 18 : -18), fy = Y - 4;
        float far = Math.Max(1, FightTools.Far(lx, ly, fx, fy)), way = MathF.Atan2(ly - 6 - fy, lx - fx);
        int many = _furious ? 5 : IsLate ? 3 : 2;
        _furious = false;
        for (int k = 0; k < many; k++)
        {
            float turn = way + (k - (many - 1) / 2f) * (many == 2 ? .22f : .34f), pace = 2.5f;
            Shots.Add(Thrown(k == 0 ? _hand : s_throws[Dice.Next(s_throws.Length)]), fx, fy, 6, pace * MathF.Cos(turn), pace * MathF.Sin(turn), 0, 150, false);
        }
        _hand = null;
        Game.Sound.PlayEffect(SoundEffect.Throw);
    }

    /// To the piece of furniture that is farthest from him; with none left, to the smallest thing there is.
    private void Run(int lx, int ly)
    {
        _behind = _covers.Where(c => c.Stands && c != _behind).OrderByDescending(c => FightTools.Far(c.X, c.Y, lx, ly)).FirstOrDefault() ?? _covers.Find(c => c.Stands);
        if (_behind == null)
        {
            Do(Does.Pretends, 150);
            Tell(_chicks.Count > 0 ? "If I can't see you..." : "You can't see me.", 110);
            return;
        }
        _thrown = 0;
        _runs++;
        Do(Does.Runs, 240);
        Cluck(Dice.Next(4));
    }

    private void RunOn(Floor floor, int lx, int ly)
    {
        if (_behind is not { Stands: true })
        {
            Run(lx, ly);
            return;
        }
        float dx = _behind.X - X, dy = _behind.Y - 5 - Y, far = Math.Max(.1f, MathF.Sqrt(dx * dx + dy * dy)), pace = Math.Min(far, IsLate ? 2.6f : 2.3f);
        (X, Y) = (X + dx / far * pace, Y + dy / far * pace);
        _right = Math.Abs(dx) > 4 ? dx > 0 : _right;
        // (over a hole she runs on air: she has not looked down)
        Z = FightTools.IsFloor(floor, X, Y) ? 0 : 5;
        if (Every(9))
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
        }
        if (far > 3 && !IsOver)
        {
            return;
        }
        Z = 0;
        if (_runs % 3 == 0)
        {
            _runs++;
            Do(Does.Pants, Fair(100, 130));
            Tell("One... moment...", 80);
            return;
        }
        Do(Does.Hides, 44);
        Tell(_behind.Kind switch { "lamp" => s_hides[0], "plant" => s_hides[1], _ => s_hides[2 + _runs % 3] }, 90);
    }

    /// The furniture is gone, and there she stands.
    private void Uncover()
    {
        _behind = null;
        _hand = null;
        Do(Does.Caught, Fair(100, 130));
        Tell(s_caught, 80);
        Cluck(3, 1);
    }

    // ---- her end, with dignity

    private float _goneX, _goneY;

    protected override bool Dies(Floor floor)
    {
        const int falls = 46, lies = 72;
        if (Age == 0)
        {
            Z = 0;
            Shots.Clear();
            (X, Y) = Carried(floor, X, Y, 30);
            (_goneX, _goneY) = (X, Y);
            _right = X < 256;
            Tell("My... blanket...", 60);
            ComeAll();
        }
        if (Age == falls + 14)
        {
            Game.Sound.PlayEffect(SoundEffect.Thud);
        }
        int comes = lies + (int)(FightTools.Far(256, 214, _goneX, _goneY) / 5.5f);
        _tucked = comes;
        Fetch(floor, Math.Clamp((Age - lies) / (float)(comes - lies), 0, 1), Age < comes, Age > comes + 104);
        if (Age == comes)
        {
            Game.Sound.PlayEffect(SoundEffect.MantleSlide);
        }
        if (Age == comes + 18)
        {
            Tell("We will not speak of this.", 82);
        }
        if (Age <= comes + 104)
        {
            return false;
        }
        // and off she goes, under it, as if nobody saw
        if (Age == comes + 105)
        {
            _right = X > 256;
        }
        if (FightTools.IsFloor(floor, X, Y))
        {
            X += _right ? 4.2f : -4.2f;
            if (Every(8))
            {
                Game.Sound.PlayEffect(SoundEffect.DashStep);
            }
            return false;
        }
        X += _right ? 1.5f : -1.5f;
        _deep = _deep * 1.08f + 2;
        if (_deep < 150)
        {
            return false;
        }
        (X, Y) = (_goneX, _goneY);
        return true;
    }

    private int _tucked;
    private float _deep;

    // ---- what one sees of her

    private (OwnArt Art, string Tag, int Age) Look => Dying ? Age switch
    {
        < 46 => (Plucked, "pose", Age),
        < 72 => (Plucked, "faint", Age - 46),
        _ when Age < _tucked => (Plucked, "lie", Age),
        _ when Age < _tucked + 16 => (Plucked, "tucked", Age),
        _ when Age <= _tucked + 104 => (Plucked, "eye", 0),
        _ => (Plucked, "tiptoe", Age),
    } : _does switch
    {
        Does.Waits or Does.Sits when Left > Standing + Bare => (Hen, "sit", Tower.Now.Frame),
        Does.Waits when Left > Bare => (Hen, "stand", Tower.Now.Frame),
        Does.Huffs => (Hen, "huff", Age),
        Does.Strains => (Hen, "strain", Age),
        Does.Plops => (Hen, "plop", Age),
        Does.Flicks => (Hen, "flick", Age),
        Does.Bowled => (Hen, "bowled", Age),
        Does.Flops => (Hen, "flop", Age),
        Does.GetsUp => (Hen, "getup", Age),
        Does.Walks => (Hen, "walk", Age),
        Does.Rears => (Hen, "rear", Age),
        Does.Pecks => (Hen, "peck", Age),
        Does.Stuck => (Hen, "stuck", Age),
        Does.Frees => (Hen, "free", Age),
        Does.Spreads => (Hen, "spread", Age),
        Does.Gusts => (Hen, "gust", Age),
        Does.Crouches => (Hen, "crouch", Age),
        Does.Flies => (Hen, "fly", Age),
        Does.Hangs or Does.Drops => (Hen, "drop", Age),
        Does.Lands => (Hen, "land", Age),
        Does.Swells => (Hen, "swell", Age),
        Does.Stands => (Hen, "stand", Age),
        _ when Hurt > 10 && _does != Does.Runs => (Plucked, "ouch", 0),
        Does.Shrieks => (Plucked, "shriek", Age),
        Does.Runs => (Plucked, "run", Age),
        Does.Hides => (Plucked, "peek", Age),
        Does.Winds => (Plucked, "wind", Age),
        Does.Throws => (Plucked, "throw", Age),
        Does.Caught => (Plucked, "cover", Age),
        Does.Pretends => (Plucked, "cover", Age),
        Does.Pants => (Plucked, "pant", Age),
        _ => (Plucked, "freeze", Age),
    };

    protected override void Paint(Floor floor)
    {
        PaintMarks(floor);
        PaintBrood(floor);
        var (art, tag, age) = Look;
        if (_deep > 0)
        {
            Tower.Now.View.Things.Add(new(art.Pixels(tag, age), art.Width, art.Height, X - art.Width / 2f, Y - art.Height, _deep, 1, Math.Min(170, (int)_deep), 0xffb0a090));
            return;
        }
        float part = 1 - Math.Min(1, Z / 128);
        BossArt.Shadow(floor, X, Y - 1, 30 + (int)(34 * part), 8 + (int)(8 * part), 60 + (int)(50 * part));
        // (in the instant before a jump's end she shakes a little: she has looked down)
        float aside = _does is Does.Hangs or Does.Swells && Tower.Now.Playing ? Age / 2 % 2 * 2 - 1 : 0;
        art.Draw(floor, tag, age, X + aside, Y, Z, !_right, Hurt > 16);
        if (_does == Does.Winds && _hand != null)
        {
            OwnArt.Of("henthrow").Over(floor, _hand, 0, X + (_right ? -28 : 28), Y - 66, !_right);
        }
        PaintBlanket(floor);
        PaintLink(floor);
    }

    // he is behind all of her: a small arrow over her says where
    private void PaintLink(Floor floor)
    {
        if (!Crew.IsMany)
        {
            PaintLink(floor, FightTools.Feet(floor));
            return;
        }
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one))
            {
                PaintLink(floor, FightCrew.FeetOf(floor, one));
            }
        }
    }

    private void PaintLink(Floor floor, (int X, int Y) feet)
    {
        var (lx, ly) = feet;
        if (Dying || Z > 20 || Math.Abs(lx - X) > 34 || Y - ly is < 8 or > 62)
        {
            return;
        }
        var arrow = OwnArt.Of("henmark");
        var look = _arrow ??= new ModImage(arrow.Width, arrow.Height, arrow.Pixels("here", 0));
        OnScreen(look, floor.ToWorldX(lx - arrow.Width / 2), floor.ToWorldY(ly - 38 + Tower.Now.Frame / 12 % 2));
    }

    private static ModImage _arrow;

    private void PaintMarks(Floor floor)
    {
        var mark = OwnArt.Of("henmark");
        int now = Tower.Now.Frame;
        if (_does == Does.Strains)
        {
            // the way the egg will take, running outwards
            for (int k = 1; k < 9; k++)
            {
                float x = RearX + _aimX * k * 20, y = Y - 4 + _aimY * k * 20;
                if (!FightTools.IsFloor(floor, x, y))
                {
                    break;
                }
                mark.Lie((now / 4 - k & 3) == 0 || Age > _lasts - 14 ? "way" : "calm", 0, x, y);
            }
        }
        if (_does == Does.Rears)
        {
            mark.Lie("ring", now, BeakAt.X, BeakAt.Y);
        }
        if (_does is Does.Hangs or Does.Drops)
        {
            for (int k = 0; k < 12; k++)
            {
                float turn = k * MathF.Tau / 12 + now * .03f;
                mark.Lie("way", 0, X + 36 * MathF.Cos(turn), Y - 2 + 17 * MathF.Sin(turn));
            }
        }
    }

    // ---- for the playing robot of the tests

    public override (int X, int Y)? Target(Floor floor)
    {
        var (lx, ly) = FightTools.Feet(floor);
        int side = lx < X ? -1 : 1;
        if (ly < 236)
        {
            return ((int)HomeX, 262);     // (out of the hall)
        }
        switch (_does)
        {
            case Does.Stuck when Hits < MostHits:
                return ((int)BeakAt.X, (int)Y - 6);
            case Does.Flops when Hits < MostHits:
                return ((int)X + side * 20, (int)Y - 8);
            case Does.Gusts or Does.Spreads:
                return ((int)Math.Clamp(X + side * 80, 130, 382), (int)Math.Clamp(ly, 240, 430));    // (into the wind, not to the edge)
            case Does.Flies or Does.Hangs or Does.Drops or Does.Crouches:
                return (X < 256 ? 356 : 156, Y > 340 ? 266 : 410);     // (from under her, across the platform)
            case Does.Hides or Does.Winds or Does.Throws when _behind != null:
                return ((int)_behind.X, (int)_behind.Y - 6);
        }
        if (IsOpen)
        {
            return base.Target(floor);
        }
        // an egg that comes, or lies between him and her
        foreach (var egg in _eggs.Where(e => e.Does is EggDoes.Rolls or EggDoes.Rests or EggDoes.Cracks).OrderBy(e => FightTools.Far(e.X, e.Y, lx, ly)))
        {
            if ((egg.X - lx) * (X - egg.X) + (egg.Y - ly) * (Y - egg.Y) > 0)
            {
                return ((int)egg.X, (int)egg.Y - 4);
            }
        }
        return null;
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (_does == Does.Rears)
        {
            yield return ((int)BeakAt.X, (int)BeakAt.Y, 34);
        }
        if (!IsOpen && !IsBare && _does is not Does.Flies)
        {
            yield return ((int)X, (int)Y - 6, 46);
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
