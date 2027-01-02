using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// Gerald, a Stalfos. He does not fight: he works here, and he sweeps up what Link breaks. On thirteen floors his story goes
/// on: a complaint, a strike, a holiday, a promotion, and on 98 a pot that Link may break.
/// He counts every pot of the climb (Climb.Notes "gerald.pots").
internal sealed class Gerald : Part
{
    public override bool OnlyInHundred => true;

    private enum At { Sweeps, Strikes, Away, Honoured, Wanted, Left }

    /// says: one after the other as he is asked. clean: said first when Link has not broken a single pot so far.
    private sealed record Stop(int Floor, At Does, string[] Says, string Clean = null, bool Hat = false, bool Tie = false);

    private static readonly Stop[] s_stops =
    [
        new(3, At.Sweeps, ["Gerald. I sweep here. You must be the noise.", "Please go around. I just did this bit."]),
        new(8, At.Sweeps, ["You again. Do you have an appointment?", "I am a skeleton. I still have back pain. Think about that."]),
        new(16, At.Sweeps, ["I have written a complaint. It is about you.", "I spelled your name wrong. On purpose."], "I wanted to complain about you. Then you broke nothing. A whole evening wasted."),
        new(23, At.Sweeps, ["Complaint number nine. How do you spell \"menace\"?", "It is not personal. It says so on page four."], "Not one pot. I check, you know. What are you planning?"),
        new(29, At.Strikes, ["What do we want? Whole pots! When do we want them? Before you came!", "The strike ends at five. Then I sweep up after the strike.", "It is only me. The others have no hands."]),
        new(38, At.Away, []),
        new(63, At.Sweeps, ["The beach was full of bones. I made friends.", "I built a sandcastle. Somebody walked through it. I thought of you."], Hat: true),
        new(72, At.Sweeps, ["I have been promoted. Same broom. Longer title.", "Senior Vice Sweeper. The tie is real. The neck is optional."], Tie: true),
        new(79, At.Honoured, ["Employee of the month. It was close. The mop came second.", "I voted for the mop."], Tie: true),
        new(86, At.Wanted, ["They wanted a picture of the most expensive guest.", "It is your good side. I swept the other one up."], "Fewest pots broken. Ever. I look at it when I am sad.", Tie: true),
        new(92, At.Sweeps, ["Him on the roof never wipes his feet either.", "I am not worried about you. I have just swept up there. Don't make it for nothing."], Tie: true),
        new(95, At.Sweeps, ["It is my day off. I am not here.", "If something breaks now, I am REALLY not here."], Hat: true),
        new(98, At.Left, []),
    ];

    private static readonly string[] s_scolds =
    [
        "That was my grandmother's.", "That WAS my grandmother.", "I had just glued that one.", "There are rupees in them? Eleven years, and nobody told me.",
        "I am not angry. I am a skeleton. This is my face.", "Take your time. I have been dead for a while.", "Do you do this at home, too?", "That one had a name. It was Potrick.",
    ];

    private static readonly string[] s_ouches =
    [
        "That is attached, you know. Mostly.", "And that was for what?", "My neck had a guarantee. Had.", "I can do this all day. I have no other plans.",
    ];

    private const string Pots = "gerald.pots", Scolds = "gerald.scolds", Ouches = "gerald.ouches", Said = "gerald.said", Gift = "gerald.gift";
    private const int Stays = 190, Pop = 96, Turns = 52;

    private readonly Dictionary<int, ushort> _pots = new();
    private (int X, int Y)? _place;     // tiles; his feet's two by two
    private Stop _stop;
    private string _bubble, _next;
    private int _bubbleAge, _pop = -1, _stare, _broken, _burst = -1;
    private bool _swung, _near, _right;
    private IDisposable _listening;

    /// For the tests: where he (or his sign) stands on this floor, in tiles.
    public (int X, int Y)? Standing => _place;

    /// All pots Link has broken in this climb.
    public static int Broken => Tower.Climb.Notes.GetValueOrDefault(Pots);

