using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

/// The parts of X11 the app uses. A connection belongs to one thread.
static unsafe class X
{
    [StructLayout(LayoutKind.Sequential)] public struct VisualInfo { public IntPtr visual, id; public int screen, depth, kind; public IntPtr r, g, b; public int map, bits; }
    [StructLayout(LayoutKind.Sequential)] public struct Attributes { public IntPtr backPixmap, backPixel, borderPixmap, borderPixel; public int bitGravity, winGravity, store; public IntPtr planes, pixel; public int saveUnder; public IntPtr events, dont; public int overrideRedirect; public IntPtr colormap, cursor; }
    [StructLayout(LayoutKind.Sequential)] public struct Changes { public int x, y, w, h, border; public IntPtr sibling; public int mode; }
    [StructLayout(LayoutKind.Sequential)] public struct Shm { public IntPtr seg; public int id; public IntPtr addr; public int readOnly; }
    [StructLayout(LayoutKind.Sequential)] public struct Monitor { public IntPtr name; public int primary, automatic, outputs, x, y, w, h, mw, mh; public IntPtr list; }
    [StructLayout(LayoutKind.Explicit, Size = 192)] public struct Event { [FieldOffset(0)] public int type; [FieldOffset(32)] public int extension; [FieldOffset(36)] public int kind; [FieldOffset(32)] public IntPtr window; [FieldOffset(48)] public IntPtr data; [FieldOffset(84)] public int button; }
    [StructLayout(LayoutKind.Sequential)] public struct Counter { public IntPtr name, id; public int stepHi; public uint stepLo; }
    [StructLayout(LayoutKind.Sequential)] public struct Mask { public int device, length; public byte* bits; }
    [StructLayout(LayoutKind.Sequential)] public struct CursorImage { public short x, y; public ushort w, h, hotX, hotY; public IntPtr serial, pixels, atom, name; }

