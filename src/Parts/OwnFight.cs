using Triforge.Api;

namespace HyruleBelow;

/// A boss of our own, from head to foot: drawn by us (OwnArt), moved by us, with rules of his own. The engine only lends a
/// body (Vitreous's: he needs no graphics when he is not drawn) that Link's weapons can hit.
///
/// A fight says what he does in Act (called in every frame in which the game goes on), what he looks like in Paint, when a
/// blow counts (IsOpen) and how he goes (Dies). Everything he remembers is set in Begin.
internal abstract partial class OwnFight : BossFight
{
    protected readonly FightMotes Motes = new();
    protected readonly BossShots Shots = new();
    protected readonly Dice Dice = new();
    protected Boss Boss;
    protected Sprite Body;
    protected float X, Y, Z;              // his foot (room pixels) and how high he is
    protected int Age;                    // frames in what he does now
    protected int Hurt;                   // he was struck so many frames ago (counts down from 24)
    protected int Hits;                   // blows since he opened
    protected int All, Left;              // whole blows in all, and until his end
    protected bool Dying;
    private Action<int, int> _gone;
    private Floor _floor;

    public sealed override SpriteId Id => SpriteId.Vitreous;
    public sealed override int Room => 144;
    public sealed override (int X, int Y, int Subtype)[] Places => [(15, 20, 0)];
    public override bool BreaksTheFloor => false;
    public sealed override bool IsHis(Sprite foe) => foe.GameType == Id;

    // ---- what a fight says of itself

    /// Set everything back; Left is known (he may be wounded already: begin in the right phase).
    protected abstract void Begin(Floor floor);

    /// One frame of the fight. feet: Link's; of several the one's he goes for now, who is Game.Link then (what may meet
    /// anybody asks FightCrew).
    protected abstract void Act(Floor floor, (int X, int Y) feet);

    /// What is seen, also in moments in which nobody can act. (Motes and Shots are drawn after it.)
    protected abstract void Paint(Floor floor);

    /// One frame of his end, Age from 0. True: he is gone.
    protected abstract bool Dies(Floor floor);

    /// Does the sword hurt him now?
    protected abstract bool IsOpen { get; }

    /// So many blows count before he closes himself again.
    protected virtual int MostHits => 3;

    /// Where he can be hit, from his foot: the left upper corner and the size.
    protected virtual (int X, int Y, int Wide, int High) Flesh => (-14, -30, 28, 30);

    /// Does it hurt to walk into him now?
    protected virtual bool Bites => !IsOpen;

    /// A blow has counted; Left is the new number. (Not after the last one.)
    protected virtual void Struck(Floor floor) { }

    /// Link's sword meets him while he is not open. Was it the right thing to do (WasRight)? If not, a clink and a sign say so.
    protected virtual void Clinked(Floor floor) { }

    /// What he begins now may be for another one of several Links. False: it is the second half of what he has shown this one.
    protected virtual bool LooksRound => true;

    /// What he begins now is for somebody who can be told something: not for one whom the computer plays (if there is another).
    protected virtual bool NeedsGuest => false;

    /// Everything is put back (also when Link falls off).
    protected virtual void Leave() { }

    /// The song he fights to, a file of Content/Music without its ending, and where it begins again in seconds. It may change
    /// while he fights: the new one comes in at once.
    public abstract (string File, double Again) Song { get; }

    /// A song whose beat he keeps comes in only when this is true.
    public virtual bool IsOnTheOne => true;

    /// Null: the song goes on as it likes. Else he moves to its beat: the frames he has counted, how many a beat has, and the
    /// whole song.
    public virtual int? Clock => null;
    public virtual int Beats => 1;
    public virtual int SongLasts => int.MaxValue;

    // ---- small tools

    /// Is Link in the hall in front of the stairs? Leave him alone there. (Several: nobody is anywhere else.)
    protected static bool IsAtTheStairs(Floor floor) => FightCrew.AllInTheHall(floor);

    protected bool Every(int frames) => Age % frames == 0;

    /// He says something, in a bubble that goes with him and is over everything. high: the top of his head above his foot.
    protected void Says(string words, int high = 60, int frames = 110)
    {
        if (_firm > 0)
        {
            return;
        }
        (_words, _high, _saysFor) = (words, high, frames);
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
    }

