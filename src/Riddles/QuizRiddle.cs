using Triforge.Api;

namespace HyruleBelow;

/// The tower asks. Half of it is about his own climb: we have counted everything.
internal sealed class QuizRiddle : Riddle
{
    public sealed class Question
    {
        public string[] Asks = [];
        public string[] Answers = [];
        public int Right;
        public string Yes, No;
    }

    // the first answer is the right one; what we say when he has it, and when not
    private static readonly (string Asks, string[] Answers, string Yes, string No)[] s_sense =
    [
        ("You meet a chicken.|What do you do?", ["Walk on", "Sword", "Sword, twice"], "You will live long.", "They heard that. All of them."),
        ("What holds this|tower up?", ["Paperwork", "Pillars", "Faith"], "In three copies.", "It's paperwork. It always is."),
        ("Where does this|lift go?", ["Up", "Sideways", "To bed"], "And down. But mostly up.", "It goes up. That is the point."),
        ("A sign says|DO NOT STEP. You?", ["Don't step", "Step", "Eat the sign"], "We don't believe you.", "Yes. We know."),
        ("How many roofs|has a tower?", ["One", "One per floor", "It's outdoors"], "An expert.", "Then where would the rain go?"),
        ("Which of these|is a door?", ["The door", "The wall", "The guard"], "Good. Remember it.", "This explains the noise."),
        ("What is inside|a pot?", ["Hopes", "Another pot", "A tiny guard"], "And then you throw them.", "Hopes. It was hopes."),
        ("The fastest way|down is...", ["The hole", "The stairs", "The post"], "You would know.", "It's the hole. Trust us."),
        ("Who cleans up|after you?", ["Somebody", "Nobody", "Chickens"], "And he is tired.", "Somebody. He has a broom. And feelings."),
        ("What do guards|dream of?", ["Lunch", "Glory", "You"], "Always lunch.", "Lunch. It's lunch."),
        ("What is behind|the next door?", ["Stairs", "The sea", "A better hat"], "It's always stairs.", "Stairs. A hundred times stairs."),
        ("Is this|a question?", ["Yes", "No", "Maybe"], "Correct. That was a warm-up.", "It had a mark at the end and everything."),
    ];

    private Question _q;
    private int _on = -1, _stay, _wait, _made;

    public override string Hello => Hard == 0 ? "A short quiz. Stand on your answer." : Floor.Number == 99 ? "The last quiz. It is about you." : "Quiz time. We have been taking notes.";
    public override string Help => "Stand still on an answer until it is counted. A wrong one only costs you your pride.";
    public override string More => "You may guess. There are only three answers, and nobody minds.";
    public override string Bravo => Slips == 0 ? "All correct. Were you up here before?" : "Passed. Barely counts as well.";

    public override void Start()
    {
        Count = Hard switch { 0 => 3, 1 => 3, _ => 4 };
        Floor.Random("quiz");
    }

    private void Make()
    {
        var r = Floor.Random("quiz" + _made++);
        // about him: every second question, and nearly all on the last floors
        bool own = Floor.Number == 99 || _made % 2 == 0;
        int kinds = own ? 8 : s_sense.Length, first = own ? 100 : 0, pick;
        // (none twice in a climb before all were there)
        var notes = Tower.Climb.Notes;
        string key = own ? "riddle.own" : "riddle.sense";
        int asked = notes.GetValueOrDefault(key);
        asked = asked == (1 << kinds) - 1 ? 0 : asked;
        do
        {
            pick = first + r.Below(kinds);
        }
        while ((asked >> pick - first & 1) != 0);
        notes[key] = asked | 1 << pick - first;
        var (asks, answers, yes, no) = own ? About(pick - 100, r) : s_sense[pick];
        int turn = r.Below(3);
        _q = new Question { Asks = asks.Split('|'), Answers = Enumerable.Range(0, 3).Select(k => answers[(k + turn) % 3]).ToArray(), Right = (3 - turn) % 3, Yes = yes, No = no };
        _paper = null;
    }

    // the right number and two others near it
    private static string[] Near(int right, int step, Rng r, string unit = "")
    {
        int a = r.Chance(50) && right >= step ? right - step : right + step, b = a > right ? right + 2 * step : right + step;
        return [right + unit, a + unit, b + unit];
    }

