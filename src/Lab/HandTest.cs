using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_HANDACT=frame:act:x:y,... a hand of its own goes there (room pixels) and does that act (HandAct's number: 0 loosen, 1 pot,
/// 2 machine, 3 hen, 4 foe, 5 lamps, 6 door, 7 Gerald, 8 rope, 9 fairy, 10 sign, 11 light), its purse always full.
/// HB_HANDBOT=1: it does something all the time, near the nearest of them, with the purse it really has; 2: with a full one, as fast
/// as it may. HB_HANDSEEN=0: it is not drawn. HB_HANDLOOK=1: what each act says on this floor, once.
/// HB_HANDMAP=frame: where one can stand on this floor, in the log.
/// HB_CHAIR=frame:player,... that one stands before the chair at this frame (then hold A with HB_HOLD or HB_CREWHOLD).
/// HB_TOWERIS=player: that one is the tower from the climb's first floor on, without a chair.
/// HB_HUDAPART=frame: the pictures are without the HUD, as the game itself draws them where a view stands back; that frame's HUD goes
/// to OUT/hud.raw (RGBA, 240 rows), and the log says which part of the picture the view shows (tools/lab.sh with --DRAW=1).
/// HB_HANDMOUSE=frame:x:y:buttons,...: the mouse from this frame of the climb on, in pixels of the game's picture (buttons: 1 left, 2 right).
/// HB_HANDZOOM=1: in the log, whenever somebody's view is to stand nearer or farther: how far each one's is.
/// HB_NEAR=1: the chair's view is as near as the others' (for the times, and to compare).
/// HB_TOWERBOT=1: the buttons of whoever is the tower come from a script, which does what HB_HANDBOT does.
internal sealed class HandTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new HandTest());
#pragma warning restore CA2255

    private readonly TowerHand _hand = new(Enum.GetValues<HandAct>(), 0xff6878ff);
    private readonly Dictionary<HandAct, int> _did = new();
    private readonly Random _chance = new(5);
    private int _told, _next;
    private bool _was;
    private (float X, float Y) _to = (256, 300);

    private static bool Is => Lab.Has("HANDACT") || Lab.Has("HANDBOT");

    private static int Mouse(int what)
    {
        var now = Lab.List("HANDMOUSE").LastOrDefault(m => m[0] <= (Tower?.Frame ?? 0));
        return now == null ? 0 : what < 2 ? now[what + 1] * 3 : now[3] >> what - 2 & 1;   // (in the lab's window a pixel of the picture is three wide)
    }

    private static new Tower Tower => HyruleBelow.Tower.Now;

    public override void Load()
    {
        if (Lab.Has("HANDMOUSE"))
        {
            var scripted = Type.GetType("Triforge.Presentation.Input.InputDevice, Triforge.Presentation").GetProperty("ScriptedMouse", BindingFlags.Static | BindingFlags.NonPublic);
            var state = scripted.PropertyType.GetGenericArguments()[0];
            var made = state.GetConstructors().OrderBy(c => c.GetParameters().Length).First(c => c.GetParameters().Length >= 8);
            var of = typeof(HandTest).GetMethod(nameof(Mouse), BindingFlags.Static | BindingFlags.NonPublic);
            Expression Of(int what) => Expression.Call(of, Expression.Constant(what));
            var all = made.GetParameters().Select((p, i) => i < 2 ? Of(i) : i is 3 or 5 ? Expression.Convert(Of(i == 3 ? 2 : 3), p.ParameterType) : (Expression)Expression.Default(p.ParameterType));
            scripted.SetValue(null, Expression.Lambda(scripted.PropertyType, Expression.New(made, all)).Compile());
        }
        int at = Lab.Number("HUDAPART", -1);
        if (at < 0)
        {
            return;
        }
        var ppu = ((FieldInfo)Engine("ZeldaGame.ZeldaRtl", "Env")).GetValue(null) is var env ? Value(env, "ppu") : null;
        var apart = ppu.GetType().GetField("hudApart");
        var viewing = (FieldInfo)Engine("ZeldaGame.Partners", "Viewing");
        Game.Events.Frame.Ended.Subscribe(_ => apart.SetValue(ppu, true));
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            if (Tower.Frame != at || ppu.GetType().GetField("hudApartPixels").GetValue(ppu) is not uint[] hud)
            {
                return;
            }
            at = -1;
            var lens = Type.GetType("Triforge.Presentation.Hd.Lens, Triforge.Presentation");
            viewing.SetValue(null, Lab.Number("CREWVIEW", 1) - 1);
            lens.GetMethod("Take").Invoke(null, [true, 256 + 2 * (int)Value(ppu, "ownLeftRight"), 240, 1d]);
            viewing.SetValue(null, -1);
            File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT") ?? ".", "hud.raw"), System.Runtime.InteropServices.MemoryMarshal.AsBytes<uint>(hud).ToArray());
            Tower.Say($"LENS {Tower.Frame}: {lens.GetProperty("View").GetValue(null) ?? "all"}, own {256 + 2 * (int)Value(ppu, "ownLeftRight")}, hud {hud.Length / 240}, seen {Game.World.View}");
        });
    }

    private static MemberInfo Engine(string type, string name) => Type.GetType($"Triforge.{type}, Triforge.Game").GetMember(name)[0];

    private static object Value(object of, string name) => of.GetType().GetField(name) is { } field ? field.GetValue(of) : of.GetType().GetProperty(name).GetValue(of);

    public override void Frame(Floor floor)
    {
        if (Lab.Has("HANDLOOK") && _told != floor.Number)
        {
            _told = floor.Number;
            var works = Tower.Part<Hand>();
            var (x, y) = floor.LinkAt;
            Tower.Say($"HAND floor {floor.Number} {floor.Kind} {floor.Storey.Trick}: " + string.Join(", ", Enum.GetValues<HandAct>().Select(a => $"{a}{(works.Has(floor, a) ? $" \"{works.NameOf(floor, a)}\" {works.Look(floor, a, x + 8, y + 50, out _)}" : " -")}")));
        }
        if (Lab.Number("HANDMAP", -1) == Tower.Frame)
        {
            for (int y = 14; y < 62; y++)
            {
                Tower.Say($"{y * 8,3} " + string.Concat(Enumerable.Range(8, 48).Select(x => floor.StandTile(x, y) ? '.' : floor.Storey.At(x, y) is Storey.Air or Storey.Pit ? ' ' : '#')));
            }
        }
        if (!Is)
        {
            return;
        }
        int n = Tower.Frame;
        if (Lab.Has("HANDBOT"))
        {
            Bot(floor, n);
            return;
        }
        _hand.Fill(100);
        var next = Lab.List("HANDACT").FirstOrDefault(a => a[0] >= n && a[0] < n + 40);
        if (next == null)
        {
            _hand.FrameAt(floor, _hand.X, _hand.Y, Buttons.None);
            return;
        }
        float t = 1 / (float)Math.Max(1, next[0] - n - 5);
        if (next[0] - n > 5)
        {
            _hand.Put(_hand.X + (next[2] - _hand.X) * t, _hand.Y + (next[3] - _hand.Y) * t);
        }
        else
        {
            _hand.Put(next[2], next[3]);
        }
        bool there = _hand.Act == (HandAct)next[1];
        bool did = _hand.FrameAt(floor, _hand.X, _hand.Y, there ? n == next[0] ? Buttons.A : Buttons.None : n % 2 == 0 ? Buttons.R : Buttons.None);
        if (n == next[0])
        {
            Tower.Say($"HAND {n}: {(HandAct)next[1]} ({_hand.Act}) at {next[2]}, {next[3]}: {(did ? "done" : "no: " + _hand.No)}");
        }
    }

    private void Bot(Floor floor, int n)
    {
        if (Lab.Number("HANDBOT", 1) == 2)
        {
            _hand.Fill(100);
        }
        var (bx, by) = floor.NearestLink((int)_hand.X, (int)_hand.Y);
        if (n >= _next)
        {
            _next = n + 24;
            _to = (bx + 8 + _chance.Next(-52, 53), by + 16 + _chance.Next(-52, 53));
        }
        _hand.Put(_hand.X + (_to.X - _hand.X) * .12f, _hand.Y + (_to.Y - _hand.Y) * .12f);
        var buttons = n % 24 == 20 ? Buttons.A : n % 24 == 2 && _hand.No != HandNo.None ? Buttons.R : Buttons.None;
        if (_hand.FrameAt(floor, _hand.X, _hand.Y, buttons))
        {
            _did[_hand.Act] = _did.GetValueOrDefault(_hand.Act) + 1;
        }
        if (n % 1800 == 0)
        {
            Tower.Say($"HAND {n}: floor {floor.Number}, purse {_hand.Purse}, hearts {Game.Link.Health}, losses {Tower.Climb.Losses}, done {string.Join(", ", _did.Select(d => $"{d.Key} {d.Value}"))}");
        }
    }

    private static readonly Random s_luck = new(9);

    /// HB_TOWERBOT: what the tower's player holds in this frame.
    public static Buttons Bot(int n)
    {
        if (n < Lab.Number("TOWERFROM", 0))
        {
            return Buttons.None;
        }
        int k = n % 48;
        if (k == 0)
        {
            s_way = (Buttons)(new[] { 0, 16, 32, 64, 128, 16 | 64, 32 | 128, 32 | 64 }[s_luck.Next(8)]);
            s_turns = s_luck.Next(3);
        }
        return k < 20 ? s_way : k is 24 or 30 or 36 && s_turns > (k - 24) / 6 ? Buttons.R : k == 44 ? Buttons.A : Buttons.None;
    }

    private static Buttons s_way;
    private static int s_turns;

    private static string s_zooms;

    public override void Always()
    {
        if (Lab.Has("HANDZOOM") && string.Join(" ", Game.Players.Links.Select(p => $"{p.ViewZoom:0.##}")) is var zooms && zooms != s_zooms)
        {
            s_zooms = zooms;
            Tower.Say($"ZOOM {Tower.Frame}: {zooms}, floor {Tower.Here?.Number.ToString() ?? "-"}{(Tower.Riding ? " riding" : "")}");
        }
        if (Lab.Number("TOWERIS", 0) is > 0 and var tower && Tower.Here is { } on && !_was && Tower.Frame > 10 && Crew.Count >= tower)
        {
            _was = true;
            (Tower.Climb.Notes["hand.who"], Tower.Climb.Notes["hand.from"]) = (tower, on.Number);
            typeof(Hand).GetMethod("Seat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Tower.Part<Hand>(), [tower - 1]);
        }
        foreach (var at in Lab.List("CHAIR").Where(a => a[0] == Tower.Frame && Tower.Here != null && a[1] <= Game.Players.Links.Count))
        {
            var (x, y) = Tower.Here.Number == 0 ? (280, 214) : (272, 278);
            Game.Players.Links[at[1] - 1].Do(link => (link.X, link.Y) = (Tower.Here.ToWorldX(x), Tower.Here.ToWorldY(y)));
        }
        if (Is && Tower.Here is { } floor && Tower.Playing && Lab.Number("HANDSEEN", 1) != 0)
        {
            _hand.Draw(floor);
        }
    }
}
