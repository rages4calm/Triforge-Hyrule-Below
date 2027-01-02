using Triforge.Api;

namespace HyruleBelow;

/// The foes of a floor. Who stands where: FoePlan. What each kind is good for: Bestiary. What a blow is worth: Blows.
/// Here they are put onto the floor, get their life, fall over edges and land one floor below.
internal sealed class Foes : Part
{
    /// One that stands here: its number in the plan, or the note of one who fell down here.
    private sealed class Living { public Sprite Body; public int Index = -1; public WaitingFoe Fallen; public bool Elite, Greeted; public int Over, Rest, Walled, Odd, Shaken, Aloft; }

    /// One that has not come yet: more than MostAtOnce would crowd the engine's sixteen places.
    private sealed class Coming { public int Kind, X, Y, Index = -1; public WaitingFoe Fallen; public bool Elite; public int Odd; }

    // on their way down
    private sealed class Falling { public int Floor; public float X, Y, Deep, Speed; public uint[] Px; public int Width, Height; }

    /// So many of the sixteen places we take at once: five stay free for shots, bombs, hearts and the fallen.
    private const int MostAtOnce = 11;

    private readonly List<Living> _living = new();
    private readonly Queue<Coming> _coming = new();
    private readonly Queue<Coming> _interns = new();
    private readonly List<Falling> _falling = new();
    private readonly SpriteFrame[] _looks = new SpriteFrame[16];   // by slot: how he looked while he still stood
    private readonly Dice _dice = new();
    private IDisposable _shoves;

    public override void Begin(bool resumed)
    {
        Forget();
        _falling.Clear();
        Bestiary.Begin();
        Blows.Reset();
        _shoves = Game.Events.Player.PushedBack.Subscribe(Shoved);
    }

    public override void End()
    {
        _shoves?.Dispose();
        _shoves = null;
        Bestiary.End();
        Blows.Reset();
        Forget();
        _falling.Clear();
    }

    private void Forget()
    {
        _living.Clear();
        _coming.Clear();
        _interns.Clear();
        _alone = 0;
        Array.Clear(_looks);
    }

    public override void Plan(Floor floor)
    {
        if (floor.Blue is { } built)
        {
            Blueprint.Staff(built, floor.Plan.Foes);
        }
        else if (floor.Kind == FloorKind.Rooms && floor.Storey.Puzzle == Puzzle.None)
        {
            floor.Plan.Foes.AddRange(FoePlan.Make(floor.Storey, floor.Number, Tower.Climb.Seed, Modes.IsHard));
        }
    }

    // ---- onto the floor

    public override void Ready(Floor floor)
    {
        Forget();
        foreach (var foe in floor.Record.Waiting)
        {
            _coming.Enqueue(new Coming { Kind = foe.Kind, X = foe.X, Y = foe.Y, Fallen = foe });
        }
        for (int i = 0; i < floor.Plan.Foes.Count; i++)
        {
            var foe = floor.Plan.Foes[i];
            if ((floor.Record.Beaten >> i & 1) == 0)
            {
                _coming.Enqueue(new Coming { Kind = foe.Kind, X = foe.X, Y = foe.Y, Index = i, Elite = foe.Elite, Odd = foe.Odd });
            }
        }
        while (_coming.Count > 0 && _living.Count < MostAtOnce)
        {
            Put(floor, _coming.Dequeue());
        }
    }

    private void Put(Floor floor, Coming foe)
    {
        var kind = Bestiary.Of(foe.Kind);
        var living = new Living { Index = foe.Index, Fallen = foe.Fallen, Elite = foe.Elite, Odd = foe.Odd };
        living.Body = Game.Sprites[(SpriteId)foe.Kind].Spawn(floor.ToWorldX(foe.X), floor.ToWorldY(foe.Y), body =>
        {
            living.Body = body;
            Bestiary.Prepare(body);
            if (kind is { Blows: > 0 })
            {
                Blows.Give(body, foe.Odd == OddOnes.Intern ? 1 : kind.Blows * (foe.Elite ? 2 : 1), floor.Number, OddOnes.Of(foe.Odd)?.Life ?? 1);
            }
        });
        if (living.Body == null)
        {
            Tower.Say($"floor {floor.Number}: no place for {kind?.Name ?? foe.Kind.ToString("X2")}");
            return;
        }
        OddOnes.Give(living.Body, foe.Odd);
        if (foe.Odd == OddOnes.Intern)
        {
            var box = living.Body.HitBox;
            Tower.Say($"floor {floor.Number}: an intern comes, at {living.Body.X}, {living.Body.Y}, body {box.X}, {box.Y}, {box.Width}x{box.Height}");
        }
        _living.Add(living);
    }

