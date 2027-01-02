using Triforge.Api;

namespace HyruleBelow;

// The landlord's chair: with two people or more it stands in the courtyard and in every garden. Who sits down in it is the tower
// from the next floor on: his Link watches, his buttons move the hand. In the next garden he gets up, and the lift's voice counts.
internal sealed partial class Hand
{
    // in the climb's notes: who it is (1 to 4), the hearts he sat down with, and what happened in this section
    private const string NoteWho = "hand.who", NoteHearts = "hand.hearts", NoteFrom = "hand.from", NoteFalls = "hand.falls", NoteMine = "hand.mine";

    private const int LeavesAfter = 70, LostAfter = 180;   // frames: a button held so long; nobody is there for the seat

    private static readonly (int X, int Y) s_inGarden = (263, 226), s_inYard = (271, 162);

    private (int X, int Y)? _chair;      // it stands here (left upper corner, room pixels)
    private int _seat = -1;              // who sits in it, or is the tower: his place in an array; -1: nobody
    private bool _out;                   // he watches
    private bool _rules;                 // and has the hand: since the floor after the chair's
    private int _sits, _leaves, _lost, _told, _quiet, _lastFall;
    private TowerHand _tower;
    private ActorPicture _sitter;
    private (float X, float Y, bool Known) _mouse;
    private bool _leads;                    // the mouse moves the hand
    private (int Left, int Top, int Right, int Bottom) _room = (48, 48, 464, 464);
    private ModHudPart _part;

    /// He sits in the chair, or is the tower: nobody helps him up.
    public bool Has(int who) => _seat == who && _seat >= 0;

    /// One of them watches from the chair, or as the tower: with a picture of his own he sees twice as far.
    public bool IsAfar => _seat >= 0 && _out;

    private static bool Rests(Floor floor) => floor.Number == 0 || Garden.StandsOn(floor);

    private static int Persons() => Crew.All.Count(p => !p.IsComputer);

    public override void Load()
    {
        _part = Game.Ui.Hud.AddPart("HyruleBelow.Hand", "The tower's hand", 256 - 6 - HandPlate.Width, 224 - 6 - HandPlate.Height, HandPlate.Width, HandPlate.Height);
        _part.Shown = false;
    }

    private void Chair(bool resumed)
    {
        (_chair, _seat, _out, _rules, _sitter, _tower) = (null, -1, false, false, null, null);
        (_sits, _leaves, _lost, _told, _quiet, _lastFall) = (0, 0, 0, 0, 0, -1000);
        int who = resumed ? Tower.Climb.Notes.GetValueOrDefault(NoteWho) : 0;
        if (who > 0)
        {
            Seat(who - 1);   // (as it was when he stopped playing)
        }
    }

    // the climb is over
    // The climb ends here (the title, another file, a state that is loaded). Nobody is raised and nothing is taken out of the
    // notes: the players are as the state that comes now has them, and a saved climb keeps its tower.
    private void Unseat()
    {
        (_seat, _out, _rules, _sitter) = (-1, false, false, null);
        Game.Players.SpectatorControls = true;
        SeesAll(-1);
        Away(Tower.Here);
        _part.Shown = false;
    }

    /// Whoever is the tower sees the whole floor, where everybody has a picture of his own; the others' are as near as ever.
    /// (In one picture for all it counts for nothing, the game sees to that. It goes there by itself, and is kept in a saved state.)
    private static void SeesAll(int who)
    {
#if LAB
        who = Lab.Lab.Has("NEAR") ? -1 : who;
#endif
        for (int k = 0; k < Crew.Count; k++)
        {
            float zoom = k == who ? .5f : 1;
            if (Crew.All[k].ViewZoom != zoom)
            {
                Crew.All[k].ViewZoom = zoom;
            }
        }
    }

    // ---- he sits down and gets up

    private void Seat(int who)
    {
        (_seat, _out, _rules, _sits, _leaves, _lost, _sitter) = (who, false, false, 0, 0, 0, null);
        _tower = new TowerHand([.. TowerHand.Trouble, .. TowerHand.Help], who < Crew.Count ? Crew.ColorOf(Crew.All[who]) : Numbers.Gold);
    }