    /// Not 0: when the hearts leave no room over his head he speaks at his left, so far from his middle, instead of
    /// under his feet (for a boss Link stands in front of).
    protected virtual int SpeaksAside => 0;

    /// Over everything in the room, also over what stands in front of Link. x, y: the left upper corner, places of the world.
    protected static void Over(Floor floor, ModImage picture, int x, int y) => Game.Graphics.DrawWorldStanding(picture, 0, x, y, floor.ToWorldY(800));

    /// On the screen itself, at a place of the world: nothing in the world covers it.
    protected static void OnScreen(ModImage picture, int x, int y)
    {
        if (Crew.IsMany)
        {
            Game.Graphics.DrawWorldInFront(picture, 0, x, y, 3);   // (each of them may have a view of his own)
            return;
        }
        Game.Graphics.DrawScreenInFront(picture, x - Game.Camera.X, y - Game.Camera.Y);
    }

    /// The uppermost line of the world that is seen.
    protected static int SeenFrom => Crew.IsMany ? Game.World.View.Y : Game.Camera.Y;

    /// The view keeps this line of the room in its middle as long as Link is not far from it (for a fight whose things lie in the floor
    /// before him); null: it goes with Link.
    protected virtual int? Middle => null;

    /// The view leans from Link towards him, so that his head is not lost behind the hearts or over the picture's edge.
    private (int X, int Y)? Look()
    {
        if (_floor is not { } floor || Tower.Now.Here != floor || Body == null || Crew.IsMany || IsAtTheStairs(floor))   // (several: the picture has to hold them all)
        {
            return null;
        }
        int x = Game.Link.X + 8, y = Game.Link.Y + 12;
        int look = Middle is { } middle ? Math.Clamp(floor.ToWorldY(middle), y - 66, y + 66) : y + Math.Clamp((floor.ToWorldY((int)Y) - 56 - y) / 2, -72, 40);
        return (x + Math.Clamp((floor.ToWorldX((int)X) - x) / 3, -40, 40), look);
    }

    private bool _looks;

    private string _words;
    private int _high, _saysFor;

    private void Speak(Floor floor)
    {
        if (_words == null || Tower.Now.Playing && --_saysFor <= 0)
        {
            _words = null;
            return;
        }
        int x = floor.ToWorldX((int)X), y = floor.ToWorldY((int)(Y - Z)), tall = GeraldArt.Bubble(_words, false).Height;
        bool below = y - _high - 4 - tall - SeenFrom < 56;   // (the hearts would hide it)
        if (below && SpeaksAside > 0)
        {
            var aside = GeraldArt.Bubble(_words, false);
            OnScreen(aside, Machine.KeepIn(x - SpeaksAside - aside.Width, aside.Width), Math.Max(y - _high + 20, SeenFrom + 60));   // (under the magic meter)
            return;
        }
        var bubble = GeraldArt.Bubble(_words, below);
        // (never over his bar at the foot of the picture)
        OnScreen(bubble, Machine.KeepIn(x - bubble.Width / 2, bubble.Width), below ? Math.Min(y + 6, (Crew.IsMany ? Game.World.View.Y + Game.World.View.Height - 42 : Game.Camera.Y + 182) - tall) : y - _high - 4 - tall);
    }

    /// He or what he throws meets Link here (its middle): the engine's own touch, with a push.
    protected void Strike(Floor floor, float x, float y, float halfWide, float halfHigh)
    {
        if (Crew.IsMany)
        {
            StrikeAll(floor, x, y, halfWide, halfHigh);
        }
        else
        {
            StrikeHim(floor, x, y, halfWide, halfHigh);
        }
    }

    private void StrikeAll(Floor floor, float x, float y, float halfWide, float halfHigh) => Crew.Each(_ => StrikeHim(floor, x, y, halfWide, halfHigh));

    /// Only the one who is Game.Link now.
    protected void StrikeHim(Floor floor, float x, float y, float halfWide, float halfHigh)
    {
        if (Game.Link.Blinking == 0 && Body != null && BossArt.Meets(floor, x, y, halfWide, halfHigh))
        {
            BossArt.Strike(Body, floor, x, y);
        }
    }

