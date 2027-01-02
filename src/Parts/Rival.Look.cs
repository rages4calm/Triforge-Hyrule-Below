using Triforge.Api;

namespace HyruleBelow;

/// What is seen of them. (Pictures only: nothing in here changes the game or a note.)
internal sealed partial class Rival
{
    private static readonly uint s_rope = GardenArt.C(236, 224, 200), s_ropeDark = GardenArt.C(92, 64, 56);
    private static readonly Dictionary<(string, int, int, bool), ModImage> s_cut = new();
    private static ModImage s_line;

    private static OwnArt Self => OwnArt.Of(Note(Bitten) > 0 ? "rival_bitten" : "rival");

    public override void Always()
    {
        if (_meet == Meet.None || Tower.Here is not { } floor || Tower.Riding || Tower.Stage)
        {
            return;
        }
        switch (_meet)
        {
            case Meet.Hello or Meet.Last:
                Person(floor, "stand", _x, _y);
                break;
            case Meet.Flag:
                OwnArt.Of("rival_flag").Draw(floor, "wave", Tower.Frame, _x, _y);
                if (Crew.Is(static (on, me) => IsClose(on, me._x, me._y, 40, 36), floor, this) && Tower.Playing && !Quiet.IsBusy())
                {
                    var lines = Note(Kind) > 0 && floor.Number > 64 ? RivalLines.KindFlags : RivalLines.Flags;
                    var board = GeraldArt.Board(string.Format(lines[FlagText(lines.Length)], floor.Number).Split('|'));
                    var (left, top, _) = Over(floor, board, _x, _y, 36);
                    ToRead(board, left, top);
                }
                break;
            case Meet.Stairs when _phase > 0:
                OnStairs(floor);
                break;
            case Meet.Falls when _phase > 0:
                InTheAir(floor);
                break;
            case Meet.Owes:
                OwnArt.Of("rival_iou").Draw(floor, _phase == 0 ? "owed" : "empty", Tower.Frame, _x, _y);
                break;
            case Meet.Stuck when _phase == 0:
                OwnArt.Of("rival_stuck").Draw(floor, _act ?? (_text != null ? "kick" : "rest"), _act != null ? _actAge : Tower.Frame, _x - 4, _y);
                break;
            case Meet.Stuck:
                OwnArt.Of("rival_iou").Draw(floor, "empty", 0, _x, _y);
                Person(floor, "stand", _x - 34, _y + 2);
                break;
            case Meet.Podium:
                Ceremony(floor);
                break;
            case Meet.Rests or Meet.Lawn when _seat == 1:
                float t = 1 - _age / (float)Rope;
                int high = (int)(190 * t);
                Line(floor, _x, _y - high - 40, 200);
                Self.Draw(floor, "climb", _age, _x, _y, high);
                break;
            case Meet.Rests or Meet.Lawn when _seat == 2:
                Person(floor, _meet == Meet.Lawn ? "happy" : Note(Result) == 1 || _act == null && _phase == 2 ? "sulk" : "sit", _x, _y);
                break;
        }
        if (_text != null && Tower.Playing && _meet != Meet.Falls)
        {
            int up = _meet switch { Meet.Podium => 78, Meet.Owes => 36, Meet.Stuck when _phase == 0 => 58, _ => 54 };
            int x = _meet == Meet.Stuck && _phase == 1 ? _x - 34 : _x;
            var plain = GeraldArt.Bubble(_text, false);
            var (left, top, below) = Over(floor, plain, x, _y, up);
            // (its tail points at them, wherever the bubble had to go)
            int most = plain.Width / 2 - 8, tail = Math.Clamp((floor.ToWorldX(x) - left - plain.Width / 2) / 4 * 4, -most, most);
            ToRead(GeraldArt.Bubble(_text, below, tail), left, top);
        }
    }

    // each flag another text, in this tower's order
    private int FlagText(int of) => (s_slots.Take(_which).Count(s => s.What == Meet.Flag) + Chance("flags").Below(of)) % of;

    private bool Speaks => _text != null && _textAge < _text.Length * 2;

    private void Person(Floor floor, string calm, int x, int y, int z = 0)
    {
        bool sits = calm is "sit" or "sulk";
        string tag = _act ?? (Speaks ? sits ? calm == "sulk" ? "sulk" : "sittalk" : "talk" : calm);
        Self.Draw(floor, tag, _act != null ? _actAge : Speaks ? _textAge : Tower.Frame, x, y, z, !_right);
    }

    // in front of everything that stands around, the lift's board too: its foot is said to be far below
    private static void ToRead(ModImage image, int x, int y) => Game.Graphics.DrawWorldStanding(image, 0, x, y, y + 400, 3);

