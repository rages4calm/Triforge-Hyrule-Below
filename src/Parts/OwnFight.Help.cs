using Triforge.Api;

namespace HyruleBelow;

/// What a boss of our own does for somebody who does not get him. Every blow is answered (BlowSigns). After a few blows in vain
/// he says himself what is missing; after a while without a blow the tower's voice helps; and a small show in the room shows
/// how it is done (Show), until the first blow counts. Whoever has lost to him before gets all of it sooner, the show from the
/// beginning. On the hard climb it comes later. The option "Boss tips" can take it away: words and pictures, nothing else.
internal abstract partial class OwnFight
{
    // by how much help he gets (BossTips.HelpOn): none, the first try, lost once, lost more often
    private static readonly int[] s_vain = [int.MaxValue, 5, 4, 3];           // blows in vain, one after the other
    private static readonly int[] s_dry = [int.MaxValue, 2400, 1200, 600];    // frames without one that counted
    private const int Again = 1800, Most = 3;                                 // the voice says it again, so often
    private const int Fades = 14;

    private readonly BlowSigns _signs = new();
    private readonly Show _show = new();
    private int _stage, _dry, _vain, _told;
    private bool _stuck, _solved, _said;
    private bool _right;                                                      // this blow was no wound, but the right thing
    private int _seen;                                                        // of the show, 0 to Fades
    private int _late;                                                        // a blow that met him while he was open counts for so long
    private int _heard;                                                       // the game has let him cry out so many frames ago (counts down)
    private int _firm;                                                        // so long nobody talks over what he says

    // ---- what a fight says

    /// The part of the fight he is in, 1 to 3: each has a trick of its own.
    public virtual int Stage => 1;

    /// What one does now, in pictures. Called in every frame in which it is seen; nothing: there is nothing to do but wait.
    protected virtual void Shows(Floor floor, Show show) { }

    /// What he says himself after a few blows in vain, once in each part.
    protected virtual string Why => null;

    /// What the tower's voice says when it takes too long.
    protected virtual string Hint => null;

    /// The climb's own number for whoever climbs the hard way, else the fairer one.
    protected static int Fair(int hard, int fair) => Modes.IsHard ? hard : fair;
    protected static float Fair(float hard, float fair) => Modes.IsHard ? hard : fair;

    /// Can a blow meet him at all now? (Not while he is in the air, or under the floor.)
    protected virtual bool CanBeMet => true;

    /// Go to the nearer side of this spot, and strike at it. half: how far its side is from its middle.
    protected static void StrikeAt(Show show, float fx, float fy, float x, float y, float half)
    {
        int near = fx < x ? -1 : 1;
        show.Walk(x + near * (half + 22), y + 16, false).Cut(x + near * half, y, near, 0);
    }

    /// The way of somebody who knows it: there, or a blow at that spot.
    protected static void ShowWish(Floor floor, Show show, (float X, float Y, (float X, float Y)? Strikes)? wish)
    {
        if (wish is not var (x, y, strikes))
        {
            return;
        }
        if (strikes is not var (sx, sy))
        {
            show.Walk(x, y);
            return;
        }
        var (fx, fy) = FightTools.Feet(floor);
        float dx = fx - sx, dy = fy - 8 - sy;
        bool level = Math.Abs(dx) > Math.Abs(dy);
        show.Cut(sx, sy, level ? Math.Sign(dx) : 0, level ? 0 : dy < 0 ? -1 : 1);
    }

    // ---- for the tests

    /// What the show would say now, seen or not.
    public IReadOnlyList<Show.Cue> Asked(Floor floor)
    {
        _show.Clear();
        _show.Round = (X, Y - 4, Flesh.Wide / 2 + 12, 16);
        Shows(floor, _show);
        return _show.Cues;
    }

    /// Where its footprints lead to first.
    public (float X, float Y) StepTo(Floor floor, Show.Cue walk)
    {
        var (fx, fy) = FightTools.Feet(floor);
        return _show.Way(floor, fx, fy, walk)[1];
    }

    public bool ShowIsOn => BossTips.HelpOn(_floor) is var help && help > 0 && (_stuck || help > 1 && !_solved);

    // ----

    private void BeginHelp()
    {
        _signs.Clear();
        (_stage, _dry, _vain, _told, _stuck, _solved, _said) = (0, 0, 0, 0, false, false, false);
        (_seen, _late, _heard, _firm) = (0, 0, 0, 0);
    }

