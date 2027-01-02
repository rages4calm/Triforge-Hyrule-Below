using Triforge.Api;

namespace HyruleBelow.Lab;

/// The building page in the lab (PageHost shows it, HB_KEYS are its buttons, HB_PAGES its pictures). HB_BUILD=small, every, cruel,
/// empty, here (the tower he stands in, which is rebuilt as the page closes) or a file with a code: it opens with this tower as the climb begins. HB_BUILDFLOOR: with this floor. HB_BUILDRUPEES: so much
/// money there is, and some things are not unlocked. HB_MOUSE=frame:x:y:buttons;...: the mouse, from this frame on (buttons: 1 left,
/// 2 right, 4 the wheel away from him, 8 toward him), frames as in HB_KEYS. HB_TYPE=frame:text: somebody types it. HB_CLIP=file: what he copied elsewhere.
internal sealed class BuildTest : Part
{
    /// The lab has a clipboard of its own: what the player of this PC copied is none of its business, and stays as it is.
    public static void OwnClipboard()
    {
        string text = Lab.Text("CLIP") is { Length: > 0 } clip ? File.ReadAllText(clip) : "";
        var real = typeof(ModScreen).Assembly.GetReferencedAssemblies().Select(a => System.Reflection.Assembly.Load(a).GetType("Triforge.Presentation.Input.Clipboard")).First(t => t != null);
        real.GetField("Phone").SetValue(null, (Func<string>)(() => text));
        real.GetField("PhoneSet").SetValue(null, (Action<string>)(value =>
        {
            text = value;
            Tower.Say($"CLIPBOARD: {value.Length} letters");
            File.WriteAllText(Path.Combine(Game.Launch.Get("OUT"), "clipboard.txt"), value);
        }));
    }

    /// What the lab holds in its hand; null: nothing.
    public static Pointer? Mouse;

    private static int s_frames, s_money;

    public static void Early()
    {
        if (Lab.Text("MOUSE") == "" && Lab.Text("TYPE") == "")
        {
            return;
        }
        var moves = Lab.Text("MOUSE").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(m => m.Split(':').Select(int.Parse).ToArray()).ToArray();
        var typed = Lab.Text("TYPE").Split(':', 2);
        int before = 0;
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            s_frames++;
            var now = Array.FindLast(moves, m => m[0] <= s_frames);
            if (now == null && typed.Length < 2)
            {
                return;
            }
            bool first = now != null && now[0] == s_frames;
            int buttons = now?[3] ?? 0;
            Mouse = new Pointer
            {
                IsThere = now != null, Moved = first, X = now?[1] ?? 0, Y = now?[2] ?? 0, Left = (buttons & 1) != 0, LeftPressed = (buttons & ~before & 1) != 0,
                Right = (buttons & 2) != 0, RightPressed = (buttons & ~before & 2) != 0, Wheel = first ? (buttons & 4) / 4 - (buttons & 8) / 8 : 0, Text = typed.Length == 2 && int.Parse(typed[0]) == s_frames ? typed[1] : "",
            };
            before = buttons;
        });
    }

    public override void Always()
    {
        if (Tower.Frame != 30 || Lab.Text("BUILD") is not { Length: > 0 } name)
        {
            return;
        }
        s_money = Lab.Number("BUILDRUPEES", -1);
        var tower = name == "here" ? Tower.Blue.Copy() : name == "empty" ? new Blueprint() : File.Exists(name) ? Blueprint.FromCode(File.ReadAllText(name), out string _) : Blueprints.Of(name);
        BuildPage.Open(new BuildJob
        {
            Tower = tower, Floor = Lab.Number("BUILDFLOOR", 1), Rupees = s_money < 0 ? null : () => s_money, Pay = cost => s_money -= cost,
            Refuse = s_money < 0 ? null : item => item.Thing == Thing.Boss ? "Nobody of that rank comes to a house with two stars." : item.Look == 9 ? "Three stars, and he lends you his bricks." : null,
            Closed = () =>
            {
                Tell(tower);
                if (name == "here")
                {
                    Tower.Rebuild(tower);
                }
            },
        });
    }

    private static void Tell(Blueprint tower) => Tower.Say($"BUILT: {tower.Name}, {tower.Floors.Count} floors, sound {tower.IsSound}, money {s_money}, code {tower.ToCode().Length} letters");
}
