using Triforge.Api;

namespace HyruleBelow;

/// A boss of our own, from head to foot: drawn by us (OwnArt), moved by us, with rules of his own. The engine only lends a
/// body (Vitreous's: he needs no graphics when he is not drawn) that Link's weapons can hit.
///
/// A fight says what he does in Act (called in every frame in which the game goes on), what he looks like in Paint, when a
/// blow counts (IsOpen) and how he goes (Dies). Everything he remembers is set in Begin.
internal abstract class OwnFight : BossFight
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

    /// One frame of the fight. feet: Link's.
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

    /// Link's sword meets him while he is not open.
    protected virtual void Clinked(Floor floor) => Game.Sound.PlayEffect(SoundEffect.Tink);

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

    /// Is Link in the hall in front of the stairs? Leave him alone there.
    protected static bool IsAtTheStairs(Floor floor) => floor.LinkAt.Y < 206;

    protected bool Every(int frames) => Age % frames == 0;

    /// He says something, in a bubble that goes with him and is over everything. high: the top of his head above his foot.
    protected void Says(string words, int high = 60, int frames = 110)
    {
        (_words, _high, _saysFor) = (words, high, frames);
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
    }

    /// Not 0: when the hearts leave no room over his head he speaks at his left, so far from his middle, instead of
    /// under his feet (for a boss Link stands in front of).
    protected virtual int SpeaksAside => 0;

    /// Over everything in the room, also over what stands in front of Link. x, y: the left upper corner, places of the world.
    protected static void Over(Floor floor, ModImage picture, int x, int y) => Game.Graphics.DrawWorldStanding(picture, 0, x, y, floor.ToWorldY(800));

    /// On the screen itself, at a place of the world: nothing in the world covers it.
    private static void OnScreen(ModImage picture, int x, int y) => Game.Graphics.DrawScreenInFront(picture, x - Game.Camera.X, y - Game.Camera.Y);

    /// The view leans from Link towards him, so that his head is not lost behind the hearts or over the picture's edge.
    private (int X, int Y)? Look()
    {
        if (_floor is not { } floor || Tower.Now.Here != floor || Body == null || IsAtTheStairs(floor))
        {
            return null;
        }
        int x = Game.Link.X + 8, y = Game.Link.Y + 12;
        return (x + Math.Clamp((floor.ToWorldX((int)X) - x) / 3, -40, 40), y + Math.Clamp((floor.ToWorldY((int)Y) - 56 - y) / 2, -72, 40));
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
        bool below = y - _high - 4 - tall - Game.Camera.Y < 56;   // (the hearts would hide it)
        if (below && SpeaksAside > 0)
        {
            var aside = GeraldArt.Bubble(_words, false);
            OnScreen(aside, Machine.KeepIn(x - SpeaksAside - aside.Width, aside.Width), Math.Max(y - _high + 20, Game.Camera.Y + 60));   // (under the magic meter)
            return;
        }
        var bubble = GeraldArt.Bubble(_words, below);
        // (never over his bar at the foot of the picture)
        OnScreen(bubble, Machine.KeepIn(x - bubble.Width / 2, bubble.Width), below ? Math.Min(y + 6, Game.Camera.Y + 182 - tall) : y - _high - 4 - tall);
    }

    /// He or what he throws meets Link here (its middle): the engine's own touch, with a push.
    protected void Strike(Floor floor, float x, float y, float halfWide, float halfHigh)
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
        Hurt = Math.Max(0, Hurt - 1);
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
        }
        else if (_clink == 0 && Hurt == 0 && FightTools.IsCut(floor, X + fx + wide / 2f, Y - Z + fy + high * .7f, 24 + wide / 2, 10 + wide / 2))
        {
            _clink = 20;
            Clinked(floor);
        }
        _clink = Math.Max(0, _clink - 1);
        if (Bites && Hurt == 0 && Z < 16)
        {
            Strike(floor, X, Y - 6, wide / 2f, 8);
        }
    }

    private int _clink;

    private void Move(Floor floor)
    {
        var (fx, fy, wide, high) = Flesh;
        Body.X = floor.ToWorldX((int)MathF.Round(X) - 8);
        Body.Y = floor.ToWorldY((int)MathF.Round(Y) - 16);
        Body.Z = 0;
        Body.RecoilTimer = 0;
        Body.Body = new Box(8 + fx, 16 + fy - (int)Z, wide, high);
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
        Speak(floor);
    }

    public override int Count(Floor floor, Sprite foe, DamageArgs blow) => !Dying && IsOpen && Hits < MostHits ? Math.Min(1, base.Count(floor, foe, blow)) : 0;

    public sealed override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        Left = left;
        Hits++;
        Hurt = 24;
        Game.Sound.PlayEffect(SoundEffect.BossHit);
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
