using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

/// A see-through window that always stays on top.
unsafe class Layer : IDisposable
{
    public static readonly Dictionary<IntPtr, Layer> All = new Dictionary<IntPtr, Layer>();
    /// Without a compositor X11 can't blend windows, so they are cut out along the character's edge instead.
    public static bool Blending = true;
    readonly IntPtr d = Native.d, win, gc, visual, map; Surface s; bool cut;
    IntPtr image; X.Shm* shm; int iw, ih, stride, px = int.MinValue, py, pw, ph;

    public Layer(bool clickable)
    {
        if (X.XMatchVisualInfo(d, X.XDefaultScreen(d), 32, 4, out var v) == 0) throw new InvalidOperationException("This screen can't show see-through windows (it needs 32-bit colour)");
        visual = v.visual; map = X.XCreateColormap(d, Native.root, visual, 0);
        var a = new X.Attributes { overrideRedirect = 1, colormap = map, bitGravity = 1, events = (IntPtr)(clickable ? 4 : 0) };
        win = X.XCreateWindow(d, Native.root, 0, 0, 1, 1, 0, 32, 1, visual, (IntPtr)(2 | 8 | 0x10 | 0x200 | 0x800 | 0x2000), ref a); gc = X.XCreateGC(d, win, IntPtr.Zero, IntPtr.Zero);
        X.XStoreName(d, win, "Cat Cursor layer"); var kind = X.XInternAtom(d, "_NET_WM_WINDOW_TYPE_DND", 0); X.XChangeProperty(d, win, X.XInternAtom(d, "_NET_WM_WINDOW_TYPE", 0), (IntPtr)4, 32, 0, &kind, 1);      // a type that gets no shadow or fade
        if (!clickable) { var none = X.XFixesCreateRegion(d, null, 0); X.XFixesSetWindowShapeRegion(d, win, 2, 0, 0, none); X.XFixesDestroyRegion(d, none); }        // clicks go through it
        All[win] = this;
    }
    public virtual void Pressed(int button) { }
    public Surface Canvas(int w, int h) { if (s == null || s.w != w || s.h != h) { s?.Dispose(); s = new Surface(w, h); } return s; }

