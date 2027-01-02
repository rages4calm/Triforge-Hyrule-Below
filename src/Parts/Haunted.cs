using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// A haunted floor (2.0, one in each block from 21 on; Specials). Pots, bushes and stones lift off, shake a moment and come
/// at the nearest Link, one after the other and faster and faster. A cut in time sends such a thing back, at a foe or at him
/// who does all this: the ghost of a pot, who is angry because somebody broke him. Each thing that hits him puts one of his
/// pieces back in its place. Once he is whole he sits down on his old place and sleeps, and the floor is quiet.
/// The furniture are loose tiles that show the floor itself (so the floor is what is left when one is gone), with the thing's
/// own picture standing on it.
internal sealed class Haunted : Part
{
    private const string Done = "haunted.done", Have = "haunted.have", Met = "haunted.met", Again = "haunted.again", Looted = "haunted.looted";
    private const int Back = 400, Shakes = 36, Stays = 200;

    // what the game makes of such a tile: lifted with bare hands, or with the glove
    private const byte Light = 0x50, Heavy = 0x52;

    private sealed class Piece { public int X, Y, Gone, Up = 99; public Furnishing What; public bool Stands, Him, Ordinary; }

    /// One in the air that is the haunting's own: it rises and shakes, then it flies.
    private sealed class Flier { public Sprite Body; public Furnishing What; public float X, Y, Z, Dx, Dy; public int Age; public bool Flies; }

    /// One that flies back, or that Link carries: only its picture is ours.
    private sealed class Loose { public Sprite Body; public Furnishing What; public bool Him, Struck; }

    private readonly ConditionalWeakTable<Floor, List<Furniture.Spot>> _spots = new();
    private readonly List<Piece> _pieces = new();
    private readonly List<Flier> _fliers = new();
    private readonly List<Loose> _loose = new();
    private readonly FightMotes _motes = new();
    private readonly Dice _dice = new();
    private readonly StrongBox<bool> _again = new();   // (a report plays on: the tiles are laid once more. Not written down)

    private int _have, _whole, _since, _beat, _rest, _stun, _lost, _told;
    private float _x, _y, _turn;
    private string _says;
    private int _age;
    private bool _cut;

    /// For the tests: this floor is haunted, whatever the tower says; -1: none is.
    public static int Only { get; set; }

    public static bool Is(Floor floor) => Specials.Of(Tower.Climb.Seed, floor.Number) == Special.Haunted && Only >= 0 || Only == floor.Number && Only > 0;

    /// So many of his pieces are missing.
    private static int Need(Floor floor) => floor.Block < 6 ? 4 : 5;

    private bool IsOver(Floor floor) => floor.Record.Notes.ContainsKey(Done);

    /// For the tests.
    public IReadOnlyList<Furniture.Spot> SpotsOf(Floor floor) => _spots.TryGetValue(floor, out var spots) ? spots : [];
    public (float X, float Y)? Ghost => _pieces.Count > 0 && Tower.Here is { } floor && !IsOver(floor) ? (_x, _y) : null;
    public IEnumerable<(float X, float Y, float Dx, float Dy, bool Flies)> Coming => _fliers.Select(f => (f.X, f.Y, f.Dx, f.Dy, f.Flies));
    public string Told => $"{_pieces.Count(p => p.Stands)} of {_pieces.Count} stand, {_fliers.Count} in the air, {_have} pieces, beat {_beat}, rest {_rest}";

    public override void Begin(bool resumed) => Forget();

    public override void End()
    {
        if (Tower.Shown is { } floor)
        {
            Clear(floor);
        }
        Forget();
    }

    private void Forget()
    {
        _pieces.Clear();
        _fliers.Clear();
        _loose.Clear();
        _motes.Clear();
        (_whole, _since, _beat, _rest, _stun, _lost, _told) = (0, 0, 0, 0, 0, 0, 0);
        (_says, _age, _cut) = (null, 0, false);
    }

    // ---- what stands where

