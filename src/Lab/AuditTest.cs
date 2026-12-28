using Triforge.Api;

namespace HyruleBelow
{
    internal sealed partial class AuditFight
    {
        /// For the robot: would Link, with his feet there so many frames from now, be hurt? It knows what a player sees.
        public bool Hurts(Floor floor, float x, float y, int ahead)
        {
            foreach (var bill in _bills)
            {
                float t = ahead - Math.Max(0, bill.Waits - bill.Age);
                if (bill.Dx != 0 && Math.Abs(bill.X + bill.Dx * ahead - x) < 15 && Math.Abs(bill.Y + bill.Dy * ahead - y + 4) < 14
                    || bill.Dx == 0 && t > 0 && FightTools.Far(bill.X, bill.Y, x, y) < 24)
                {
                    return true;
                }
            }
            if (_gifts.Exists(g => g.Age + ahead is >= Marked - 3 and < Marked + 7 && FightTools.Far(g.X, g.Y, x, y - 2) < 24))
            {
                return true;
            }
            if (_lines.Exists(l => l.Age + ahead > LineWaits && Math.Abs(l.X + l.Dx * Math.Max(0, ahead - Math.Max(0, LineWaits - l.Age)) - x) < 11 && Math.Abs(y - 4 - l.GapY) > Gap - 8))
            {
                return true;
            }
            if (_voidAge is > 0 and < 70 && _voidAge + ahead > 50 && _voids.Exists(v => x > v.X - 10 && x < v.X + 42 && y > v.Y - 6 && y < v.Y + 42))
            {
                return true;
            }
            if (_handAge > 0 && _handAge + ahead > HandWaits - 6 && _handAge < HandWaits + HandRuns)
            {
                float turn = _hand + _handSign * HandTurns * Math.Max(0, ahead - Math.Max(0, HandWaits - _handAge));
                if (OnTheHand(x, y - 3, turn) || OnTheHand(x, y - 3, turn + _handSign * .1f))
                {
                    return true;
                }
            }
            if (_does == Does.Whips && Age + ahead is > Burning - 4 and < Rolled)
            {
                float way = _whipFrom + _swing * .62f * MathF.Sin(Math.Max(0, Age + ahead - Burning) * MathF.PI * 1.5f / (Rolled - Burning));
                for (int k = 0; k < Stamps; k++)
                {
                    var (sx, sy) = OnTheReceipt(FirstStamp + k * StampStep, way);
                    if (FightTools.Far(sx, sy, x, y - 2) < 19)
                    {
                        return true;
                    }
                }
            }
            if (_forms.Exists(f => !f.Back && (f.Age >= Shown || ahead > Shown + 6 - f.Age) && Math.Abs(f.X + f.Dx * ahead - x) < 25 && Math.Abs(f.Y + f.Dy * ahead - y + 4) < 17))
            {
                return true;
            }
            if (_does is Does.Hangs && _lasts - Age + 12 < ahead + 5 || _does is Does.Falls && 12 - Age < ahead + 5 || _does is Does.Lands && Age + ahead < 6)
            {
                var (wide, high) = Ring;
                float dx = (x - X) / (wide + 6), dy = (y - Y) / (high + 6);
                if (dx * dx + dy * dy < 1)
                {
                    return true;
                }
            }
            if (_does is Does.Aims && _lasts - Age < ahead + 4 || _does is Does.Darts)
            {
                float along = (x - X) * _dx + (y - Y) * _dy, beside = Math.Abs((x - X) * _dy - (y - Y) * _dx);
                if (along > -10 && beside < 24)
                {
                    return true;
                }
            }
            return Bites && Math.Abs(x - X) < Flesh.Wide / 2f + 12 && Math.Abs(y - 4 - Y + 6) < 18;
        }

        /// Where he should be now: at a form to strike it back, else at a coin, else a place that is good for what comes.
        public (float X, float Y, bool Strike)? Wish(Floor floor, float x, float y)
        {
            var form = _forms.Where(f => !f.Back && f.Age > Shown - 8).OrderBy(f => FightTools.Far(f.X, f.Y, x, y)).FirstOrDefault();
            if (form != null)
            {
                return (form.X, form.Y, form.IsWrong);
            }
            if (Target(floor) is { } target)
            {
                return (target.X, target.Y, true);
            }
            var coin = _coins.Where(c => !c.Back && c.Age > 20).OrderBy(c => FightTools.Far(c.X, c.Y, x, y)).FirstOrDefault();
            return coin != null ? (coin.X, coin.Y, false) : null;
        }

        public string Told => $"{_does} {Age} part {_part} left {Left} item {_item} size {Size} held {Tower.Now.Climb.Notes.GetValueOrDefault(Held)} rupees {Game.Link.Rupees} hearts {Game.Memory.link_health_current / 8f} at {X:0},{Y:0} link {floorPlace()}";

