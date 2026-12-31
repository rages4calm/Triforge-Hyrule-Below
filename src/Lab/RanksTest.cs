using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RANKS=address, HB_RANKSON=1, HB_RANKPAUSE=milliseconds: the online rankings against a server of this PC (never the real one).
/// HB_RANKWIN=frame: the climb is won then (the robot does not get over the roof). HB_RANKFORGET=frame: "Delete my results".
/// HB_SHOOT=1: beside the robot's sword he shoots silver arrows all the time (are they worth as much with HB_GUESTS=1?), 2: bombs.
/// HB_RANKMODS=1: "Show my mods" is on. HB_RANKFAIR=frame: may this climb be ranked now, and would it be after a save and a start without the other mods?
internal sealed class RanksTest : Part
{
    private int _age;
    private bool _shoots;

    public override void Frame(Floor floor)
    {
        if (Lab.Number("SHOOT", 0) is > 0 and var what)
        {
            (Game.Link.Arrows, Game.Link.Bombs) = (30, 10);
            (Game.Memory.link_item_bow, Game.Memory.link_item_bombs, Game.Memory.link_num_arrows) = (4, 10, 30);
            (Game.Memory.hud_cur_item, Game.Memory.current_item_y) = what == 1 ? ((byte)1, (byte)3) : ((byte)4, (byte)1);
            if (!_shoots)
            {
                _shoots = true;
                Game.Events.Input.Read.Subscribe(input => input.Held = Tower.Frame % 80 < 45 ? input.Held & ~(Buttons.B | Buttons.A) | (Tower.Frame % 80 is > 28 and < 33 ? Buttons.Y : 0) : input.Held);
            }
        }
    }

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
            int board = (int)typeof(Ranks).GetMethod("BoardOf", own).Invoke(null, [Tower.Climb]);
            Tower.Say($"FAIR: board {board}, counts {now}, saved and without the others {Counts(saved)}; menu: {why ?? "-"} / {Why(saved) ?? "-"}");
            others.SetValue(null, was);
        }
        if (_age == Lab.Number("RANKFORGET", 0))
        {
            typeof(Ranks).GetMethod("Forget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
        }
    }
}