    public override void Begin(bool resumed)
    {
        Forget();
        _listening = Crew.Listen((input, _, who) =>
        {
            if (_near && Tower.Playing && IsFrom(who))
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
        _pots.Clear();
        (_place, _stop, _bubble, _next) = (null, null, null, null);
        (_bubbleAge, _pop, _stare, _broken, _burst) = (0, -1, 0, 0, -1);
        (_swung, _near) = (false, false);
    }

    private sealed record Spot(int X, int Y, bool Easel, int Firm);

    private readonly ConditionalWeakTable<Floor, Spot> _spots = new();

    /// Where he stands on this floor; null: he has nothing to do here, or there is no room for him.
    public (int X, int Y)? PlaceOn(Floor floor) => _spots.TryGetValue(floor, out var spot) ? (spot.X, spot.Y) : null;

    /// So many tiles beside each other are shut there (0: he can be walked through).
    public int FirmOn(Floor floor) => _spots.TryGetValue(floor, out var spot) ? spot.Firm : 0;

    /// A picture stands beside him there.
    public bool HasEaselOn(Floor floor) => _spots.TryGetValue(floor, out var spot) && spot.Easel;

    // near the pots: that is where the work is; else where he is seen from the stairs
    public override void Plan(Floor floor)
    {
        if (Array.Find(s_stops, s => s.Floor == floor.Number) is not { } stop)
        {
            return;
        }
        if (floor.Number == 95)
        {
            _spots.AddOrUpdate(floor, new Spot(36, 33, false, 2));   // (the garden's own quiet corner)
            return;
        }
        var near = floor.Storey.Pots.Count > 0 ? floor.Storey.Pots : [(floor.Storey.Down.X + 1, floor.Storey.Down.Y + 8)];
        bool easel = stop.Does is At.Honoured or At.Wanted;
        var at = easel ? Quiet.Place(floor, "gerald", 3, 6, 3, 2, near, 5) ?? Quiet.Place(floor, "gerald", 2, 5, 2, 2, near, 5) : null;
        int firm = at != null ? 5 : 2;   // (so many tiles beside each other are shut)
        at ??= easel ? Quiet.Place(floor, "gerald", 2, 5, 2, 1, near, 2) ?? Quiet.Place(floor, "gerald", 1, 4, 1, 1, near, 2) : null;
        easel = at != null;
        at ??= Quiet.Place(floor, "gerald", 3, 3, 3, 2, near, 2) ?? Quiet.Place(floor, "gerald", 2, 2, 2, 2, near, 2);
        firm = at == null ? 0 : firm;   // (where it is too narrow for that, one may walk right through him: rather so than not at all)
        at ??= Quiet.Place(floor, "gerald", 1, 1, 1, 1, near);
        if (at is { } place)
        {
            _spots.AddOrUpdate(floor, new Spot(place.X, place.Y, easel, firm));
        }
    }

    private bool _easel;

    public override void Drawn(Floor floor)
    {
        Forget();
        _place = PlaceOn(floor);
        if (_place is not { } at)
        {
            return;
        }
        _stop = Array.Find(s_stops, s => s.Floor == floor.Number);
        _easel = HasEaselOn(floor);
        if (floor.Number == 95 && !Garden.StandsOn(floor) || _stop.Does == At.Left && floor.Record.Notes.ContainsKey(Gift))
        {
            _burst = _stop.Does == At.Left ? 999 : -1;
            if (_burst < 0)
            {
                (_place, _stop) = (null, null);
            }
            return;
        }
        int firm = _spots.TryGetValue(floor, out var spot) ? spot.Firm : 0;
        if (firm > 0)
        {
            Firm(floor, at.X, at.Y, true);
        }
        if (firm > 2)
        {
            Firm(floor, at.X + 3, at.Y, true);
        }
    }

    private static void Firm(Floor floor, int x, int y, bool on)
    {
        for (int k = 0; k < 4; k++)
        {
            floor.Tile((y + k / 2) * 64 + x + k % 2, on ? TileBehavior.Solid : null);
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        _bubble = _next = null;
        _near = false;
    }

    public override void Arrive(Floor floor, Way way) => _pots.Clear();

    public override (int X, int Y)? About(Floor floor) => _place is { } at ? (floor.ToWorldX(at.X * 8 + 8), floor.ToWorldY(at.Y * 8 + 8)) : null;

    public override void Frame(Floor floor)
    {
        _near = false;
        With = Crew.Now;
        Count(floor);
        if (_stop == null || _place is not { } at)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        int x = at.X * 8, y = at.Y * 8, dx = lx - x, dy = ly + 8 - y;
        bool close = Math.Abs(dx) < 26 && Math.Abs(dy) < 26;
        if (_stop.Does == At.Left)
        {
            Unwrap(floor, x, y, close);
            return;
        }
        if (_stop.Does == At.Away)
        {
            return;   // (he is at the beach)
        }
        if (_pop >= 0 && ++_pop > Pop)
        {
            _pop = -1;
            Say(Next(Ouches, s_ouches));
        }
        // a blow: his head comes off. He is used to it.
        bool swings = Game.Link.IsSwingingSword;
        if (swings && !_swung && _pop < 0 && close && Faces(dx, dy))
        {
            _pop = 0;
            _bubble = _next = null;
            Game.Sound.PlayEffect(SoundEffect.EnemyHit);
        }
        _swung = swings;
        if (_stare > 0 && --_stare == 0)
        {
            Say(_next);
            _next = null;
        }
        if (_pop < 0 && _stare == 0 && close && !Quiet.IsBusy())
        {
            _near = true;
            if (_bubble == null)
            {
                var sign = GardenArt.Sign("A: Talk", Numbers.White);
                Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(x + 8 - sign.Width / 2), sign.Width), floor.ToWorldY(y - 28), 3);
            }
            if ((Tower.Pressed & Buttons.A) != 0)
            {
                Answer(floor);
            }
        }
    }

    /// Link looks (or spins) towards somebody who is so far the other way.
    public static bool Faces(int dx, int dy) => Game.Link.Facing switch
    {
        Facing.Up => dy > 4,
        Facing.Down => dy < -4,
        Facing.Left => dx > 4,
        _ => dx < -4,
    } || Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;

    private void Answer(Floor floor)
    {
        var notes = floor.Record.Notes;
        int said = notes.GetValueOrDefault(Said);
        var says = _stop.Says.ToList();
        if (_stop.Clean != null && Broken == 0)
        {
            says.Insert(0, _stop.Clean);
        }
        if (floor.Number == 95 && Tower.Part<Complaints>().IsManagement)
        {
            says.Insert(0, "You have read all of them. So you are the management. ... Boss.");
        }
        notes[Said] = said + 1;
        Say(says[said % says.Count]);
        Tower.SaveSoon();
    }

    private void Say(string text)
    {
        if (text != null)
        {
            (_bubble, _bubbleAge) = (text, 0);
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
        }
    }

    // one after the other through the whole climb; null: he has said them all
    private static string Next(string note, string[] lines)
    {
        var notes = Tower.Climb.Notes;
        int k = notes.GetValueOrDefault(note);
        notes[note] = k + 1;
        return k < lines.Length ? lines[k] : note == Ouches ? lines[k % lines.Length] : null;
    }

    // ---- pots

    private void Count(Floor floor)
    {
        foreach (var (x, y) in floor.Storey.Pots)
        {
            int at = y * 64 + x;
            ushort now = Game.Memory.Get_dung_bg2(at);
            if (!_pots.TryGetValue(at, out ushort pot))
            {
                _pots[at] = now;
            }
            else if (pot != 0 && now != pot)
            {
                _pots[at] = 0;
                Tower.Climb.Notes[Pots] = Broken + 1;
                _broken++;
                if (_stop is { Does: not (At.Away or At.Left) } && _pop < 0)
                {
                    // (first he only looks. The words come when it has become quiet)
                    _next ??= Next(Scolds, s_scolds) ?? (_broken % 2 == 1 ? $"Number {Broken}. I keep a list." : $"{Broken}.");
                    _stare = Turns;
                    _bubble = null;
                }
            }
        }
    }

    // ---- the pot that is meant to be broken

    private void Unwrap(Floor floor, int x, int y, bool close)
    {
        if (_burst >= 0)
        {
            if (_burst < 999)
            {
                _burst++;
            }
            if (_burst == 70)
            {
                Say("I will sweep that up. Go. -G.");
            }
            return;
        }
        var (lx, ly) = floor.LinkAt;
        bool swings = Game.Link.IsSwingingSword, hit = swings && !_swung && close && Faces(lx - x, ly + 8 - y);
        _swung = swings;
        if (close && !Quiet.IsBusy())
        {
            _near = true;
            hit |= (Tower.Pressed & Buttons.A) != 0;
        }
        if (!hit)
        {
            return;
        }
        _burst = 0;
        floor.Record.Notes[Gift] = 1;
        Firm(floor, x / 8, y / 8, false);
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        Game.Sound.PlayEffect(SoundEffect.ItemGet);
        Crew.Each(link => Game.Memory.link_health_current = Game.Memory.link_health_capacity);
        Game.Link.Rupees += 100;
        Tower.Part<Numbers>().Show("+100", Numbers.Green, floor.ToWorldX(x + 8), floor.ToWorldY(y - 12));
        Tower.SaveSoon();
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding || _stop == null || _place is not { } at)
        {
            return;
        }
        int x = floor.ToWorldX(at.X * 8), y = floor.ToWorldY(at.Y * 8), foot = y + 15, t = Tower.Frame;
        // (what is drawn first is in front)
        if (_bubble != null && Tower.Playing)
        {
            // over him; under him where the hearts would hide it
            int high = GeraldArt.Bubble(_bubble, false).Height, top = foot - 30 - high;
            bool below = _easel || top - Machine.Top < 56;
            var bubble = GeraldArt.Bubble(_bubble, below);
            Game.Graphics.DrawWorldInFront(bubble, 0, Machine.KeepIn(x + 8 - bubble.Width / 2, bubble.Width), below ? foot + 4 : top, 3);
            if (++_bubbleAge > Stays)
            {
                _bubble = null;
            }
        }
        switch (_stop.Does)
        {
            case At.Away:
                Stand(GeraldArt.Board("Gerald is on holiday.", "Please break nothing.", "Back on floor 63."), x + 8, foot);
                Stand(GeraldArt.Broom[1], x + 60, foot);
                break;
            case At.Left when _burst < 0:
                Stand(GeraldArt.Board("Break this one. -G."), x + 8, foot - 10);
                Stand(GeraldArt.GiftPot, x + 8, foot + 1);
                break;
            case At.Left:
                Shards(x, foot);
                break;
            default:
                Himself(floor, x, foot, t);
                break;
        }
    }

