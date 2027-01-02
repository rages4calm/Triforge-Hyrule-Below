using System.Diagnostics;
using System.IO.Compression;
using Triforge;
using Triforge.Api;
using Triforge.Host;
using Triforge.Host.DevTools;
using Triforge.Modding;
using Triforge.ZeldaGame;

// lab PROFILE ASSETS FRAMES [--SHOT=F;F.. --OUT=DIR --HOLD=from-to:mask;.. --DRAW=1 --anything the mod reads]
internal static class Lab
{
    sealed class Services : IHostServices
    {
        public bool PortAdditions => true; public void OpenOptions() { } public void ResetToTitle() => ZeldaRtl.Reset(true); public void Quit() => Stop = true;
        public void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape) { } public void NoteViewShift(int x, int y) { } public (int X, int Y) ViewShiftOffset() => (0, 0);
        public (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY) => (0, 0); public bool HudMoved => false; public float HudSize => 1;
        public HudSpot HudPlace(HudPiece piece) => HudSpot.Usual; public HudSpot HudPicturePlace(int x, int y, int width, int height, string of) => HudSpot.Usual;
    }
    static bool Stop;
    // the robot of a mod's lab build: HyruleBelow.Lab.Robot.Keys are its buttons, .Finished ends the run
    static System.Reflection.FieldInfo s_keys, s_done; static bool s_looked;
    static int RobotKeys()
    {
        if (!s_looked)
        {
            s_looked = true;
            foreach (var m in AppDomain.CurrentDomain.GetAssemblies()) if (m.GetType("HyruleBelow.Lab.Robot") is { } robot) { s_keys = robot.GetField("Keys"); s_done = robot.GetField("Finished"); }
        }
        return s_keys == null ? 0 : (int)s_keys.GetValue(null);
    }
    static string Get(string n, string d = "") => LaunchArgs.Get(n) ?? d;

    static int Main(string[] a)
    {
        LaunchArgs.Use(a.Skip(3)); var t = Stopwatch.StartNew(); int frames = int.Parse(a[2]);
        GameFolders.PlayProfile(Path.GetFullPath(a[0])); GameFolders.UseAssets(Path.GetFullPath(a[1]));
        var runner = new GameRunner(new AudioOutput(), new AutoTest(false)); Rec.Open(Get("WAV"), Get("REC"));   // --WAV=FILE: the sound of the frames counted; --REC=FILE:FROM-TO: their pictures, raw RGB, one after the other
        GameHost.Services = new Services(); ModHost.Connect(); GameHost.Events = new Triforge.Engine.Settings.GameFileEvents(GameHost.Events);
        Triforge.Engine.Settings.SettingsStore.Applied += runner.ApplySettings;
        var cfg = GameStartup.LoadSettings(); GameStartup.LoadGame(cfg); runner.ApplySettings(); GameStartup.ConfigureGame(cfg); GameStartup.ApplyPictureShape(cfg);
        ModImage.Decoder = Png.Read; ModLoader.LoadAll(); if (!ModLoading.Finished) ModLoading.Finish(); ModStartup.FinishMods(); if (!ModHooks.Started) ModHooks.Start();
        foreach (var e in ModLoader.Entries) if (e.Problem.Length != 0) Console.WriteLine($"mod not loaded: {e.Folder}: {e.Problem}");
        long boot = t.ElapsedMilliseconds; var shots = Get("SHOT").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet(); string dir = Get("OUT", "."); var names = new Dictionary<int, string>();
        var hold = Get("HOLD").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => { var r = h.Split(':'); var f = r[0].Split('-'); return (From: int.Parse(f[0]), To: int.Parse(f[1]), Mask: int.Parse(r[1])); }).ToArray();
        int w = 256 + ZeldaRtl.Env.ppu.extraLeftRight * 2, h = cfg.ExtendY ? 240 : 224; var buf = new byte[w * h * 4]; bool all = Get("DRAW") == "1";
        // (the picture is larger while the camera stands back: several Links in one picture)
        void Fit() { int wide = 256 + ZeldaRtl.Env.ppu.extraLeftRight * 2, high = (cfg.ExtendY ? 240 : 224) + ZeldaRtl.Env.ppu.moreRows; if (wide != w || high != h) { (w, h) = (wide, high); buf = new byte[w * h * 4]; } }
        // (from far away the HUD keeps its size on the screen: the picture is put into the player's own shape twice as large, the HUD over it)
        void Apart() { var ppu = ZeldaRtl.Env.ppu; ppu.hudApart = w > 256 + ppu.ownLeftRight * 2 && Get("FLAT") != "1"; }
        void Shot(string path)
        {
            var ppu = ZeldaRtl.Env.ppu; int ow = 256 + ppu.ownLeftRight * 2, oh = cfg.ExtendY ? 240 : 224;
            if (!ppu.hudApart) { Png.Write(path, buf, w, h); return; }
            ppu.hudApart = false; var clean = buf;
            var big = new byte[ow * oh * 16]; int off = ppu.roomSide - ppu.ownLeftRight;
            for (int y = 0; y < oh * 2; y++) for (int x = 0; x < ow * 2; x++)
            {
                int to = (y * ow * 2 + x) * 4, from = (y * h / (oh * 2) * w + x * w / (ow * 2)) * 4; uint hud = ppu.hudApartPixels[y / 2 * ppu.roomWidth + x / 2 + off]; float a = (hud >> 24) / 255f;
                for (int c = 0; c < 3; c++) big[to + c] = (byte)(clean[from + c] * (1 - a) + (hud >> (16 - c * 8) & 255) * (a > 0 ? 1 : 0));
            }
            Png.Write(path, big, ow * 2, oh * 2);
        }
        double draw = 0, run = 0; int drawn = 0, bad = 0; t.Restart();
        // the frames counted (shots, buttons, FRAMES) start once Link is at the place asked (TF_TESTHERE)
        bool wait = LaunchArgs.Has("TF_TESTHERE"); int start = 0; while (wait && !EditorTest.IsReady && !EditorTest.HasFailed && start < 6000) { runner.RunFrame(0); Rec.Sound(false); start++; if (ZeldaRtl.RunFrameExceptionCount != bad && bad++ < 5) Console.WriteLine($"start frame {start}: {ZeldaRtl.LastRunFrameException}"); }
        if (wait) Console.WriteLine($"lab: {(EditorTest.IsReady ? "there" : "NOT there")} after {start} frames, {t.ElapsedMilliseconds} ms"); t.Restart();
        for (int f = 1; f <= frames && !Stop; f++)
        {
            if (s_done != null && (bool)s_done.GetValue(null)) { Console.WriteLine($"lab: finished at frame {f}"); frames = f; break; }
            if (f == 120 && Get("BANK") is { Length: > 0 } bank) { if (bank == "out") Misc.LoadOverworldSongs(); else Misc.LoadCreditsSongs(); } int keys = RobotKeys(); foreach (var x in hold) if (f >= x.From && f <= x.To) keys |= x.Mask;
            double t0 = t.Elapsed.TotalMilliseconds; int before = ZeldaRtl.RunFrameExceptionCount; runner.RunFrame(keys); Rec.Sound(true); double t1 = t.Elapsed.TotalMilliseconds; run += t1 - t0;
            if (ZeldaRtl.RunFrameExceptionCount != before && bad++ < 5) Console.WriteLine($"frame {f}: {ZeldaRtl.LastRunFrameException}");
            // (where the view is comes from the picture before: a shot has a few pictures before it)
            // (the mod's lab may ask for a shot by name, in three frames: AppContext.SetData("lab.shot", name))
            if (AppContext.GetData("lab.shot") is string named) { AppContext.SetData("lab.shot", null); shots.Add(f + 3); names[f + 3] = named; }
            bool rec = Rec.Wants(f); if (all || rec || shots.Contains(f) || shots.Contains(f + 1) || shots.Contains(f + 2) || shots.Contains(f + 3)) { Fit(); if (shots.Contains(f)) Apart(); Array.Clear(buf); ZeldaRtl.DrawPpuFrame(buf, w * 4, runner.RenderFlags); draw += t.Elapsed.TotalMilliseconds - t1; drawn++; }
            if (rec) Rec.Picture(buf, w, h);
            if (shots.Contains(f)) { Directory.CreateDirectory(dir); Shot(Path.Combine(dir, $"{names.GetValueOrDefault(f, "f" + f)}.png")); }
        }
        if (dir != ".") { Fit(); Apart(); Array.Clear(buf); ZeldaRtl.DrawPpuFrame(buf, w * 4, runner.RenderFlags); Directory.CreateDirectory(dir); Shot(Path.Combine(dir, "last.png")); }
        Console.WriteLine($"lab: boot {boot} ms, {frames} frames in {t.ElapsedMilliseconds} ms ({run / Math.Max(1, frames):F2} ms a frame, picture {draw / Math.Max(1, drawn):F2} ms), {w}x{h}, module {Ram.main_module_index:X}/{Ram.submodule_index:X} room {Ram.dungeon_room_index:X} link {Ram.link_x_coord},{Ram.link_y_coord}, errors {ZeldaRtl.RunFrameExceptionCount}");
        Rec.Close(w, h); try { ModLoader.UnloadAll(); } catch (Exception e) { Console.WriteLine("unload: " + e.Message); }
        return ZeldaRtl.RunFrameExceptionCount == 0 ? 0 : 1;
    }
}

