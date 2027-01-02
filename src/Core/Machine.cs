using Triforge.Api;

namespace HyruleBelow;

/// What the tower does with the console's own memory, each thing with its reason. All of it is public API (Game.Memory).
internal static class Machine
{
    /// The tile that shows nothing: through it one sees what is drawn behind the room.
    public const ushort NoTile = 0x1ec;

    private const byte Sprites = 0x10;   // the bit of the sprites' layer in TM_copy
    private static readonly int[] s_floorNumber = [0xf2, 0xf4, 0x132, 0x134];   // its four tiles in the HUD's map

    /// No round black window when a room is entered.
    public static void NoRoundWindow()
    {
        var m = Game.Memory;
        if (m.W12SEL_copy == 0x33 && m.TMW_copy != 0)
        {
            m.TMW_copy = 0;
            m.TSW_copy = 0;
            m.HDMAEN_copy = 0;
        }
    }

    /// The game never tells its own floor number up here.
    public static void NoFloorNumber()
    {
        var m = Game.Memory;
        m.dung_cur_floor = 1;
        m.hud_floor_changed_timer = 0;
    }

    /// Between two floors only our picture shows: no room, no sprites. The HUD stays, without the game's floor number.
    public static void HideRoom(bool alsoSprites = true)
    {
        var m = Game.Memory;
        Game.Graphics.HideGameLayers(true, true);
        if (alsoSprites)
        {
            HideSprites();
        }
        foreach (int at in s_floorNumber)
        {
            m.SetWord(0xC700 + at, 0x7f);
        }
        m.flag_update_hud_in_nmi = 1;
    }

    public static void ShowSprites() => Game.Memory.TM_copy |= Sprites;

    public static void HideSprites() => Game.Memory.TM_copy &= unchecked((byte)~Sprites);

    /// The HUD's new picture of this frame is not sent: the game counts this flag up, and from here it runs over to 0.
    public static void HoldHud() => Game.Memory.flag_update_hud_in_nmi = 0xff;

    /// The room's upper layer is never used: it would lie over the view.
    public static void EmptyUpperLayer()
    {
        var m = Game.Memory;
        for (int i = 0; i < 4096; i++)
        {
            m.Set_dung_bg1(i, NoTile);
        }
    }

    /// Out on the lawn the land's own picture is the ground: the game draws no tile at all.
    public static void EmptyLowerLayer()
    {
        var m = Game.Memory;
        for (int i = 0; i < 4096; i++)
        {
            m.Set_dung_bg2(i, NoTile);
        }
    }

    /// Where a sign so wide has to begin to stay in the picture (world pixels).
    public static int KeepIn(int x, int width)
    {
        if (Crew.IsMany)
        {
            var seen = Game.World.View;
            return Math.Clamp(x, seen.X + 4, Math.Max(seen.X + 4, seen.X + seen.Width - 4 - width));
        }
        int sides = Game.Graphics.View.Current.Sides, left = Game.Camera.X + CameraShift() - sides + 4;
        return Math.Clamp(x, left, Math.Max(left, left + 248 + 2 * sides - width));
    }

    /// The upper edge of the picture (world pixels).
    public static int Top => Crew.IsMany ? Game.World.View.Y : Game.Camera.Y;

    /// A picture in front of everything, at a place of the game's own 256 x 224 picture: a paper, a card, a plate at the edge.
    /// With several Links the room's picture may stand back, or everybody has one: it keeps its size and is in each of them.
    public static void InFront(ModImage image, int x, int y)
    {
        if (Crew.IsMany)
        {
            Game.Graphics.DrawBesideHud(image, 0, x, y + (Game.Graphics.View.Current.Taller ? 8 : 0));
        }
        else
        {
            Game.Graphics.DrawScreenInFront(image, x + CameraShift(), y);
        }
    }

    /// How far the wide camera moves this frame's picture, as the engine works it out. (Add it to a fixed x for DrawScreenInFront; a place of the world needs none.)
    public static int CameraShift()
    {
        if (Crew.IsMany && !Company.IsOnePicture)
        {
            return Tower.Now?.Scene?.Shift ?? 0;   // (their picture has a camera of its own)
        }
        var view = Game.Graphics.View.Current;
        if (!view.WideCamera)
        {
            return 0;
        }
        var m = Game.Memory;
        int a = m.quadrant_fullsize_x & 2;
        int x = Game.Camera.X;
        int left = Math.Max(x - m.Word(0x608 + a), 0);
        int right = Math.Max(m.Word(0x60C + a) - x, 0);
        int sides = view.Sides;
        if (left + right < 2 * sides)
        {
            return (right - left) / 2;
        }
        if (left < sides)
        {
            return Math.Min(sides - left, Math.Max(0, right - sides));
        }
        return right < sides ? -Math.Min(sides - right, Math.Max(0, left - sides)) : 0;
    }