    void Room(int w, int h)      // a picture the X server can read straight from memory
    {
        if (image != IntPtr.Zero && iw >= w && ih >= h) return;
        Drop(); iw = (w + 63) / 64 * 64; ih = (h + 63) / 64 * 64;
        if (X.XShmQueryExtension(d) != 0 && Marshal.PtrToStringUTF8(X.XDisplayString(d)) is string n && (n.StartsWith(":") || n.StartsWith("unix")))
        {
            shm = (X.Shm*)NativeMemory.AllocZeroed((nuint)sizeof(X.Shm)); shm->id = X.shmget(0, (nint)iw * ih * 4, 0x380); shm->addr = shm->id < 0 ? -1 : X.shmat(shm->id, IntPtr.Zero, 0);
            if (shm->addr != -1) image = X.XShmCreateImage(d, visual, 32, 2, shm->addr, shm, iw, ih);
            if (image != IntPtr.Zero) { X.XShmAttach(d, shm); X.XSync(d, 0); X.shmctl(shm->id, 0, IntPtr.Zero); }
            else { if (shm->addr != -1) X.shmdt(shm->addr); if (shm->id >= 0) X.shmctl(shm->id, 0, IntPtr.Zero); NativeMemory.Free(shm); shm = null; }
        }
        if (image == IntPtr.Zero) image = X.XCreateImage(d, visual, 32, 2, 0, Marshal.AllocHGlobal(iw * ih * 4), iw, ih, 32, iw * 4);
        stride = *(int*)(image + 44);
    }
    void Drop()
    {
        if (image == IntPtr.Zero) return;
        if (shm != null) { X.XShmDetach(d, shm); X.XSync(d, 0); *(IntPtr*)(image + 16) = IntPtr.Zero; X.XDestroyImage(image); X.shmdt(shm->addr); NativeMemory.Free(shm); shm = null; }
        else { Marshal.FreeHGlobal(*(IntPtr*)(image + 16)); *(IntPtr*)(image + 16) = IntPtr.Zero; X.XDestroyImage(image); }
        image = IntPtr.Zero;
    }
    /// Shows the top left w x h pixels of the canvas, or all of it.
    public void Present(int x, int y, double alpha, int w = 0, int h = 0)
    {
        if (w <= 0) w = s.w; if (h <= 0) h = s.h; Room(w, h); byte* to = (byte*)*(IntPtr*)(image + 16); uint k = (uint)Math.Round(256 * Math.Max(0, Math.Min(1, alpha)));
        for (int r = 0; r < h; r++)
        {
            uint* a = (uint*)s.bits + r * s.w, b = (uint*)(to + r * stride);
            if (k == 256) System.Buffer.MemoryCopy(a, b, w * 4, w * 4);
            else for (int i = 0; i < w; i++) { uint c = a[i]; b[i] = c == 0 ? 0 : ((c & 0xFF00FF) * k >> 8 & 0xFF00FF) | ((c >> 8 & 0xFF00FF) * k & 0xFF00FF00); }
        }
        if (!Blending) Cut(w, h, k); else if (cut) { cut = false; X.XShapeCombineMask(d, win, 0, 0, 0, IntPtr.Zero, 0); }
        if (x != px || y != py || w != pw || h != ph) { if (w == pw && h == ph) X.XMoveWindow(d, win, x, y); else X.XMoveResizeWindow(d, win, x, y, w, h); px = x; py = y; pw = w; ph = h; }
        if (shm != null) X.XShmPutImage(d, win, gc, image, 0, 0, 0, 0, w, h, 0); else X.XPutImage(d, win, gc, image, 0, 0, 0, 0, w, h);
        X.XSync(d, 0);      // the server is done with the picture, so it can be painted over
    }
    void Cut(int w, int h, uint k)
    {
        cut = true; int row = (w + 7) / 8; var bits = new byte[row * h];
        if (k > 128) for (int y = 0; y < h; y++) { uint* a = (uint*)s.bits + y * s.w; for (int x = 0; x < w; x++) if (a[x] >> 24 > 110) bits[y * row + x / 8] |= (byte)(1 << (x & 7)); }
        var m = X.XCreateBitmapFromData(d, win, bits, w, h); X.XShapeCombineMask(d, win, 0, 0, 0, m, 0); X.XFreePixmap(d, m);
    }
    public void Move(int x, int y) { if (x == px && y == py) return; px = x; py = y; X.XMoveWindow(d, win, x, y); X.XFlush(d); }
    public void Show(bool on) { if (on) X.XMapWindow(d, win); else X.XUnmapWindow(d, win); }
    public void Raise() => X.XRaiseWindow(d, win);
    public void Under(Layer top) { var c = new X.Changes { sibling = top.win, mode = 1 }; X.XConfigureWindow(d, win, 0x60, ref c); }
    public void Dispose() { All.Remove(win); Drop(); X.XFreeGC(d, gc); X.XDestroyWindow(d, win); X.XFreeColormap(d, map); X.XFlush(d); s?.Dispose(); s = null; }
}

/// The yarn's window. It hears the mouse button, unlike the others.
sealed class Ball : Layer
{
    public Action grab, away; public Ball() : base(true) { }
    public override void Pressed(int button) { if (button == 1) grab(); else if (button == 3) away(); }
}

