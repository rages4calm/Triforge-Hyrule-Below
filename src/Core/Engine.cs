using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// The only file that reaches past the public ways of Triforge.Api. All names it needs are looked up once, as the mod
/// loads; when one is missing (another version of Triforge), Problem says so and no climb starts.
/// Wanted from Triforge itself, so that this file can go: a room's picture from a definition, and the explosions' fix.
internal static class Engine
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static Func<RoomDefinition, (ushort[] Main, ushort[] Upper, byte[] Kinds)> s_draw;
    private static Func<RoomDefinition, (ushort[] Tiles, ushort[] Colors)> s_look;
    private static Action<ushort[], ushort[], ushort, uint[]> s_tile;
    private static object s_enemies;
    private static FieldInfo s_ownBank;
    private static Delegate s_fixed;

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

    /// A boss's explosions are sprites of type 0 (a raven) in state 4: with "sprites work anywhere" they are drawn with
    /// the raven's pictures. Here they keep the ones that are loaded. Again after every LetSpritesWorkAnywhere.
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

    private static Func<int, T> WithoutExplosions<T>(Delegate before) where T : class
    {
        var call = (Func<int, T>)before;
        return slot => Game.Memory.Get_sprite_state(slot) == 4 && Game.Memory.Get_sprite_A(slot) != 0 ? null : call(slot);
    }
}
