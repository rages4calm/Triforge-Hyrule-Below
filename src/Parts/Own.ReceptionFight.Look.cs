using Triforge.Api;

namespace HyruleBelow;

/// What is seen of the Front Desk: itself, the board on its pole, Link's ticket, what lies about, and closing time.
internal sealed partial class ReceptionFight
{
    private const uint Paper = 0xffeefcff, PaperDark = 0xffc4aeb4, Ink3 = 0xff2a1226, Amber = 0xff38aef0, Green = 0xff80d870;   // 0xAABBGGRR
    private const int FoldsAt = 54, PileAt = 89, RollsAt = 112, StopsAt = 176, GoneAt = 214;   // of its end

    private static readonly Dictionary<(int Number, bool Called), ModImage> s_tickets = new();
    private static readonly Dictionary<(string Text, uint Color), ModImage> s_digits = new();
    private static readonly Dictionary<int, ModImage> s_poles = new();
    private static ModImage[] s_balls;

    private int _flip;          // the board's number has just changed: it jumps
    private float _boardLow;    // the board's lower edge, a place of the room

    private static OwnArt Desk => OwnArt.Of("frontdesk");
    private static ModImage[] Balls => s_balls ??= [FightTools.Dot(9, PaperDark), Crumpled(0), Crumpled(1), Crumpled(0)];

    // a form, as it leaves an office most of the time
    private static ModImage Crumpled(int turn)
    {
        var px = new uint[100];
        for (int k = 0; k < 100; k++)
        {
            int x = turn == 0 ? k % 10 : 9 - k % 10, y = k / 10;
            float far = (x - 4.5f) * (x - 4.5f) + (y - 4.5f) * (y - 4.5f);
            px[k] = far > 24 ? 0 : far > 15 ? Ink3 : x + y > 11 || x - y == 1 || x + 2 * y == 9 ? PaperDark : Paper;
        }
        return new ModImage(10, 10, px);
    }

    // ---- numbers