    /// The nearest place to this one where he has floor under all of his foot.
    protected static (float X, float Y) Carried(Floor floor, float x, float y, int halfWide = 20)
    {
        (x, y) = (Math.Clamp(x, 96 + halfWide, 416 - halfWide), Math.Clamp(y, Math.Abs(x - 256) < 70 ? 270 : 240, 448));
        bool Bears(float px, float py) => FightTools.IsFloor(floor, px - halfWide, py - 6) && FightTools.IsFloor(floor, px + halfWide, py - 6) && FightTools.IsFloor(floor, px - halfWide, py + 6) && FightTools.IsFloor(floor, px + halfWide, py + 6);
        for (int k = 0; k < 60 && !Bears(x, y); k++)
        {
            float dx = 256 - x, dy = 344 - y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            (x, y) = (x + 4 * dx / far, y + 4 * dy / far);
        }
        return (x, y);
    }

    // ---- the same for all of them

    public sealed override void Ready(Floor floor, Boss boss)
    {
        End();
        Body = Game.Actors.Sprites.FirstOrDefault(s => s.Exists && IsHis(s));
        if (Body == null)
        {
            Tower.Say($"floor {floor.Number}: no body for {Name}");
            return;
        }
        foreach (var other in Game.Actors.Sprites.Where(s => s.Exists && s.GameType == SpriteId.VitreousEye).ToArray())
        {
            other.Remove();
        }
        (Boss, _floor) = (boss, floor);
        All = BlowsOn(floor.Number);
        Left = All - floor.Record.Wounds;
        (X, Y) = (256, 330);
        Body.Health = 100;
        Game.Sprites[Id].HurtLike = Bestiary.PlainNumbers;
        Body.SwordClinks = false;
        Body.Invincible = false;
        BeginHelp();
        Begin(floor);
        if (!Game.Camera.HasOwnFollow)   // (another mod's own camera stays as it is)
        {
            Game.Camera.FollowWith(Look, 3);
            _looks = true;
        }
        Body.Behavior = FightTools.Turns(() => Turn(floor));
        Move(floor);
    }

    public sealed override void End()
    {
        Leave();
        if (_looks)
        {
            Game.Camera.FollowWith(null);
            _looks = false;
        }
        Game.Sprites[Id].HurtLike = Id;
        Motes.Clear();
        Shots.Clear();
        (Boss, Body, _gone, _floor) = (null, null, null, null);
        (Age, Hurt, Hits, Z, Dying) = (0, 0, 0, 0, false);
        _words = null;
    }

    private void Turn(Floor floor)
    {
        if (Tower.Now.Here != floor || Body is not { Exists: true })
        {
            return;
        }
        if (Crew.IsMany)
        {
            Crew.As(Boss.Aimed(floor, Age, LooksRound, NeedsGuest), () => Goes(floor));
        }
        else
        {
            Goes(floor);
        }
    }

    private void Goes(Floor floor)
    {
        Hurt = Math.Max(0, Hurt - 1);
        if (Body.Health is > 0 and < 99 && !Dying)
        {
            // (another mod has taken it from him by hand, without a word to anybody: it is a blow like all others)
            Body.Health = 100;
            if (IsOpen && Hits < MostHits && Hurt == 0)
            {
                Hurts(floor, "from outside");
            }
            else
            {
                InVain(floor, X, Y - Z - 16);
            }
        }
        if (Dying)
        {
            Shots.Clear();
            bool gone = Dies(floor);
            Age++;
            Move(floor);
            if (gone && _gone is { } tell)
            {
                _gone = null;
                Body.Remove();
                Body = null;
                tell((int)X, (int)Y);
            }
            return;
        }
        Age++;
        Act(floor, FightTools.Feet(floor));
        if (Body == null)
        {
            return;
        }
        Shots.Move(floor);
        Move(floor);
        Help(floor);
        bool open = IsOpen && Hits < MostHits;
        Body.Untouchable = Body.IgnoresProjectiles = !open;
        var (fx, fy, wide, high) = Flesh;
        if (open)
        {
            Body.CheckHitByLink();
            if (Body == null || Dying)
            {
                return;
            }
            if (Body.PendingDamage > 0)
            {
                // (the game counts it a few frames later: it has met him in time)
                _late = 9;
                _heard = 12;
            }
        }
        else if (_clink == 0 && Hurt == 0 && Body.PendingDamage == 0 && CanBeMet)
        {
            if (FightCrew.WhoCuts(floor, X + fx + wide / 2f, Y - Z + fy + high * .7f, 24 + wide / 2, 10 + wide / 2) is { } cutter)
            {
                _clink = 20;
                MeetsBy(floor, cutter);
            }
            else if (IsMetByOther(floor))
            {
                _clink = 45;
                Meets(floor);
            }
        }
        _clink = Math.Max(0, _clink - 1);
        if (Bites && Hurt == 0 && Z < 16)
        {
            Strike(floor, X, Y - 6, wide / 2f, 8);
        }
    }

