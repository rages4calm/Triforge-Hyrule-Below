using Triforge.Api;

namespace HyruleBelow;

/// The captains of the 5th floors: a strong one on an open platform. He counts whole blows and keeps them in the floor's
/// record, so whoever is thrown down comes back to a wounded captain.
///
/// The edge belongs to both. He may knock Link over it. A blow drives him back a little, and over the edge he does not
/// fall at once: he hangs at the rim. Struck there he goes down for good; left alone he climbs up again, three blows
/// weaker. So there are two ways to win, and the short one is the trick of the first block.
internal sealed class Captain : Part
{
    /// One captain: which floor, who, how many blows in all, how many of them stand there.
    private sealed class Rank
    {
        public int Floor;
        public string Name;
        public SpriteId Id;
        public int Blows { get => Modes.IsHard || Fairer == 0 ? _blows : Fairer; init => _blows = value; }
        private readonly int _blows;
        public int Fairer;      // so many are enough when it is not the hard climb (0: as many)
        public int Count = 1;

        /// Only the edge beats him: blows drive him back farther and take nothing, and each of his hands wants a blow of its own.
        public bool OnlyTheEdge;

        /// He never leaves the ground (he flies, or has no picture for it): blows alone beat him.
        public bool NoEdge;

        /// The state of the engine's own code in which he stands still while he waits (-1: held by the place alone).
        public int Resting = -1;
    }

    /// Who he is: the captain of that floor.
    internal static SpriteId IdOf(int floor) => Array.Find(s_ranks, r => r.Floor == floor)?.Id ?? SpriteId.BallAndChainTrooper;

    private static readonly Rank[] s_ranks =
    [
        new() { Floor = 5, Name = "Iron Ball", Id = SpriteId.BallAndChainTrooper, Blows = 8, Resting = 1 },
        new() { Floor = 15, Name = "Captain of the Archers", Id = SpriteId.BlueArcher, Blows = 9 },
        new() { Floor = 25, Name = "Strong Hinox", Id = SpriteId.Hinox, Blows = 9 },
        new() { Floor = 35, Name = "The Lantern Poes", Id = SpriteId.Poe, Blows = 12, Count = 2, NoEdge = true },
        new() { Floor = 45, Name = "The Hinox of the Edge", Id = SpriteId.Hinox, Blows = 99, OnlyTheEdge = true },
        new() { Floor = 55, Name = "The Two Knights", Id = SpriteId.AssaultSoldier, Blows = 14, Fairer = 10, Count = 2 },
        new() { Floor = 65, Name = "The Thief", Id = SpriteId.RedZazak, Blows = 14 },
        new() { Floor = 75, Name = "The Ice Guard", Id = SpriteId.Pengator, Blows = 14 },
        new() { Floor = 85, Name = "Two You Know", Id = SpriteId.BallAndChainTrooper, Blows = 16, Fairer = 10, Count = 2, Resting = 1 },
    ];

    private enum Doing { Waits, Fights, Hangs, Climbs, Gone }

    private sealed class Body
    {
        public Sprite Foe;
        public Doing Doing;
        public int Age;                 // frames in what he does now
        public float HomeX, HomeY;
        public float PushX, PushY;      // his way back from a blow, pixels a frame
        public int PushFor;
        public int Over;
        public bool Recoils;
        public bool Answers;            // struck: as soon as he stands again he whirls his ball
        public ModImage Picture;        // how he looked when he went over the edge
        public int RimX, RimY;          // the last place that carried him
        public int OutX, OutY;          // from there to where he hangs: -1, 0, 1
        public int BackX, BackY;        // where he will stand again
        public int Hands, Sore;         // how many blows his hold is worth; frames until the next one counts there
        public bool OneHand;
    }

    private const int HangsFor = 120, ClimbsFor = 22, ForTheClimb = 3;
    private const int Whirls = 2;   // the engine's state of the iron-ball soldier: the ball flies around him, then at Link

    private readonly List<Body> _bodies = new();
    private const int Again = 15 * 60;   // he is told how it goes; not more often than this
    private static readonly int[] s_patience = [10, 6, 4, 3];   // so many blows for nothing before (by BossTips.HelpOn)
    private const int LooksOn = 20 * 60;
    private const float SofterOfTwo = .3f, Softer = .6f;    // so much of a blow is left from the 5th block on, but not on the hard climb
    private readonly BlowSigns _signs = new();

