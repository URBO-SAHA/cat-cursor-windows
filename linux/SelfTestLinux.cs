using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

/// The checks that need a real X11 screen.
static partial class SelfTest
{
    static IntPtr d; static int sw, sh;
    static unsafe void Connect()
    {
        d = X.XOpenDisplay(null); if (d == IntPtr.Zero) throw new InvalidOperationException("No X11 screen"); var m = X.XRRGetMonitors(d, X.XDefaultRootWindow(d), 1, out int n);
        for (int i = 0; i < n; i++) { sw = Math.Max(sw, m[i].x + m[i].w); sh = Math.Max(sh, m[i].y + m[i].h); }
    }
    static unsafe void Shot(string path)
    {
        var i = X.XGetImage(d, X.XDefaultRootWindow(d), 0, 0, sw, sh, (IntPtr)(-1), 2); if (i == IntPtr.Zero) return; int row = *(int*)(i + 44); byte* p = (byte*)*(IntPtr*)(i + 16);
        using (var b = new Bitmap(sw, sh)) { for (int y = 0; y < sh; y++) { uint* a = (uint*)(p + y * row), o = (uint*)b.b.GetAddress(0, y); for (int x = 0; x < sw; x++) o[x] = a[x] | 0xFF000000; } b.Save(path, ImageFormat.Png); }
        X.XDestroyImage(i);
    }

    /// Puts the real overlay on the real screen, first with a scripted pointer, then with simulated mouse input.
    public static unsafe bool Screen(string dir)
    {
        Directory.CreateDirectory(dir); Connect(); double cx = sw / 2.0, cy = -sh / 2.0; var seen = new HashSet<Act>(); int n = 0, frames = 0; double next = 0; var end = new ManualResetEvent(false);
        var model = new Model(); model.set.sounds = false; model.Select("marmalade");
        var o = new Overlay(model) { done = () => end.Set() };
        o.script = t =>
        {
            var m = At(cx, cy);
            if (t < 1.5) m.p = new P2(cx + 300 * Math.Cos(t * 3), cy + 160 * Math.Sin(t * 3));
            else if (t < 3) m.leftClicks = t > 2.2 && !seen.Contains(Act.leftPaw) ? 1 : 0;
            else if (t < 4) m.scroll = 5;
            else if (t < 5.5) m.volume = t > 4.4 && !seen.Contains(Act.meow) ? 0.8f : (float?)null;
            else if (t < 7) m.p = new P2(cx + 160 * Math.Sin(t * 25), cy);
            else if (t > 10) return null;
            return m;
        };
        o.watch = (t, s, f) => { frames++; seen.Add(f.anim.act); if (t > next) { next = t + 0.5; s.bmp.Save(Path.Combine(dir, $"frame{++n:00}.png"), ImageFormat.Png); } };
        var w = System.Diagnostics.Stopwatch.StartNew(); o.Start(); Thread.Sleep(4800); Shot(Path.Combine(dir, "screen.png")); end.WaitOne(20000); double secs = w.Elapsed.TotalSeconds; o.Stop();
        Check("the cat runs on screen", o.failed == null && frames > 50, $"{frames} frames in {secs:0.0} s, {Renderer.Shared.Card}, blending: {Layer.Blending} {o.failed}");
        foreach (var a in new[] { Act.run, Act.leftPaw, Act.roll, Act.meow, Act.fall }) Check("shows " + a, seen.Contains(a));

        // Every hero in turn, chased around the screen and tapping
        foreach (var hero in Style.Builtins.Where(x => x.Power != Power.none))
        {
            model.Select(hero.id); end.Reset(); bool lit = false, shot = false; int drawn = 0; o = new Overlay(model) { done = () => end.Set() }; var self = o; var time = System.Diagnostics.Stopwatch.StartNew();
            o.script = t => { if (t > 2) return null; var m = At(cx + 0.35 * sw * Math.Sin(t * 5), cy + 0.3 * sh * Math.Cos(t * 4)); m.leftClicks = t > 1.5 && t < 1.52 ? 1 : 0; return m; };
            o.watch = (t, s, f) => { drawn++; lit |= self.HasPower; if (t > 1 && !shot) { shot = true; Thread.Sleep(30); Shot(Path.Combine(dir, "hero-" + hero.id + ".png")); } };
            o.Start(); end.WaitOne(20000); double took = time.Elapsed.TotalSeconds; o.Stop(); Check(hero.name + " shows its power", lit && o.failed == null, $"{drawn / took:0} frames a second {o.failed}");
        }
        model.Select("marmalade");

        // Real input, sent through X itself
        seen.Clear(); o = new Overlay(model); o.watch = (t, s, f) => { lock (seen) seen.Add(f.anim.act); }; o.Start(); Thread.Sleep(1500);
        void Move(double x, double y) { X.XTestFakeMotionEvent(d, -1, (int)(x * sw), (int)(y * sh), IntPtr.Zero); X.XFlush(d); }
        void Press(int b) { X.XTestFakeButtonEvent(d, b, 1, IntPtr.Zero); X.XTestFakeButtonEvent(d, b, 0, IntPtr.Zero); X.XFlush(d); }
        void Key(string k) { int c = X.XKeysymToKeycode(d, X.XStringToKeysym(k)); X.XTestFakeKeyEvent(d, c, 1, IntPtr.Zero); X.XTestFakeKeyEvent(d, c, 0, IntPtr.Zero); X.XFlush(d); }
        bool Saw(Act a) { lock (seen) return seen.Contains(a); }
        Check("hides the arrow", o.Hidden); Check("nothing typed yet", !o.Typing);
        for (int i = 0; i < 40; i++) { Move(0.3 + i * 0.01, 0.5); Thread.Sleep(15); } Thread.Sleep(900); X.XQueryPointer(d, X.XDefaultRootWindow(d), out _, out _, out int px, out int py, out _, out _, out _);
        Check("simulated mouse moves the pointer", Math.Abs(px - 0.69 * sw) < 5, px); Check("follows the real pointer", Saw(Act.run) || Saw(Act.walk)); double S = Native.ReadScale(d);
        Check("stands at the real pointer", M.hypot(o.follower.pos.x - px / S, o.follower.pos.y + py / S) < 45, $"{o.follower.pos.x:0},{o.follower.pos.y:0} pointer {px},{py}"); Shot(Path.Combine(dir, "live.png")); Check("moving isn't typing", !o.Typing);
        Press(3); Thread.Sleep(600); Check("hears a right click", Saw(Act.rightPaw)); Key("Escape"); Thread.Sleep(300);
        for (int i = 0; i < 6; i++) { Press(5); Thread.Sleep(60); } Thread.Sleep(300); Check("hears scrolling", Saw(Act.roll));
        Thread.Sleep(1200); Key("a"); Thread.Sleep(600); Check("steps aside while you type", o.Typing); Shot(Path.Combine(dir, "typing.png"));
        Move(0.5, 0.5); Thread.Sleep(100); Move(0.52, 0.5); Thread.Sleep(500); Check("comes back when you move", !o.Typing);
        o.ToggleYarn(); Thread.Sleep(500); Check("throws the yarn", o.HasYarn && o.failed == null); Shot(Path.Combine(dir, "yarn.png")); o.ToggleYarn(); Thread.Sleep(300); Check("puts the yarn away", !o.HasYarn);
        model.set.hidePointer = false; Thread.Sleep(500); Check("shows the arrow when asked", !o.Hidden); model.set.hidePointer = true; Thread.Sleep(500);
        o.Stop(); Check("gives the arrow back", !o.Hidden); Check("no errors", o.failed == null, o.failed); X.XCloseDisplay(d);
        File.WriteAllText(Path.Combine(dir, "screen.txt"), log.ToString()); return ok;
    }

