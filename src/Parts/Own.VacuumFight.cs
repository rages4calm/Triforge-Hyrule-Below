using Triforge.Api;

namespace HyruleBelow;

/// The Cleaning Staff: a proud old vacuum cleaner, and Link is dirt.
/// Setting one: it sucks. The cone is marked, then it pulls; who reaches the nozzle takes a ride through the bag. What it
/// cannot digest is the bucket: with that between him and Link it chokes, coughs, and the bag is soft.
/// Setting two: it eats squares of the floor, then blows: Link is pushed, the squares come back as shots. One that is
/// struck flies home and blocks the nozzle. If none is, it is out of breath for a moment, which is worth one blow.
/// Setting MAX: it charges, but it hangs on a cord. Lured to the cord's end it stands there and pulls; a cut at the cord,
/// and the plug is out.
/// How it looks: Own.VacuumFight.Look.cs.
internal sealed partial class VacuumFight : OwnFight
{
    private const int SocketX = 401, SocketY = 352;                     // a square at the rim that he never eats
    private const float Cord = 188;
    private const float SuckReach = 138, BlowReach = 200, Spread = .46f;   // the cone: how far, and its half width per pixel
    private const int Bends = 46;                                       // so long a square cracks before it flies
    private const int Two = 7, Three = 4;                               // so many blows are left when the setting changes

    private enum Does { Rolls, Warns, Sucks, Swallows, Chokes, Coughs, Soft, Rests, Thumps, Changes, Eats, Turns, Blows, Pants, Aims, Charges, Taut, Off, Plugs, Shy }

    private enum Hop { Sits, Hops, Sucked, Inside, Free }

    private sealed class Bunny { public Hop Does; public float X, Y, Z, Dx, Dy, Dz; public int Age, Wait; }

    private sealed class Bucket { public float X, Y, Z, Dx, Dy, Dz; public bool Slides, Eaten; public int Away, Shakes; }

    // a square of the floor on its way: into the nozzle, out at Link, or home again
    private sealed class Square { public ModImage[] Looks; public float X, Y, Z, Dx, Dy; public int Age, Wait; public bool Eaten, Home, Near; }

    private readonly List<Bunny> _bunnies = new();
    private readonly List<Square> _squares = new();
    private readonly List<ModImage[]> _belly = new();                   // the squares he has eaten
    private readonly Bucket _bucket = new();
    private Does _does;
    private int _setting, _next, _turn, _thumps, _runs, _shown, _bulge, _tellAgain;
    private float _way, _nx, _ny, _nz, _toX, _toY, _speed;
    private readonly float[] _dragX = new float[Crew.Most], _dragY = new float[Crew.Most];   // (each Link by himself)
    private int _rider;                                // of several the one in the hose
    private bool _rides, _jammed, _stairs;
    private ModImage[] _stones;

    public override int[] Floors => [30];
    // (when he pulls, he pulls at that too; and once the plug is out)
    public override (string File, double Again) Song => Pulls || Dying ? ("tidy_bag", 1.5) : ("tidy", 0);
    public override string Name => "The Cleaning Staff";
    public override int BlowsOn(int floor) => 12;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 30. Please wipe your feet." : null;

    protected override bool IsOpen => _does is Does.Soft or Does.Pants || _does == Does.Off && Age > 24;
    protected override int MostHits => _does == Does.Pants ? 1 : 3;
    protected override (int X, int Y, int Wide, int High) Flesh => (-27, -44, 54, 44);
    protected override bool Bites => _does is Does.Rolls or Does.Warns or Does.Sucks or Does.Thumps or Does.Aims or Does.Charges or Does.Eats;

    protected override bool LooksRound => _does is not (Does.Sucks or Does.Swallows or Does.Chokes or Does.Coughs or Does.Blows or Does.Charges or Does.Taut);

    private int Setting => Left > Two ? 1 : Left > Three ? 2 : 3;
    private int Side => _nx < X ? -1 : 1;
    private bool Pulls => _does == Does.Sucks;
    private bool Pushes => _does == Does.Blows;

    protected override void Begin(Floor floor)
    {
        _bunnies.Clear();
        _squares.Clear();
        _belly.Clear();
        _puffs.Clear();
        _junk.Clear();
        (_does, _setting, _next, _turn, _thumps, _runs, _shown, _bulge, _tellAgain) = (Does.Rolls, Setting, Fair(100, 150), 0, 0, 0, 0, 0, 0);
        (_rides, _jammed, _speed) = (false, false, 0);
        Array.Clear(_dragX);
        Array.Clear(_dragY);
        (_way, _nx, _ny, _nz) = (MathF.PI / 2, X + 38, Y + 8, 6);
        foreach (var (x, y) in new[] { (150, 300), (190, 420), (352, 300), (330, 424), (240, 400) })
        {
            _bunnies.Add(new Bunny { X = x, Y = y, Wait = 30 + Dice.Next(90) });
        }
        (_bucket.X, _bucket.Y, _bucket.Z, _bucket.Slides, _bucket.Eaten) = (196, 372, 0, false, false);
        _bucket.Away = _setting == 1 ? 0 : -1;                          // (from setting two on there is none)
        _bucket.Shakes = 0;
        // (pale: they have to be seen on the floor they come from)
        _stones = BossArt.Stones(floor).Select(s => s.Recolor(c => c >> 24 == 0 || (c & 0xffffff) == 0x181420 ? c : LandView.Mix(c, 0xffd8f0f8, 130) | 0xff000000)).ToArray();
        LayCord();
    }

    protected override void Leave() => ShowLink();

    private void ShowLink()
    {
        if (_rides)
        {
            Crew.As(_rider < Crew.Count ? Crew.All[_rider] : null, () => Game.Link.IsHidden = false);
            _rides = false;
        }
    }

    private void Do(Does what)
    {
        (_does, Age) = (what, 0);
        if (IsOpen || what == Does.Off)
        {
            Hits = 0;
        }
    }

