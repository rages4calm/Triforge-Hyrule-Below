using Triforge.Api;

namespace HyruleBelow;

/// Our own long way from where he is to any floor, as one movement of the eye under our own picture: the losing fall, the
/// great fall, the lift, the castle's door, the jump from a balcony. Set what it needs and give it to Tower.Ride:
///     Tower.Ride(new Journey(30, Way.Loss) { Each = j => ... });
/// Everybody stands still while it lasts and nothing hurts Link; the new room is entered unseen near the end.
internal sealed class Journey : Trip
{
    private const int UnderCover = 46;   // the game needs so many frames to load a room and let him go

    private readonly int _number;
    private float _camX, _camY, _linkX, _linkY, _shift;   // in pixels of the tower, as it begins
    private float _screenX, _screenY;                     // and where he is in the picture then
    private int _landX, _landY;
    private int _playing;
    private bool _entered;

    public Journey(int to, Way way)
    {
        _number = to;
        Way = way;
    }

    /// Where he stands at the end (his body's left upper corner, room pixels). Null: the floor's own Entry.
    public (int X, int Y)? Place { get; init; }

    /// How many frames it takes, at least 60. 0: by the distance, 84 to 260.
    public int Frames { get; init; }

    /// The height at a frame, from the first to the last; between the points it goes softly. Null: slowly off, fast,
    /// softly there (SlowStart and SlowEnd: parts of the whole time).
    public (float At, float High)[] Heights { get; init; }
    public float SlowStart { get; init; } = .34f;
    public float SlowEnd { get; init; } = .20f;

    /// It goes down to this floor on the way (with Heights): so far one sees through. Else the lower one of both ends.
    public int Lowest { get; init; } = 100;

    /// It begins in a pit: the game does not draw him there, has let him shrink and keeps his y in word 0x51.
    public bool FromPit { get; init; }

    /// Out over the edge and along the tower's outer wall, instead of straight through its floors.
    public bool Beside { get; init; }

    /// Link is seen in the air, turning over. False: he is not seen (in the lift, behind the door).
    public bool Tumble { get; init; } = true;

    /// Deep down every floor is drawn, not only some (ask Builder.WantAll some seconds before).
    public bool AllFloors { get; init; }

    /// Every frame of it, once the eye is set: put things into View.Things, look at Tower.Pressed, play a sound.
    public Action<Journey> Each { get; init; }

    /// Once, when he stands on the new floor (after the parts' Arrive).
    public Action Done { get; init; }

    /// How long it takes in frames, and how much of it is over (0 to 1).
    public int Length { get; private set; }
    public float Part => Math.Min(1, Frame / (float)Length);

    /// Where Link is now, in pixels of the tower (for what flies around him).
    public (float X, float Y) LinkAt { get; private set; }

    public override void Start(Floor from)
    {
        From = from;
        To = Tower[_number];
        int far = Math.Abs(From.Number - To.Number);
        Length = Math.Max(60, Frames > 0 ? Frames : Heights != null ? (int)Heights[^1].At : Math.Min(260, 70 + 14 * far));
        var place = Place ?? To.Entry;
        (_landX, _landY) = To.NearestStand(place.X, place.Y + 8);
        _landY -= 8;
        (_linkX, _linkY) = (Game.Link.X - From.ToWorldX(0) + From.OffX, Game.Link.Y - From.ToWorldY(0) + From.OffY);
        if (FromPit)
        {
            _linkY = Game.Memory.Word(0x51) - From.ToWorldY(0) + From.OffY;
        }
        (_camX, _camY) = (Game.Camera.X - From.ToWorldX(0) + From.OffX, Game.Camera.Y - From.ToWorldY(0) + From.OffY);
        _shift = Machine.CameraShift();
        (_screenX, _screenY) = (_linkX - _camX - _shift, _linkY - _camY);
        LinkAt = (_linkX, _linkY);
        Height = From.Number;
        Game.Actors.AreHeld = true;
        Tower.Builder.Around(To.Number, From.Number);
        LinkPicture.Take(false);
    }

    public override bool Step()
    {
        Frame++;
        Height = Heights != null ? Along(Heights, Frame) : From.Number + (To.Number - From.Number) * Gone(Part);
        if (!_entered && Frame >= Length - UnderCover && Game.World.IsPlaying)   // (a pit may still have him)
        {
            Enter();
        }
        if (_entered && Tower.Shown == To)
        {
            // where he is going to stand, whatever the game's own entrance does with him
            Game.Actors.AreHeld = true;
            Game.Memory.link_x_coord = (ushort)To.ToWorldX(_landX);
            Game.Memory.link_y_coord = (ushort)To.ToWorldY(_landY);
            var (cx, cy) = Machine.CameraFor(_landX, _landY);
            Machine.SetCamera(To.ToWorldX(cx), To.ToWorldY(cy));
            Machine.OpenSides(To);
        }
        bool there = _entered && Tower.Shown == To && Game.World.IsPlaying && Frame >= Length;
        if (there && ++_playing > 1 || Frame > Length + 300)
        {
            return false;
        }
        Machine.HideRoom();
        if (_playing == 1)
        {
            Machine.ShowSprites();   // (seen from the next frame on)
        }
        return true;
    }

    private void Enter()
    {
        _entered = true;
        Tower.Builder.Finish(To, true);
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Machine.WakeLink();
        Game.World.Rooms.Enter(To.Room, _landX + 8 >> 4, _landY + 8 >> 4);
    }