    public static bool StudioTest(string dir)
    {
        Directory.CreateDirectory(dir); Connect(); string step = "start"; Exception bad = null; int code = 1;
        new Thread(() => { Thread.Sleep(95000); File.WriteAllText(Path.Combine(dir, "studio.txt"), log + "FAIL stuck at " + step + "\n"); Environment.Exit(4); }) { IsBackground = true }.Start();
        var life = new ClassicDesktopStyleApplicationLifetime { ShutdownMode = Avalonia.Controls.ShutdownMode.OnExplicitShutdown }; Program.Avalonia().SetupWithLifetime(life);
        Dispatcher.UIThread.UnhandledException += (o, e) => { bad = e.Exception; e.Handled = true; };
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                var model = new Model(); model.set.sounds = false; model.Select("tuxedo"); var s = new Studio(model); s.Show(); System.Threading.Tasks.Task Wait(double secs) => System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(secs));
                await Wait(1.5); Shot(Path.Combine(dir, "studio-screen.png")); s.Snap(Path.Combine(dir, "studio-style.png")); int steps = 0;
                foreach (var now in s.ClickEverything()) { step = now; await Wait(0.06); steps++; if (now == "cursor tab") { await Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); } if (now == "style Emoji") { await Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (bad != null) { Check(now, false, bad); break; } }
                Check("every button works", bad == null, steps + " presses"); Check("looking around changes nothing", model.custom.Count == 0, model.custom.Count);
                step = "own styles"; model.Select("fox"); model.Edit(x => x.fur = "3366FF"); model.Add(Style.Surprise()); await Wait(0.6); s.Snap(Path.Combine(dir, "studio-own.png")); Check("own styles appear", model.custom.Count == 2 && bad == null, bad);
                step = "closing"; s.Close(); await Wait(0.2); Check("closes", bad == null, bad); code = ok ? 0 : 1;
            }
            catch (Exception e) { Check(step, false, e); }
            File.WriteAllText(Path.Combine(dir, "studio.txt"), log.ToString()); life.Shutdown();
        });
        life.Start(Array.Empty<string>()); return code == 0;
    }
}
