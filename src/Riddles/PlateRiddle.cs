using Triforge.Api;

namespace HyruleBelow;

/// A plate with legs. It does not want to be stepped on, and says so.
internal sealed class PlateRiddle : Riddle
{
    public sealed class Runner
    {
        public float X, Y, Fx, Fy, Tx, Ty;
        public int Tired, Rest, Hop, Talk;
        public bool Seen, Caught;
    }

    private static readonly string[] s_first = ["...", "Oh no.", "You didn't see legs."];
    private static readonly string[] s_flight = ["NOPE!", "Not today!", "Find another plate!", "I have a family!", "I just got polished!", "Help! Boots!", "Why me?!", "I'm on my break!", "La la la!", "Left! No, right!"];
    private static readonly string[] s_tired = ["Huff... huff...", "One... moment...", "Stitch! Stitch!"];
    private static readonly string[] s_caught = ["Fine. FINE.", "Worth it.", "Tell the lamp I loved her."];

    private const int HopTime = 26;
    private readonly List<Runner> _all = new();
    private int _last = -1;

    public override string Hello => Hard == 0 ? "One plate. Just step on it. What could go wrong." : Hard == 1 ? "The plate again. It has been training." : "They have organised.";
    public override string Help => "It runs, but it is not fit. Keep after it until it puffs.";
    public override string More => "It always runs straight away from you. Drive it into a corner. When it puffs, step on it.";
    public override string Bravo => Hard == 0 ? "We are sorry. The new plates are a bit shy." : null;

    public override void Start()
    {
        int many = Hard switch { 0 or 1 => 1, 2 => 2, _ => 3 };
        for (int k = 0; k < many; k++)
        {
            _all.Add(new Runner { X = 256 + (k - (many - 1) / 2f) * 60, Y = 290 });
        }
        Count = many;
    }

    protected override void Work()
    {
#if LAB
        if (Lab.Lab.Has("TELLRIDDLE") && Age % 60 == 0)
        {
            Tower.Say($"plate link {Cx},{Cy}: " + string.Join(" ", _all.Select(p => $"{p.X:F0},{p.Y:F0} tired {p.Tired} rest {p.Rest} hop {p.Hop}")));
        }
#endif
        foreach (var one in _all)
        {
            if (!one.Caught)
            {
                Run(one);
            }
        }
        Done = _all.Count(p => p.Caught);
    }

    private void Run(Runner p)
    {
        Near(p.X, p.Y);
        float dx = p.X - Cx, dy = p.Y - Cy, far = MathF.Sqrt(dx * dx + dy * dy);
        if (p.Hop > 0)
        {
            p.Hop++;
            float part = Math.Min(1, p.Hop / (float)HopTime);
            (p.X, p.Y) = (p.Fx + (p.Tx - p.Fx) * part, p.Fy + (p.Ty - p.Fy) * part);
            if (p.Hop > HopTime)
            {
                p.Hop = 0;
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
            return;
        }
        if (far < 11)
        {
            p.Caught = true;
            Game.Sound.PlayEffect(SoundEffect.HammerPeg);
            Say(s_caught[Math.Min(s_caught.Length - 1, _all.Count(q => q.Caught) - 1)], p.X, p.Y - 14, 150);
            return;
        }
        if (p.Rest > 0)
        {
            p.Rest--;
            if (p.Rest == 0)
            {
                p.Tired = 150;
            }
            return;
        }
        if (far > (p.Seen ? 66 : 40))
        {
            p.Tired = Math.Max(0, p.Tired - (Age % 5 == 0 ? 1 : 0));
            return;
        }
        if (!p.Seen)
        {
            p.Seen = true;
            p.Talk = 60;
            Say(Dice.Next(3) is var n && Hard == 0 ? s_first[n] : "RUN!", p.X, p.Y - 14, 50);
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
            Jump(p, dx, dy);
            return;
        }
        p.Tired++;
        if (p.Tired > 300 + 40 * Hard)
        {
            p.Rest = 170;
            Say(s_tired[Dice.Next(s_tired.Length)], p.X, p.Y - 14, 150);
            return;
        }
        if (--p.Talk <= 0)
        {
            int n = Dice.Next(s_flight.Length);
            _last = n == _last ? (n + 1) % s_flight.Length : n;
            Say(s_flight[_last], p.X, p.Y - 14, 60);
            p.Talk = 110 + Dice.Next(60);
        }
        float speed = 2.1f - .9f * p.Tired / (300 + 40 * Hard), vx = dx / far, vy = dy / far;
        // along the edge where he drives it against it
        if (!Free(p.X + vx * 6, p.Y))
        {
            (vx, vy) = (0, vy >= 0 == p.Y < 350 ? Math.Sign(vy == 0 ? 1 : vy) : Math.Sign(vy == 0 ? 1 : vy));
        }
        if (!Free(p.X, p.Y + vy * 6))
        {
            (vx, vy) = (Math.Sign(vx == 0 ? Cx < p.X ? 1 : -1 : vx), 0);
        }
        if (!Free(p.X + vx * speed, p.Y + vy * speed))
        {
            // in a corner: over his head
            Jump(p, -dx, -dy);
            Say("OVER YOU!", p.X, p.Y - 14, 40);
            p.Tired += 50;
            Game.Sound.PlayEffect(SoundEffect.Boomerang);
            return;
        }
        (p.X, p.Y) = (p.X + vx * speed, p.Y + vy * speed);
        if (Age % 9 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
        }
    }

    private static bool Free(float x, float y) => x is > Puzzles.Left + 10 and < Puzzles.Left + Puzzles.Size - 10 && y is > Puzzles.Top + 10 and < Puzzles.Top + Puzzles.Size - 10;

    private static void Jump(Runner p, float dx, float dy)
    {
        float far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        (p.Fx, p.Fy, p.Hop) = (p.X, p.Y, 1);
        p.Tx = Math.Clamp(p.X + dx / far * 76, Puzzles.Left + 14, Puzzles.Left + Puzzles.Size - 14);
        p.Ty = Math.Clamp(p.Y + dy / far * 76, Puzzles.Top + 14, Puzzles.Top + Puzzles.Size - 14);
    }

    public override void Draw(bool here)
    {
        foreach (var p in _all)
        {
            bool caught = p.Caught || Won > 0, up = !caught && here && p.Seen;
            float high = p.Hop > 0 ? 24 * MathF.Sin(p.Hop / (float)HopTime * MathF.PI) : up ? 5 : 0;
            int mood = caught ? 4 : p.Rest > 0 ? 3 : p.Hop > 0 || up && MathF.Abs(p.X - Cx) + MathF.Abs(p.Y - Cy) < 90 ? 2 : up ? 1 : 0;
            if (up)
            {
                Put(RiddleArt.Shadow, p.X - 7, p.Y - 1);
                int beat = p.Rest > 0 ? 0 : Age / 4 % 2;
                Put(RiddleArt.Legs[beat], p.X - 6, p.Y - high + 2, p.Y + 4);
            }
            Put(RiddleArt.Runner[mood], p.X - 9, p.Y - 7 - high + (p.Rest > 0 ? Age / 12 % 2 : 0), up ? p.Y + 4 : null);
        }
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        var p = _all.Where(q => !q.Caught).MinBy(q => MathF.Abs(q.X - Cx) + MathF.Abs(q.Y - Cy));
        return p == null ? 0 : walk(p.X, p.Y, null);
    }
#endif
}
