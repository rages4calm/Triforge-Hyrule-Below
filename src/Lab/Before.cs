using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// How the game was before a climb, to compare with how it is after it.
internal static class Before
{
    private static Dictionary<string, string> s_before;

    public static void Take() => s_before = Now();

    /// Says every difference; true: none.
    public static bool Compare()
    {
        var now = Now();
        int different = 0;
        foreach (var (name, value) in now)
        {
            if (s_before.GetValueOrDefault(name) != value)
            {
                different++;
                Tower.Say($"  DIFFERENT {name}: before {s_before.GetValueOrDefault(name)}, now {value}");
            }
        }
        Tower.Say($"END: {now.Count} things compared, {different} different");
        return different == 0;
    }

    private static Dictionary<string, string> Now()
    {
        var all = new Dictionary<string, string>();
        // every plain value of the game's rules, however deep
        Read("Rules", Game.Rules, all, 0);
        Read("Items.Functions", Game.Items.Functions, all, 0);
        all["Actors.AreHeld"] = Game.Actors.AreHeld.ToString();
        all["Time.MinutesPerFrame"] = Game.Time.MinutesPerFrame.ToString();
        var m = Game.Memory;
        all["layers"] = m.TM_copy.ToString("X2");
        all["cheat"] = m.cheatWalkThroughWalls.ToString();
        all["menu blocked"] = m.flag_block_link_menu.ToString();
        var parts = (System.Collections.IDictionary)Game.Ui.Hud.GetType().GetField("_parts", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).GetValue(Game.Ui.Hud);
        all["HUD parts moved or hidden"] = parts.Count.ToString();
        all["pose"] = $"{Game.Link.Pose} {Game.Link.PoseStep}";
        // our rooms: as if they had never been given (the engine keeps the tiles' kinds of every room in one private list)
        var kinds = (System.Collections.IDictionary)Game.World.Tiles.GetType().GetField("s_rooms", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Game.World.Tiles);
        int rooms = 0, tiles = 0;
        for (int floor = 0; floor < Rooms.Count; floor++)
        {
            var id = Rooms.Of(floor);
            if (Game.World.Rooms[id].Definition is { } room && room.Objects[0].Count > 0)
            {
                rooms++;
            }
            tiles += kinds.Contains((int)id) ? ((System.Collections.IDictionary)kinds[(int)id]).Count : 0;
        }
        all["rooms of ours"] = rooms.ToString();
        all["tiles of ours"] = tiles.ToString();
        return all;
    }

    private static void Read(string name, object thing, Dictionary<string, string> into, int deep)
    {
        if (thing == null || deep > 3)
        {
            return;
        }
        foreach (var property in thing.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || !property.CanRead)
            {
                continue;
            }
            object value;
            try
            {
                value = property.GetValue(thing);
            }
            catch (Exception)
            {
                continue;
            }
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (type.IsPrimitive || type.IsEnum || type == typeof(string))
            {
                into[$"{name}.{property.Name}"] = value?.ToString() ?? "null";
            }
            else if (type.IsClass && type.Namespace?.StartsWith("Triforge") == true && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type))
            {
                Read($"{name}.{property.Name}", value, into, deep + 1);
            }
        }
    }
}
