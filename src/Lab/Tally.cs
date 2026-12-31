using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_TALLY=1: one fight with a boss or a captain, counted: won or lost, after how many seconds, with how many hearts, and what
/// took them. The run ends there. HB_TALLY=2: only counted, the run goes on. HB_MOST=frames: then nobody has won (18000).
/// HB_THROUGH=1: once he is up from a loss he stands before the same boss again (else he would have to climb there).
internal sealed class Tally : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new Tally());
#pragma warning restore CA2255

    private readonly SortedDictionary<string, int> _hurt = new();
    private int _floor, _start, _losses, _falls, _blows, _up;
    private bool _done;

    public override void Arrive(Floor floor, Way way)
    {
        if (!Lab.Has("TALLY"))
        {
            return;
        }
        if (_floor == 0 && floor.Kind is FloorKind.Boss or FloorKind.Captain || _floor == 0 && floor.Number == 100)
        {
            (_floor, _start) = (floor.Number, Tower.Frame);
        }
        if (_floor == floor.Number && (_start == Tower.Frame || _done))
        {
            (_start, _losses, _falls, _blows, _done) = (Tower.Frame, Tower.Climb.Losses, Tower.Climb.Falls, floor.Record.Wounds, false);
            _hurt.Clear();
        }
        _up = Tower.Frame;
    }

    public override void Hurt(DamageArgs blow)
    {
        if (_floor > 0 && !_done)
        {
            string who = $"{Tower.Part<Boss>().Bar?.Name ?? blow.Attacker?.Name ?? "he"} {blow.Amount / 8f}";
            _hurt[who] = _hurt.GetValueOrDefault(who) + 1;
            Tower.Say($"STRUCK {Tower.Frame}: {who} by {blow.Attacker?.Name ?? "a shot"}, wounds {Tower.Here?.Record.Wounds}, he stands at {Tower.Here?.LinkAt}");
        }
    }

    public override void Always()
    {
        if (_floor == 0 || !Lab.Has("TALLY") || Tower.Climb is not { } climb)
        {
            return;
        }
        if (_done)
        {
            // (HB_THROUGH: back to him, once the papers are read)
            if (Lab.Has("THROUGH") && Tower.Playing && Tower.Here is { } here && here.Number != _floor && Tower.Frame - _up == Lab.Number("THROUGH", 1) * 60)
            {
                Tower.Go(_floor, Tower[_floor].Entry.X, Tower[_floor].Entry.Y);
            }
            return;
        }
        var record = climb.Of(_floor);
        string how = climb.Losses > _losses ? "LOST" : record.Open || _floor == 100 && record.Wounds >= LastFight.All ? "WON" : Tower.Frame - _start > Lab.Number("MOST", 18000) ? "NEITHER" : null;
        if (how == null)
        {
            return;
        }
        _done = true;
        Tower.Say($"TALLY floor {_floor}: {how} after {(Tower.Frame - _start) / 60} s, hearts {(how == "LOST" ? 0 : Game.Memory.link_health_current / 8f)} of {Game.Memory.link_health_capacity / 8}, blows {_blows} to {record.Wounds}, falls {climb.Falls - _falls}, struck {_hurt.Values.Sum()} times: {string.Join(", ", _hurt.Select(h => $"{h.Key} x{h.Value}"))}");
        Robot.Finished = Lab.Text("TALLY") == "1";
    }
}
