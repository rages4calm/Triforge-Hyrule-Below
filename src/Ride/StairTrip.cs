using Triforge.Api;

namespace HyruleBelow;

/// The game's own stairs and pits, with our picture over the moment in which the game changes its room: one movement of
/// the eye from floor to floor. The game moves Link, loads the next room and lets him go; we only show it.
internal sealed class StairTrip : Trip
{
    private const int FallFrames = 76, StairFrames = 40;

    private readonly bool _pit;
    private readonly float _camX, _camY, _endCamX, _endCamY;   // in pixels of the tower
    private readonly float _linkX, _linkY;
    private readonly int _landX, _landY;                       // where he lands, in the new room
    private float _part;
    private int _playing;

    public StairTrip(Floor from, Floor to, bool pit, bool thrown)
    {
        From = from;
        To = to;
        Way = !pit ? Way.Stairs : thrown ? Way.Thrown : Way.Hole;
        _pit = pit;
        _camX = _endCamX = Game.Camera.X - from.ToWorldX(0) + from.OffX;
        _camY = _endCamY = Game.Camera.Y - from.ToWorldY(0) + from.OffY;
        if (!pit)
        {
            return;
        }
        // where he lands: right below, or the nearest place to stand on (the game keeps the pit's y in word 0x51)
        int x = Game.Link.X - from.ToWorldX(0) + from.OffX;
        int y = Game.Memory.Word(0x51) - from.ToWorldY(0) + from.OffY;
        (_linkX, _linkY) = (x, y);
        var (landX, landY) = to.NearestStand(x - to.OffX, y - to.OffY + 8);
        (_landX, _landY) = (landX, landY - 8);
        var (cx, cy) = Machine.CameraFor(_landX, _landY);
        (_endCamX, _endCamY) = (cx + to.OffX, cy + to.OffY);
    }

    public override bool Step()
    {
        Frame++;
        var m = Game.Memory;
        bool dungeon = Game.World.Module == GameModule.Dungeon;
        int step = m.subsubmodule_index;
        float t = Math.Min(1, Frame / (float)(_pit ? FallFrames : StairFrames));
        _part = _pit ? MathF.Pow(t, 1.7f) : Scene.Smooth(t);
        Height = From.Number + (To.Number - From.Number) * _part;
        if (!_pit)
        {
            if (!(dungeon && m.submodule_index == 14 && step < 16))
            {
                return false;   // (from here on the game walks him off the stairs)
            }
            Machine.HideRoom();
            return true;
        }
        bool falling = dungeon && m.submodule_index == 7;
        if (falling && step >= 16)
        {
            m.link_x_coord = (ushort)To.ToWorldX(_landX);
            m.link_y_coord = (ushort)To.ToWorldY(_landY);
            m.SetWord(0x51, (ushort)To.ToWorldY(_landY));
        }
        if (!falling && Game.World.IsPlaying && ++_playing > 1)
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

    public override void Look(Scene scene)
    {
        int up = Math.Max(From.Number, To.Number);
        float x = _camX + (_endCamX - _camX) * Scene.Smooth(_part);
        float y = _camY + (_endCamY - _camY) * Scene.Smooth(_part);
        if (_pit)
        {
            // the game's camera goes along, so that its room is in place when it is seen again
            var room = Tower.Shown ?? To;
            Machine.SetCamera(room.ToWorldX(0) - room.OffX + (int)MathF.Round(x), room.ToWorldY(0) - room.OffY + (int)MathF.Round(y));
            scene.ShiftAgain();
        }
        scene.Camera(x, y);
        scene.Between(Height, up);
        scene.Floors(Height, up, false);
    }

    public override void Paint(Scene scene)
    {
        if (!_pit)
        {
            return;
        }
        // small at first (the game let him shrink into the pit), at the end as large as ever
        float x = _linkX + (_landX + To.OffX - _linkX) * Scene.Smooth(_part);
        float y = _linkY + (_landY + To.OffY - _linkY) * Scene.Smooth(_part);
        float size = .35f + .65f * Scene.Smooth(_part * 1.15f);
        LinkPicture.Paint(scene, x - (scene.View.CamX - 128), y - (scene.View.CamY - 113), size);
    }

    public override void Stop() => Machine.ShowSprites();

    /// Off the stairs the game leaves the view where it was and puts it on Link at the first frame of play. Here it goes
    /// there by itself, softly. (As the frame starts.)
    public static void Glide()
    {
        var m = Game.Memory;
        if (Tower.Shown is not { } floor || Game.World.Module != GameModule.Dungeon || m.submodule_index != 14 || m.subsubmodule_index < 16 || Rooms.FloorOf((int)(Game.World.Room ?? 0)) != floor.Number)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        var (cx, cy) = Machine.CameraFor(lx, ly);
        int dx = Math.Clamp(floor.ToWorldX(cx) - m.BG2HOFS_copy2, -2, 2);
        int dy = Math.Clamp(floor.ToWorldY(cy) - m.BG2VOFS_copy2, -2, 2);
        Machine.SetCamera(m.BG2HOFS_copy2 + dx, m.BG2VOFS_copy2 + dy);
    }
}