    // the first frames: he is put into the chair, the game draws him there once, and from then on he watches
    private void SitsDown(Floor floor, LinkPlayer one)
    {
        _tower.Color = Crew.ColorOf(one);
        var notes = Tower.Climb.Notes;
        if (_chair is { } at)
        {
            _sits++;
            if (_sits < 6)
            {
                one.Do(link =>
                {
                    (link.X, link.Y) = (floor.ToWorldX(at.X + 9), floor.ToWorldY(at.Y + 12));
                    link.Facing = Facing.Down;
                });
                _sitter = _sits > 3 ? Crew.PictureOf(one) ?? _sitter : null;
                return;
            }
        }
        if (notes.GetValueOrDefault(NoteHearts) == 0)
        {
            notes[NoteHearts] = Math.Max(8, one.Health);
        }
        one.Watch();
        _out = one.IsSpectator;
        if (!_out && ++_lost > 60)
        {
            Up(floor);   // (nobody else stands: then there is nobody to be the tower for)
            return;
        }
        Game.Players.SpectatorControls = false;
        if (!Rests(floor))
        {
            Arrives(floor);
        }
    }

    // he stands again, before the chair if it is here, and it is free
    private void Up(Floor floor)
    {
        var notes = Tower.Climb.Notes;
        int who = _seat, hearts = notes.GetValueOrDefault(NoteHearts, 24);
        foreach (string note in new[] { NoteWho, NoteHearts, NoteFrom, NoteFalls, NoteMine })
        {
            notes.Remove(note);
        }
        (_seat, _out, _rules, _sitter) = (-1, false, false, null);
        Game.Players.SpectatorControls = true;
        SeesAll(-1);
        if (who >= Crew.Count)
        {
            return;
        }
        var one = Crew.All[who];
        Tower.Say($"{one} gets up from the landlord's chair");
        if (one.IsSpectator)
        {
            one.GetUp(floor != null && Rests(floor) ? Math.Max((int)Game.Memory.link_health_capacity, 24) : Math.Max(8, hearts));
            Company.SpreadSoon();
            if (floor != null && _chair is { } at)
            {
                one.Do(link => (link.X, link.Y) = (floor.ToWorldX(at.X + 9), floor.ToWorldY(at.Y + 52)));
            }
        }
        Tower.SaveSoon();
    }

    // ---- where the chair stands

    private static IEnumerable<int> Under((int X, int Y) chair)
    {
        for (int k = 0; k < 8; k++)
        {
            yield return ((chair.Y + 46 >> 3) - 2 + k / 4) * 64 + (chair.X + 1 >> 3) + k % 4;
        }
    }

    private void Stands(Floor floor, bool is_)
    {
        if (!is_)
        {
            Away(floor);
            return;
        }
        if (_chair != null)
        {
            return;
        }
        var at = floor.Number == 0 ? s_inYard : s_inGarden;
        // (a garden somebody has built may have something else there)
        if (Under(at).Any(t => !floor.StandTile(t & 63, t >> 6)) || Crew.Standing.Any(p => Math.Abs(p.X + 8 - floor.ToWorldX(at.X + 17)) < 26 && Math.Abs(p.Y + 16 - floor.ToWorldY(at.Y + 38)) < 20))
        {
            return;
        }
        _chair = at;
        foreach (int tile in Under(at))
        {
            floor.Tile(tile, TileBehavior.Solid);
        }
    }

    private void Away(Floor floor)
    {
        if (_chair is { } at && floor != null)
        {
            foreach (int tile in Under(at))
            {
                floor.Tile(tile, null);
            }
        }
        _chair = null;
    }

