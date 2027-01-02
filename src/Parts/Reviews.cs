using Triforge.Api;

namespace HyruleBelow;

/// After a captain or a boss Gerald hands in a performance review. What it says is true: the game's API counts the fight
/// (Scoring): how long, how often he was hurt, how many blows met only air.
internal sealed class Reviews : Part
{
    private const int Waits = 40, Slides = 18, Stays = 420;

    private static Scoring s_scoring;

    private ModImage _page;
    private int _age;

    /// For the tests: what the last one said.
    public string Last { get; private set; }

    public override void Load()
    {
        s_scoring = Tower.Context.AddScoring("review");
        s_scoring.Name = "Performance review";
        s_scoring.Rules.Add(ScoreRule.Time(50, 240));
        s_scoring.Rules.Add(ScoreRule.Hits(2000, 250));
        s_scoring.Rules.Add(ScoreRule.Accuracy());
        s_scoring.Rules.Add(ScoreRule.Combo(6));
    }

    public override void Begin(bool resumed) => _page = null;

    public override void End()
    {
        s_scoring?.Running?.Stop();
        _page = null;
    }

    public override void Leave(Floor floor, Way way)
    {
        if (BossRush.Is)
        {
            _page = null;   // (the next one is waiting: nobody reads then)
        }
        s_scoring.Running?.Stop();   // (a page he has not seen yet comes on the next floor)
    }

    public override void Frame(Floor floor)
    {
        if (Tower.Part<Visitors>().IsOn)
        {
            return;   // (a landlord's guests write reviews; nobody writes one of them)
        }
        if (s_scoring.Running is { } run)
        {
            if (floor.Record.Open)
            {
                Write(floor, run.Finish());
            }
        }
        else if (!floor.Record.Open && (Tower.Part<Captain>().IsFighting || Tower.Part<Boss>().IsFighting))
        {
            s_scoring.Start("floor " + floor.Number);
        }
    }

    private void Write(Floor floor, ScoreCard card)
    {
        if (card == null)
        {
            return;
        }
        var t = card.Tally;
        bool guest = Ranks.GuestsOn(floor) > 2;   // (another mod has struck for him)
        int prize = guest ? 0 : card.Grade switch { "S" => 40, "A" => 25, "B" => 15, "C" => 10, _ => 5 };
        Last = guest ? floor.Random("review").Of(s_guest) : Remark(floor, t, card.Grade);
        _page = GeraldArt.Review(guest ? "?" : card.Grade, $"Time {t.TimeText}   Hurt {t.HitsTaken}x", Last, guest ? "Paid to the mod" : $"+{prize} rupees");
        _age = 0;
        Game.Link.Rupees += prize;
        Tower.Say($"floor {floor.Number}: REVIEW {card} ({t}): {Last}");
        Tower.SaveSoon();
    }

    private static readonly List<string> s_guest =
    [
        "Another mod did the hitting. I reviewed it instead. It was polite.",
        "Most of these blows are not yours. The bonus went to whoever hit them.",
        "Your mod fought well. You were there, too. I wrote that down.",
    ];

    // the most telling number first; else a word for the grade
    private static string Remark(Floor floor, FightTally t, string grade)
    {
        var can = new List<string>();
        int missed = t.Attacks - t.AttacksLanded;
        if (t.HitsTaken == 0)
        {
            can.Add("Not a scratch. I had bandages ready. I had ONE job.");
            can.Add("Not hurt once. The board thinks you cheat. I am the board.");
        }
        if (t.HitsTaken >= 8)
        {
            can.Add($"Hurt {t.HitsTaken} times. The wall was hurt less, and it was right behind you.");
            can.Add($"{t.HitsTaken} hits. Have you tried standing somewhere else?");
        }
        if (t.Time > 60 * 150)
        {
            can.Add($"{t.TimeText}. I swept the whole floor. Then I let it get dirty again.");
        }
        if (t.Attacks > 14 && missed > t.Attacks * .55)
        {
            can.Add($"{missed} blows hit only air. The air has been beaten, too.");
        }
        if (t.Time < 60 * 20)
        {
            can.Add($"{t.TimeText}. I had not even sat down.");
        }
        if (can.Count == 0)
        {
            can.AddRange(grade switch
            {
                "S" => ["Flawless. We are looking into it.", "Perfect. Nobody likes a show-off."],
                "A" => ["Very good. I told the pots. They were not happy.", "Excellent. This page goes on my fridge. I have no fridge."],
                "B" => ["Good. You held the sword by the right end.", "Solid work. Like a wall. You also dodge like one."],
                "C" => ["Meets expectations. They were on the floor. I swept them up.", "Average. I have a stamp for that."],
                _ => ["You won. Nobody is more surprised than I am.", "Passed. We were short of people."],
            });
        }
        return floor.Random("review").Of(can);
    }

    public override void Always()
    {
        if (_page == null || Tower.Here == null || Tower.Riding || !Tower.Playing || Quiet.IsBusy())
        {
            return;
        }
        if (++_age > Waits + Stays)
        {
            _page = null;
            return;
        }
        int t = _age - Waits, left = Waits + Stays - _age;
        if (t < 0)
        {
            return;
        }
        if (t == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
        }
        // in from the right, and out again
        float part = Math.Min(1, Math.Min(t, left) / (float)Slides), away = (1 - part) * (1 - part);
        int x = Machine.KeepIn(int.MaxValue / 2, _page.Width) + (int)(away * (_page.Width + 12));
        Game.Graphics.DrawWorldInFront(_page, 0, x, Machine.Top + 54, 3);
    }
}