    /// One more may come here (the tower's hand sends them; nobody has to beat them).
    internal bool HasRoom => _living.Count < MostAtOnce - 3 && _coming.Count == 0;

    /// One of this kind stands here from now on: no goal waits for it, and it does not come back at the next visit.
    internal void Send(Floor floor, int kind, int x, int y) => Put(floor, new Coming { Kind = kind, X = x, Y = y });

    /// The odd one of this floor, for the tests.
    public Sprite OddOne => _living.Find(l => l.Odd > 0)?.Body;

    /// Everybody who can be beaten is beaten (what opens the stairs of such a floor).
    public bool AllBeaten(Floor floor)
    {
        for (int i = 0; i < floor.Plan.Foes.Count; i++)
        {
            if ((floor.Record.Beaten >> i & 1) == 0 && Bestiary.Of(floor.Plan.Foes[i].Kind) is { Blows: > 0 })
            {
                return false;
            }
        }
        return true;
    }

    /// The strong one of a floor: twice the life, a heavy hand, three times the experience.
    public bool IsElite(Sprite foe) => foe != null && _living.Exists(l => l.Elite && l.Body == foe);

    private bool IsOdd(Sprite foe) => _living.Exists(l => l.Odd is > 0 and not OddOnes.Intern && l.Body == foe);

    /// One of this floor's own foes. (The game also calls an arrow, a soldier's bomb or a split-off piece a foe that dies.)
    public bool IsOurs(Sprite foe) => foe != null && _living.Exists(l => l.Body == foe);

    /// Which of the floor's planned foes this is; -1: none of them.
    public int IndexOf(Sprite foe) => foe == null ? -1 : _living.Find(l => l.Body == foe)?.Index ?? -1;

    /// What he gets for this one: nothing for arrows, bombs and pieces.
    public int ExperienceFor(Sprite foe)
    {
        if (Captain.Is(foe))
        {
            return 30;
        }
        if (foe.Kind == ActorKind.Boss)
        {
            return 60;
        }
        return IsOurs(foe) ? (Bestiary.Of(foe.GameType)?.Experience ?? 1) * (IsElite(foe) ? 3 : IsOdd(foe) ? 2 : 1) : 0;
    }

    // ---- every frame

    public override void Frame(Floor floor)
    {
        for (int i = _living.Count - 1; i >= 0; i--)
        {
            var foe = _living[i];
            if (!foe.Body.Exists)
            {
                _living.RemoveAt(i);
                continue;
            }
            OverAHole(floor, foe);
            Restless(floor, foe);
            InAWall(floor, foe);
            if (foe.Odd > 0 && !foe.Greeted && Crew.NearestAt(foe.Body.X, foe.Body.Y) is var near && Math.Abs(foe.Body.X - near.X) < 100 && Math.Abs(foe.Body.Y - near.Y) < 80)
            {
                foe.Greeted = true;
                Tower.Part<OddOnes>().Greets(foe.Body, OddOnes.Of(foe.Odd), floor);
            }
        }
        while (_interns.Count > 0)
        {
            Put(floor, _interns.Dequeue());
        }
        Hidden(floor);
        if (_coming.Count > 0 && _living.Count < MostAtOnce - 2)
        {
            // not before his nose
            var next = _coming.Peek();
            var (x, y) = floor.NearestLink(next.X, next.Y);
            if (Math.Abs(next.X - x) + Math.Abs(next.Y - y) > 90)
            {
                Put(floor, _coming.Dequeue());
            }
            else
            {
                _coming.Enqueue(_coming.Dequeue());
            }
        }
        if (Tower.Frame % 3 == 0)
        {
            Remember();
        }
    }

