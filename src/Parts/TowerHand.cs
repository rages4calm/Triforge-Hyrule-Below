using Triforge.Api;

namespace HyruleBelow;

/// What the tower's hand can do on a floor. Trouble first, then help.
internal enum HandAct
{
    /// A square shakes for a second, then it is a hole, and later it comes back. Never in anybody's only way.
    Loosen,

    /// A flower pot from above, after its shadow.
    Pot,

    /// What the floor has: its belts turn round for a while, the wind blows, the star or the orb is touched.
    Machine,

    Hen,
    Foe,

    /// The lamps are out for some seconds.
    Lamps,

    /// The open stairs are shut for some seconds.
    Door,

    /// He comes, sweeps, and is in the way.
    Gerald,

    /// It catches the next one who falls.
    Rope,

    Fairy,
    Sign,

    /// A lantern that stays for a while.
    Light,
}

/// Why it cannot do that here and now.
internal enum HandNo
{
    /// It can.
    None,

    /// Not on this floor.
    Floor,

    /// Not at this place.
    Place,

    /// As much of it as is allowed is there already.
    Enough,

    /// It was done just now.
    Rest,

    /// It cannot be paid.
    Purse,
}

/// The tower's own hand: a big glove over the floor. Whoever moves it (a player in the landlord's chair, the landlord himself)
/// gives it his buttons or a place, once a frame, and draws it; what an act does on the floor the part Hand does (Hand.Works).
///
///     _hand ??= new TowerHand(TowerHand.Help, color) { Pays = rupees => House.Take(rupees) };
///     _hand.Frame(floor, held, pressed);          // the cross moves it; or _hand.FrameAt(floor, x, y, pressed) with a place
///     _hand.Draw(floor);                          // the glove, its shadow, the mark
///     _hand.Name, _hand.Price, _hand.No, _hand.Icon  // for a display
///
/// Everything in it comes out the same in a replay: no clock, no dice of the system, nothing of the picture.
internal sealed class TowerHand
{
    public static readonly HandAct[] Trouble = [HandAct.Loosen, HandAct.Pot, HandAct.Machine, HandAct.Hen, HandAct.Foe, HandAct.Lamps, HandAct.Door, HandAct.Gerald];
    public static readonly HandAct[] Help = [HandAct.Rope, HandAct.Fairy, HandAct.Sign, HandAct.Light];

    /// So much fits into the purse of trouble, and so much is in it at first.
    public const int Full = 100, AtFirst = 30;

    private const int Every = 16;        // frames for one more in the purse, with one Link on the floor
    private const int Between = 40;      // frames from any act to the next one

    /// What each costs (trouble, and rupees for a landlord), and how long until the same again, in frames.
    private static readonly (int Trouble, int Rupees, int Wait)[] s_prices =
    [
        (22, 5, 140),    // Loosen
        (12, 2, 70),     // Pot
        (24, 5, 300),    // Machine
        (16, 5, 240),    // Hen
        (34, 10, 420),   // Foe
        (24, 5, 540),    // Lamps
        (18, 5, 360),    // Door
        (18, 1, 480),    // Gerald
        (20, 5, 300),    // Rope
        (45, 20, 900),   // Fairy
        (4, 1, 90),      // Sign
        (8, 2, 150),     // Light
    ];

    private readonly HandAct[] _acts;
    private readonly int[] _rests = new int[12];   // by act: frames until it can do that again
    private int _at, _rest, _fill, _moved, _since = 999, _pose;
    private float _purse = AtFirst;
    private HandSpot _spot;

    /// acts: what it may do, in the order they are turned through. color: of its cuff (0xAABBGGRR).
    public TowerHand(IEnumerable<HandAct> acts, uint color)
    {
        _acts = acts.ToArray();
        Color = color;
    }

    public uint Color { get; set; }

    /// Who pays: is given the price in rupees and says whether it was paid. Null: its own purse of trouble.
    /// (A snapshot does not keep it, and it is put back after Resume: set it every frame, before Frame.)
    public Func<int, bool> Pays { get; set; }

    /// The buttons: to do it, to the act before, to the next one.
    public Buttons Does { get; set; } = Buttons.A;
    public Buttons Before { get; set; } = Buttons.L;
    public Buttons After { get; set; } = Buttons.R;

    /// The place over the floor it points at, in room pixels.
    public float X { get; private set; } = 256;
    public float Y { get; private set; } = 240;

    /// It stays within this part of the room (room pixels): what is seen just now, or all of it.
    public (int X, int Y, int W, int H) Within { get; set; } = (32, 32, 448, 448);

    /// The act that is chosen.
    public HandAct Act => _acts[_at];

    /// What that is on this floor, in a few words.
    public string Name { get; private set; } = "";

    /// What it costs: trouble, or rupees where somebody pays.
    public int Price => Pays != null ? s_prices[(int)Act].Rupees : s_prices[(int)Act].Trouble;

    /// What is in the purse of trouble, 0 to Full.
    public int Purse => (int)_purse;

    /// Why it cannot do it here and now.
    public HandNo No { get; private set; }