    public override void Look(Scene scene)
    {
        float t = Part, way = Scene.Smooth(t);
        float edge = Beside ? Scene.Smooth(Frame / 54f) : 0;
        float home = Beside ? Scene.Smooth((t - .80f) / .20f) : 0;
        float calm = 1 - Scene.Smooth((t - .55f) / .4f);
        var (cx, cy) = Machine.CameraFor(_landX, _landY);
        float endX = cx + To.OffX, endY = cy + To.OffY;

        float x, y;
        if (Beside)
        {
            // 128, 467: just before the tower's south wall
            x = _camX + (128 - _camX) * edge + 34 * MathF.Sin(t * 5) * calm;
            y = _camY + (467 - _camY) * edge;
            (x, y) = (x + (endX - x) * home, y + (endY - y) * home);
            // land and tower share one vanishing point near the picture's middle, so nothing slides over anything else
            float beside = To.Number == 0 ? edge : edge * (1 - home);
            scene.View.Vp += (Scene.VanishBeside - scene.View.Vp) * beside;
            scene.Land.TowerY += (Scene.LowTowerY - scene.Land.TowerY) * beside;
        }
        else
        {
            (x, y) = (_camX + (endX - _camX) * way, _camY + (endY - _camY) * way);
        }
        // the wide camera's shift jumps where the room changes: here it goes over softly
        _shift += (scene.Shift - _shift) * .14f;
        scene.Camera(x, y);
        scene.View.CamX += _shift - scene.Shift;

        int up = Math.Max(Math.Min(Lowest, Math.Min(From.Number, To.Number)), (int)MathF.Ceiling(Height - .001f));
        scene.Between(Height, up);
        scene.Floors(Height, up, AllFloors);

        float sway = 3 * MathF.Sin(Frame * .21f);
        float lx = _linkX + (_landX + To.OffX - _linkX) * way + sway * calm;
        float ly = _linkY + (_landY + To.OffY - _linkY) * way;
        if (Beside)
        {
            // from his place in the picture to its middle: the eye runs ahead of him over the edge, he stays in sight
            float airX = 120 + 7 * MathF.Sin(t * 9) * calm;
            float airY = 100 + 5 * MathF.Sin(t * 13) * calm;
            lx = scene.View.CamX - 128 + _screenX + (airX - _screenX) * edge;
            ly = scene.View.CamY - 113 + _screenY + (airY - _screenY) * edge;
            (lx, ly) = (lx + (_landX + To.OffX - lx) * home, ly + (_landY + To.OffY - ly) * home);
        }
        LinkAt = (lx, ly);
        Each?.Invoke(this);
    }

    public override void Paint(Scene scene)
    {
        if (!Tumble)
        {
            return;
        }
        if (!_entered || Tower.Shown == To)
        {
            LinkPicture.Tumble(Frame, Frame > Length - 10);
            if (FromPit && !_entered)
            {
                LinkPicture.InPit(Frame, false);
            }
        }
        if (Frame < 2 || _playing > 0)
        {
            return;   // (the game's own Link is still, or again, to be seen)
        }
        float t = Part;
        float size = t < .12f ? 1 - .1f * t / .12f : .9f + .1f * Scene.Smooth((t - .85f) / .15f);
        if (FromPit)
        {
            size *= .35f + .65f * Scene.Smooth(Frame / 50f);
        }
        LinkPicture.Paint(scene, LinkAt.X - (scene.View.CamX - 128), LinkAt.Y - (scene.View.CamY - 113), size, Frame, t);
    }

    public override void Stop()
    {
        Game.Actors.AreHeld = false;
        Game.Link.Pose = null;
        Machine.ShowSprites();
    }

    // how much of the way is behind him: faster and faster, straight on, softly there
    private float Gone(float t)
    {
        float a = Math.Max(.01f, SlowStart), b = Math.Max(.01f, SlowEnd), k = 1 / (1 - a / 2 - b / 2);
        return t < a ? k * t * t / (2 * a) : t < 1 - b ? k * (t - a / 2) : 1 - k * (1 - t) * (1 - t) / (2 * b);
    }

    // straight pieces between the points, rounded where they meet, never past a point (he does not bounce up again)
    private static float Along((float At, float High)[] p, float t)
    {
        int n = p.Length;
        if (t <= p[0].At)
        {
            return p[0].High;
        }
        if (t >= p[n - 1].At)
        {
            return p[n - 1].High;
        }
        int i = 0;
        while (p[i + 1].At <= t)
        {
            i++;
        }
        float Straight(int k) => k < 0 || k >= n - 1 ? 0 : (p[k + 1].High - p[k].High) / (p[k + 1].At - p[k].At);
        float Slope(int k)
        {
            float before = Straight(k - 1), after = Straight(k);
            return before * after <= 0 ? 0 : 2 * before * after / (before + after);
        }
        float wide = p[i + 1].At - p[i].At, u = (t - p[i].At) / wide, u2 = u * u, u3 = u2 * u;
        return (2 * u3 - 3 * u2 + 1) * p[i].High + (u3 - 2 * u2 + u) * wide * Slope(i) + (-2 * u3 + 3 * u2) * p[i + 1].High + (u3 - u2) * wide * Slope(i + 1);
    }
}