/// Hears clicks and scrolling anywhere on the screen. It never asks for the keyboard.
sealed unsafe class Ears
{
    public int left, right, other, events; public double scroll;
    readonly IntPtr d = Native.d; readonly int input; readonly IntPtr idle; readonly byte[] map = new byte[32];
    public Ears()
    {
        int major = 2, minor = 2; if (X.XQueryExtension(d, "XInputExtension", out input, out _, out _) == 0 || X.XIQueryVersion(d, ref major, ref minor) != 0) throw new InvalidOperationException("This screen doesn't offer XInput 2.2, which is needed to follow the mouse");
        byte* bits = stackalloc byte[4]; foreach (int k in new[] { 15, 16, 17, 22, 23, 24 }) bits[k / 8] |= (byte)(1 << k % 8);        // raw buttons, movement and touch
        var m = new X.Mask { device = 1, length = 4, bits = bits }; X.XISelectEvents(d, Native.root, &m, 1);
        if (X.XSyncQueryExtension(d, out _, out _) != 0 && X.XSyncInitialize(d, out _, out _) != 0)
        { var l = X.XSyncListSystemCounters(d, out int n); for (int i = 0; i < n; i++) if (Marshal.PtrToStringUTF8(l[i].name) == "IDLETIME") idle = l[i].id; if (l != null) X.XSyncFreeSystemCounterList(l); }
        Buttons();
    }
    /// The user may have swapped the buttons for the left hand.
    public void Buttons() { for (int i = 0; i < map.Length; i++) map[i] = (byte)(i + 1); X.XGetPointerMapping(d, map, map.Length); }
    /// Milliseconds since anything was pressed or moved, or -1. This says that something happened, never what.
    public long Idle() { if (idle == IntPtr.Zero) return -1; long v; if (X.XSyncQueryCounter(d, idle, &v) == 0) return -1; return (v & 0xffffffff) << 32 | (long)((ulong)v >> 32); }

    public void Listen()
    {
        while (X.XPending(d) > 0)
        {
            X.XNextEvent(d, out var e);
            if (e.type == 4 && Layer.All.TryGetValue(e.window, out var l)) l.Pressed(e.button);
            if (e.type != 35 || e.extension != input || X.XGetEventData(d, ref e) == 0) continue;
            events++;
            if (e.kind == 15) { int b = *(int*)(e.data + 56); if (b >= 1 && b <= map.Length) b = map[b - 1]; if (b == 1) left++; else if (b == 3) right++; else if (b == 2) other++; else if (b == 4 || b == 7) scroll += 6; else if (b == 5 || b == 6) scroll -= 6; }
            X.XFreeEventData(d, ref e);
        }
    }
    public void Clear() { left = right = other = events = 0; scroll = 0; }
}

/// The cat on the screen. Runs on its own thread, so a busy settings window never makes it stutter.
sealed unsafe class Overlay
{
    readonly Model model; Thread thread; volatile bool stop;
    readonly ConcurrentQueue<Action> todo = new ConcurrentQueue<Action>();
    public Follower follower; public Yarn yarn;
    public volatile bool HasYarn, HasPower, Typing, Hidden;
    /// Self-test only: replaces the real mouse, and sees every finished frame.
    public Func<double, MouseSample?> script; public Action<double, Surface, Follower> watch; public Action done;
    public Exception failed;

    public Overlay(Model m) { model = m; }
    public void Start()
    {
        if (thread != null) return;
        stop = false; thread = new Thread(() => { try { Loop(); } catch (Exception e) { failed = e; Program.Oops(e); } }) { IsBackground = true, Name = "cat" }; thread.Start();
    }
    public void Stop() { if (thread == null) return; stop = true; if (Thread.CurrentThread != thread) thread.Join(3000); thread = null; HasYarn = false; }
    public void ToggleYarn() => todo.Enqueue(() => { if (yarn.Present) yarn.Remove(); else yarn.Toss(); });

