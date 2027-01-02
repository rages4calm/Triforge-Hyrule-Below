using Triforge.Api;

namespace HyruleBelow;

/// A floor made of a piece of Hyrule, and the hole it left in the land below (Special.Stolen): the scenery for the game, the people who
/// came up with it, what one of them has hidden, and the label. Which piece, and how it lies: Specials.StolenOwn, StolenPlaces.
internal sealed class Stolen : Part
{
    private const string Is = "stolen.";

    // said as he comes in, floor by floor
    private static readonly string[] s_first =
    [
        "Somebody has carried a piece of Hyrule up here. Its people are being very polite about it.",
        "Another piece. There is no more room on the ground, they say. There is now.",
        "This one is from the other side. The hole goes right through, they say.",
        "They carried this up seventy-two floors. You have only carried yourself.",
        "The last piece. He says he only borrows. He has said that five times.",
    ];

    // the holes of this climb, in the land's pixels (the same in both worlds)
    private static readonly List<(int X, int Y, int W, int H)> s_holes = new();

    private readonly List<int> _rooms = new();   // that have a piece in them now
    private readonly Dictionary<int, int> _said = new();   // floor * 2 + who: how often he has talked
    private readonly bool[] _near = new bool[Crew.Most];   // (each of them)
    private int _bubble;   // until this frame somebody's words are up: no "A: Talk" behind them
    private IDisposable _reading, _breaking;

    private static readonly Dictionary<(SpriteId, int), ModImage> s_looks = new();

    /// That spot of the land is up here, in the tower.
    public static bool IsGone(int x, int y) => s_holes.Exists(h => x >= h.X && x < h.X + h.W && y >= h.Y && y < h.Y + h.H);

    public override void Begin(bool resumed)
    {
        Forget();
        for (int floor = 12; floor < 100; floor += 20)
        {
            if (Specials.Of(Tower.Climb.Seed, floor) == Special.Stolen && StolenPlaces.For(Tower.Climb.Seed, floor) is { } place)
            {
                StolenArt.Dig(Tower.Scene.Land, place);
                s_holes.Add(place.Hole);
            }
        }
        _reading = Crew.Listen((input, _, who) =>
        {
            if (_near[who] && Tower.Playing)
            {
                input.Held &= ~Buttons.A;
            }
        });
        _breaking = Game.Events.World.TerrainBroken.Subscribe(e => Broken(e.X, e.Y));
    }

    public override void End()
    {
        foreach (int room in _rooms)
        {
            Game.World.Tiles.ClearPictureInRoom((RoomId)room, 0, 0, 512, 512);
        }
        Forget();
        _reading?.Dispose();
        _breaking?.Dispose();
        _reading = _breaking = null;
    }

    private void Forget()
    {
        s_holes.Clear();   // (the land's picture is made anew for every climb)
        _rooms.Clear();
        _said.Clear();
        Array.Clear(_near);
        _bubble = 0;
    }

