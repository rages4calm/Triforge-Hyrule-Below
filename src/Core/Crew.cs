using Triforge.Api;

namespace HyruleBelow;

/// The Links who climb: one, or up to four (players of this device, of others on the network, and those the computer plays).
/// Game.Link is one of them at a time: in an event about a Link the one it happens to, else the one the game follows.
/// Everything that looks for Link by itself (a trap, a boss's aim, a plate) asks here.
internal static class Crew
{
    /// Everybody, those who lie there or watch too. One player alone: a list of one.
    public static IReadOnlyList<LinkPlayer> All => Game.Players.Links;

    public static bool IsMany => Game.Players.Links.Count > 1;

    /// Those who stand.
    public static IEnumerable<LinkPlayer> Standing => Game.Players.Links.Where(p => !p.IsDown);

    /// The one standing nearest to this world place: who a foe goes for.
    public static LinkPlayer Nearest(int worldX, int worldY) => Game.Players.Nearest(worldX, worldY);

    /// Does something to everybody who stands: Game.Link is each of them in turn.
    public static void Each(Action<PlayerCharacter> what)
    {
        if (!IsMany)
        {
            what(Game.Link);
            return;
        }
        foreach (var player in Standing.ToArray())
        {
            player.Do(what);
        }
    }

    /// The first one standing of whom this is true; null: nobody.
    public static LinkPlayer Any(Func<LinkPlayer, bool> what) => Standing.FirstOrDefault(what);
}
