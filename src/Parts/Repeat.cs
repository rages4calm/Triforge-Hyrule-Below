using Triforge.Api;

namespace HyruleBelow;

/// The same floor several times (Special.Repeat: 23, 43, 63, 83). He rings the bell and has half a minute; then everything is as
/// it was, and he begins again beside himself: his earlier selves walk where he walked and strike where he struck. All plates
/// held at once open the stairs. The floor itself: Specials.Repeat; the selves: Repeat.Selves.
internal sealed partial class Repeat : Part
{
    private enum Phase
    {
        /// Nobody has rung: the plates only show what they do.
        Waits,

        /// A take goes on.
        Runs,

        /// It runs backwards: everybody goes to where they began, he to the next mark.
        Back,

        /// It is done: the selves play to their end, and go.
        Done,
    }

    private const string Worth = "repeat.worth";          // in the floor's notes: the foes he has had everything from
    private const int Hurry = 24, Still = 48, Near = 11;  // frames in one while he only waits; so long he stands on a plate before that

    private Floor _floor;
    private Phase _phase;
    private int _take, _time, _age, _next, _from, _length, _swing, _still, _failed, _gone;
    private bool _clear, _hurries, _rung, _hid, _held;
    private int[] _holders = [];   // for each plate: the take of whoever stands on it, -1: nobody
    private int[] _up = [];        // for each row of bars: how high they stand
    private bool[] _shut = [];
    private bool[] _behind;        // where the bars lock him in, by tile
    private IDisposable _reading, _others;

    private static bool Is(Floor floor) => floor?.Storey.Again != null;

    /// For the robot: a take runs, and which one; he may ring; what each plate carries.
    public (bool Runs, int Take, bool Rings) State => (_phase == Phase.Runs, _take, _phase == Phase.Waits);

    private int Held => _holders.Count(h => h >= 0);

    /// With several Links: the button rings the bell for the one who stands at it.
    public override (int X, int Y)? About(Floor floor) => _floor == floor && floor.Storey.Again is { } again ? (floor.ToWorldX(again.Bell.X * 8 + 8), floor.ToWorldY(again.Bell.Y * 8 + 16)) : null;

    public override void Begin(bool resumed)
    {
        Forget();
        _reading = Game.Events.Input.Read.Subscribe(Swallow);
        _others = Game.Events.Input.ReadOther.Subscribe(Swallow);
    }

    // while the time runs backwards nobody can do anything
    private void Swallow(InputArgs input)
    {
        if (_phase == Phase.Back)
        {
            input.Held = Buttons.None;
        }
    }

    public override void End()
    {
        _reading?.Dispose();
        _others?.Dispose();
        (_reading, _others) = (null, null);
        Forget();
    }

    private void Forget()
    {
        Hold(false);
        Hide(false);
        _floor = null;
        _phase = Phase.Waits;
        (_take, _time, _age, _still, _failed, _gone, _swing) = (0, 0, 0, 0, 0, 0, 0);
        (_hurries, _rung) = (false, false);
        _tracks.Clear();
        _struck.Clear();
        (_holders, _up, _shut, _behind) = ([], [], [], null);
        Calm();
    }

    private void Hold(bool on)
    {
        if (_held != on)
        {
            Game.Actors.AreHeld = _held = on;
        }
    }

