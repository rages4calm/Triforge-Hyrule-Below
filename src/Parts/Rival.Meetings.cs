using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// Where one meets them on the way up. Each meeting has some floors to choose from; it comes on the first visit to one of them,
/// where there is room for it, and only once in a climb.
internal sealed partial class Rival
{
    internal enum Meet { None, Hello, Flag, Stairs, Falls, Owes, Stuck, Podium, Last, Rests, Lawn }

    private sealed record Slot(Meet What, params int[] Floors);

    // (not on Gerald's floors where they would need his room, and never on a captain's or a boss's)
    private static readonly Slot[] s_slots =
    [
        new(Meet.Hello, 4, 6, 7), new(Meet.Flag, 6, 7, 9),
        new(Meet.Stairs, 11, 12, 13), new(Meet.Owes, 14, 13), new(Meet.Falls, 17, 18, 19),
        new(Meet.Flag, 21, 22), new(Meet.Stairs, 24, 26), new(Meet.Falls, 27, 28),
        new(Meet.Stairs, 31, 32, 33), new(Meet.Owes, 34, 33), new(Meet.Flag, 36, 37), new(Meet.Falls, 38, 39),
        new(Meet.Flag, 41, 42), new(Meet.Stairs, 43, 44), new(Meet.Falls, 46, 47, 48, 49),
        new(Meet.Stairs, 51, 52), new(Meet.Flag, 53, 54), new(Meet.Falls, 56, 57, 58, 59),
        new(Meet.Flag, 61, 62), new(Meet.Stuck, 64, 66, 67), new(Meet.Stairs, 66, 67), new(Meet.Falls, 68, 69),
        new(Meet.Flag, 71, 73), new(Meet.Stairs, 74, 76), new(Meet.Falls, 77, 78),
        new(Meet.Falls, 81, 82, 83), new(Meet.Podium, 84, 83, 87), new(Meet.Flag, 87, 88, 89),
        new(Meet.Stairs, 91, 93), new(Meet.Flag, 94, 96, 97), new(Meet.Last, 99),
    ];

    /// X, Y: tiles, the left upper corner of what is shut there (Firm tiles beside each other, two high; 0: nothing is).
    private sealed record Spot(int X, int Y, int Firm);

    private readonly ConditionalWeakTable<Floor, Spot> _spots = new();

    private Meet _meet;
    private int _which;                // of the lines and flags
    private int _x, _y;                // the middle of their feet, room pixels
    private int _phase, _age;          // of the meeting; frames in this phase
    private string _act;               // a movement that is played once; null: what the meeting says
    private int _actAge, _actFor;
    private string _text;
    private int _textAge;
    private bool _right, _swung, _firm;
    private int _medal;
    private Meet _force;               // (only the tests)

    /// For the tests: what is met on this floor, and where.
    public (Meet What, int X, int Y, int Phase) Now => (_meet, _x, _y, _phase);

    /// For the tests: what they say now; does A mean them?
    public string Says => _text;
    public bool Wants => _near;

    /// For the tests: this meeting on the next floor.
    public void Force(Meet what) => _force = what;

    /// For the tests: the tiles that are shut there.
    public (int X, int Y, int Firm)? PlaceOn(Floor floor) => _spots.TryGetValue(floor, out var spot) ? (spot.X, spot.Y, spot.Firm) : null;

    public static bool NeedsRoom(Meet what) => what is Meet.Hello or Meet.Flag or Meet.Owes or Meet.Stuck or Meet.Podium or Meet.Last;

    /// For the tests: a meeting that needs room may come on this floor; only here: there is no other floor for it.
    public static bool MayCome(int floor) => s_slots.Any(s => NeedsRoom(s.What) && s.Floors.Contains(floor));

    private void Forget()
    {
        (_meet, _which, _phase, _age, _act, _text, _swung, _firm, _near, _medal) = (Meet.None, 0, 0, 0, null, null, false, false, false, 0);
        (_seat, _comes) = (0, 0);
    }

    // ---- where

