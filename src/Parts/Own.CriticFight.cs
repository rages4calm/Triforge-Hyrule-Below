using Triforge.Api;

namespace HyruleBelow;

/// The Reviewer, floor 40: an ink bottle with a beret who gives stars to everything. How many he has given stands on his own
/// label, and it changes what he does next.
/// 1. He wants to be thrilled. Whoever only just gets out of the way (the ring of gold round every mark) gets a star, whoever
///    keeps far away gets none, whoever is hit or hits him loses one. At three he claps, and has no hand free.
/// 2. He directs: stand still, run, from the left, swing it. Done as he says: a star.
/// 3. He reads his review of this fight aloud, a paper as wide as the roof with one blank in it, and Link belongs in the
///    blank. Then his own five stars walk round him. They can be struck off, and with none left he hears what it is like.
/// He has less ink with every page. The end: his last review. It is a good one.
/// What he throws and reads: Own.CriticFight.Tricks.cs. How it looks: Own.CriticFight.Look.cs. Drawings: tools/art/critic.py.
internal sealed partial class CriticFight : OwnFight, IWished
{
    private const int DirectsAt = 8, ReadsAt = 4;      // blows left when he begins to direct, and to read
    private const float HomeX = 256, HomeY = 276;
    private const int High = 80, Thrilled = 3;         // where his words begin; so many stars, and he claps
    private const int Plays = 80;                      // frames in which he watches whether it is done
    private static int Tells => Fair(46, 56);          // and before, in which he says what he wants

    private enum Does { Walks, Calls, Flings, Sends, Watches, Notes, Fumes, Claps, Bows, Directs, Reads, Asks, Shows, Gasps, Weeps, Sniffs }

    private enum Wants { Still, Run, Left, Right, Swing, LeftSwing, RightSwing }

    private static readonly (float X, float Y)[] s_places = [(256, 276), (184, 262), (328, 262), (256, 292)];
    private static readonly string[] s_close = ["Daring!", "I felt that.", "Oh! The suspense.", "Now THAT was close."];
    private static readonly string[] s_far = ["Safe. And dull.", "From all the way back there?", "I saw nothing.", "My aunt runs like that."];
    private static readonly string[] s_hit = ["Predictable.", "I saw that coming.", "The hero lacks depth."];
    private static readonly string[] s_rude = ["Violence is not an argument.", "Do not touch the press.", "Minus one."];
    private static readonly string[] s_good = ["Believable.", "He CAN take direction.", "More of that."];
    private static readonly string[] s_bad = ["Did you read the script?", "That was not in the script.", "Cut!"];

    private Does _does;
    private Wants _wants;
    private int _lasts, _stars, _place, _said, _calm, _round, _lastWish;      // _calm: frames since the last blow that counted
    private bool _judged, _late;
    // while he watches
    private float _fromX, _fromY, _wasX, _wasY;
    private int _moved, _swings, _actor;               // (the one of several who is told what to do)
    private bool _swung;
    private int _hurts, _rude;                         // for his review

    public override int[] Floors => [40];
    public override (string File, double Again) Song => (_late ? "critic_late" : "critic", 0);
    public override string Name => "The Reviewer";
    public override int BlowsOn(int floor) => 12;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 40. The press is here. Look busy." : "Floor 40. He is on page two.";

    protected override bool IsOpen => _does is Does.Claps or Does.Weeps && Age > 4;
    protected override int MostHits => 2;
    protected override int SpeaksAside => 42;
    protected override bool Bites => false;
    protected override (int X, int Y, int Wide, int High) Flesh => (-30, -42, 60, 44);

    private int Phase => Left > DirectsAt ? 1 : Left > ReadsAt ? 2 : 3;
    private bool Again => (All - Left) % 4 >= 2;       // the second round of a phase
    protected override bool LooksRound => _does == Does.Walks;
    protected override bool NeedsGuest => Phase == 2;  // (he says what he wants to see: nobody can tell that to the computer)