    /// The camera may look past the room's edges: there is only air, and that is what he should see.
    /// (Where each of several has a picture of his own, how far the others' reach is nothing to him.)
    public static void OpenSides(Floor floor) =>
        OpenSides(floor, !Crew.IsMany ? 0 : Game.Players.InOnePicture ? Game.World.View.Width : 256 + 2 * Game.Graphics.View.Current.Sides);

    /// wide: so many pixels of the world are in the picture. One picture of several who stand far apart, or one that stands back,
    /// is wider than the room and its air: as far as it reaches, and the Scene has something for it.
    public static void OpenSides(Floor floor, int wide)
    {
        const int top = 16, bottom = 472;
        var m = Game.Memory;
        int bx = floor.ToWorldX(0);
        int left = Crew.IsMany ? Math.Clamp((wide - 512) / 2 + 8, 32, Math.Min((Scene.Widest - 512) / 2, bx)) : 32, right = 512 - left;
        int by = floor.ToWorldY(0);
        for (int a = 0; a <= 2; a += 2)
        {
            m.SetWord(0x608 + a, (ushort)(bx + right - 512));
            m.SetWord(0x60C + a, (ushort)(bx + left + 256));
            m.SetWord(0x600 + a, (ushort)(by + bottom - 512));
            m.SetWord(0x604 + a, (ushort)(by + top + 288));
        }
    }

    /// For a scene that looks out over the lower end: without this the taller picture's last rows stay black down there.
    /// (OpenSides puts it back in the next frame.)
    public static void OpenBelow(Floor floor, int cameraY)
    {
        for (int a = 0; a <= 2; a += 2)
        {
            Game.Memory.SetWord(0x604 + a, (ushort)(floor.ToWorldY(0) + cameraY + 40));
        }
    }

    /// Where the game's camera is when Link stands at a place of a room (room pixels), with the whole room as its bounds.
    public static (int X, int Y) CameraFor(int linkX, int linkY)
    {
        return (Math.Clamp(linkX + 8 - 128, 0, 256), Math.Clamp(linkY + 12 - 112, -40, 288));
    }

    /// The game's camera, to a place in world pixels.
    public static void SetCamera(int x, int y)
    {
        var m = Game.Memory;
        m.BG2HOFS_copy2 = m.BG1HOFS_copy2 = (ushort)x;
        m.BG2VOFS_copy2 = m.BG1VOFS_copy2 = (ushort)y;
    }

    /// What a tile (0-4095) of the room Link is in does, from now on. (Floor.Tile also keeps it for later visits.)
    public static void SetTileKind(int tile, byte kind) => Game.Memory.Set_dung_bg2_attr_table(tile, kind);

    /// The marks the game writes over a staircase when a room is loaded (as its Dungeon_LoadObjectAttribute does): without
    /// them it is only a picture of stairs. For stairs that open while he is there. x, y: as Storey.Up and Down (the staircase itself begins one row higher).
    public static void MarkStairs(int x, int y)
    {
        const int leads = -1;
        y--;
        var m = Game.Memory;
        int i = 0, mark = 0x30;
        void Next(int end, int first, int second, int third, int fourth)
        {
            for (; i < end; i += 2, mark++)
            {
                if ((m.Get_dung_inter_starcases(i >> 1) & 0xfff) != y * 64 + x)
                {
                    continue;
                }
                int row = 0;
                foreach (int kind in new[] { first, second, third, fourth })
                {
                    SetTileKind((y + row) * 64 + x + 1, (byte)(kind == leads ? mark : kind));
                    SetTileKind((y + row++) * 64 + x + 2, (byte)(kind == leads ? mark : kind));
                }
            }
        }
        Next(m.dung_num_inter_room_upnorth_stairs, 0x26, leads, 0, 0);
        Next(m.dung_num_wall_upnorth_spiral_stairs, 0x5e, leads, 0x5e, 0x5e);
        Next(m.dung_num_wall_upnorth_spiral_stairs_2, 0x5f, leads, 0x5f, 0x5f);
        Next(m.dung_num_inter_room_upnorth_straight_stairs, 0x38, leads, 0, 0);
        Next(m.dung_num_inter_room_upsouth_straight_stairs, 0, 0, leads, 0x39);
        mark = mark & 7 | 0x34;
        Next(m.dung_num_inter_room_southdown_stairs, 0, 0, leads, 0x26);
        Next(m.dung_num_wall_downnorth_spiral_stairs, 0x5e, leads, 0x5e, 0x5e);
        Next(m.dung_num_wall_downnorth_spiral_stairs_2, 0x5f, leads, 0x5f, 0x5f);
        Next(m.dung_num_inter_room_downnorth_straight_stairs, 0x38, leads, 0, 0);
    }

    /// Link as he always is: after a fall the game may have left him small, unseen or without control.
    public static void WakeLink()
    {
        var m = Game.Memory;
        m.player_near_pit_state = 0;
        m.link_visibility_status = 0;
        m.link_player_handler_state = 0;
        m.link_this_controls_sprite_oam = 0;
    }
}