    // The engine lets one fall that is being pushed. One that has hopped out over the air by itself, or whose square has
    // broken away under it, would stay standing there.
    private static void OverAHole(Floor floor, Living foe)
    {
        var body = foe.Body;
        if (foe.Odd == OddOnes.Pilot && body.State == SpriteState.Active && IsOpen(floor, body.X - floor.ToWorldX(0) + 8, body.Y - floor.ToWorldY(0) + 10))
        {
            if (++foe.Aloft > 240)   // (out of reach the stairs might wait for him for ever: he is out of fuel)
            {
                body.Traits.Clear();
                body.Z = 0;
                Drop(body);
            }
            return;
        }
        if (body.Slot > 15 || body.State is not (SpriteState.Active or SpriteState.Stunned) || Bestiary.Of(body.GameType) is not { CanFall: true })
        {
            return;
        }
        if (body.Z > 0 || !IsOpen(floor, body.X - floor.ToWorldX(0) + 8, body.Y - floor.ToWorldY(0) + 10))
        {
            foe.Over = 0;
            return;
        }
        if (++foe.Over > 2)
        {
            Drop(body);
        }
    }

    // A bat rests in the air until he comes near. Over a hole no sword would ever reach it, and the stairs would stay shut:
    // after three seconds there it gets up again, towards him.
    private static void Restless(Floor floor, Living foe)
    {
        var body = foe.Body;
        if (body.GameType != SpriteId.Keese || body.State != SpriteState.Active || body.AiState != 0
            || floor.StandTile(body.X - floor.ToWorldX(0) + 4 >> 3, body.Y - floor.ToWorldY(0) + 6 >> 3))
        {
            foe.Rest = 0;
            return;
        }
        if (++foe.Rest < 180)
        {
            return;
        }
        foe.Rest = 0;
        var m = Game.Memory;
        // (the game's own sixteen ways, from up round to the right)
        var (lx, ly) = Crew.NearestAt(body.X, body.Y);
        double way = Math.Atan2(lx - body.X, body.Y - ly - 8);
        m.Set_sprite_A(body.Slot, (byte)((int)Math.Round(way * 8 / Math.PI) & 15));
        m.Set_sprite_B(body.Slot, 64);
        m.Set_sprite_ai_state(body.Slot, 1);
        m.Set_sprite_delay_main(body.Slot, 64);
    }

    private int _alone;

    // A Zol waits unseen until he steps right onto it, a Geldman until he comes near. A floor whose
    // stairs wait for the last foe then looks empty and stays shut. So they come when he is near; and once only such ones
    // are left, they come to him, one after the other.
    private void Hidden(Floor floor)
    {
        const int near = 40, wait = 120;
        var left = _living.Where(l => l.Body.State is SpriteState.Active or SpriteState.Stunned && Bestiary.Of(l.Body.GameType) is { Blows: > 0 }).ToList();
        var unseen = left.Where(l => IsUnseen(l.Body)).ToList();
        _alone = unseen.Count > 0 && unseen.Count == left.Count && _coming.Count == 0 && floor.Plan.Goal == Goal.Foes ? _alone + 1 : 0;
        var (x, y) = floor.LinkAt;
        if (unseen.Count == 0)
        {
            return;
        }
        if (Crew.IsMany)
        {
            // (the one any of them is nearest to, and him it goes for)
            var one = unseen.MinBy(l => Crew.Nearest(l.Body.X, l.Body.Y).DistanceTo(l.Body.X, l.Body.Y)).Body;
            (x, y) = floor.NearestLink(one.X - floor.ToWorldX(0), one.Y - floor.ToWorldY(0));
        }
        var body = unseen.OrderBy(l => Far(l.Body)).First().Body;
        bool close = Far(body) <= near;
        if (!close && _alone < wait)
        {
            return;
        }
        if (body.GameType == SpriteId.Geldman)
        {
            if (!close)
            {
                var (gx, gy) = floor.NearestStand(x + (x < 256 ? 32 : -32), y);   // (from there he comes by himself)
                (body.X, body.Y) = (floor.ToWorldX(gx), floor.ToWorldY(gy));
            }
            return;
        }
        // as the game does it when he steps onto one: it comes up right where he stands, after two seconds
        var (bx, by) = floor.NearestStand(x, y);
        (body.X, body.Y) = (floor.ToWorldX(bx), floor.ToWorldY(by));
        var m = Game.Memory;
        int k = body.Slot;
        m.Set_sprite_ai_state(k, 1);
        m.Set_sprite_delay_main(k, 127);
        m.Set_sprite_delay_aux4(k, 48);
        m.Set_sprite_flags2(k, (byte)(m.Get_sprite_flags2(k) & 0x7f));
        m.Set_sprite_ignore_projectile(k, 0);

        int Far(Sprite foe) => Math.Max(Math.Abs(foe.X - floor.ToWorldX(x)), Math.Abs(foe.Y - floor.ToWorldY(y + 8)));
    }