    protected override void Begin(Floor floor)
    {
        Leave();
        (X, Y) = (HomeX, HomeY);
        (_stars, _place, _said, _calm, _round, _lastWish, _hurts, _rude) = (0, 0, 0, 0, 0, -1, 0, 0);
        (_judged, _late) = (false, Phase == 3);
        Do(Does.Walks, 100);
    }

    protected override void Leave()
    {
        _tricks.Clear();
        _own.Clear();
        _gifts.Clear();
        _pages.Clear();
        _prints.Clear();
    }

    private void Do(Does what, int lasts = 0) => (_does, Age, _lasts) = (what, 0, lasts);

    private void Mutters(string[] lines, int frames = 84) => Says(lines[_said++ % lines.Length], High, frames);

    // ---- his day

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        bool away = IsAtTheStairs(floor);
        MoveTricks(floor, feet);
        MoveGifts();
        _calm++;
        switch (_does)
        {
            case Does.Walks: Walk(floor, feet, away); break;
            case Does.Calls or Does.Flings or Does.Sends: Perform(feet); break;
            case Does.Watches when _tricks.Count == 0: AfterTrick(); break;
            case Does.Notes or Does.Fumes or Does.Sniffs when Age >= _lasts: Next(); break;
            case Does.Claps: Clap(); break;
            case Does.Weeps: Weep(); break;
            case Does.Bows when Age >= _lasts: Next(); break;
            case Does.Directs: Direct(floor, feet, away); break;
            case Does.Reads: Read(floor, feet); break;
            case Does.Asks when Age >= _lasts: Do(Does.Shows); break;
            case Does.Shows: Show(floor, feet, away); break;
            case Does.Gasps when Age >= _lasts: Do(Does.Weeps, Fair(250, 300)); break;
        }
        OwnBulk.KeepOut(floor, X, Y, 34);
    }

    private void Next()
    {
        if (_stars >= Thrilled && Phase < 3)
        {
            Hits = 0;
            Do(Does.Claps, Fair(250, 300));
            Says(Phase == 1 ? "BRAVO! Encore!" : "Art! At last!", High, 100);
            Game.Sound.PlayEffect(SoundEffect.Secret);
            return;
        }
        Do(Does.Walks, Phase == 1 ? 34 : 24);
    }

    // a few steps, and he makes up his mind
    private void Walk(Floor floor, (int X, int Y) feet, bool away)
    {
        var (toX, toY) = Phase == 1 ? s_places[_place % 4] : (HomeX, HomeY);
        float far = FightTools.Far(X, Y, toX, toY);
        if (far > 1)
        {
            float pace = Math.Min(far, 1.1f);
            (X, Y) = Carried(floor, X + (toX - X) / far * pace, Y + (toY - Y) / far * pace, 34);
        }
        if (Age == 30 && _round == 0 && !away)
        {
            Says(Phase switch { 1 => "Impress me. Closely.", 2 => "Now we do it MY way.", _ => "I have written a review." }, High, 100);
        }
        if (Age < _lasts || away || Phase > 1 && far > 1)
        {
            return;
        }
        _round++;
        _place++;
        _judged = false;
        switch (Phase)
        {
            case 1:
                // each star makes him want more
                Do(_stars switch { 0 => Does.Calls, 1 => Does.Flings, _ => Does.Sends }, 24);
                break;
            case 2:
                Choose(feet);
                Do(Does.Directs);
                break;
            default:
                _late = true;
                Unroll(feet, feet.X, feet.Y < 336);
                Do(Does.Reads);
                break;
        }
    }

    private void Perform((int X, int Y) feet)
    {
        if (Age == 1)
        {
            Game.Sound.PlayEffect(_does == Does.Sends ? SoundEffect.EnemyAlert : SoundEffect.Swish);
        }
        if (Age < _lasts)
        {
            return;
        }
        int warns = Again ? Fair(40, 50) : Fair(47, 58);
        switch (_does)
        {
            case Does.Calls:
                Drop(Tricks.Stamp, feet.X, feet.Y, warns);
                if (Again)
                {
                    Drop(Tricks.Stamp, feet.X + (feet.X < 256 ? 66 : -66), feet.Y, warns + 24);
                }
                break;
            case Does.Flings:
                Drop(Tricks.Blot, feet.X, feet.Y, warns);
                Drop(Tricks.Blot, feet.X - 54, feet.Y, warns + 10);
                Drop(Tricks.Blot, feet.X + 54, feet.Y, warns + 20);
                break;
            default:
                Drop(Tricks.Pen, feet.X < 256 ? 92 : 420, feet.Y, warns);
                if (Again)
                {
                    Drop(Tricks.Pen, feet.X < 256 ? 420 : 92, feet.Y + (feet.Y < 330 ? 60 : -60), warns + 14);
                }
                break;
        }
        Do(Does.Watches);
    }

    // what did he think of it?
    private void AfterTrick()
    {
        if (_does != Does.Watches)
        {
            return;
        }
        if (_struck && !(_close && Crew.IsMany))   // (one brave one is enough)
        {
            Lose();
            Mutters(s_hit);
            Do(Does.Fumes, 50);
        }
        else if (_close)
        {
            Mutters(s_close);
            Crew.As(_brave < Crew.Count ? Crew.All[_brave] : null, Give);
        }
        else
        {
            Mutters(s_far);
            Do(Does.Fumes, 36);
        }
        (_struck, _close) = (false, false);
    }

    private void Give()
    {
        _stars++;
        _gifts.Add(new Gift { X = Game.Link.X + 8 - Tower.Now.Here.ToWorldX(0), Y = Game.Link.Y - Tower.Now.Here.ToWorldY(0), Slot = _stars - 1 });
        Game.Sound.PlayEffect(SoundEffect.Chime);
        WasRight(Tower.Now.Here, _gifts[^1].X, _gifts[^1].Y - 12);
        Do(Does.Notes, 36);
    }

    private void Lose()
    {
        if (_stars == 0)
        {
            return;
        }
        _stars--;
        Game.Sound.PlayEffect(SoundEffect.Error);
        Motes.Add(X - 18 + 9 * _stars, Y, 16, -.4f, .3f, 1.6f, 50, 5, Gold, GoldDark, true);
    }

    // ---- both hands busy

    private void Clap()
    {
        if (Every(13))
        {
            Game.Sound.PlayEffect(SoundEffect.Pop);
        }
        if (Age >= _lasts || Hits >= MostHits && Hurt < 6)
        {
            EndRound(Hits == 0 ? "Where was I?" : Again ? "Fine. ONE star stays." : "I take it all back.");
        }
    }

    private void Weep()
    {
        if (Every(40))
        {
            Game.Sound.PlayEffect(SoundEffect.SmallSplash);
        }
        if (Every(9))
        {
            Motes.Add(X + (Age / 9 % 2 * 2 - 1) * 18, Y + 1, 34, (Age / 9 % 2 * 2 - 1) * .8f, .2f, .9f, 40, 4, Ink, InkDark, true);
        }
        if (Age >= _lasts || Hits >= MostHits && Hurt < 6)
        {
            EndRound("I will write a second review.");
        }
    }

    private void EndRound(string words)
    {
        Says(words, High, 90);
        // (one star stays for the second round of a phase: it need not take as long as the first)
        (_stars, _round) = (Again && Phase < 3 ? 1 : 0, Phase == 1 || Again ? 1 : 0);
        _own.Clear();
        Hits = 0;
        Do(_does == Does.Weeps ? Does.Sniffs : Does.Bows, 50);
    }

    protected override void Struck(Floor floor)
    {
        _calm = 0;
        for (int k = 0; k < 10; k++)
        {
            Motes.Add(X + Dice.Next(-16, 16), Y, 30, 3 * (Dice.NextSingle() - .5f), Dice.NextSingle() - .3f, 1.2f + Dice.NextSingle(), 44, 5, Ink, InkDark, true);
        }
        Game.Sound.PlayEffect(SoundEffect.SmallSplash);
        if (Left == DirectsAt || Left == ReadsAt)
        {
            _round = 0;
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (_does is Does.Walks or Does.Watches && _calm > 60)
        {
            // (it costs a star: every time on the hard climb, else every third time)
            _rude++;
            if (_rude % Fair(1, 3) != 0)
            {
                return;
            }
            Lose();
            Mutters(s_rude);
            if (_does == Does.Walks)
            {
                Do(Does.Fumes, 50);
            }
        }
    }

    // ---- two: he directs

    private static bool IsSide(Wants wants) => wants is Wants.Left or Wants.Right or Wants.LeftSwing or Wants.RightSwing;

    private void Choose((int X, int Y) feet)
    {
        // never the same again, and no side he is at already
        var side = feet.X > 256 ? Again ? Wants.LeftSwing : Wants.Left : Again ? Wants.RightSwing : Wants.Right;
        Wants[] all = [Wants.Still, Wants.Run, side, Again ? side : Wants.Swing];
        int pick = Dice.Next(0, 3);
        if (pick == _lastWish || pick == 3 && Again && _lastWish == 2)
        {
            pick = (pick + 1) % 4;
        }
        (_lastWish, _wants, _actor) = (pick, all[pick], Crew.Now);
        Says((Crew.IsMany ? Crew.NameOf(Game.Players.Current) + "! " : "") + _wants switch
        {
            Wants.Still => "Stand still! Suspense!", Wants.Run => "Run! Faster! Drama!", Wants.Left => "Exit left! LEFT!", Wants.Right => "Exit right! RIGHT!",
            Wants.Swing => "Swing it! Three times!", Wants.LeftSwing => "To the left, and swing it!", _ => "To the right, and swing it!",
        }, High, Tells + Plays);
        Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
        (_moved, _swings, _swung) = (0, 0, true);
    }

    private void Direct(Floor floor, (int X, int Y) feet, bool away)
    {
        if (Crew.Now != _actor)
        {
            Do(Does.Walks, 24);      // (the star of the piece has left the stage)
            return;
        }
        // (swings count from the first word on)
        bool swings = Game.Link.IsSwingingSword;
        _swings += swings && !_swung ? 1 : 0;
        _swung = swings;
        if (Age == Tells)
        {
            (_fromX, _fromY, _wasX, _wasY) = (feet.X, feet.Y, feet.X, feet.Y);
            Game.Sound.PlayEffect(SoundEffect.Clank);
        }
        if (Age <= Tells)
        {
            return;
        }
        int at = Age - Tells;
        _moved += FightTools.Far(feet.X, feet.Y, _wasX, _wasY) > .6f ? 1 : 0;
        (_wasX, _wasY) = (feet.X, feet.Y);
        if (!away && at < Plays - 24 && at % 12 == 1)
        {
            if (_wants == Wants.Still)
            {
                // all round him, and never on him
                float turn = at / 12 * 2.4f;
                Drop(Tricks.Dart, _fromX + 34 * MathF.Cos(turn), _fromY + 25 * MathF.Sin(turn), 26);
            }
            else if (_wants is Wants.Run or Wants.LeftSwing or Wants.RightSwing)
            {
                Drop(Tricks.Dart, feet.X, feet.Y - 2, 28);
            }
        }
        if (_wants == Wants.Still && FightTools.Far(feet.X, feet.Y, _fromX, _fromY) > Fair(5, 9))
        {
            Judge(false);
            return;
        }
        if (at < Plays)
        {
            return;
        }
        bool there = _wants is Wants.Left or Wants.LeftSwing ? feet.X < Fair(208, 220) : feet.X > Fair(304, 292);
        Judge(!away && _wants switch
        {
            Wants.Still => true, Wants.Run => _moved > Fair(52, 40), Wants.Left or Wants.Right => there, Wants.Swing => _swings >= 3, _ => there && _swings >= 1,
        });
    }

    private void Judge(bool good)
    {
        if (good && !_struck)
        {
            Mutters(s_good);
            Give();
        }
        else
        {
            Mutters(s_bad);
            Lose();
            Do(Does.Fumes, 60);
        }
        (_struck, _close) = (false, false);
    }

    // ---- for the robot: it plays like somebody who has understood it

    public string Now => _does == Does.Directs ? $"{_does} {_wants}" : _does.ToString();

    public Wish Wish(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        int near = fx < X ? -1 : 1;
        if (IsOpen && Hits < MostHits)
        {
            return Beside(X, Y, near, 46);
        }
        switch (_does)
        {
            case Does.Watches when _tricks.Count > 0:
            {
                // out of the red, and not out of the gold
                var trick = _tricks[0];
                if (trick.Kind == Tricks.Stamp)
                {
                    foreach (int side in new[] { near, -near })
                    {
                        if (FightTools.IsFloor(floor, trick.X + side * 50, trick.Y) && Math.Abs(trick.X + side * 43 - X) > 40)
                        {
                            return new Wish(trick.X + side * 43, trick.Y);
                        }
                    }
                    return new Wish(trick.X, trick.Y + 29);
                }
                float off = trick.Kind == Tricks.Pen ? 24 : 21;
                bool down = FightTools.IsFloor(floor, fx, trick.Y + off + 6);
                return new Wish(trick.Kind == Tricks.Pen ? fx : trick.X, trick.Y + (down ? off : -off));
            }
            case Does.Directs:
                return _wants switch
                {
                    Wants.Still => null,
                    Wants.Run => new Wish(256 + 110 * MathF.Cos((Age / 45 % 4 + .5f) * MathF.PI / 2), 376 + 40 * MathF.Sin((Age / 45 % 4 + .5f) * MathF.PI / 2)),
                    Wants.Swing => new Wish(fx, fy, (fx, fy + 20)),
                    _ when IsSide(_wants) && Age > Tells + 40 && _swings == 0 && _wants >= Wants.LeftSwing => new Wish(fx, fy, (fx, fy + 20)),
                    Wants.Left or Wants.LeftSwing => new Wish(150, 372),
                    _ => new Wish(362, 372),
                };
            case Does.Reads when _pages.FirstOrDefault(p => !p.Past) is { } page:
                return new Wish(page.Gap, fy);
            case Does.Shows:
            {
                var star = _own.Where(s => s.On).OrderBy(s => FightTools.Far(s.X, s.Y, fx, fy)).FirstOrDefault();
                if (star == null)
                {
                    return new Wish(256, 384);
                }
                bool reach = FightTools.Far(star.X, star.Y, fx, fy) < 26;
                return new Wish(star.X, star.Y + 12, reach ? (star.X, star.Y - 4) : null);
            }
        }
        return Phase == 3 ? new Wish(fx, Math.Max(fy, 350)) : null;

        Wish Beside(float x, float y, int side, int off)
        {
            bool there = (fx - x) * side > 32 && (fx - x) * side < off + 6 && Math.Abs(fy - y + 4) < 12;
            if ((fx - x) * side < 30 && Math.Abs(fy - y) < 36)
            {
                return new Wish(x + side * (off + 6), fy > y - 6 ? y + 28 : y - 32);
            }
            return new Wish(x + side * off, y - 4, there ? (x, y - 8) : null);
        }
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        yield return ((int)X, (int)Y - 4, IsOpen ? 0 : 40);
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
        foreach (var star in _own.Where(s => (s.On || s.Age < Bursts) && _does == Does.Shows))
        {
            yield return ((int)star.X, (int)star.Y - 4, 22);
        }
        foreach (var trick in _tricks.Where(t => t.Kind != Tricks.Pen && !t.Done && _does == Does.Shows))
        {
            yield return ((int)trick.X, (int)trick.Y, 28);
        }
    }
}