    private Rank _rank;
    private int _vain, _told = -Again;
    private int _part;              // towards the next whole blow (several Links)
    private Floor _floor;
    private static readonly PropertyKey<bool> s_mark = new("HyruleBelow.Captain");

    /// Is this one of the captains?
    public static bool Is(Sprite foe) => foe != null && foe.Properties.Get(s_mark);

    /// He is awake and not beaten: for the tune, the bar on the screen.
    public bool IsFighting => _bodies.Exists(b => b.Doing is not (Doing.Waits or Doing.Gone));

    /// His name and how much of him is left, 0 to 1; null: nobody fights.
    public (string Name, float Left)? Bar => IsFighting && !_rank.OnlyTheEdge ? (_rank.Name, 1 - (_floor.Record.Wounds + _part / (float)FightCrew.Costs) / _rank.Blows) : null;

    /// Where he hangs now (room pixels, left upper corner of his body); null: nobody does.
    public (int X, int Y)? RimPlace => _bodies.Find(b => b.Doing == Doing.Hangs) is { } b ? (b.RimX + b.OutX * 15, b.RimY + b.OutY * 15) : null;

    private static Rank RankOf(Floor floor) => floor.Kind == FloorKind.Captain ? Array.Find(s_ranks, r => r.Floor == floor.Like) : null;

    public override void Begin(bool resumed) => Forget();

    public override void End()
    {
        Forget();
        foreach (var rank in s_ranks)
        {
            Game.Sprites[rank.Id].HurtLike = rank.Id;
        }
    }

    private void Forget()
    {
        _bodies.Clear();
        (_vain, _part) = (0, 0);
        _signs.Clear();
        _rank = null;
        _floor = null;
    }

    public override void Plan(Floor floor)
    {
        if (RankOf(floor) != null)
        {
            floor.Plan.Goal = Goal.Captain;
        }
    }

    // ---- he takes his place

    public override void Resume(Floor floor)
    {
        if (RankOf(floor) is { } rank && !floor.Record.Open)
        {
            Game.Sprites[rank.Id].HurtLike = SpriteId.CannonTrooper;
        }
    }

    public override void Ready(Floor floor)
    {
        Forget();
        if (RankOf(floor) is not { } rank || floor.Record.Open)
        {
            return;
        }
        _rank = rank;
        _floor = floor;
        // every weapon counts on him (a fire or an ether that turns him into something else is no end for a captain)
        Game.Sprites[rank.Id].HurtLike = SpriteId.CannonTrooper;
        int still = rank.OnlyTheEdge ? 1 : (rank.Blows - floor.Record.Wounds + rank.Blows / rank.Count - 1) / (rank.Blows / rank.Count);
        for (int k = 0; k < Math.Clamp(still, 1, rank.Count); k++)
        {
            // the middle of the platform; two stand side by side
            int x = 248 + (rank.Count == 1 ? 0 : k == 0 ? -40 : 40);
            var body = new Body { HomeX = x, HomeY = 312 };
            _bodies.Add(body);
            Put(floor, body, x, 312);
        }
    }

