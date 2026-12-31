using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// Nobody hears the lab, so it is written down. HB_EAR=1: every sound effect of the game that is really played, with its frame;
/// a swing of the sword that meets a boss, and what was heard within a third of a second after it.
internal sealed class Ear : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new Ear());
#pragma warning restore CA2255

    private readonly List<(int At, SoundEffect What)> _heard = new();
    private readonly SortedDictionary<string, int> _after = new();
    private bool _listens, _swings;
    private int _swung = -1000, _wounds, _cuts;
    private bool _open;

    public override void Begin(bool resumed)
    {
        if (Lab.Has("EAR") && !_listens)
        {
            _listens = true;
            Game.Events.Sound.EffectPlaying.Subscribe(e =>
            {
                _heard.Add((Tower.Frame, e.Effect));
                if (Lab.Text("EAR") == "2")
                {
                    Tower.Say($"EAR {Tower.Frame}: {e.Effect}");
                }
            });
        }
    }

    public override void Frame(Floor floor)
    {
        if (!Lab.Has("EAR") || Tower.Part<HyruleBelow.Boss>().Fight is not { } fight || Game.Actors.Sprites.FirstOrDefault(s => s.Exists && fight.IsHis(s)) is not { } him)
        {
            return;
        }
        if (Tower.Frame == _swung + 20)
        {
            string what = string.Join("+", _heard.Where(h => h.At >= _swung - 1 && h.At <= _swung + 20 && (int)h.What is not (>= 0x101 and <= 0x104)).Select(h => h.What.ToString()).Distinct().Order());
            string how = floor.Record.Wounds > _wounds ? "COUNTED" : _open ? "open, not counted" : "shut";
            _after[$"{how}: {what}"] = _after.GetValueOrDefault($"{how}: {what}") + 1;
            _heard.RemoveAll(h => h.At < _swung);
        }
        if (Lab.List("LOOK") is [[var from, var to], ..] && Tower.Frame >= from && Tower.Frame < to && Tower.Frame % 4 == 0)   // HB_LOOK=from:to: how it stands between them
        {
            var box = him.HitBox;
            Tower.Say($"LOOK {Tower.Frame}: Link {floor.LinkAt} {Game.Link.Facing} sword {Game.Link.SwordFrames} state {Game.Link.State}, his box {box.X - floor.ToWorldX(0)},{box.Y - floor.ToWorldY(0)} {box.Width}x{box.Height}, untouchable {him.Untouchable}, pending {him.PendingDamage}, health {him.Health}, wounds {floor.Record.Wounds}, {(fight as IWished)?.Now}, keys {Robot.Keys}, show {(fight as OwnFight)?.ShowIsOn}");
        }
        bool swings = Game.Link.SwordFrames is > 0 and < 9;
        if (swings && !_swings && Tower.Frame > _swung + 20 && FightTools.IsCut(floor, him.X + 8 - floor.ToWorldX(0), him.Y - floor.ToWorldY(0), 54, 40))
        {
            (_swung, _wounds, _open) = (Tower.Frame, floor.Record.Wounds, fight.Target(floor) != null);
            _cuts++;
            if (Lab.Text("EAR") == "3")
            {
                var box = him.HitBox;
                Tower.Say($"SWING {Tower.Frame}: Link {floor.LinkAt} {Game.Link.Facing}, his box {box.X - floor.ToWorldX(0)},{box.Y - floor.ToWorldY(0)} {box.Width}x{box.Height}, untouchable {him.Untouchable}, wounds {_wounds}, {(fight as IWished)?.Now}");
            }
        }
        _swings = swings;
        if (Tower.Frame % 3000 == 0 || floor.Record.Open)
        {
            Tower.Say($"EAR after {_cuts} swings at him: {string.Join("; ", _after.Select(a => $"{a.Value} x {a.Key}"))}");
        }
    }
}
