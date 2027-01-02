using Triforge.Api;

namespace HyruleBelow;

/// What one big boss does in his own way. The Boss part does the rest: it puts him there, counts whole blows and keeps
/// them in the floor's record, breaks the platform's rim, ends the fight and lets the garden grow. One object for each
/// boss, for the whole program: what it remembers of a fight is set in Ready and forgotten in End.
internal abstract class BossFight
{
    /// The floors he stands on.
    public abstract int[] Floors { get; }
    public abstract string Name { get; }
    public abstract SpriteId Id { get; }

    /// The game's room whose graphics he needs.
    public abstract int Room { get; }

    /// Where he is put, in steps of 16 pixels as the game's rooms have it. The first one gets place 0 of the engine's sixteen.
    public virtual (int X, int Y, int Subtype)[] Places => [(16, 21, 0)];

    /// False: not built yet, Moldorm stands in.
    public virtual bool IsBuilt => true;

    /// How many whole blows he takes there.
    public virtual int BlowsOn(int floor) => 8 + floor / 10;

    /// The tower's own line when Link arrives.
    public virtual string Greeting(Floor floor) => null;

    /// Every second blow a piece of the platform's rim breaks away.
    public virtual bool BreaksTheFloor => true;

    /// While the floor is planned (pure logic) and while its room is made.
    public virtual void Plan(Floor floor) { }
    public virtual void Define(Floor floor, RoomDefinition room) { }

    /// The room stands and he is in it (also when Link comes back to a wounded one).
    public virtual void Ready(Floor floor, Boss boss) { }

    /// Every frame on his floor. dying: the last blow has fallen.
    public virtual void Frame(Floor floor, bool dying) { }

    /// Every frame while he is on his floor, also in a menu: for a boss whose pictures are ours to draw (BossArt).
    public virtual void Draw(Floor floor) { }

    /// The fight is over or left: put back what was changed, forget the rest.
    public virtual void End() { }

    /// The game has beaten him by itself, by a way that asks nobody (another mod, a blow past our count): Rescue has to end it.
    public virtual bool HasFallen => false;

    /// True: he stands again, and his own end can be played. False: there is nobody left to play it.
    public virtual bool Rescue() => false;

    /// Is this one of his bodies?
    public virtual bool IsHis(Sprite foe) => foe.Kind == ActorKind.Boss;

    /// How many whole blows this one counts; 0: it does nothing.
    public virtual int Count(Floor floor, Sprite foe, DamageArgs blow) => Blows.Whole(blow);

    /// After a blow that was not the last: his own health is only a sign for his own code (left: blows until his end).
    public virtual void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        foe.Health = 100;
        blow.Amount = 1;
    }

    /// A blow that was only a part of a whole one (against several Links it takes more of them): he feels it, and that is all.
    public virtual void Grazed(Floor floor, Sprite foe, DamageArgs blow)
    {
        foe.Health = Math.Min(255, foe.Health + 1);
        blow.Amount = 1;
    }

    /// A blow that he did not count.
    public virtual void Missed(Floor floor, Sprite foe, DamageArgs blow) { }

    /// Everything of him that stands on the floor (room pixels, left upper corner of 16 x 16): no square breaks under it.
    public virtual IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && IsHis(foe))
            {
                yield return (foe.X - floor.ToWorldX(0), foe.Y - floor.ToWorldY(0));
            }
        }
    }

    /// His end. gone: he is no more; the middle of the place where he fell.
    public virtual void Die(Floor floor, Sprite foe, Action<int, int> gone) =>
        Game.Effects.DefeatBoss(foe, heartContainer: false, died: () => gone(foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 8));

    // ---- for the playing robot of the tests

    /// Where a blow counts now (room pixels, the middle); null: nowhere, keep away.
    public virtual (int X, int Y)? Target(Floor floor)
    {
        foreach (var (x, y) in Bodies(floor))
        {
            return (x + 8, y + 8);
        }
        return null;
    }

    /// What he should not come near (room pixels, the middle, how near).
    public virtual IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor) => [];
}
