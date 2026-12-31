using Triforge.Api;

public sealed class OtherMod : Mod
{
    public override string Id => GetType().Assembly.GetName().Name;
    public override string Name => "Test " + Id;
    public override Version Version => new(1, 0, 0);
    public override string Author => "Crono";
    public override string Description => "Does nothing. For the tests of Hyrule Below.";
    public override void Load(ModContext context) { }
    public override void LoadServer(ModServer server) { }
}
