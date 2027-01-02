using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// The stairs stay shut, and nobody knows why: two very different things.
/// It is broken (somebody out of reach, a part of the mod that failed): the stairs open at once, and the log says BUG with all
/// we need to find it.
/// He is stuck: nothing opens by itself, however long he thinks. He gets a hint, then a better one, and from then on he can
/// knock on the shut stairs. Gerald asks what he wants: go on, give up (no prize), or tell us that something is broken.
internal sealed class Knock : Part
{
    private const string Time = "knock.time", Offered = "knock.offered", GivenUp = "knock.gaveup";

    /// Seconds on a floor whose stairs are shut: the hint, the better one, and with it the door that can be knocked on.
    public int FirstHint = 90, SecondHint = 180;

    /// So long (seconds) something has to be out of reach before we call it broken.
    private const int Sure = 20;

    private static readonly string[] s_choices = ["No. I can do this.", "Open it. I give up.", "Something is broken."];
    private static readonly string[] s_mercy =
    [
        "It was open the whole time. Let's say that.", "I saw nothing. I have no eyes.", "Nobody will know. Except me. And the pots.", "I had the key in my ribs. You only had to ask.",
        "That one is hard. I walked around it for nine years.",
    ];

    private static readonly string[] s_withPass = ["No. I can do this.", "I have a pass.", "Something is broken."];

    private string[] Choices => Tower.Here is { } floor && Tower.Part<PerkCards>().PassesFor(floor) > 0 ? s_withPass : s_choices;

    private int _choice, _age, _lost, _frames;
    private bool _near, _picked, _shut;
    private (ushort X, ushort Y) _at;
    private IDisposable _listening;

    /// Gerald waits for an answer.
    public bool IsOpen { get; private set; }

    protected internal override bool IsTalking => IsOpen;
    public override (int X, int Y)? About(Floor floor) => (floor.ToWorldX(floor.Storey.Up.X * 8 + 16), floor.ToWorldY(80));

    /// What was wrong with this floor, for the tests; null: nothing.
    public string Why { get; private set; }

    public static bool IsOffered(Floor floor) => floor.Record.Notes.ContainsKey(Offered);

    public override void Begin(bool resumed)
    {
        Forget();
        _listening = Crew.Listen((input, pressed, who) =>
        {
            if (IsOpen)
            {
                Choose(IsFrom(who) ? pressed : 0);
                input.Held = Buttons.None;
            }
            else if (_near && Tower.Playing && IsFrom(who))
            {
                input.Held &= ~Buttons.A;
            }
        });
    }

    public override void End()
    {
        Forget();
        _listening?.Dispose();
        _listening = null;
    }

    private void Forget()
    {
        if (IsOpen)
        {
            Game.Actors.AreHeld = false;
        }
        (IsOpen, _near, _picked, _shut) = (false, false, false, false);
        (_lost, _frames, Why) = (0, 0, null);
    }

    public override void Drawn(Floor floor) => Forget();

    public override void Leave(Floor floor, Way way) => Forget();