    private static bool IsUnseen(Sprite foe) => foe.GameType == SpriteId.Geldman ? foe.AiState == 1 : foe.GameType == SpriteId.Blob && foe.AiState == 0;

    // One that jumped into a wall (a Stalfos leaps back from the sword) can be stuck there out of reach: after two seconds it
    // stands on the next bit of floor again.
    private static void InAWall(Floor floor, Living foe)
    {
        var body = foe.Body;
        int x = body.X - floor.ToWorldX(0), y = body.Y - floor.ToWorldY(0);
        if (body.State != SpriteState.Active || Bestiary.Of(body.GameType) is not { CanFall: true } || floor.Storey.At(x + 8 >> 3, y + 10 >> 3) != Storey.Wall)
        {
            foe.Walled = 0;
            return;
        }
        if (++foe.Walled < 120)
        {
            return;
        }
        foe.Walled = 0;
        var (tx, ty) = Enumerable.Range(0, 25 * 25).Select(k => (X: x / 8 + k % 25 - 12, Y: y / 8 + k / 25 - 12)).Where(t => floor.StandTile(t.X, t.Y))
            .OrderBy(t => Math.Abs(t.X * 8 - x) + Math.Abs(t.Y * 8 - y)).FirstOrDefault((-1, -1));
        if (tx >= 0)
        {
            body.X = floor.ToWorldX(tx * 8);
            body.Y = floor.ToWorldY(ty * 8 - 2);
        }
    }

    /// Lets a foe go down where it is: the engine's own state for it (Tower tells everybody).
    public static void Drop(Sprite body)
    {
        Game.Memory.Set_sprite_state(body.Slot, (byte)SpriteState.FallingDown);
        Game.Memory.Set_sprite_delay_main(body.Slot, 95);
    }

    /// Nothing carries here: a hole or the open air (room pixels).
    public static bool IsOpen(Floor floor, int x, int y) => floor.Storey.At(x >> 3, y >> 3) is Storey.Air or Storey.Pit && !Ferry.Carries(x, y);

