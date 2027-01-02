using Triforge.Api;
using Color = Microsoft.Xna.Framework.Color;

namespace HyruleBelow;

/// Hortensia Furst climbs the same tower, on the outside, and holds records. They have a floor of their own in every climb
/// (Climb.Notes "rival.at", in thousandths) and move on as Link does: his own pace, a rubber band, and the mood of each ten floors.
/// They are only drawn, never a sprite of the game: they can weigh down no plate, shut no way and take no slot.
/// (The meetings are in Rival.Meetings.cs, the gardens in Rival.Rest.cs, all words in RivalLines.cs.)
internal sealed partial class Rival : Part
{
    public override bool OnlyInHundred => true;

    private const string On = "rival.on", At = "rival.at", Top = "rival.top", Since = "rival.since", Pace = "rival.pace", Known = "rival.known";
    private const string Race = "rival.race", Result = "rival.result", Wins = "rival.wins", Defeats = "rival.defeats", Bitten = "rival.bitten", Kind = "rival.kind";
    private const string Lead = "rival.lead", Spoke = "rival.spoke";

    private const int Mille = 1000;
    private const int FirstPace = 70;    // seconds a floor, until Link's own is known

    private IDisposable _listening;
    private bool _near;     // A belongs to them now, not to the game
    private int _who;       // whose A, of several Links

    private static Dictionary<string, int> Notes => Tower.Climb.Notes;
    private static int Note(string key) => Tower.Climb.Notes.GetValueOrDefault(key);

    /// The ways to climb in which somebody races against Link. (A new one has nobody until it is named here.)
    public static bool RacesIn(Mode mode) => mode is Mode.Climb or Mode.Walk or Mode.OneBreath or Mode.Hard or Mode.Puzzles or Mode.Day;

    /// Somebody else climbs this tower. Decided once, when the climb is made (one from before 1.2: when it first goes on), and kept in it.
    public static bool IsHere => Tower.Climb is { } climb && climb.Notes.GetValueOrDefault(On) == 1 && RacesIn(Modes.Of(climb));

    /// The floor they are on, for the map. Null: nobody there, or Link does not know of them yet.
    public static int? FloorNow => IsHere && Note(Known) > 0 ? Math.Clamp(Note(At) / Mille, 1, 99) : null;

    public const string OnMap = "Hortensia is here";

    /// Their mark on the map's little tower: a pink hat with a white bobble. x, y: the tower's edge and the floor's row.
    public static void Mark(Canvas canvas, int x, int y)
    {
        canvas.FillRect(x - 1, y - 3, 7, 6, new Color(40, 12, 36));
        canvas.FillRect(x, y - 1, 5, 3, new Color(228, 94, 138));
        canvas.FillRect(x + 1, y - 2, 3, 1, new Color(228, 94, 138));
        canvas.FillRect(x, y, 5, 1, new Color(255, 255, 255));
        canvas.FillRect(x + 1, y - 5, 3, 3, new Color(40, 12, 36));
        canvas.FillRect(x + 2, y - 4, 1, 2, new Color(255, 255, 255));
    }