    public override void Frame(Floor floor)
    {
        _near = false;
        if (IsOpen)
        {
            _age++;
            (Game.Memory.link_x_coord, Game.Memory.link_y_coord) = _at;   // (belts and winds do not wait: he does)
            if (_picked || _shut)
            {
                Answer(floor);
            }
            return;
        }
        var goals = Tower.Part<Goals>();
        if (!goals.IsShut(floor))
        {
            return;
        }
        bool second = ++_frames % 60 == 0;
        if (second && Broken(floor) is { } why)
        {
            Bug(floor, why);
            goals.OpenFor(floor);
            Tell("That was our mistake, not yours. The stairs are open. A bug report would help us.");
            return;
        }
        // a captain or a boss is no riddle: with them there is nothing to give up
        if (floor.Plan.Goal is Goal.Captain or Goal.Boss)
        {
            return;
        }
        if (second)
        {
            Count(floor);
        }
        if (!IsOffered(floor) && Tower.Part<PerkCards>().PassesFor(floor) == 0 || !IsAtTheStairs(floor) || Game.Link.State != LinkState.Ground || Quiet.IsBusy() || Tower.Part<Complaints>().IsOpen || Quiet.IsFight(40))
        {
            return;
        }
        _near = true;
        With = Crew.Now;
        var sign = GardenArt.Sign(Tower.Part<PerkCards>().PassesFor(floor) > 0 ? "A: Show the pass" : "A: Knock", Numbers.White);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(floor.Storey.Up.X * 8 + 16 - sign.Width / 2), sign.Width), floor.ToWorldY(floor.LinkAt.Y - 22), 3);
        if ((Tower.Pressed & Buttons.A) != 0)
        {
            (IsOpen, _choice, _age, _picked, _shut) = (true, 0, 0, false, false);
            _at = (Game.Memory.link_x_coord, Game.Memory.link_y_coord);
            Game.Actors.AreHeld = true;
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
        }
    }

    private static bool IsAtTheStairs(Floor floor)
    {
        var (x, y) = floor.LinkAt;
        return Math.Abs(x - floor.Storey.Up.X * 8 - 8) < 18 && y < 106;
    }

    // ---- he is stuck

    private void Count(Floor floor)
    {
        var notes = floor.Record.Notes;
        int time = notes[Time] = notes.GetValueOrDefault(Time) + 1;
        var riddle = Tower.Part<Riddles>().Of(floor);
        if (time == Sooner(FirstHint))
        {
            Tell(riddle?.Help ?? Tower.Part<Goals>().Help(floor));
        }
        else if (time == Sooner(SecondHint))
        {
            Tell(riddle?.More ?? Tower.Part<Goals>().More(floor));
            Tell("No hurry. If you have had enough: knock on the stairs. Gerald has a key.");
            notes[Offered] = 1;
            Tower.SaveSoon();
        }
    }

    private int Sooner(int seconds) => Math.Max(5, (int)(seconds / Tower.Part<PerkCards>().HintSpeed));

    // (who has switched the lift's voice off still gets his help)
    private void Tell(string text)
    {
        if (Options.Announcements)
        {
            Tower.Announce(text);
        }
        else
        {
            Tower.Part<OddOnes>().SayAt(text, Game.Link.X, Game.Link.Y, 260);
        }
    }

    private void Choose(Buttons pressed)
    {
        if (_age < 12 || _picked || _shut)
        {
            return;
        }
        int way = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? Choices.Length - 1 : 0;
        if (way != 0)
        {
            _choice = (_choice + way) % Choices.Length;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        _picked = (pressed & Buttons.A) != 0;
        _shut = !_picked && (pressed & (Buttons.B | Buttons.Start)) != 0;
    }

    private void Answer(Floor floor)
    {
        int choice = _picked ? _choice : 0;
        (IsOpen, _picked, _shut) = (false, false, false);
        Game.Actors.AreHeld = false;
        string says = "That's the spirit. I will wait. I have been waiting since I died.";
        if (choice == 1 && Tower.Part<PerkCards>().PassesFor(floor) > 0)
        {
            Tower.Part<PerkCards>().UsePass(floor);
            int left = Tower.Part<PerkCards>().PassesFor(floor);
            Tower.Part<Riddles>().Skip(floor);
            says = left > 0 ? $"Backstage, very good. That pass has {left} more." : "Backstage, very good. The buffet is empty. It was me.";
            Tower.Say($"floor {floor.Number}: with the pass past {floor.Storey.Puzzle}");
        }
        else if (choice == 1)
        {
            var notes = Tower.Climb.Notes;
            int times = notes.GetValueOrDefault(GivenUp);
            notes[GivenUp] = times + 1;
            says = s_mercy[times % s_mercy.Length];
            Tower.Say($"floor {floor.Number}: he gave up ({floor.Plan.Goal} {floor.Storey.Puzzle} {floor.Storey.Trick}) after {floor.Record.Notes.GetValueOrDefault(Time)} s");
        }
        else if (choice == 2)
        {
            Bug(floor, "the player says so");
            says = "Oh. Then it is our fault. I wrote it down. Please send a bug report, too.";
        }
        if (choice > 0)
        {
            Tower.Part<Goals>().OpenFor(floor);
        }
        Tower.Part<OddOnes>().SayAt(says, Game.Link.X, Game.Link.Y, 230);
    }

    // ---- it is broken

    private static readonly HashSet<string> s_needed =
        ["Riddles", "Goals", "Foes", "Blocks", "Star", "Ferry", "Crumble", "Ice", "Belts", "Wind", "Slips", "Captain", "Boss"];

    private readonly ConditionalWeakTable<Floor, bool[]> _reach = new();

    // null: nothing is wrong, as far as we can tell
    private string Broken(Floor floor)
    {
        if (Parts.FailedOn(floor.Number, s_needed) is { } part)
        {
            return $"part {part} failed";
        }
        string lost = OutOfReach(floor);
        _lost = lost == null ? 0 : _lost + 1;
        return _lost >= Sure ? lost : null;
    }

    private string OutOfReach(Floor floor)
    {
        if (floor.Plan.Goal is not (Goal.Foes or Goal.Key))
        {
            return null;
        }
        if (!_reach.TryGetValue(floor, out var reach))
        {
            _reach.Add(floor, reach = LootPlaces.Reach(floor.Storey));
        }
        // (a sword is as long as two tiles; three to be sure)
        bool Near(int x, int y)
        {
            for (int k = 0; k < 64; k++)
            {
                int tx = (x >> 3) + k % 8 - 3, ty = (y >> 3) + k / 8 - 3;
                if (tx is >= 0 and < 64 && ty is >= 0 and < 64 && reach[ty * 64 + tx])
                {
                    return true;
                }
            }
            return false;
        }
        var goals = Tower.Part<Goals>();
        if (goals.KeyPlace is { } key && !Near(key.X, key.Y))
        {
            return $"the key at {key} is out of reach";
        }
        foreach (var foe in goals.Wanted())
        {
            int x = foe.X - floor.ToWorldX(0) + 4, y = foe.Y - floor.ToWorldY(0) + 6;
            if (!Near(x, y))
            {
                return $"{foe.Name} at ({x}, {y}) is out of reach";
            }
        }
        return null;
    }

    private void Bug(Floor floor, string why)
    {
        Why = why;
        var (x, y) = floor.LinkAt;
        string foes = string.Join(", ", Tower.Part<Goals>().Wanted().Select(f => $"{f.Name} {f.State} at ({f.X - floor.ToWorldX(0)}, {f.Y - floor.ToWorldY(0)})"));
        Tower.Say($"BUG: floor {floor.Number}, seed {Tower.Climb.Seed}, mode {Modes.Of(Tower.Climb)}: {why}. Goal {floor.Plan.Goal} {floor.Plan.Done}/{floor.Plan.Count}, riddle {floor.Storey.Puzzle} {floor.Storey.Hard}, trick {floor.Storey.Trick}, "
            + $"beaten {floor.Record.Beaten:X}, {floor.Record.Notes.GetValueOrDefault(Time)} s, Link at ({x}, {y}), left: {foes}");
    }

    public override void Always()
    {
        if (!IsOpen || Tower.Here == null)
        {
            return;
        }
        var paper = GeraldArt.Asks("Gerald, behind the stairs:", "Having trouble?", Choices, _choice);
        float t = Math.Min(1, _age / 9f);
        Game.Graphics.DrawScreenInFront(paper, 128 - paper.Width / 2 + Machine.CameraShift(), 196 - paper.Height + (int)(150 * (1 - t) * (1 - t) * (1 - t)));
    }
}
