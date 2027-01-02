using System.Reflection;
using Microsoft.Xna.Framework;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// The lab has no screens of mods: HB_PAGES=frame,frame,... opens the pages of the file select here, with the buttons of HB_KEYS,
/// and writes how they look in these frames (counted from the program's start) to page_FRAME.raw, 426 x 240 (HB_WIDE=256: 4:3).
internal static class PageHost
{
    private const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static ModScreen s_page;
    private static ScreenInput s_input;
    private static int s_frames, s_before, s_held;

    /// The buttons are the page's: the game reads none.
    public static bool IsOpen => s_page is { IsClosed: false };

    public static int Keys;

    private static Canvas s_canvas;
    private static double s_sum;
    private static int s_count;

    public static void Load()
    {
        var pages = typeof(Files).GetField("_page", Own);
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            s_frames++;
            ModScreen page = BuildPage.Current is { IsClosed: false } build ? build : (FilePage)pages.GetValue(Tower.Now.Part<Files>());
            if (page == null || page.IsClosed)
            {
                if (s_page != null)
                {
                    (s_page as BuildScreen)?.OnClose();
                    if (s_count > 0)
                    {
                        Tower.Say($"PAGE {s_sum / s_count:0.00} ms a frame");
                    }
                    Tower.Say($"PAGE closed at {s_frames}, module {Game.World.Module}, keys {Keys}, choice {(s_page as NewFilePage)?.Mode}, is closed {s_page.IsClosed}");
                }
                s_page = null;
                return;
            }
            if (page != s_page)
            {
                (s_page, s_before) = (page, 0);
                s_input = (ScreenInput)Activator.CreateInstance(typeof(ScreenInput), true);
                Tower.Say($"PAGE {page.GetType().Name} at {s_frames}");
            }
            Set("Frame", s_input.Frame + 1);
            Set("Held", (Buttons)Keys);
            Set("Pressed", (Buttons)(Keys & ~s_before));
            s_held = Keys == s_before ? s_held + 1 : 0;
            typeof(ScreenInput).GetField("RepeatTick", Own).SetValue(s_input, s_held > 20 && s_held % 5 == 0);
            s_before = Keys;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (TowerPost.IsBusy)
            {
                Thread.Sleep(15);   // (the lab is faster than any letter)
            }
            page.Update(s_input);
            if (page is BuildScreen && s_input.Frame > 1)
            {
                // (how long a frame of the building page takes, as the player has it: update and draw)
                s_canvas ??= (Canvas)Activator.CreateInstance(typeof(Canvas), Own, null, [Lab.Number("WIDE", 426), 240], null);
                page.Draw(s_canvas);
                double ms = watch.Elapsed.TotalMilliseconds;
                (s_sum, s_count) = (s_sum + ms, s_count + 1);
                if (ms > 12)
                {
                    Tower.Say($"PAGE slow: {ms:0.0} ms at {s_frames}");
                }
            }
            if (Lab.Text("PAGES").Split(',').Contains(s_frames.ToString()))
            {
                int wide = Lab.Number("WIDE", 426);
                var canvas = (Canvas)Activator.CreateInstance(typeof(Canvas), Own, null, [wide, 240], null);
                page.Draw(canvas);
                var px = (Color[])typeof(Canvas).GetField("Pixels", Own).GetValue(canvas);
                File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"page_{s_frames}.raw"), px.SelectMany(c => new[] { c.R, c.G, c.B }).ToArray());
            }
        });
    }

    private static void Set(string what, object value) => typeof(ScreenInput).GetProperty(what, Own).SetValue(s_input, value);
}
