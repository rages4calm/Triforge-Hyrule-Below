using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RANKS=address, HB_RANKSON=1, HB_RANKPAUSE=milliseconds: the online rankings against a server of this PC (never the real one).
/// HB_RANKWIN=frame: the climb is won then (the robot does not get over the roof). HB_RANKFORGET=frame: "Delete my results".
/// HB_RANKMODS=1: "Show my mods" is on. HB_RANKFAIR=frame: may this climb be ranked now, and would it be after a save and a start without the other mods?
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
        if (_age == Lab.Number("RANKFAIR", 0))
        {
            const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            bool Counts(Climb climb) => (bool)typeof(Ranks).GetMethod("Counts", own).Invoke(null, [climb]);
            var others = typeof(Ranks).GetField("s_mods", own);
            var (was, now) = (others.GetValue(null), Counts(Tower.Climb));
            string Why(Climb climb) => (string)typeof(Ranks).GetMethod("Why", own).Invoke(null, [climb]);
            string why = Why(Tower.Climb);
            others.SetValue(null, Array.CreateInstance(others.FieldType.GetElementType(), 0));
            var saved = Climb.FromText(Tower.Climb.ToText());
            Tower.Say($"FAIR: counts {now}, saved and without the others {Counts(saved)}; menu: {why ?? "-"} / {Why(saved) ?? "-"}");
            others.SetValue(null, was);
        }
        if (_age == Lab.Number("RANKFORGET", 0))
        {
            typeof(Ranks).GetMethod("Forget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
        }
    }
}
