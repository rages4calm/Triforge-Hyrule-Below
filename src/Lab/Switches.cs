using System.Diagnostics;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// All switches that act during a climb. Frames are the climb's own (Tower.Frame), places are room pixels.
internal sealed class Switches : Part
{
    public override bool OnStage => true;

    private readonly Stopwatch _watch = new();
    private readonly Dictionary<string, int> _kinds = new();
    private int _hits, _measured, _slow;
    private double _sum, _worst;
    private int _worstAt;
    private bool _ended;
    private string _last;

    public override void Begin(bool resumed)
    {
        // HB_OPENING=0: a climb on floor 0 begins there without the scene; 1: from the roof; 2: as if it was seen before
        Tower.Part<Opening>().IsShown = Lab.Number("OPENING", 0) > 0;
        Tower.Part<Opening>().FromTheRoof = Lab.Number("OPENING", 0) == 1;
        if (Lab.Number("OPENING", 0) == 2)
        {
            Tower.Context.Settings.Set("opening.seen", true);
        }
        if (Lab.Has("NOHUD"))
        {
            Tower.Part<Hud>().IsShown = false;
        }
        Tower.Part<Shadow>().From = Lab.Number("SHADOW", 52);
        Tower.Part<Shadow>().Behind = Lab.Number("BEHIND", 900);
        if (Lab.Has("THREADS"))
        {
            Tower.View.Threads = Lab.Number("THREADS", 4);
        }
        Game.Events.Frame.Starting.Subscribe(_ => _watch.Restart());
        Game.Events.Frame.Ended.Subscribe(_ => Measure());
    }