    private (string, string[], string, string) About(int what, Rng r)
    {
        var climb = Tower.Climb;
        int minutes = (int)(climb.Frames / 3600);
        switch (what)
        {
            case 0:
                return ("How often have you|fallen down here?", Near(climb.Falls, 1 + climb.Falls / 5, r), climb.Falls == 0 ? "Not once. Suspicious." : "You felt every one of them.", $"It was {climb.Falls}. We have pictures.");
            case 1:
                return ("How often did we|carry you out?", Near(climb.Losses, 1 + climb.Losses / 5, r), climb.Losses == 0 ? "Never. Your turn will come." : "Lift with the legs, we say.", $"{climb.Losses}. You were asleep. We were not.");
            case 2:
                return ("Which floor|is this?", Near(Floor.Number, 1, r), "Somebody read the sign.", $"{Floor.Number}. It's on the lift. In lights.");
            case 3:
                return ("What level|are you?", Near(climb.Level, 1, r), "It says so on your screen, yes.", $"{climb.Level}. You carry it around with you.");
            case 4:
                return ("How many of our staff|have you... met?", Near(climb.Foes, 7 + climb.Foes / 9, r), "They all remember you too.", $"{climb.Foes}. They had names.");
            case 5:
                return ("How many rupees are|in your pocket?", Near(Game.Link.Rupees, 10 + Game.Link.Rupees / 8, r), "The seller was right about you.", $"{Game.Link.Rupees}. The seller knew it.");
            case 6:
                return ("How many gifts|have you taken?", Near(climb.Gifts.Count, 1, r), "And not one thank-you card.", $"{climb.Gifts.Count}. We wrapped them ourselves.");
            default:
                return ("How long are you|in here already?", Near(minutes, 3 + minutes / 6, r, " min"), "It felt longer to us, too.", $"{minutes} minutes. Your dinner is cold.");
        }
    }

    private static float X(int k) => 184 + 72 * k;
    private const float Y = 314;

    protected override void Work()
    {
        if (_wait > 0)
        {
            if (--_wait == 0 && Done < Count)
            {
                Make();
            }
            return;
        }
        if (_q == null)
        {
            if (Age > 40)
            {
                Make();
            }
            return;
        }
        int on = Crew.IsMany ? MostOn() : -1;
        for (int k = 0; k < 3 && !Crew.IsMany; k++)
        {
            if (In(X(k) - 22, Y - 14, 44, 32))
            {
                on = k;
            }
        }
        _stay = on >= 0 && on == _on ? _stay + 1 : 0;
        _on = on;
        if (_stay == 1)
        {
            Game.Sound.PlayEffect(SoundEffect.Tink);
        }
        if (_stay < 50)
        {
            return;
        }
        if (on == _q.Right)
        {
            Done++;
            Game.Sound.PlayEffect(SoundEffect.Chime);
            Say(_q.Yes, 256, 348, 120, Numbers.Gold);
        }
        else
        {
            Slip();
            Say(_q.No, 256, 348, 150);
        }
        (_wait, _stay) = (on == _q.Right ? 120 : 150, 0);
    }

    // several players vote: the slab where most of them stand; as many on two of them: it stays with the one it was
    private int MostOn()
    {
        var votes = new int[3];
        Everybody(() =>
        {
            for (int k = 0; k < 3; k++)
            {
                votes[k] += In(X(k) - 22, Y - 14, 44, 32) ? 2 : 0;
            }
        });
        if (_on >= 0 && votes[_on] > 0)
        {
            votes[_on]++;
        }
        return votes.Max() == 0 ? -1 : Array.IndexOf(votes, votes.Max());
    }

    private Pic _paper;
    private string _paperOf;

    public override void Draw(bool here)
    {
        Stand(RiddleArt.Creature(SpriteId.BlueSwordSoldier, 0, 2), 256, 216);
        for (int k = 0; k < 3; k++)
        {
            bool on = here && _on == k && _wait == 0;
            int color = _wait > 0 && _q != null && here ? k == _q.Right ? 0x48a050 : 0x605868 : on ? 0xc89830 : 0x587098;
            Put(RiddleArt.Slab(44, 32, color, on, "ABC"[k].ToString()), X(k) - 22, Y - 14);
            if (on && _stay > 1)
            {
                Put(RiddleArt.Plain(Math.Max(1, Math.Min(36, _stay * 36 / 50) / 4 * 4), 3, 0xfff0a8), X(k) - 18, Y + 11);
            }
        }
        if (!here || _q == null || Won > 0)
        {
            return;
        }
        string text = string.Join("|", _q.Asks.Concat(_q.Answers));
        if (_paper == null || _paperOf != text)
        {
            _paper = RiddleArt.Paper([.. _q.Asks, .. _q.Answers.Select((a, k) => "ABC"[k] + ": " + a)], 150);
            _paperOf = text;
        }
        Put(_paper, 256 - _paper.W / 2, 226, 480);
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk) => _q == null || _wait > 0 || In(X(_q.Right) - 8, Y - 6, 16, 16) ? 0 : walk(X(_q.Right), Y + 2, null);
#endif
}
