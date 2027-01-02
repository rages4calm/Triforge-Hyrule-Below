using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// A landlord's days (HB_MODE=7 HB_FLOOR=0): HB_HOUSE=n plays n days: it opens the doors by the desk, looks on, and reads the evening.
/// HB_HOUSEWAIT=n: the first morning is so much longer (HB_KEYS for the building page). HB_HOUSEEVENT=n, HB_HOUSEANSWER=0/1: what that day brings (Happening) and what he says to it. HB_HOUSEFLOORS=n: it has so many floors, those of HB_HOUSEOF=small/every/cruel again and again. HB_HOUSEFAR=y: the lawn from far away, in the morning. HB_HOUSETELL=n: who is where, every n frames. HB_HOUSEKEEPS=n: it keeps these stars by day, whatever they write. HB_HOUSESTARS, HB_HOUSEROOM (floors the town allows), HB_HOUSEDAY, HB_HOUSETILL: how the house stands at first;
/// with HB_BUILT it has those floors. HB_HOUSEKEYS=frame:buttons,...: what the landlord presses (each for 4 frames).
internal sealed class HouseTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new HouseTest());
#pragma warning restore CA2255

    private int _evenings, _wait;
    private bool _grown;
    private Landlord.Phase _was;

    public override void Begin(bool resumed)
    {
        if (!Lab.Has("HOUSE") || Tower.Climb.House is not { } house)
        {
            return;
        }
        house.Said = Lab.Number("HOUSESTARS", house.Said);
        house.Day = Lab.Number("HOUSEDAY", house.Day);
        house.Till = Lab.Number("HOUSETILL", house.Till);
        house.Today = (Happening)Lab.Number("HOUSEEVENT", (int)house.Today);
        house.Answer = Lab.Number("HOUSEANSWER", 0);
        house.Room = Lab.Number("HOUSEROOM", house.Room);
        house.Reviews = house.Day > 1 ? house.Day * 4 : 0;
    }

    public override void Always()
    {
        if (!Lab.Has("HOUSE"))
        {
            return;
        }
        var lord = Tower.Part<Landlord>();
        if (lord.Now != _was)
        {
            (_was, _wait) = (lord.Now, 0);
            if (_was == Landlord.Phase.Evening && ++_evenings >= Lab.Number("HOUSE", 1))
            {
                Tower.Say($"HOUSETEST: {_evenings} days done");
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
            var (blue, from) = (Tower.Blue.Copy(), Blueprints.Of(Lab.Text("HOUSEOF") is { Length: > 0 } name ? name : "small"));
            while (blue.Floors.Count < floors)
            {
                blue.Floors.Add(from.Floors[blue.Floors.Count % from.Floors.Count].Copy());
            }
            Tower.Rebuild(blue);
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