internal static class Png
{
    static readonly uint[] Crc = Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ c >> 1 : c >> 1; return c; }).ToArray();
    static void Chunk(Stream s, string type, byte[] d)
    {
        void U(uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        U((uint)d.Length); uint c = 0xffffffff; foreach (byte b in type.Select(x => (byte)x).Concat(d)) { s.WriteByte(b); c = Crc[(c ^ b) & 255] ^ c >> 8; } U(~c);
    }
    static byte[] Int2(int a, int b, params byte[] more) => new[] { (byte)(a >> 24), (byte)(a >> 16), (byte)(a >> 8), (byte)a, (byte)(b >> 24), (byte)(b >> 16), (byte)(b >> 8), (byte)b }.Concat(more).ToArray();
    public static void Write(string file, byte[] bgrx, int w, int h)
    {
        var raw = new byte[(w * 3 + 1) * h]; for (int y = 0, o = 0; y < h; y++) { raw[o++] = 0; for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; raw[o++] = bgrx[i + 2]; raw[o++] = bgrx[i + 1]; raw[o++] = bgrx[i]; } }
        using var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Fastest, true)) z.Write(raw);
        using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); Chunk(f, "IHDR", Int2(w, h, 8, 2, 0, 0, 0)); Chunk(f, "IDAT", m.ToArray()); Chunk(f, "IEND", []);
    }
    // the plain kinds: 8 bits, grey / RGB / palette / RGBA, not interlaced
    public static (int, int, uint[]) Read(Stream s)
    {
        using var ms = new MemoryStream(); s.CopyTo(ms); var b = ms.ToArray(); int p = 8, w = 0, h = 0, type = 0; var data = new MemoryStream(); byte[] pal = null, tr = null; int I(int o) => b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3];
        while (p < b.Length) { int n = I(p); string k = System.Text.Encoding.ASCII.GetString(b, p + 4, 4); int o = p + 8; if (k == "IHDR") { w = I(o); h = I(o + 4); type = b[o + 9]; } else if (k == "PLTE") pal = b[o..(o + n)]; else if (k == "tRNS") tr = b[o..(o + n)]; else if (k == "IDAT") data.Write(b, o, n); p += n + 12; }
        data.Position = 0; using var z = new ZLibStream(data, CompressionMode.Decompress); using var r = new MemoryStream(); z.CopyTo(r); var d = r.ToArray(); int c = type switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, _ => 4 }, row = w * c; var line = new byte[row]; var px = new uint[w * h];
        for (int y = 0, q = 0; y < h; y++)
        {
            int f = d[q++]; var old = (byte[])line.Clone();
            for (int x = 0; x < row; x++) { int l = x >= c ? line[x - c] : 0, u = y > 0 ? old[x] : 0, ul = y > 0 && x >= c ? old[x - c] : 0, v = d[q++]; int pa = Math.Abs(u - ul), pb = Math.Abs(l - ul), pc = Math.Abs(l + u - 2 * ul); line[x] = (byte)(v + f switch { 1 => l, 2 => u, 3 => (l + u) / 2, 4 => pa <= pb && pa <= pc ? l : pb <= pc ? u : ul, _ => 0 }); }
            for (int x = 0; x < w; x++) { int i = x * c; px[y * w + x] = type switch { 0 => 0xff000000u | (uint)line[i] * 0x10101, 2 => 0xff000000u | (uint)(line[i + 2] << 16 | line[i + 1] << 8 | line[i]), 3 => (uint)((tr != null && line[i] < tr.Length ? tr[line[i]] : 255) << 24 | pal[line[i] * 3 + 2] << 16 | pal[line[i] * 3 + 1] << 8 | pal[line[i] * 3]), 4 => (uint)line[i + 1] << 24 | (uint)line[i] * 0x10101, _ => (uint)(line[i + 3] << 24 | line[i + 2] << 16 | line[i + 1] << 8 | line[i]) }; }
        }
        return (w, h, px);
    }
}

