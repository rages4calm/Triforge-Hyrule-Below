using Triforge.Api;

namespace HyruleBelow;

/// Floor 70: the Saturday Knight. A mirror ball for a head, trousers of steel, and the platform is his dance floor. Everything
/// goes by one steady beat that one sees in the squares (it does not listen to the music).
///  1. He calls a colour. On the last beat every other square strikes; who stood right may strike him while he poses.
///     Later he calls two or three in a row, and from the second on his mouth names the wrong one: the ball never lies.
///  2. Beams go round from the ball, one walks with the gap. Then he slides on his knees along a marked line: at the rim he
///     has to fight for his balance.
///  3. The dance-off: he shows a row of steps, Link steps them on the squares. A right row is too much for his trousers.
/// The end: the ball rolls off, the armour finishes the pose without it.
internal sealed partial class DiscoFight : OwnFight
{
    private const int Beat = 32;                       // frames: 112 beats a minute
    private static int OpenFor => Fair(176, 220);                   // so long he poses, totters, hides
    private const int Left0 = 96, Top0 = 208, Rim = 32, Columns = 10, Rows = 8;
    private const float MiddleX = 256, MiddleY = 336;  // where the beams start
    private const float StageX = 256, StageY = 286;    // where he shows his steps

    private enum Does { Struts, Calls, Poses, Bows, Changes, Glides, Beams, Aims, Slides, Kneels, Totters, Shows, Watches, Tears, Hides, Laughs, Twirls }

    private static readonly string[] s_words = ["BLUE!", "GOLD!", "PINK!", "GREEN!"];
    private static readonly string[] s_tags = ["blue", "gild", "pink", "green"];
    private static readonly string[] s_ways = ["up", "right", "down", "left"];
    private static readonly (int X, int Y)[] s_steps = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private Does _does;
    private int _tick;                                 // the beat's own clock
    private int _phase;
    private int _since;                                // frames without a blow that counted (for the hints)
    private int _quiet;                                // so long he says nothing about a clink
    private bool _bare;                                // the trousers are gone
    private float _toX, _toY;
    private bool _flip, _greeted, _bonked, _followed;

    private int _color, _word, _last, _calls, _called;  // what the ball shows, what he says, which one comes after it
    private bool _right;                                // Link stood right at every call of this round
    private int _flash;                                 // the floor has struck: counts down

    private float _turn, _turning;                      // the first beam's way, and how fast it goes (radians)
    private int _spokes, _slides, _legs;
    private float _dx, _dy, _endX, _endY, _far;         // a marked line
    private bool _met;                                  // he ran into Link on it

    private readonly List<int> _row = new();            // the steps he shows
    private int _startI, _startJ, _step, _cellI, _cellJ, _limit, _wrongAt;
    private int _dancer;                               // of several Links the one who does the steps: whoever stood on the first square

    public override int[] Floors => [70];
    public override (string File, double Again) Song => ("disco", 0);
    public override bool IsOnTheOne => _tick % (4 * Beat) == 0;
    public override int? Clock => _tick;
    public override int Beats => Beat;
    public override int SongLasts => 128 * Beat;
    public override string Name => "Saturday Knight";
    public override int BlowsOn(int floor) => 15;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 70. The dance floor. Shoes at your own risk." : null;

    protected override int MostHits => 2;
    protected override (int X, int Y, int Wide, int High) Flesh => _does == Does.Slides ? (-22, -34, 44, 34) : (-15, -40, 30, 40);
    protected override bool IsOpen => PhaseNow == _phase && (_does is Does.Poses or Does.Totters && Age > 8 || _does == Does.Hides);
    // (the base's touch takes nearly half of nine hearts: with so many ways to miss a beat his own is lighter)
    protected override bool Bites => false;
    private bool Touches => _does is Does.Slides or Does.Calls or Does.Beams or Does.Shows or Does.Watches || _does == Does.Twirls && Age > Marks;

    protected override bool LooksRound => _does is Does.Struts or Does.Glides or Does.Bows or Does.Changes;

    private int PhaseNow => Left > All * 2 / 3 ? 1 : Left > All / 3 ? 2 : 3;
    private int Taken => All - Left;                                        // blows he has had
    private int Marks => _does == Does.Aims ? _followed ? 44 : 56 : 42;

