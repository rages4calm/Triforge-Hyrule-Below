using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_DUEL=1 on floor 30: the robot plays the Cleaning Staff's tricks (VacuumFight.Wish) like somebody who has understood
/// them, a little late: it sees what he does only HB_LATE frames afterwards (12). HB_VTELL=1: what he does, in the log.
internal sealed class VacuumTest : Part
{
    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B;

#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new VacuumTest());
#pragma warning restore CA2255

    private readonly Queue<string> _seen = new();
    private bool _listens;
    private int? _keys;
    private int _rest, _from, _hearts;
    private string _now = "";

    public override void Begin(bool resumed)
    {
        if (!_listens)
        {
            _listens = true;
            // (after the lab's own: what is wished for here wins over the robot's usual ways)
            Game.Events.Input.Read.Subscribe(input =>
            {
                if (_keys is { } keys && Tower.Playing)
                {
                    input.Held = (Buttons)keys;
                }
            });
        }
    }

    public override void Frame(Floor floor)
    {
        _keys = null;
        _rest = Math.Max(0, _rest - 1);
        if (Tower.Part<HyruleBelow.Boss>().Fight is not VacuumFight fight)
        {
            return;
        }
        if (fight.Now != _now || Game.Link.Health != _hearts)
        {
            if (Lab.Has("VTELL"))
            {
                Tower.Say($"{Tower.Frame}: {_now} for {Tower.Frame - _from} -> {fight.Now}, wounds {floor.Record.Wounds}, hearts {Game.Link.Health}/8, he {floor.LinkAt}");
            }
            (_now, _from, _hearts) = (fight.Now, Tower.Frame, Game.Link.Health);
        }
        if (Lab.Has("VTELL") && Tower.Frame % 20 == 0 && fight.OpenAt is { } open)
        {
            Tower.Say($"{Tower.Frame}: open, Link {FightTools.Feet(floor)} looks {Game.Link.Facing}, the boss {open}, wish {fight.Wish(floor)}");
        }
        _seen.Enqueue(fight.Now);
        while (_seen.Count > Lab.Number("LATE", 12))
        {
            _seen.Dequeue();
        }
        if (Lab.Has("HOLD"))
        {
            return;
        }
        if (Lab.Text("DUEL") == "1" && floor.LinkAt.Y < 222)
        {
            // out of the hall in front of the stairs
            int off = floor.LinkAt.X - 248;
            _keys = Math.Abs(off) > 3 && floor.LinkAt.Y < 200 ? off > 0 ? Left : Right : Down;
            return;
        }
        if (Lab.Text("DUEL") != "1" || _seen.Peek() != fight.Now || fight.Wish(floor) is not { } wish)
        {
            return;
        }
        var (fx, fy) = FightTools.Feet(floor);
        if (wish.Strikes is { } at)
        {
            float dx = at.X - fx, dy = at.Y - fy + 4;
            var (face, key) = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? (Facing.Right, Right) : (Facing.Left, Left) : dy > 0 ? (Facing.Down, Down) : (Facing.Up, Up);
            _keys = Game.Link.Facing != face ? key : _rest == 0 ? Sword : 0;
            if (_keys == Sword)
            {
                _rest = 16;
            }
            return;
        }
        // the nearest of the eight ways to the place, only over floor and round himself
        float best = FightTools.Far(fx, fy, wish.X, wish.Y);
        if (best < 5 && !fight.Dangers(floor).Any(d => FightTools.Far(fx, fy, d.X, d.Y) < d.Near))
        {
            _keys = 0;
            return;
        }
        best = float.MaxValue;
        _keys = 0;
        for (int k = 0; k < 9; k++)
        {
            int dx = k % 3 - 1, dy = k / 3 - 1;
            float x = fx + dx * 12, y = fy + dy * 12;
            if (!FightTools.IsFloor(floor, x - 7, y - 6) || !FightTools.IsFloor(floor, x + 7, y - 6) || !FightTools.IsFloor(floor, x - 7, y + 5) || !FightTools.IsFloor(floor, x + 7, y + 5))
            {
                continue;
            }
            float cost = FightTools.Far(x, y, wish.X, wish.Y);
            foreach (var (px, py, near) in fight.Dangers(floor))
            {
                cost += Math.Max(0, near - FightTools.Far(x, y, px, py)) * 3;
            }
            if (cost < best)
            {
                (best, _keys) = (cost, (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0));
            }
        }
    }
}
