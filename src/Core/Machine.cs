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

    /// How far the wide camera moves this frame's picture, as the engine works it out.
    public static int CameraShift()
    {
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
    public static void OpenSides(Floor floor)
    {
        const int left = 32, right = 480, top = 16, bottom = 472;
        var m = Game.Memory;
        int bx = floor.ToWorldX(0);
        int by = floor.ToWorldY(0);
        for (int a = 0; a <= 2; a += 2)
        {
            m.SetWord(0x608 + a, (ushort)(bx + right - 512));
            m.SetWord(0x60C + a, (ushort)(bx + left + 256));
            m.SetWord(0x600 + a, (ushort)(by + bottom - 512));
            m.SetWord(0x604 + a, (ushort)(by + top + 288));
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
