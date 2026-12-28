using Triforge.Api;

namespace HyruleBelow;

/// Four chickens sing a little tune, one note each. He plays it back on the plates before them.
internal sealed class ChoirRiddle : Riddle
{
    private enum Phase { Quiet, Sings, Listens, Shocked, Bows }

    private static readonly int[] s_colors = [0xd84848, 0x4888e0, 0x48a850, 0xe0b830];
    private static readonly string[] s_wrong = ["That was a B flat.", "We rehearse for this?", "My ears!", "Again. With feeling.", "He is a drummer, isn't he.", "BAWK. That means no."];
    private int[] _tune = [];
    private int[] _rounds = [];
    private readonly int[] _hop = [0, 0, 0, 0];
    private Phase _phase;
    private int _time, _at, _on = -1, _wrong;

    public override string Hello => Hard == 0 ? "Choir practice. Listen first. Then the plates." : Hard == 1 ? "The choir has learned a longer song. We are sorry." : "The choir. Tonight: everything they know.";
    public override string Help => "Wait until they have finished. Then step on the plates in the same order.";
    public override string More => "The colours are the tune. Say them aloud while the chickens sing: red, blue, red... Then walk it.";
    public override string Bravo => Hard == 0 ? "The choir thanks you. They only know the one song." : null;

    public override void Start()
    {
        var r = Floor.Random("choir");
        _rounds = Hard switch { 0 => [2, 3, 4], 1 => [3, 4, 5], 2 => [3, 5, 6], _ => [4, 5, 7] };
        _tune = new int[_rounds[^1]];
        for (int k = 0; k < _tune.Length; k++)
        {
            do
            {
                _tune[k] = r.Below(4);
            }
            while (k > 0 && _tune[k] == _tune[k - 1]);
        }
        Count = _rounds.Length;
    }

    private int Beat => Hard switch { 0 => 34, 1 => 30, 2 => 27, _ => 24 };
    private static float X(int k) => 176 + 48 * k;

    private void Note(int k)
    {
        _hop[k] = 18;
        if (!Game.Sound.PlayEffectFile(Tower.Context, $"Content/Sounds/bok{k}.wav", (k - 1.5f) * .2f, .8f))
        {
            Game.Sound.PlayEffect(SoundEffect.Cucco);
        }
    }

    protected override void Work()
    {
        Hop();
        _time++;
        int plate = Under(_on, 4, k => (X(k), 234), 13, 12);
        bool stepped = plate >= 0 && plate != _on;
        _on = plate;
        int length = _rounds[Math.Min(Done, _rounds.Length - 1)];
        switch (_phase)
        {
            case Phase.Quiet:
                if (_time > 70 && Cy > 180)
                {
                    (_phase, _time, _at) = (Phase.Sings, 0, 0);
                }
                break;
            case Phase.Sings:
                if (_time % Beat == 1)
                {
                    if (_at == length)
                    {
                        (_phase, _time, _at) = (Phase.Listens, 0, 0);
                        Say("Your turn.", 248, 217, 70);
                        break;
                    }
                    Note(_tune[_at++]);
                }
                break;
            case Phase.Listens:
                if (stepped)
                {
                    _time = 0;
                    Note(plate);
                    if (plate != _tune[_at])
                    {
                        (_phase, _at) = (Phase.Shocked, 0);
                        Slip();
                        Game.Sound.PlayEffect(SoundEffect.Cucco);
                        Say(s_wrong[_wrong++ % s_wrong.Length], 248, 217, 100);
                    }
                    else if (++_at == length)
                    {
                        Done++;
                        (_phase, _time) = (Phase.Bows, 0);
                        Game.Sound.PlayEffect(SoundEffect.Chime);
                    }
                }
                else if (_time > 480)
                {
                    (_phase, _time, _at) = (Phase.Sings, 0, 0);   // (once more for him)
                }
                break;
            case Phase.Shocked:
            case Phase.Bows:
                if (_time > (_phase == Phase.Shocked ? 100 : 60))
                {
                    (_phase, _time, _at) = (Phase.Sings, 0, 0);
                }
                break;
        }
    }

    private void Hop()
    {
        for (int k = 0; k < 4; k++)
        {
            _hop[k] = Math.Max(0, _hop[k] - 1);
        }
    }

    // the last chord: all of them at once, and not one of them right
    protected override void After()
    {
        Hop();
        if (Won < 400 && Won is 30 or 60 or 78 or 96)
        {
            for (int k = 0; k < 4; k++)
            {
                Note(k);
            }
        }
        if (Won == 110)
        {
            Say("Thank you! Thank you!", 248, 217, 120, Numbers.Gold);
        }
    }

    public override void Draw(bool here)
    {
        for (int k = 0; k < 4; k++)
        {
            bool sings = here && _hop[k] > 0, pressed = here && _on == k;
            Put(RiddleArt.Slab(26, 24, s_colors[k], pressed), X(k) - 13, 222);
            Put(RiddleArt.Slab(18, 8, s_colors[k]), X(k) - 9, 195);
            float high = sings ? 9 * MathF.Sin(_hop[k] / 18f * MathF.PI) : 0;
            bool stares = here && _phase == Phase.Shocked;
            Stand(RiddleArt.Chicken(sings ? Age / 3 : 0, stares ? Cx > X(k) : k < 2), X(k), 200, high);
            if (sings)
            {
                Put(RiddleArt.Slab(4, 4, s_colors[k]), X(k) + 7, 176 - (18 - _hop[k]) * .8f, 260);
                Put(RiddleArt.Plain(1, 7, 0x201810), X(k) + 10, 171 - (18 - _hop[k]) * .8f, 260);
            }
        }
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        if (Lab.Lab.Has("TELLRIDDLE") && Age % 60 == 0)
        {
            Tower.Say($"choir {_phase} at {_at} done {Done} on {_on} tune {string.Join("", _tune)} link {Cx},{Cy} time {_time}");
        }
        bool Plates(int x, int y) => y is > 216 and < 252 && Enumerable.Range(0, 4).Any(k => Math.Abs(x - X(k)) < 16);
        if (_phase != Phase.Listens || _on >= 0 && _on != _tune[_at])
        {
            return walk(248, 262, null);   // (back off the plate, and wait)
        }
        return _on == _tune[_at] ? walk(248, 262, null) : walk(X(_tune[_at]), 234, (x, y) => Plates(x, y) && Math.Abs(x - X(_tune[_at])) > 16);
    }
#endif
}
