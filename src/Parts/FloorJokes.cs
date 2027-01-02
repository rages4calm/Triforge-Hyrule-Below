using Triforge.Api;

namespace HyruleBelow;

/// Some floors have a number worth a word. The lift says it once in a climb, and only when nobody else has anything to say.
internal sealed class FloorJokes : Part
{
    public override bool OnlyInHundred => true;

    private const int Wait = 70, Nervous = 300;

    private static readonly Dictionary<int, string> s_lines = new()
    {
        [7] = "Floor 7. The lucky one. Nobody has told the rats.",
        [13] = "Floor 12B. Some guests are nervous about the other number.",
        [22] = "Floor twenty-two. Two twos. We don't get out much.",
        [33] = "A third of the way. The other two thirds are on top of it.",
        [42] = "Floor 42. The answer is up. The question was stairs.",
        [48] = "If you can still read this, it is not windy enough.",
        [53] = "Floor 53. Nothing special here. We thought you should know.",
        [64] = "Floor 64. Eight times eight. It was a slow evening.",
        [66] = "Floor 66. Upside down you would be nearly there.",
        [69] = "Floor 69. Nice view.",
        [78] = "Please don't look down. Now you have looked.",
        [88] = "Floor 88. Look at the display. Two snowmen.",
        [99] = "One to go. This would be a bad time to trip.",
    };

    private int _here = -1;
    private bool _mute;

    /// The display says 12B now: the first moments of the first visit to the floor after the twelfth.
    public bool IsTwelveB { get; private set; }

    public override void Begin(bool resumed) => Forget();
    public override void End() => Forget();
    public override void Leave(Floor floor, Way way) => Forget();

    private void Forget() => (_here, IsTwelveB, _mute) = (-1, false, false);

    private static string Note(Floor floor) => "floorjoke." + floor.Number;

    public override void Arrive(Floor floor, Way way)
    {
        bool due = s_lines.ContainsKey(floor.Number) && !Tower.Climb.Notes.ContainsKey(Note(floor));
        _here = due ? 0 : -1;
        IsTwelveB = due && floor.Number == 13;
    }

    public override void Frame(Floor floor)
    {
        if (_here < 0)
        {
            return;
        }
        if (IsTwelveB && ++_here > Nervous)
        {
            Forget();
            Game.Sound.PlayEffect(SoundEffect.Blip);
            return;
        }
        if (_mute || Tower.Climb.Notes.ContainsKey(Note(floor)))
        {
            return;   // (only the display is left)
        }
        if (Tower.Part<Voice>().IsSpeaking)
        {
            (_here, _mute) = (IsTwelveB ? _here : -1, true);   // (somebody was faster: another time)
            return;
        }
        if ((IsTwelveB ? _here : ++_here) >= Wait && !Quiet.IsFight(96) && !Quiet.IsBusy())
        {
            Tower.Climb.Notes[Note(floor)] = 1;
            Tower.Announce(s_lines[floor.Number]);
            _here = IsTwelveB ? _here : -1;
        }
    }
}