    public override void Begin(bool resumed)
    {
        Forget();
        if (!Notes.ContainsKey(On))
        {
            // (the option counts only here: a replay of this climb then has the same company, whatever is set on that PC)
            Notes[On] = Game.Replay.IsPlaying || Options.Rival ? 1 : 0;
            Notes[Top] = Tower.Climb.Highest;
            Notes[At] = Tower.Climb.Highest * Mille + 1500;
            Notes[Since] = Seconds;
            Notes[Pace] = FirstPace;
        }
        _listening = Crew.Listen((input, _, who) =>
        {
            if (_near && Tower.Playing && who == _who)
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

    private static int Seconds => (int)(Tower.Climb.Frames / 60);

    // a number of this tower's own, the same in every run
    private static Rng Chance(string purpose, int which = 0) => new(Tower.Climb.Seed, which, Rng.Purpose("rival." + purpose));

    // ---- the race

    // Link is on a floor he has never been on
    private static void Reached(int floor)
    {
        int floors = Math.Max(1, floor - Note(Top)), took = (Seconds - Note(Since)) / floors;
        Notes[Pace] = (Note(Pace) * 3 + Math.Clamp(took, 15, 300)) / 4;
        (Notes[Top], Notes[Since]) = (floor, Seconds);
        if (Note(Race) is > 0 and var goal && floor >= goal)
        {
            bool won = Note(At) < goal * Mille;
            Notes[Race] = 0;
            Notes[Result] = won ? 1 : 2;
            string count = won ? Wins : Defeats;
            Notes[count] = Note(count) + 1;
            Tower.Announce(string.Format(won ? RivalLines.WonRace : RivalLines.LostRace, goal));
            Tower.Say($"RIVAL: race to floor {goal} {(won ? "won" : "lost")}, they are at {Note(At)}, pace {Note(Pace)}");
        }
    }

    // once a second while he can act: so many thousandths of a floor further
    private static void Climbs()
    {
        int race = Note(Race), gap = Note(At) - (Note(Top) * Mille + 500), step = Mille / Math.Clamp(Note(Pace), 15, 200);
        int mood, band;
        if (race > 0)
        {
            mood = Chance("race", race).Range(82, 108);
            band = gap > 4000 ? 20 : gap > 2000 ? 50 : gap < -2000 ? 150 : 100;
        }
        else
        {
            mood = Chance("mood", Note(Top) / 10).Range(70, 135);
            band = gap > 3500 ? 0 : gap > 1500 ? 45 : gap < -3000 ? 300 : gap < -1000 ? 170 : 100;   // (far ahead they sit down and have tea)
        }
        int was = Note(At), now = was + Math.Max(band == 0 ? 0 : 1, step * mood / 100 * band / 100), most = race > 0 ? race * Mille : 99 * Mille;
        Notes[At] = Math.Min(now, Math.Max(was, most));
        if (race > 0 && was < race * Mille && Note(At) >= race * Mille)
        {
            Tower.Announce(string.Format(RivalLines.There, race));
        }
    }

    // who has passed whom? Said now and then, never in a fight
    private static void Tells(Floor floor)
    {
        int theirs = Note(At) / Mille, his = Note(Top), lead = theirs > his ? 1 : theirs < his ? 2 : 0;
        if (lead == 0 || lead == Note(Lead) || Note(Known) == 0 || Quiet.IsFight(120) || Quiet.IsBusy() || floor.Kind is FloorKind.Boss or FloorKind.Captain or FloorKind.Roof)
        {
            return;
        }
        bool first = Note(Lead) == 0;
        Notes[Lead] = lead;
        if (first || his - Note(Spoke) < (Note(Race) > 0 ? 3 : 7))
        {
            return;
        }
        Notes[Spoke] = his;
        Tower.Announce(lead == 1 ? Next("passes", RivalLines.Passes) : Next("passed", RivalLines.Passed));
    }

    /// They are above Link's floor. Outside of a race they may have passed him unseen just now.
    private static bool IsAhead(int floor)
    {
        if (Note(At) >= floor * Mille)
        {
            return true;
        }
        if (Note(Race) > 0 || Note(At) < (floor - 5) * Mille)
        {
            return false;
        }
        Notes[At] = floor * Mille + 600;
        return true;
    }

    // ---- words

    // one after the other in an order of this tower's own: none comes twice before all were said
    private static string Next(string pool, string[] lines, int number = 0)
    {
        int count = Note("rival.l." + pool);
        Notes["rival.l." + pool] = count + 1;
        var order = Enumerable.Range(0, lines.Length).ToList();
        var chance = Chance(pool);
        for (int k = order.Count - 1; k > 0; k--)
        {
            int other = chance.Below(k + 1);
            (order[k], order[other]) = (order[other], order[k]);
        }
        return string.Format(lines[order[count % lines.Length]], number);
    }

    // a story: in its order, and its last line again and again
    private static string Tale(string pool, string[] lines, int number)
    {
        int count = Note("rival.l." + pool);
        Notes["rival.l." + pool] = count + 1;
        return string.Format(lines[Math.Min(count, lines.Length - 1)], number);
    }

    private static bool IsTold(string pool, string[] lines) => Note("rival.l." + pool) >= lines.Length;
}
