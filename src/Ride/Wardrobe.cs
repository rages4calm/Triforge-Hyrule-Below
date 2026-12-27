using Triforge.Api;

namespace HyruleBelow;

/// Link in the poses a scene needs, as pictures of our own: taken from the player's own game, one after the other, while
/// nobody sees its own Link (in the dark, or under our picture). Without the shadow under his feet: that one is apart.
internal sealed class Wardrobe
{
    /// So many frames after a pose was asked for the game's picture of him is that pose, whole.
    private const int Delay = 1;

    private readonly Dictionary<(BodyPose, int, Facing), ActorPicture> _have = new();
    private readonly List<(BodyPose Pose, int Step, Facing Facing)> _wanted = new();
    private int _for;

    /// Everything that was wanted is there.
    public bool IsReady => _wanted.Count == 0;

    /// The shadow under his feet, as the game draws it; null: not yet.
    public ActorPicture Shadow { get; private set; }

    /// Steps "from" to "to" of a pose, for these ways he faces.
    public void Want(BodyPose pose, int from, int to, params Facing[] ways)
    {
        foreach (var way in ways)
        {
            for (int step = from; step <= to; step++)
            {
                if (!_have.ContainsKey((pose, step, way)) && !_wanted.Contains((pose, step, way)))
                {
                    _wanted.Add((pose, step, way));
                }
            }
        }
    }

    /// Each frame while the game's own Link is not to be seen.
    public void Work()
    {
        if (_wanted.Count == 0)
        {
            return;
        }
        var look = _wanted[0];
        if (_for > 0 && ++_for > Delay)
        {
            if (LinkPicture.Now(true) is { } picture)
            {
                _have[look] = picture;
                Shadow ??= LinkPicture.ShadowNow();
                _wanted.RemoveAt(0);
            }
            _for = 0;
            if (_wanted.Count == 0)
            {
                Game.Link.Pose = null;
                return;
            }
            look = _wanted[0];
        }
        if (_for == 0)
        {
            Game.Link.Pose = look.Pose;
            Game.Link.PoseStep = look.Step;
            Game.Link.Facing = look.Facing;
            _for = 1;
        }
    }

    /// How he looks so; when that one is missing the nearest that is there (first the same pose, then standing), or null.
    public ActorPicture this[BodyPose pose, int step, Facing facing] =>
        _have.GetValueOrDefault((pose, step, facing)) ?? _have.GetValueOrDefault((pose, 0, facing)) ?? _have.GetValueOrDefault((BodyPose.Walking, 0, facing)) ?? _have.Values.FirstOrDefault();
}