    // where a bubble goes: over them; under them where the hearts would hide it, and then beside Link, not on him
    private (int Left, int Top, bool Below) Over(Floor floor, ModImage image, int x, int y, int up)
    {
        int wx = floor.ToWorldX(x), left = wx - image.Width / 2, top = floor.ToWorldY(y - up) - image.Height;
        bool below = top - Machine.Top < 50;
        if (below)
        {
            top = floor.ToWorldY(y + 5);
            var (link, linkY) = Crew.IsMany && _who < Crew.Count ? (Crew.All[_who].X, Crew.All[_who].Y) : (Game.Link.X, Game.Link.Y);   // (whom they talk to)
            int most = image.Width / 2 - 10;
            if (link + 18 > left && link - 2 < left + image.Width && linkY + 24 > top && linkY < top + image.Height)
            {
                int aside = link + 8 > wx ? Math.Max(-most, link - 4 - left - image.Width) : Math.Min(most, link + 20 - left);
                left += aside;
                if (link + 16 > left && link < left + image.Width)
                {
                    (left, top) = (left - aside, linkY + 27);   // (he stands right under them)
                }
            }
        }
        return (Machine.KeepIn(left, image.Width), top, below);
    }

    // a rope from here, so long, upwards
    private static void Line(Floor floor, int x, int foot, int length)
    {
        if (s_line == null)
        {
            var px = new uint[3 * 8];
            for (int k = 0; k < px.Length; k++)
            {
                px[k] = k % 3 != 1 || k / 3 % 4 == 3 ? s_ropeDark : s_rope;
            }
            s_line = new ModImage(3, 8, px);
        }
        for (int y = 0; y < length; y += 8)
        {
            Game.Graphics.DrawWorldInFront(s_line, 0, floor.ToWorldX(x - 1), floor.ToWorldY(foot - y - 8), 2);
        }
    }

    private void OnStairs(Floor floor)
    {
        if (_phase < 3)
        {
            Person(floor, _phase == 2 && _age > 40 ? "walk" : "stand", _x, _y);
            return;
        }
        // up the steps, or up the shut wall over them; what is above its edge is not seen
        int edge = Edge(floor);
        bool rope = !floor.Record.Open;
        var self = Self;
        string tag = rope ? "climb" : "up";
        int top = _y - self.Height + self.FootUp, hidden = Math.Clamp(edge - top, 0, self.Height - 1);
        int frame = self.At(tag, _age);
        if (!s_cut.TryGetValue((tag, frame, hidden, Note(Bitten) > 0), out var part))
        {
            s_cut[(tag, frame, hidden, Note(Bitten) > 0)] = part = new ModImage(self.Width, self.Height - hidden, self.Pixels(tag, _age)[(hidden * self.Width)..]);
        }
        Game.Graphics.DrawWorldStanding(part, 0, floor.ToWorldX(_x - self.Width / 2), floor.ToWorldY(top + hidden), floor.ToWorldY((Storeys.Top + 7) * 8));
    }

    private void InTheAir(Floor floor)
    {
        bool glides = Glides;
        var art = glides ? OwnArt.Of("rival_tent") : Self;
        var view = Tower.View;
        // (they stay over the same spot of open air while they get smaller, a little further out than the hole that was looked for: straight down they would vanish behind the tower at once)
        float z = Deep(_age), d = 1 + z / view.F, high = z < 0 ? z * z / 230 : 0;
        int aside = Game.Graphics.View.Current.Sides > 0 ? 10 : -6;   // (in 4:3 there is only a strip of air: rather a little behind the tower)
        float x = _x + (_x < 256 ? -aside : aside) + floor.OffX, y = _y + floor.OffY - high, eye = view.CamY + view.Vp;
        view.Things.Add(new(art.Pixels(glides ? "glide" : "fall", _age), art.Width, art.Height, view.CamX + (x - view.CamX) * d - art.Width / 2, eye + (y - eye) * d - art.Height / 2, z, 1, Math.Clamp((int)z / 5, 0, 150), 0xffd8c8b8));
        if (_text == null || z < -60 || !Tower.Playing)
        {
            return;
        }
        // their words go along as long as they can be read
        var sign = GardenArt.Sign(_text, Numbers.Gold);
        int top = floor.ToWorldY(_y - (int)high - (int)(art.Height / 2 / d)) - sign.Height - 2, eyes = Machine.Top;
        ToRead(sign, Machine.KeepIn(floor.ToWorldX(_x) - sign.Width / 2, sign.Width), Math.Clamp(top, eyes + 54, eyes + 178));
    }

    private void Ceremony(Floor floor)
    {
        OwnArt.Of("rival_podium").Draw(floor, Shares ? "shared" : "second", 0, _x, _y);
        var pot = GeraldArt.GiftPot;
        Game.Graphics.DrawWorldStanding(pot, 0, floor.ToWorldX(_x + 22 - pot.Width / 2), floor.ToWorldY(_y - 11 - pot.Height), floor.ToWorldY(_y) + 1);
        string tag = _act ?? (Speaks ? "talk" : "stand");
        Self.Draw(floor, tag, _act != null ? _actAge : Tower.Frame, _x, _y - 21, 0, true, foot: _y + 2);
        if (_medal > 0)
        {
            var medal = OwnArt.Of("rival_medal");
            var (lx, ly) = Crew.IsMany && _who < Crew.Count ? (Crew.All[_who].X - floor.ToWorldX(0), Crew.All[_who].Y - floor.ToWorldY(0)) : floor.LinkAt;
            int rise = Math.Min(12, 210 - _medal);
            medal.Over(floor, "medal", 0, lx + 8, ly - rise + (_medal / 20 & 1));
        }
    }
}