    public override void Plan(Floor floor)
    {
        // HB_FOES=4B,24: these kinds in turn, on every place the plan has for foes
        string[] kinds = Lab.Text("FOES").Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < floor.Plan.Places.Count && kinds.Length > 0; i++)
        {
            var (x, y) = floor.Plan.Places[i];
            floor.Plan.Foes.Add(new PlannedFoe { Kind = Convert.ToInt32(kinds[(floor.Number + i) % kinds.Length], 16), X = x, Y = y });
        }
    }

    public override void Define(Floor floor, RoomDefinition room)
    {
        // HB_BOSS=54:29:51: a sprite of the room itself (16-pixel steps), with the pictures of the room HB_BOSSROOM
        if (!Lab.Has("BOSS") || floor.Storey.Name is not ("arena" or "roof"))
        {
            return;
        }
        room.SpriteGraphics = Game.World.Rooms[(RoomId)Lab.Number("BOSSROOM", 7)].Definition.SpriteGraphics;
        foreach (string boss in Lab.Text("BOSS").Split(','))
        {
            var w = boss.Split(':');
            room.Sprites.Insert(0, new RoomSprite((SpriteId)Convert.ToInt32(w[0], 16), int.Parse(w[1]), int.Parse(w[2]), subtype: w.Length > 3 ? int.Parse(w[3]) : 0));
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        string kind = floor.Storey.Name;
        _kinds[kind] = _kinds.GetValueOrDefault(kind) + 1;
        if (Lab.Has("TELL"))
        {
            var (x, y) = floor.LinkAt;
            Tower.Say($"frame {Tower.Frame}: floor {floor.Number} ({kind}) by {way} at {x},{y}");
        }
        if (floor.Number >= Lab.Number("TOP", 1000))
        {
            Report("TOP");
        }
    }

    public override void Always()
    {
        int n = Tower.Frame;
        foreach (var hold in Lab.List("HOLD"))   // from:to:buttons
        {
            if (n >= hold[0] && n < hold[1])
            {
                Robot.Keys = hold[2];
            }
            else if (n == hold[1])
            {
                Robot.Keys = 0;
            }
        }
        Sky(n);
        if (Lab.Text("TELL") == "2")
        {
            var m = Game.Memory;
            string now = $"module {m.main_module_index} {m.submodule_index}/{m.subsubmodule_index}";
            if (now != _last || n % 60 == 0)
            {
                Tower.Say($"  {n}: {now} height {Tower.Height:F2} state {m.link_player_handler_state}");
            }
            _last = now;
        }
        if (n % 5000 == 0 || n == Lab.Number("REPORT", -1))
        {
            Report("REPORT");
        }
        if (n == Lab.Number("END", -1) && !_ended)
        {
            _ended = true;
            Report("BEFORE THE END");
            Game.Events.Frame.Ended.Subscribe(_ => AfterTheEnd());
            Tower.End();
        }
    }

    // HB_SKY=frame:hour:weather:snow:season,... for the world's own clock and weather; HB_LIGHT=frame:night:dusk:dark,... (0-100) by hand
    private void Sky(int n)
    {
        foreach (var sky in Lab.List("SKY"))
        {
            if (sky[0] != n && !(sky[0] == 0 && n == 1))
            {
                continue;
            }
            Game.Time.Minutes = Math.Floor(Game.Time.Minutes / 1440) * 1440 + sky[1] * 60;
            Game.Weather.Kind = sky[2] switch { 1 => WeatherKind.Cloudy, 2 => WeatherKind.Rain, 3 => WeatherKind.Storm, 4 => WeatherKind.Snow, 5 => WeatherKind.Fog, 6 => WeatherKind.Blizzard, _ => WeatherKind.Clear };
            Game.Weather.SnowCover = sky[3] / 100.0;
            Game.Time.HeldSeason = (Season)sky[4];
        }
        var light = Lab.List("LIGHT").LastOrDefault(l => l[0] <= n);
        if (light != null)
        {
            Tower.Part<Outside>().Instead = (light[1] / 100f, light[2] / 100f, light[3] / 100f);
            Tower.View.Drift = Tower.View.Time * 14;   // (the same clouds in every run)
        }
    }

    public override void Frame(Floor floor)
    {
        int n = Tower.Frame;
        foreach (var jump in Lab.List("JUMP"))   // frame:floor or frame:floor:-1 (the best view) or frame:floor:x:y
        {
            if (jump[0] != n)
            {
                continue;
            }
            var to = Tower[jump[1]];
            var (x, y) = jump.Length > 3 ? (jump[2], jump[3]) : jump.Length > 2 ? Paths.BestSpot(to) : to.Entry;
            Tower.Say($"frame {n}: jump to floor {to.Number} ({to.Storey.Name}, look {to.Storey.Look}) at {x},{y}");
            Tower.Go(to.Number, x, y);
            return;
        }
        foreach (var ride in Lab.List("RIDE"))   // frame:floor:frames:how (0 straight, 1 along the wall, 2 unseen like the lift)
        {
            if (ride[0] == n)
            {
                int how = ride.Length > 3 ? ride[3] : 0;
                var journey = new Journey(ride[1], how == 2 ? Way.Lift : how == 1 ? Way.Dive : Way.Loss)
                {
                    Frames = ride.Length > 2 ? ride[2] : 0, Beside = how == 1, Tumble = how != 2, AllFloors = how == 1,
                    SlowStart = how == 1 ? .22f : .34f, SlowEnd = how == 1 ? .16f : .20f,
                    Done = () => Tower.Say($"frame {Tower.Frame}: there"),
                };
                Tower.Say($"frame {n}: ride from {floor.Number} to {ride[1]}: {Tower.Ride(journey)}; built {Tower.Builder.Progress:P0}");
            }
        }
        if (n == Lab.Number("WANTALL", -1))
        {
            Tower.Builder.WantAll();
        }
        if (n == Lab.Number("LOSE", -1))
        {
            Tower.Part<Losing>().Lose();
        }
        foreach (var square in Lab.List("BREAK"))   // frame:x:y
        {
            if (square[0] == n)
            {
                floor.Break(square[1], square[2]);
            }
        }
        foreach (var square in Lab.List("RISE"))
        {
            if (square[0] == n)
            {
                floor.Rise(square[1], square[2]);
            }
        }
        foreach (var bloom in Lab.List("BLOOM"))   // frame:x:y
        {
            if (bloom[0] == n)
            {
                floor.Grow(bloom[1], bloom[2]);
            }
        }
        foreach (var star in Lab.List("STAR"))
        {
            if (star[0] == n)
            {
                Tower.Part<Tour>().Swap(floor);
            }
        }
        foreach (var bell in Lab.List("CLOUD"))   // frame:frames
        {
            if (bell[0] == n)
            {
                Tower.Part<Tour>().Ring(bell[1]);
            }
        }
        foreach (string foe in Lab.Text("SPAWN").Split(',', StringSplitOptions.RemoveEmptyEntries))   // frame:kind:x:y
        {
            var w = foe.Split(':');
            if (int.Parse(w[0]) == n)
            {
                Game.Enemies[(EnemyId)Convert.ToInt32(w[1], 16)].Spawn(floor.ToWorldX(int.Parse(w[2])), floor.ToWorldY(int.Parse(w[3])));
            }
        }
        if (n == Lab.Number("CARDS", -1))
        {
            Tower.Part<Gifts>().Offer(
            [
                new("spin", "WIDE CUT", ["EVERY THIRD", "CUT GOES", "ALL ROUND"], "spin"),
                new("dash", "DASH", ["RUN STRAIGHT", "THROUGH", "YOUR FOES"], "dash"),
                new("twin", "DOUBLE", ["YOUR SHADOW", "COPIES EVERY", "CUT"], "cut", Double: true),
            ], card => Tower.Say($"frame {Tower.Frame}: taken: {card.Title}"));
        }
        if (Lab.Number("HEARTS", -1) is >= 0 and var hearts && n % 30 == 1)
        {
            Game.Memory.link_health_current = (byte)Math.Min(Game.Memory.link_health_capacity, hearts * 8);
        }
        Hits(n);
    }

    // HB_HIT=frame:every: a blow of the script on the boss, or else on the nearest foe
    private void Hits(int n)
    {
        var hit = Lab.List("HIT").FirstOrDefault();
        if (hit == null || n < hit[0] || (n - hit[0]) % hit[1] != 0)
        {
            return;
        }
        var foe = Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Kind is ActorKind.Boss or ActorKind.Enemy).OrderBy(s => s.Kind == ActorKind.Boss ? 0 : 1).FirstOrDefault();
        if (foe != null)
        {
            foe.PendingDamage = Lab.Number("HARD", 4);   // (as a sword's blow: it goes through all hooks)
            foe.HitFlash = 25;
            _hits++;
        }
    }

    // ---- how long our part of a frame takes

    private double _part;

    private void Measure()
    {
        if (!Tower.Climbing)
        {
            return;
        }
        double ms = _watch.Elapsed.TotalMilliseconds;
        _measured++;
        _sum += ms;
        _part += ms;
        if (Lab.Has("MEAN") && Tower.Frame % 120 == 0)
        {
            Tower.Say($"MEAN {Tower.Frame}: {_part / 120:F1} ms a frame{(Tower.Riding ? $", riding at {Tower.Height:F1}" : "")}");
            _part = 0;
        }
        if (Tower.Frame > 90 && ms > 30)
        {
            var pauses = GC.GetGCMemoryInfo(GCKind.Any).PauseDurations;
            Tower.Say($"SLOW frame {Tower.Frame}: {ms:F0} ms; the last writing {Tower.WriteMs:F1}, the last clean-up of memory {(pauses.Length > 0 ? pauses[0].TotalMilliseconds : 0):F1}, all of them {GC.GetTotalPauseDuration().TotalMilliseconds:F0} in {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
        }
        if (Tower.Frame > 90 && ms > _worst)
        {
            _worst = ms;
            _worstAt = Tower.Frame;
        }
        if (Tower.Frame > 90 && ms > 16)
        {
            _slow++;
        }
    }

    private void Report(string what)
    {
        var builder = Tower.Builder;
        Tower.Say($"{what}: frame {Tower.Frame}, floor {Tower.FloorShown}, highest {Tower.Climb.Highest}; a frame takes {_sum / Math.Max(1, _measured):F2} ms, worst {_worst:F1} (frame {_worstAt}), over 16 ms: {_slow}; floors built {builder.Count}, at once {builder.AtOnce}, builder's worst frame {builder.WorstMs:F1} ms ({string.Join(", ", builder.Worst.Select(w => $"{w.Key} {w.Value:F1}"))}); falls {Tower.Climb.Falls}, foes {Tower.Climb.Foes}, hits {_hits}; part failures {Parts.Failures}; {string.Join(", ", _kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"))}");
    }

    private int _after;

    private void AfterTheEnd()
    {
        if (++_after == 2)
        {
            Before.Compare();
            Robot.Finished = true;
        }
    }
}