    const string L = "libX11.so.6", E = "libXext.so.6", F = "libXfixes.so.3", I = "libXi.so.6", R = "libXrandr.so.2", T = "libXtst.so.6";
    [DllImport(L)] public static extern int XInitThreads();
    [DllImport(L)] public static extern IntPtr XOpenDisplay(string name);
    [DllImport(L)] public static extern int XCloseDisplay(IntPtr d);
    [DllImport(L)] public static extern IntPtr XDisplayString(IntPtr d);
    [DllImport(L)] public static extern IntPtr XDefaultRootWindow(IntPtr d);
    [DllImport(L)] public static extern int XDefaultScreen(IntPtr d);
    [DllImport(L)] public static extern IntPtr XSetErrorHandler(IntPtr f);
    [DllImport(L)] public static extern int XFree(IntPtr p);
    [DllImport(L)] public static extern int XSync(IntPtr d, int discard);
    [DllImport(L)] public static extern int XFlush(IntPtr d);
    [DllImport(L)] public static extern int XPending(IntPtr d);
    [DllImport(L)] public static extern int XNextEvent(IntPtr d, out Event e);
    [DllImport(L)] public static extern int XGetEventData(IntPtr d, ref Event e);
    [DllImport(L)] public static extern void XFreeEventData(IntPtr d, ref Event e);
    [DllImport(L)] public static extern int XMatchVisualInfo(IntPtr d, int screen, int depth, int kind, out VisualInfo v);
    [DllImport(L)] public static extern IntPtr XCreateColormap(IntPtr d, IntPtr w, IntPtr visual, int alloc);
    [DllImport(L)] public static extern int XFreeColormap(IntPtr d, IntPtr c);
    [DllImport(L)] public static extern IntPtr XCreateWindow(IntPtr d, IntPtr parent, int x, int y, int w, int h, int border, int depth, int kind, IntPtr visual, IntPtr mask, ref Attributes a);
    [DllImport(L)] public static extern int XDestroyWindow(IntPtr d, IntPtr w);
    [DllImport(L)] public static extern int XStoreName(IntPtr d, IntPtr w, string s);
    [DllImport(L)] public static extern int XMapWindow(IntPtr d, IntPtr w);
    [DllImport(L)] public static extern int XUnmapWindow(IntPtr d, IntPtr w);
    [DllImport(L)] public static extern int XRaiseWindow(IntPtr d, IntPtr w);
    [DllImport(L)] public static extern int XMoveResizeWindow(IntPtr d, IntPtr w, int x, int y, int ww, int hh);
    [DllImport(L)] public static extern int XMoveWindow(IntPtr d, IntPtr w, int x, int y);
    [DllImport(L)] public static extern int XConfigureWindow(IntPtr d, IntPtr w, int mask, ref Changes c);
    [DllImport(L)] public static extern IntPtr XCreateGC(IntPtr d, IntPtr w, IntPtr mask, IntPtr values);
    [DllImport(L)] public static extern int XFreeGC(IntPtr d, IntPtr gc);
    [DllImport(L)] public static extern IntPtr XCreateImage(IntPtr d, IntPtr visual, int depth, int format, int offset, IntPtr data, int w, int h, int pad, int stride);
    [DllImport(L)] public static extern int XPutImage(IntPtr d, IntPtr w, IntPtr gc, IntPtr image, int sx, int sy, int x, int y, int ww, int hh);
    [DllImport(L)] public static extern IntPtr XGetImage(IntPtr d, IntPtr w, int x, int y, int ww, int hh, IntPtr planes, int format);
    [DllImport(L)] public static extern int XDestroyImage(IntPtr image);
    [DllImport(L)] public static extern IntPtr XCreateBitmapFromData(IntPtr d, IntPtr w, byte[] bits, int ww, int hh);
    [DllImport(L)] public static extern int XFreePixmap(IntPtr d, IntPtr p);
    [DllImport(L)] public static extern IntPtr XInternAtom(IntPtr d, string n, int onlyIfExists);
    [DllImport(L)] public static extern IntPtr XGetSelectionOwner(IntPtr d, IntPtr atom);
    [DllImport(L)] public static extern int XChangeProperty(IntPtr d, IntPtr w, IntPtr p, IntPtr type, int format, int mode, IntPtr* data, int n);
    [DllImport(L)] public static extern int XGetWindowProperty(IntPtr d, IntPtr w, IntPtr p, IntPtr offset, IntPtr length, int delete, IntPtr type, out IntPtr actual, out int format, out IntPtr n, out IntPtr left, out IntPtr data);
    [DllImport(L)] public static extern int XQueryPointer(IntPtr d, IntPtr w, out IntPtr root, out IntPtr child, out int x, out int y, out int wx, out int wy, out int mask);
    [DllImport(L)] public static extern int XGetPointerMapping(IntPtr d, byte[] map, int n);
    [DllImport(L)] public static extern IntPtr XResourceManagerString(IntPtr d);
    [DllImport(L)] public static extern int XQueryExtension(IntPtr d, string n, out int op, out int ev, out int err);
    [DllImport(L)] public static extern IntPtr XStringToKeysym(string s);
    [DllImport(L)] public static extern byte XKeysymToKeycode(IntPtr d, IntPtr sym);
    [DllImport(L)] public static extern int XGrabKey(IntPtr d, int code, int mods, IntPtr w, int owner, int pointer, int keyboard);
    [DllImport(E)] public static extern int XShmQueryExtension(IntPtr d);
    [DllImport(E)] public static extern IntPtr XShmCreateImage(IntPtr d, IntPtr visual, int depth, int format, IntPtr data, Shm* s, int w, int h);
    [DllImport(E)] public static extern int XShmAttach(IntPtr d, Shm* s);
    [DllImport(E)] public static extern int XShmDetach(IntPtr d, Shm* s);
    [DllImport(E)] public static extern int XShmPutImage(IntPtr d, IntPtr w, IntPtr gc, IntPtr image, int sx, int sy, int x, int y, int ww, int hh, int send);
    [DllImport(E)] public static extern void XShapeCombineMask(IntPtr d, IntPtr w, int kind, int x, int y, IntPtr mask, int op);
    [DllImport(E)] public static extern int XSyncInitialize(IntPtr d, out int major, out int minor);
    [DllImport(E)] public static extern int XSyncQueryExtension(IntPtr d, out int ev, out int err);
    [DllImport(E)] public static extern Counter* XSyncListSystemCounters(IntPtr d, out int n);
    [DllImport(E)] public static extern void XSyncFreeSystemCounterList(Counter* l);
    [DllImport(E)] public static extern int XSyncQueryCounter(IntPtr d, IntPtr id, long* value);
    [DllImport(F)] public static extern IntPtr XFixesCreateRegion(IntPtr d, short* rects, int n);
    [DllImport(F)] public static extern void XFixesDestroyRegion(IntPtr d, IntPtr r);
    [DllImport(F)] public static extern void XFixesSetWindowShapeRegion(IntPtr d, IntPtr w, int kind, int x, int y, IntPtr r);
    [DllImport(F)] public static extern int XFixesQueryVersion(IntPtr d, ref int major, ref int minor);
    [DllImport(F)] public static extern void XFixesHideCursor(IntPtr d, IntPtr w);
    [DllImport(F)] public static extern void XFixesShowCursor(IntPtr d, IntPtr w);
    [DllImport(F)] public static extern CursorImage* XFixesGetCursorImage(IntPtr d);
    [DllImport(I)] public static extern int XIQueryVersion(IntPtr d, ref int major, ref int minor);
    [DllImport(I)] public static extern int XISelectEvents(IntPtr d, IntPtr w, Mask* m, int n);
    [DllImport(R)] public static extern Monitor* XRRGetMonitors(IntPtr d, IntPtr w, int active, out int n);
    [DllImport(R)] public static extern void XRRFreeMonitors(Monitor* m);
    [DllImport(R)] public static extern IntPtr XRRGetScreenInfo(IntPtr d, IntPtr w);
    [DllImport(R)] public static extern short XRRConfigCurrentRate(IntPtr c);
    [DllImport(R)] public static extern void XRRFreeScreenConfigInfo(IntPtr c);
    [DllImport(T)] public static extern int XTestFakeMotionEvent(IntPtr d, int screen, int x, int y, IntPtr delay);
    [DllImport(T)] public static extern int XTestFakeButtonEvent(IntPtr d, int button, int down, IntPtr delay);
    [DllImport(T)] public static extern int XTestFakeKeyEvent(IntPtr d, int code, int down, IntPtr delay);
    [DllImport("libc", SetLastError = true)] public static extern int shmget(int key, nint size, int flags);
    [DllImport("libc", SetLastError = true)] public static extern IntPtr shmat(int id, IntPtr at, int flags);
    [DllImport("libc")] public static extern int shmdt(IntPtr at);
    [DllImport("libc")] public static extern int shmctl(int id, int cmd, IntPtr buf);