// pictures and sound of a scene, frame for frame (735 samples a frame at 44100: exactly 60 frames a second), nothing audible
internal static class Rec
{
    const int Rate = 44100, Each = Rate / 60; static FileStream s_wav, s_pic; static int s_from, s_to, s_n; static string s_name; static readonly short[] s_block = new short[Each * 2]; static byte[] s_row = [];
    public static void Open(string wav, string rec) { if (wav != "") { s_wav = File.Create(wav); s_wav.Write(new byte[44]); } if (rec != "") { int c = rec.LastIndexOf(':'); s_name = rec[..c]; var r = rec[(c + 1)..].Split('-'); (s_from, s_to) = (int.Parse(r[0]), int.Parse(r[1])); s_pic = new FileStream(s_name, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20); } }
    public static bool Wants(int f) => s_pic != null && f >= s_from && f <= s_to;
    public static void Sound(bool keep) { if (s_wav == null) return; ZeldaRtl.RenderAudio(s_block, Each, 2); Audio.DiscardUnusedAudioFrames(); if (keep) { var b = new byte[s_block.Length * 2]; Buffer.BlockCopy(s_block, 0, b, 0, b.Length); s_wav.Write(b); } }
    public static void Picture(byte[] bgrx, int w, int h) { if (s_row.Length != w * h * 3) s_row = new byte[w * h * 3]; for (int i = 0, o = 0; o < s_row.Length; i += 4) { s_row[o++] = bgrx[i + 2]; s_row[o++] = bgrx[i + 1]; s_row[o++] = bgrx[i]; } s_pic.Write(s_row); s_n++; }
    public static void Close(int w, int h)
    {
        if (s_pic != null) { s_pic.Dispose(); File.WriteAllText(s_name + ".txt", $"{w} {h} {s_from} {s_n}"); Console.WriteLine($"rec: {s_n} pictures {w}x{h} from frame {s_from}"); } if (s_wav == null) return;
        int data = (int)s_wav.Length - 44; s_wav.Position = 0; using var b = new BinaryWriter(s_wav); b.Write("RIFF"u8); b.Write(36 + data); b.Write("WAVEfmt "u8); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(Rate); b.Write(Rate * 4); b.Write((short)4); b.Write((short)16); b.Write("data"u8); b.Write(data); Console.WriteLine($"wav: {data / 4 / (double)Rate:F2} s");
    }
}
