using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// The only file that reaches past the public ways of Triforge.Api. All names it needs are looked up once, as the mod
/// loads; when one is missing (another version of Triforge), Problem says so and no climb starts.
/// Wanted from Triforge itself, so that this file can go: a room's picture from a definition, the lamps of a room set
/// during the game, and the explosions' fix.
internal static class Engine
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static Func<RoomDefinition, (ushort[] Main, ushort[] Upper, byte[] Kinds)> s_draw;
    private static Func<RoomDefinition, (ushort[] Tiles, ushort[] Colors)> s_look;
    private static Action<ushort[], ushort[], ushort, uint[]> s_tile;
    private static Dictionary<int, ushort[]> s_lamps;
    private static object s_enemies;
    private static FieldInfo s_ownBank;
    private static Delegate s_fixed;
    private static PropertyInfo s_frameTiles, s_frameColors;

    /// Null: everything is there. Else words for the player.
    public static string Problem { get; private set; } = "Hyrule Below is not ready yet.";

    /// Looks everything up. Changes nothing.
    public static void Check()
    {
        try
        {
            var graphics = Game.Graphics;
            s_draw = Call<Func<RoomDefinition, (ushort[], ushort[], byte[])>>(graphics, "Draw");
            s_look = Call<Func<RoomDefinition, (ushort[], ushort[])>>(graphics, "Look");
            s_tile = Call<Action<ushort[], ushort[], ushort, uint[]>>(graphics, "Char");

            var host = typeof(Sprite).Assembly.GetType("Triforge.Api.ModHost") ?? typeof(Sprite).Assembly.GetType("Triforge.Modding.ModHost") ?? throw new MissingMemberException("ModHost");
            s_enemies = host.GetField("Enemies", Any)?.GetValue(null) ?? host.GetProperty("Enemies", Any)?.GetValue(null) ?? throw new MissingMemberException("ModHost.Enemies");
            s_ownBank = s_enemies.GetType().GetField("SpriteOwnBank", Any) ?? throw new MissingMemberException("SpriteOwnBank");
            s_lamps = Type.GetType("Triforge.ZeldaGame.RoomStore, Triforge.Game")?.GetField("Torches", Any)?.GetValue(null) as Dictionary<int, ushort[]> ?? throw new MissingMemberException("RoomStore.Torches");
            s_frameTiles = typeof(SpriteFrame).GetProperty("SpriteVram", Any) ?? throw new MissingMemberException("SpriteFrame.SpriteVram");
            s_frameColors = typeof(SpriteFrame).GetProperty("Colours", Any) ?? throw new MissingMemberException("SpriteFrame.Colours");
            Problem = null;
        }
        catch (Exception e)
        {
            Tower.Say("this Triforge is not the one the mod was made for: " + e.Message);
            Problem = "Hyrule Below needs an update for this version of Triforge.";
        }
    }

    private static T Call<T>(object target, string name) where T : Delegate
    {
        var wanted = typeof(T).GetMethod("Invoke").GetParameters().Select(p => p.ParameterType).ToArray();
        var method = target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance, wanted) ?? throw new MissingMethodException(target.GetType().Name, name);
        return method.CreateDelegate<T>(target);
    }

    private static bool s_songsOfTheEnd;

    /// The songs for rooms are loaded, as the game itself does it when he comes in from outside.
    public static void SongsForRooms(bool onlyAfterTheEnd = false)
    {
        if ((s_songsOfTheEnd || !onlyAfterTheEnd && Game.Memory.flag_which_music_type == 0) && SongsOfTheEnd(false))
        {
            Game.Memory.flag_which_music_type = 1;
        }
    }

    /// The songs of the end instead of those for rooms (only one of the game's sets sounds at a time), or the rooms' again.
    /// False: this Triforge has no such call.
    public static bool SongsOfTheEnd(bool on)
    {
        try
        {
            var load = Type.GetType("Triforge.ZeldaGame.Misc, Triforge.Game")?.GetMethod(on ? "LoadCreditsSongs" : "LoadDungeonSongs", Any);
            load?.Invoke(null, null);
            s_songsOfTheEnd = on && load != null;
            return load != null;
        }
        catch (Exception e)
        {
            Tower.Say("the songs could not be changed: " + e.Message);
            return false;
        }
    }

    /// A room's tiles and what each is for Link, drawn by the game's own code away from the screen. Only on the game's
    /// own thread: it borrows the game's memory.
    public static (ushort[] Tiles, byte[] Kinds) DrawRoom(RoomDefinition room)
    {
        var (main, _, kinds) = s_draw(room);
        return (main, kinds);
    }

    /// The graphics and colours of a room's look, kept by the game. Only on the game's own thread.
    public static (ushort[] Tiles, ushort[] Colors) Look(RoomDefinition room) => s_look(room);

    /// One tile of such a look as 8 x 8 pixels (0xAABBGGRR; see-through ones stay as they were). On any thread.
    public static void Tile(ushort[] tiles, ushort[] colors, ushort word, uint[] into) => s_tile(tiles, colors, word, into);

    /// All sprite tiles (video words from 0x4400 on) and the 128 sprite colours one of the game's pictures was made with.
    public static (ushort[] Tiles, ushort[] Colors) TilesOf(SpriteFrame frame) => ((ushort[])s_frameTiles.GetValue(frame), (ushort[])s_frameColors.GetValue(frame));

    /// A room's lamps. The game takes them over from the room's definition only where a dungeon is entered, and the
    /// floors are made long after that: without this a floor he comes to by the stairs has none.
    public static void SetLamps(RoomId room, IReadOnlyCollection<RoomTorch> lamps)
    {
        s_lamps[(int)room] = lamps.Select(t => (ushort)((t.Y & 63) * 128 + (t.X & 63) * 2 | (t.IsUpper ? 0x4000 : 0) | (t.IsLit ? 0x8000 : 0))).ToArray();
    }

    private static System.Collections.IList s_pieces;
    private static PropertyInfo[] s_piece;
    private static ConstructorInfo s_newPiece;

    /// Inside a look's Draw (ILook): moves the pieces the game drew of this actor, or takes one away (null), before they are
    /// drawn again. For actors that were made for a room of one screen: past its edge their pieces come in at the other side.
    public static void MovePieces(Func<int, int, int, (int X, int Y)?> to)
    {
        if (s_pieces == null)
        {
            var runner = typeof(ILook).Assembly.GetType("Triforge.Api.LookRunner");
            var piece = runner?.GetNestedType("Piece", Any);
            s_pieces = runner?.GetField("Pieces", Any)?.GetValue(null) as System.Collections.IList ?? Array.Empty<object>();
            s_piece = piece == null ? [] : new[] { "X", "Y", "Char", "Attr", "Size" }.Select(name => piece.GetProperty(name, Any)).ToArray();
            s_newPiece = piece?.GetConstructor(Any, [typeof(int), typeof(int), typeof(int), typeof(int), typeof(int)]);
        }
        if (s_newPiece == null || s_piece.Contains(null))
        {
            return;   // (another Triforge: they stay where they are)
        }
        for (int i = s_pieces.Count - 1; i >= 0; i--)
        {
            var now = s_piece.Select(part => part.GetValue(s_pieces[i])).ToArray();
            if (to((int)now[0], (int)now[1], (int)now[2]) is not { } at)
            {
                s_pieces.RemoveAt(i);
                continue;
            }
            (now[0], now[1]) = (at.X, at.Y);
            s_pieces[i] = s_newPiece.Invoke(now);
        }
    }

    /// A boss's explosions are sprites of type 0 (a raven) in state 4: with "sprites work anywhere" they are drawn with
    /// the raven's pictures. Here they (and a lifted pot) keep the ones that are loaded. Again after every LetSpritesWorkAnywhere.
    public static void FixExplosions()
    {
        if (s_ownBank?.GetValue(s_enemies) is not Delegate now || now == s_fixed)
        {
            return;
        }
        var bank = s_ownBank.FieldType.GetGenericArguments()[1];
        s_fixed = (Delegate)typeof(Engine).GetMethod(nameof(WithoutExplosions), Any).MakeGenericMethod(bank).Invoke(null, [now]);
        s_ownBank.SetValue(s_enemies, s_fixed);
    }

    // A pot he lifts has no pictures of its own either: it would get those of the nearest foe, and where that one lives
    // outdoors a bush is in the pot's place.
    private const int Carried = 0xEC;

    private static Func<int, T> WithoutExplosions<T>(Delegate before) where T : class
    {
        var call = (Func<int, T>)before;
        return slot => Game.Memory.Get_sprite_state(slot) == 4 && Game.Memory.Get_sprite_A(slot) != 0 || Game.Memory.Get_sprite_type(slot) == Carried ? null : call(slot);
    }
}