    private int _clink;

    private void MeetsBy(Floor floor, LinkPlayer cutter) => Crew.As(cutter, () => Meets(floor));

    private void Move(Floor floor)
    {
        var (fx, fy, wide, high) = Flesh;
        int more = IsOpen && !Dying ? Fair(0, 5) : 0;   // (what looks like a hit is one)
        Body.X = floor.ToWorldX((int)MathF.Round(X) - 8);
        Body.Y = floor.ToWorldY((int)MathF.Round(Y) - 16);
        Body.Z = 0;
        Body.RecoilTimer = 0;
        Body.Body = new Box(8 + fx - more, 16 + fy - (int)Z - more, wide + 2 * more, high + 2 * more);
    }

    public sealed override void Draw(Floor floor)
    {
        if (Body == null)
        {
            Motes.Draw(floor);
            return;
        }
        Paint(floor);
        Shots.Draw(floor);
        Motes.Draw(floor);
        if (!Dying)
        {
            if (Crew.IsMany)
            {
                var (one, age) = Boss.GoesFor;
                FightCrew.Mark(one, age);
                DrawHelpOf(floor, Crew.First);
            }
            else
            {
                DrawHelp(floor);
            }
        }
        Speak(floor);
    }

    private void DrawHelpOf(Floor floor, LinkPlayer one) => Crew.As(one, () => DrawHelp(floor));

    public override int Count(Floor floor, Sprite foe, DamageArgs blow)
    {
        if (Dying || Hits >= MostHits || !IsOpen && _late == 0)
        {
            return 0;
        }
        // (a sword held out or its beam is worth half a cut: only on the hard climb it takes two of them)
        return Modes.IsHard ? Math.Min(1, base.Count(floor, foe, blow)) : Blows.Worth(blow) > 0 ? 1 : 0;
    }

    public override void Missed(Floor floor, Sprite foe, DamageArgs blow)
    {
        if (!Dying && _clink == 0 && !(IsOpen && Hits < MostHits))
        {
            _clink = 20;
            InVain(floor);
        }
    }

    /// A blow that is not Link's own: it counts like one of his.
    protected void Hurts(Floor floor, string how)
    {
        if (Boss.Wound(Body, 1, how))
        {
            return;
        }
        if (Boss.Units == 0)
        {
            Felt(floor);
            return;
        }
        Took(floor, Left - Boss.Units);
    }

    public sealed override void Grazed(Floor floor, Sprite foe, DamageArgs blow)
    {
        base.Grazed(floor, foe, blow);
        Felt(floor);
    }

    // (several Links: a blow, but not a whole one yet)
    private void Felt(Floor floor)
    {
        Hurt = 24;
        Counted(floor);
    }

    public sealed override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        Took(floor, left);
    }

    private void Took(Floor floor, int left)
    {
        Left = left;
        Hits++;
        Hurt = 24;
        Counted(floor);
        Struck(floor);
    }

    public sealed override bool HasFallen => Body is { } body && !Dying && !body.IsAlive && !(body.Exists && body.State == SpriteState.Initializing);

    public sealed override bool Rescue()
    {
        if (!Body.Exists)
        {
            return false;
        }
        // (before he has burst: so the game's heart container never comes)
        Game.Memory.Set_sprite_state(Body.Slot, (byte)SpriteState.Active);
        Body.Health = 100;
        return true;
    }

    public sealed override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        (_gone, Dying, Age, Hurt) = (gone, true, 0, 0);
        Body.Untouchable = Body.IgnoresProjectiles = true;
    }

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        if (Body != null)
        {
            yield return ((int)X - 20, (int)Y - 10);
            yield return ((int)X + 4, (int)Y - 10);
        }
    }

    public override (int X, int Y)? Target(Floor floor) => IsOpen && Hits < MostHits ? ((int)X, (int)Y - 8) : null;

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (!IsOpen)
        {
            yield return ((int)X, (int)Y - 6, 44);
        }
        foreach (var shot in Shots.Dangers)
        {
            yield return shot;
        }
    }
}