    public override void Plan(Floor floor)
    {
        if (!Is(floor))
        {
            return;
        }
        var s = floor.Storey;
        var others = new List<(int X, int Y, int Far)>();
        void Keep(IEnumerable<(int X, int Y)> places, int far = 6) => others.AddRange(places.Select(p => (p.X, p.Y, far)));
        Keep(floor.Plan.Loot.Select(l => (l.X / 8, l.Y / 8)));
        Keep(floor.Plan.Foes.Select(f => (f.X / 8, f.Y / 8)), 4);
        Keep(s.Chests);
        Keep(s.Torches, 4);
        Keep(s.Finds.Select(f => (f.X + 1, f.Y + 1)), 7);
        Keep(s.Stars);
        Keep(s.Ferries.SelectMany(f => new[] { f.From, f.To }));
        // who else stands here, and what is shut by him
        var firm = new List<int>();
        void Person((int X, int Y)? at, int wide)
        {
            if (at is { } place)
            {
                others.Add((place.X + wide / 2, place.Y, 6 + wide / 2));
                firm.AddRange(Enumerable.Range(0, wide * 2).Select(k => (place.Y + k / wide) * 64 + place.X + k % wide));
            }
        }
        Person(Tower.Part<Gerald>().PlaceOn(floor), Tower.Part<Gerald>().FirmOn(floor));
        Person(Tower.Part<Complaints>().PlaceOn(floor), 0);
        if (Tower.Part<Rival>().PlaceOn(floor) is { } rival)
        {
            Person((rival.X, rival.Y), rival.Firm);
        }
        if (floor.Plan.Loot.Find(l => l.What == "captive") is { } cage)
        {
            Person((cage.X / 8, cage.Y / 8), 2);
        }
        var lanes = new List<(int X, int Y, int W, int H)>();
        if (Tower.Part<Goals>().SetupOf(floor) is { } set)
        {
            Keep(set.Lamps.Concat(set.Plates).Append(set.Key).Append(set.Target));
            if (set.Block is { } block)
            {
                // (he walks round it, and it slides to there)
                int left = Math.Min(block.X, set.Target.X) - 4, top = Math.Min(block.Y, set.Target.Y) - 4;
                lanes.Add((left, top, Math.Abs(block.X - set.Target.X) + 10, Math.Abs(block.Y - set.Target.Y) + 10));
            }
        }
        var spots = Furniture.Make(s, floor.Random("haunted"), others, lanes, firm);
        if (spots.Count < 4)
        {
            // (hardly any bare floor: here he would have nothing to throw. The pots stay what they are)
            s.Body.ExceptWith(spots.Where(p => !p.Ordinary).SelectMany(p => Enumerable.Range(0, 4).Select(k => (p.Y + k / 2) * 64 + p.X + k % 2)));
            s.Whole(out _);
            return;
        }
        // his own place comes first: as far in the middle as there is one
        int first = Enumerable.Range(0, spots.Count).MinBy(i => Math.Abs(spots[i].X - 31) + Math.Abs(spots[i].Y - 36));
        (spots[0], spots[first]) = (spots[first], spots[0]);
        s.Pots.Clear();   // (they are ours now: for the game they are loose tiles as the others)
        _spots.AddOrUpdate(floor, spots);
    }

    public override void Ready(Floor floor)
    {
        Forget();
        if (!_spots.TryGetValue(floor, out var spots))
        {
            return;
        }
        bool over = IsOver(floor);
        for (int i = 0; i < spots.Count; i++)
        {
            _pieces.Add(new Piece { X = spots[i].X, Y = spots[i].Y, What = i == 0 ? Furnishing.Pot : spots[i].What, Him = i == 0 });
        }
        Lay(floor, !floor.Record.Notes.ContainsKey(Looted));
        floor.Record.Notes[Looted] = 1;
        if (!over)
        {
            _have = floor.Record.Notes.GetValueOrDefault(Have);
            (_x, _y) = (_pieces[0].X * 8 + 8, _pieces[0].Y * 8 + 12);
        }
    }

    public override void Resume(Floor floor) => _again.Value = _spots.TryGetValue(floor, out _);

    // all that should stand there; first: with something under the pots, once in a tower as everywhere
    private void Lay(Floor floor, bool first)
    {
        var r = floor.Random("haunted pots");
        bool heart = r.Chance(Modes.IsHard ? 15 : 40);
        foreach (var piece in _pieces)
        {
            int n = r.Below(100);
            var hides = piece.Him ? RoomSecretKind.Heart : !first || piece.What != Furnishing.Pot ? RoomSecretKind.Nothing : heart && n < 35 ? RoomSecretKind.Heart : n < 60 ? RoomSecretKind.GreenRupee
                : n < 72 ? RoomSecretKind.BlueRupee : n < 82 ? RoomSecretKind.SmallMagic : RoomSecretKind.Nothing;
            heart &= hides != RoomSecretKind.Heart || piece.Him;
            if (!piece.Him || floor.Record.Notes.GetValueOrDefault(Done) == 1)
            {
                Put(floor, piece, hides);
            }
        }
    }

