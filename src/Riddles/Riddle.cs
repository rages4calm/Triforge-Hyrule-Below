using Triforge.Api;

namespace HyruleBelow;

/// One riddle on one floor. It keeps its state in its own fields (they go into a replay's snapshot by themselves), takes what
/// is the same for every visit from Floor.Random, and rolls while he plays with Dice. Places are room pixels.
internal abstract class Riddle
{
    public Floor Floor;
    public int Age;             // frames of this visit
    public int Count = 1, Done; // how far it is: the sign beside the stairs shows it
    public int Slips;           // what went wrong so far
    public int Won;             // frames since it was solved; 0: not yet

    protected readonly Dice Dice = new();
    protected int Cx, Cy;       // the middle of his feet
    protected int Hard => Floor.Storey.Hard;
    protected Tower Tower => Tower.Now;

    /// What the lift says when he comes in, and when he has been here for a while.
    public abstract string Hello { get; }
    public abstract string Help { get; }

    /// The better hint, for who has tried for three minutes: it may give away a piece of the answer.
    public abstract string More { get; }

    /// Before the first frame of a visit.
    public virtual void Start()
    {
    }

    /// The first frame of a visit, solved or not: what stands in the way.
    protected virtual void Ready()
    {
    }

    /// Every frame, until it is solved.
    protected abstract void Work();

    /// Every frame since then.
    protected virtual void After()
    {
    }

    /// here: he is on this floor. Else it is seen through a hole, or on his way.
    public abstract void Draw(bool here);

    /// Rupees on top of what every riddle pays.
    public virtual int Extra => 0;

    /// A small word when it is done; null: none.
    public virtual string Bravo => null;

    public void Frame()
    {
        Age++;
        var (lx, ly) = Floor.LinkAt;
        (Cx, Cy) = (lx + 8, ly + 16);
        if (Age == 1)
        {
            Ready();
        }
        Toss();
        if (Won > 0)
        {
            Won++;
            After();
        }
        else if (_toss == 0)
        {
            Work();
        }
        for (int k = _said.Count - 1; k >= 0; k--)
        {
            _said[k].Left--;
            if (_said[k].Left <= 0)
            {
                _said.RemoveAt(k);
            }
        }
    }

    protected bool In(float x, float y, float w, float h) => Cx >= x && Cx < x + w && Cy >= y && Cy < y + h;

    /// On which of the slabs he stands, -1: on none. now: the one he was on; he has left it only when he is clearly off it,
    /// so that a foot on the edge is not a second step.
    protected int Under(int now, int count, Func<int, (float X, float Y)> middle, int halfW, int halfH)
    {
        if (now >= 0 && Math.Abs(Cx - middle(now).X) < halfW + 4 && Math.Abs(Cy - middle(now).Y) < halfH + 4)
        {
            return now;
        }
        for (int k = 0; k < count; k++)
        {
            if (Math.Abs(Cx - middle(k).X) < halfW && Math.Abs(Cy - middle(k).Y) < halfH)
            {
                return k;
            }
        }
        return -1;
    }

    protected void Slip(string note = null)
    {
        Slips++;
        Game.Sound.PlayEffect(SoundEffect.Error);
        if (note != null)
        {
            Tower.Part<Numbers>().Show(note, Numbers.White, Game.Link.X + 8, Game.Link.Y - 14);
        }
    }

    // ---- who says something

    public sealed class Words
    {
        public string Text;
        public float X, Y;
        public int Left;
        public uint Color;
    }

    private readonly List<Words> _said = new();

    /// A bubble over a place. Who says something new there takes his old words back.
    protected void Say(string text, float x, float y, int frames = 110, uint color = 0)
    {
        _said.RemoveAll(w => Math.Abs(w.X - x) < 14 && Math.Abs(w.Y - y) < 22);
        _said.Add(new Words { Text = text, X = x, Y = y, Left = frames, Color = color == 0 ? Numbers.White : color });
    }

    protected bool IsSaid(string text) => _said.Exists(w => w.Text == text);

    public void DrawWords()
    {
        foreach (var w in _said)
        {
            var sign = GardenArt.Sign(w.Text, w.Color);
            Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(Floor.ToWorldX((int)w.X - sign.Width / 2), sign.Width), Floor.ToWorldY((int)w.Y - sign.Height), 3);
        }
    }

    // ---- he is put back to a place, in a high arc

    private int _toss;
    private float _fromX, _fromY, _toX, _toY;
    private const int TossTime = 34;

    /// Thrown back, unharmed. x, y: the middle of his feet there.
    protected void Throw(float x, float y)
    {
        (_fromX, _fromY, _toX, _toY, _toss) = (Cx, Cy, x, y, 1);
        Game.Sound.PlayEffect(SoundEffect.PoofIn);
    }

    public bool IsThrown => _toss > 0;

    private void Toss()
    {
        if (_toss == 0)
        {
            return;
        }
        float part = Math.Min(1, _toss / (float)TossTime);
        Game.Link.X = Floor.ToWorldX((int)(_fromX + (_toX - _fromX) * part) - 8);
        Game.Link.Y = Floor.ToWorldY((int)(_fromY + (_toY - _fromY) * part) - 16);
        Game.Link.Z = (int)(38 * MathF.Sin(part * MathF.PI));
        if (++_toss > TossTime)
        {
            _toss = 0;
            Game.Link.Z = 0;
            Game.Sound.PlayEffect(SoundEffect.Land);
        }
    }

    // ---- things in the way

    protected void Solid(int x, int y, int w, int h, bool on)
    {
        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                Floor.Tile((y + j) * 64 + x + i, on ? TileBehavior.Solid : null);
            }
        }
    }

    // ---- pictures

    /// A picture of ours in the room. foot: null when he walks over it, else the line it stands on.
    protected void Put(Pic pic, float x, float y, float? foot = null) => Tower.Part<Riddles>().Put(Floor, pic, x, y, foot);

    /// A picture with the middle of its foot there.
    protected void Stand(Pic pic, float x, float y, float high = 0) => Put(pic, x - RiddleArt.Middle(pic), y - pic.H - high, y);

#if LAB
    /// For the robot: the next keys. walk: the keys on the way to a place (feet's middle), around all that "not" says.
    public abstract int Play(Func<float, float, Func<int, int, bool>, int> walk);
#endif
}
