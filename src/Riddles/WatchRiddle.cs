using Triforge.Api;

namespace HyruleBelow;

/// Grandmother's footsteps: he may only walk while the guard looks away.
internal sealed class WatchRiddle : Riddle
{
    private enum Phase { Away, Turns, Looks, Beaten }

    private static readonly string[] s_caught = ["I SAW THAT.", "Your foot. It moved.", "Statues don't sneak.", "Back you go.", "I have eyes. Two!", "Nice try, green."];
    private static readonly string[] s_still = ["Hm. A statue.", "Nice statue.", "Was that here before?", "Ugly statue.", "...it's staring at me.", "New decoration?"];
    private static readonly string[] s_hums = ["Hm hm hmmm...", "One... two...", "Nobody ever comes.", "What's for dinner...", "La la laaa...", "Quiet night."];
    private Phase _phase;
    private int _time, _wait = 90, _still, _tries;
    private readonly (int X, int Y)[] _last = new (int, int)[Crew.Most];
    private bool _moved;
    private bool _feint;

    public override string Hello => Hard == 0 ? "Behind the guard is a plate. Past the yellow line nobody moves while he looks. He is new." : Hard == 1 ? "The guard has had training. One day of it." : "The guard drinks coffee now.";
    public override string Help => "When he turns to you: stand still. Be furniture.";
    public override string More => "Walk only while he looks away. Stop early. Two steps, stop, two steps.";
    public override string Bravo => Hard == 0 ? "He will say it was the wind." : null;

    private const float GuardX = 256, GuardY = 272;

    // several players: he sees whoever moves where he looks; else it is about the one who is nearest to him
    protected override LinkPlayer Attend()
    {
        var nearest = Crew.Nearest(Floor.ToWorldX((int)GuardX), Floor.ToWorldY((int)GuardY));
        LinkPlayer seen = null;
        _moved = false;
        Everybody(() =>
        {
            var me = Game.Players.Current;
            bool moved = (Cx, Cy) != _last[Crew.Now];
            _last[Crew.Now] = (Cx, Cy);
            _moved |= moved && me == nearest;
            if (moved && Cy > Line)
            {
                seen ??= me;
            }
        });
        _moved |= seen != null;
        return seen ?? nearest;
    }

    protected override void Work()
    {
        _time++;
        bool moved = Crew.IsMany ? _moved : (Cx, Cy) != _last[0];
        if (!Crew.IsMany)
        {
            _last[0] = (Cx, Cy);
        }
        switch (_phase)
        {
            case Phase.Away:
                if (_time == 12 && Dice.Next(2) == 0)
                {
                    Say(s_hums[Dice.Next(s_hums.Length)], GuardX, GuardY - 26, 60);
                }
                if (_time > _wait)
                {
                    _feint = Hard > 0 && !_feint && Dice.Next(3) == 0;
                    (_phase, _time) = (Phase.Turns, 0);
                    Say(Hard > 1 ? "!" : "?", GuardX, GuardY - 26, 20, Numbers.Gold);
                    Game.Sound.PlayEffect(SoundEffect.Tink);
                }
                break;
            case Phase.Turns:
                if (_time > (Hard switch { 0 => 30, 1 => 25, 2 => 21, _ => 18 }))
                {
                    (_phase, _time, _still) = (_feint ? Phase.Away : Phase.Looks, 0, 0);
                    _wait = _feint ? 30 : Wait();
                }
                break;
            case Phase.Looks:
                if (moved && _time > 4 && Cy > Line)
                {
                    Slip();
                    _tries++;
                    Say(s_caught[(_tries - 1) % s_caught.Length], GuardX, GuardY - 26, 110);
                    Throw(Floor.Storey.Down.X * 8 + 16, 150);
                    (_phase, _time) = (Phase.Away, -60);
                    break;
                }
                if (!moved && Cy > Line && ++_still == 26)
                {
                    Say(s_still[Dice.Next(s_still.Length)], GuardX, GuardY - 26, 50);
                }
                if (_time > 46 + Dice.Next(50))
                {
                    (_phase, _time) = (Phase.Away, 0);
                }
                break;
        }
        if (AnyIn(GuardX - 14, 326, 28, 22) && _phase != Phase.Looks)
        {
            Done = 1;
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
            Say("AAAH!", GuardX, GuardY - 24, 90, Numbers.Gold);
        }
    }

    private int Wait() => (Hard switch { 0 => 62, 1 => 48, 2 => 40, _ => 32 }) + Dice.Next(46);

    protected override void After()
    {
        if (Won == 160)
        {
            Say("It was the wind.", GuardX, GuardY - 14, 130);
        }
    }

    public override void Draw(bool here)
    {
        for (int k = 0; k < 46; k++)
        {
            Put(k % 2 == 0 ? s_yellow : s_black, 72 + k * 8, Line - 3);
        }
        Put(Won > 0 ? GoalsArt.PlateDown : GoalsArt.PlateUp, GuardX - 8, 330);
        if (Won > 0)
        {
            Put(RiddleArt.Lying(Guard(2, 0)), GuardX - 12, GuardY - 14, GuardY);
            return;
        }
        bool above = !here || Cy < GuardY - 6;
        int way = _phase == Phase.Looks == above ? 3 : 2;
        if (_phase == Phase.Turns)
        {
            way = _time / 7 % 2;
        }
        Stand(Guard(way, 0), GuardX, GuardY);
        if (here && _phase == Phase.Looks)
        {
            // his look, right at him
            for (int k = 1; k < 12; k++)
            {
                if ((Age / 3 - k) % 3 == 0)
                {
                    float part = k / 12f;
                    Put(s_look, GuardX - 1 + (Cx - GuardX) * part, GuardY - 20 + (Cy - 12 - GuardY + 20) * part, 480);
                }
            }
            Put(s_eye, GuardX - 9, GuardY - 40 + 2 * MathF.Sin(Age * .3f), 480);
        }
    }

    private const int Line = 186;
    private static readonly Pic s_yellow = RiddleArt.Plain(8, 3, 0xf8d840), s_black = RiddleArt.Plain(8, 3, 0x282020), s_look = RiddleArt.Plain(3, 3, 0xf84838), s_eye = RiddleArt.Eye;

    private static Pic Guard(int way, int frame) => RiddleArt.Creature(SpriteId.GreenSwordSoldier, frame, way);

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
        => Cy < 184 || _phase == Phase.Away && _time >= 0 ? Cy < 176 && _phase != Phase.Away ? 0 : walk(GuardX, 336, null) : 0;
#endif
}