    protected override void Begin(Floor floor)
    {
        _phase = PhaseNow;
        _bare = Left <= 3;
        (_tick, _since, _quiet, _flash, _last, _step) = (0, 0, 0, 0, -1, -1);
        _row.Clear();
        _spots.Clear();
        (X, Y) = (256, 316);
        Deal(floor, -1, -1);
        Go(Does.Struts);
        (_toX, _toY) = (X, Y);
        _greeted = false;
    }

    protected override void Leave()
    {
        _spots.Clear();
        _row.Clear();
    }

    private void Go(Does what)
    {
        _does = what;
        Age = 0;
        Hits = 0;
    }

    private bool OnBeat => _tick % Beat == 0;

    private string Pick(params string[] lines) => lines[Dice.Next(lines.Length)];

    // ---- one frame

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        _tick++;
        _quiet = Math.Max(0, _quiet - 1);
        _flash = Math.Max(0, _flash - 1);
        bool away = IsAtTheStairs(floor);
        if (Touches && !away && Hurt == 0 && FightCrew.Hurt(floor, X, Y - 6, _does == Does.Slides ? 17 : 13, 7, 8, true))
        {
            _met = true;
        }
        if (!away)
        {
            _since++;
            if (!_greeted)
            {
                _greeted = true;
                Age = 0;   // (he finishes his line first)
                Says(Taken == 0 ? "It is always Saturday." : "Back for more? Of course.", 92);
            }
        }
        switch (_does)
        {
            case Does.Struts:
                Walk(1);
                if (Age >= (Taken == 0 && _last < 0 ? 100 : 40) && OnBeat && !away)
                {
                    Next(floor, feet);
                }
                break;
            case Does.Calls:
                Calls(floor, feet, away);
                break;
            case Does.Poses or Does.Totters or Does.Hides:
                if (_does == Does.Totters && !_bonked && Every(24))
                {
                    Game.Sound.PlayEffect(SoundEffect.Swish);
                }
                if ((Hits >= MostHits || PhaseNow != _phase) && Hurt < 6 || Age > OpenFor)
                {
                    Closes(floor, feet);
                }
                break;
            case Does.Bows when Age > 58:
                Strut(floor, feet);
                break;
            case Does.Changes:
                if (Age is 20 or 40 or 60)
                {
                    Game.Sound.PlayEffect(SoundEffect.HammerPeg);
                }
                if (Age > 92)
                {
                    _phase = PhaseNow;
                    Glide();
                }
                break;
            case Does.Glides:
                if (Walk(2.2f) && OnBeat && !away)
                {
                    Next(floor, feet);
                }
                break;
            case Does.Beams:
                Beams(floor, feet);
                break;
            case Does.Aims when Age > Marks:
                Game.Sound.PlayEffect(SoundEffect.DashStep);
                Go(Does.Slides);
                break;
            case Does.Slides:
                Slides(floor, feet);
                break;
            case Does.Kneels when Age > 34:
                Aim(floor, feet, _slides > 1);
                break;
            case Does.Shows:
                Shows();
                break;
            case Does.Watches:
                Watches(floor, feet);
                break;
            case Does.Tears when Age > 34:
                Go(Does.Hides);
                Says(Left > 3 ? "Nobody saw that." : Left > 1 ? "That was the elastic." : "These were rented.", 92);
                _bare = true;
                break;
            case Does.Laughs when Age > 50:
                _legs = 4;
                Twirl(floor, feet);
                break;
            case Does.Twirls:
                Twirls(floor, feet);
                break;
        }
    }

    // to where he wants to be; true: he is there
    private bool Walk(float speed)
    {
        float dx = _toX - X, dy = _toY - Y, far = MathF.Sqrt(dx * dx + dy * dy);
        if (far <= speed)
        {
            (X, Y) = (_toX, _toY);
            return true;
        }
        (X, Y) = (X + speed * dx / far, Y + speed * dy / far);
        return false;
    }

    // what comes now
    private void Next(Floor floor, (int X, int Y) feet)
    {
        switch (_phase)
        {
            case 1:
                _calls = Taken < 2 ? 1 : Taken < 4 ? 2 : 3;
                _called = 0;
                _right = true;
                Call(floor, feet);
                break;
            case 2:
                _spokes = Taken < 7 ? 3 : Taken < 9 ? 4 : 5;
                _turning = (Dice.Next(2) == 0 ? 1 : -1) * (Taken < 7 ? .0066f : .0076f);
                _turn = MathF.Atan2(feet.Y - Y, feet.X - X) + MathF.PI / _spokes;   // (he stands in the middle of a gap)
                Go(Does.Beams);
                Says(Taken < 7 ? "Some light, please." : Pick("More light. On me.", "Follow the gap. Or do not."), 92);
                Game.Sound.PlayEffect(SoundEffect.SwordCharged);
                break;
            default:
                Show(feet);
                break;
        }
    }

    // to another place of the floor, rather away from Link
    private void Strut(Floor floor, (int X, int Y) feet)
    {
        Go(Does.Struts);
        float best = -1;
        for (int k = 0; k < 8; k++)
        {
            var (x, y) = Carried(floor, 256 + Dice.Next(-84, 85), 336 + Dice.Next(-48, 49));
            float worth = Math.Min(90, FightTools.Far(x, y, feet.X, feet.Y)) - .3f * Math.Abs(FightTools.Far(x, y, X, Y) - 50);
            if (worth > best)
            {
                (best, _toX, _toY) = (worth, x, y);
            }
        }
    }

    // to the place this phase needs him at (he touches nobody on the way)
    private void Glide()
    {
        (_toX, _toY) = _phase == 2 ? (MiddleX, MiddleY) : _phase == 3 ? (StageX, StageY) : (X, Y);
        Go(_phase == 1 ? Does.Struts : Does.Glides);
    }

    // he pulls himself together
    private void Closes(Floor floor, (int X, int Y) feet)
    {
        bool missed = Hits == 0;
        if (PhaseNow != _phase)
        {
            Go(Does.Changes);
            Says(PhaseNow == 2 ? "Fine. Now with knees." : "Enough. DANCE-OFF.", 92);
            return;
        }
        switch (_does)
        {
            case Does.Poses:
                if (missed)
                {
                    Says(Pick("That was your moment.", "I could stand here all night."), 92);
                }
                Strut(floor, feet);
                break;
            case Does.Totters:
                Says(missed ? "All of that was planned." : Pick("My knees are 300 years old.", "The floor moved."), 92);
                Glide();
                break;
            default:
                _row.Clear();
                _legs = Left > 3 ? 2 : 3;
                Twirl(floor, feet);
                break;
        }
    }


    // ---- 1: the colours

    private void Call(Floor floor, (int X, int Y) feet)
    {
        if (_called == 0)
        {
            // both colours of this round are known now: each must be in reach, on one and the same floor
            _color = Other(_last);
            int then = _calls > 1 ? Other(_color) : -1;
            Deal(floor, _color, then, feet);
            _last = then;
            _word = _color;
        }
        else
        {
            // (a third one is the first again: who has a memory knows where to go)
            (_color, _last) = (_last, _color);
            _word = Other(_color);
        }
        Go(Does.Calls);
        Says(s_words[_word], 92, 70);
        Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
    }

    private int Other(int than) => than < 0 ? Dice.Next(4) : (than + 1 + Dice.Next(3)) % 4;

    /// From the call to the floor's blow.
    private int CountsFor => _calls == 1 ? 4 * Beat : 3 * Beat;

    private void Calls(Floor floor, (int X, int Y) feet, bool away)
    {
        if (Age < CountsFor)
        {
            if (Age % Beat == 0)
            {
                Game.Sound.PlayEffect(Age == CountsFor - Beat ? SoundEffect.Switch : SoundEffect.MenuCursor);
            }
            return;
        }
        _flash = 26;
        Game.Sound.PlayEffect(SoundEffect.Zap);
        _right &= Strikes(floor);
        if (_right && ++_called < _calls)
        {
            Call(floor, feet);
        }
        else if (_right)
        {
            Go(Does.Poses);
            Game.Sound.PlayEffect(SoundEffect.SwordShine);
            if (Dice.Next(2) == 0)
            {
                Says(Pick("And... hold it.", "Yes. Look at me.", "Paint this."), 92, 80);
            }
        }
        else
        {
            Go(Does.Bows);
            Says(away ? "The bar is closed. Dance." : _word != _color ? Pick("I am a ball. I see no colours.", "Did I say that? I say things.") : Pick("Not your colour.", "So brave. So wrong."), 74, 90);
        }
    }

    // the floor strikes. Each of several answers for himself; for him it is enough that one of them has it right
    private bool Strikes(Floor floor)
    {
        bool stands = false;
        Crew.Each(_ =>
        {
            var at = FightTools.Feet(floor);
            if (at.Y < FightCrew.Hall)
            {
                return;
            }
            if (StandsOn(at, _color))
            {
                stands = true;
            }
            else
            {
                Shock(at);
            }
        });
        return stands;
    }

    // the floor gives him a blow, sparks fly up
    private void Shock((int X, int Y) feet)
    {
        for (int k = 0; k < 9; k++)
        {
            float way = k * MathF.Tau / 9;
            Motes.Add(feet.X, feet.Y, 3, 1.5f * MathF.Cos(way), MathF.Sin(way), .8f, 18, 3, 0xffffffff, s_light[_color]);
        }
        if (Game.Link.Blinking == 0)
        {
            Game.Link.Damage(8);
        }
    }

    // ---- 2: beams, then knees

    private const int BeamsWarn = 60, BeamsTurn = 132, BeamsPause = 40;

    /// How much of the beams is there: 0 a mark only, 1 they burn.
    private float Burns => Age < BeamsWarn ? 0 : Age < BeamsWarn + BeamsTurn || Age >= BeamsWarn + BeamsTurn + BeamsPause ? 1 : 0;

    private bool IsInABeam((int X, int Y) feet)
    {
        float dx = feet.X - X, dy = feet.Y - 2 - Y;
        for (int k = 0; k < _spokes; k++)
        {
            float way = _turn + k * MathF.Tau / _spokes, c = MathF.Cos(way), s = MathF.Sin(way);
            if (dx * c + dy * s > 16 && Math.Abs(dx * s - dy * c) < 8)
            {
                return true;
            }
        }
        return false;
    }

    private void Beams(Floor floor, (int X, int Y) feet)
    {
        const int back = BeamsWarn + BeamsTurn, on = back + BeamsPause, end = on + BeamsTurn;
        if (Age == back)
        {
            Says(Pick("And... the other way.", "Now backwards."), 92, 60);
            Game.Sound.PlayEffect(SoundEffect.Switch);
        }
        if (Age is BeamsWarn or on)
        {
            Game.Sound.PlayEffect(SoundEffect.EnergyBall);
        }
        // (they start slowly, and go the other way after the pause)
        float runs = Age < BeamsWarn ? 0 : Age < back ? Math.Min(1, (Age - BeamsWarn) / 24f) : Age < on ? 0 : -Math.Min(1, (Age - on) / 24f);
        _turn += _turning * runs;
        if (Burns > 0)
        {
            FightCrew.HurtWhere(floor, this, static (he, at) => he.IsInABeam(at), 8, true);
        }
        if (Age >= end)
        {
            _followed = false;
            _slides = Taken < 7 ? 1 : Taken < 9 ? 2 : 3;
            Says(Pick("Knees, do not fail me.", "Mind the shins."), 92, 70);
            AimAt(feet);
        }
    }

    private void Aim(Floor floor, (int X, int Y) feet, bool more)
    {
        _slides = more ? _slides - 1 : 1;
        _followed = true;
        AimAt(feet);
    }

    // The line of the next slide: through Link. The last one of a row goes to the rim, the others end a good way behind him.
    private void AimAt((int X, int Y) feet)
    {
        Line(feet, _slides > 1 ? 70 : 999, 10);
        Go(Does.Aims);
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    // A line from him through this place, so far behind it, or until so near to the rim.
    private void Line((int X, int Y) feet, float behind, float rim)
    {
        float dx = feet.X - X, dy = Math.Max(feet.Y, 226) - Y, far = MathF.Sqrt(dx * dx + dy * dy);
        for (int tries = 0; ; tries++)
        {
            if (far < 1)
            {
                (dx, dy, far) = (0, 1, 1);
            }
            (_dx, _dy) = (dx / far, dy / far);
            _far = 0;
            while (_far < far + behind && Carries(X + _dx * (_far + rim + 4), Y + _dy * (_far + rim + 4)))
            {
                _far += 4;
            }
            if (_far >= 60 || tries > 0)
            {
                break;
            }
            // (no room there: across the middle of the floor)
            (dx, dy) = (MiddleX - X, MiddleY - Y);
            far = MathF.Sqrt(dx * dx + dy * dy);
        }
        (_endX, _endY) = (X + _dx * _far, Y + _dy * _far);
        _flip = Math.Abs(_dx) > .1f ? _dx < 0 : _flip;
        _met = false;
    }

    private bool Carries(float x, float y) => y > 238 && FightTools.IsFloor(Tower.Now.Here, x, y);

    // along the line; true: he is at its end
    private bool Along(Floor floor, float speed)
    {
        X += _dx * speed;
        Y += _dy * speed;
        _far -= speed;
        if (_far > speed)
        {
            return false;
        }
        (X, Y) = (_endX, _endY);
        return true;
    }

    private void Slides(Floor floor, (int X, int Y) feet)
    {
        if (Every(2) && FightTools.IsFloor(floor, X, Y))
        {
            Motes.Add(X - _dx * 14, Y - _dy * 8, 1, -_dx + .8f * (Dice.NextSingle() - .5f), -_dy * .6f, .5f + Dice.NextSingle(), 18, 3, 0xffc0fcff, 0xff40a0f8);
        }
        if (!Along(floor, Taken < 7 ? 4.8f : 5.4f))
        {
            return;
        }
        if (_slides > 1 || _met)
        {
            Go(Does.Kneels);
            Game.Sound.PlayEffect(SoundEffect.SwordShine);
            if (_met)
            {
                _slides = 1;
                Says(Pick("Ta-daa.", "You were in the choreography."), 74, 80);
            }
            return;
        }
        Go(Does.Totters);
        _bonked = _endY < 262;
        if (Taken >= 7)
        {
            Ring();   // (so sudden a stop shakes it out of him)
        }
        if (_bonked)
        {
            // up here no edge is left to totter on, but a wall
            Says(Pick("Who put a wall here?", "Good wall. Solid."), 92);
            Game.Sound.PlayEffect(SoundEffect.Bonk);
            Sparkle(X, Y - 50, 0xff80f8ff, 10);
            return;
        }
        Says(Pick("Whoa. Whoa. WHOA.", "There used to be more floor.", "This is still the dance."), 92);
        Game.Sound.PlayEffect(SoundEffect.Fall);
    }

    // ---- 3: the dance-off

    private void Show((int X, int Y) feet)
    {
        if (_row.Count == 0)
        {
            Compose(feet, Left > 3 ? 3 : Left > 1 ? 4 : 5);
        }
        _step = -1;
        _wrongAt = -1;
        Go(Does.Shows);
        Says(Left > 3 && _since < 900 ? "Do what I do. You cannot." : Pick("Watch the master.", "Small steps. For small people."), 92, 56);
        Game.Sound.PlayEffect(SoundEffect.HammerPeg);
    }

    // A row of steps, and the square where it begins: all of it on the squares before his stage, not far from Link.
    private void Compose((int X, int Y) feet, int many)
    {
        float least = 9999;
        var best = new List<int>();
        for (int tries = 0; tries < 60; tries++)
        {
            int i = Dice.Next(2, 8), j = Dice.Next(3, 6), i0 = i, j0 = j;
            var row = new List<int>();
            while (row.Count < many)
            {
                int way = Dice.Next(4), n = row.Count, ni = i + s_steps[way].X, nj = j + s_steps[way].Y;
                if (ni is < 2 or > 7 || nj is < 3 or > 5 || n > 0 && row[^1] == (way + 2) % 4 && Dice.Next(4) > 0 || n > 1 && row[^1] == way && row[^2] == way)
                {
                    continue;
                }
                row.Add(way);
                (i, j) = (ni, nj);
            }
            float far = FightTools.Far(MidX(i0), MidY(j0), feet.X, feet.Y) + (row.Distinct().Count() < 3 ? 60 : 0);
            if (far < least)
            {
                (least, best, _startI, _startJ) = (far, row, i0, j0);
            }
        }
        _row.Clear();
        _row.AddRange(best);
    }

    private static float MidX(int i) => Left0 + i * Rim + 16;
    private static float MidY(int j) => Top0 + j * Rim + 16;

    /// So many of the steps are shown already.
    private int Shown => _does == Does.Shows ? Math.Clamp(Age / Beat - 1, 0, _row.Count) : _row.Count;

    private void Shows()
    {
        if (Age % Beat != 0)
        {
            return;
        }
        if (Age / Beat - 1 > _row.Count)
        {
            Go(Does.Watches);
            _limit = 7 * Beat;
            Game.Sound.PlayEffect(SoundEffect.Chime);
        }
        else if (Shown > 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Blip);
        }
    }

    // whose steps count: those of the one who stood on the first square
    private (int X, int Y) Dances(Floor floor, (int X, int Y) feet)
    {
        if (_step < 0)
        {
            _dancer = FightCrew.Who(floor, this, static (he, at) => he.IsWellIn(at) && ((at.X - Left0) / Rim, (at.Y - Top0) / Rim) == (he._startI, he._startJ))?.Number ?? 0;
        }
        if (_dancer == 0 || _dancer > Crew.Count)
        {
            return feet;
        }
        var one = Crew.All[_dancer - 1];
        return Crew.Stands(one) ? FightCrew.FeetOf(floor, one) : (0, 0);   // (he lies there: nobody does the steps, and the song ends)
    }

    // well inside a square, not only over its line
    private bool IsWellIn((int X, int Y) feet) => feet.X >= Left0 && feet.Y >= Top0 && (feet.X - Left0) % Rim is > 4 and < Rim - 4 && (feet.Y - Top0) % Rim is > 4 and < Rim - 4;

    private void Watches(Floor floor, (int X, int Y) feet)
    {
        if (Crew.IsMany)
        {
            feet = Dances(floor, feet);
        }
        // from the second row on he heckles: a bit of glitter for the one who counts
        if (_step >= 0 && Left <= 3 && Age % (2 * Beat) == Beat)
        {
            Throw(feet);
        }
        int i = (feet.X - Left0) / Rim, j = (feet.Y - Top0) / Rim;
        bool inside = IsWellIn(feet);
        if (_step < 0)
        {
            if (inside && (i, j) == (_startI, _startJ))
            {
                (_step, _cellI, _cellJ) = (0, i, j);
                _limit = Age + (2 * _row.Count + 3) * Beat;
                Game.Sound.PlayEffect(SoundEffect.Switch);
                return;
            }
        }
        else if (inside && (i, j) != (_cellI, _cellJ))
        {
            var (sx, sy) = s_steps[_row[_step]];
            if ((i, j) == (_cellI + sx, _cellJ + sy))
            {
                (_cellI, _cellJ) = (i, j);
                Sparkle(MidX(i), MidY(j), s_light[3], 8);
                if (++_step == _row.Count)
                {
                    Rips();
                    return;
                }
                Game.Sound.PlayEffect(SoundEffect.Chime);
            }
            else
            {
                _wrongAt = _step;
                Fails(Pick("HA! Two left boots!", "Was that a step? Are you well?", "My cape dances better."));
                return;
            }
        }
        if (Age > _limit)
        {
            _wrongAt = Math.Max(0, _step);
            Fails(_step < 0 ? "Do not be shy. I never was." : "The song is over, slowpoke.");
        }
    }

    // slow, and seen from the moment it leaves his hand
    private void Throw((int X, int Y) feet)
    {
        float x = X + 14, y = Y - 8, dx = feet.X - x, dy = feet.Y - 4 - y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        Shots.Add([FightTools.Dot(8, s_light[_tick / Beat % 4]), FightTools.Dot(6, 0xffffffff)], x, y, 6, 1.7f * dx / far, 1.7f * dy / far, 0, 150, false);
        Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
    }

    private void Rips()
    {
        Go(Does.Tears);
        Game.Sound.PlayEffect(SoundEffect.Break);
        Game.Sound.PlayEffect(SoundEffect.Crash);
        Tower.Now.Announce(Left > 3 ? "Riiiip." : "Ptoing.");
        for (int k = 0; k < 14; k++)
        {
            float way = Dice.NextSingle() * MathF.Tau;
            Motes.Add(X, Y - 4, 22, 1.7f * MathF.Cos(way), .9f * MathF.Sin(way), 1 + Dice.NextSingle(), 60, 4, k % 2 == 0 ? 0xffe0ccb4 : 0xffb48872, 0xff784640, true);
        }
    }

    private void Fails(string words)
    {
        Go(Does.Laughs);
        Says(words, 92, 80);
        Game.Sound.PlayEffect(SoundEffect.Error);
    }

    private void Twirl(Floor floor, (int X, int Y) feet)
    {
        Line(feet, 66, 20);
        Go(Does.Twirls);
        Game.Sound.PlayEffect(SoundEffect.WingFlap);
    }

    private void Twirls(Floor floor, (int X, int Y) feet)
    {
        if (Age <= Marks)
        {
            return;
        }
        if (Every(10))
        {
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        if (Every(3))
        {
            Motes.Add(X + Dice.Next(-16, 17), Y, 10 + Dice.Next(30), 0, 0, -.2f, 24, 3, 0xffffffff, s_light[Dice.Next(4)]);
        }
        if (!Along(floor, 3.5f))
        {
            return;
        }
        Ring();
        if (--_legs > 0 && !IsAtTheStairs(floor))
        {
            Twirl(floor, feet);
        }
        else
        {
            Glide();
        }
    }

    // his glitter flies off him all round
    private void Ring()
    {
        for (int k = 0; k < 8; k++)
        {
            float way = (k + .5f) * MathF.Tau / 8;
            Shots.Add([FightTools.Dot(7, s_light[k % 4]), FightTools.Dot(5, 0xffffffff)], X, Y - 4, 4, 1.5f * MathF.Cos(way), 1.5f * MathF.Sin(way), 0, 80, false);
        }
        Game.Sound.PlayEffect(SoundEffect.Pop);
    }

    // ---- blows

    protected override void Struck(Floor floor)
    {
        _since = 0;
        Sparkle(X, Y - 30, 0xffffffff, 10);
        if (Hits == 1 && Left > 0 && Dice.Next(3) == 0)
        {
            Says(Pick("Not the chrome!", "Off beat!", "I just polished that."), 92, 60);
        }
    }

    protected override void Clinked(Floor floor)
    {
        base.Clinked(floor);
        var (x, y) = FightTools.Feet(floor);
        Sparkle((X + x) / 2, (Y + y) / 2 - 12, 0xffffffff, 5);
        if (_quiet == 0 && _does is Does.Struts or Does.Bows or Does.Shows)
        {
            _quiet = 300;
            Says(Pick("No touching while I dance.", "Tink. How original.", "Wait for the pose. Everyone does."), 92, 80);
        }
    }

    private void Sparkle(float x, float y, uint color, int many)
    {
        for (int k = 0; k < many; k++)
        {
            float way = k * MathF.Tau / many + Dice.NextSingle();
            Motes.Add(x, y, 4, 1.6f * MathF.Cos(way), 1.1f * MathF.Sin(way), .3f, 20, 3, 0xffffffff, color);
        }
    }

    // ---- his end

    private float _ballX, _ballY, _ballZ, _ballDz;
    private const int Off = 34, Shatters = 88, LastPose = 100, Falls = 140, Encore = 176, Dark = 158, Gone = 252;

    protected override bool Dies(Floor floor)
    {
        _tick++;
        _flash = 0;
        switch (Age)
        {
            case 0:
                for (int k = 0; k < _order.Length; k++)
                {
                    int with = Dice.Next(k + 1);
                    (_order[k], _order[with]) = (_order[with], k);
                }
                Says("One more song!", 92, 50);
                break;
            case Off:
                Game.Sound.PlayEffect(SoundEffect.Pop);
                (_ballX, _ballY, _ballZ, _ballDz) = (X, Y, 66, 1.6f);
                break;
            case Shatters:
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                Sparkle(_ballX, _ballY - 6, 0xffffffff, 16);
                Scatter(floor);
                break;
            case LastPose:
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                break;
            case Falls:
                Game.Sound.PlayEffect(SoundEffect.Crash);
                break;
            case Falls + 8:
                Game.Sound.PlayEffect(SoundEffect.Clank);
                break;
            case Encore:
                Game.Sound.PlayEffect(SoundEffect.SwordShine);
                Says("Encore?", 58, 60);
                break;
        }
        if (Age is > Off and < Shatters)
        {
            // it rolls to the side with more room, in smaller and smaller hops
            _ballX += (X < 256 ? 1 : -1) * 1.35f;
            _ballY += .2f;
            _ballZ += _ballDz;
            _ballDz -= .2f;
            if (_ballZ < 0)
            {
                (_ballZ, _ballDz) = (0, Math.Min(2.2f, -_ballDz * .55f));
                Game.Sound.PlayEffect(SoundEffect.Tink);
            }
        }
        if (Age > Dark && Age < Gone - 12 && Every(12))
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        return Age >= Gone;
    }

    // ---- for the robot of the tests: where somebody who knows the dance would stand now (he needs a moment to see it, too)

    internal (float X, float Y)? Stands(Floor floor, bool fooled = false)
    {
        // fooled: he believes the mouth, takes a wrong step, or does not see it coming
        var (fx, fy) = FightTools.Feet(floor);
        if (fooled && (_does is Does.Aims or Does.Slides or Does.Twirls))
        {
            return (fx, fy);
        }
        switch (_does)
        {
            case Does.Calls when Age > 24:
            {
                int color = fooled ? _word : _color, k = Math.Clamp((fy - Top0) / Rim, 0, Rows - 1) * Columns + Math.Clamp((fx - Left0) / Rim, 0, Columns - 1);
                return _deal[k] == color ? (MidX(k % Columns), MidY(k / Columns)) : Nearest(fx, fy, color);
            }
            case Does.Beams:
            {
                // the middle of the gap he is in, a little before it
                float gap = MathF.Tau / _spokes, way = MathF.Atan2(fy - Y, fx - X);
                float mid = _turn + gap / 2 + MathF.Round((way - _turn - gap / 2) / gap) * gap;
                return (X + 62 * MathF.Cos(mid), Y + 62 * MathF.Sin(mid));
            }
            case Does.Aims or Does.Slides or Does.Twirls when Age > 16 || _does == Does.Slides:
            {
                float along = (fx - X) * _dx + (fy - Y) * _dy, across = (fx - X) * -_dy + (fy - Y) * _dx;
                if (along < -20 || Math.Abs(across) > 42)
                {
                    return (fx, fy);
                }
                float side = across >= 0 ? 1 : -1;
                foreach (float s in new[] { side, -side })
                {
                    float x = X + _dx * along - _dy * s * 48, y = Y + _dy * along + _dx * s * 48;
                    if (y > 228 && FightTools.IsFloor(floor, x - 8, y - 6) && FightTools.IsFloor(floor, x + 8, y + 6))
                    {
                        return (x, y);
                    }
                }
                return (MiddleX, MiddleY);
            }
            case Does.Shows when Age > 24:
            case Does.Watches when _step < 0:
                return (MidX(_startI), MidY(_startJ));
            case Does.Watches:
            {
                var (sx, sy) = s_steps[fooled ? (_row[_step] + 1) % 4 : _row[_step]];
                return (MidX(_cellI + sx), MidY(_cellJ + sy));
            }
            case Does.Struts or Does.Glides or Does.Changes or Does.Bows or Does.Laughs or Does.Kneels or Does.Tears:
                // near enough for what comes, not in his way; and never up in the hall
                return FightTools.Far(fx, fy, _toX, _toY) < 60 || FightTools.Far(fx, fy, X, Y) < 60 || fy < 250
                    ? (fx < X && fx > 150 || fx > 370 ? fx - 40 : fx + 40, Math.Clamp(fy < 250 ? fy + 40 : fy + 8, 250, 420)) : (fx, fy);
            default:
                return null;
        }
    }

    internal string Tells => $"{_does} {Age}, phase {_phase}, {Left} left, at {X:F0},{Y:F0}";
    internal (int Does, int Age) Doing => ((int)_does, Age);
    internal (float X, float Y) At => (X, Y);

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor) => IsOpen ? Shots.Dangers : base.Dangers(floor);
}
