using Microsoft.Xna.Framework;
using Triforge.Api;

namespace HyruleBelow;

/// Gerald outside of the picture. Once, in a garden, he looks round its edge and asks whether he may play out there; the
/// answer is a nod or a shake of the head, so nobody is held up and the climb is the same whatever the answer is. With a yes
/// he rings now and then from a small window of his own beside the game, says a line or two and hangs up; and Crooked may
/// hang the picture crooked. All of it is for a laugh: nothing here is read by anything that counts.
internal sealed class GeraldCalls : Part
{
    private const int Apart = 8, OneIn = 8;   // floors between two calls, and how many of the others he rings on: about one in fifteen

    private readonly Dice _dice = new();

    // ---- with his leave

    private const int Knocks = 70, Opens = 250, Waits = 1500;

    private int _peek, _calm, _nods, _shakes, _since, _gone;
    private int _nodder;   // with several: the one who answers
    private Buttons _last;
    private string _reply;

    /// For the tests: as if windows could be opened here.
    public static bool Pretend { get; set; }

    /// For the tests: he rings on every floor.
    public static bool Always_ { get; set; }

    private static bool CanPlay => Game.Ui.Windows.AreSupported || Pretend;

    public override void Begin(bool resumed) => Forget();

    public override void End()
    {
        Forget();
        Shut();
    }

    private void Forget() => (_peek, _calm, _nods, _shakes, _since, _gone, _last, _reply, _quiet, _rung) = (0, 0, 0, 0, 0, 0, 0, null, 0, 0);

    public override void Arrive(Floor floor, Way way)
    {
        (_peek, _calm, _quiet, _gone, _reply) = (0, 0, 0, 0, null);
        _lastFloor ??= floor.Number;
        _rings = Options.Tricks == Options.Yes && CanPlay && IsOrdinary(floor) && (Always_ || Math.Abs(floor.Number - _lastFloor.Value) >= Apart && floor.Random("gerald rings" + _calls).Chance(100 / OneIn));
    }

    public override void Leave(Floor floor, Way way)
    {
        (_peek, _rings) = (0, false);
        if (way is not (Way.Stairs or Way.Lift))
        {
            HangUp();   // (he falls: no time for the telephone)
        }
    }

    private static readonly Func<bool> IsInFight = () => Quiet.IsFight(150), IsBusy = () => Game.Link.State != LinkState.Ground, IsHit = () => Game.Link.Blinking > 0;

    private static bool IsOrdinary(Floor floor) => floor.Kind is FloorKind.Rooms or FloorKind.Treasure or FloorKind.Garden;

    public override void Frame(Floor floor)
    {
        Ask(floor);
        if (_rings && _call == null && !FightTools.StandsStill)
        {
            _quiet = Crew.Is(IsInFight) || Quiet.IsBusy() || Crew.Is(IsBusy) || Crew.Is(IsHit) || _peek > 0 ? 0 : _quiet + 1;
            if (_quiet > 260)
            {
                _rings = false;
                Ring(floor);
            }
        }
    }