    /// The scenery: what he can cut stays loose, what is high up lies over him, water moves. Its picture is for the view.
    public override void Define(Floor floor, RoomDefinition room)
    {
        if (floor.Storey?.Stolen is not { } piece)
        {
            return;
        }
        piece.Place.Draw();
        Game.World.Tiles.SetPatchInRoom(floor.Room, piece.X * 8, piece.Y * 8, piece.Place.Patch);
        if (!_rooms.Contains((int)floor.Room))
        {
            _rooms.Add((int)floor.Room);
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (floor.Storey.Stolen != null && floor.Record.Notes.TryAdd(Is + "seen", 1))
        {
            Tower.Announce(s_first[Math.Clamp(floor.Number / 20, 0, 4)]);
        }
    }

    // ---- what somebody has hidden

    private static bool IsFound(Floor floor) => floor.Record.Notes.ContainsKey(Is + "purse");

    private void Broken(int x, int y)
    {
        if (Tower.Here is { } floor && floor.Storey.Stolen is { Under: true } piece && !IsFound(floor)
            && Math.Abs(x - floor.ToWorldX(piece.Purse.X * 8)) < 12 && Math.Abs(y - floor.ToWorldY(piece.Purse.Y * 8)) < 12)
        {
            Found(floor, piece);
        }
    }

    private void Found(Floor floor, StolenPiece piece)
    {
        floor.Record.Notes[Is + "purse"] = 1;
        int x = floor.ToWorldX(piece.Purse.X * 8), y = floor.ToWorldY(piece.Purse.Y * 8);
        PickupId coin = floor.Number < 50 ? PickupId.BlueRupee : PickupId.RedRupee;
        for (int k = -1; k <= 1; k++)
        {
            Tower.Part<Loot>().Throw(coin, x + k * 10, y + (k == 0 ? 6 : 0));
        }
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Tower.Announce("Somebody's savings. Somebody is looking at you.");
        Tower.SaveSoon();
    }

    // ---- the people and the label

    private bool Asks(Floor floor, string hint, (int X, int Y) at)
    {
        var (lx, ly) = floor.LinkAt;
        if (Math.Abs(lx - at.X * 8) >= 24 || Math.Abs(ly + 8 - at.Y * 8) >= 24 || _near[Crew.Now] || !Crew.IsGuest || Tower.Part<Complaints>().IsOpen || Tower.Part<FirstEnding>().IsShown || Tower.Part<Gifts>().IsOffering)
        {
            return false;
        }
        _near[Crew.Now] = true;
        if (Tower.Frame >= _bubble)
        {
            var sign = GardenArt.Sign("A: " + hint, Numbers.White);
            Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(at.X * 8 + 8 - sign.Width / 2), sign.Width), floor.ToWorldY(at.Y * 8 + 20), 3);
        }
        return (Tower.Pressed & Buttons.A) != 0;
    }

    private void Say(Floor floor, string text, (int X, int Y) at)
    {
        _bubble = Tower.Frame + 100 + text.Length * 2;
        Tower.Part<OddOnes>().SayAt(text, floor.ToWorldX(at.X * 8), floor.ToWorldY(at.Y * 8) - 6, 100 + text.Length * 2);
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
    }

    public override void Frame(Floor floor)
    {
        Array.Clear(_near);
        if (floor.Storey.Stolen is not { } piece)
        {
            return;
        }
        Crew.Each(Talk, floor, piece);
        if (!piece.Under && piece.Purse.X > 0 && !IsFound(floor))
        {
            int px = floor.ToWorldX(piece.Purse.X * 8), py = floor.ToWorldY(piece.Purse.Y * 8);
            if (Crew.Standing.Any(p => Math.Abs(p.X - px) < 12 && Math.Abs(p.Y + 8 - py) < 12))
            {
                Found(floor, piece);
            }
        }
    }

    private void Talk(Floor floor, StolenPiece piece)
    {
        for (int k = 0; k < piece.Residents.Count; k++)
        {
            if (Asks(floor, "Talk", piece.Residents[k]))
            {
                var who = piece.Place.Residents[k];
                int key = floor.Number * 2 + k, said = _said.GetValueOrDefault(key);
                _said[key] = said + 1;
                // (once it is quiet he says so first, then he goes on asking)
                bool later = floor.Record.Open && floor.Record.Notes.TryAdd(Is + "later" + k, 1);
                string text = later ? who.Later : who.Says[said % who.Says.Length];
                if (!later && said % who.Says.Length == who.Says.Length - 1 && !IsFound(floor) && k == 0 && piece.Purse.X > 0)
                {
                    text = piece.Under ? "My savings are under a bush. I won't say which one." : "I have dropped my purse somewhere here. It shines.";
                }
                Say(floor, text, piece.Residents[k]);
            }
        }
        if (piece.Label.X > 0 && Asks(floor, "Read", piece.Label))
        {
            Say(floor, piece.Place.Label, piece.Label);
        }
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding || floor.Storey?.Stolen is not { } piece)
        {
            return;
        }
        for (int k = 0; k < piece.Residents.Count; k++)
        {
            var (x, y) = piece.Residents[k];
            if (Look(piece.Place.Residents[k]) is { } look)
            {
                int nod = (Tower.Frame + x * 9) % 150 < 8 ? 1 : 0;
                Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX(x * 8 + 8 - look.Width / 2), floor.ToWorldY(y * 8 + 16 - look.Height + nod), floor.ToWorldY(y * 8) + 14);
            }
        }
        if (piece.Label.X > 0)
        {
            Game.Graphics.DrawWorldStanding(StolenArt.Label, 0, floor.ToWorldX(piece.Label.X * 8), floor.ToWorldY(piece.Label.Y * 8 - 7), floor.ToWorldY(piece.Label.Y * 8) + 14);
        }
        if (!piece.Under && piece.Purse.X > 0 && !IsFound(floor) && Tower.Frame % 96 < 32)
        {
            Game.Graphics.DrawWorldStanding(StolenArt.Glint[Tower.Frame % 96 / 8], 0, floor.ToWorldX(piece.Purse.X * 8 + 4), floor.ToWorldY(piece.Purse.Y * 8 + 4), floor.ToWorldY(piece.Purse.Y * 8));
        }
    }

    internal static ModImage Look(Resident who)
    {
        if (!s_looks.TryGetValue((who.Look, who.Frame), out var look))
        {
            try
            {
                look = Game.Sprites[who.Look].Pictures.Frame(who.Frame)?.Image;
            }
            catch (Exception e)
            {
                Tower.Say($"no picture of {who.Look}: {e.Message}");
            }
            s_looks[(who.Look, who.Frame)] = look;
        }
        return look;
    }
}
