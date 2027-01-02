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
    protected int Cx, Cy;       // the middle of his feet (several players: of the one it is about, see Attend)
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

    /// With several players: who a frame is about. Who stands nearest to the middle of the room, if a riddle knows nobody better.
    protected virtual LinkPlayer Attend() => Crew.Nearest(Floor.ToWorldX(256), Floor.ToWorldY(270));

    public void Frame()
    {
        if (Crew.IsMany)
        {
            FrameOfMany();
        }
        else
        {
            Body();
        }
    }

    private void FrameOfMany() => Crew.As(Attend(), Body);

    // the middle of the feet of the one Game.Link is now
    private void Feet()
    {
        var (lx, ly) = Floor.LinkAt;
        (Cx, Cy) = (lx + 8, ly + 16);
    }

    /// With several players: Cx, Cy are those of whoever stands nearest to this place from here on (Game.Link stays who he is).
    protected LinkPlayer Near(float x, float y)
    {
        if (!Crew.IsMany)
        {
            return Game.Players.Current;
        }
        var one = Crew.Nearest(Floor.ToWorldX((int)x), Floor.ToWorldY((int)y));
        (Cx, Cy) = (one.X - Floor.ToWorldX(0) + 8, one.Y - Floor.ToWorldY(0) + 16);
        return one;
    }

    /// For each of them: Game.Link, Cx and Cy are his, and Crew.Now his place in an array.
    protected void Everybody(Action what)
    {
        if (!Crew.IsMany)
        {
            what();
            return;
        }
        var was = (Cx, Cy);
        Crew.Each(_ =>
        {
            Feet();
            what();
        });
        (Cx, Cy) = was;
    }

    private void Body()
    {
        Age++;
        Feet();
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
        else if (!IsThrown)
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

    /// The same of anybody.
    protected bool AnyIn(float x, float y, float w, float h)
    {
        return Crew.IsMany ? AnyOfManyIn(x, y, w, h) : In(x, y, w, h);
    }

    private bool AnyOfManyIn(float x, float y, float w, float h)
    {
        bool any = false;
        Everybody(() => any |= In(x, y, w, h));
        return any;
    }

    private readonly int[] _stood = [-1, -1, -1, -1];   // the slab each of them stood on

    /// On which of the slabs he stands, -1: on none. now: the one he was on; he has left it only when he is clearly off it,
    /// so that a foot on the edge is not a second step.
    /// With several players: the one somebody has just stepped on, else the one it was as long as anybody stands there.
    protected int Under(int now, int count, Func<int, (float X, float Y)> middle, int halfW, int halfH)
    {
        if (!Crew.IsMany)
        {
            return UnderHim(now, count, middle, halfW, halfH);
        }
        int stepped = -1;
        Everybody(() =>
        {
            ref int stood = ref _stood[Crew.Now];
            int at = UnderHim(stood, count, middle, halfW, halfH);
            if (at < 0 || at == stood)
            {
                stood = at;
            }
            else if (stepped < 0)   // (one after the other: two in the same frame would be one step too few)
            {
                stepped = Array.Exists(_stood, k => k == at) ? -1 : at;
                stood = at;
            }
        });
        for (int k = 0; k < Crew.Most; k++)
        {
            _stood[k] = k < Crew.Count && Crew.Stands(Crew.All[k]) ? _stood[k] : -1;
        }
        return stepped >= 0 ? stepped : Array.Exists(_stood, k => k == now) ? now : -1;
    }

    private int UnderHim(int now, int count, Func<int, (float X, float Y)> middle, int halfW, int halfH)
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

    private struct Flight { public int Age; public float FromX, FromY, ToX, ToY; }

    private readonly Flight[] _toss = new Flight[Crew.Most];
    private const int TossTime = 34;

    /// Thrown back, unharmed. x, y: the middle of his feet there.
    protected void Throw(float x, float y)
    {
        _toss[Crew.Now] = new Flight { Age = 1, FromX = Cx, FromY = Cy, ToX = x, ToY = y };
        Game.Sound.PlayEffect(SoundEffect.PoofIn);
    }

    public bool IsThrown => _toss[0].Age > 0 || _toss[1].Age > 0 || _toss[2].Age > 0 || _toss[3].Age > 0;

    private void Toss()
    {
        if (!IsThrown)
        {
            return;
        }
        for (int k = 1; k < Crew.Most; k++)
        {
            if (k >= Crew.Count || !Crew.Stands(Crew.All[k]))
            {
                _toss[k].Age = 0;
            }
        }
        Everybody(TossHim);
    }

    private void TossHim()
    {
        ref var toss = ref _toss[Crew.Now];
        if (toss.Age == 0)
        {
            return;
        }
        float part = Math.Min(1, toss.Age / (float)TossTime);
        Game.Link.X = Floor.ToWorldX((int)(toss.FromX + (toss.ToX - toss.FromX) * part) - 8);
        Game.Link.Y = Floor.ToWorldY((int)(toss.FromY + (toss.ToY - toss.FromY) * part) - 16);
        Game.Link.Z = (int)(38 * MathF.Sin(part * MathF.PI));
        if (++toss.Age > TossTime)
        {
            toss.Age = 0;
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

    /// For whoever the computer plays (and for the robot of the tests): the next keys. walk: the keys on the way to a place (feet's middle), around all that "not" says.
    public abstract int Play(Func<float, float, Func<int, int, bool>, int> walk);
}
