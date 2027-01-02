using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// A landlord's days (HB_MODE=7 HB_FLOOR=0): HB_HOUSE=n plays n days: it opens the doors by the desk, looks on, and reads the evening.
/// HB_HOUSEWAIT=n: the first morning is so much longer (HB_KEYS for the building page). HB_HOUSEEVENT=n, HB_HOUSEANSWER=0/1: what that day brings (Happening) and what he says to it. HB_HOUSEFLOORS=n: it has so many floors, those of HB_HOUSEOF=small/every/cruel again and again (every:5: from the one five further on). HB_HOUSEFAR=y: the lawn from far away, in the morning. HB_HOUSETELL=n: who is where, every n frames. HB_HOUSEHAND=n: every n frames his hand does the next act beside the first guest. HB_HOUSEHEARTS=n, HB_HOUSEPURSE=n: so much each guest comes with. HB_HOUSEFAINT=frame,...: then the hearts of all who are in are gone. HB_HOUSEKEEPS=n: it keeps these stars by day, whatever they write. HB_HOUSESTARS, HB_HOUSEROOM (floors the town allows), HB_HOUSEDAY, HB_HOUSETILL: how the house stands at first;
/// with HB_BUILT it has those floors. HB_HOUSEKEYS=frame:buttons,...: what the landlord presses (each for 4 frames).
internal sealed class HouseTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new HouseTest());
#pragma warning restore CA2255

    private int _evenings, _wait, _opened;
    private bool _grown, _began;
    private Landlord.Phase _was;

    public override void Begin(bool resumed)
    {
        if (!Lab.Has("HOUSE") || Tower.Climb.House is not { } house || _began)
        {
            return;   // (loaded again: as it was written)
        }
        _began = true;
        house.Said = Lab.Number("HOUSESTARS", house.Said);
        house.Day = Lab.Number("HOUSEDAY", house.Day);
        house.Till = Lab.Number("HOUSETILL", house.Till);
        house.Today = (Happening)Lab.Number("HOUSEEVENT", (int)house.Today);
        house.Answer = Lab.Number("HOUSEANSWER", 0);
        house.Room = Lab.Number("HOUSEROOM", house.Room);
        house.Reviews = house.Day > 1 ? house.Day * 4 : 0;
    }

    // HB_HOUSESTATE=save:load: a real save state (of this run's own folder) in these frames after the doors opened first; 0:0: in the evening
    private void States()
    {
        if (Lab.List("HOUSESTATE") is not [[var save, var load], ..] || _opened == 0 && !Tower.Part<Landlord>().IsDay)
        {
            return;
        }
        int cmd = ++_opened == save ? 1 : _opened == load ? 2 : 0;
        if (save == 0 && Tower.Part<Landlord>().Now == Landlord.Phase.Evening && _evenings == 1)   // (0:0: in the first evening)
        {
            cmd = _wait == 100 ? 1 : _wait == 140 ? 2 : 0;
        }
        if (cmd == 0)
        {
            return;
        }
        var game = Type.GetType("Triforge.Game.ZeldaRtl, Triforge.Game") ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ZeldaRtl")).First(t => t != null);
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        object what = game.GetField(cmd == 1 ? "kSaveLoad_Save" : "kSaveLoad_Load", all).GetValue(null);
        Tower.Say($"HOUSETEST: state {(cmd == 1 ? "saved" : "loaded")}, day {Tower.Climb.House.Day}, till {Tower.Climb.House.Till}, {Game.Players.Links.Count} Links");
        game.GetMethod("SaveLoadSlot", all).Invoke(null, [what, 3]);
    }

    public override void Always()
    {
        if (!Lab.Has("HOUSE"))
        {
            return;
        }
        States();
        var lord = Tower.Part<Landlord>();
        if (lord.Now != _was)
        {
            (_was, _wait) = (lord.Now, 0);
            if (_was == Landlord.Phase.Evening && ++_evenings >= Lab.Number("HOUSE", 1))
            {
                string text = Tower.Climb.ToText();
                var copy = Climb.FromText(text);
                Tower.Say($"HOUSETEST: {_evenings} days done; written and read again it is {(copy.ToText() == text ? "the same" : "ANOTHER")}: day {copy.House?.Day}, till {copy.House?.Till}, {copy.House?.Book.Count} in the book, {copy.House?.Notes.Count} notes, last {copy.House?.Last?.Total}");
            }
        }
        _wait++;
        if (Lab.Number("HOUSEKEEPS", 0) is > 0 and var keeps && lord.IsDay && Tower.Climb.House is { } kept)
        {
            kept.Said = keeps;   // (whatever they write)
        }
        if (Lab.Number("HOUSEFLOORS", 0) is > 0 and var floors && !_grown && Tower.Here != null)
        {
            _grown = true;
            string[] of = (Lab.Text("HOUSEOF") is { Length: > 0 } name ? name : "small").Split(':');
            var (blue, from, skips) = (Tower.Blue.Copy(), Blueprints.Of(of[0]), of.Length > 1 ? int.Parse(of[1]) : 0);
            while (blue.Floors.Count < floors)
            {
                blue.Floors.Add(from.Floors[(blue.Floors.Count + skips) % from.Floors.Count].Copy());
            }
            Tower.Rebuild(blue);
            Tower.Climb.House.Room = Math.Max(Tower.Climb.House.Room, floors);
        }
        if (Lab.Has("HOUSEFAR") && lord.Now == Landlord.Phase.Morning && Tower.Here is { } lawn)
        {
            Game.Camera.ZoomTo(.55, 1);
            Game.Camera.ZoomOn(lawn.ToWorldX(256), lawn.ToWorldY(Lab.Number("HOUSEFAR", 256)), 1);
        }
        if (_evenings == 0 && lord.Now == Landlord.Phase.Morning && _wait < Lab.Number("HOUSEWAIT", 0))
        {
            return;   // (HB_KEYS)
        }
        Robot.Keys = 0;
        if ((Lab.Has("HOUSEHEARTS") || Lab.Has("HOUSEPURSE")) && lord.IsDay && Tower.Here is { Number: 0 })
        {
            foreach (var who in Tower.Part<Visitors>().Here.Where(v => v.Top == 0))
            {
                int hearts = Lab.Number("HOUSEHEARTS", 4) * 8;
                Tower.Part<Visitors>().LinkOf(who)?.Do(l => l.Health = Math.Min(l.Health, hearts));
                who.Purse = Lab.Number("HOUSEPURSE", who.Purse);
            }
        }
        if (Lab.List("HOUSEFAINT").Any(f => Tower.Frame == f[0]) && lord.IsDay)
        {
            foreach (var who in Tower.Part<Visitors>().Here)
            {
                Tower.Part<Visitors>().LinkOf(who)?.Do(l => l.Health = 1);
                Tower.Part<Visitors>().LinkOf(who)?.Do(l => l.Damage(8));
            }
        }
        if (Lab.Number("HOUSEHAND", 0) is > 0 and var each && lord.IsDay && Tower.Here is { Number: > 0 } here && Tower.Playing)
        {
            // A, and a while later the next act; the cross goes to the first guest in between
            int t = Tower.Frame % each;
            var (px, py) = lord.Pointer;
            var one = Tower.Part<Visitors>().Here.Select(Tower.Part<Visitors>().LinkOf).FirstOrDefault(l => l != null);
            int dx = one == null ? 0 : one.X - here.ToWorldX(0) + 34 - px, dy = one == null ? 0 : one.Y - here.ToWorldY(0) + 22 - py;
            Robot.Keys = t < 3 ? (int)Buttons.A : t is > 20 and < 24 ? (int)Buttons.B : t > 40 ? (dx > 6 ? (int)Buttons.Right : dx < -6 ? (int)Buttons.Left : 0) | (dy > 6 ? (int)Buttons.Down : dy < -6 ? (int)Buttons.Up : 0) : 0;
        }
        if (Lab.List("HOUSEKEYS").FirstOrDefault(k => Tower.Frame >= k[0] && Tower.Frame < k[0] + 4) is { } keys)
        {
            Robot.Keys = keys[1];
        }
        else if (lord.Now == Landlord.Phase.Morning && Tower.Playing)
        {
            if (_evenings >= Lab.Number("HOUSE", 1))
            {
                Robot.Finished |= _wait > 200;
            }
            else
            {
                int t = _wait - (_evenings == 0 ? Lab.Number("HOUSEWAIT", 0) : 0);
                Robot.Keys = t is > 200 and < 204 ? (int)Buttons.L : t is > 320 and < 324 ? (int)Buttons.A : 0;
            }
        }
        else if (lord.Now == Landlord.Phase.Evening)
        {
            Robot.Keys = _wait % 220 is > 210 and < 214 ? (int)Buttons.A : 0;
            if (_wait % 220 == 200)
            {
                AppContext.SetData("lab.shot", $"evening{_evenings}.{_wait / 220}");   // (each of its pages)
            }
        }
        if (Lab.Number("HOUSETELL", 0) is > 0 and var every && Tower.Frame % every == 0 && lord.IsDay)
        {
            var guests = Tower.Part<Visitors>();
            Tower.Say($"  {Tower.Frame}: floor {Tower.Here?.Number}, " + string.Join("; ", guests.Here.Select(v => $"{v.Name} {guests.LinkOf(v)?.X - Tower.Here?.ToWorldX(0)},{guests.LinkOf(v)?.Y - Tower.Here?.ToWorldY(0)} {v.Brain.Now} hearts {guests.LinkOf(v)?.Health} purse {v.Purse} says {v.Says} [{v.Brain.Tell}]")) + $", points {lord.Pointer}, mouse {Game.Mouse.IsOver} {Game.Mouse.PictureX},{Game.Mouse.PictureY}, view {Game.World.View.X},{Game.World.View.Y} {Game.World.View.Width}x{Game.World.View.Height}, zoom {Game.Camera.Zoom:F2}, shown {Game.Camera.ShownZoom:F2} (far {Game.Camera.FarthestZoom:F2}), riding {Tower.Riding}, playing {Tower.Playing}, one {Company.IsOnePicture}, camera {Game.Camera.X},{Game.Camera.Y}, scene {Scene.Width}x{Scene.Height} from {Tower.Scene.View.From} to {Tower.Scene.View.To}");
        }
    }
}