    private void Put(Floor floor, Body body, int x, int y)
    {
        body.Foe = Game.Sprites[_rank.Id].Spawn(floor.ToWorldX(x), floor.ToWorldY(y), foe =>
        {
            foe.Properties.Set(s_mark, true);
            foe.Health = 200;
            foe.FallsInPits = false;   // his way over the edge is ours
            foe.IgnoresFloor = _rank.NoEdge;
        });
        if (body.Foe == null)
        {
            Tower.Say($"floor {floor.Number}: no place for {_rank.Name}");
            body.Doing = Doing.Gone;
        }
        else
        {
            body.Foe.Properties.Set(s_mark, true);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (floor == _floor && floor.Like == 5)
        {
            Tower.Announce("Please be nice to our guards.");
        }
    }

    // ---- every frame

    public override void Frame(Floor floor)
    {
        if (_rank == null || floor != _floor)
        {
            return;
        }
        _signs.Draw(floor);
        foreach (var body in _bodies)
        {
            body.Age++;
            switch (body.Doing)
            {
                case Doing.Waits:
                    Wait(floor, body);
                    break;
                case Doing.Fights:
                    Fight(floor, body);
                    break;
                case Doing.Hangs:
                    Hang(floor, body);
                    break;
                case Doing.Climbs:
                    Climb(floor, body);
                    break;
            }
        }
    }

    private void Now(Body body, Doing doing)
    {
        body.Doing = doing;
        body.Age = 0;
        body.Over = 0;
        body.PushFor = 0;
    }

    // he stands in the middle and looks at Link until Link sets foot on the platform
    private void Wait(Floor floor, Body body)
    {
        if (!body.Foe.Exists)
        {
            return;
        }
        if (!floor.Stand((int)body.HomeX, (int)body.HomeY))
        {
            // (a square of the stars that is a hole now)
            (body.HomeX, body.HomeY) = floor.NearestStand((int)body.HomeX, (int)body.HomeY);
        }
        body.Foe.X = floor.ToWorldX((int)body.HomeX);
        body.Foe.Y = floor.ToWorldY((int)body.HomeY);
        body.Foe.Stop();
        if (_rank.Resting >= 0)
        {
            body.Foe.AiState = _rank.Resting;
            body.Foe.Timer = 24;
        }
        // (of two the second looks on at first, but not on the hard climb: until his colleague is beaten, or he is struck, or for so long)
        bool looksOn = !Modes.IsHard && _bodies[0] != body && _bodies[0].Doing != Doing.Gone && !(_bodies[0].Doing == Doing.Fights && _bodies[0].Age > LooksOn);
        if (Crew.Is(f => f.LinkAt.Y > 212, floor) && !looksOn || body.Foe.RecoilTimer > 0)
        {
            foreach (var other in _bodies.Where(b => b == body || Modes.IsHard && b.Doing == Doing.Waits))
            {
                Now(other, Doing.Fights);
            }
            Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
        }
    }

    private void Fight(Floor floor, Body body)
    {
        var foe = body.Foe;
        if (!foe.Exists || !foe.IsAlive)
        {
            return;
        }
        Hurry(foe);
        // the engine throws a foe three steps back; a captain gives way as far as we say, and not only up to the edge
        if (foe.RecoilTimer > 0 && !body.Recoils)
        {
            body.Recoils = true;
            var (x, y) = Straight(foe.RecoilX, foe.RecoilY);
            int far = _rank.OnlyTheEdge ? 25 : 18;
            body.PushFor = 9;
            (body.PushX, body.PushY) = (x * far / 9f, y * far / 9f);
        }
        body.Recoils = foe.RecoilTimer > 0;
        if (body.Answers && !body.Recoils)
        {
            // cut and step back: whoever stays gets the ball
            body.Answers = false;
            foe.AiState = Whirls;
            foe.Timer = 36;
        }
        foe.RecoilX = foe.RecoilY = 0;
        int footX = foe.X - floor.ToWorldX(0), footY = foe.Y - floor.ToWorldY(0);
        if (floor.Stand(footX, footY))
        {
            (body.RimX, body.RimY) = (footX, footY);
        }
        if (body.PushFor > 0)
        {
            body.PushFor--;
            int dx = Whole(body.PushX, body.PushFor), dy = Whole(body.PushY, body.PushFor);
            if (_rank.NoEdge)
            {
                foe.Push(dx, dy, true);
            }
            else if (Shove(floor, foe, dx, dy))
            {
                return;
            }
        }
        if (_rank.NoEdge)
        {
            return;
        }
        body.Over = foe.Z == 0 && Foes.IsOpen(floor, foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 10) ? body.Over + 1 : 0;
        if (body.Over > 1)
        {
            OverTheEdge(floor, body);
        }
    }

    /// A captain is moved, by a blow or by the wind. (The engine takes a hole for a wall to whoever does
    /// not fall in: so for these pixels he does, and what comes then is ours again.) true: over the edge he goes.
    public bool Shove(Floor floor, Sprite foe, int dx, int dy)
    {
        if (_bodies.Find(b => b.Foe == foe) is not { Doing: Doing.Fights } body)
        {
            return false;
        }
        foe.FallsInPits = true;
        foe.Push(dx, dy, true);
        foe.FallsInPits = false;
        if (foe.State is not (SpriteState.Falling or SpriteState.FallingDown))
        {
            return false;
        }
        Game.Memory.Set_sprite_state(foe.Slot, (byte)SpriteState.Active);
        OverTheEdge(floor, body);
        return true;
    }

    /// A blow of his bombs on Link, softened like his own.
    public static int Softened(Floor floor, int full) => floor.Number < 40 && floor.Like < 40 || Modes.IsHard ? full : Math.Max(1, (int)MathF.Round(full * (RankOf(floor)?.Count > 1 ? SofterOfTwo : Softer)));

    /// The bombs a captain throws are no foes: nothing to be had for them.
    public static bool IsHisBomb(Sprite foe, Floor floor) => floor.Kind == FloorKind.Captain && foe.GameType == SpriteId.BombSoldier;

    // is there a hole within so many pixels of him?
    private static bool NearTheEdge(Floor floor, Sprite foe, int far)
    {
        int x = foe.X - floor.ToWorldX(0) + 8, y = foe.Y - floor.ToWorldY(0) + 10;
        return Foes.IsOpen(floor, x - far, y) || Foes.IsOpen(floor, x + far, y) || Foes.IsOpen(floor, x, y - far) || Foes.IsOpen(floor, x, y + far);
    }

    // two and a half pixels a frame are two and three in turns
    private static int Whole(float speed, int turn) => (int)MathF.Floor(speed * (turn + 1)) - (int)MathF.Floor(speed * turn);

    private static (float X, float Y) Straight(int x, int y)
    {
        float far = MathF.Sqrt(x * x + y * y);
        return far < 1 ? (0, 0) : (x / far, y / far);
    }

    // half as fast again as his kind, twice as fast when half of him is gone
    private void Hurry(Sprite foe)
    {
        if (_rank.Id != SpriteId.BallAndChainTrooper || foe.AiState != 0)
        {
            return;
        }
        // (two of them are not in such a hurry, but on the hard climb)
        int speed = _rank.Count > 1 && !Modes.IsHard ? 9 : _floor.Record.Wounds * 2 >= _rank.Blows ? 17 : 12;
        var (x, y) = Straight(foe.VelocityX, foe.VelocityY);
        foe.VelocityX = (int)MathF.Round(x * speed);
        foe.VelocityY = (int)MathF.Round(y * speed);
    }

    // ---- the edge

    private void OverTheEdge(Floor floor, Body body)
    {
        var foe = body.Foe;
        _vain = 0;   // (he has found out)
        int x = foe.X - floor.ToWorldX(0), y = foe.Y - floor.ToWorldY(0);
        body.Picture = foe.Picture(24);
        if ((body.RimX, body.RimY) == (0, 0))
        {
            (body.RimX, body.RimY) = floor.NearestStand(x, y);
        }
        // away from the last place that carried him, straight out
        int dx = x - body.RimX, dy = y - body.RimY;
        (body.OutX, body.OutY) = Math.Abs(dx) >= Math.Abs(dy) ? (Math.Sign(dx), 0) : (0, Math.Sign(dy));
        (body.BackX, body.BackY) = floor.NearestStand(body.RimX - 20 * body.OutX, body.RimY - 20 * body.OutY);
        foe.Remove();
        Now(body, Doing.Hangs);
        body.Hands = _rank.OnlyTheEdge ? 2 : 1;
        body.OneHand = false;
        body.Sore = 0;
        Game.Sound.PlayEffect(SoundEffect.Fall);
        Tower.Say($"floor {floor.Number}: {_rank.Name} hangs at the rim at {body.RimX},{body.RimY}");
    }

    // his place at the rim: outside, and so deep that only his head and his hands are above it
    private void Hang(Floor floor, Body body)
    {
        float deep = 10 * Math.Min(1, body.Age / 8f);
        bool slips = body.Age % 40 is > 26 and < 32;
        int x = body.RimX + body.OutX * 15, y = body.RimY + body.OutY * 15 + (slips ? 2 : 0);
        // his legs kick; and he says so
        int kick = body.Age / 4 % 4 is 0 ? 1 : body.Age / 4 % 4 is 2 ? -1 : 0;
        ShowBelow(body.Picture, x + (body.OutX == 0 ? kick : 0), y + (body.OutX == 0 ? 0 : kick), deep + (slips ? 2 : 0));
        if (body.Age is 12 or 70)
        {
            Tower.Part<Numbers>().Show("HELP!", Numbers.White, floor.ToWorldX(x + 8), floor.ToWorldY(y - 6));
        }
        ShowHands(floor, body);
        body.Sore = Math.Max(0, body.Sore - 1);
        if (body.Sore == 0 && Crew.Is(() => Struck(floor, x, y)))
        {
            if (--body.Hands > 0)
            {
                body.Sore = 16;   // (one blow, one hand)
                body.OneHand = true;
                Game.Sound.PlayEffect(SoundEffect.EnemyHit);
                Tower.Part<Numbers>().Show("OUCH!", Numbers.White, floor.ToWorldX(x + 8), floor.ToWorldY(y - 6));
                return;
            }
            Lose(floor, body, x, y);
            return;
        }
        if (body.Age > HangsFor)
        {
            _floor.Record.Wounds = Math.Min(_floor.Record.Wounds + ForTheClimb, _rank.Blows - 1);
            Now(body, Doing.Climbs);
            Game.Sound.PlayEffect(SoundEffect.Throw);
        }
    }

    // does Link cut at him who hangs there?
    private static bool Struck(Floor floor, int x, int y)
    {
        var m = Game.Memory;
        if (m.button_b_frames is 0 or >= 9 and < 0x80)
        {
            return false;
        }
        var (lx, ly) = floor.LinkAt;
        int dx = x + 8 - (lx + 8), dy = y + 8 - (ly + 16);
        if (m.button_b_frames >= 0x80)
        {
            return dx * dx + dy * dy < 36 * 36;
        }
        // (the sword reaches some 26 pixels before him; 0 up, 2 down, 4 left, 6 right)
        return m.link_direction_facing switch
        {
            0 => dy is < 0 and > -38 && Math.Abs(dx) < 18,
            2 => dy is > 0 and < 38 && Math.Abs(dx) < 18,
            4 => dx is < 0 and > -38 && Math.Abs(dy) < 18,
            _ => dx is > 0 and < 38 && Math.Abs(dy) < 18,
        };
    }

    // over his own head back onto the platform
    private void Climb(Floor floor, Body body)
    {
        float t = Math.Min(1, body.Age / (float)ClimbsFor);
        float x = body.RimX + body.OutX * 15, y = body.RimY + body.OutY * 15;
        x += (body.BackX - x) * t;
        y += (body.BackY - y) * t - 26 * MathF.Sin(t * MathF.PI);
        if (body.Picture is { } picture)
        {
            Game.Graphics.DrawWorldInFront(picture, 0, floor.ToWorldX((int)x) + 8 - picture.Width / 2, floor.ToWorldY((int)y) + 8 - picture.Height / 2, 2);
        }
        if (t >= 1)
        {
            Now(body, Doing.Fights);
            Put(floor, body, body.BackX, body.BackY);
            Game.Sound.PlayEffect(SoundEffect.Land);
            Tower.Part<Numbers>().Show("HA!", Numbers.Gold, floor.ToWorldX(body.BackX + 8), floor.ToWorldY(body.BackY - 8));
        }
    }

    private void ShowBelow(ModImage picture, int x, int y, float deep)
    {
        if (picture != null)
        {
            Tower.View.Things.Add(new(picture.GetPixels(), picture.Width, picture.Height, x + 8 - picture.Width / 2, y + 8 - picture.Height / 2, Math.Max(.6f, deep), 1, (int)deep, 0));
        }
    }

    private static ModImage s_hand;

    // two gloves on the rim
    private static void ShowHands(Floor floor, Body body)
    {
        const uint dark = 0xff181018, skin = 0xff98d0ff;   // 0xAABBGGRR
        s_hand ??= new ModImage(5, 4, [0, dark, dark, dark, 0, dark, skin, skin, skin, dark, dark, skin, skin, skin, dark, 0, dark, dark, dark, 0]);
        int x = body.RimX + 6 + body.OutX * 7 - Math.Sign(body.OutX), y = body.RimY + 6 + body.OutY * 7 - Math.Sign(body.OutY);
        for (int side = -1; side < (body.OneHand ? 0 : 2); side += 2)
        {
            Game.Graphics.DrawWorld(s_hand, 0, floor.ToWorldX(x + (body.OutX == 0 ? side * 6 : 0)), floor.ToWorldY(y + (body.OutX == 0 ? 0 : side * 6)));
        }
    }

    // ---- blows

    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (_rank == null || !Is(foe) || _bodies.Find(b => b.Foe == foe) is not { } body)
        {
            return;
        }
        bool ball = _rank.Id == SpriteId.BallAndChainTrooper;
        if (ball && (body.Answers || foe.AiState == Whirls) && Blows.Of(blow) != Stroke.Bomb)
        {
            // the ball around him turns every blade
            blow.Cancel = true;
            _signs.Nothing(foe.X + 8 - _floor.ToWorldX(0), foe.Y - _floor.ToWorldY(0));
            InVain("While the ball spins round them, no blade gets through. Hit once, step back, wait.");
            return;
        }
        int whole = Blows.Whole(blow);
        body.Answers = ball && whole > 0;
        foe.Health = 200;
        blow.Amount = whole > 0 ? 1 : 0;
        if (Blows.Of(blow) is Stroke.Spin or Stroke.Dash or Stroke.Hammer or Stroke.Bomb)
        {
            body.PushFor += 9;   // the hard ones throw him twice as far
        }
        if (_rank.OnlyTheEdge && whole > 0)
        {
            // he laughs at blades, but not near the edge
            bool edge = NearTheEdge(_floor, foe, 44);
            Game.Sound.PlayEffect(SoundEffect.Clank);
            Tower.Part<Numbers>().Show(edge ? "NO NO NO" : "HA!", edge ? Numbers.White : Numbers.Gold, foe.X + 8, foe.Y - 16);
            InVain("Blows only push this one. Push him over the edge, then strike twice: once for each hand.");
        }
        if (_rank.OnlyTheEdge || whole == 0)
        {
            return;
        }
        _signs.Counted(foe.X + 8 - _floor.ToWorldX(0), foe.Y - _floor.ToWorldY(0), true);   // (the game lets him cry out)
        _vain = 0;
        var record = _floor.Record;
        int before = record.Wounds;
        record.Wounds = Math.Min(_rank.Blows, before + FightCrew.Whole(ref _part, whole));   // (several Links: more blows)
        Blows.Tell(foe, record.Wounds, false);
        Tower.Say($"floor {_floor.Number}: blow {record.Wounds} of {_rank.Blows} on {_rank.Name} ({Blows.Of(blow)})");
        // of two, each has his share
        int share = _rank.Blows / _rank.Count;
        if (record.Wounds >= _rank.Blows || record.Wounds / share > before / share)
        {
            foe.Health = 1;
            blow.Amount = 250;
        }
    }