    // he looks in, asks, and waits for a nod
    private void Ask(Floor floor)
    {
        if (_gone > 0 && ++_gone > 260)
        {
            (_gone, _reply, _peek) = (0, null, 0);
        }
        if (Options.Tricks != Options.NotAsked || !CanPlay || _gone > 0 || !Garden.StandsOn(floor) || Tower.Part<Gerald>().PlaceOn(floor) != null || FightTools.StandsStill)
        {
            return;
        }
        if (_peek == 0)
        {
            // (first what the garden has for him: the gifts)
            _calm = Quiet.IsBusy() || Crew.Is(IsBusy) || !floor.Record.Notes.ContainsKey(Gifts.Chosen) ? 0 : _calm + 1;
            _peek = _calm > 240 ? 1 : 0;
            return;
        }
        if (Quiet.IsBusy())
        {
            return;   // (he waits until the keeper, or the bed, is done with him)
        }
        _peek++;
        if (_peek is 2 or 16 or 30)
        {
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
        }
        if (_peek < Opens)
        {
            return;
        }
        const Buttons ways = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right;
        var way = Tower.Pressed & ways;
        if (Crew.IsMany)
        {
            // (one head at a time: another one's counts when this one has stopped moving)
            int who = (Tower.PressedBy(_nodder) & ways) != 0 || _since < 50 && _last != 0 ? _nodder : Enumerable.Range(0, Crew.Count).FirstOrDefault(k => (Tower.PressedBy(k) & ways) != 0, _nodder);
            (_nods, _shakes, _last) = who == _nodder ? (_nods, _shakes, _last) : (0, 0, 0);
            _nodder = who;
            way = Tower.PressedBy(who) & ways;
        }
        _since++;
        if (way is Buttons.Up or Buttons.Down)
        {
            (_nods, _shakes) = (_since < 50 && _last is Buttons.Up or Buttons.Down && _last != way ? _nods + 1 : 1, 0);
        }
        else if (way is Buttons.Left or Buttons.Right)
        {
            (_shakes, _nods) = (_since < 50 && _last is Buttons.Left or Buttons.Right && _last != way ? _shakes + 1 : 1, 0);
        }
        if (way != 0)
        {
            (_last, _since) = (way, 0);
        }
        if (_nods >= 4)
        {
            Answer(Options.Yes, "Good. You will not notice a thing. ... You will.");
        }
        else if (_shakes >= 4)
        {
            Answer(Options.No, "Fine. I never touched it. It was loose before.");
        }
        else if (_peek > Waits)
        {
            Answer(Options.No, "No answer. I take that as a no. It is in the options, if you get bored.");
        }
    }

    private void Answer(int what, string reply)
    {
        Options.SetTricks(Tower.Context, what);
        Tower.Say($"GERALD asked: {(what == Options.Yes ? "yes" : "no")}");
        (_reply, _gone, _nods, _shakes) = (reply, 1, 0, 0);
        Game.Sound.PlayEffect(what == Options.Yes ? SoundEffect.Chime : SoundEffect.Thud);
    }

    public override void Always()
    {
        Talk();
        if (_peek > 30 && Tower.Here != null && Tower.Playing && !Quiet.IsBusy())
        {
            DrawPeek();
        }
    }

    private void DrawPeek()
    {
        if (GeraldCallsArt.Peeks() is not { } head)
        {
            return;
        }
        int edge = 256 + Game.Graphics.View.Current.Sides, y = 92;
        float into = Math.Min(1, (_peek - 30) / 16f), away = _gone > 220 ? Math.Min(1, (_gone - 220) / 20f) : 0;
        int x = edge - (int)((head.Width - 8) * (1 - (1 - into) * (1 - into)) * (1 - away));
        int nod = _nods > 0 && _since < 8 ? 2 : 0, shake = _shakes > 0 && _since < 8 ? 2 : 0;   // (he does it with him)
        Machine.InFront(head, x + nod, y + shake);
        Machine.InFront(GeraldCallsArt.Fingers, edge - (int)(8 * into * (1 - away)), y + 42);
        if (_peek > Knocks && _peek < Opens && _gone == 0)
        {
            Say("Psst. I found the edge of the picture. It is loose.");
        }
        else if (_gone > 0 && _gone < 220)
        {
            Say(_reply);
        }
        else if (_peek >= Opens && _gone == 0)
        {
            var paper = GeraldArt.Wish("May I play out here? I would ring from a window of my own, and hang this picture crooked.",
                "Yes: up, down, up, down", "No: left, right, left, right", _nods, _shakes);
            int t = Math.Min(10, _peek - Opens);
            Machine.InFront(paper, 128 - paper.Width / 2, 228 - paper.Height + (10 - t) * (10 - t));
        }

        void Say(string text)
        {
            var bubble = GeraldArt.Bubble(text, false, GeraldArt.Bubble(text, false).Width / 2 - 14);
            Machine.InFront(bubble, x - bubble.Width + 6, y - bubble.Height + 2);
        }
    }