    // a line, but not one after the other
    private void Mutters(params string[] lines) => Says(lines[_turn++ % lines.Length], 86, 100);

    // ---- his day

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        _stairs = IsAtTheStairs(floor);
        _tellAgain = Math.Max(0, _tellAgain - 1);
        MoveBunnies(floor);
        MoveBucket(floor);
        MoveSquares(floor, feet);
        switch (_does)
        {
            case Does.Rolls: Roll(floor, feet); break;
            case Does.Warns: Warn(feet); break;
            case Does.Sucks: Suck(floor, feet); break;
            case Does.Swallows when Crew.IsMany: SwallowOne(floor); break;
            case Does.Swallows: Swallow(floor); break;
            case Does.Chokes: Choke(floor); break;
            case Does.Coughs: Cough(floor); break;
            case Does.Soft: Wait(Fair(200, 250), Does.Rests); break;
            case Does.Pants: Wait(Fair(96, 120), Does.Rests); break;
            case Does.Rests: Rest(feet); break;
            case Does.Thumps: Thump(floor, feet); break;
            case Does.Changes: Change(); break;
            case Does.Eats: Eat(floor, feet); break;
            case Does.Turns: Turn(feet); break;
            case Does.Blows: Blow(floor, feet); break;
            case Does.Aims: Aim(floor, feet); break;
            case Does.Charges: Charge(floor); break;
            case Does.Taut: Pull(floor, feet); break;
            case Does.Off: PowerOff(); break;
            case Does.Plugs: PlugIn(floor); break;
            case Does.Shy: Shy(); break;
        }
        MoveCord(floor);
    }

    // open, until it is over or he was hit often enough
    private void Wait(int lasts, Does then)
    {
        Hang(3);
        if (Age >= lasts || Hits >= MostHits && Hurt < 4)
        {
            Do(then);
        }
    }

    protected override void Struck(Floor floor)
    {
        Puff(X, Y, 34, 7);
        LetOut(1);
        for (int k = 0; k < 10; k++)
        {
            Motes.Add(X + Dice.Next(-20, 20), Y, 20 + Dice.Next(24), Dice.NextSingle() * 3 - 1.5f, Dice.NextSingle() - .5f, 1 + Dice.NextSingle(), 40, 4, 0xffd0ccd2, 0xffa28e94, true);
        }
        if (Setting != _setting)
        {
            _setting = Setting;
            Do(Does.Changes);
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (_tellAgain == 0 && _does is Does.Rolls or Does.Rests or Does.Thumps)
        {
            _tellAgain = 420;
            Mutters("Cast iron. Do go on.", "That bag is waterproof. And you-proof.", "You are only moving the dust around.");
        }
    }

    // he rolls to a place beside Link, not above or below him (there he would hide him, or be out of the picture himself);
    // then it begins
    private void Roll(Floor floor, (int X, int Y) feet)
    {
        int want = _setting == 3 ? 150 : 110, side = X >= feet.X ? 1 : -1;
        if (feet.X + side * want is < 122 or > 392)
        {
            side = -side;
        }
        float toX = Math.Clamp(feet.X + side * want, 122, 392), toY = feet.Y + 12, far = FightTools.Far(X, Y, toX, toY);
        if (!_stairs && far > 4)
        {
            float speed = _setting == 1 ? .7f : .95f;
            float dx = (toX - X) / far, dy = (toY - Y) / far, awayX = X - feet.X, awayY = Y - feet.Y, near = Math.Max(1, MathF.Sqrt(awayX * awayX + awayY * awayY));
            if (near < 74)
            {
                // round Link, not over him: this is no attack
                float turn = dx * awayY - dy * awayX > 0 ? -1 : 1;
                (dx, dy) = (awayX / near * .5f - turn * awayY / near * .8f, awayY / near * .5f + turn * awayX / near * .8f);
            }
            Go(floor, X + dx * speed, Y + dy * speed);
            if (Every(28))
            {
                Game.Sound.PlayEffect(SoundEffect.Rattle);
            }
        }
        Idle(feet);
        if (Age == 20 && _shown == 0)
        {
            _shown = 1;
            Says(_setting switch { 1 => "Dirt. With a hat.", 2 => "Oh. The stain is back.", _ => "Setting MAX is still on." }, 86);
        }
        if (_stairs)
        {
            Age = Math.Min(Age, 30);
            return;
        }

        if (Age > _next && (far < 36 || Age > _next + 90))
        {
            Do(_setting switch { 1 => Does.Warns, 2 => Does.Eats, _ => Does.Aims });
        }
    }

    private void Go(Floor floor, float x, float y)
    {
        // (the cord holds him wherever he goes)
        float dx = x - SocketX, dy = y - SocketY, far = MathF.Sqrt(dx * dx + dy * dy);
        if (far > Cord - 6)
        {
            (x, y) = (SocketX + dx / far * (Cord - 6), SocketY + dy / far * (Cord - 6));
        }
        (X, Y) = Carried(floor, x, y, 26);
    }

    // ---- setting one

    private void Warn((int X, int Y) feet)
    {
        AimAt(feet, .07f);
        Point(46, 9, .2f);
        if (Age == 2)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
            if (_bucket is { Away: 0, Eaten: false, Z: 0 } && FightTools.Far(X, Y, _bucket.X, _bucket.Y) < 92)
            {
                // not beside him: he knows what it does
                float far = Math.Max(1, FightTools.Far(X, Y, _bucket.X, _bucket.Y));
                (_bucket.Dx, _bucket.Dy) = ((_bucket.X - X) / far * 5.2f, (_bucket.Y - Y) / far * 4.4f);
                Game.Sound.PlayEffect(SoundEffect.Clank);
                Says("Shoo.", 86, 60);
            }
            else if (_turn % 2 == 0)
            {
                Mutters("Into the bag, please.", "You missed a spot. You are the spot.", "This will only take a moment.", "Hats are extra.");
            }
            else
            {
                _turn++;
            }
        }
        if (Age >= Fair(44, 56))
        {
            Do(Does.Sucks);
        }
    }

    private void Suck(Floor floor, (int X, int Y) feet)
    {
        AimAt(feet, .011f);
        Point(46, 9, .3f);
        if (Every(22))
        {
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        Drag(floor, -1);
        if (Age > 8 && (Crew.IsMany ? Crew.Is(GoesIn, floor) : GoesIn(floor)))
        {
            _rides = true;
            Game.Sound.PlayEffect(SoundEffect.Fall);
            Do(Does.Swallows);
            return;
        }
        if (Age >= 190 || _stairs)
        {
            Do(Does.Rests);
        }
    }

    // who gets into the nozzle
    private bool GoesIn(Floor floor)
    {
        var (x, y) = FightTools.Feet(floor);
        if (Game.Link.Blinking != 0 || y < FightCrew.Hall || Game.Link.State != LinkState.Ground || FightTools.Far(_nx, _ny, x, y) >= 17)
        {
            return false;
        }
        _rider = Crew.Now;
        Game.Link.IsHidden = true;
        return true;
    }

    private void SwallowOne(Floor floor)
    {
        if (_rider < Crew.Count && Crew.Stands(Crew.All[_rider]))
        {
            Crew.As(Crew.All[_rider], () => Swallow(floor));
            return;
        }
        ShowLink();       // (something else has taken his last heart in there)
        _bulge = 0;
        Do(Does.Rests);
    }

    // up the hose, once round the bag, and out again: damage only at the end
    private void Swallow(Floor floor)
    {
        Point(46, 9, .3f);
        var link = Game.Link;
        Game.Memory.link_incapacitated_timer = 3;
        (link.VelocityX, link.VelocityY) = (0, 0);
        (link.X, link.Y) = (floor.ToWorldX((int)_nx - 8), floor.ToWorldY((int)_ny - 18));
        _bulge = Age < 30 ? 1 + Age * 100 / 30 : Age > 84 ? 1 + (108 - Age) * 100 / 24 : 0;
        if (Age == 32)
        {
            Game.Sound.PlayEffect(SoundEffect.Lift);
            Mutters("Tastes green.", "Mostly hat.", "Hm. Notes of cave.", "Is that a shield? Ow.");
        }
        if (Age is 44 or 58 or 72)
        {
            Game.Sound.PlayEffect(SoundEffect.Bonk);
        }
        if (Age < 108)
        {
            return;
        }
        _bulge = 0;
        ShowLink();
        Game.Sound.PlayEffect(SoundEffect.Cannon);
        Puff(_nx, _ny, 6, 5);
        // onto floor, away from him
        var (sx, sy) = floor.LinkAt;
        var stand = floor.NearestStand(sx, sy + 8);
        var (vx, vy) = Foes.UpToTheEdge(floor, stand.X, stand.Y, (int)(MathF.Cos(_way) * 38), (int)(MathF.Sin(_way) * 38));
        (link.X, link.Y) = (floor.ToWorldX(stand.X), floor.ToWorldY(stand.Y - 8));
        link.Damage(8);
        Game.Memory.link_incapacitated_timer = 16;
        Game.Memory.link_auxiliary_state = 1;
        (link.VelocityX, link.VelocityY, link.VelocityZ) = (vx, vy, 22);
        _thumps = 2;              // (no blow right after it: that was enough for once)
        Do(Does.Rests);
        Says("Wrong bin.", 86, 80);
    }

    // the bucket (or his own floor) is in the hose
    private void Choke(Floor floor)
    {
        Point(46, 9, .3f);
        _bulge = !_jammed && Age is > 10 and < 44 ? 1 + (Age - 10) * 100 / 34 : 0;
        if (Age == 1)
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
            _bucket.Eaten = !_jammed;
            WasRight(floor, _nx, _ny - _nz - 8);
        }
        if (Age == 20)
        {
            Says(_jammed ? "Hrk. My own floor." : "Hrk.", 92, 60);
        }
        if (Age > 40 && Every(18))
        {
            Game.Sound.PlayEffect(SoundEffect.HeavyPush);
        }
        if (Age >= 96)
        {
            Do(Does.Coughs);
        }
    }

    private void Cough(Floor floor)
    {
        Point(40, 6, .2f);
        if (Age == 16)
        {
            Game.Sound.PlayEffect(SoundEffect.Cannon);
            Puff(_nx, _ny, 8, 6);
            LetOut(1);
            if (_bucket.Eaten)
            {
                // to the other side of the platform, where one can stand behind it
                var (x, y) = Carried(floor, X < 256 ? Dice.Next(330, 370) : Dice.Next(130, 180), Y < 340 ? Dice.Next(370, 420) : Dice.Next(260, 310), 16);
                (_bucket.X, _bucket.Y, _bucket.Z, _bucket.Eaten) = (_nx, _ny, 10, false);
                (_bucket.Dx, _bucket.Dy, _bucket.Dz) = ((x - _nx) / 44, (y - _ny) / 44, 3);
            }
            else
            {
                for (int k = 0; k < 6; k++)
                {
                    Motes.Add(_nx, _ny, 8, Dice.NextSingle() * 4 - 2, Dice.NextSingle() * 2 - 1, 2, 60, 5, 0xffa0a088, 0xff505848, true);
                }
            }
        }
        if (Age >= 34)
        {
            _jammed = false;
            Do(Does.Soft);
            Mutters("I need... a moment.", _setting == 1 ? "That was a bucket." : "That was my floor.", "Do not look at my bag.");
        }
    }

    private void Rest((int X, int Y) feet)
    {
        Idle(feet);
        if (Age < 42)
        {
            return;
        }
        if (_setting != 3 && _thumps < (_setting == 1 ? Fair(2, 1) : 2) && !_stairs)
        {
            Do(Does.Thumps);
            return;
        }
        _thumps = 0;
        _next = 40 + Dice.Next(40);
        Do(Does.Rolls);
    }

    private void Thump(Floor floor, (int X, int Y) feet)
    {
        Slam(floor, feet, Age);
        if (Age >= 66)
        {
            _thumps++;
            Do(Does.Rests);
            Age = _thumps < 2 ? Fair(34, 20) : 12;
        }
    }

    // the frame of a slam he is in: a whole blow, or what he does with his arm while the cord holds him; 0: none
    private int SlamAge => _does == Does.Thumps ? Age : _does == Does.Taut && Age > Fair(16, 50) ? (Age - Fair(16, 50)) % 70 : 0;

    // the nozzle goes up over a place and comes down on it
    private void Slam(Floor floor, (int X, int Y) feet, int age)
    {
        if (age is > 0 and < 12)
        {
            // (it follows him for a moment, then it is decided)
            float far = Math.Max(1, FightTools.Far(X, Y, feet.X, feet.Y)), most = Math.Clamp(far, 44, 98);
            (_toX, _toY) = (X + (feet.X - X) / far * most, Y + (feet.Y - Y) / far * most);
            if (age == 1)
            {
                Game.Sound.PlayEffect(SoundEffect.WingFlap);
            }
        }
        _way = Turned(_way, MathF.PI / 2, .2f);
        if (age < 36)
        {
            Reach(_toX, _toY, 44, .16f);
        }
        else if (age < 41)
        {
            (_nx, _ny) = (_toX, _toY);
            _nz = Math.Max(2, _nz - 11);
        }
        if (age == 41)
        {
            _nz = 2;
            Game.Sound.PlayEffect(SoundEffect.HammerPound);
            Crooked.Heavy("the Cleaning Staff");
            Puff(_toX - 14, _toY, 0, 1);
            Puff(_toX + 14, _toY, 0, 1);
            // pieces of the floor jump off to all sides: more of them with every setting
            int many = Fair(3, 2) + _setting;
            float first = Dice.NextSingle() * MathF.Tau;
            for (int k = 0; k < many; k++)
            {
                float way = first + k * MathF.Tau / many;
                Shots.Add(_stones, _toX + 12 * MathF.Cos(way), _toY + 9 * MathF.Sin(way), 4, 1.5f * MathF.Cos(way), 1.5f * MathF.Sin(way), 1.6f, 66, true);
            }
        }
        if (age is >= 40 and < 46)
        {
            Strike(floor, _toX, _toY - 2, 13, 8);
        }
    }

    // ---- the next setting

    private void Change()
    {
        Hang(8);
        if (Age == 30)
        {
            Says(_setting == 2 ? "Setting two: floors." : "There is no setting three.", 86, 90);
        }
        if (Age == 62)
        {
            Game.Sound.PlayEffect(SoundEffect.Switch);
        }
        if (_setting == 2 && Age == 80 && _bucket.Away == 0)
        {
            // that bucket is not coming back
            float far = Math.Max(1, FightTools.Far(X, Y, _bucket.X, _bucket.Y));
            (_bucket.Dx, _bucket.Dy, _bucket.Dz) = ((_bucket.X - X) / far * 4.4f, (_bucket.Y - Y) / far * 4.4f, 4);
            _bucket.Z = 2;
            _bucket.Away = -2;
            Game.Sound.PlayEffect(SoundEffect.Cannon);
        }
        if (_setting == 3 && Age == 100)
        {
            Says("So I made one.", 86, 80);
            Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
        }
        if (Age >= (_setting == 2 ? 120 : 170))
        {
            _next = 20;
            _belly.Clear();
            _squares.RemoveAll(s => s.Eaten);
            Do(Does.Rolls);
        }
    }

    // ---- setting two

    private void Eat(Floor floor, (int X, int Y) feet)
    {
        const int each = 40, meals = 4;
        if (Age == 1)
        {
            Mutters("This floor is dirty too.", "Mmm. Grout.", "Lift your feet.", "Carpet would be easier.");
        }
        if (Age % each == 6 && Age < each * meals)
        {
            // the first one under Link's feet or near them, the others anywhere
            if (Bite(floor, Age < each || Age > 2 * each && Age < 3 * each ? feet : (Dice.Next(110, 400), Dice.Next(230, 450))) is { } at)
            {
                (_toX, _toY) = (at.X + 16, at.Y + 16);
                Boss.Open(at.X, at.Y, Bends, 620);
                _squares.Add(new Square { Looks = Cutting(floor, at.X, at.Y), X = at.X + 16, Y = at.Y + 16, Wait = Bends, Eaten = true });
            }
        }
        if (Age > 6)
        {
            _way = Turned(_way, MathF.Atan2(_toY - Y + 30, _toX - X), .12f);
        }
        Point(46, 12, .16f);
        if (Every(24))
        {
            Game.Sound.PlayEffect(SoundEffect.Swish);
        }
        if (Age >= each * meals + Bends + 34 && !_squares.Exists(s => s.Eaten))
        {
            Do(Does.Turns);
        }
    }

    // the square nearest to this place that may go: not under him, not where he hides the hole, not the socket's, and never too many
    private (int X, int Y)? Bite(Floor floor, (int X, int Y) near)
    {
        if (floor.Platform is not { } platform || platform.Missing.Count > 8)
        {
            return null;
        }
        (int X, int Y)? best = null;
        float least = 90;
        for (int k = 0; k < 80; k++)
        {
            int x = 96 + k % 10 * 32, y = 208 + k / 10 * 32;
            float far = FightTools.Far(x + 16, y + 16, near.X, near.Y);
            if (far < least && y > 220 && FightTools.Far(x + 16, y + 16, X, Y - 6) > 58 && !(Math.Abs(x + 16 - X) < 48 && y + 16 < Y && y + 32 > Y - 90) && FightTools.Far(x + 16, y + 16, SocketX, SocketY) > 50 && Boss.MayOpen(x, y))
            {
                (least, best) = (far, (x, y));
            }
        }
        return best;
    }

    private void Turn((int X, int Y) feet)
    {
        AimAt(feet, .07f);
        Point(46, 9, .2f);
        if (Age == 2)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordCharged);
            Mutters("And reverse.", "Return to sender.", "Now rinse.");
        }
        if (Age >= 50)
        {
            _shots = 0;
            Do(Does.Blows);
        }
    }

    private int _shots;

    private void Blow(Floor floor, (int X, int Y) feet)
    {
        const int each = 42, first = 24, shots = 5;
        AimAt(feet, .014f);
        Point(Age % each is > 24 and < 30 && Age > 20 ? 40 : 46, 9, .4f);
        if (Every(22))
        {
            Game.Sound.PlayEffect(SoundEffect.BigFlap);
        }
        Drag(floor, 1);
        if (Age >= first && (Age - first) % each == 0 && _shots < shots)
        {
            _shots++;
            var looks = _belly.Count > 0 ? _belly[0] : Cutting(floor, 240, 208);
            if (_belly.Count > 0)
            {
                _belly.RemoveAt(0);
            }
            // (at him, not at where the nozzle looks: else one step to the side is always enough)
            float dx = feet.X - _nx, dy = feet.Y - 4 - _ny, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            float fast = Fair(2.5f, 2);
            _squares.Add(new Square { Looks = looks, X = _nx, Y = _ny, Z = 8, Dx = dx / far * fast, Dy = dy / far * fast });
            Game.Sound.PlayEffect(SoundEffect.Cannon);
            Puff(_nx, _ny, 8, 1);
        }
        if (_stairs)
        {
            Do(Does.Rests);       // (nobody there to blow at: no reason to lose his breath)
        }
        else if (Age >= first + each * shots + 24)
        {
            Do(Does.Pants);
            Mutters("One... moment.", "Bag... empty.", "Who sells... stairs.");
        }
    }

    private void MoveSquares(Floor floor, (int X, int Y) feet)
    {
        foreach (var square in _squares.ToArray())
        {
            if (square.Wait > 0)
            {
                square.Wait--;
                continue;
            }
            square.Age++;
            if (square.Eaten)
            {
                // out of the floor, into the nozzle
                float far = FightTools.Far(square.X, square.Y, _nx, _ny), speed = Math.Min(far, 1.5f + square.Age * .22f);
                (square.X, square.Y) = (square.X + (_nx - square.X) / Math.Max(1, far) * speed, square.Y + (_ny - square.Y) / Math.Max(1, far) * speed);
                square.Z = Math.Min(18, square.Age * 1.6f);
                if (far < 8)
                {
                    _belly.Add(square.Looks);
                    _squares.Remove(square);
                    Game.Sound.PlayEffect(SoundEffect.Lift);
                }
                continue;
            }
            (square.X, square.Y) = (square.X + square.Dx, square.Y + square.Dy);
            if (square.Home)
            {
                if (FightTools.Far(square.X, square.Y, _nx, _ny) < 14)
                {
                    _squares.Clear();
                    _belly.Clear();
                    _jammed = true;
                    Puff(_nx, _ny, 8, 3);
                    Game.Sound.PlayEffect(SoundEffect.Crash);
                    Do(Does.Chokes);
                    return;
                }
                float dx = _nx - square.X, dy = _ny - square.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                (square.Dx, square.Dy) = (dx / far * 4, dy / far * 4);
                if (_does != Does.Blows)
                {
                    _squares.Remove(square);
                    Puff(square.X, square.Y, 8, 1);
                }
                continue;
            }
            square.Near = FightTools.Far(square.X, square.Y, feet.X, feet.Y - 4) < 52;
            if (_does == Does.Blows && FightTools.IsCut(floor, square.X, square.Y - 2, Fair(36, 42), Fair(22, 26)))
            {
                square.Home = true;
                WasRight(floor, square.X, square.Y - 8);
                Game.Sound.PlayEffect(SoundEffect.Clank);
                Game.Sound.PlayEffect(SoundEffect.HammerPeg);
                Puff(square.X, square.Y, 8, 1);
                continue;
            }
            if (FightCrew.Hurt(floor, square.X, square.Y, 6, 5, 8))
            {
                Puff(square.X, square.Y, 8, 2);
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                _squares.Remove(square);
            }
            else if (square.Age > 170)
            {
                _squares.Remove(square);
            }
        }
    }

    // ---- setting MAX

    private void Aim(Floor floor, (int X, int Y) feet)
    {
        Idle(feet);
        if (Age == 1)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
            if (_runs % 2 == 0)
            {
                Mutters("Mind your ankles.", "I do corners now.", "Nobody reads the manual.");
            }
        }
        if (Age < 26)
        {
            // past the place where he stands, as far as there is floor. The cord he forgets.
            float dx = feet.X - X, dy = feet.Y - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            (_toX, _toY) = Carried(floor, X + dx / far * (far + 56), Y + dy / far * (far + 56), 26);
        }
        if (_stairs)
        {
            Do(Does.Rolls);
        }
        else if (Age >= Fair(44, 56))
        {
            _speed = 1;
            _runs++;
            Do(Does.Charges);
        }
    }

    private void Charge(Floor floor)
    {
        _speed = Math.Min(Fair(3.3f, 2.9f), _speed + .16f);
        float dx = _toX - X, dy = _toY - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        float x = X + dx / far * Math.Min(far, _speed), y = Y + dy / far * Math.Min(far, _speed);
        Trail(-dx / far, -dy / far);
        if (Every(9))
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
            Puff(X, Y - 2, 0, 1);
        }
        var (cx, cy) = Carried(floor, x, y, 26);
        bool stopped = FightTools.Far(cx, cy, x, y) > 2 || far <= _speed + 1 || Age > 130;
        if (FightTools.Far(x, y, SocketX, SocketY) >= Cord - 2)
        {
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
            Game.Sound.PlayEffect(SoundEffect.Bonk);
            Crooked.Heavy("the Cleaning Staff, at the end of the cord");
            Do(Does.Taut);
            Mutters("Who is holding me?", "Let go. LET GO.", "This is all the cord I get?");
            return;
        }
        (X, Y) = (cx, cy);
        if (stopped)
        {
            Game.Sound.PlayEffect(SoundEffect.Thud);
            _next = 34;
            Do(Does.Rolls);
        }
    }

    // at the end of his cord, the wheels still turning
    private void Pull(Floor floor, (int X, int Y) feet)
    {
        if (SlamAge > 0)
        {
            Slam(floor, feet, SlamAge);      // (his arm is long enough)
        }
        else
        {
            Hang(20);
        }
        if (Every(16))
        {
            Game.Sound.PlayEffect(SoundEffect.Rattle);
            Puff(X + (X < SocketX ? 20 : -20), Y - 2, 0, 1);
        }
        if (Age > 6 && CordPoints().Any(p => FightTools.IsCut(floor, p.X, p.Y - 3, 34, 16)))
        {
            WasRight(floor);
            Game.Sound.PlayEffect(SoundEffect.Zap);
            Game.Sound.PlayEffect(SoundEffect.LinkDies);
            _spark = 18;
            Unplug();
            Shots.Clear();                   // (what still rolls about must not spoil it)
            Says("I am not ti", 86, 40);
            Do(Does.Off);
            return;
        }
        if (Age >= Fair(170, 230))
        {
            // it gives him back
            (_toX, _toY) = Carried(floor, X + (SocketX - X) * .3f, Y + (SocketY - Y) * .3f, 26);
            (X, Y) = (_toX, _toY);
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
            _next = 50;
            Do(Does.Rolls);
        }
    }

    private void PowerOff()
    {
        _nz = Math.Max(2, _nz - .5f);
        if (Age == 60)
        {
            Tower.Now.Announce("Somebody pulled the plug. Good.");
        }
        if (Age >= Fair(250, 300) || Hits >= MostHits && Hurt < 4)
        {
            Do(Does.Plugs);
        }
    }

    // he carries the plug back himself, and hopes that nobody looks
    private void PlugIn(Floor floor)
    {
        var (sx, sy) = Carried(floor, SocketX - 44, SocketY + 6, 26);
        float dx = sx - X, dy = sy - Y, far = MathF.Sqrt(dx * dx + dy * dy);
        if (Age == 24)
        {
            Says("...", 86, 60);
        }
        if (far > 2 && Age < 240)
        {
            float speed = Math.Min(far, 1.7f);
            (X, Y) = Carried(floor, X + dx / far * speed, Y + dy / far * speed, 26);
            Reach(X + 38, Y + 4, 10, .2f);
            _way = Turned(_way, 0, .1f);
            _plug = (_nx + 10, _ny - _nz);
            return;
        }
        Reach(SocketX - 14, SocketY, 4, .16f);
        _way = Turned(_way, 0, .2f);
        _plug = (_nx + 10, _ny - _nz);
        if (FightTools.Far(_nx, _ny, SocketX - 14, SocketY) < 3 || Age > 330)
        {
            PlugBack();
            _spark = 18;
            Game.Sound.PlayEffect(SoundEffect.Zap);
            Do(Does.Shy);
        }
    }

    private void Shy()
    {
        Hang(8);
        if (Age == 12)
        {
            Mutters("That did not happen.", "A power cut. The whole tower.", "I was cleaning the socket.");
        }
        if (Age >= 84)
        {
            _next = 24;
            Do(Does.Rolls);
        }
    }

    // ---- pull and push

    private bool InCone(float x, float y, float reach, float more = 0)
    {
        float dx = x - _nx, dy = y - _ny, along = dx * MathF.Cos(_way) + dy * MathF.Sin(_way), across = Math.Abs(dx * MathF.Sin(_way) - dy * MathF.Cos(_way));
        return along > -8 && along < reach && across < 13 + more + Math.Max(0, along) * Spread;
    }

    // way -1: to the nozzle. Always slower than Link walks; the pull never takes him over an edge, the push may.
    private void Drag(Floor floor, int way)
    {
        if (Crew.IsMany)
        {
            Crew.Each(DragHim, floor, way);
        }
        else
        {
            DragHim(floor, way);
        }
    }

    private void DragHim(Floor floor, int way)
    {
        int me = Crew.Now;
        var feet = FightTools.Feet(floor);
        float reach = way < 0 ? SuckReach : BlowReach;
        if (feet.Y < FightCrew.Hall || !InCone(feet.X, feet.Y, reach) || Game.Link.Z > 0 || Game.Link.State is not (LinkState.Ground or LinkState.SpinAttacking or LinkState.SpinAttackMotion or LinkState.StopDash))
        {
            _dragX[me] = _dragY[me] = 0;
            return;
        }
        float dx = feet.X - _nx, dy = feet.Y - _ny, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), soft = Math.Min(1, Age / 20f);
        float speed = soft * (way < 0 ? far < 44 ? 1.2f : .5f + .5f * (1 - far / reach) : .82f - .3f * far / reach);
        _dragX[me] += way * dx / far * speed;
        _dragY[me] += way * dy / far * speed;
        int px = (int)_dragX[me], py = (int)_dragY[me];
        (_dragX[me], _dragY[me]) = (_dragX[me] - px, _dragY[me] - py);
        if (way < 0 && !(FightTools.IsFloor(floor, feet.X + 7 * Math.Sign(px) + px, feet.Y) && FightTools.IsFloor(floor, feet.X, feet.Y + 5 * Math.Sign(py) + py)))
        {
            return;
        }
        Game.Memory.drag_player_x = (ushort)(short)px;
        Game.Memory.drag_player_y = (ushort)(short)py;
    }

    // ---- the bucket

    private void MoveBucket(Floor floor)
    {
        var b = _bucket;
        if (b.Eaten || b.Away == -1)
        {
            return;
        }
        if (b.Away > 0)
        {
            // a new one comes from above, as everything does in this tower
            if (--b.Away == 0)
            {
                (b.X, b.Y) = Carried(floor, Dice.Next(180, 330), Dice.Next(320, 400), 18);
                (b.Dx, b.Dy, b.Dz, b.Z) = (0, 0, -1, 190);
            }
            return;
        }
        if (b.Z > 0)
        {
            (b.X, b.Y, b.Z, b.Dz) = (b.X + b.Dx, b.Y + b.Dy, b.Z + b.Dz, b.Dz - .14f);
            if (b.Z > 0)
            {
                return;
            }
            (b.Z, b.Dx, b.Dy, b.Dz) = (0, 0, 0, 0);
            if (b.Away == -2)
            {
                b.Away = -1;
                return;
            }
            Game.Sound.PlayEffect(SoundEffect.Clank);
            Puff(b.X, b.Y, 0, 1);
        }
        if (!FightTools.IsFloor(floor, b.X, b.Y))
        {
            Drop("bucket", b.X, b.Y);
            b.Away = 90;
            return;
        }
        b.Shakes = Math.Max(0, b.Shakes - 1);
        if (Pulls && InCone(b.X, b.Y, SuckReach + 8, 5))
        {
            float dx = _nx - b.X, dy = _ny - b.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            b.Shakes = 6;
            if (Age > 26)
            {
                // (it is always there before Link, who stands behind it)
                float speed = 1.1f + (1 - Math.Min(1, far / SuckReach)) * 1.6f;
                (b.X, b.Y) = (b.X + dx / far * speed, b.Y + dy / far * speed);
                b.Slides = true;
            }
            if (far < 12 && Age > 26)
            {
                Do(Does.Chokes);
            }
            return;
        }
        // struck: it slides away
        if (Math.Abs(b.Dx) + Math.Abs(b.Dy) < .2f && FightCrew.WhoCuts(floor, b.X, b.Y - 6, 28, 16) is { } cutter)
        {
            var (wx, wy) = cutter.Facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
            (b.Dx, b.Dy) = (wx * 2.6f, wy * 2.6f);
            Game.Sound.PlayEffect(SoundEffect.Clank);
        }
        (b.X, b.Y, b.Dx, b.Dy) = (b.X + b.Dx, b.Y + b.Dy, b.Dx * .93f, b.Dy * .93f);
        b.Slides = false;
    }

    // ---- the bunnies: they live here

    private void MoveBunnies(Floor floor)
    {
        foreach (var bunny in _bunnies)
        {
            bunny.Age++;
            switch (bunny.Does)
            {
                case Hop.Inside:
                    break;
                case Hop.Sucked:
                {
                    float dx = _nx - bunny.X, dy = _ny - bunny.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), speed = Math.Min(far, 1 + bunny.Age * .06f);
                    (bunny.X, bunny.Y, bunny.Z) = (bunny.X + dx / far * speed, bunny.Y + dy / far * speed, Math.Min(12, bunny.Z + .5f));
                    if (!Pulls)
                    {
                        (bunny.Does, bunny.Dz) = (Hop.Hops, 0);
                    }
                    else if (far < 9)
                    {
                        bunny.Does = Hop.Inside;
                        Game.Sound.PlayEffect(SoundEffect.Pop);
                    }
                    break;
                }
                case Hop.Sits when Pulls && Age > 20 && InCone(bunny.X, bunny.Y, SuckReach - 20):
                    (bunny.Does, bunny.Age) = (Hop.Sucked, 0);
                    Game.Sound.PlayEffect(SoundEffect.RatSqueak);
                    break;
                case Hop.Sits when bunny.Age > bunny.Wait:
                {
                    // somewhere near, rather away from him, and only onto floor
                    float way = MathF.Atan2(bunny.Y - Y, bunny.X - X) + (Dice.NextSingle() - .5f) * (FightTools.Far(X, Y, bunny.X, bunny.Y) < 80 ? 1.6f : 6.2f);
                    (float x, float y) = (bunny.X + 26 * MathF.Cos(way), bunny.Y + 20 * MathF.Sin(way));
                    bunny.Age = 0;
                    if (y > 226 && FightTools.IsFloor(floor, x - 8, y) && FightTools.IsFloor(floor, x + 8, y) && FightTools.IsFloor(floor, x, y + 6))
                    {
                        (bunny.Does, bunny.Dx, bunny.Dy, bunny.Dz, bunny.Z) = (Hop.Hops, (x - bunny.X) / 24, (y - bunny.Y) / 24, 1.7f, .1f);
                    }
                    break;
                }
                case Hop.Hops or Hop.Free:
                    (bunny.X, bunny.Y, bunny.Z, bunny.Dz) = (bunny.X + bunny.Dx, bunny.Y + bunny.Dy, bunny.Z + bunny.Dz, bunny.Dz - .14f);
                    if (bunny.Z <= 0)
                    {
                        bunny.Z = 0;
                        if (bunny.Does == Hop.Free)
                        {
                            bunny.Dz = 2;
                            break;
                        }
                        (bunny.Does, bunny.Age, bunny.Wait) = (Hop.Sits, 0, 20 + Dice.Next(110));
                    }
                    break;
                case Hop.Sits when bunny.Age % 16 == 0 && !FightTools.IsFloor(floor, bunny.X, bunny.Y):
                    bunny.Does = Hop.Inside;            // (its square went into the bag, and it with it)
                    break;
            }
        }
    }

    // so many bunnies come out of the bag
    private void LetOut(int most)
    {
        foreach (var bunny in _bunnies.Where(b => b.Does == Hop.Inside).Take(most))
        {
            float way = Dice.NextSingle() * MathF.Tau;
            float x = Math.Clamp(X + 58 * MathF.Cos(way), 120, 392), y = Math.Clamp(Y + 40 * MathF.Sin(way), 240, 446);
            (bunny.Does, bunny.X, bunny.Y, bunny.Z) = (Hop.Hops, X, Y, 30);
            (bunny.Dx, bunny.Dy, bunny.Dz) = ((x - X) / 40, (y - Y) / 40, 2);
            Game.Sound.PlayEffect(SoundEffect.RatSqueak);
        }
    }

    // ---- his end: everything comes out

    protected override bool Dies(Floor floor)
    {
        ShowLink();
        int bang = OwnArt.Of("vacuum_body").Lasts("burst");
        MoveBunnies(floor);
        MoveCord(floor);
        if (Age == 0)
        {
            _squares.Clear();
            (_bulge, _jammed) = (0, false);
            Says("I am... full.", 88, bang - 4);
        }
        if (Age < bang)
        {
            Hang(6);
            if (Every(Age < 40 ? 12 : 6))
            {
                Game.Sound.PlayEffect(SoundEffect.HeavyPush);
                Puff(X + (Age % 4 < 2 ? 34 : -34), Y, 30, 1);
            }
            return false;
        }
        if (Age == bang)
        {
            Burst();
        }
        int after = Age - bang;
        if (after is > 0 and < 46 && after % 5 == 0)
        {
            Puff(X + Dice.Next(-70, 70), Y + Dice.Next(-24, 24), Dice.Next(30), 1);
        }
        MoveJunk(floor);
        if (after == 70)
        {
            Says("I am going on my break.", 44, 84);
        }
        if (after == 168)
        {
            Game.Sound.PlayEffect(SoundEffect.Switch);
        }
        if (after == 214)
        {
            Tower.Now.Announce("Wanted: cleaning staff. For the cleaning staff.");
        }
        return after >= 236;
    }

    // ---- for the playing robot

    public override (int X, int Y)? Target(Floor floor)
    {
        if (_does == Does.Taut)
        {
            var p = CordPoints().ElementAt(CordParts - 9);
            return ((int)p.X, (int)p.Y);
        }
        return base.Target(floor);
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (Bites)
        {
            yield return ((int)X, (int)Y - 8, 56);
        }
        if (SlamAge is > 0 and < 46)
        {
            yield return ((int)_toX, (int)_toY, 36);
        }
        foreach (var stone in Shots.Dangers)
        {
            yield return stone;
        }
        foreach (var square in _squares.Where(s => s.Wait > 0))
        {
            yield return ((int)square.X, (int)square.Y, 34);
        }
        foreach (var square in _squares.Where(s => !s.Home && !s.Eaten))
        {
            yield return ((int)(square.X + 8 * square.Dx), (int)(square.Y + 8 * square.Dy), 20);
        }
    }

    // for the lab: where he stands while blows count
    public (int X, int Y)? OpenAt => IsOpen && Hits < MostHits ? ((int)X, (int)Y) : null;

    /// Where somebody stands now who has understood him (his feet, room pixels); strikes: there is something to strike at.
    /// Null: he does what one always does with a boss.
    public (float X, float Y, (float X, float Y)? Strikes)? Wish(Floor floor)
    {
        var (fx, fy) = FightTools.Feet(floor);
        float ux = MathF.Cos(_way), uy = MathF.Sin(_way);
        switch (_does)
        {
            case Does.Rolls or Does.Rests or Does.Warns or Does.Sucks when _setting == 1 && _bucket is { Away: 0, Eaten: false }:
            {
                // behind the bucket, seen from the nozzle
                var (ox, oy) = _does is Does.Warns or Does.Sucks ? (_nx, _ny) : (X, Y);
                float dx = _bucket.X - ox, dy = _bucket.Y - oy, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                return (_bucket.X + dx / far * 34, _bucket.Y + dy / far * 34, null);
            }
            case Does.Sucks:
                return (fx + ux * 30, fy + uy * 30, null);
            case Does.Soft or Does.Pants or Does.Off when IsOpen && Hits < MostHits:
            {
                // beside him, and strike
                int s = fx < X ? -1 : 1;
                bool there = Math.Abs(fy - Y + 6) < 16 && Math.Abs(fx - X) < 49;
                return (X + s * 44, Y - 6, there ? (X, Y - 8) : null);
            }
            case Does.Eats or Does.Thumps:
                return (fx, fy, null);
            case Does.Turns or Does.Blows:
            {
                // against the wind, and the sword at what comes
                var near = _squares.Where(s => !s.Home && !s.Eaten).OrderBy(s => FightTools.Far(s.X, s.Y, fx, fy)).FirstOrDefault();
                (float, float)? strikes = near != null && FightTools.Far(near.X, near.Y, fx, fy - 4) < 40 ? (near.X, near.Y) : null;
                var (x, y) = Carried(floor, _nx + ux * 84, _ny + uy * 84, 20);
                return (x, y, strikes);
            }
            case Does.Rolls or Does.Rests or Does.Shy or Does.Plugs when _setting == 3:
                return (140, 330, null);
            case Does.Aims or Does.Charges:
            {
                // to the side of his way
                float dx = _toX - X, dy = _toY - Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), off = ((fx - X) * dy - (fy - Y) * dx) / far;
                if (_does == Does.Aims && Age < 26 || Math.Abs(off) > 48)
                {
                    return (fx, fy, null);
                }
                int s = off >= 0 ? 1 : -1;
                if (!FightTools.IsFloor(floor, fx + s * dy / far * 44, fy - s * dx / far * 44))
                {
                    s = -s;
                }
                return (fx + s * dy / far * 40, fy - s * dx / far * 40, null);
            }
            default:
                return null;
        }
    }

    /// What he does now, for the log of the tests.
    public string Now => _does.ToString();
}
