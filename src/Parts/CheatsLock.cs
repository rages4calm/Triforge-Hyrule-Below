using Triforge.Api;

namespace HyruleBelow;

/// No cheats in the tower. Crono's own Cheats mod (1.2.0 and later) reads the note "HyruleBelow.Climbing" before anything
/// it does, and says that it does in "Cheats.KnowsTower". Both are plain .NET types, since every mod has its own corner.
/// An older Cheats asks nobody: with that one here nobody climbs.
/// What a part changes in the game's rules it sets in Begin and again where it matters: Cheats takes its own changes away
/// on the first frame of a climb.
internal sealed class CheatsLock : Part
{
    private const string Update = "Please update the Cheats mod, or take it out: cheats do not work in the tower.";

    private bool? _old;

    public override void Load()
    {
        AppDomain.CurrentDomain.SetData("HyruleBelow.Climbing", (Func<bool>)(() => Closed));
    }

    // in the tower, on the way in, and in every file that holds a climb, from the moment it loads
    private static bool Closed => Tower.Climbing || (Game.World.Here != null || Game.World.Module == GameModule.LoadingFile) && Tower.Context.FileData.Has(Climb.Key);

    public override string Refuse(Climb climb) => IsOld ? Update : null;

    public override void Always()
    {
        Game.Memory.cheatWalkThroughWalls = 0;   // it is in the game's memory: a loaded state brings it in without any Cheats mod
        if (Game.Ui.Inspector.IsAvailable)
        {
            Tower.Climb.Helped = true;           // the game's debug mode gives all that a cheat gives
        }
    }

    // it is here, whatever its version or its file's name, and did not say that it asks
    private bool IsOld => _old ??= AppDomain.CurrentDomain.GetData("Cheats.KnowsTower") is not true && AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetType("Cheats.CheatsMod") != null);
}