    // ---- a call

    private enum Part_ { Rings, Picks, Talks, Hangs }

    private sealed class Call
    {
        public Part_ At;
        public int Age, Line, Clicks, Beat;
        public bool Picked, Company;
        public string[] Lines;
        public string Poked;
        public int PokedAt;
    }

    private const int Rings = 250, EachLine = 250;

    private Call _call;   // (pictures only: a report that plays on has none)
    private ModWindow _window;
    private Point _put;   // (where it was opened)
    private (int Width, int Height) _size = (GeraldCallsArt.Wide * 2, GeraldCallsArt.High * 2);
    private GeraldCallsArt.Moment _shown;
    private bool _rings;
    private string _heard;
    private int _quiet, _rung, _calls;
    private int? _lastFloor;

    private const string ItWasMe = "If the picture hangs crooked: that was the wind. There is no wind. It was me.";

    private static readonly string[] s_lines =
    [
        "There is so much room out here. Nobody has swept it. Ever.",
        "You have a lot of icons. I put them in a row. Then I put them back.",
        "Quick question. Which of the two of you holds the controller?",
        "I only ring to say that I have nothing to say.",
        "The rent is lower out here. But one has no walls.",
        "I found a bin out here. I looked inside. I know things now.",
        "There is a clock out here. It says you should drink something.",
        "I rang the management. It was engaged. I was ringing myself.",
        "The view from here is nice. You are in it. You are quite small.",
        "I wanted to order a pizza. They ask for a floor. I said all of them.",
        ItWasMe,
        "I am to ask how you like the tower. One is bad. Two is also bad. There are only two.",
        "I have put a broom behind your screen. Do not look. It is a surprise.",
        "I can see your foes from here. They practise when you are not looking.",
        "I tried to clean your screen. From inside. It is better from outside. Your turn.",
    ];

    private static readonly string[] s_picked = ["Oh. You picked up. Nobody picks up.", "Hello? Hello! It works!", "That was fast. Are you not busy?", "Good evening. Is this the person with the sword?"];
    private static readonly string[] s_missed = ["Nobody picks up. I will talk to the glass.", "I know you are there. I can see the hat move.", "This is a message after the beep. Beep."];
    private static readonly string[] s_shut = ["You shut the window on me. I was leaning on it.", "Last time you hung up. I have made a note."];
    private static readonly string[] s_poked = ["Please do not tap the glass.", "That was my eye. I have none, but still.", "Yes? I am right here.", "If you do that again, I hang up."];
    private static readonly string[] s_bye = ["That is all. Goodbye.", "I have to go. A pot fell.", "My break is over. It was nine years.", "I hang up now. You cannot stop me."];

    private void Ring(Floor floor)
    {
        _calls++;
        _lastFloor = floor.Number;
        int number = Options.Calls;
        Options.SetCalls(Tower.Context, number + 1);
        // now and then he talks about what he sees
        string line = number % 4 == 2 && Gerald.Broken > 9 ? $"You have broken {Gerald.Broken} pots. I am not angry. I am a list."
            : number % 4 == 3 && floor.Number is > 20 and < 95 ? $"Floor {floor.Number}. I would take the lift. You cannot. I can. I just did."
            : s_lines[(number * 7 + 3) % s_lines.Length];
        _call = new Call { Lines = [null, line, s_bye[number % s_bye.Length]] };
        Tower.Say($"GERALD rings on floor {floor.Number}, call {number}: {line}");
        Open();
    }