        private static string floorPlace() => Tower.Now.Here is { } floor ? floor.LinkAt.ToString() : "-";
    }
}

namespace HyruleBelow.Lab
{
    /// HB_AUDIT=1: the robot plays Count Taxula as somebody does who has understood him: it looks a second ahead, thinks
    /// anew only every few frames (HB_SLOW=n), and strikes what should be struck. HB_RUPEES, HB_FOES, HB_FALLS,
    /// HB_LOSSES, HB_HOURS: the numbers of the climb. HB_TELLS=n: a line every n frames.
    internal sealed class AuditTest : Part
    {
        private int _keys, _next, _rest, _start, _low;
        private bool _won;

        public override void Arrive(Floor floor, Way way)
        {
            if (floor.Number != 90 || Lab.Text("AUDIT") == "")
            {
                if (_start > 0)
                {
                    Tower.Say($"MONEY on floor {floor.Number} by {way}: rupees {Game.Link.Rupees}, held {Tower.Climb.Notes.GetValueOrDefault("audit.held")}, purse {Tower.Climb.Purse?.Rupees ?? 0}");
                }
                return;
            }
            if (_start == 0)
            {
                _start = Tower.Frame;
                _low = 999;
                var climb = Tower.Climb;
                Game.Link.Rupees = Lab.Number("RUPEES", 431);
                (climb.Foes, climb.Falls, climb.Losses) = (Lab.Number("FOES", 312), Lab.Number("FALLS", 7), Lab.Number("LOSSES", 2));
                climb.Frames = Lab.Number("HOURS", 6) * 216000L + 43200;
            }
            Tower.Say($"AUDIT arrives by {way} at {Tower.Frame}, rupees {Game.Link.Rupees}, hearts {Game.Memory.link_health_current / 8f}");
        }

        public override void Hurt(DamageArgs blow)
        {
            if (Tower.Part<Boss>().Fight is AuditFight fight)
            {
                Tower.Say($"AUDIT hurt {blow.Amount / 8f} at {Tower.Frame}: {fight.Told}");
            }
        }

        private int _held;

        // HB_WRITE=1: once he has had the money for a second, the climb is written as on a staircase (then end the game and start it
        // again). HB_COUNT=n: every n frames, what Link has and what he holds.
        private void Count()
        {
            if (Tower.Climb is not { } climb)
            {
                return;
            }
            int held = climb.Notes.GetValueOrDefault("audit.held");
            if (Lab.Has("WRITE") && held > 0 && ++_held == 60)
            {
                Tower.Part<Files>().SaveNow();
                Tower.Say($"MONEY written: rupees {Game.Link.Rupees}, held {held}, together {Game.Link.Rupees + held}");
            }
            if (Lab.Number("COUNT", 0) is > 0 and var every && Tower.Frame % every == 0)
            {
                Tower.Say($"MONEY counted on floor {Tower.Here?.Number}: rupees {Game.Link.Rupees}, held {held}");
            }
        }

        public override void Always()
        {
            Count();
            if (Tower.Riding && _start > 0 && !_won && Tower.Climb.Losses > Lab.Number("LOSSES", 2))
            {
                _won = true;
                Tower.Say($"AUDIT RESULT: LOST after {(Tower.Frame - _start) / 60} s, {Tower.Here?.Record.Wounds ?? Tower.Climb.Of(90).Wounds} blows");
                Robot.Finished = !Lab.Has("STAY");
            }
        }