    /// X shows the arrow again by itself when this connection ends, even if the app is killed.
    void Hide(bool on) { if (on == Hidden) return; Hidden = on; if (on) X.XFixesHideCursor(Native.d, Native.root); else X.XFixesShowCursor(Native.d, Native.root); }
    static bool Composited() => X.XGetSelectionOwner(Native.d, X.XInternAtom(Native.d, "_NET_WM_CM_S" + X.XDefaultScreen(Native.d), 0)) != IntPtr.Zero;
    static bool Busy()
    {
        var c = X.XFixesGetCursorImage(Native.d); if (c == null) return false;
        string n = Marshal.PtrToStringUTF8(c->name) ?? ""; X.XFree((IntPtr)c); return n == "watch" || n == "wait" || n == "progress" || n == "left_ptr_watch" || n == "half-busy";
    }
    /// Is a menu open under the pointer?
    static bool Menu(IntPtr top)
    {
        IntPtr d = Native.d; foreach (var t in X.Property(d, top, "_NET_WM_WINDOW_TYPE")) foreach (var n in new[] { "POPUP_MENU", "DROPDOWN_MENU", "MENU", "COMBO" }) if (t == X.XInternAtom(d, "_NET_WM_WINDOW_TYPE_" + n, 0)) return true;
        return false;
    }
    /// A full-screen game: it covers the screen and asks the compositor to step aside.
    static bool Game()
    {
        IntPtr d = Native.d; var a = X.Property(d, Native.root, "_NET_ACTIVE_WINDOW"); if (a.Length == 0) return false; var direct = X.Property(d, a[0], "_NET_WM_BYPASS_COMPOSITOR");
        return direct.Length > 0 && direct[0] == 1 && Array.IndexOf(X.Property(d, a[0], "_NET_WM_STATE"), X.XInternAtom(d, "_NET_WM_STATE_FULLSCREEN", 0)) >= 0;
    }
    static void Dot(Layer l, double S)
    {
        int n = (int)Math.Ceiling(9 * S) + 2 | 1; var c = l.Canvas(n, n); c.Clear(); float r = 4.5f * (float)S, q = r - 1.5f * (float)S, m = n / 2f;
        using (var g = Graphics.FromImage(c.bmp)) using (var b = new SolidBrush(Color.FromArgb(64, 64, 64))) { g.FillEllipse(Brushes.White, m - r, m - r, 2 * r, 2 * r); g.FillEllipse(b, m - q, m - q, 2 * q, 2 * q); }
    }