    private static void Put(Floor floor, Piece piece, RoomSecretKind hides = RoomSecretKind.Nothing)
    {
        var patch = TilePatch.OfRoom(floor.Room, piece.X, piece.Y, 2, 2);
        patch.SetLoose(0, 0, piece.What == Furnishing.Stone ? LooseKind.Rock : piece.What == Furnishing.Bush ? LooseKind.Bush : LooseKind.Pot);
        if (hides != RoomSecretKind.Nothing)
        {
            patch.Hide(0, 0, hides);
        }
        Game.World.Tiles.SetPatchInRoom(floor.Room, piece.X * 8, piece.Y * 8, patch);
        (piece.Stands, piece.Gone) = (true, 0);
    }

    private static void Take(Floor floor, Piece piece)
    {
        Game.World.Tiles.ClearPictureInRoom(floor.Room, piece.X * 8, piece.Y * 8, 16, 16);
        for (int k = 0; k < 4; k++)
        {
            floor.Tile((piece.Y + k / 2) * 64 + piece.X + k % 2, null);
        }
    }

    private void Clear(Floor floor)
    {
        foreach (var piece in _pieces)
        {
            Take(floor, piece);
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (_pieces.Count == 0)
        {
            return;
        }
        if (!IsOver(floor))
        {
            floor.Record.Notes[Have] = _have;
        }
        Clear(floor);
        Forget();
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_pieces.Count == 0 || IsOver(floor))
        {
            return;
        }
        _rest = 150;
        if (floor.Record.Notes.TryAdd(Met, 1))
        {
            Tower.Climb.Notes[Met] = Tower.Climb.Notes.GetValueOrDefault(Met) + 1;
        }
        if (Tower.Climb.Notes.TryAdd("haunted.told", 1))
        {
            Tower.Announce("The furniture here has opinions. A sword in time changes them.");
        }
    }

    // ---- every frame

    public override void Frame(Floor floor)
    {
        if (_pieces.Count == 0)
        {
            return;
        }
        if (_again.Value)
        {
            _again.Value = false;
            foreach (var piece in _pieces)
            {
                if (piece.Stands)
                {
                    Put(floor, piece, piece.Him ? RoomSecretKind.Heart : RoomSecretKind.Nothing);
                }
            }
        }
        Watch(floor);
        Dress(floor);
        if (FightTools.StandsStill || Quiet.IsBusy())
        {
            return;
        }
        _age++;
        if (_says != null && _age > Stays)
        {
            _says = null;
        }
        for (int i = _fliers.Count - 1; i >= 0; i--)
        {
            if (!Fly(floor, _fliers[i]))
            {
                _fliers.RemoveAt(i);
            }
        }
        if (IsOver(floor))
        {
            return;
        }
        Return(floor);
        Strikes(floor);
        if (_whole > 0)
        {
            Settle(floor);
            return;
        }
        Float(floor);
        Conduct(floor);
    }

    // somebody has lifted, cut or burst one
    private void Watch(Floor floor)
    {
        foreach (var piece in _pieces)
        {
            if (!piece.Stands || Game.Memory.Get_dung_bg2_attr_table(piece.Y * 64 + piece.X) is Light or Heavy)
            {
                continue;
            }
            piece.Stands = false;
            piece.Gone = 0;
            if (piece.What == Furnishing.Pot)
            {
                Tower.Climb.Notes["gerald.pots"] = Gerald.Broken + 1;   // (he counts every pot, and this is one)
            }
            if (Hands() is { } body)
            {
                _loose.Add(new Loose { Body = body, What = piece.What, Him = piece.Him });
            }
            if (piece.Him)
            {
                floor.Record.Notes[Done] = 2;
                Tower.Climb.Notes[Again] = Tower.Climb.Notes.GetValueOrDefault(Again) + 1;
                Tower.Announce("That was Potrick. We had just glued him. You saw the glue.");
            }
        }

        Sprite Hands() => Game.Actors.Sprites.FirstOrDefault(s => s.Exists && (int)s.GameType == 0xec && !_fliers.Exists(f => f.Body == s) && !_loose.Exists(l => l.Body == s));
    }

