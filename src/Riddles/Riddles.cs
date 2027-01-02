using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// Runs the riddle of the floor he is on (Storey.Puzzle), and pays for it.
internal sealed class Riddles : Part
{
    private const string Is = "riddle.", Solved = Is + "solved";

    private readonly ConditionalWeakTable<Floor, Riddle> _all = new();
    private Riddle _now;
    private IDisposable _listening, _others;

    /// A riddle wants the A button for itself in this frame.
    public bool Asks;

    public static int SolvedIn(Climb climb) => climb.Notes.GetValueOrDefault(Solved);

    public Riddle Now => _now;

    public Riddle Of(Floor floor)
    {
        if (floor.Storey.Puzzle == Puzzle.None)
        {
            return null;
        }
        if (!_all.TryGetValue(floor, out var riddle))
        {
            _all.Add(floor, riddle = New(floor));
        }
        return riddle;
    }

    private static Riddle New(Floor floor)
    {
        Riddle riddle = floor.Storey.Puzzle switch
        {
            Puzzle.Plate => new PlateRiddle(),
            Puzzle.Choir => new ChoirRiddle(),
            Puzzle.Watch => new WatchRiddle(),
            Puzzle.Liars => new LiarsRiddle(),
            Puzzle.Scale => new ScaleRiddle(),
            Puzzle.Follow => new FollowRiddle(),
            Puzzle.Quiz => new QuizRiddle(),
            Puzzle.Bed => new BedRiddle(),
            Puzzle.Coop => new CoopRiddle(),
            Puzzle.Lights => new LightsRiddle(),
            Puzzle.Easy => new EasyRiddle(),
            _ => new DoNotRiddle(),
        };
        riddle.Floor = floor;
        riddle.Start();
        return riddle;
    }

    public override void Begin(bool resumed)
    {
        _all.Clear();
        _now = null;
        Asks = false;
        _listening = Game.Events.Input.Read.Subscribe(Keep);
        _others = Game.Events.Input.ReadOther.Subscribe(Keep);

        void Keep(InputArgs input)
        {
            if (Asks && Tower.Playing)
            {
                input.Held &= ~Buttons.A;
            }
        }
    }

    public override void End()
    {
        _listening?.Dispose();
        _others?.Dispose();
        _listening = _others = null;
        _all.Clear();
        _now = null;
        Asks = false;
        _party.Clear();
    }

    public override void Drawn(Floor floor)
    {
        _now = null;
        _party.Clear();
        Asks = false;
        if (floor.Storey.Puzzle == Puzzle.None)
        {
            return;
        }
        _all.Remove(floor);   // (every visit from its beginning)
        _now = Of(floor);
        foreach (var (x, y, w, h) in Puzzles.Stands(floor.Storey.Puzzle))
        {
            for (int k = 0; k < w * h; k++)
            {
                floor.Tile((y + k / w) * 64 + x + k % w, TileBehavior.Solid);
            }
        }
        if (floor.Record.Notes.ContainsKey(Is + "done"))
        {
            (_now.Won, _now.Done) = (10000, _now.Count);
        }
        Count(floor);
    }

