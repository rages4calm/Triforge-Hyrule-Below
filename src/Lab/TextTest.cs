using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_TEXTS=ALL or 8,3: each of these finds (Treasures.At) out of floor 4's great chest, one after the other, and every text box
/// of the game that opens meanwhile. Also "container", "supplies", "arrows", "blue", "rupees5", "rupees20", "rupees50",
/// "heart": what small chests give. HB_WITH=edge:2,luck:1,coat:3: bought in the shop, from the first frame on.
internal sealed class TextTest : Part
{
    private const int Each = 420;
    private string[] _all;
    private int _k = -1, _t;
    private string _box;
    private int _open;

    public override void Load()
    {
        Game.Events.Text.Shown.Subscribe(text =>
        {
            if (Tower.Climbing)
            {
                (_box, _open) = (text.Text.Replace('\n', ' '), 0);   // (told before anybody can skip it: how long is it open?)
            }
        });
        Game.Events.Frame.Ended.Subscribe(_ => 
        {
            if (Game.Memory.main_module_index == 14 && Game.Memory.submodule_index == 2 && Lab.Has("TEXTS"))
            {
                _open++;
                Robot.Keys = _open > 90 && _open % 12 < 3 ? (int)Buttons.A : 0;   // (he has read it)
            }
        });
    }

    public override void Begin(bool resumed)
    {
        if (resumed)
        {
            return;
        }
        if (Lab.Has("HARDCLIMB"))   // HB_HARDCLIMB=1: a hard one
        {
            Tower.Climb.Notes["mode"] = (int)Mode.Hard;
        }
        foreach (string good in Lab.Text("WITH").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Tower.Climb.Notes["shop." + good.Split(':')[0]] = int.Parse(good.Split(':')[1]);
        }
    }

    public override void Frame(Floor floor)
    {
        // HB_BLOWS=frame,frame: what a hundred ordinary blows against him are worth on some floors, in hearts
        if (Lab.Text("BLOWS").Split(',').Contains(Tower.Frame.ToString()))
        {
            Tower.Say($"BLOWS frame {Tower.Frame}, lining {Wares.Lined:F3}, sword {Blows.Gift:F2}, lucky {Blows.Lucky}: " + string.Join("  ", new[] { 5, 25, 35, 45, 55, 75, 95 }.Select(f => $"floor {f}: {Enumerable.Range(0, 100).Sum(_ => Blows.AgainstLink(f, false)) / 8f}")));
        }
        if (Tower.Frame == 60 && Lab.Has("LAND"))   // HB_LAND=x,y: where does he land who falls to this tile?
        {
            int[] at = Array.ConvertAll(Lab.Text("LAND").Split(','), int.Parse);
            Tower.Say($"LAND {at[0]},{at[1]}: nearest {floor.NearestStand(at[0] * 8, at[1] * 8)}, lands {floor.Landing(at[0] * 8, at[1] * 8)}");
        }
        Step();
    }

    private void Step()
    {
        if (!Lab.Has("TEXTS") || Tower.Frame < 40)
        {
            return;
        }
        _all ??= Lab.Text("TEXTS") == "ALL" ? [.. Enumerable.Range(0, 21).Select(i => i.ToString()), "container", "supplies", "arrows", "blue", "rupees5", "rupees20", "rupees50", "heart"] : Lab.Text("TEXTS").Split(',');
        if (_t++ % Each == 0)
        {
            Tell();
            if (++_k >= _all.Length)
            {
                Robot.Finished = true;
                return;
            }
            var four = Tower[4];
            bool tool = int.TryParse(_all[_k], out int find);
            Treasures.Only = tool ? find : -1;
            int great = four.Plan.Loot.FindLastIndex(l => l.What.StartsWith("chest."));
            var plan = four.Plan.Loot[great];
            Game.Link.Bombs = 5;
            Game.Link.Arrows = 5;
            if (_all[_k] == "arrows")
            {
                Game.Items[ItemId.Bow].Give(1);
            }
            plan.What = "chest." + (tool ? "tool" : _all[_k] == "arrows" ? "supplies" : _all[_k]);
            four.Plan.Loot[great] = plan;
            four.Record.Taken = 0;
            Game.World.Rooms[four.Room].ForgetState();
            Tower.Go(4, (four.Storey.Finds[0].X + 1) * 8, (four.Storey.Finds[0].Y + 4) * 8);
        }
        Robot.Keys = _t % Each is > 60 and < 330 ? (int)(_t % Each < 76 ? Buttons.Up : _t % 16 < 4 ? Buttons.A : Buttons.None) : 0;
    }

    private void Tell()
    {
        if (_k >= 0)
        {
            string name = int.TryParse(_all[_k], out int find) ? Treasures.At(find).Name : _all[_k];
            Tower.Say($"TEXT {name}: opened {Tower[4].Record.Taken != 0}; the game's own text: {(_box == null ? "NO" : _open < 4 ? $"NO (skipped, {_open} frames)" : $"YES ({_open} frames): {_box}")}; Link {Game.Link.State}");
        }
        _box = null;
    }
}
