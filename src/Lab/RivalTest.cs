using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_RIVAL=Stairs (Hello, Flag, Falls, Owes, Stuck, Podium, Last): this meeting on the floor the climb begins on; 0: nobody is
/// there; old: a climb from before they came. HB_RIVALSET=wins:2,kind:1,...: notes of theirs at the start. HB_RIVALGO=frame:x:y,...
/// Link stands so far from their feet; HB_RIVALA=from:every:times: A pressed again and again; HB_RIVALTELL=n: where they are, every
/// n frames. HB_RIVALROBOT=1: with HB_ROBOT he presses A whenever they want something. HB_RIVALWIDE=1: is a line too high or wide?
/// (HB_PROVE counts their places and whether they are in the way.)
internal sealed class RivalTest : Part
{
    public override bool OnStage => true;

    private int _begun;

    public override void Begin(bool resumed)
    {
        if (resumed || _begun++ > 0)
        {
            return;
        }
        string what = Lab.Text("RIVAL");
        var notes = Tower.Climb.Notes;
        if (what == "0")
        {
            notes["rival.on"] = 0;
        }
        if (Enum.TryParse<Rival.Meet>(what, out var meet) && meet != Rival.Meet.None)
        {
            Tower.Part<Rival>().Force(meet);
        }
        if (Lab.Number("FLOOR", 0) is > 0 and var start)
        {
            notes["rival.at"] = start * 1000 + 1500;   // (as if both had climbed so far)
            notes["rival.top"] = start - 1;
        }
        foreach (string one in Lab.Text("RIVALSET").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = one.Split(':');
            notes["rival." + w[0]] = int.Parse(w[1]);
        }
        if (Lab.Has("RIVALWIDE"))
        {
            foreach (string line in RivalLines.All())
            {
                var bubble = GeraldArt.Bubble(string.Format(line, 88), false);
                if (bubble.Height > 64 || bubble.Width > 166)
                {
                    Tower.Say($"TOO BIG {bubble.Width} x {bubble.Height}: {line}");
                }
            }
            Tower.Say($"RIVAL LINES {RivalLines.All().Count()}, different {RivalLines.All().Distinct().Count()}");
        }
    }

    public override void Frame(Floor floor)
    {
        var them = Tower.Part<Rival>();
        int n = Tower.Frame;
        foreach (var go in Lab.List("RIVALGO"))
        {
            if (go[0] == n)
            {
                var (what, x, y, phase) = them.Now;
                Tower.Say($"RIVAL frame {n}: {what} at {x},{y}, phase {phase}");
                if (what != Rival.Meet.None)
                {
                    Game.Memory.link_x_coord = (ushort)floor.ToWorldX(x + go[1] - 8);
                    Game.Memory.link_y_coord = (ushort)floor.ToWorldY(y + go[2] - 22);
                }
            }
        }
        if (Lab.Number("RIVALTELL", 0) is > 0 and var every && n % every == 0)
        {
            var notes = Tower.Climb.Notes;
            Tower.Say($"RIVAL {n}: Link {floor.Number}, they {notes.GetValueOrDefault("rival.at")}, pace {notes.GetValueOrDefault("rival.pace")}, race {notes.GetValueOrDefault("rival.race")}, {them.Now}, says {them.Says}, voice {Tower.Part<Voice>().LastLine}");
        }
    }

    private string _last;

    public override void Always()
    {
        int n = Tower.Frame;
        if (Lab.List("RIVALA").FirstOrDefault() is { } press && n >= press[0] && n < press[0] + press[1] * press[2])
        {
            Robot.Keys = (n - press[0]) % press[1] < 4 ? (int)Buttons.A : 0;
        }
        if (Lab.Has("RIVALROBOT") && Tower.Playing && Tower.Part<Rival>().Wants && n % 20 < 4)
        {
            Robot.Keys |= (int)Buttons.A;
        }
        if (Tower.Part<Rival>().Says is { } says && says != _last && Tower.Here != null)
        {
            Tower.Say($"RIVAL SAYS on {Tower.Here.Number}: {says}");
        }
        _last = Tower.Part<Rival>().Says;
    }

    /// Has the floor a place for them, and is a way narrower or shut for it?
    public static void Look(Floor floor, ulong seed, Action<string> count, Action<string, ulong, int> bad)
    {
        if (!Rival.MayCome(floor.Number))
        {
            return;
        }
        if (Tower.Part<Rival>().PlaceOn(floor) is not { } at)
        {
            count("rival no place");
            if (floor.Number is 99 or 64 or 84 or 4)
            {
                count("rival no place on " + floor.Number);
            }
            return;
        }
        count("rival firm " + at.Firm);
        if (at.Firm == 0)
        {
            return;
        }
        var s = floor.Storey;
        s.Whole(out _);
        int rooms = s.Rooms(), pockets = s.Pockets();
        var solid = Enumerable.Range(0, at.Firm * 2).Select(k => (at.Y + k / at.Firm) * 64 + at.X + k % at.Firm).Where(s.Solid.Add).ToList();
        if (!s.Whole(out _) || s.Rooms() > rooms || s.Pockets() > pockets)
        {
            bad("rival in the way", seed, floor.Number);
        }
        s.Solid.ExceptWith(solid);
        s.Whole(out _);
    }
}
