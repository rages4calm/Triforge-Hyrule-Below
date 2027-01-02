using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_CREW=n: two to four Links, the others played by a script: HB_CREWDO=wander,follow,fight,still (one for each of them, the last
/// one for all further ones; wander). HB_CREWSPLIT=1: each has a view of his own (else one picture for all), HB_CREWVIEW=n: the
/// pictures show player n's. HB_CREWFROM=frame, HB_CREWUNTIL=frame: they come then, they leave then (frames of the program).
/// HB_CREWAT=frame:player:x:y,... puts one there; HB_CREWHOLD=player:from:to:buttons,... holds buttons; HB_CREWDOWN=frame:player,...
/// takes his last heart; HB_CREWCPU=frame: one more comes then, whom the computer plays (with HB_CREW=2 or 3); HB_CREWTELL=n: where they are and how they do, every n frames; HB_CREWHEARTS=n: keeps so many.
internal sealed class CrewTest : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new CrewTest());
#pragma warning restore CA2255

    private const ulong Plays = 1ul << 15, OneScreen = 1ul << 17;   // (as LocalPlayers has them)
    private static readonly ushort[] s_keys = new ushort[4];
    private static readonly int[] s_rest = new int[4];
    private static int s_frames;
    private static FieldInfo s_viewing;
    private Exception _seen;

    public override bool OnStage => true;

    private static ComputerPlayer _computer;

    private static int Many => Math.Clamp(Lab.Number("CREW", 1), 1, 4);

    // what player n (2 to 4) holds in this frame
    private static ulong Word(int player)
    {
        if (player == 2)
        {
            s_frames++;
        }
        if (player == Many + 1 && _computer?.IsThere == true)
        {
            return Plays | (Lab.Has("CREWSPLIT") ? 0 : OneScreen) | 1ul << 21 | (ulong)(ushort)_computer.Held;   // (as the game's own words for him: the first of his kind)
        }
        if (player > Many || s_frames < Lab.Number("CREWFROM", 0) || s_frames >= Lab.Number("CREWUNTIL", int.MaxValue))
        {
            return 0;
        }
        return Plays | (Lab.Has("CREWSPLIT") ? 0 : OneScreen) | s_keys[player - 1];
    }

    public override void Load()
    {
        if (Many < 2)
        {
            return;
        }
        var scripted = Type.GetType("Triforge.Engine.Play.LocalPlayers, Triforge.Engine").GetField("Scripted");
        var others = scripted.FieldType.GetGenericArguments()[0];
        var word = typeof(CrewTest).GetMethod(nameof(Word), BindingFlags.Static | BindingFlags.NonPublic);
        var made = Expression.New(others.GetConstructors().First(c => c.GetParameters().Length == 3), Enumerable.Range(2, 3).Select(n => Expression.Call(word, Expression.Constant(n))));
        scripted.SetValue(null, Expression.Lambda(scripted.FieldType, made).Compile());
        if (Lab.Has("CREWVIEW"))
        {
            // (only for the picture the lab makes of this frame)
            s_viewing = Type.GetType("Triforge.ZeldaGame.Partners, Triforge.Game").GetField("Viewing");
            Game.Events.Frame.Starting.Subscribe(_ => s_viewing.SetValue(null, -1));
        }
    }

    public override void Begin(bool resumed) => Game.Events.Frame.Ended.Subscribe(_ =>
    {
        if (s_viewing != null && Game.Players.Links.Count > 1)
        {
            s_viewing.SetValue(null, Lab.Number("CREWVIEW", 1) - 1);
        }
    });

    private static string Does(int player)
    {
        string[] all = Lab.Text("CREWDO", "wander").Split(',');
        return all[Math.Min(player - 2, all.Length - 1)];
    }

    public override void Always()
    {
        if (Many < 2)
        {
            return;
        }
        int n = Tower.Frame;
        foreach (var player in Game.Players.Links)
        {
            if (player.Number == 1)
            {
                continue;
            }
            int k = player.Number - 1;
            s_rest[k] = Math.Max(0, s_rest[k] - 1);
            s_keys[k] = Lab.Has("TOWERBOT") && player.IsSpectator && Tower.Part<Hand>().Has(k) ? (ushort)HandTest.Bot(n) : Lab.List("CREWHOLD").Any(h => h[0] == player.Number) ? Held(player.Number, n) : (ushort)(!Tower.Playing || player.IsDown ? 0 : Does(player.Number) switch
            {
                "follow" => Go(k, player, Game.Players.Links[0].X + (k == 2 ? -24 : 24), Game.Players.Links[0].Y + (k == 3 ? 24 : 0), false),
                "fight" => Foe(player) is { } foe ? Go(k, player, foe.X, foe.Y, true, Tower.Part<Boss>().IsFighting ? 58 : 30) : 0,
                "still" => 0,
                _ => Wander(k, n),
            });
        }
        if (Lab.Has("CREWCPU") && Tower.Playing)
        {
            if (n >= Lab.Number("CREWCPU", 1) && _computer == null)
            {
                _computer = Game.Players.AddComputer(PlayerColor.Purple, "Hortensia");
                Tower.Say($"{n}: a player of the computer: {_computer}");
            }
            if (_computer?.Link is { } his)
            {
                _computer.Held = (Buttons)s_keys[his.Number - 1];
            }
        }
        foreach (var at in Lab.List("CREWAT").Where(a => a[0] == n && Tower.Here != null && a[1] <= Game.Players.Links.Count))
        {
            Game.Players.Links[at[1] - 1].Do(link => (link.X, link.Y) = (Tower.Here.ToWorldX(at[2]), Tower.Here.ToWorldY(at[3])));
        }
        foreach (var down in Lab.List("CREWDOWN").Where(d => d[0] == n && d[1] <= Game.Players.Links.Count))
        {
            Tower.Say($"{n}: player {down[1]} loses his last heart");
            Game.Players.Links[down[1] - 1].Do(link =>
            {
                link.Health = 1;
                link.Damage(250);
            });
        }
        if (Lab.Number("CREWHEARTS", -1) is > 0 and var hearts && n % 30 == 1)
        {
            foreach (var player in Game.Players.Links.Where(p => !p.IsDown))
            {
                player.Do(link => link.Health = Math.Min(link.MaxHealth, hearts * 8));
            }
        }
        if (n == Lab.Number("BOSSEND", -1) && Tower.Here is { Kind: FloorKind.Boss } roof)
        {
            const BindingFlags inside = BindingFlags.Instance | BindingFlags.NonPublic;
            var boss = Tower.Part<Boss>();
            ((BossFight)typeof(Boss).GetField("_fight", inside).GetValue(boss)).End();
            typeof(Boss).GetMethod("Gone", inside).Invoke(boss, [roof, 256, 344]);   // (what comes after him is looked at)
        }
        if (Lab.Number("CREWTELL", 0) is > 0 and var every && n % every == 0)
        {
            Tower.Say($"CREW {n}: floor {Tower.Here?.Number.ToString() ?? "-"} height {Tower.Height:F1}, current {Game.Players.Current.Number}, seen {Game.World.View}, rupees {Game.Link.Rupees} (shown {Game.Memory.link_rupees_actual}); " + string.Join(" | ", Game.Players.Links.Select(p =>
                $"{p.Number}{(p.IsSpectator ? " watches" : p.IsDown ? " down" : "")} {(Tower.Here is { } f ? (p.X - f.ToWorldX(0)) + "," + (p.Y - f.ToWorldY(0)) : p.X + "," + p.Y)} hp {p.Health} {p.Held}")));
        }
        var broken = s_broken ??= Type.GetType("Triforge.ZeldaGame.ZeldaRtl, Triforge.Game").GetMember("LastRunFrameException")[0];
        var error = (broken is FieldInfo field ? field.GetValue(null) : ((PropertyInfo)broken).GetValue(null)) as Exception;
        if (error != null && !ReferenceEquals(error, _seen))
        {
            _seen = error;
            Tower.Say($"GAME ERROR at {n}: {error}");
        }
    }

    private static MemberInfo s_broken;

    private static ushort Held(int player, int n) => (ushort)(Lab.List("CREWHOLD").FirstOrDefault(h => h[0] == player && n >= h[1] && n < h[2])?[3] ?? 0);

    private static int Wander(int k, int n) => (int)((((n + k * 37) / 46 + k) % 8) switch
    {
        0 => Buttons.Left, 1 => Buttons.B, 2 => Buttons.Up, 3 => Buttons.Right, 4 => Buttons.Right, 5 => Buttons.B, 6 => Buttons.Down, _ => Buttons.Left,
    });

    private static Sprite Foe(LinkPlayer player) => Game.Actors.Sprites.Where(s => s.Exists && s.IsAlive && s.Kind is ActorKind.Enemy or ActorKind.Boss).MinBy(s => Math.Abs(s.X - player.X) + Math.Abs(s.Y - player.Y));

    // straight there; strikes: he cuts as soon as he stands before it
    private static int Go(int k, LinkPlayer player, int x, int y, bool strikes, int reach = 30)
    {
        int dx = x - player.X, dy = y - player.Y;
        bool sideways = Math.Abs(dx) > Math.Abs(dy);
        int far = sideways ? Math.Abs(dx) : Math.Abs(dy), off = sideways ? dy : dx;
        int toX = (int)(dx > 0 ? Buttons.Right : Buttons.Left), toY = (int)(dy > 0 ? Buttons.Down : Buttons.Up), way = sideways ? toX : toY;
        if (!strikes)
        {
            return far < 10 ? 0 : (Math.Abs(dx) > 3 ? toX : 0) | (Math.Abs(dy) > 3 ? toY : 0);
        }
        if (far < reach && Math.Abs(off) < 12)
        {
            int held = s_rest[k] == 0 ? way | (int)Buttons.B : s_rest[k] < 3 ? way : 0;
            s_rest[k] = s_rest[k] == 0 ? 17 : s_rest[k];
            return held;
        }
        return Math.Abs(off) > 7 ? sideways ? toY : toX : way;
    }
}