        public override void Frame(Floor floor)
        {
            if (Lab.Text("AUDIT") == "" || floor.Number != 90)
            {
                return;
            }
            var fight = Tower.Part<Boss>().Fight as AuditFight;
            if (fight != null && Lab.Number("TELLS", 0) is > 0 and var every && Tower.Frame % every == 0)
            {
                Tower.Say($"AUDIT {Tower.Frame}: {fight.Told}");
            }
            if (floor.Record.Open && !_won)
            {
                _won = true;
                Tower.Say($"AUDIT RESULT: WON after {(Tower.Frame - _start) / 60} s, hearts {Game.Memory.link_health_current / 8f} of {Game.Memory.link_health_capacity / 8}, falls {Tower.Climb.Falls - Lab.Number("FALLS", 7)}, rupees {Game.Link.Rupees}, held {Tower.Climb.Notes.GetValueOrDefault("audit.held")}");
            }
            // the money: HB_AGAIN=n: everything begins again in this room at that frame, as after a load; HB_ENDS=n: the climb ends
            // there; HB_WALKOFF=n: he walks over the edge
            if (Tower.Frame == Lab.Number("AGAIN", -1))
            {
                Tower.Say($"MONEY before: {fight?.Told}");
                Tower.Part<Boss>().Ready(floor);
                Tower.Say($"MONEY begun again: rupees {Game.Link.Rupees}, held {Tower.Climb.Notes.GetValueOrDefault("audit.held")}");
            }
            if (Tower.Frame == Lab.Number("ENDS", -1))
            {
                var climb = Tower.Climb;
                Tower.End();
                Tower.Say($"MONEY the climb has ended: rupees {Game.Link.Rupees}, held {climb.Notes.GetValueOrDefault("audit.held")}");
                return;
            }
            if (Lab.Number("WALKOFF", -1) is > 0 and var off && Tower.Frame >= off)
            {
                Robot.Keys = (int)Buttons.Left;
                return;
            }
            // HB_IDLE=1: he walks onto the platform and then does nothing at all
            if (Lab.Has("IDLE"))
            {
                var place = FightTools.Feet(floor);
                Robot.Keys = Tower.Frame > 260 ? 0 : (place.Y < 330 ? (int)Buttons.Down : 0) | (place.X > 262 ? (int)Buttons.Left : 0);
                return;
            }
            if (Lab.Text("DUEL") == "" || fight == null || Tower.Part<Boss>().IsDying)
            {
                return;
            }
            _rest = Math.Max(0, _rest - 1);
            var (lx, ly) = FightTools.Feet(floor);
            if (ly < 232)
            {
                Robot.Keys = (int)Buttons.Down | (lx < 250 ? (int)Buttons.Right : lx > 262 ? (int)Buttons.Left : 0);
                return;
            }
            var wish = fight.Wish(floor, lx, ly);
            if (wish is { } at)
            {
                float dx = at.X - lx, dy = at.Y - ly + 6;
                bool side = Math.Abs(dx) > Math.Abs(dy);
                bool form = fight.Target(floor) == null;
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < (form ? 40 : 30) && Math.Min(Math.Abs(dx), Math.Abs(dy)) < (form ? 26 : 14) && (at.Strike || form && fight.Hurts(floor, lx, ly, 14)))
                {
                    int face = (int)(side ? dx > 0 ? Buttons.Right : Buttons.Left : dy > 0 ? Buttons.Down : Buttons.Up);
                    var facing = side ? dx > 0 ? Facing.Right : Facing.Left : dy > 0 ? Facing.Down : Facing.Up;
                    Robot.Keys = Game.Link.Facing != facing ? face : _rest == 0 ? face | (int)Buttons.B : 0;
                    _rest = Game.Link.Facing == facing && _rest == 0 ? 17 : _rest;
                    return;
                }
            }
            if (_next-- <= 0)
            {
                _next = Lab.Number("SLOW", 12);
                _keys = Best(floor, fight, lx, ly, wish is { } w ? (w.X, w.Y + (w.Strike && Math.Abs(w.X - lx) < 26 ? 22 * Math.Sign(ly - w.Y) : 0)) : (256, 372));
            }
            Robot.Keys = _keys;
        }

        // which of the nine ways is safe for a second, and then: which brings him nearer
        private static int Best(Floor floor, AuditFight fight, int lx, int ly, (float X, float Y) to)
        {
            int best = 0;
            float most = float.MinValue;
            for (int k = 0; k < 9; k++)
            {
                int dx = k % 3 - 1, dy = k / 3 - 1;
                float worth = 0;
                foreach (int walks in new[] { 12, 26, 54 })
                {
                    float speed = dx != 0 && dy != 0 ? 1.06f : 1.5f, value = 0, x = lx, y = ly;
                    for (int ahead = 1; ahead <= 60; ahead++)
                    {
                        if (ahead <= walks)
                        {
                            (x, y) = (x + dx * speed, y + dy * speed);
                        }
                        if (ahead % 3 != 0)
                        {
                            continue;
                        }
                        if (!FightTools.IsFloor(floor, x - 9, y - 4) || !FightTools.IsFloor(floor, x + 9, y - 4) || !FightTools.IsFloor(floor, x, y + 8) || y < 222)
                        {
                            value -= 3000;
                            break;
                        }
                        if (fight.Hurts(floor, x, y, ahead))
                        {
                            value -= 1000 - ahead * 9;
                            break;
                        }
                    }
                    value -= FightTools.Far(x, y, to.X, to.Y) + (k == 4 ? 0 : 2);
                    worth = walks == 12 ? value : Math.Max(worth, value);
                }
                if (worth > most)
                {
                    (most, best) = (worth, (dx < 0 ? (int)Buttons.Left : dx > 0 ? (int)Buttons.Right : 0) | (dy < 0 ? (int)Buttons.Up : dy > 0 ? (int)Buttons.Down : 0));
                }
            }
            return best;
        }
    }
}
