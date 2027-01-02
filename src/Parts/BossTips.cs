using Triforge.Api;

namespace HyruleBelow;

/// Whoever loses to a boss is told how he is beaten: after the first time a short accident report with the one thing to know, from
/// the second time on a safety card with every step. It comes when he has come to himself and nobody is near; in the hall before
/// the boss it can be read again (A). Everybody waits while he reads.
internal sealed partial class BossTips : Part
{
    public override bool OnlyInHundred => true;

    private const string Lost = "tips.lost.", Due = "tips.due", How = "tips.how", Shown = "tips.first.";
    private const int Calm = 110;     // so many quiet frames before it opens by itself
    private const int Rest = 24;      // and so long no button counts
    private const int Hall = 206;     // (above it nobody of the bosses comes)

    private int _calm, _age, _of, _page, _pages, _pressed;
    private ushort _atX, _atY;
    private IDisposable _listening;

    public bool IsOpen => _of > 0;

    /// So often he has lost to the boss or the captain of this floor in this climb.
    public static int Losses(int floor) => Tower.Now.Climb.Notes.GetValueOrDefault(Lost + floor);

    /// How much help the words and the pictures in a fight give him: 0 none, 1 when he is stuck, 2 he has lost once, 3 more often. On
    /// the hard climb one less.
    public static int HelpOn(Floor floor)
    {
        if (floor == null || Options.Tips == Tips.Never)
        {
            return 0;
        }
        int help = 1 + Math.Min(2, Math.Max(Options.Tips == Tips.Always ? 1 : 0, Losses(floor.Number)));
        return Modes.IsHard ? Math.Max(1, help - 1) : help;
    }

    /// He is out of hearts on this floor. (Called with every loss; only a boss that still lives counts.)
    public static void LostOn(Floor floor)
    {
        var notes = Tower.Now.Climb.Notes;
        if (!s_texts.ContainsKey(floor.Number) || floor.Record.Open)
        {
            return;
        }
        notes[Lost + floor.Number] = Losses(floor.Number) + 1;
        if (notes.GetValueOrDefault(How) != (int)Tips.Never)
        {
            notes[Due] = floor.Number;
        }
    }

    public override void Begin(bool resumed)
    {
        Forget();
        // (a page that opens holds the game: what the option says is read once, and kept in the climb)
        var notes = Tower.Climb.Notes;
        if (!notes.ContainsKey(How))
        {
            notes[How] = Game.Replay.IsPlaying ? 0 : (int)Options.Tips;
        }
        _listening = Crew.Listen((input, pressed, who) =>
        {
            if (IsOpen)
            {
                _pressed |= _age > Rest && IsFrom(who) ? (int)pressed : 0;
                input.Held = Buttons.None;
            }
        });
    }

    public override void End()
    {
        Forget();
        _listening?.Dispose();
        _listening = null;
    }

    public override void Leave(Floor floor, Way way) => Forget();

    private void Forget()
    {
        if (IsOpen)
        {
            Game.Actors.AreHeld = false;
        }
        (_calm, _of, _page, _pressed) = (0, 0, 0, 0);
    }

    public override void Arrive(Floor floor, Way way)
    {
        var notes = Tower.Climb.Notes;
        if (notes.GetValueOrDefault(How) == (int)Tips.Always && s_texts.ContainsKey(floor.Number) && !floor.Record.Open && notes.TryAdd(Shown + floor.Number, 1))
        {
            notes[Due] = floor.Number;
        }
    }

    public override void Frame(Floor floor)
    {
        if (IsOpen)
        {
            _age++;
            (Game.Memory.link_x_coord, Game.Memory.link_y_coord) = (_atX, _atY);
            Turn();
            return;
        }
        var notes = Tower.Climb.Notes;
        int due = notes.GetValueOrDefault(Due);
        bool boss = CanRead(floor);
        if (due == 0 && !boss)
        {
            return;
        }
        bool calm = Game.Link.State == LinkState.Ground && Game.Link.Z <= 0 && !Quiet.IsBusy() && !Tower.Part<Complaints>().IsOpen
            && (s_texts.ContainsKey(floor.Number) && !floor.Record.Open ? floor.LinkAt.Y < Hall : !Quiet.IsFight(110));
        _calm = calm ? _calm + 1 : 0;
        if (due > 0 && _calm > Calm)
        {
            notes[Due] = 0;
            Open(due);
        }
        else if (due == 0 && _calm > 20 && !Crew.IsMany && (Tower.Pressed & Buttons.A) != 0)
        {
            Open(floor.Number);
        }
        else if (due == 0 && _calm > 20 && Crew.IsMany && Crew.One(() => (Tower.Pressed & Buttons.A) != 0) is { } asks)
        {
            Crew.As(asks, () => Open(floor.Number));
        }
    }

    // in the hall before a boss he has lost to
    private static bool CanRead(Floor floor) => s_texts.ContainsKey(floor.Number) && !floor.Record.Open && Losses(floor.Number) > 0 && Tower.Now.Climb.Notes.GetValueOrDefault(How) != (int)Tips.Never;

    private void Open(int floor)
    {
        (_of, _page, _pages, _age, _pressed) = (floor, 0, Losses(floor) > 1 ? s_texts[floor].Steps.Length : 1, 0, 0);
        (_atX, _atY) = (Game.Memory.link_x_coord, Game.Memory.link_y_coord);
        With = Crew.Now;
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    /// For the tests: how big each page gets.
    internal static void Measure()
    {
        foreach (var (floor, text) in s_texts)
        {
            var sizes = text.Steps.Prepend(text.Tip).Select(t => GeraldArt.Slip("SAFETY CARD", "1 of 3", text.Name, t, "A: close").Height);
            Tower.Say($"CARD {floor}: heights {string.Join(" ", sizes)}");
        }
    }

    // left and right turn the pages; B or Start puts it away, any other button goes on
    private void Turn()
    {
        var pressed = (Buttons)_pressed;
        _pressed = 0;
        if (pressed == Buttons.None)
        {
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if ((pressed & Buttons.Left) != 0)
        {
            _page = Math.Max(0, _page - 1);
        }
        else if ((pressed & (Buttons.B | Buttons.Start)) != 0 || ++_page >= _pages)
        {
            Forget();
            Tower.SaveSoon();
        }
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        if (IsOpen)
        {
            var text = s_texts[_of];
            bool card = Losses(_of) > 1;
            var paper = GeraldArt.Slip(card ? "SAFETY CARD" : Losses(_of) == 0 ? "PLEASE NOTE" : "ACCIDENT REPORT", _pages > 1 ? $"{_page + 1} of {_pages}" : "", text.Name, card ? text.Steps[_page] : text.Tip, _page + 1 < _pages ? "A: next   B: close" : "A: close");
            float t = Math.Min(1, _age / 9f);
            Machine.InFront(paper, 128 - paper.Width / 2, 206 - paper.Height + (int)(150 * (1 - t) * (1 - t) * (1 - t)));
        }
        else if (CanRead(floor) && _calm > 20)
        {
            var sign = GardenArt.Sign("A: how to win", Numbers.Gold);
            Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(Game.Link.X + 8 - sign.Width / 2, sign.Width), Game.Link.Y - 20, 3);
        }
    }
}

/// When a boss is explained: once he has beaten somebody, from the start, or not at all.
internal enum Tips { AfterLoss, Always, Never }
