using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Size = System.Drawing.Size;

static class Program
{
    public static readonly string Exe = Environment.ProcessPath;
    /// X11 lets an app follow the mouse everywhere. Wayland doesn't.
    public static readonly bool Wayland = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") == "wayland" || Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") is string w && w != "";

    static int Main(string[] args)
    {
        string After(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        try
        {
            if (args.Contains("--help") || args.Contains("-h")) { Console.WriteLine("cat-cursor               open the settings window\ncat-cursor --background  start without the window\ncat-cursor --toggle      turn the cat on or off\ncat-cursor --yarn        throw or remove the ball of yarn\ncat-cursor --quit        quit"); return 0; }
            X.KeepGoing();
            if (After("--sheet") is string sheet) { Still.Sheet(sheet); return 0; }
            if (After("--heroes") is string heroes) { Still.Heroes(heroes); return 0; }
            if (After("--icon") is string icon) { using (var b = Still.AppIcon(Style.Builtins[0], 256)) b.Save(icon, System.Drawing.Imaging.ImageFormat.Png); return 0; }
            if (After("--logictest") is string log) return SelfTest.Logic(log) ? 0 : 1;
            if (After("--screentest") is string shots) return SelfTest.Screen(shots) ? 0 : 1;
            if (After("--studiotest") is string win) return SelfTest.StudioTest(win) ? 0 : 1;
            return Run(args);
        }
        catch (Exception e) { Oops(e); return 2; }
    }
    public static AppBuilder Avalonia() => AppBuilder.Configure<App>().UsePlatformDetect().With(new X11PlatformOptions { WmClass = "cat-cursor" });

    static int Run(string[] args)
    {
        string dir = Environment.GetEnvironmentVariable("CATCURSOR_DIR") ?? Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"); if (string.IsNullOrEmpty(dir)) dir = Store.Folder;
        string door = Path.Combine(dir, "cat-cursor.sock"), word = new[] { "--toggle", "--yarn", "--quit", "--background" }.FirstOrDefault(args.Contains) ?? "--show";
        FileStream one; try { one = new FileStream(door + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException)      // already running: just tell it
        {
            for (int i = 0; ; i++) try { using (var s = new Socket(AddressFamily.Unix, SocketType.Stream, 0)) { s.Connect(new UnixDomainSocketEndPoint(door)); s.Send(Encoding.ASCII.GetBytes(word)); return 0; } } catch (SocketException) when (i < 30) { Thread.Sleep(100); }
        }
        using (one) using (var ear = new Socket(AddressFamily.Unix, SocketType.Stream, 0))
        {
            if (word == "--quit") return 0;
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) { Console.Error.WriteLine("Cat Cursor needs a desktop with an X11 screen, and none was found."); return 1; }
            File.Delete(door); ear.Bind(new UnixDomainSocketEndPoint(door)); ear.Listen(4);
            var life = new ClassicDesktopStyleApplicationLifetime { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Avalonia().SetupWithLifetime(life);
            var model = new Model(); var overlay = new Overlay(model); var tray = new Tray(model, overlay, life);
            model.Toggled += () => { if (model.set.enabled && !Wayland) overlay.Start(); else overlay.Stop(); };
            if (model.set.enabled && !Wayland) overlay.Start();
            if (word != "--background") tray.OpenStudio();
            if (word == "--yarn") overlay.ToggleYarn();
            var end = new[] { PosixSignal.SIGTERM, PosixSignal.SIGINT, PosixSignal.SIGHUP }.Select(x => PosixSignalRegistration.Create(x, c => { c.Cancel = true; Dispatcher.UIThread.Post(() => life.Shutdown()); })).ToArray();
            new Thread(() =>
            {
                var b = new byte[32];
                try
                {
                    while (true) using (var c = ear.Accept())
                        {
                            c.ReceiveTimeout = 1000; string t; try { t = Encoding.ASCII.GetString(b, 0, c.Receive(b)); } catch (SocketException) { continue; }
                            Dispatcher.UIThread.Post(() => { if (t == "--toggle") model.Toggle(!model.set.enabled); else if (t == "--yarn") overlay.ToggleYarn(); else if (t == "--quit") life.Shutdown(); else if (t == "--show") tray.OpenStudio(); });
                        }
                }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { }      // the app is closing
            }) { IsBackground = true }.Start();
            Shortcut(() => Dispatcher.UIThread.Post(() => model.Toggle(!model.set.enabled)));
            life.Start(Array.Empty<string>());
            overlay.Stop(); model.Save(); tray.Dispose(); foreach (var x in end) x.Dispose(); File.Delete(door); return 0;
        }
    }

    /// Ctrl + Alt + Shift + C from anywhere. X only reports this one combination, no other key.
    static void Shortcut(Action a) => new Thread(() =>
    {
        var d = X.XOpenDisplay(null); if (d == IntPtr.Zero) return; int code = X.XKeysymToKeycode(d, X.XStringToKeysym("c")); var root = X.XDefaultRootWindow(d);
        foreach (int locks in new[] { 0, 2, 0x10, 0x12 }) X.XGrabKey(d, code, 1 | 4 | 8 | locks, root, 0, 1, 1);       // with and without Caps Lock and Num Lock
        while (true) { X.XNextEvent(d, out var e); if (e.type == 2) a(); }
    }) { IsBackground = true, Name = "shortcut" }.Start();

    public static void Oops(Exception e)
    {
        Console.Error.WriteLine("Cat Cursor had to stop: " + e.Message + "\nThe details are in " + Path.Combine(Store.Folder, "errors.txt"));
        try { File.AppendAllText(Path.Combine(Store.Folder, "errors.txt"), DateTime.Now + " " + e + "\n\n"); } catch (IOException) { }
    }
}

/// Opens the app when you sign in, the way every Linux desktop does it.
static class Login
{
    static string Entry => Path.Combine(Environment.GetEnvironmentVariable("CATCURSOR_DIR") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "autostart", "cat-cursor.desktop");
    public static bool On
    {
        get => File.Exists(Entry);
        set
        {
            if (!value) { File.Delete(Entry); return; }
            var path = new StringBuilder(); foreach (char c in Program.Exe) path.Append(c switch { '"' or '`' or '$' => "\\\\" + c, '\\' => "\\\\\\\\", '%' => "%%", _ => c.ToString() });
            Directory.CreateDirectory(Path.GetDirectoryName(Entry)); File.WriteAllText(Entry, "[Desktop Entry]\nType=Application\nName=Cat Cursor\nExec=\"" + path + "\" --background\nIcon=cat-cursor\n");
        }
    }
}

sealed class App : Application { public override void Initialize() => AvaloniaXamlLoader.Load(this); }

/// The icon in the panel and its menu.
sealed class Tray : IDisposable
{
    readonly Model model; readonly Overlay overlay; readonly IClassicDesktopStyleApplicationLifetime life; readonly TrayIcon icon = new TrayIcon { ToolTipText = "Cat Cursor" }; readonly DispatcherTimer timer; Studio studio; string drawn, filled;
    public Tray(Model m, Overlay o, IClassicDesktopStyleApplicationLifetime l)
    {
        model = m; overlay = o; life = l; Refresh(); icon.Clicked += (s, e) => OpenStudio(); icon.IsVisible = true; model.Changed += Refresh; model.Toggled += Refresh;
        timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (s, e) => Refresh());       // the yarn comes and goes by itself
    }
    void Refresh()
    {
        var s = model.Current;
        if (drawn != s.Key) { drawn = s.Key; using (var b = Still.Head(s, 64)) using (var f = new MemoryStream()) { b.Save(f, System.Drawing.Imaging.ImageFormat.Png); f.Position = 0; icon.Icon = new WindowIcon(f); } }
        string now = $"{model.set.enabled}{overlay.HasYarn}{model.set.sounds}{s.id}" + string.Join("|", model.All.Select(x => x.name)); if (filled == now) return; filled = now;
        var menu = new NativeMenu(); NativeMenuItem Add(NativeMenu to, string t, Action a, bool? on = null) { var i = new NativeMenuItem(t); if (on is bool b) { i.ToggleType = NativeMenuItemToggleType.CheckBox; i.IsChecked = b; } i.Click += (o, e) => a(); to.Add(i); return i; }
        Add(menu, model.set.enabled ? "Turn off" : "Turn on", () => model.Toggle(!model.set.enabled)); menu.Add(new NativeMenuItemSeparator());
        var styles = new NativeMenu(); foreach (var x in model.All) { string id = x.id; Add(styles, x.name, () => model.Select(id), id == s.id); }
        menu.Add(new NativeMenuItem("Style") { Menu = styles });
        Add(menu, overlay.HasYarn ? "Put the yarn away" : "Throw a ball of yarn", overlay.ToggleYarn).IsEnabled = model.set.enabled;
        Add(menu, "Sound effects", () => { model.set.sounds = !model.set.sounds; model.SaveSoon(); model.Sound(Act.meow); Refresh(); }, model.set.sounds); menu.Add(new NativeMenuItemSeparator());
        Add(menu, "Customize…", OpenStudio); Add(menu, "Quit Cat Cursor", () => life.Shutdown()); icon.Menu = menu;
    }
    public void OpenStudio()
    {
        if (studio == null) { studio = new Studio(model); studio.Closed += (o, e) => studio = null; }
        if (studio.WindowState == WindowState.Minimized) studio.WindowState = WindowState.Normal;
        studio.Show(); studio.Activate();
    }
    public void Dispose() { timer.Stop(); icon.IsVisible = false; icon.Dispose(); }
}