    // enough blows for nothing: the tower's voice says how it goes
    private void InVain(string how)
    {
        if (++_vain >= s_patience[BossTips.HelpOn(_floor)] && Math.Abs(Tower.Frame - _told) >= Again)
        {
            (_vain, _told) = (0, Tower.Frame);
            Tower.Hint(how);
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (Is(blow.Attacker) && _rank != null)
        {
            // his ball is the heavy blow, his elbow the normal one
            bool heavy = blow.Attacker.GameType != SpriteId.BallAndChainTrooper || blow.Attacker.AiState >= 2;
            blow.Amount = Softened(_floor, Blows.AgainstLink(_floor.Number, heavy));
        }
    }

    // ---- the end of him

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (Is(foe) && _bodies.Find(b => b.Foe == foe) is { } body)
        {
            Now(body, Doing.Gone);
            Won(floor);
        }
    }

    // his hands let go
    private void Lose(Floor floor, Body body, int x, int y)
    {
        Now(body, Doing.Gone);
        Game.Sound.PlayEffect(SoundEffect.Fall);
        Tower.Part<Foes>().ShowFall(body.Picture, floor.Number - 1, x, y, 12);
        Tower.Part<Numbers>().Show("AAAAH", Numbers.White, floor.ToWorldX(x + 8), floor.ToWorldY(y - 6));
        _floor.Record.Wounds = Math.Max(_floor.Record.Wounds, _bodies.Exists(b => b.Doing != Doing.Gone) ? _rank.Blows / _rank.Count : _rank.Blows);
        Tower.Say($"floor {floor.Number}: {_rank.Name} lets go");
        Won(floor);
    }

    private void Won(Floor floor)
    {
        if (_bodies.Exists(b => b.Doing != Doing.Gone))
        {
            // (his heart may lie there, and half of the bar is left: that is no fault of the door)
            const string line = "One down. The colleague is still on duty. The door waits for both.";
            Tower.Hint(line);
            return;
        }
        Tower.Say($"floor {floor.Number}: {_rank.Name} is beaten");
        floor.Record.Wounds = _rank.Blows;
        floor.Record.Open = true;   // (the stairs and the gifts listen to that)
        Tower.SaveSoon();
    }
}