    /// The only place that opens a window: quietly, so that the keys stay with the game, and none over an exclusive full screen.
    private void Open()
    {
        _shown = default;
        var windows = Game.Ui.Windows;
        if (!windows.AreSupported || windows.IsGameExclusive)
        {
            _call = Pretend ? _call : null;
            return;
        }
        var game = windows.GameWindow;
        int times = Math.Clamp(game.Height / 340, 1, 4);
        _size = (GeraldCallsArt.Wide * times, GeraldCallsArt.High * times);
        // where the player has put it the last time; else at the left of the game, as far outside as there is surely a desktop
        // (its right end nobody can tell us), and high up, where the tower shows nothing
        int left = game.X < 0 ? game.X + 16 : Math.Max(8, game.X - _size.Width - 16);
        var at = Options.Place ?? new Point(left, game.Y + 48);
        if (windows.OpenQuietly("Gerald", _size.Width, _size.Height, at, onTop: true) is not { } window)
        {
            _call = null;
            return;
        }
        if (Options.Place != null && (Math.Abs(window.Place.X - at.X) > 40 || Math.Abs(window.Place.Y - at.Y) > 40))
        {
            window.Place = new Rectangle(left, game.Y + 48, _size.Width, _size.Height);   // (that screen is not there any more)
        }
        (_window, _put) = (window, window.Place.Location);
        window.Clicked += (_, _, right) => Click(right);
        window.Resized += (w, h) => (_size, _shown) = ((w, h), default);
        window.Closed += () =>
        {
            if (_window == window)
            {
                // (by the player: he will mention it)
                (_window, _call) = (null, null);
                Options.SetShut(Tower.Context, true);
            }
        };
    }

    private void HangUp()
    {
        if (_call is { At: not Part_.Hangs } call)
        {
            (call.At, call.Age) = (Part_.Hangs, 0);
            if (call.Lines[1] == ItWasMe)
            {
                Crooked.Put("Gerald");
            }
        }
    }

    private void Shut()
    {
        var window = _window;
        (_window, _call) = (null, null);
        if (window is { IsOpen: true } && window.Place.Location != _put)
        {
            Options.SetPlace(Tower.Context, window.Place.Location);
        }
        window?.Close();
    }

    public void Click(bool right)
    {
        if (_call is not { } call || call.At == Part_.Hangs)
        {
            return;
        }
        if (call.At == Part_.Rings)
        {
            (call.At, call.Age, call.Picked) = (Part_.Picks, 0, true);
            return;
        }
        if (call.Clicks >= s_poked.Length)
        {
            HangUp();
            return;
        }
        (call.Poked, call.PokedAt) = (right && call.Clicks == 0 ? "The other button. How worldly." : s_poked[call.Clicks], call.Age);
        call.Clicks++;
        Game.Sound.PlayEffect(SoundEffect.Blip);
    }