    private void Shards(int x, int foot)
    {
        Stand(GeraldArt.Heap[1], x + 8, foot);
        for (int k = 0; k < 10 && _burst < 40; k++)
        {
            float a = k * .628f, far = _burst * (1 + k % 3 * .4f);
            int high = (int)(_burst * 2.2f - _burst * _burst * .07f);
            Game.Graphics.DrawWorldInFront(GeraldArt.Shard, 0, x + 6 + (int)(MathF.Cos(a) * far), foot - 8 + (int)(MathF.Sin(a) * far * .5f) - high, 3);
        }
    }

    // a picture with its middle and its lower edge here
    private static void Stand(ModImage image, int middle, int foot, int over = 0) =>
        Game.Graphics.DrawWorldStanding(image, 0, middle - image.Width / 2, foot - image.Height + 1, foot + over);

    private void Himself(Floor floor, int x, int foot, int t)
    {
        if (GeraldArt.Him() is not { } him)
        {
            return;
        }
        if (_easel)
        {
            bool wanted = _stop.Does == At.Wanted;
            _link ??= wanted && Tower.Frame % 8 == 0 ? Game.Link.Picture()?.Image : null;
            Stand(GeraldArt.Portrait(wanted ? _link : GeraldArt.Whole(), wanted ? _link == null ? "nobody" : "link" : "gerald"), x + 32, foot);
        }
        var (lx, _) = Crew.IsMany ? floor.NearestLink(x - floor.ToWorldX(0), foot - floor.ToWorldY(0)) : floor.LinkAt;
        bool watches = _stare > 0 || _pop >= 0 || _near || _bubble != null, works = _stop.Does is At.Sweeps or At.Strikes && !watches && floor.Number != 95;
        if (watches)
        {
            _right = lx > x - floor.ToWorldX(0);
        }
        else if (works && t % 160 == 0)
        {
            _right = !_right;
        }
        int step = works ? t / 20 % 2 : 0, bend = _pop is > 40 and < 60 ? 3 : 0;
        // the heap grows with every pot on this floor
        if (_stop.Does == At.Sweeps && floor.Number != 95)
        {
            Stand(GeraldArt.Heap[Math.Min(5, _broken)], x + (_right ? 27 : -11), foot + 1);
        }
        int bodyTop = foot - him.Body.Height + 1 + bend;
        Draw(him.Body, x, bodyTop, foot);
        if (_stop.Tie)
        {
            Draw(GeraldArt.Tie, x + 6, bodyTop, foot + 1);
        }
        // his head: on its neck, or on its way
        int hx = x, hy = bodyTop - him.Head.Height + step;
        if (_pop >= 0)
        {
            int away = _right ? -20 : 20;
            float part = _pop < 24 ? _pop / 24f : _pop < 50 ? 1 : Math.Max(0, 1 - (_pop - 50) / 16f);
            int high = (int)(MathF.Sin(part * MathF.PI) * (_pop < 24 ? 22 : 8)), down = (int)(part * (foot - him.Head.Height - hy));
            (hx, hy) = (x + (int)(away * part), hy + down - high);
        }
        bool looksRight = _pop is > 0 and < 50 ? t / 6 % 2 == 0 : _right;
        Game.Graphics.DrawWorldStanding(him.Head, 0, hx, hy, foot + 2, 2, !looksRight);
        if (_stop.Hat)
        {
            Draw(GeraldArt.Hat, hx - 1, hy - 3, foot + 3);
        }
        if (_stop.Does == At.Strikes)
        {
            var board = GeraldArt.Board("ON STRIKE", "Ask me why.");
            Draw(board, x + 20 - board.Width / 2, bodyTop - board.Height + 4 - (works ? t / 14 % 2 * 2 : 0), foot + 4);
        }
        else if (_stop.Does == At.Sweeps && floor.Number != 95)
        {
            int swing = works ? t / 12 % 2 : 0;
            Draw(GeraldArt.Broom[_right ? 1 : 0], x + (_right ? 5 : -7) + (works ? swing * 3 - 1 : 0), foot - 16, foot + 4);
        }
    }

    private ModImage _link;

    private static void Draw(ModImage image, int x, int y, int foot) => Game.Graphics.DrawWorldStanding(image, 0, x, y, foot);
}
