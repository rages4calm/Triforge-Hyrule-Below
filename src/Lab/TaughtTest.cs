using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_DUEL=1 against a boss who is ITaught: the robot does what the fight's Wish says, like somebody who has understood it,
/// a little late: it sees what he does only HB_LATE frames afterwards (12). HB_VTELL=1: what he does, in the log. HB_KIND=Rides: in this
/// state it does nothing. HB_IDLE=300: from this frame on it does nothing at all.
internal sealed class TaughtTest : Part
{
    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B;

#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new TaughtTest());
#pragma warning restore CA2255

    private readonly Queue<string> _seen = new();
    private bool _listens;
    private int? _keys;
    private int _rest, _from, _hearts, _began;
    private string _now = "";

    public override void Begin(bool resumed)
    {
        if (!_listens)
        {
            _listens = true;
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
        if (Tower.Part<HyruleBelow.Boss>() is not { Fight: ITaught fight } boss)
        {
            return;
        }
        _began = _began == 0 ? Tower.Frame : _began;
        if (boss.IsDying)
        {
            if (_now != "")
            {
                Tower.Say($"{Tower.Frame}: WON in {(Tower.Frame - _began) / 60} s with {Game.Link.Health / 8f} hearts, {Tower.Climb.Falls} falls");
            }
            _now = "";
            return;
        }
        if (fight.Now != _now || Game.Link.Health != _hearts)
        {
            if (Lab.Has("VTELL"))
            {
                Tower.Say($"{Tower.Frame}: {_now} for {Tower.Frame - _from} -> {fight.Now}, wounds {floor.Record.Wounds}, hearts {Game.Link.Health}/8, he {FightTools.Feet(floor)}");
            }
            (_now, _from, _hearts) = (fight.Now, Tower.Frame, Game.Link.Health);
        }
        _seen.Enqueue(fight.Now);
        while (_seen.Count > Lab.Number("LATE", 12))
        {
            _seen.Dequeue();
        }
        if (Lab.List("HOLD").FirstOrDefault(h => Tower.Frame >= h[0] && Tower.Frame < h[1]) is { } held)
        {
            _keys = held[2];
            return;
        }
        if (Lab.Number("IDLE", int.MaxValue) < Tower.Frame || Lab.Text("DUEL") != "1")
        {
            return;
        }
        if (floor.LinkAt.Y < 222)
        {
            // out of the hall in front of the stairs
            int off = floor.LinkAt.X - 248;
            _keys = Math.Abs(off) > 3 && floor.LinkAt.Y < 200 ? off > 0 ? Left : Right : Down;
            return;
        }
        var (fx, fy) = FightTools.Feet(floor);
        var wish = _seen.Peek() == fight.Now && !(Lab.Text("KIND") == fight.Now) ? fight.Wish(floor) : null;
        var dangers = ((BossFight)fight).Dangers(floor).ToArray();
        bool near = dangers.Any(d => FightTools.Far(fx, fy, d.X, d.Y) < d.Near);
        if (wish?.Strikes is { } at && !near)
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
        // the best of the eight ways, only over floor and round what is dangerous; without a wish back to the middle
        float toX = wish?.X ?? Math.Clamp(fx, 180, 332), toY = wish?.Y ?? Math.Clamp(fy, 300, 400);
        _keys = 0;
        if (FightTools.Far(fx, fy, toX, toY) < 5 && !near)
        {
            return;
        }
        float best = float.MaxValue;
        for (int k = 0; k < 9; k++)
        {
            int dx = k % 3 - 1, dy = k / 3 - 1;
            float x = fx + dx * 12, y = fy + dy * 12;
            if (!FightTools.IsFloor(floor, x - 7, y - 6) || !FightTools.IsFloor(floor, x + 7, y - 6) || !FightTools.IsFloor(floor, x - 7, y + 5) || !FightTools.IsFloor(floor, x + 7, y + 5))
            {
                continue;
            }
            float cost = FightTools.Far(x, y, toX, toY);
            foreach (var (px, py, wide) in dangers)
            {
                cost += Math.Max(0, wide - FightTools.Far(x, y, px, py)) * 4;
            }
            if (cost < best)
            {
                (best, _keys) = (cost, (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0));
            }
        }
    }
}