    private void Hide(bool on)
    {
        if (_hid != on)
        {
            _hid = on;
            foreach (var player in Crew.All)
            {
                if (!on || Crew.Stands(player))   // (who got up or lay down meanwhile is seen again too)
                {
                    player.Do(link => link.IsHidden = on);
                }
            }
        }
    }

    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        var again = floor.Storey.Again;
        _floor = floor;
        _holders = [.. again.Plates.Select(_ => -1)];
        floor.Plan.Count = again.Plates.Count;
        floor.Plan.Done = 0;
        _shut = [.. again.Grilles.Select(_ => !floor.Record.Open)];
        _up = [.. _shut.Select(shut => shut ? RepeatArt.BarsHigh : 0)];
        for (int k = 0; k < _shut.Length; k++)
        {
            Block(floor, k, _shut[k], true);
        }
        floor.Restand();
        _behind = BehindBars(floor.Storey);
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (!Is(floor) || floor.Record.Open || !Tower.Climb.Notes.TryAdd("repeat.told" + floor.Number, 1))
        {
            return;
        }
        Tower.Hint(floor.Number switch
        {
            < 40 when Crew.IsMany => "All plates at once, please. There are not enough of you. Ring the bell to change that.",
            < 40 => "All plates at once, please. There is only one of you. Ring the bell to change that.",
            < 60 => "The green plate lifts the bars. Somebody should stay on it. You, for example.",
            < 80 => "The same again, with company. The company begins again, too.",
            _ => "Please be patient with your first self. He won't be.",
        });
    }

    public override void Leave(Floor floor, Way way) => Forget();

    /// He has had what this foe is worth, in an earlier take.
    public bool Knows(Sprite foe, Floor floor)
    {
        if (!Is(floor) || Tower.Part<Foes>().IndexOf(foe) is not (>= 0 and < 31 and var index))
        {
            return false;
        }
        int had = floor.Record.Notes.GetValueOrDefault(Worth);
        floor.Record.Notes[Worth] = had | 1 << index;
        return (had >> index & 1) != 0;
    }

    // ---- the floor in every frame

    public override void Frame(Floor floor)
    {
        if (_floor != floor || Tower.Part<Complaints>().IsOpen)   // (while he reads, no time goes by)
        {
            return;
        }
        var again = floor.Storey.Again;
        _age++;
        _swing = Math.Max(0, _swing - 1);
        if (floor.Record.Open && _phase != Phase.Done)
        {
            Finish(floor);
        }
        switch (_phase)
        {
            case Phase.Waits:
                Ring(floor, again);
                break;
            case Phase.Runs:
                Run(floor, again);
                break;
            case Phase.Back:
                Rewind(floor, again);
                break;
            case Phase.Done:
                Ring(floor, again);
                _time++;
                _gone = _tracks.Count > 0 ? _gone + 1 : 0;
                if (_gone > 150)
                {
                    _tracks.Clear();
                }
                break;
        }
        Plates(floor, again);
        Bars(floor, again);
        if (_phase is Phase.Runs or Phase.Waits && !floor.Record.Open)
        {
            floor.Plan.Done = Held;
        }
    }

    private void Finish(Floor floor)
    {
        bool played = _phase == Phase.Runs;
        Hold(false);
        Hide(false);
        (_phase, _age, _gone, _hurries) = (Phase.Done, 0, 0, false);
        Calm();
        if (!played)
        {
            _tracks.Clear();
        }
        else if (Tower.Climb.Notes.TryAdd("repeat.done", 1))
        {
            Tower.Announce("Thank you, all of you. One of you may go up.");
        }
    }

    // ---- the bell

    private void Ring(Floor floor, Again again)
    {
        bool struck = false;
        foreach (var player in Crew.Standing)
        {
            player.Do(link => struck |= link.IsSwingingSword && Reaches(floor, link, again.Bell.X * 8 + 8, again.Bell.Y * 8 + 6));
        }
        if (!struck && (Tower.Pressed & Buttons.A) != 0)
        {
            struck = Reaches(floor, Game.Link, again.Bell.X * 8 + 8, again.Bell.Y * 8 + 6);
        }
        bool first = struck && !_rung;
        _rung = struck;
        if (!first || _phase == Phase.Runs && _time < 40)
        {
            return;
        }
        _swing = 70;
        Game.Sound.PlayEffect(SoundEffect.Chime);
        Game.Sound.PlayEffect(SoundEffect.Tink);
        if (_phase != Phase.Done)
        {
            _failed = 0;
            GoBack(floor, 0, true);
        }
    }

    // his sword gets there (a place in room pixels)
    private static bool Reaches(Floor floor, PlayerCharacter link, float x, float y)
    {
        float dx = x - (link.X - floor.ToWorldX(0)) - 8, dy = y - (link.Y - floor.ToWorldY(0)) - 14;
        if (link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion)
        {
            return dx * dx + dy * dy < 36 * 36;
        }
        return link.Facing switch
        {
            Facing.Up => dy is < 4 and > -34 && Math.Abs(dx) < 17,
            Facing.Down => dy is > -4 and < 34 && Math.Abs(dx) < 17,
            Facing.Left => dx is < 4 and > -34 && Math.Abs(dy) < 17,
            _ => dx is > -4 and < 34 && Math.Abs(dy) < 17,
        };
    }

    // ---- a take

    private void Run(Floor floor, Again again)
    {
        Ring(floor, again);
        if (_phase != Phase.Runs)
        {
            return;
        }
        Take(floor);
        int steps = 1;
        bool more = _take < again.Takes - 1;
        // who stands on his plate and has nothing else to do need not wait for the clock. In the last take he waits for himself.
        _still = (Crew.IsMany ? AllWait(floor, again) : IsOnPlate(floor, again, Crew.First) && IsStill && Tower.Held == Buttons.None) && (more || Settled(_time)) ? _still + 1 : 0;
        bool hurries = _still > Still && more;
        if (hurries != _hurries)
        {
            _hurries = hurries;
            Hold(hurries);
            if (hurries)
            {
                Game.Sound.PlayEffect(SoundEffect.MagicRefill);
            }
        }
        if (hurries)
        {
            steps = Math.Min(Hurry, Again.Length - _time);
            for (int k = 1; k < steps; k++)
            {
                Same();
            }
        }
        _time += steps;
        if (!hurries)
        {
            Act(floor, again);
            int left = Again.Length - _time;
            if (left is > 0 and <= 300 && left % 60 == 0)
            {
                Game.Sound.PlayEffect(left == 60 ? SoundEffect.Chime : SoundEffect.RupeeCounter);
            }
        }
        if (_time < Again.Length)
        {
            return;
        }
        if (more)
        {
            GoBack(floor, _take + 1, false);
            return;
        }
        // the last one once more, with the same company; the bell begins all of it anew
        if (++_failed == 1 && Tower.Climb.Notes.TryAdd("repeat.failed", 1))
        {
            Tower.Hint("Not all at once. Once more, then. Or ring the bell and begin with a better plan.");
        }
        Game.Sound.PlayEffect(SoundEffect.Error);
        GoBack(floor, _take, false);
    }

    private (int X, int Y) _was;
    private readonly int[] _wasAt = new int[Crew.Most];

    private static bool IsOnPlate(Floor floor, Again again, LinkPlayer one) => PlateUnder(floor, again, one.X - floor.ToWorldX(0), one.Y - floor.ToWorldY(0)) >= 0;

    // several: one of them stands on a plate at least, the others too or right beside one, and nobody holds anything. Whom the
    // computer plays nobody waits for
    private bool AllWait(Floor floor, Again again)
    {
        bool all = true, any = false;
        for (int k = 0; k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if (!Crew.Stands(one) || one.IsComputer)
            {
                continue;
            }
            int at = one.X << 16 | one.Y & 0xffff;
            int x = one.X - floor.ToWorldX(0), y = one.Y - floor.ToWorldY(0);
            any |= PlateUnder(floor, again, x, y) >= 0;
            all &= at == _wasAt[k] && Tower.HeldBy(k) == Buttons.None && IsOnGround(one) && again.Plates.Exists(p => Math.Abs(x - p.X * 8) < 36 && Math.Abs(y + 8 - p.Y * 8) < 36);
            _wasAt[k] = at;
        }
        return any && all;
    }

    private static bool IsOnGround(LinkPlayer one)
    {
        bool ground = false;
        one.Do(link => ground = link.State == LinkState.Ground);
        return ground;
    }

    // he does not walk, and nothing carries him
    private bool IsStill
    {
        get
        {
            var at = (Game.Link.X, Game.Link.Y);
            bool still = at == _was && Game.Link.State == LinkState.Ground;
            _was = at;
            return still;
        }
    }

    // ---- back to the beginning

    private void GoBack(Floor floor, int next, bool clear)
    {
        (_next, _clear, _from, _age, _still, _hurries) = (next, clear, _phase == Phase.Runs ? _time : 0, 0, 0, false);
        _length = _from == 0 ? 16 : 30 + Math.Min(34, _from / 40);
        _phase = Phase.Back;
        Calm();
        Hold(true);
        // (who stands there when it begins: he goes by his own way)
        foreach (var player in Crew.Standing)
        {
            _starts[player.Number] = (player.X - floor.ToWorldX(0), player.Y - floor.ToWorldY(0));
        }
        if (_from > 0)
        {
            Hide(true);
            Game.Sound.PlayEffect(SoundEffect.Warp);
        }
        if (floor.Storey.Again.Foes)
        {
            foreach (var foe in Game.Actors.Sprites.Where(s => s.Exists && Tower.Part<Foes>().IsOurs(s)).ToArray())
            {
                foe.Remove();
            }
        }
    }

    private readonly Dictionary<int, (int X, int Y)> _starts = new();

    private const int Last = 12;   // frames from his old mark to the next one

    private void Rewind(Floor floor, Again again)
    {
        float part = Math.Clamp(_age / (float)Math.Max(1, _length - Last), 0, 1);
        part = part * part * (3 - 2 * part);
        _time = (int)(_from * (1 - part));
        foreach (var player in Crew.Standing)
        {
            var mark = MarkOf(again, _next, player);
            var track = _tracks.Find(t => t.Take == _take && t.Player == player.Number);
            (int X, int Y) at = track is { Steps.Count: > 0 } && _from > 0 ? PlaceOf(track, _time) : _starts.GetValueOrDefault(player.Number, mark);
            float last = Math.Clamp((_age - (_length - Last)) / (float)Last, 0, 1);
            int x = (int)MathF.Round(at.X + (mark.X - at.X) * last), y = (int)MathF.Round(at.Y + (mark.Y - at.Y) * last);
            player.Do(link =>
            {
                Machine.WakeLink();
                Game.Memory.fallhole_var1 = 0;
                (link.X, link.Y) = (floor.ToWorldX(x), floor.ToWorldY(y));
                if (_age >= _length - Last)
                {
                    link.Facing = Facing.Down;
                }
            });
        }
        if (_age < _length)
        {
            return;
        }
        if (_clear)
        {
            _tracks.Clear();
        }
        _tracks.RemoveAll(t => t.Take >= _next);
        (_take, _time, _phase, _age, _rung) = (_next, 0, Phase.Runs, 0, true);
        Hide(false);
        Hold(false);
        _struck.Clear();
        foreach (var player in Crew.Standing)
        {
            _tracks.Add(new Track { Take = _take, Player = player.Number });
        }
        if (again.Foes)
        {
            floor.Record.Beaten = 0;
            Tower.Part<Foes>().Ready(floor);
        }
        Game.Sound.PlayEffect(SoundEffect.PoofIn);
        Burst(floor, again.Marks[_take].X * 8 + 8, again.Marks[_take].Y * 8 + 8, _take);
    }

    // his body's place on a mark; the others stand beside him
    private static (int X, int Y) MarkOf(Again again, int take, LinkPlayer player)
    {
        var (x, y) = again.Marks[take];
        int k = player.Number - 1;
        return (x * 8 + (k & 1) * 6, y * 8 - 8 + (k >> 1) * 6);
    }

    // ---- plates and bars

    private static int PlateUnder(Floor floor, Again again, int x, int y)
    {
        for (int k = 0; k < again.Plates.Count; k++)
        {
            if (Math.Abs(x - again.Plates[k].X * 8) < Near && Math.Abs(y + 8 - again.Plates[k].Y * 8) < Near)
            {
                return k;
            }
        }
        return -1;
    }

    private void Plates(Floor floor, Again again)
    {
        if (_phase == Phase.Done)
        {
            for (int k = 0; k < _holders.Length; k++)
            {
                _holders[k] = _holders[k] >= 0 ? _holders[k] : k;
            }
            return;
        }
        Span<int> now = stackalloc int[again.Plates.Count];
        now.Fill(-1);
        if (_phase != Phase.Back)
        {
            foreach (var track in _tracks)
            {
                if (track.Take < _take && track.Steps.Count > 0 && StepOf(track, _time) is var step && !IsAway(step))
                {
                    var (x, y) = BodyOf(step);
                    if (PlateUnder(floor, again, x, y) is >= 0 and var p)
                    {
                        now[p] = track.Take;
                    }
                }
            }
            foreach (var player in Crew.Standing)
            {
                if (PlateUnder(floor, again, player.X - floor.ToWorldX(0), player.Y - floor.ToWorldY(0)) is >= 0 and var p)
                {
                    now[p] = _phase == Phase.Runs ? _take : p;
                }
            }
        }
        for (int k = 0; k < now.Length; k++)
        {
            if (now[k] >= 0 != _holders[k] >= 0 && _phase != Phase.Back)
            {
                Game.Sound.PlayEffect(now[k] >= 0 ? SoundEffect.Switch : SoundEffect.Thud);
            }
            _holders[k] = now[k];
        }
    }

    private void Bars(Floor floor, Again again)
    {
        for (int k = 0; k < again.Grilles.Count; k++)
        {
            var bars = again.Grilles[k];
            // (who fell down behind them while nothing goes on: they let him out)
            bool open = _phase == Phase.Done || _holders[bars.Plate] >= 0 || _phase == Phase.Waits && Crew.Standing.Any(p => IsBehind(floor, p));
            if (open == _shut[k] && (open || _phase == Phase.Back || !SomebodyIn(floor, bars)))
            {
                _shut[k] = !open;
                Block(floor, k, !open, true);
                floor.Restand();
                Game.Sound.PlayEffect(open ? SoundEffect.DoorOpen : SoundEffect.DoorShut);
            }
            _up[k] = Math.Clamp(_up[k] + (_shut[k] ? 2 : -1), 0, RepeatArt.BarsHigh);
        }
    }

    private static void Block(Floor floor, int k, bool on, bool tell)
    {
        foreach (int tile in floor.Storey.Again.Grilles[k].Tiles)
        {
            bool changes = on ? floor.Storey.Blocked.Add(tile) : floor.Storey.Blocked.Remove(tile);
            if (changes && tell)
            {
                floor.Tile(tile, null);
            }
        }
    }

    private static bool SomebodyIn(Floor floor, Again.Grille bars)
    {
        bool In(int x, int y) => x + 15 > bars.X * 8 && x < (bars.X + bars.W) * 8 && y + 15 > bars.Y * 8 && y < (bars.Y + bars.H) * 8;
        foreach (var player in Crew.Standing)
        {
            if (In(player.X - floor.ToWorldX(0), player.Y - floor.ToWorldY(0) + 8))
            {
                return true;
            }
        }
        return false;
    }

    private bool IsBehind(Floor floor, LinkPlayer player)
    {
        int x = player.X - floor.ToWorldX(0) + 8 >> 3, y = player.Y - floor.ToWorldY(0) + 16 >> 3;
        return _behind != null && (uint)(y * 64 + x) < 4096 && _behind[y * 64 + x];
    }

    // what cannot be walked to from the stairs while all bars are shut
    private static bool[] BehindBars(Storey s)
    {
        var again = s.Again;
        if (again.Grilles.Count == 0)
        {
            return null;
        }
        var shut = again.Grilles.SelectMany(b => b.Tiles).Where(t => !s.Body.Contains(t)).ToList();
        var open = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        s.Body.UnionWith(shut);
        var way = s.Explore(s.Down.X + 1, s.Down.Y + 6);
        s.Body.ExceptWith(shut);
        var bars = shut.ToHashSet();
        var cut = new bool[4096];
        for (int i = 0; i < 4096; i++)
        {
            if (open[i] >= 0 && way[i] < 0 && !bars.Contains(i) && s.Stand(i & 63, i >> 6) && !new[] { i, i + 1, i + 64, i + 65 }.Any(bars.Contains))
            {
                cut[i] = cut[i + 1] = cut[i + 64] = cut[i + 65] = true;
            }
        }
        return cut;
    }

    // ---- what is seen of it

    /// What stands over the floor's plate in the picture's corner: the time that is left. Null: nothing.
    public ModImage Plate()
    {
        if (_floor?.Storey.Again is not { } again || _phase is Phase.Waits or Phase.Done)
        {
            return null;
        }
        return RepeatArt.Clock(Math.Clamp(Again.Length - _time, 0, Again.Length), _take, again.Takes, _hurries || _phase == Phase.Back);
    }

    public override void Always()
    {
        if (Tower.View == null)
        {
            return;
        }
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f >= 11 && f <= 100 && Tower.Known(f) is { } floor && Is(floor))
            {
                Show(floor, floor.Storey.Again);
            }
        }
    }

    private void Show(Floor floor, Again again)
    {
        bool here = Tower.Here == floor, visit = _floor == floor;
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (!here && deep < 1 && (Tower.Here != null || Tower.Shown != floor && Tower.Trip is not { Way: Way.Stairs } || deep < -7))
        {
            return;   // (a floor above him)
        }
        void Put(Pic pic, int x, int y, int foot = int.MinValue)
        {
            if (here)
            {
                int wx = floor.ToWorldX(x), wy = floor.ToWorldY(y);
                Game.Graphics.DrawWorldStanding(pic.Image, 0, wx, wy, foot == int.MinValue ? wy - 8 : floor.ToWorldY(foot));
            }
            else if (Tower.Here != null || deep < 32 || Tower.Known(floor.Number + 1) is not { } over || over.Storey.At(x + pic.W / 2 >> 3, y + pic.H / 2 >> 3) is Storey.Pit or Storey.Air)
            {
                Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep, 1, 0, 0) { Behind = Tower.Here != null });
            }
        }
        bool open = floor.Record.Open;
        for (int k = 0; k < again.Marks.Count; k++)
        {
            int state = open ? 2 : !visit || _phase == Phase.Waits ? k == 0 ? 1 : 0 : _phase == Phase.Back ? k < _next ? 2 : k == _next ? 1 : 0 : k < _take ? 2 : k == _take ? 1 : 0;
            Put(RepeatArt.Mark(k, state, Tower.Frame / 16 & 1), again.Marks[k].X * 8 - 2, again.Marks[k].Y * 8 - 2);
        }
        for (int k = 0; k < again.Plates.Count; k++)
        {
            Put(RepeatArt.Plate(open && !visit ? k : visit && k < _holders.Length ? _holders[k] : -1, again.Grilles.Exists(b => b.Plate == k)), again.Plates[k].X * 8 - 2, again.Plates[k].Y * 8 - 2);
        }
        for (int k = 0; k < again.Grilles.Count; k++)
        {
            var bars = again.Grilles[k];
            int up = visit && k < _up.Length ? _up[k] : open ? 0 : RepeatArt.BarsHigh;
            Put(RepeatArt.Bars(bars.W, bars.H, up), bars.X * 8, bars.Y * 8 - RepeatArt.BarsHigh, up == 0 ? int.MinValue : (bars.Y + bars.H) * 8 - 4);
        }
        int swing = !visit || _swing <= 0 ? 0 : (_swing / 6 % 4) switch { 0 => 1, 2 => -1, _ => 0 };
        Put(TrickArt.Bell(swing, -1), again.Bell.X * 8 - 4, again.Bell.Y * 8 - 16, again.Bell.Y * 8 + 14);
        if (here && visit)
        {
            ShowSelves(floor, again);
        }
    }
}