    private void Count(Floor floor)
    {
        floor.Plan.Count = Math.Max(1, _now.Count);
        floor.Plan.Done = _now.Won > 0 ? floor.Plan.Count : Math.Min(_now.Done, floor.Plan.Count - 1);
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_now?.Floor == floor && _now.Won == 0 && floor.Record.Notes.TryAdd(Is + "told", 1))
        {
            Tower.Announce(_now.Hello);
        }
    }

    public override void Leave(Floor floor, Way way) => Asks = false;

    public override void Frame(Floor floor)
    {
        Asks = false;
        if (_now?.Floor != floor)
        {
            return;
        }
        bool was = _now.Won > 0;
        _now.Frame();
        if (_now.Won == 0 && _now.Done >= _now.Count && !_now.IsThrown)
        {
            _now.Won = 1;
        }
        Count(floor);
        if (!was && _now.Won > 0)
        {
            Pay(floor);
        }
    }

    /// With the backstage pass: it counts as solved, but not as his first try.
    public void Skip(Floor floor)
    {
        if (_now?.Floor == floor && _now.Won == 0)
        {
            _now.Slips++;
            (_now.Won, _now.Done) = (1, _now.Count);
            Count(floor);
            Pay(floor);
        }
    }

    // ---- what he gets for it

    private void Pay(Floor floor)
    {
        var notes = floor.Record.Notes;
        if (!notes.TryAdd(Is + "done", 1))
        {
            return;
        }
        Tower.Climb.Notes[Solved] = SolvedIn(Tower.Climb) + 1;
        bool clean = _now.Slips == 0;
        int rupees = 10 + 2 * floor.Block + (clean ? 10 : 0) + _now.Extra;
        Game.Link.Rupees += rupees;
        Crew.Each(static link => link.Health = Math.Min(link.MaxHealth, link.Health + 8));
        // (as much as the foes who are not here would have been worth)
        Tower.Part<Levels>().Gain(90 + 4 * floor.Block, Game.Link.X + 8, Game.Link.Y - 20);
        Tower.Part<Numbers>().Show((clean ? "FIRST TRY! +" : "+") + rupees, clean ? Numbers.Gold : Numbers.White, Game.Link.X + 8, Game.Link.Y - 18);
        Game.Sound.PlayEffect(SoundEffect.RupeeCounter);
        Party(floor, _now is EasyRiddle ? 400 : 60);
        if (_now.Bravo is { } bravo)
        {
            Tower.Announce(bravo);
        }
        Tower.SaveSoon();
    }

    // ---- paper rain

    private struct Scrap { public float X, Y, High, Fall, Sway; public int Color, Wait; }

    private readonly List<Scrap> _party = new();
    private readonly Dice _dice = new();

    public void Party(Floor floor, int many)
    {
        for (int k = 0; k < many; k++)
        {
            _party.Add(new Scrap
            {
                X = 80 + _dice.Next(352), Y = 130 + _dice.Next(250), High = 90 + _dice.Next(80), Fall = .7f + _dice.NextSingle() * .7f,
                Sway = _dice.NextSingle() * 6, Color = _dice.Next(5), Wait = many > 100 ? _dice.Next(420) : _dice.Next(40),
            });
        }
    }

    private static readonly Pic[] s_scraps = [.. new[] { 0xe84040, 0x48a0f8, 0x58c850, 0xf8d840, 0xf080d0 }.Select(c => RiddleArt.Plain(3, 2, c))];

    private void Paper(Floor floor)
    {
        for (int k = _party.Count - 1; k >= 0; k--)
        {
            var s = _party[k];
            if (s.Wait > 0)
            {
                s.Wait--;
            }
            else if (s.High > -50)
            {
                s.High -= s.Fall;
                float x = s.X + 5 * MathF.Sin(s.Sway + s.High * .09f);
                if (s.High > 0 || (int)s.High % 4 != 0)
                {
                    Game.Graphics.DrawWorldInFront(s_scraps[s.Color].Image, 0, floor.ToWorldX((int)x), floor.ToWorldY((int)(s.Y - Math.Max(0, s.High))), 3);
                }
            }
            else
            {
                _party.RemoveAt(k);
                continue;
            }
            _party[k] = s;
        }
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
            if (f is >= 1 and <= 100 && Tower.Known(f) is { Storey.Puzzle: not Puzzle.None } floor && Of(floor) is { } riddle)
            {
                bool here = Tower.Here == floor;
                float deep = (Tower.Height - floor.Number) * Tower.View.Step;
                if (here || !(deep < 1 && (Tower.Here != null || Tower.Shown != floor && Tower.Trip is not { Way: Way.Stairs } || deep < -7)))
                {
                    riddle.Draw(here);
                }
                if (here)
                {
                    riddle.DrawWords();
                    Paper(floor);
                }
            }
        }
    }

    public void Put(Floor floor, Pic pic, float x, float y, float? foot)
    {
        if (Tower.Here == floor)
        {
            int wx = floor.ToWorldX((int)MathF.Floor(x)), wy = floor.ToWorldY((int)MathF.Floor(y));
            Game.Graphics.DrawWorldStanding(pic.Image, 0, wx, wy, foot is { } line ? floor.ToWorldY((int)line) : floor.ToWorldY(Puzzles.Top - 80));   // (flat: under everybody, one over the other as they come)
            return;
        }
        float deep = (Tower.Height - floor.Number) * Tower.View.Step;
        if (Tower.Here != null || deep < 32 || Tower.Known(floor.Number + 1) is not { } over || over.Storey.At((int)x + pic.W / 2 >> 3, (int)y + pic.H / 2 >> 3) is Storey.Pit or Storey.Air)
        {
            Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, x + floor.OffX, y + floor.OffY, deep, 1, 0, 0) { Behind = Tower.Here != null });
        }
    }
}