    // in the air they look like what stood there
    private void Dress(Floor floor)
    {
        string look = floor.Storey.Look;
        foreach (var flier in _fliers)
        {
            Wear(flier.Body, HauntedArt.Of(flier.What, look).Image);
        }
        for (int i = _loose.Count - 1; i >= 0; i--)
        {
            var one = _loose[i];
            if (!one.Body.Exists || (int)one.Body.GameType != 0xec)
            {
                _loose.RemoveAt(i);
                continue;
            }
            Wear(one.Body, one.Him ? HauntedArt.Whole(look).Image : HauntedArt.Of(one.What, look).Image);
        }

        static void Wear(Sprite body, ModImage image)
        {
            if (body.Exists && (body.Look as Look)?.Image != image)
            {
                body.Look = new Look(image) { Shadow = true };
            }
        }
    }

    // what is gone comes back after a while, out of the floor, where nobody stands
    private void Return(Floor floor)
    {
        foreach (var piece in _pieces)
        {
            piece.Up++;
            if (piece.Stands || piece.Him || ++piece.Gone < Back || _whole > 0)
            {
                continue;
            }
            int x = floor.ToWorldX(piece.X * 8), y = floor.ToWorldY(piece.Y * 8);
            if (Crew.Any(l => Math.Abs(l.X - x) < 30 && Math.Abs(l.Y + 8 - y) < 30) != null || Game.Actors.Sprites.Any(s => s.Exists && Math.Abs(s.X - x) < 22 && Math.Abs(s.Y - y) < 22))
            {
                piece.Gone -= 30;
                continue;
            }
            Put(floor, piece);
            piece.Up = 0;
            Glimmer(piece.X * 8 + 8, piece.Y * 8 + 12, 9);
            if (Near(x, y))
            {
                Game.Sound.PlayEffect(SoundEffect.Pop);
            }
        }
    }

    private static bool Near(int worldX, int worldY) => Math.Abs(worldX - Game.Link.X) < 130 && Math.Abs(worldY - Game.Link.Y) < 105;

    private void Glimmer(float x, float y, int many)
    {
        for (int k = 0; k < many; k++)
        {
            _motes.Add(x, y, 2, 1.3f * MathF.Cos(k * 2.4f), .8f * MathF.Sin(k * 2.4f), .5f + k % 3 * .25f, 30 + k % 4 * 4, 4, 0xffffe8d0, 0xffe09060);
        }
    }

    // ---- one thing in the air