    /// How long the act still has to rest, 0 to 1.
    public float Resting => Math.Max(_rest / (float)Between, _rests[(int)Act] / (float)s_prices[(int)Act].Wait);

    /// The act's picture, 16 x 16.
    public ModImage Icon => HandArt.Icons[(int)Act];

    /// So many acts it has done since it is there.
    public int Done { get; private set; }

    /// It is put down here (room pixels).
    public void Put(float x, float y) => (X, Y) = (Math.Clamp(x, Within.X, Within.X + Within.W), Math.Clamp(y, Within.Y, Within.Y + Within.H));

    /// A new floor: what was chosen stays, where the floor has it.
    public void Arrive()
    {
        _rest = 60;
        _spot = default;
    }

    /// Something goes into the purse (a blow hit somebody), or out of it.
    public void Fill(float much) => _purse = Math.Clamp(_purse + much, 0, Full);

    /// A section begins: the purse as at first, nothing rests.
    public void Begin()
    {
        (_purse, _fill, _rest, Done) = (AtFirst, 0, 60, 0);
        Array.Clear(_rests);
    }

    /// It is glad for a moment: a thumb up.
    public void Cheer() => (_pose, _since) = (HandArt.Thumb, 0);

    /// It jerks back: something has bitten it.
    public void Scare() => (_pose, _since, _rest) = (HandArt.Open, 0, Math.Max(_rest, 90));

    /// One frame with the cross and the buttons. True: it has done something.
    public bool Frame(Floor floor, Buttons held, Buttons pressed)
    {
        int dx = ((held & Buttons.Right) != 0 ? 1 : 0) - ((held & Buttons.Left) != 0 ? 1 : 0), dy = ((held & Buttons.Down) != 0 ? 1 : 0) - ((held & Buttons.Up) != 0 ? 1 : 0);
        _moved = dx == 0 && dy == 0 ? 0 : _moved + 1;
        if (_moved > 0)
        {
            // one tap: one pixel. Held: soon as fast as an eye follows it
            float speed = _moved < 5 ? 1 : Math.Min(5, 1.2f + (_moved - 5) * .22f);
            speed *= dx != 0 && dy != 0 ? .74f : 1;
            Put(X + dx * speed, Y + dy * speed);
        }
        return On(floor, pressed);
    }

    /// One frame where something else says the place (the mouse, a pointer of one's own), in room pixels.
    public bool FrameAt(Floor floor, float x, float y, Buttons pressed)
    {
        Put(x, y);
        return On(floor, pressed);
    }

    private bool On(Floor floor, Buttons pressed)
    {
        var works = Tower.Now.Part<Hand>();
        _since++;
        _rest = Math.Max(0, _rest - 1);
        for (int k = 0; k < _rests.Length; k++)
        {
            _rests[k] = Math.Max(0, _rests[k] - 1);
        }
        if (Pays == null && ++_fill >= Every)
        {
            _fill = 0;
            Fill(works.Mercy(floor));
        }
        int turn = ((pressed & After) != 0 ? 1 : 0) - ((pressed & Before) != 0 ? 1 : 0);
        if (turn != 0)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        // what this floor has not is not even named
        for (int k = 0; k < _acts.Length && (turn != 0 || !works.Has(floor, Act)); k++)
        {
            _at = (_at + (turn < 0 ? _acts.Length - 1 : 1)) % _acts.Length;
            if (works.Has(floor, Act))
            {
                break;
            }
        }
        Name = works.NameOf(floor, Act);
        No = works.Look(floor, Act, (int)X, (int)Y, out _spot);
        if (No == HandNo.None)
        {
            No = _rest > 0 || _rests[(int)Act] > 0 ? HandNo.Rest : Pays == null && _purse < Price ? HandNo.Purse : HandNo.None;
        }
        if ((pressed & Does) == 0)
        {
            return false;
        }
        if (No == HandNo.None && Pays?.Invoke(Price) == false)
        {
            No = HandNo.Purse;
        }
        if (No != HandNo.None)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return false;
        }
        if (Pays == null)
        {
            _purse -= Price;
        }
        _rests[(int)Act] = s_prices[(int)Act].Wait;
        _rest = Between;
        (_pose, _since) = (HandArt.PoseOf(Act), 0);
        Done++;
        works.Do(floor, Act, _spot, this);
        return true;
    }

    // ---- what is seen of it

    /// The mark on the floor, the shadow, the glove. Each frame, as long as the hand is there.
    public void Draw(Floor floor)
    {
        HandArt.Mark(floor, _spot, No, Color);
        int pose = _since < 34 ? _pose : No is HandNo.None or HandNo.Rest or HandNo.Purse ? HandArt.Points : HandArt.Open;
        HandArt.Glove(floor, X, Y, pose, _since < 10 ? _since : 99, Color, Act, _since >= 34 && No == HandNo.None);
    }
}

/// Where an act would come down (room pixels), and what is marked there.
internal struct HandSpot
{
    public bool Is;         // there is a place for it
    public int X, Y, W, H;
    public bool Round;
}