    // Game.Link is each of them in here
    private void Offers(Floor floor)
    {
        if (_seat >= 0 || _chair is not { } at || !Crew.IsGuest || Tower.Part<Gifts>().IsOffering || Tower.Part<Garden>().IsBusy)
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        if (Math.Abs(lx + 8 - at.X - 17) > 18 || ly < at.Y + 28 || ly > at.Y + 60)
        {
            return;
        }
        var sign = GardenArt.Sign("A: Be the tower", Numbers.White);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(at.X + 17 - sign.Width / 2), sign.Width), floor.ToWorldY(at.Y - 16), 3);
        if ((Tower.Pressed & Buttons.A) == 0)
        {
            return;
        }
        int who = Crew.Now;
        if (!Crew.All.Any(p => p.Number - 1 != who && !p.IsComputer && Crew.Stands(p)))
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        var notes = Tower.Climb.Notes;
        (notes[NoteWho], notes[NoteFrom], notes[NoteFalls], notes[NoteMine]) = (who + 1, floor.Number, 0, 0);
        notes.Remove(NoteHearts);
        Seat(who);
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        Tower.Say($"floor {floor.Number}: {Crew.All[who]} sits down in the landlord's chair");
        if (notes.TryAdd("hand.hello", 1))
        {
            Tower.Announce($"{Crew.NameOf(Crew.All[who])} is the tower from the next floor on. Be gentle. Or don't.");
        }
        Tower.SaveSoon();
    }

    // ---- frame by frame

    private void Rules(Floor floor)
    {
        bool can = Tower.Climb.Rules >= 5 && Crew.IsMany && !BossRush.Is;
        Stands(floor, can && Rests(floor) && Persons() > 1);
        if (_seat < 0)
        {
            if (_chair != null)
            {
                Crew.Each(Offers, floor);
            }
            return;
        }
        // whoever was the tower is not there any more, or nobody is left to climb (while a saved climb loads they come one after the other)
        if (!can || _seat >= Crew.Count || Crew.All[_seat].IsComputer || Persons() < 2)
        {
            if (++_lost > LostAfter || !can && Crew.IsMany)
            {
                Up(floor);
            }
            return;
        }
        var one = Crew.All[_seat];
        if (!one.IsSpectator)
        {
            if (_out)
            {
                Up(floor);   // (somebody has helped him up: then he is no tower any more)
            }
            else
            {
                SitsDown(floor, one);
            }
            return;
        }
        _lost = 0;
        _told++;
        SeesAll(_seat);
        if (!Game.Players.InOnePicture)
        {
            int wide = 2 * (256 + 2 * Game.Graphics.View.Current.Sides);   // (his camera may go as far as that needs, the others' not)
            one.Do(_ => Machine.OpenSides(floor, wide));
        }
        Buttons held = Tower.HeldBy(_seat), pressed = Tower.PressedBy(_seat);
        if (Rests(floor))
        {
            if (_rules)
            {
                Counted(floor, Way.Stairs);   // (a boss's garden has just grown)
                Up(floor);
            }
            else if ((pressed & Buttons.B) != 0)
            {
                Game.Sound.PlayEffect(SoundEffect.MenuCursor);
                Up(floor);
            }
            return;
        }
        _leaves = (held & Buttons.B) != 0 ? _leaves + 1 : 0;
        if (_leaves >= LeavesAfter)
        {
            Tower.Say($"floor {floor.Number}: {one} does not want to be the tower any more");
            Tower.Announce($"{Crew.NameOf(one)} climbs again. The tower had enough of it.");
            Up(floor);
            return;
        }
        _quiet = Math.Max(0, _quiet - 1);
        _tower.Within = Around(floor);
        if (!ByMouse(floor, held, pressed))
        {
            _tower.Frame(floor, held, pressed);
        }
        // (where everybody has a picture of his own, his is over the hand)
        int x = floor.ToWorldX((int)_tower.X) - 8, y = floor.ToWorldY((int)_tower.Y) - 12;
        one.Do(link => (link.X, link.Y) = (x, y));
    }

    // The mouse is the first player's: once it is moved or clicked the hand is where it points, until he takes the buttons for
    // the ways again. (A mouse that only lies there says nothing. It is kept in a replay as the buttons are.)
    private bool ByMouse(Floor floor, Buttons held, Buttons pressed)
    {
        if (_seat != 0 || Crew.All.Any(p => p.Device == PlayerDevice.Elsewhere))
        {
            return false;
        }
        var mouse = Game.Mouse;
        var at = (mouse.PictureX, mouse.PictureY);
        bool first = !_mouse.Known;
        if (!first && mouse.IsOver && (MathF.Abs(at.PictureX - _mouse.X) + MathF.Abs(at.PictureY - _mouse.Y) > 1 || mouse.Left.IsPressed))
        {
            _leads = true;
        }
        if (mouse.IsOver || first)
        {
            _mouse = (at.PictureX, at.PictureY, mouse.IsOver);
        }
        if ((held & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) != 0 || !mouse.IsOver)
        {
            _leads = false;
        }
        if (!_leads)
        {
            return false;
        }
        pressed |= (mouse.Left.IsPressed ? Buttons.A : 0) | (mouse.Right.IsPressed || mouse.Wheel < 0 ? Buttons.R : 0) | (mouse.Wheel > 0 ? Buttons.L : 0);
        var (x, y) = Under(floor, at.PictureX, at.PictureY);
        _tower.FrameAt(floor, x, y, pressed);
        return true;
    }

    // What lies under the mouse, room pixels. (Game.Mouse.X and Y are right only while the picture is as near as ever.)
    private (float X, float Y) Under(Floor floor, float x, float y)
    {
        var view = Game.Graphics.View.Current;
        int wide = 256 + 2 * view.Sides, high = view.Taller ? 240 : 224;
        (x, y) = (x - 128, y - high / 2);
        if (!Game.Players.InOnePicture)
        {
            // it goes over the whole window there, and his part of it shows all of the floor: so the window is the floor
            var (left, top, across, down) = _tower.Within;
            float much = Math.Max(across / (float)wide, down / (float)high);
            return (left + across / 2 + x * much, top + down / 2 + y * much);
        }
        // the picture of all of them stands back by quarters, and about its middle
        var seen = Game.World.View;
        float back = MathF.Ceiling((seen.Width / (float)wide - .02f) * 4) / 4;
        return (seen.X + seen.Width / 2 + x * back - floor.ToWorldX(0), seen.Y + seen.Height / 2 + y * back - floor.ToWorldY(0));
    }

    /// The hand reaches as far as the climbers see in the old picture: around all of them who stand; and over the whole floor where
    /// its own picture shows that. (Never what is seen on this screen: a replay on another one has to come out the same. Whether
    /// they share a picture is kept in it.)
    private (int X, int Y, int W, int H) Around(Floor floor)
    {
        if (!Game.Players.InOnePicture)
        {
            return (_room.Left, _room.Top, _room.Right - _room.Left, _room.Bottom - _room.Top);
        }
        int left = 512, right = 0, top = 512, bottom = 0;
        for (int k = 0; k < Crew.Count; k++)
        {
            var one = Crew.All[k];
            if (Crew.Stands(one))
            {
                int x = Math.Clamp(one.X + 8 - floor.ToWorldX(0), 128, 384), y = Math.Clamp(one.Y + 12 - floor.ToWorldY(0), 112, 400);
                (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
        }
        if (left > right)
        {
            return (_room.Left, _room.Top, _room.Right - _room.Left, _room.Bottom - _room.Top);
        }
        (left, right, top, bottom) = (Math.Max(left - 120, _room.Left), Math.Min(right + 120, _room.Right), Math.Max(top - 92, _room.Top), Math.Min(bottom + 88, _room.Bottom));
        return (left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    // from the outermost piece of floor to the outermost: outside the walls there is nothing to annoy
    private static (int Left, int Top, int Right, int Bottom) Room(Floor floor)
    {
        if (floor.Storey is not { } storey)
        {
            return (48, 48, 464, 464);
        }
        int left = Storey.N, right = 0, top = Storey.N, bottom = 0;
        for (int i = 0; i < Storey.N * Storey.N; i++)
        {
            int x = i % Storey.N, y = i / Storey.N;
            if (storey.At(x, y) == Storey.Floor)
            {
                (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
        }
        return left > right ? (48, 48, 464, 464) : (left * 8 + 4, top * 8 + 4, right * 8 + 4, bottom * 8 + 4);
    }

    private void Enters(Floor floor, Way way)
    {
        _chair = null;
        if (_seat < 0 || !_out)
        {
            return;
        }
        if (Rests(floor) || floor.Kind == FloorKind.Roof)
        {
            Counted(floor, way);
            Up(floor);
            return;
        }
        Arrives(floor);
    }

    private void Arrives(Floor floor)
    {
        _rules = true;
        _tower.Arrive();
        var (x, y) = floor.LinkAt;
        (_room, _leads) = (Room(floor), false);
        _tower.Within = Around(floor);
        _tower.Put(x + 8, y + 64);
        _told = 0;
    }

    private void Departs(Floor floor, Way way)
    {
        Away(floor);
        SeesAll(-1);
        if (way == Way.Hole && _rules && Tower.Frame - _lastFall > 330)
        {
            var (x, y) = floor.LinkAt;
            Fell(floor, x + 8, y + 18);
        }
    }

    /// A bug report or a replay goes on from here: the fields are as they were then, the picture is not.
    public void Restored(Floor floor)
    {
        if (_on == floor)
        {
            Repaint(floor);
        }
        Game.Players.SpectatorControls = _seat < 0 || !_out;
        SeesAll(_out ? _seat : -1);
    }

    // ---- the section's score

    /// One of them has stepped into a hole here (room pixels).
    public void Fell(Floor floor, int x, int y)
    {
        if (!_rules)
        {
            return;
        }
        _lastFall = Tower.Frame;
        bool mine = _machine > 0 || _dark > 0 || _bossHole > 0 || _holes.Exists(h => x > h.X - 14 && x < h.X + Side + 14 && y > h.Y - 14 && y < h.Y + Side + 14);
        var notes = Tower.Climb.Notes;
        notes[NoteFalls] = notes.GetValueOrDefault(NoteFalls) + 1;
        if (mine)
        {
            notes[NoteMine] = notes.GetValueOrDefault(NoteMine) + 1;
            _tower.Cheer();
        }
    }

    // one of them was hurt: something for the purse, but not for every small scratch
    private void Felt()
    {
        if (_rules && _quiet == 0)
        {
            _quiet = 90;
            _tower.Fill(Crew.FewestHearts <= 8 ? 2 : 5);
        }
    }

    private void Counted(Floor floor, Way way)
    {
        var notes = Tower.Climb.Notes;
        int floors = Math.Max(0, floor.Number - notes.GetValueOrDefault(NoteFrom)), falls = notes.GetValueOrDefault(NoteFalls), mine = notes.GetValueOrDefault(NoteMine);
        string many = falls == 1 ? "one fall" : $"{falls} falls";
        string line = way == Way.Loss ? falls == 0 ? "The tower wins. Nobody even fell." : $"The tower wins, with {many}. It is taller, too."
            : floors == 0 ? null
            : falls == 0 ? $"{Floors()} and no fall. The tower blames its glove."
            : mine == 0 ? $"{Floors()}, {many}. None was the tower's doing. It checked."
            : mine == falls ? $"{Floors()}, {many}. The tower takes the credit."
            : $"{Floors()}, {many}. {mine} on purpose.";
        if (line != null)
        {
            Tower.Announce(line);
        }
        Tower.Say($"floor {floor.Number}: the tower's section: {floors} floors, {falls} falls, {mine} by the hand, {_tower.Done} acts, {way}");

        string Floors() => floors == 1 ? "One floor" : $"{floors} floors";
    }

    // ---- what is seen of it

    private void Seen(Floor floor)
    {
        if (_chair is { } at)
        {
            int x = floor.ToWorldX(at.X), y = floor.ToWorldY(at.Y), foot = y + 46;
            Game.Graphics.DrawWorldStanding(HandArt.ChairBack, 0, x, y, foot - 2);
            if (_out && _sitter is { } look)
            {
                Game.Graphics.DrawWorldStanding(look.Image, 0, x + 9 + look.OffsetX, y + 12 + look.OffsetY, foot - 1);
            }
            Game.Graphics.DrawWorldStanding(HandArt.ChairFront, 0, x, y + HandArt.SeatY, foot);
        }
        _part.Shown = _out && _seat < Crew.Count && !Tower.Riding && !Tower.Part<Gifts>().IsOffering && Game.World.Module != GameModule.Interface;
        if (!_part.Shown)
        {
            return;
        }
        bool rests = Rests(floor);
        if (!rests && Tower.Playing)
        {
            _tower.Draw(floor);
        }
        HandPlate.Draw(_part, Crew.All[_seat], _tower, rests, _told, _leaves / (float)LeavesAfter, Tower.Part<Voice>().IsSpeaking, floor.ToWorldX((int)_tower.X), floor.ToWorldY((int)_tower.Y));
    }
}