    // the widest of what may come here decides: the podium, a chest, somebody with a rucksack, a flag
    public override void Plan(Floor floor)
    {
        var may = s_slots.Where(s => NeedsRoom(s.What) && s.Floors.Contains(floor.Number)).Select(s => s.What).ToList();
        if (may.Count == 0)
        {
            return;
        }
        var s = floor.Storey;
        (int X, int Y) down = (s.Down.X + 1, s.Down.Y + 9), up = (s.Up.X + 1, s.Up.Y + 9);
        (int, int)[] near = may.Contains(Meet.Last) ? [up] : may.Contains(Meet.Hello) ? [down] : [down, up];
        if (may.Contains(Meet.Podium))
        {
            Try(3, 8, 5, 3, 8);
        }
        if (may.Contains(Meet.Stuck) || may.Contains(Meet.Owes))
        {
            Try(may.Contains(Meet.Stuck) ? 5 : 3, 5, 4, 3, 4);
        }
        Try(4, 3, 4, 2, 0);
        Try(2, 2, 2, 2, 0);

        void Try(int left, int right, int above, int below, int firm)
        {
            for (int k = 0; k < 4 && PlaceOn(floor) == null; k++)
            {
                if (Quiet.Place(floor, "rival" + k, left, right, above, below, near, firm) is { } at && !IsTaken(floor, at))
                {
                    _spots.AddOrUpdate(floor, new Spot(at.X, at.Y, firm));
                }
            }
        }
    }

    // Gerald or a complaint is there already
    private static bool IsTaken(Floor floor, (int X, int Y) at) =>
        new[] { Tower.Part<Gerald>().PlaceOn(floor), Tower.Part<Complaints>().PlaceOn(floor) }.Any(p => p is { } other && Math.Abs(other.X - at.X) < 9 && Math.Abs(other.Y - at.Y) < 7);

    // ---- which

    public override void Arrive(Floor floor, Way way)
    {
        Forget();
        if (!IsHere || Tower.Stage)
        {
            return;
        }
        int n = floor.Number;
        bool isNew = n > Note(Top);
        if (isNew)
        {
            Reached(n);
        }
        if (n == 0 || floor.Kind is FloorKind.Boss or FloorKind.Garden)
        {
            ArriveToRest(floor, way);
            return;
        }
        if (floor.Record.Notes.TryGetValue(Is, out int kept))
        {
            (_meet, _which) = ((Meet)(kept / 100), kept % 100);
        }
        else if (isNew || _force != Meet.None)
        {
            Choose(floor);
        }
        if (_meet == Meet.None || !NeedsRoom(_meet))
        {
            return;
        }
        if (!_spots.TryGetValue(floor, out var spot))
        {
            _meet = Meet.None;
            return;
        }
        (_x, _y) = (spot.X * 8 + Math.Max(2, spot.Firm) * 4, spot.Y * 8 + 15);
        if (_meet is Meet.Stuck or Meet.Owes && floor.Record.Notes.ContainsKey(Free))
        {
            _phase = 1;
        }
        if (Note(Top) > n && _meet is not (Meet.Flag or Meet.Owes))
        {
            // (they have gone on; the chest is still there)
            (_meet, _phase) = _meet == Meet.Stuck ? (Meet.Owes, 1) : (Meet.None, 0);
        }
        if (_meet is Meet.Hello or Meet.Stuck or Meet.Podium or Meet.Last)
        {
            Notes[At] = n * Mille + 500;
        }
    }

    private const string Is = "rival.is", Free = "rival.free", Did = "rival.did.";

