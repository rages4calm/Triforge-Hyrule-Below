using Triforge.Api;

public sealed class OtherMod : Mod
{
    public override string Id => GetType().Assembly.GetName().Name;
    public override string Name => "Test " + Id;
    public override Version Version => new(1, 0, 0);
    public override string Author => "Crono";
    public override string Description => "For the tests of Hyrule Below.";
    public override void Load(ModContext context)
    {
        // (as "Cannon": what a mod with weapons of its own does to whoever is near, ten times a second)
        if (Id != "Cannon")
        {
            return;
        }
        int frame = 0;
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (++frame % 6 != 0)
            {
                return;
            }
            foreach (var foe in Game.Actors.Enemies)
            {
                if (foe.IsAlive && System.Math.Abs(foe.X - Game.Link.X) < 60 && System.Math.Abs(foe.Y - Game.Link.Y) < 60)
                {
                    foe.Damage(24);
                    if (frame % 60 == 0 && foe.IsAlive)
                    {
                        foe.Hurt(Weapon.SilverArrow);
                    }
                }
            }
        });
    }

    public override void LoadServer(ModServer server) { }
}