    void Loop()
    {
        var d = Native.d = X.XOpenDisplay(null); if (d == IntPtr.Zero) throw new InvalidOperationException("The X11 screen can't be reached");
        Native.root = X.XDefaultRootWindow(d); int fa = 5, fb = 0; X.XFixesQueryVersion(d, ref fa, ref fb); Hidden = Typing = false; Layer.All.Clear();
        try { Native.Refresh(); Layer.Blending = Composited(); Run(d); } finally { Hidden = false; X.XCloseDisplay(d); }
    }
    void Run(IntPtr d)
    {
        var ears = new Ears();
        using (var win = new Layer(false)) using (var power = new PowerLayer(win)) using (var dot = new Layer(false))
        {
            yarn = new Yarn(); follower = new Follower();
            Native.GetCursorPos(out var at); double S = Native.scale, before = 0, slow = 1, raise = 0, rare = 0, fade = 1, scripted = 0, step = 1.0 / Native.Rate();
            follower.jump(new P2(at.x / S + 60, -at.y / S + 30)); win.Canvas(8, 8).Clear(); win.Present(at.x, at.y, 0); win.Show(true);
            float? volume = SystemVolume.Read(), said = null; bool busy = false, menu = false, away = false, dotted = false; long lastInput = 0; double painted = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!stop)
            {
                while (todo.TryDequeue(out var job)) job();
                double now = clock.Elapsed.TotalSeconds, dt = Math.Max(0.001, Math.Min(0.05, now - before)); before = now; slow += dt; raise += dt; rare += dt;
                long idle = ears.Idle(), input = idle < 0 ? 0 : clock.ElapsedMilliseconds - idle; ears.Listen();     // in this order, so a mouse move is never taken for typing
                X.XQueryPointer(d, Native.root, out _, out var top, out at.x, out at.y, out _, out _, out int held);

                if (slow > 0.2)     // things that only need checking a few times a second
                {
                    slow = 0; var v = SystemVolume.Read(); if (v is float a && volume is float b && Math.Abs(a - b) > 0.004f) said = a; volume = v;
                    busy = Busy(); menu = Menu(top); away = script == null && Game(); Layer.Blending = Composited();
                }
                if (rare > 2)
                {
                    rare = 0; Native.Refresh(); ears.Buttons(); step = 1.0 / Native.Rate();
                    double s2 = Native.scale; if (s2 != S) { follower.jump(new P2(follower.pos.x * S / s2, follower.pos.y * S / s2)); power.Clear(); S = s2; }
                }
                MouseSample m;
                if (script != null) { scripted += dt; if (!(script(scripted) is MouseSample x)) { yarn.Remove(); done?.Invoke(); return; } m = x; }
                else
                {
                    m = new MouseSample { p = new P2(at.x / S, -at.y / S), left = (held & 0x100) != 0, right = (held & 0x400) != 0, other = (held & 0x200) != 0, leftClicks = ears.left, rightClicks = ears.right, otherClicks = ears.other, scroll = ears.scroll, volume = said, busy = busy, small = menu };
                    if (said != null) Typing = false; said = null;
                }
                // Something was typed if there was input and the mouse did nothing. No key is ever read.
                if (input > lastInput + 15) { lastInput = input; if (ears.events == 0 && model.set.hideTyping && follower.idle > 0.3) Typing = true; }
                ears.Clear();

                double k = model.set.size / 100; follower.size = k; follower.allowSleep = model.set.naps;
                var was = follower.pos; follower.step(dt, m);
                if (script == null && follower.cue is Act cue) model.Sound(cue);
                if (follower.idle < 0.05) Typing = false;

                bool hide = script == null && model.set.hidePointer && !away; Hide(hide);
                if (hide && model.set.showDot && !Typing)
                {
                    if (painted != S) { painted = S; Dot(dot, S); dot.Present(at.x - (int)(9 * S + 2) / 2, at.y - (int)(9 * S + 2) / 2, 1); }
                    dot.Move(at.x - (int)(9 * S + 2) / 2, at.y - (int)(9 * S + 2) / 2);
                    if (!dotted) { dotted = true; dot.Show(true); dot.Present(at.x - (int)(9 * S + 2) / 2, at.y - (int)(9 * S + 2) / 2, 1); dot.Raise(); }
                }
                else if (dotted) { dotted = false; dot.Show(false); }
                if (raise > 1) { raise = 0; win.Raise(); power.Raise(); if (dotted) dot.Raise(); }        // other always-on-top windows may have covered us

                fade += ((Typing || away ? 0 : 1) - fade) * (1 - Math.Exp(-10 * dt));
                double z = S * k * follower.shrink, x0 = follower.pos.x * S - Rig.OriginX * z, y0 = -follower.pos.y * S + Rig.OriginY * z;
                int left = (int)Math.Floor(x0), bottom = (int)Math.Ceiling(y0), w = (int)Math.Ceiling(Rig.CanvasW * z) + 1, h = (int)Math.Ceiling(Rig.CanvasH * z) + 1;
                if (fade > 0.01 || script != null)
                {
                    var c = win.Canvas(w, h); Still.Live(c, follower.anim, model.Current, (float)z, (float)((left - x0) / z), (float)((y0 - bottom) / z));
                    win.Present(left, bottom - h, fade * model.set.opacity); watch?.Invoke(scripted, c, follower);
                }
                else win.Present(left, bottom - h, 0);
                power.Step(dt, model.Current, follower, S, fade, model.set.opacity); HasPower = power.Showing;
                yarn.Step(dt, at, m.left, S); HasYarn = yarn.Present;

                // Napping costs next to nothing: drop the frame rate when little is happening.
                bool quiet = follower.idle > 1.5 && M.hypot(follower.pos.x - was.x, follower.pos.y - was.y) < 0.05 && !yarn.Moving && !power.Showing;
                double wait = script == null && (follower.anim.act == Act.sleep && follower.idle > 45 || fade < 0.01) ? 0.055 : script == null && quiet ? 0.026 : step;
                wait -= clock.Elapsed.TotalSeconds - now; if (wait > 0.0005) Thread.Sleep(TimeSpan.FromSeconds(wait));
            }
            yarn.Remove();
        }
    }
}
