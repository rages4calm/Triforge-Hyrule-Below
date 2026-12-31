using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RANKS=address, HB_RANKSON=1, HB_RANKPAUSE=milliseconds: the online rankings against a server of this PC (never the real one).
/// HB_RANKWIN=frame: the climb is won then (the robot does not get over the roof). HB_RANKFORGET=frame: "Delete my results".
internal sealed class RanksTest : Part
{
    private int _age;

    public override void Always()
    {
        if (!Lab.Has("RANKS"))
        {
            return;
        }
        _age++;
        if (_age == Lab.Number("RANKWIN", 0))
        {
            var climb = Tower.Climb;
            climb.Highest = 100;
            climb.Frames += 200_000;
            climb.Notes["rank.at"] = (int)climb.Frames - 5000;
            for (int floor = 10; floor <= 100 && BossRush.Is; floor += 10)
            {
                climb.Of(floor).Notes["rush.won"] = 1;
                climb.Notes["rush.time." + floor] = 3000 + floor * 10;
            }
            DayTower.Finished(climb);
            Tower.Say("RANKS: (the test has won)");
        }
        if (_age == Lab.Number("RANKFORGET", 0))
        {
            typeof(Ranks).GetMethod("Forget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
        }
    }
}