    private void Choose(Floor floor)
    {
        for (int k = 0; k < s_slots.Length; k++)
        {
            var (what, floors) = (s_slots[k].What, s_slots[k].Floors);
            int turn = Array.IndexOf(floors, floor.Number);
            if (_force != Meet.None)
            {
                (what, turn) = (_force, 99);
            }
            // (the seed's own favourite, or one after it where that did not do. What tells the story comes as soon as it can)
            int wanted = what is Meet.Flag or Meet.Stairs or Meet.Falls ? Chance("slot", k).Below(floors.Length) : 0;
            if (turn < wanted || Notes.ContainsKey(Did + k) || NeedsRoom(what) && PlaceOn(floor) == null
                || what is Meet.Flag or Meet.Owes or Meet.Stairs or Meet.Falls && !IsAhead(floor.Number))
            {
                continue;
            }
            (_meet, _which, _force) = (what, k, Meet.None);
            if (NeedsRoom(what))
            {
                Notes[Did + k] = 1;
                floor.Record.Notes[Is] = (int)what * 100 + k;
            }
            Tower.Say($"RIVAL: floor {floor.Number}: {what}, they are at {Note(At)}");
            return;
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        Harden(floor, false);
        Forget();
    }

    // ---- what happens

    public override (int X, int Y)? About(Floor floor) => IsHere && _meet != Meet.None ? (floor.ToWorldX(_x), floor.ToWorldY(_y)) : null;

    public override void Frame(Floor floor)
    {
        _near = false;
        if (!IsHere || Tower.Stage)
        {
            return;
        }
        if (Tower.Frame % 60 == 0)
        {
            Climbs();
            Tells(floor);
        }
        if (_medal == 0)
        {
            _who = Crew.Now;
        }
        _age++;
        _medal = Math.Max(0, _medal - 1);
        if (_act != null && ++_actAge >= _actFor)
        {
            _act = null;
        }
        if (_text != null && ++_textAge > 130 + _text.Length)
        {
            _text = null;
        }
        switch (_meet)
        {
            case Meet.Hello: Talks(floor, "meets", RivalLines.Meets); break;
            case Meet.Last: Talks(floor, "last", RivalLines.Last); break;
            case Meet.Flag: Known_(); break;
            case Meet.Stairs: GoesUp(floor); break;
            case Meet.Falls: Falling(floor); break;
            case Meet.Owes: Owes(floor); break;
            case Meet.Stuck: IsStuck(floor); break;
            case Meet.Podium: Honours(floor); break;
            case Meet.Rests or Meet.Lawn: Rests(floor); break;
        }
        _swung = Game.Link.IsSwingingSword;
    }

    private static void Known_()
    {
        if (Note(Known) == 0)
        {
            Notes[Known] = 1;
            Tower.SaveSoon();
        }
    }

    private void Say(string text)
    {
        if (text != null)
        {
            (_text, _textAge) = (text, 0);
            Game.Sound.PlayEffect(SoundEffect.TextLetter);
            Known_();
        }
    }

    private void Do(string act, int frames) => (_act, _actAge, _actFor) = (act, 0, frames);

    private void Next(int phase) => (_phase, _age) = (phase, 0);

    // how far Link's feet are from here
    private static (int X, int Y) From(Floor floor, int x, int y)
    {
        var (lx, ly) = floor.LinkAt;
        return (lx + 8 - x, ly + 22 - y);
    }

    private static bool IsClose(Floor floor, int x, int y, int wide, int high) => From(floor, x, y) is var (dx, dy) && Math.Abs(dx) < wide && Math.Abs(dy) < high;

    // A pressed beside them; else only the hint over it
    private bool Asks(Floor floor, string hint, int up)
    {
        if (Quiet.IsBusy() || Quiet.IsFight(40))
        {
            return false;
        }
        (_near, _who) = (true, Crew.Now);
        if (_text == null)
        {
            var sign = GardenArt.Sign("A: " + hint, Numbers.White);
            ToRead(sign, Machine.KeepIn(floor.ToWorldX(_x - sign.Width / 2), sign.Width), floor.ToWorldY(_y - up));
        }
        return (Tower.Pressed & Buttons.A) != 0;
    }

    // a blow: they are offended, and that is all. True: just now
    private bool IsStruck(Floor floor)
    {
        var (dx, dy) = From(floor, _x, _y);
        if (_act == "ouch" || !Game.Link.IsSwingingSword || _swung || Math.Abs(dx) >= 30 || Math.Abs(dy) >= 28 || !Gerald.Faces(dx, dy))
        {
            return false;
        }
        Do("ouch", 40);
        Game.Sound.PlayEffect(SoundEffect.EnemyHit);
        Say(Next("ouches", RivalLines.Ouches, floor.Number));
        return true;
    }

    // they stand there and tell something, line by line; the first one by themselves
    private void Talks(Floor floor, string pool, string[] lines)
    {
        _right = From(floor, _x, _y).X > 0;
        if (IsStruck(floor))
        {
            return;
        }
        bool begins = Note("rival.l." + pool) == 0 && _text == null && IsClose(floor, _x, _y, 72, 64) && !Quiet.IsFight(32) && !Quiet.IsBusy();
        if (begins || IsClose(floor, _x, _y, 30, 26) && Asks(floor, "Talk", 60))
        {
            Say(Tale(pool, lines, floor.Number));
            Tower.SaveSoon();
        }
    }

    // ---- at the stairs: just gone

    private const int Beside = 34;

    // the wall's upper edge, or the edge of the open doorway: above it nothing is seen of them
    private static int Edge(Floor floor) => Storeys.Top * 8 + (floor.Record.Open ? 8 : 0);

    private void GoesUp(Floor floor)
    {
        int door = floor.Storey.Up.X * 8 + 16, foot = (Storeys.Top + 7) * 8;
        switch (_phase)
        {
            case 0:
                bool left = floor.StandTile((door - Beside) / 8 - 1, foot / 8 - 2);
                (_x, _y, _right) = (door + (left ? -Beside : Beside), foot, left);
                Next(1);
                break;
            case 1:
                // (they have waited to be seen)
                if (IsClose(floor, door, foot, 116, 104) && _age > 20)
                {
                    Notes[Did + _which] = 1;
                    Say(Note(Kind) > 0 ? Next("kindcalls", RivalLines.KindCalls) : Next("calls", RivalLines.Calls));
                    Next(2);
                }
                break;
            case 2 when _age > 40:
                _x += Math.Sign(door - _x);
                if (_x == door)
                {
                    Next(3);
                }
                break;
            case 3:
                if (_age % 2 == 0)
                {
                    _y--;
                }
                if (_y < Edge(floor))
                {
                    _meet = Meet.None;
                    Notes[At] = Math.Max(Note(At), floor.Number * Mille + 1200);
                }
                break;
        }
    }

    // ---- past the edge: on the way down

    private bool Glides => Modes.Of(Tower.Climb) == Mode.OneBreath || Note(Kind) > 0 || _which % 3 == 1;

    // frames; how deep they are then
    private int Lasts => Glides ? 330 : 128;
    private float Deep(int t) => Glides ? -230 + t * 3.1f : -230 + t * 3.4f + t * t * .045f;

    private void Falling(Floor floor)
    {
        if (_phase == 0)
        {
            if (_age > 100 && _age % 10 == 0 && !Quiet.IsBusy() && Window(floor) is { } at)
            {
                (_x, _y) = at;
                Notes[Did + _which] = 1;
                Next(1);
                Say(Glides ? Next("glides", RivalLines.Glides) : Next("falls", RivalLines.Falls, floor.Number));
                Game.Sound.PlayEffect(SoundEffect.Fall);
            }
        }
        else if (_age > Lasts)
        {
            _meet = Meet.None;
            _text = null;
            Notes[At] = Math.Min(Note(At), Math.Max(1, floor.Number - 2) * Mille + 400);
            Notes[Lead] = 2;   // (he has seen it himself: nobody has to say who leads)
            Tower.SaveSoon();
        }
    }

    // a place in the open air beside the tower that he sees now, with as much room as there is. (In the 4:3 picture: a wider one must not change what happens)
    private static (int X, int Y)? Window(Floor floor)
    {
        int left = Game.Camera.X - floor.ToWorldX(0), top = Game.Camera.Y - floor.ToWorldY(0);
        if (Crew.IsMany)
        {
            var seen = Game.World.View;
            (left, top) = (seen.X + (seen.Width - 256) / 2 - floor.ToWorldX(0), seen.Y - floor.ToWorldY(0));
        }
        for (int far = 40; far >= 12; far -= 7)
        {
            for (int k = 0; k < 7 * 29; k++)
            {
                int x = left + 16 + k / 7 * 8, y = top + 80 + (k * 3 + 3) % 7 * 14;
                if (IsAir(floor, x, y, far))
                {
                    return (x, y);
                }
            }
        }
        return null;
    }

    private static bool IsAir(Floor floor, int x, int y, int far)
    {
        for (int k = 0; k < 9; k++)
        {
            // (outside of the room is outside of the tower)
            int tx = x + (k % 3 - 1) * far >> 3, ty = y + (k / 3 - 1) * far >> 3;
            if ((uint)tx < 64 && (uint)ty < 64 && floor.Storey.M[ty * 64 + tx] != Storey.Air)
            {
                return false;
            }
        }
        return true;
    }

    // ---- a chest that was theirs first. (One more than the floor has: his own are all still shut)

    private void Owes(Floor floor)
    {
        Harden(floor, true);
        if (_phase == 0 && IsClose(floor, _x, _y, 30, 32) && Asks(floor, "Look", 40))
        {
            Say(RivalLines.Owes[Math.Min(Note(Debts), RivalLines.Owes.Length - 1)]);
            Notes[Debts] = Note(Debts) + 1;
            floor.Record.Notes[Free] = 1;
            Next(1);
            Tower.SaveSoon();
        }
    }

    private const string Debts = "rival.debts", Paid = "rival.paid";

    // ---- head first in a chest

    private const int Pulls = 6;

    private void IsStuck(Floor floor)
    {
        Harden(floor, true);
        if (_phase == 1)
        {
            Talks(floor, "freed", RivalLines.Freed);
            if (Note("rival.l.freed") >= 4 && floor.Record.Notes.TryAdd("rival.fifty", 1))
            {
                Pay(floor, 50);
            }
            return;
        }
        bool close = IsClose(floor, _x, _y, 34, 36);
        if (_text == null && _act == null && _age > 90 && IsClose(floor, _x, _y, 96, 80) && !Quiet.IsFight(56))
        {
            _age = -200;
            Say(Tale("stuck", RivalLines.Stuck, floor.Number));
        }
        if (!close || !Asks(floor, "Pull", 64) || _act != null)
        {
            return;
        }
        int pulls = floor.Record.Notes[Pulled] = floor.Record.Notes.GetValueOrDefault(Pulled) + 1;
        if (pulls < Pulls)
        {
            Do("pull", 20);
            Say(RivalLines.Pulls[(pulls - 1) % RivalLines.Pulls.Length]);
            Game.Sound.PlayEffect(SoundEffect.Blip);
            return;
        }
        floor.Record.Notes[Free] = 1;
        Notes[Kind] = 1;
        Next(1);
        Do("gloat", 60);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Tower.Part<Garden>().Puff(floor);
        Say(Tale("freed", RivalLines.Freed, floor.Number));
        Tower.SaveSoon();
    }

    private const string Pulled = "rival.pulled";

    private static void Pay(Floor floor, int rupees)
    {
        Game.Link.Rupees += rupees;
        Game.Sound.PlayEffect(SoundEffect.RupeePickup);
        Tower.Part<Numbers>().Show("+" + rupees, Numbers.Green, Game.Link.X + 8, Game.Link.Y - 12);
        Tower.SaveSoon();
    }

    // ---- the ceremony

    private const string Silver = "rival.silver";

    private static bool Shares => Note(Wins) > Note(Defeats);

    private void Honours(Floor floor)
    {
        Harden(floor, true);
        var lines = Shares ? RivalLines.PodiumShared : RivalLines.Podium;
        int told = Note("rival.l.podium");
        if (told == 0 && _text == null && IsClose(floor, _x, _y, 84, 72) && !Quiet.IsFight(56))
        {
            Say(Tale("podium", lines, floor.Number));
        }
        else if (told > 0 && IsClose(floor, _x, _y, 48, 32) && Asks(floor, told == 1 ? "Take your place" : "Talk", 84))
        {
            Say(Tale("podium", lines, floor.Number));
            if (told == 1 && floor.Record.Notes.TryAdd(Silver, 1))
            {
                _medal = 210;
                Do("gloat", 150);
                Tower.Part<Garden>().Puff(floor);
                Game.Sound.PlayEffect(SoundEffect.ItemGet);
                Pay(floor, 30);
            }
            Tower.SaveSoon();
        }
    }

    // ---- shut ground: only while he does not stand on it, and gone when he goes

    private static bool StandsThere(Floor floor, Spot spot)
    {
        var (lx, ly) = floor.LinkAt;
        return lx + 16 > spot.X * 8 - 4 && lx < (spot.X + spot.Firm) * 8 + 4 && ly + 24 > spot.Y * 8 - 4 && ly + 8 < spot.Y * 8 + 20;
    }

    private void Harden(Floor floor, bool on)
    {
        if (_firm == on || !_spots.TryGetValue(floor, out var spot) || spot.Firm == 0)
        {
            return;
        }
        if (on && Crew.Is(StandsThere, floor, spot))
        {
            return;
        }
        _firm = on;
        for (int k = 0; k < spot.Firm * 2; k++)
        {
            floor.Tile((spot.Y + k / spot.Firm) * 64 + spot.X + k % spot.Firm, on ? TileBehavior.Solid : null);
        }
    }
}
