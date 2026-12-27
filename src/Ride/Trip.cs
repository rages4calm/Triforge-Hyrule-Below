namespace HyruleBelow;

/// On the way from one floor to another: Tower.Trip. The Tower calls Step, Look and Paint once each frame.
internal abstract class Trip
{
    protected static Tower Tower => Tower.Now;

    /// Null when he came from outside.
    public Floor From { get; protected set; }
    public Floor To { get; protected set; }
    public Way Way { get; protected set; }

    /// Frames since it began.
    public int Frame { get; protected set; }

    /// How high the eye is.
    public float Height { get; protected set; }

    /// It begins, on this floor (null: he was on none yet).
    public virtual void Start(Floor from) => From = from;

    /// One frame further. False: he is there.
    public abstract bool Step();

    /// The eye of this frame (the land and the clouds are set already).
    public abstract void Look(Scene scene);

    /// Over the finished picture: Link in the air.
    public virtual void Paint(Scene scene) { }

    /// It is over, there or not: everything it held is let go.
    public abstract void Stop();
}