    [UnmanagedCallersOnly] static int Ignore(IntPtr d, IntPtr e) => 0;
    /// Without this, X would end the app when, say, a window it asks about has just closed.
    public static void KeepGoing() { XInitThreads(); XSetErrorHandler((IntPtr)(delegate* unmanaged<IntPtr, IntPtr, int>)&Ignore); }

    /// Reads a list of numbers that a program left on a window.
    public static IntPtr[] Property(IntPtr d, IntPtr w, string name)
    {
        var p = XInternAtom(d, name, 1); if (p == IntPtr.Zero || w == IntPtr.Zero) return Array.Empty<IntPtr>();
        if (XGetWindowProperty(d, w, p, IntPtr.Zero, (IntPtr)64, 0, IntPtr.Zero, out _, out int format, out var n, out _, out var data) != 0 || data == IntPtr.Zero) return Array.Empty<IntPtr>();
        var l = new IntPtr[format == 32 ? (int)n : 0]; for (int i = 0; i < l.Length; i++) l[i] = ((IntPtr*)data)[i];
        XFree(data); return l;
    }
}

/// What the shared code asks the system. Uses the cat's own connection, so only the cat's thread may call this.
static unsafe class Native
{
    public struct POINT { public int x, y; }
    public struct RECT { public int l, t, r, b; }
    public struct MONITORINFO { public int size; public RECT all, work; }
    public static IntPtr d, root; public static double scale = 1;
    static readonly List<MONITORINFO> screens = new List<MONITORINFO>();

    public static bool GetCursorPos(out POINT p) { p = new POINT(); return X.XQueryPointer(d, root, out _, out _, out p.x, out p.y, out _, out _, out _) != 0; }
    public static double Scale(POINT p) => scale;

    /// Looks up the screens and the zoom level again; they can change at any time.
    public static void Refresh()
    {
        scale = ReadScale(d); screens.Clear(); var work = X.Property(d, root, "_NET_WORKAREA"); var m = X.XRRGetMonitors(d, root, 1, out int n);
        for (int i = 0; i < n; i++)
        {
            var a = new RECT { l = m[i].x, t = m[i].y, r = m[i].x + m[i].w, b = m[i].y + m[i].h }; var w = a;
            if (work.Length >= 4) { int x = (int)work[0], y = (int)work[1]; var c = new RECT { l = Math.Max(a.l, x), t = Math.Max(a.t, y), r = Math.Min(a.r, x + (int)work[2]), b = Math.Min(a.b, y + (int)work[3]) }; if (c.r - c.l > 100 && c.b - c.t > 100) w = c; }
            screens.Add(new MONITORINFO { all = a, work = w });
        }
        if (m != null) X.XRRFreeMonitors(m);
        if (screens.Count == 0) { var a = new RECT { r = 1920, b = 1080 }; screens.Add(new MONITORINFO { all = a, work = a }); }
    }
    public static double ReadScale(IntPtr d)
    {
        var s = Marshal.PtrToStringUTF8(X.XResourceManagerString(d)) ?? "";
        foreach (var l in s.Split('\n')) if (l.StartsWith("Xft.dpi:") && double.TryParse(l.Substring(8), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0) return Math.Max(1, Math.Min(4, v / 96));
        return 1;
    }
    /// The number of the screen that holds the point, or the nearest one.
    public static IntPtr MonitorFromPoint(POINT p, int flags)
    {
        int best = 0; double far = double.MaxValue;
        for (int i = 0; i < screens.Count; i++) { var a = screens[i].all; double f = M.hypot((double)Math.Max(0, Math.Max(a.l - p.x, p.x - a.r + 1)), Math.Max(0, Math.Max(a.t - p.y, p.y - a.b + 1))); if (f < far) { far = f; best = i; } }
        return (IntPtr)best;
    }
    public static bool GetMonitorInfo(IntPtr m, ref MONITORINFO i) { i = screens[(int)m]; return true; }
    /// Frames a second of the screen.
    public static int Rate() { var c = X.XRRGetScreenInfo(d, root); if (c == IntPtr.Zero) return 60; int r = X.XRRConfigCurrentRate(c); X.XRRFreeScreenConfigInfo(c); return r < 30 ? 60 : Math.Min(120, r); }
}