    // once a frame, as long as he is on the line
    private void Talk()
    {
        if (_call is not { } call)
        {
            return;
        }
        if (!call.Company && call.At == Part_.Talks && Tower.Playing && Quiet.IsFight(64))
        {
            // (no long talk while somebody is at his throat)
            (call.Company, call.Poked, call.Line, call.Age) = (true, null, call.Lines.Length - 1, 0);
            call.Lines[^1] = "You have company. I will not keep you.";
        }
        call.Age++;
        call.Beat++;
        switch (call.At)
        {
            case Part_.Rings:
                if (call.Age % 90 is 1 or 8 or 15 or 22)
                {
                    Game.Sound.PlayEffect(SoundEffect.Chime);
                }
                if (call.Age > Rings)
                {
                    (call.At, call.Age) = (Part_.Picks, 0);
                }
                break;
            case Part_.Picks:
                if (call.Age == 1)
                {
                    Game.Sound.PlayEffect(SoundEffect.Switch);
                    call.Lines[0] = Options.Shut ? s_shut[_dice.Next(s_shut.Length)] : call.Picked ? s_picked[_dice.Next(s_picked.Length)] : s_missed[_dice.Next(s_missed.Length)];
                    Options.SetShut(Tower.Context, false);
                }
                if (call.Age > 30)
                {
                    (call.At, call.Age) = (Part_.Talks, 0);
                }
                break;
            case Part_.Talks:
                if (call.Poked != null && call.Age - call.PokedAt > 130)
                {
                    (call.Poked, call.Age) = (null, call.PokedAt);   // (and then he goes on where he was)
                }
                if (call.Line == 1 && call.Age == 150 && call.Lines[1] == ItWasMe)
                {
                    Crooked.Push("Gerald");
                }
                if (call.Poked == null && call.Age > EachLine)
                {
                    call.Age = 0;
                    if (++call.Line >= call.Lines.Length)
                    {
                        HangUp();
                    }
                }
                break;
            case Part_.Hangs:
                if (call.Age == 1)
                {
                    Game.Sound.PlayEffect(SoundEffect.Switch);
                }
                if (call.Age > 70)
                {
                    Shut();
                    return;
                }
                break;
        }
        var now = Look(call);
        if (Pretend && !now.Rings && now.Words != _heard && (now.Words.EndsWith('.') || now.Words.EndsWith('?') || now.Words.EndsWith('!')))
        {
            Tower.Say($"GERALD's window, frame {Tower.Frame}: {_heard = now.Words}");
        }
        if (now != _shown && _window is { IsOpen: true } window)
        {
            _shown = now;
            window.Show(GeraldCallsArt.Fit(GeraldCallsArt.Draw(now), _size.Width, _size.Height), _size.Width, _size.Height);
        }
    }

    private static GeraldCallsArt.Moment Look(Call call)
    {
        bool blinks = call.Beat % 170 < 6;
        switch (call.At)
        {
            case Part_.Rings:
                bool rings = call.Age % 90 < 46;
                return new(call.Age / 30 % 2 == 0 ? "Gerald is ringing you." : "Gerald is ringing you. Click to pick up.", false, rings, rings ? call.Age / 3 % 2 : 0, blinks, false);
            case Part_.Picks:
                return new("", call.Age > 10, false, 0, blinks, false);
            case Part_.Hangs:
                return new(call.Age > 20 ? "Click." : "", call.Age < 14, false, 0, blinks, false);
            default:
                string text = call.Poked ?? call.Lines[Math.Min(call.Line, call.Lines.Length - 1)];
                int typed = (call.Poked != null ? call.Age - call.PokedAt : call.Age) * 2 / 3;
                bool talks = typed < text.Length;
                return new(Typed(text, typed), true, false, talks ? call.Beat / 5 % 2 : 0, blinks, call.Poked != null);
        }
    }

    // (whole words, so that none jumps to the next row while it is typed)
    private static string Typed(string text, int letters)
    {
        if (letters >= text.Length)
        {
            return text;
        }
        int end = text.LastIndexOf(' ', Math.Max(0, letters));
        return end < 0 ? "" : text[..end];
    }

    /// For the tests: the moments of a call, one after the other.
    public static IEnumerable<(string Name, GeraldCallsArt.Moment Moment)> Album()
    {
        var call = new Call { Lines = [s_picked[0], s_lines[1], s_bye[1]] };
        foreach (var (name, at, age, line) in new[] { ("rings", Part_.Rings, 4, 0), ("quiet", Part_.Rings, 80, 0), ("picks", Part_.Picks, 20, 0), ("first", Part_.Talks, 200, 0), ("types", Part_.Talks, 50, 1), ("line", Part_.Talks, 200, 1), ("bye", Part_.Talks, 200, 2), ("hangs", Part_.Hangs, 40, 0) })
        {
            (call.At, call.Age, call.Line, call.Beat) = (at, age, line, age + 20);
            yield return (name, Look(call));
        }
        call.Beat = 2;
        yield return ("blinks", Look(call));
        (call.At, call.Age, call.Poked, call.PokedAt) = (Part_.Talks, 100, s_poked[1], 0);
        yield return ("poked", Look(call));
    }
}