    private bool Fly(Floor floor, Flier it)
    {
        var body = it.Body;
        if (!body.Exists || (int)body.GameType != 0xec || Game.Memory.Get_sprite_ai_state(body.Slot) != 0x4d)
        {
            return false;   // (gone with something else)
        }
        it.Age++;
        if (!it.Flies)
        {
            // up, and it shakes: long enough to see it and to turn round
            float up = Math.Min(1, it.Age / 14f);
            it.Z = 12 * (1 - (1 - up) * (1 - up));
            int shake = it.Age > 8 ? (it.Age / 2 % 2 * 2 - 1) * (it.Age > Shakes - 12 ? 2 : 1) : 0;
            Move(floor, it, shake);
            if (it.Age % 9 == 4)
            {
                _motes.Add(it.X + 8 + (it.Age * 7 % 13 - 6), it.Y + 14, 0, 0, 0, .7f, 24, 3, 0xffffe8d0, 0xffe09060);
            }
            if (it.Age < Shakes)
            {
                return true;
            }
            var aim = Crew.Nearest(body.X, body.Y);
            float dx = aim.X - floor.ToWorldX((int)it.X), dy = aim.Y + 8 - floor.ToWorldY((int)it.Y), far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), speed = 1.9f + .12f * floor.Block + .1f * _have;
            (it.Flies, it.Age, it.Dx, it.Dy) = (true, 0, dx / far * speed, dy / far * speed);
            Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
            return true;
        }
        (it.X, it.Y) = (it.X + it.Dx, it.Y + it.Dy);
        it.Z = Math.Max(5, it.Z - .25f);
        Move(floor, it, 0);
        int tx = (int)it.X + 8 >> 3, ty = (int)it.Y + 11 >> 3;
        if (it.Age > 150 || floor.Storey.At(tx, ty) == Storey.Wall)
        {
            Break(it);
            return false;
        }
        bool flies = true;
        Crew.Each(link => flies = flies && !Meets(floor, it, link));
        return flies;
    }

    private static void Move(Floor floor, Flier it, int aside) => (it.Body.X, it.Body.Y, it.Body.Z) = (floor.ToWorldX((int)MathF.Round(it.X)) + aside, floor.ToWorldY((int)MathF.Round(it.Y)), (int)it.Z);

    // it falls down and is in pieces
    private static void Break(Flier it)
    {
        it.Body.Z = Math.Min(it.Body.Z, 3);
        Game.Memory.Set_sprite_ai_state(it.Body.Slot, 0);
    }

    // true: it flies no more
    private bool Meets(Floor floor, Flier it, PlayerCharacter link)
    {
        float x = it.X + 8, y = it.Y + 8;
        if (FightTools.IsCut(floor, x, y, 34, 19))
        {
            Strike(floor, it);
            return true;
        }
        var (lx, ly) = floor.LinkAt;
        float dx = x - lx - 8, dy = y - ly - 14;
        if (Math.Abs(dx) > 12 || Math.Abs(dy) > 13 || link.Z > 14)
        {
            return false;
        }
        if (Shields(link, it))
        {
            Game.Sound.PlayEffect(SoundEffect.Tink);
            Break(it);
            return true;
        }
        if (link.Blinking != 0)
        {
            return false;
        }
        link.Damage(8);   // (how much it is, Foes says)
        Break(it);
        return true;
    }

    // he looks at it and has his hands free: the shield takes it
    private static bool Shields(PlayerCharacter link, Flier it)
    {
        if (Game.Memory.link_shield_type == 0 || link.SwordFrames != 0 || link.State != LinkState.Ground || Game.Memory.link_state_bits != 0)
        {
            return false;
        }
        var (fx, fy) = Way(link.Facing);
        return -(it.Dx * fx + it.Dy * fy) > .6f * MathF.Sqrt(it.Dx * it.Dx + it.Dy * it.Dy);
    }

    private static (int X, int Y) Way(Facing facing) => facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };

    // a cut in time: back, at whoever stands that way
    private void Strike(Floor floor, Flier it)
    {
        var (fx, fy) = Way(Game.Link.Facing);
        float x = it.X + 8, y = it.Y + 8, best = 999;
        (float X, float Y)? aim = null;
        void Try(float ax, float ay, float less)
        {
            float dx = ax - x, dy = ay - y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy)), cos = (dx * fx + dy * fy) / far;
            if (far < 200 && cos > .25f && far * less * (2 - cos) < best)
            {
                (best, aim) = (far * less * (2 - cos), (ax, ay));
            }
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.IsAlive && foe.Kind == ActorKind.Enemy && (int)foe.GameType != 0xec)
            {
                Try(foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 8, 1);
            }
        }
        if (!IsOver(floor) && _whole == 0)
        {
            Try(_x, _y, .8f);
        }
        var (tx, ty) = aim ?? (x + fx * 110, y + fy * 110);
        float way = Math.Max(8, FightTools.Far(x, y, tx, ty));
        int time = Math.Max(4, (int)(way / 6));   // (six dots a frame)
        var m = Game.Memory;
        int k = it.Body.Slot;
        m.Set_sprite_x_vel(k, (byte)(int)MathF.Round((tx - x) / way * 96));
        m.Set_sprite_y_vel(k, (byte)(int)MathF.Round((ty - y) / way * 96));
        m.Set_sprite_z_vel(k, (byte)Math.Clamp(time + (6 - (int)it.Z) * 16 / time, -30, 60));   // (so that it comes down there)
        m.Set_sprite_ai_state(k, 0);
        m.Set_sprite_delay_aux4(k, 0);
        _loose.Add(new Loose { Body = it.Body, What = it.What, Struck = true });
        Game.Sound.PlayEffect(SoundEffect.EnemyHitBig);
        for (int n = 0; n < 7; n++)
        {
            _motes.Add(x, y, it.Z + 4, 2f * MathF.Cos(n * .9f), 1.4f * MathF.Sin(n * .9f), .3f, 16, 4, 0xffffffff, 0xff80e0ff);
        }
    }

    // ---- he who does it

    private static readonly string[] s_first =
    [
        "You broke me. I was ONE piece.", "Me again. I was glued. You call that glue?", "The lift dropped me. On purpose.", "Gerald swept me up. With FORCE.",
        "I fell off the roof. The view was nice.", "Somebody put a plant in me. A PLANT.", "I broke by myself this time. I missed this.", "Last time. After this I go into a museum.",
    ];
    private static readonly string[] s_pants = ["One moment. I have no lungs.", "Chairs! Why are there no chairs here?", "Wait. I have to count them.", "You could just stand still. Think about it."];
    private static readonly string[] s_back = ["Ow! ...That bit fits!", "My rim! Where did you find it?", "Oh. That feels better. Stop it!", "I can hold water again! Nearly!"];

    private void Say(string text)
    {
        (_says, _age) = (text, 0);
        Game.Sound.PlayEffect(SoundEffect.TextLetter);
    }

    // he keeps his distance, over any hole, always where he can be seen
    private void Float(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        float hx = lx + 8, hy = ly + 12;
        _turn += .006f;
        if (_told == 0)
        {
            // first he waits at his pieces; who does not come to him gets a visit
            float off = FightTools.Far(_x, _y, hx, hy);
            if (_rest == 0 && off > 100)
            {
                (_x, _y) = (_x + (hx - _x) / off * 1.7f, _y + (hy - _y) / off * 1.7f);
            }
            if (off < 112 && _rest < 120)
            {
                int met = Tower.Climb.Notes.GetValueOrDefault(Met, 1);
                _told = 1;
                _rest = Math.Max(_rest, 110);
                Say(Tower.Climb.Notes.GetValueOrDefault(Again) > 0 && met > 1 ? "You broke me AGAIN. I saw your face!" : met == 1 && Gerald.Broken == 0 ? "Somebody broke me. You have a sword. Case closed." : s_first[(met - 1) % s_first.Length]);
            }
            return;
        }
        float aimX = Math.Clamp(hx + 84 * MathF.Cos(_turn), 40, 472), aimY = Math.Clamp(hy + 62 * MathF.Sin(_turn * 1.3f) - 6, Storeys.Top * 8 + 60, 476);
        if (_stun > 0)
        {
            _stun--;
            return;
        }
        var held = _fliers.Find(f => !f.Flies);
        if (held != null)
        {
            // he stands behind what he throws: what comes back comes back to him
            float ox = held.X + 8 - hx, oy = held.Y + 8 - hy, off = Math.Max(1, MathF.Sqrt(ox * ox + oy * oy));
            (aimX, aimY) = (Math.Clamp(held.X + 8 + ox / off * 24, 40, 472), Math.Clamp(held.Y + 12 + oy / off * 20, Storeys.Top * 8 + 60, 476));
        }
        else if (_fliers.Count > 0)
        {
            (aimX, aimY) = (_x, _y);   // (he looks how it goes)
        }
        float far = Math.Max(1, FightTools.Far(_x, _y, aimX, aimY)), step = Math.Min(far, held != null ? 3.4f : FightTools.Far(_x, _y, hx, hy) > 130 ? 2.2f : .9f);
        (_x, _y) = (_x + (aimX - _x) / far * step, _y + (aimY - _y) / far * step);
        bool cut = FightTools.IsCut(floor, _x, _y - 8, 30, 16);
        if (cut && !_cut && _says == null)
        {
            Say(_lost++ % 2 == 0 ? "Right through me. Rude." : "I am a GHOST. Hit me with something real.");
        }
        _cut = cut;
    }

    private void Conduct(Floor floor)
    {
        if (_told == 0)
        {
            _rest = Math.Max(0, _rest - 1);
            return;
        }
        if (_rest > 0)
        {
            if (--_rest == 0)
            {
                _since = 999;
            }
            return;
        }
        int gap = Math.Max(30, 96 - 9 * _beat - 2 * floor.Block), most = _have >= 2 ? 2 : 1;
        if (++_since < gap || _fliers.Count(f => !f.Flies) >= most || _fliers.Count > most)
        {
            return;
        }
        _since = gap - 20;   // (none found, or no place for it: soon again)
        var near = Crew.Nearest(floor.ToWorldX((int)_x), floor.ToWorldY((int)_y));
        var left = _pieces.Where(p =>
        {
            int dx = Math.Abs(floor.ToWorldX(p.X * 8) - near.X), dy = Math.Abs(floor.ToWorldY(p.Y * 8) - near.Y - 8);
            return p.Stands && !p.Him && p.Up > 40 && dx < 150 && dy < 124 && dx + dy > 52;
        }).ToList();
        if (left.Count == 0)
        {
            if (_says == null && _beat > 0 && _pieces.Count(p => p.Stands) < 3)
            {
                Say("I am out of furniture. Talk among yourselves.");
                _beat = 0;
            }
            return;
        }
        // one of the three that are nearest to him
        var piece = left.OrderBy(p => Math.Abs(p.X * 8 + 8 - _x) + Math.Abs(p.Y * 8 + 8 - _y)).ThenBy(p => p.Y * 64 + p.X).ElementAt(_dice.Next(Math.Min(3, left.Count)));
        if (Game.World.Lift(floor.ToWorldX(piece.X * 8 + 8), floor.ToWorldY(piece.Y * 8 + 8)) is not { } thing)
        {
            return;
        }
        piece.Stands = false;
        piece.Gone = 0;
        _fliers.Add(new Flier { Body = thing.Sprite, What = piece.What, X = piece.X * 8, Y = piece.Y * 8 });
        Game.Sound.PlayEffect(SoundEffect.Rattle);
        _since = 0;
        if (++_beat % (5 + _have) == 0)
        {
            _rest = 190;
            _beat = _have * 2;
            if (_says == null)
            {
                Say(s_pants[_dice.Next(s_pants.Length)]);
            }
        }
    }

    // something that Link sent back, or threw, comes to him
    private void Strikes(Floor floor)
    {
        if (_told == 0 || _whole > 0 || _stun > 0)
        {
            return;
        }
        foreach (var one in _loose)
        {
            var body = one.Body;
            if (body.State != SpriteState.Active || Math.Abs(body.X - floor.ToWorldX(0) + 8 - _x) > 15 || Math.Abs(body.Y - floor.ToWorldY(0) + 8 - _y) > 17)
            {
                continue;
            }
            body.Remove();
            _have++;
            floor.Record.Notes[Have] = _have;
            _stun = 70;
            _rest = Math.Max(_rest, 120);
            _beat = _have * 2;
            Glimmer(_x, _y - 8, 16);
            Game.Sound.PlayEffect(SoundEffect.BossHit);
            if (_have >= Need(floor))
            {
                _whole = 1;
                Say("I am whole! ...Mostly.");
            }
            else
            {
                Say(s_back[(_have - 1 + Tower.Climb.Notes.GetValueOrDefault(Met)) % s_back.Length]);
            }
            return;
        }
    }

    // all is set down, he goes home and sits down
    private void Settle(Floor floor)
    {
        foreach (var flier in _fliers)
        {
            Break(flier);
        }
        _fliers.Clear();
        _whole++;
        var home = _pieces[0];
        float hx = home.X * 8 + 8, hy = home.Y * 8 + 12, far = Math.Max(1, FightTools.Far(_x, _y, hx, hy));
        if (_whole < 80)
        {
            return;
        }
        if (far > 1.5f)
        {
            float step = Math.Min(far, 1.6f);
            (_x, _y) = (_x + (hx - _x) / far * step, _y + (hy - _y) / far * step);
            return;
        }
        int wx = floor.ToWorldX(home.X * 8), wy = floor.ToWorldY(home.Y * 8);
        if (Crew.Any(l => Math.Abs(l.X - wx) < 18 && Math.Abs(l.Y + 8 - wy) < 18) != null)
        {
            if (_says == null)
            {
                Say("You are standing on my place.");
            }
            return;
        }
        floor.Record.Notes[Done] = 1;
        floor.Record.Notes.Remove(Have);
        Put(floor, home, RoomSecretKind.Heart);
        home.Up = 0;
        _says = null;
        Glimmer(hx, hy, 14);
        Game.Sound.PlayEffect(SoundEffect.Secret);
        Tower.Part<Loot>().Coins(wx + 8, wy + 20, 5);
        Tower.Announce("Potrick is at rest. Please do not break him again.");
        Tower.SaveSoon();
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.View == null)
        {
            return;
        }
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f >= 1 && f <= 100 && Tower.Known(f) is { } floor && _spots.TryGetValue(floor, out var spots))
            {
                if (_pieces.Count > 0 && Tower.Shown == floor)
                {
                    foreach (var piece in _pieces)
                    {
                        if (piece.Stands)
                        {
                            Show(floor, piece.Him ? HauntedArt.Whole(floor.Storey.Look) : HauntedArt.Of(piece.What, floor.Storey.Look), piece.X * 8, piece.Y * 8, piece.Up);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < spots.Count; i++)
                    {
                        if (i > 0 || floor.Record.Notes.GetValueOrDefault(Done) == 1)
                        {
                            Show(floor, i == 0 ? HauntedArt.Whole(floor.Storey.Look) : HauntedArt.Of(spots[i].What, floor.Storey.Look), spots[i].X * 8, spots[i].Y * 8, 99);
                        }
                    }
                }
            }
        }
        if (Tower.Here is { } here && _pieces.Count > 0)
        {
            _motes.Draw(here);
            if (!IsOver(here))
            {
                DrawHim(here);
            }
        }
    }

    private static void Show(Floor floor, Pic pic, int x, int y, int up)
    {
        bool here = Tower.Here == floor, visit = here || Tower.Here == null && Tower.Shown == floor;
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (here)
        {
            int hop = up < 16 ? (int)(7 * MathF.Sin(up / 16f * MathF.PI)) : 0;
            Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX(x), floor.ToWorldY(y - hop), floor.ToWorldY(y + 14));
            return;
        }
        if (deep < 1 && (Tower.Here != null || !visit && Tower.Trip is not { Way: HyruleBelow.Way.Stairs } || deep < -7))
        {
            return;   // (a floor above him)
        }
        if (Tower.Here != null || deep < 32 || Tower.Known(floor.Number + 1) is not { } over || over.Storey.At(x + 8 >> 3, y + 8 >> 3) is Storey.Pit or Storey.Air)
        {
            Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep, 1, 0, 0) { Behind = Tower.Here != null });
        }
    }

    private static readonly PictureStyle s_ghost = new() { Opacity = .86, Priority = 3, InFront = true };

    private void DrawHim(Floor floor)
    {
        string look = floor.Storey.Look;
        int need = Need(floor), now = Tower.Frame;
        var home = _pieces[0];
        if (_have < need)
        {
            var shards = HauntedArt.Shards(look, _have, need);
            Game.Graphics.DrawWorldStanding(shards.Image, 0, floor.ToWorldX(home.X * 8), floor.ToWorldY(home.Y * 8), floor.ToWorldY(home.Y * 8 - 8));   // (flat: he walks over it)
        }
        bool lifts = _fliers.Exists(f => !f.Flies);
        var face = _whole > 80 ? HauntedArt.Face.Shut : _stun > 0 || _whole > 0 ? HauntedArt.Face.Startled : lifts ? HauntedArt.Face.Cross : HauntedArt.Face.Plain;
        var him = HauntedArt.Him(look, Math.Min(_have, need), need, face, now / 9 % 4);
        int shake = _stun > 50 ? now / 2 % 2 * 2 - 1 : 0;
        float bob = 2.5f * MathF.Sin(now * .07f);
        int x = floor.ToWorldX((int)_x - HauntedArt.Wide / 2) + shake, y = floor.ToWorldY((int)(_y - 22 + bob));
        Game.Graphics.DrawShadow(floor.ToWorldX((int)_x), floor.ToWorldY((int)_y + 6));
        Game.Graphics.DrawWorld(him.Image, 0, x, y, s_ghost);
        if (_says != null && Tower.Playing)
        {
            int high = GeraldArt.Bubble(_says, false).Height;
            bool below = y - 4 - high - Game.Camera.Y < 56;
            var bubble = GeraldArt.Bubble(_says, below);
            Game.Graphics.DrawWorldInFront(bubble, 0, Machine.KeepIn(x + HauntedArt.Wide / 2 - bubble.Width / 2, bubble.Width), below ? y + HauntedArt.High + 2 : y - 2 - high, 3);
        }
    }
}