    /// A ticket with a big number, a bite out of each side.
    private static ModImage TicketPicture(int number, bool called)
    {
        if (s_tickets.TryGetValue((number, called), out var known))
        {
            return known;
        }
        string text = number.ToString();
        int w = text.Length * 8 - 2 + 10 + (number > 999 ? 4 : 0), h = 17;
        var px = new uint[w * h];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % w, y = k / w, side = Math.Min(x, w - 1 - x), up = Math.Min(y, h - 1 - y);
            bool out_ = side == 0 && Math.Abs(y - 8) < 2;
            px[k] = out_ || side + up == 0 ? 0 : side == 0 || up == 0 || side == 1 && Math.Abs(y - 8) < 2 ? Ink3 : up == 1 || y == h - 3 ? (called ? Green : PaperDark) : called ? 0xffc8ffd8 : Paper;
        }
        int at = 5;
        for (int k = 0; k < text.Length; k++)
        {
            var small = new uint[15];
            Pixels.Small(small, 3, text[k].ToString(), 0, 0, Ink3);
            for (int i = 0; i < 60; i++)
            {
                if (small[i / 6 / 2 * 3 + i % 6 / 2] != 0)
                {
                    px[(3 + i / 6) * w + at + i % 6] = Ink3;
                }
            }
            at += 8;
            if (number > 999 && k == text.Length - 4)
            {
                (px[11 * w + at], px[12 * w + at], px[11 * w + at + 1], px[12 * w + at + 1], px[13 * w + at]) = (Ink3, Ink3, Ink3, Ink3, Ink3);
                at += 4;
            }
        }
        return s_tickets[(number, called)] = new ModImage(w, h, px);
    }

    private static ModImage DigitPicture(string text, uint color)
    {
        if (!s_digits.TryGetValue((text, color), out var known))
        {
            int w = text.Length * 6 - 1;
            var px = new uint[w * 7];
            Pixels.Digits(px, w, text, 0, 0, color);
            s_digits[(text, color)] = known = Pixels.Bigger(new ModImage(w, 7, px), 2);
        }
        return known;
    }

    private static ModImage Pole(int high)
    {
        if (!s_poles.TryGetValue(high, out var known))
        {
            var px = new uint[5 * high];
            for (int k = 0; k < px.Length; k++)
            {
                px[k] = (k % 5) switch { 0 or 4 => Ink3, 1 => 0xffa0f0ff, 2 => 0xff38aee8, _ => 0xff1e68a8 };
            }
            s_poles[high] = known = new ModImage(5, high, px);
        }
        return known;
    }

    // ---- the picture

    protected override void Paint(Floor floor)
    {
        if (Tower.Now.Playing)
        {
            _flip = Math.Max(0, _flip - 1);
        }
        Lying(floor);
        if (Dying)
        {
            PaintEnd(floor);
            return;
        }
        BossArt.Shadow(floor, X, Y - 1, Z > 4 ? 64 : 86, Z > 4 ? 16 : 14, Z > 4 ? 80 : 110);
        PaintBoard(floor, _does == Does.Opens && !_dizzy || _does == Does.Calls && Age / 12 % 2 == 0 ? "called" : IsShut || _dizzy || _does is Does.Lowers or Does.Raises ? "break" : "serving", 0);
        if (DrawerOut is > 0 and var far)
        {
            var drawer = OwnArt.Of("frontdesk_drawer");
            drawer.Draw(floor, "out", 0, X + 6 + far, Y - 2, foot: Y - 3);
            drawer.Draw(floor, "out", 0, X - 6 - far, Y - 2, flip: true, foot: Y - 3);
        }
        var (tag, age) = Pose();
        float shake = _does == Does.Rings || _does == Does.Drawers && Age < DrawersOut && Age > 8 ? Age / 2 % 2 * 2 - 1 : 0;
        Desk.Draw(floor, tag, age, X + shake, Y, Z, flash: Hurt > 18);
        Falling(floor);
        PaintTicket(floor);
    }

    private (string Tag, int Age) Pose()
    {
        if (Hurt > 6 && _does is (Does.Opens or Does.Reels))
        {
            return ("hurt", 24 - Hurt);
        }
        if (_wag > 0 && _presses.Count == 0 && _does is (Does.Sighs or Does.Calls or Does.Stamps))
        {
            return ("wag", 54 - _wag);
        }
        switch (_does)
        {
            case Does.Gives when Age < 62:
                return ("ticket", Age);
            case Does.Stamps:
            case Does.Spins:
                // its own stamp comes down when the big one does
                if (_presses.Count > 0)
                {
                    return _presses[0].Age < StampLands ? ("wind", _presses[0].Age) : ("slam", _presses[0].Age - StampLands);
                }
                return _wag > 0 ? ("wag", 54 - _wag) : ("idle", Age);
            case Does.Planes when Age < 38:
                return ("aim", Age);
            case Does.Planes when Age < 66:
                return ("throw", Age - 38);
            case Does.Calls when Age % Bothers is >= 40 and < 90 && _presses.Count > 0:
                return _presses[0].Age < StampLands ? ("wind", _presses[0].Age) : ("slam", _presses[0].Age - StampLands);
            case Does.Calls when Age % Bothers >= 90 && Age % Bothers < 128:
                return ("aim", Age % Bothers - 90);
            case Does.Drawers when Age < DrawersOut:
                return ("rattle", Age);
            case Does.Drawers when Age < DrawersIn:
                return ("push", Age - DrawersOut);
            case Does.Opens:
                return (_dizzy ? "dizzy" : "next", Age);
            case Does.Lowers:
                return ("close", Age);
            case Does.Raises:
                return ("close", Math.Max(6, 27 - Age));
            case Does.Shut:
                return ("shut", Age + 40);
            case Does.Crouches:
                return ("crouch", Age);
            case Does.Flies:
                return _home ? ("push", Age) : ("jump", Age);
            case Does.Squats:
                return ("squat", Age);
            case Does.Rings:
                return ("ring", Age);
            default:
                return ("idle", Age);
        }
    }

    // on a pole that gets shorter when the picture has no room for it: the number is always to be seen
    private void PaintBoard(Floor floor, string tag, float sunk)
    {
        float side = X + 86, foot = Y - 12, low = Math.Max(Y - Z - 46 + sunk, SeenFrom - floor.ToWorldY(0) + 82);
        _boardLow = low;
        int jump = _flip > 4 ? 2 : _flip > 0 ? 1 : 0, high = (int)(foot - Z - low) + 8;
        if (high > 0)
        {
            Game.Graphics.DrawWorldStanding(Pole(high), 0, floor.ToWorldX((int)X + 60), floor.ToWorldY((int)low - 4), floor.ToWorldY((int)foot - 1));
        }
        OwnArt.Of("frontdesk_board").Draw(floor, tag, 0, side, low, 0, foot: foot);
        if (tag == "closed")
        {
            return;
        }
        // (while it hands out a number the board says nothing new)
        var digits = DigitPicture(tag == "break" ? _minutes.ToString() : _board.ToString(), tag == "called" ? Green : _does == Does.Spins && Age % 6 < 3 ? 0xff2070b0 : Amber);
        int x = tag == "break" ? (int)side - 22 : (int)side - digits.Width / 2;
        Game.Graphics.DrawWorldStanding(digits, 0, floor.ToWorldX(x), floor.ToWorldY((int)low - 20 - jump), floor.ToWorldY((int)foot + 1));
    }

    // over Link's head; on its way to him it comes in a bow out of the desk's mouth
    private void PaintTicket(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        if (Crew.IsMany)
        {
            var holder = _holder < Crew.Count && Crew.Stands(Crew.All[_holder]) ? Crew.All[_holder] : Crew.First;
            (lx, ly) = (holder.X - floor.ToWorldX(0), holder.Y - floor.ToWorldY(0));
        }
        int number = _mine > 0 ? _mine : _does == Does.Gives && Age > 28 ? _given : 0;
        if (number == 0)
        {
            return;
        }
        bool called = _does == Does.Opens && !_dizzy;
        var picture = TicketPicture(number, called && Age / 6 % 2 == 0);
        float x = lx + 8, y = ly - 14 - (called ? Math.Abs(MathF.Sin(Age * .16f)) * 4 : 0);
        if (Math.Abs(x - X - 86) < 32 + picture.Width / 2 && y + 9 > _boardLow - 36 && y - 9 < _boardLow)
        {
            y = ly + 36;   // (over his head it would hide the board: then he holds it lower)
        }
        if (_mine == 0)
        {
            float t = Math.Min(1, (Age - 28) / 36f);
            (x, y) = (X + (x - X) * t, Y - 12 + (y - Y + 12) * t - 30 * MathF.Sin(t * MathF.PI));
        }
        Over(floor, picture, floor.ToWorldX((int)x - picture.Width / 2), floor.ToWorldY((int)y - picture.Height / 2));
    }

    // what is flat on the floor
    private void Lying(Floor floor)
    {
        foreach (var ink in _inks)
        {
            OwnArt.Of("frontdesk_ink").Lie(ink.Word, 0, ink.X, ink.Y, Math.Min(240, (420 - ink.Age) * 2));
        }
        if (Dying)
        {
            return;
        }
        var mark = OwnArt.Of("frontdesk_mark");
        foreach (var press in _presses.Where(p => p.Age < StampLands))
        {
            int grown = Math.Min(38, 6 + press.Age);
            mark.Lie("mark", press.Age, press.X, press.Y);
            BossArt.Shadow(floor, press.X, press.Y, grown, grown / 2, 60 + press.Age * 2);
        }
        if (_does == Does.Drawers && Age < DrawersOut)
        {
            mark.Lie("mark", Age, X - 68, Y - 6);
            mark.Lie("mark", Age, X + 68, Y - 6);
        }
        if (_does == Does.Flies)
        {
            mark.Lie("mark", Age, _toX - 18, _toY - 6);
            mark.Lie("mark", Age, _toX + 18, _toY - 6);
            BossArt.Shadow(floor, _toX, _toY - 4, 40 + Age, 10 + Age / 6, 70);
        }
    }

    // what stands, falls or flies
    private void Falling(Floor floor)
    {
        foreach (var ticket in _tickets)
        {
            // (after a round without the right one it helps a little)
            bool shows = _does == Does.Calls && ticket.Number == _called && _missed > 0 && Age / 8 % 2 == 0;
            var picture = TicketPicture(ticket.Number, shows);
            int up = 5 + (int)(2 * MathF.Sin(ticket.Age * .09f));
            BossArt.Shadow(floor, ticket.X, ticket.Y + 4, picture.Width, 5);
            Game.Graphics.DrawWorldStanding(picture, 0, floor.ToWorldX((int)ticket.X - picture.Width / 2), floor.ToWorldY((int)ticket.Y - 12 - up), floor.ToWorldY((int)ticket.Y));
        }
        var stamp = OwnArt.Of("frontdesk_stamp");
        foreach (var press in _presses.Where(p => p.Age >= StampFalls))
        {
            float z = press.Age < StampLands ? 16 * (StampLands - press.Age) : press.Age > StampLifts ? (press.Age - StampLifts) * (press.Age - StampLifts) : 0;
            stamp.Draw(floor, press.Age < StampLands || press.Age > StampLifts ? "fall" : "press", press.Age - StampLands, press.X, press.Y + 8, z);
        }
        var art = OwnArt.Of("frontdesk_plane");
        foreach (var plane in _planes)
        {
            BossArt.Shadow(floor, plane.X, plane.Y + 2, 14, 5);
            int way = (int)MathF.Round(plane.Way / (MathF.PI / 4)) & 7;   // 0 to the right, 2 down
            var (tag, flip) = way switch { 0 => ("e", false), 1 => ("se", false), 2 => ("s", false), 3 => ("se", true), 4 => ("e", true), 5 => ("ne", true), 6 => ("n", false), _ => ("ne", false) };
            art.Draw(floor, tag, 0, plane.X, plane.Y + 8, plane.Z, flip, foot: plane.Y + 4);
        }
    }

    // ---- closing time

    protected override bool Dies(Floor floor)
    {
        switch (Age)
        {
            case 0:
                Leave();
                (_mine, _given, Z) = (0, 0, 0);
                _dizzy = false;
                Says("It is five o'clock.", High, 50);
                break;
            case 40:
                Game.Sound.PlayEffect(SoundEffect.Switch);   // (the lamp)
                break;
            case FoldsAt:
                Says("We are closed.", 60, 110);
                Game.Sound.PlayEffect(SoundEffect.DoorShut);
                break;
            case FoldsAt + 18:
                Game.Sound.PlayEffect(SoundEffect.Crash);
                break;
            case RollsAt:
                Game.Sound.PlayEffect(SoundEffect.Pop);
                break;
            case RollsAt + 21:
                Game.Sound.PlayEffect(SoundEffect.Tink);
                break;
            case StopsAt:
                LiftSign.Ring();
                break;
        }
        if (Age < GoneAt)
        {
            return false;
        }
        // the wind takes the forms
        for (int k = 0; k < 40; k++)
        {
            float turn = k * 2.4f, fast = .4f + k % 6 * .35f;
            Motes.Add(X, Y - 4, 4 + k % 9 * 3, fast * MathF.Cos(turn) + .6f, fast * .6f * MathF.Sin(turn), .5f + k % 5 * .4f, 90, 5 + k % 3, Paper, PaperDark);
        }
        Game.Sound.PlayEffect(SoundEffect.WingFlap);
        return true;
    }

    private void PaintEnd(Floor floor)
    {
        if (Age < PileAt + 20)
        {
            PaintBoard(floor, "closed", Math.Max(0, Age - FoldsAt) * 1.6f);
        }
        BossArt.Shadow(floor, X, Y - 1, Age < PileAt ? 86 : 52, 14, 110);
        var (tag, from) = Age < FoldsAt ? ("tired", 0) : Age < PileAt ? ("fold", FoldsAt) : Age < RollsAt ? ("pile", PileAt) : ("rest", RollsAt);
        Desk.Draw(floor, tag, Age - from, X, Y);
        if (Age < RollsAt)
        {
            return;
        }
        // off the pile, one bounce, and away; it comes to rest with its last word
        float t = Math.Min(StopsAt, Age) - RollsAt, x = X + (t < 40 ? t * 1.5f : 60 + 36 * (1 - MathF.Pow(1 - (t - 40) / 24f, 2)));
        float z = t < 21 ? 30 + 1.2f * t - .126f * t * t : t < 37 ? 10 * MathF.Sin((t - 21) / 16 * MathF.PI) : 0;
        BossArt.Shadow(floor, x, Y + 5, 18, 6);
        // (at last it stands as a bell should)
        OwnArt.Of("frontdesk_bell").Draw(floor, "roll", Age >= StopsAt ? 0 : (int)t, x, Y + 6, Math.Max(0, z));
    }
}
