using System.Collections;
using System.Reflection;
using Triforge.Api;

namespace HyruleBelow;

/// With an FPS limit above 60, Triforge's motion smoothing draws pictures between two of the game's frames: the room and
/// everybody in it are moved part of the way. The floors' own parts behind the room go with it (DrawBackdropWorld, Triforge
/// 1.0.7). What is far below must not: it moves much less than the room. But a picture at a place on the screen (DrawBackdrop)
/// still moves with the wide camera in them, there and back. Here it stays where it is until the next frame, and so does the
/// land in the piece that covers the stairs' wall while its frame goes with the wall.
/// Wanted from Triforge itself, so that this file can go: a backdrop that stays still on the screen, and a picture in front that
/// is a window onto it. It is the only file that reaches past Triforge.Api for drawing. Where it cannot be done, the land
/// trembles by a pixel or two as the wide camera moves; the rooms stay whole.
internal static class InBetween
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // Whole: null, or the picture a window is cut from, and where
    private static readonly Dictionary<object, (object Whole, int X, int Y)> s_pieces = new(ReferenceEqualityComparer.Instance);
    private static readonly List<(IList List, int At, object Piece, int X, int Y, int SrcX, int SrcY, bool Window)> s_found = new();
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

    /// Such pictures are made, or may be, and their pieces cannot be moved (another Triforge): then the land below can tremble.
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

    /// Such pictures are made, or may be.
    public static bool MayBe => Works || Shakes;

    /// For the tests: as if this Triforge were another one.
    internal static void Break() => Fail(new InvalidOperationException("a test"));

    /// A frame's pieces are told anew.
    public static void Clear()
    {
        s_pieces.Clear();
        s_found.Clear();
        s_searched = false;
    }

    /// This picture, drawn for this frame, stays where it is on the screen.
    public static void Still(ModImage picture) => s_pieces[s_pixels.GetValue(picture)] = (null, 0, 0);

    /// This one goes with the room, but what is seen in it stays still: the picture it is cut from, and where.
    public static void Window(ModImage picture, ModImage whole, int x, int y) => s_pieces[s_pixels.GetValue(picture)] = (s_pixels.GetValue(whole), x, y);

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
            foreach (var (list, at, piece, x, y, srcX, srcY, window) in s_found)
            {
                if (at >= list.Count || !ReferenceEquals(s_image.GetValue(list[at]), s_image.GetValue(piece)))
                {
                    continue;
                }
                s_x.SetValue(piece, window ? x - camX : x + shiftX);
                s_y.SetValue(piece, window ? y - camY : y - shiftY);
                if (window)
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
                s_found.Add((list, i, piece, x, y, told.X, told.Y, told.Whole != null));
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
