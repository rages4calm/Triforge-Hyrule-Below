using System.Collections;
using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// With an FPS limit above 60, Triforge's motion smoothing draws pictures between two of the game's frames: the room and
/// everybody in it are moved part of the way, but not what lies behind the room (DrawBackdrop). The floors' own parts are
/// drawn there: they came apart from the room (black cracks), and it all shook. Here every such picture's pieces are put
/// where they belong: a part of the room goes with the room, the land below stays still until the next frame.
/// Wanted from Triforge itself, so that this file can go. Where it cannot be done, everything is drawn as before.
internal static class InBetween
{
    /// How a piece moves in these pictures.
    public enum Goes
    {
        /// with the room, like everything the game draws
        WithRoom,
        /// not at all: it stays where it is on the screen
        Not,
        /// its place goes with the room, what is seen in it stays still
        Window,
    }

    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Dictionary<object, (Goes Goes, object Whole, int X, int Y)> s_pieces = new(ReferenceEqualityComparer.Instance);
    private static readonly List<(IList List, int At, object Piece, int X, int Y, int SrcX, int SrcY, Goes Goes)> s_found = new();
    private static bool s_looked, s_ready, s_searched, s_failed;
    private static PropertyInfo s_services, s_enabled;
    private static object s_proxy, s_before;
    private static FieldInfo s_env, s_ppu, s_back, s_front, s_camX, s_camY, s_shiftX, s_shiftY, s_image, s_x, s_y, s_srcX, s_srcY, s_pixels;

    /// Whether such pictures are made now, and their pieces can be moved.
    public static bool Works
    {
        get
        {
            try
            {
                return Ready() && (bool)s_enabled.GetValue(null);
            }
            catch (Exception e)
            {
                Fail(e);
                return false;
            }
        }
    }

