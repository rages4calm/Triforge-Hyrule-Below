using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// The robot against the Saturday Knight (HB_DUEL): Duel strikes when he is open; where to stand while he is not, the fight
/// says (DiscoFight.Stands), and this walks there. HB_WRONG=1: he only walks out of the hall and then stands still while he is closed. HB_DISCO=1: it
/// writes down what he does. HB_CLUMSY=n: n of a hundred times he gets it wrong, and he is a sixth of a second later than the good one. It enters itself in the list of parts, so that the others need not know of it.
internal sealed class DiscoTest : Part
{
#pragma warning disable CA2255   // (the lab build is no library)
    [ModuleInitializer]
    internal static void Enter() => Parts.All.Add(new DiscoTest());
#pragma warning restore CA2255

    private int _hearts;
    private bool _fooled;
    private (int Does, int Age) _doing;
    private readonly Dice _dice = new();
    private readonly Queue<(float X, float Y)?> _late = new();

    public override void Always()
    {
        if (!Tower.Playing || Tower.Here is not { } floor || Tower.Part<Boss>()?.Fight is not DiscoFight fight || Lab.Text("DUEL") == "")
        {
            return;
        }
        int hearts = Game.Memory.link_health_current;
        if (hearts < _hearts)
        {
            Tower.Say($"  {Tower.Frame}: -{(_hearts - hearts) / 8f} hearts, {hearts / 8f} left, {fight.Tells}");
        }
        _hearts = hearts;
        if (Lab.Has("DISCO") && Tower.Frame % 30 == 0)
        {
            Tower.Say($"  {Tower.Frame}: {fight.Tells}, Link at {FightTools.Feet(floor)}");
        }
        int clumsy = Lab.Number("CLUMSY", 0);
        if (fight.Doing.Does != _doing.Does || fight.Doing.Age < _doing.Age)
        {
            _fooled = _dice.Next(100) < clumsy;
        }
        _doing = fight.Doing;
        var place = fight.Stands(floor, _fooled);
        if (clumsy > 0)
        {
            _late.Enqueue(place);
            place = _late.Count > 10 ? _late.Dequeue() : null;
        }
        if (fight.Target(floor) != null)
        {
            return;
        }
        var (fx, fy) = FightTools.Feet(floor);
        if (fy < 226)
        {
            Robot.Keys = Guides.Steer(floor, 256, 250, null);   // (out of the hall)
            return;
        }
        if (Lab.Has("WRONG") || place is not var (x, y))
        {
            Robot.Keys = 0;
            return;
        }
        float dx = Math.Clamp(x, 106, 406) - fx, dy = Math.Clamp(y, 218, 454) - fy;
        // round him, not through him
        var (bx, by) = fight.At;
        float ax = fx - bx, ay = fy - by, near = MathF.Sqrt(ax * ax + ay * ay), far = MathF.Sqrt(dx * dx + dy * dy);
        if (near < 46 && far > 6 && dx * ax + dy * ay < 0)
        {
            float side = dx * -ay + dy * ax >= 0 ? 1 : -1;
            (dx, dy) = (-ay * side + ax * .5f, ax * side + ay * .5f);
        }
        Robot.Keys = (int)((dx > 2 ? Buttons.Right : dx < -2 ? Buttons.Left : 0) | (dy > 2 ? Buttons.Down : dy < -2 ? Buttons.Up : 0));
    }
}