    // one frame in which the game goes on
    private void Help(Floor floor)
    {
        (_late, _heard, _firm) = (Math.Max(0, _late - 1), Math.Max(0, _heard - 1), Math.Max(0, _firm - 1));
        if (_stage != Stage)
        {
            (_stage, _dry, _vain, _told, _stuck, _solved, _said) = (Stage, 0, 0, 0, false, false, false);
        }
        int help = BossTips.HelpOn(floor);
        if (IsAtTheStairs(floor) || help == 0)
        {
            return;
        }
        _dry++;
        _stuck |= _vain >= s_vain[help] || _dry >= s_dry[help];
        if (_told < Most && _dry >= s_dry[help] + _told * Again && Hint is { } hint)
        {
            _told++;
            if (Options.Announcements)
            {
                Tower.Now.Announce(hint);
            }
            else
            {
                SaysFirmly(hint);
            }
        }
    }

    private void SaysFirmly(string words)
    {
        Says(words, frames: 170);
        _firm = 150;
    }

    /// Where Link's blow meets him: the tip of the sword, on his body.
    private (float X, float Y) Spot(Floor floor)
    {
        var (fx, fy, wide, high) = Flesh;
        var (lx, ly) = FightTools.Feet(floor);
        var (dx, dy) = Game.Link.Facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
        return (Math.Clamp(lx + dx * 24, X + fx + 3, X + fx + wide - 3), Math.Clamp(ly - 8 + dy * 20, Y - Z + fy + 3, Y - Z + fy + high - 3));
    }

    /// A blow that wounds nobody was the right thing to do all the same: it is said so, and he is not stuck.
    protected void WasRight(Floor floor, float? x = null, float? y = null)
    {
        var spot = Spot(floor);
        _signs.Right(x ?? spot.X, y ?? spot.Y);
        (_right, _vain, _dry) = (true, 0, 0);
    }

    // something of Link's meets him while no blow counts
    private void Meets(Floor floor)
    {
        _right = false;
        Clinked(floor);
        if (!_right)
        {
            InVain(floor);
        }
    }

    /// A blow that does nothing. x, y: where; else at the tip of the sword.
    protected void InVain(Floor floor, float? x = null, float? y = null)
    {
        var spot = Spot(floor);
        _signs.Nothing(x ?? spot.X, y ?? spot.Y);
        _vain++;
        int help = BossTips.HelpOn(floor);
        if (help > 0 && !_said && _vain >= s_vain[help] && Why is { } why)
        {
            _said = true;
            SaysFirmly(why);
        }
    }

    protected void Counted(Floor floor)
    {
        var spot = Spot(floor);
        _signs.Counted(spot.X, spot.Y, _heard > 0);
        (_dry, _vain, _stuck, _solved, _heard) = (0, 0, false, true, 0);
    }

    // a weapon that is no sword: the game lets none touch him while he is shut, so they would fly through him without a word
    private static readonly HashSet<AncillaId> s_weapons = [AncillaId.SomariaBullet, AncillaId.FireRodShot, AncillaId.Boomerang, AncillaId.Arrow, AncillaId.IceRodShot, AncillaId.SwordBeam, AncillaId.Hookshot];

    private bool IsMetByOther(Floor floor)
    {
        var (fx, fy, wide, high) = Flesh;
        float left = floor.ToWorldX(0) + X + fx, top = floor.ToWorldY(0) + Y - Z + fy;
        if (Crew.Is(static () => Game.Link.ItemInUse == ItemId.Hammer))
        {
            return Crew.Is(HammersAt, floor);
        }
        return Game.Actors.Ancillas.Any(a => s_weapons.Contains(a.Id) && a.X + 8 > left && a.X < left + wide && a.Y + 8 > top && a.Y < top + high);
    }

    private bool HammersAt(Floor floor)
    {
        var (x, y) = Spot(floor);
        var (lx, ly) = FightTools.Feet(floor);
        return Game.Link.ItemInUse == ItemId.Hammer && FightTools.Far(x, y, lx, ly - 8) < 30;
    }

    private void DrawHelp(Floor floor)
    {
        bool on = ShowIsOn && !IsAtTheStairs(floor);
        if (Tower.Now.Playing)
        {
            _seen = Math.Clamp(_seen + (on ? 1 : -1), 0, Fades);
        }
        if (_seen > 0)
        {
            _show.Clear();
            _show.Round = (X, Y - 4, Flesh.Wide / 2 + 12, 16);
            Shows(floor, _show);
            _show.Draw(floor, _seen / (float)Fades, Dangers(floor).Where(d => FightTools.Far(d.X, d.Y, X, Y - 6) > 12).Select(d => ((float)d.X, (float)d.Y)));
        }
        _signs.Draw(floor);
    }
}