    /// Such pictures are made, or may be, and their pieces cannot be moved (another Triforge): then a room can shake.
    public static bool Shakes
    {
        get
        {
            if (!s_failed)
            {
                return false;
            }
            try
            {
                return s_enabled == null || (bool)s_enabled.GetValue(null);
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    /// For the tests: as if this Triforge were another one.
    internal static void Break() => Fail(new InvalidOperationException("a test"));

    /// A frame's pieces are told anew.
    public static void Clear()
    {
        s_pieces.Clear();
        s_found.Clear();
        s_searched = false;
    }

    /// Tells how this picture goes, as it is drawn for this frame.
    public static void Tell(ModImage picture, Goes goes) => s_pieces[s_pixels.GetValue(picture)] = (goes, null, 0, 0);

    /// The same for a window: the picture it is cut from, and where.
    public static void Tell(ModImage picture, ModImage whole, int x, int y) => s_pieces[s_pixels.GetValue(picture)] = (Goes.Window, s_pixels.GetValue(whole), x, y);

    /// Asked before every picture: put between the engine and its own answer.
    public static void Begin()
    {
        if (!ReferenceEquals(s_services.GetValue(null), s_proxy))
        {
            s_before = s_services.GetValue(null);
            s_proxy = Ear.Before(s_services.PropertyType, s_before);
            s_services.SetValue(null, s_proxy);
        }
    }

    /// The engine as it was.
    public static void End()
    {
        Clear();
        if (s_proxy != null && ReferenceEquals(s_services.GetValue(null), s_proxy))
        {
            s_services.SetValue(null, s_before);
        }
        s_proxy = s_before = null;
    }

    private static bool Ready()
    {
        if (s_looked)
        {
            return s_ready;
        }
        s_looked = true;
        const string game = ", Triforge.Game";
        s_services = Find("Triforge.ZeldaGame.GameHost" + game).GetProperty("Services", Any) ?? throw new MissingMemberException("GameHost.Services");
        var smoothing = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.Presentation.Hd.MotionSmoothing")).FirstOrDefault(t => t != null) ?? throw new MissingMemberException("MotionSmoothing");
        s_enabled = smoothing.GetProperty("Enabled", Any) ?? throw new MissingMemberException("MotionSmoothing.Enabled");
        (s_camX, s_camY, s_shiftX, s_shiftY) = (Field(smoothing, "CamDX"), Field(smoothing, "CamDY"), Field(smoothing, "ShiftDX"), Field(smoothing, "ShiftDY"));
        s_env = Field(Find("Triforge.ZeldaGame.ZeldaRtl" + game), "Env");
        s_ppu = Field(s_env.FieldType, "ppu");
        s_back = Field(s_ppu.FieldType, "backObjs");
        s_front = Field(s_ppu.FieldType, "extObjs");
        var piece = s_back.FieldType.GetGenericArguments()[0];
        (s_image, s_x, s_y, s_srcX, s_srcY) = (Field(piece, "Image"), Field(piece, "X"), Field(piece, "Y"), Field(piece, "SrcX"), Field(piece, "SrcY"));
        s_pixels = Field(typeof(ModImage), "Pixels");
        return s_ready = true;

        static Type Find(string name) => Type.GetType(name) ?? throw new MissingMemberException(name);
        static FieldInfo Field(Type type, string name) => type.GetField(name, Any) ?? throw new MissingMemberException(type.Name, name);
    }

    private static void Fail(Exception e)
    {
        s_ready = false;
        s_failed = true;
        Clear();
        Tower.Say("the pictures between two frames stay as they are: " + e.Message);
    }

    // Before a picture is drawn. The places are set, never added to: asked twice, or on a Triforge that moves them itself, it is still right.
    private static void Place()
    {
        if (!s_ready || s_pieces.Count == 0)
        {
            return;
        }
        try
        {
            if (!s_searched)
            {
                Search();
            }
            int camX = (int)s_camX.GetValue(null), camY = (int)s_camY.GetValue(null), shiftX = (int)s_shiftX.GetValue(null), shiftY = (int)s_shiftY.GetValue(null);
            foreach (var (list, at, piece, x, y, srcX, srcY, goes) in s_found)
            {
                if (at >= list.Count || !ReferenceEquals(s_image.GetValue(list[at]), s_image.GetValue(piece)))
                {
                    continue;
                }
                s_x.SetValue(piece, goes == Goes.Not ? x + shiftX : x - camX);
                s_y.SetValue(piece, goes == Goes.Not ? y - shiftY : y - camY);
                if (goes == Goes.Window)
                {
                    s_srcX.SetValue(piece, srcX - camX - shiftX);
                    s_srcY.SetValue(piece, srcY - camY + shiftY);
                }
                list[at] = piece;
            }
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    // The pieces of this frame in the engine's own lists. The first picture of a frame may have moved the front ones
    // already (from where they were, by the camera): that is taken back.
    private static void Search()
    {
        s_searched = true;
        var ppu = s_ppu.GetValue(s_env.GetValue(null));
        int camX = (int)s_camX.GetValue(null), camY = (int)s_camY.GetValue(null);
        foreach (var field in new[] { s_back, s_front })
        {
            var list = (IList)field.GetValue(ppu);
            for (int i = 0; i < list.Count; i++)
            {
                object piece = list[i];
                if (s_image.GetValue(piece) is not { } image || !s_pieces.TryGetValue(image, out var told))
                {
                    continue;
                }
                int x = (int)s_x.GetValue(piece), y = (int)s_y.GetValue(piece);
                if (field == s_front)
                {
                    (x, y) = (x + camX, y + camY);
                }
                if (told.Whole != null)
                {
                    s_image.SetValue(piece, told.Whole);
                    list[i] = piece;
                }
                s_found.Add((list, i, piece, x, y, told.X, told.Y, told.Goes));
            }
        }
    }

    /// Passes every question on to the engine's own answers, and hears the ones asked before a picture is drawn.
    public class Ear : DispatchProxy
    {
        private object _inner;

        public static object Before(Type asked, object inner)
        {
            var create = typeof(DispatchProxy).GetMethods().First(m => m.Name == "Create" && m.GetGenericArguments().Length == 2);
            var ear = (Ear)create.MakeGenericMethod(asked, typeof(Ear)).Invoke(null, null);
            ear._inner = inner;
            return ear;
        }

        protected override object Invoke(MethodInfo method, object[] args)
        {
            if (method.Name is "ViewShiftOffset" or "get_HudMoved")
            {
                Place();
            }
            return method.Invoke(_inner, BindingFlags.DoNotWrapExceptions, null, args, null);
        }
    }
}
