using Triforge.Api;

namespace HyruleBelow;

/// Hyrule Below: a tower of 100 random floors with the real Hyrule below it. A mode of its own: until a climb starts, this
/// mod only waits (each part's Load says for what).
public sealed class HyruleBelowMod : Mod
{
    public override string Id => "HyruleBelow";
    public override string Name => "Hyrule Below";
    public override Version Version => new(2, 0, 0);
    public override string Author => "Crono";
    public override string Description => "Climb a tower of 100 floors that is new every time, with the real Hyrule far below you. Or own one: build it, rent it out, share it. One to four players. Start a new game file to choose it; your adventure stays as it is. It goes on the Internet only for online rankings, if you turn them on, and for the seven letters of a tower, when you press the button.";
    public override string Website => "https://github.com/rages4calm/Triforge-Hyrule-Below";

    /// For one player.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext context)
    {
        Tower.Now.Context = context;
#if LAB
        Lab.Lab.Load();
#endif
        Parts.Load();
    }

    /// The game saves, or a save state is made.
    public override void OnSaving(ModFileData data) => Tower.Now.Part<Files>().OnSaving(data);
}