    // how each one looks, for the way down
    private void Remember()
    {
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind == ActorKind.Enemy && foe.ModType == null && !foe.IsLookout && foe.State is SpriteState.Active or SpriteState.Stunned && foe.Slot < 16)
            {
                _looks[foe.Slot] = LookOf(foe) ?? _looks[foe.Slot];
            }
        }
    }

    /// The picture a foe shows now; null: none.
    public static SpriteFrame LookOf(Sprite foe)
    {
        try
        {
            return Game.Sprites[foe.GameType].Pictures.Frame(foe.Frame, (int)Game.Memory.Get_sprite_D(foe.Slot));
        }
        catch (Exception)
        {
            return null;   // (a kind without pictures of its own)
        }
    }

    // ---- blows

    public override void Hit(Sprite foe, DamageArgs blow)
    {
        if (foe.Kind != ActorKind.Enemy || foe.ModType != null || Captain.Is(foe) || Bestiary.Of(foe.GameType) is { Role: FoeRole.Trap })
        {
            return;
        }
        if (Tower.Part<LightsOut>().Hides(foe))
        {
            blow.Cancel = true;   // (out of the light it is not there)
            return;
        }
        Blows.Land(foe, blow, Tower.Here.Number, Blows.AttackOf(Tower.Climb.Level, Game.Memory.link_sword_type), _dice.Next(100));
        if (!blow.Cancel && _living.Find(l => l.Body == foe) is { Odd: OddOnes.Purse, Shaken: < 8 } purse)
        {
            purse.Shaken++;
            Tower.Part<Loot>().Coins(foe.X, foe.Y, 2);
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (blow.Amount > 0 && blow.Status == null)   // (an effect that hurts for a while has its own small measure)
        {
            blow.Amount = Tower.Part<LastFight>().Softened(Blows.AgainstLink(Tower.Here.Number, Blows.IsHeavy(blow.Attacker, IsElite(blow.Attacker))));
            if (Tower.Here.Kind == FloorKind.Captain)
            {
                blow.Amount = Captain.Softened(Tower.Here, blow.Amount);   // (his arrows and bombs; his own touch: Captain.Hurt)
            }
        }
    }

    // Small ones never knock him over an edge: they push him as far as it, no further.
    private void Shoved(PushBackArgs push)
    {
        if (Tower.Here is not { } floor || push.Sprite is { } by && (by.Kind == ActorKind.Boss || Captain.Is(by)))
        {
            return;
        }
        var (x, y) = floor.LinkAt;
        (push.VelocityX, push.VelocityY) = UpToTheEdge(floor, x, y + 8, push.VelocityX, push.VelocityY);
    }

    /// A push that ends before the next edge. x, y: his feet's box in room pixels; the speeds are the engine's (sixteenths
    /// of a pixel a frame, for at most 19 frames).
    public static (int X, int Y) UpToTheEdge(Floor floor, int x, int y, int speedX, int speedY)
    {
        const int frames = 20;
        float px = x, py = y, dx = speedX / 16f, dy = speedY / 16f;
        for (int t = 1; t <= frames; t++)
        {
            if (Blocked(px + dx, py))
            {
                dx = 0;
            }
            if (Blocked(px, py + dy))
            {
                dy = 0;
            }
            px += dx;
            py += dy;
            if (!floor.Stand((int)px, (int)py))
            {
                return (speedX * (t - 1) / (frames + 4), speedY * (t - 1) / (frames + 4));
            }
        }
        return (speedX, speedY);

        // a wall, a pot, a torch: it stops him anyway
        bool Blocked(float toX, float toY)
        {
            int tx = (int)toX, ty = (int)toY;
            return !floor.Stand(tx, ty) && !IsOpen(floor, tx, ty) && !IsOpen(floor, tx + 15, ty) && !IsOpen(floor, tx, ty + 15) && !IsOpen(floor, tx + 15, ty + 15);
        }
    }

    // ---- the end of one

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        var living = _living.Find(l => l.Body == foe);
        if (living != null)
        {
            if (living.Index >= 0)
            {
                floor.Record.Beaten |= 1UL << living.Index;
            }
            if (living.Fallen != null)
            {
                floor.Record.Waiting.Remove(living.Fallen);
            }
            if (OddOnes.Of(living.Odd) is { } odd && living.Odd != OddOnes.Intern)
            {
                Goodbye(foe, odd, floor, pushed);
            }
        }
        if (pushed && living != null)
        {
            Land(foe, floor);
        }
    }

    private void Goodbye(Sprite foe, OddOnes.Odd odd, Floor floor, bool pushed)
    {
        Tower.Part<OddOnes>().SaysGoodbye(foe, odd, floor);
        Tower.Say($"floor {floor.Number}: {odd.Title} is beaten");
        if (pushed)
        {
            return;
        }
        if (odd.Id != OddOnes.Manager)
        {
            Tower.Part<Loot>().Coins(foe.X, foe.Y, 4);
            return;
        }
        // he has people for that
        for (int k = -1; k <= 1; k++)
        {
            var (x, y) = floor.NearestStand(foe.X - floor.ToWorldX(0) + k * 24, foe.Y - floor.ToWorldY(0) - 8);
            _interns.Enqueue(new Coming { Kind = (int)foe.GameType, X = x, Y = y, Odd = OddOnes.Intern });
        }
    }

    // what falls, lands: he is seen going down, and stands on the floor below when Link comes there
    private void Land(Sprite foe, Floor floor)
    {
        if (floor.Number < 1)
        {
            return;
        }
        var below = Tower[floor.Number - 1];
        int x = foe.X - floor.ToWorldX(0), y = foe.Y - floor.ToWorldY(0);
        // (not onto a rest place, not where a captain or a boss waits, and not a crowd)
        if (below.Kind == FloorKind.Rooms && below.Record.Waiting.Count < 4 && floor.Storey.Again == null)   // (where the bell brings everybody back, he comes back too)
        {
            var (sx, sy) = below.NearestStand(x + floor.OffX - below.OffX, y + floor.OffY - below.OffY);
            below.Record.Waiting.Add(new WaitingFoe { Kind = (int)foe.GameType, X = sx, Y = sy });
        }
        ShowFall(foe, below.Number, x, y);
        foe.Remove();
    }

    /// The same with any picture, its middle at x + 8, y + 8, already so deep.
    public void ShowFall(ModImage picture, int to, int x, int y, float deep)
    {
        if (picture != null)
        {
            _falling.Add(new Falling { Floor = to, X = x + 8 - picture.Width / 2, Y = y + 8 - picture.Height / 2, Deep = deep, Speed = 1, Px = picture.GetPixels(), Width = picture.Width, Height = picture.Height });
        }
    }

    /// Shows a foe on its way down to that floor; x, y: where it left this one, in room pixels.
    public void ShowFall(Sprite foe, int to, int x, int y)
    {
        if (foe.Slot is >= 0 and < 16 && (_looks[foe.Slot] ?? LookOf(foe)) is { } look)
        {
            _falling.Add(new Falling { Floor = to, X = x - look.OriginX, Y = y - look.OriginY, Deep = 2, Speed = 1, Px = look.Image.GetPixels(), Width = look.Image.Width, Height = look.Image.Height });
        }
    }

    public override void Always()
    {
        Blows.Watch();
        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            var foe = _falling[i];
            foe.Deep = Math.Min(Tower.View.Step, foe.Deep + foe.Speed);
            foe.Speed += .13f;
            if (Tower.Here is { } here && foe.Floor == here.Number - 1)
            {
                int dark = (int)(112 * Math.Min(1, foe.Deep / Tower.View.Step));
                Tower.View.Things.Add(new(foe.Px, foe.Width, foe.Height, foe.X, foe.Y, foe.Deep, 1, dark, LandView.Rgb(16, 20, 40)));
            }
            else if (Tower.Here != null)
            {
                _falling.RemoveAt(i);   // (he has gone down to him, or away)
            }
        }
        if (Tower.Here != null && !Tower.Riding)
        {
            foreach (var foe in _living)
            {
                if (foe.Odd > 0 && foe.Body is { Exists: true, IsAlive: true } odd)
                {
                    Tower.Part<OddOnes>().Tag(odd, OddOnes.Of(foe.Odd));
                }
                if (foe.Elite && foe.Body is { Exists: true, IsAlive: true } body)
                {
                    Game.Graphics.DrawWorldInFront(Crown(), 0, body.X + 4, body.Y - body.Z - 9, 3);
                }
            }
        }
    }

    // ---- the sign of a strong one: a small gold crown

    private static ModImage s_crown;

    private static ModImage Crown()
    {
        if (s_crown != null)
        {
            return s_crown;
        }
        const uint dark = 0xff103868, gold = 0xff30b8f8, light = 0xffa0f0ff, red = 0xff3838e0;   // 0xAABBGGRR
        string[] rows =
        [
            ".#..#..#.",
            "#o##o##o#",
            "#ooooooo#",
            "#oxooxoo#",
            "#########",
        ];
        var px = new uint[9 * rows.Length];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = rows[i / 9][i % 9] switch { '#' => dark, 'o' => i / 9 == 1 ? light : gold, 'x' => red, _ => 0 };
        }
        return s_crown = new ModImage(9, rows.Length, px);
    }
}
