using Triforge.Api;

namespace HyruleBelow;

/// How he comes onto a floor, or leaves it.
internal enum Way
{
    Stairs, Hole, Thrown, Lift, Loss, Dive, Door, Load
}

/// A piece of the mod with a file of its own. The tower calls it at the moments below; all parts in the order of
/// Parts.All. A part that throws is named in the log (once for each hook) and the climb goes on.
/// ARCHITECTURE.md says when each call comes and what it may do.
internal abstract class Part
{
    /// The one tower: Tower.Here, Tower.Climb, Tower.View ...
    protected static Tower Tower => Tower.Now;

    /// It goes on while a scene has the tower for itself (Tower.Stage): the voice, the hour outside.
    public virtual bool OnStage => false;

    /// It belongs to the hundred floors: a tower somebody built (Climb.Blue) goes without it, and none of its hooks is called.
    public virtual bool OnlyInHundred => false;

    /// Once, as the mod loads. Nothing in here may change the normal game.
    public virtual void Load() { }

    /// A reason why this climb may not start now, in words for the player. Null: none.
    public virtual string Refuse(Climb climb) => null;

    /// The climb starts (resumed: it was saved before). The rules this part needs are switched on here.
    public virtual void Begin(bool resumed) { }

    /// The climb is over, by whatever way: everything this part switched is put back.
    public virtual void End() { }

    /// What is on this floor. Pure logic: no call into the game, chance only from floor.Random("this part").
    public virtual void Plan(Floor floor) { }

    /// The room as it will be given to the game, before that. Also what is drawn of it from floors above.
    public virtual void Define(Floor floor, RoomDefinition room) { }

    /// The game has drawn the room; Link is not to be seen yet.
    public virtual void Drawn(Floor floor) { }

    /// The room is ready: the moment to put its foes in.
    public virtual void Ready(Floor floor) { }

    /// A bug report plays on from the middle of a visit: what Ready gives to the game and no field holds (a boss's way to act,
    /// what a blow does to whom). The game's memory and all fields are put back after it.
    public virtual void Resume(Floor floor) { }

    /// He leaves the floor: the first frame in which he cannot act any more. Tower.Here is still the floor.
    public virtual void Leave(Floor floor, Way way) { }

    /// He is there: the first frame in which he can act.
    public virtual void Arrive(Floor floor, Way way) { }

    /// Every frame in which he can act on a floor.
    public virtual void Frame(Floor floor) { }

    /// With several Links in the tower: the place (world pixels) this part's Frame is about just now. Game.Link, Tower.Held and
    /// Tower.Pressed are those of the one standing nearest to it then. Null: of the one the game follows.
    public virtual (int X, int Y)? About(Floor floor) => null;

    /// With several Links: the one this part talks with, or offers something to (his place in an array, see Crew.Now). As long as
    /// IsTalking, Frame is his.
    protected internal int With;
    protected internal virtual bool IsTalking => false;

    /// These buttons are an answer: they are those of the one it talks with.
    protected bool IsFrom(int who) => !Crew.IsMany || With == who || With >= Crew.Count;

    /// Every frame of the climb: also on the stairs, in a fall, in a menu, in a text.
    public virtual void Always() { }

    /// A blow of Link's before it counts: change blow.Amount, or blow.Cancel.
    public virtual void Hit(Sprite target, DamageArgs blow) { }

    /// A blow against Link before it counts.
    public virtual void Hurt(DamageArgs blow) { }

    /// A foe is gone for good: by blows, or over an edge.
    public virtual void Beaten(Sprite foe, Floor floor, bool pushed) { }

    /// The climb is about to be written: put into it what this part has to keep.
    public virtual void Save(Climb climb) { }
}
