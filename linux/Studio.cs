using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Skin = global::Style;

/// The window where you pick, change and make characters.
sealed class Studio : Window
{
    static readonly IBrush Gold = B("E5B437"), Page = B("E8E8E8"), Card = B("F5F5F3"), Soft = B("6B6B6B");
    static IBrush B(string hex) { var c = Skin.Rgb(hex); return new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromRgb(c.R, c.G, c.B)); }
    readonly Model model; readonly Animator anim = new Animator(); Act act = Act.idle; bool bones, filling; int tab;
    readonly Image stage = new Image { Stretch = Stretch.Fill }, glow = new Image { Stretch = Stretch.Fill }, badge = new Image { Width = 32, Height = 32 };
    readonly StackPanel side = new StackPanel { Margin = new Thickness(14) }, gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 0, 20, 14) };
    readonly ScrollViewer shelf = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, AllowAutoHide = false }, panel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly CheckBox power; readonly Button bone, delete, tabStyle, tabCursor; readonly Dictionary<Act, Button> moves = new Dictionary<Act, Button>();
    WriteableBitmap frame, light; Surface canvas; readonly Powers powers = new Powers(); Act? cue; bool lit; TimeSpan last; string shown = "", listed = "", form = "";

    public Studio(Model m, int firstTab = 0)
    {
        model = m; tab = firstTab; Title = "Cat Cursor"; Width = 980; Height = 780; MinWidth = 880; MinHeight = 700; Background = Page; FontSize = 13;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Icon = Picture(Still.AppIcon(Skin.Builtins[0], 128));

        power = new CheckBox { Classes = { "switch" }, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(power, "Cat cursor");
        power.Click += (o, e) => model.Toggle(power.IsChecked == true);
        var head = new DockPanel { Margin = new Thickness(20, 14, 20, 6) }; DockPanel.SetDock(power, Dock.Right); head.Children.Add(power); head.Children.Add(badge);
        head.Children.Add(new TextBlock { Text = "Cat Cursor", FontSize = 17, FontWeight = FontWeight.Bold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });

        // The big preview
        var view = new Canvas { Width = 436, Height = 326, ClipToBounds = true, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.SizeWestEast), HorizontalAlignment = HorizontalAlignment.Center };
        var floor = new Ellipse { Width = 300, Height = 126, Fill = new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)) }; Canvas.SetLeft(floor, 68); Canvas.SetTop(floor, 174); view.Children.Add(floor);
        foreach (var i in new[] { glow, stage }) { i.Width = 436; i.Height = 400; Canvas.SetTop(i, -57); view.Children.Add(i); }
        double grab = 0; bool turning = false; view.PointerPressed += (o, e) => { if (!e.GetCurrentPoint(view).Properties.IsLeftButtonPressed) return; grab = e.GetPosition(view).X; turning = true; }; view.PointerReleased += (o, e) => turning = false; view.PointerCaptureLost += (o, e) => turning = false;
        view.PointerMoved += (o, e) => { if (!turning) return; double x = e.GetPosition(view).X; anim.heading = M.wrapAngle(anim.heading + (float)(x - grab) * 0.014f); grab = x; };
        bone = Pill("Show bones", () => { bones = !bones; bone.Background = bones ? Gold : Card; });
        var corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        corner.Children.Add(new TextBlock { Text = "Drag to turn", FontSize = 11.5, Foreground = Soft, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }); corner.Children.Add(bone);
        var top = new Grid { Height = 326 }; top.Children.Add(view); top.Children.Add(corner);
        var wrap = new Rows { Margin = new Thickness(0, 12, 0, 0) };
        foreach (Act a in Enum.GetValues(typeof(Act))) { var b = Pill(Acts.Labels[(int)a], () => { Play(a); model.Sound(a); }); b.Margin = new Thickness(3); moves[a] = b; wrap.Children.Add(b); }
        var left = new StackPanel(); left.Children.Add(top); left.Children.Add(wrap);

        // Style and cursor settings
        tabStyle = Pill("Style", () => Tab(0)); tabCursor = Pill("Cursor", () => Tab(1));
        var tabs = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 10) }; tabStyle.Margin = new Thickness(0, 0, 3, 0); tabCursor.Margin = new Thickness(3, 0, 0, 0); tabStyle.HorizontalAlignment = tabCursor.HorizontalAlignment = HorizontalAlignment.Stretch; tabs.Children.Add(tabStyle); tabs.Children.Add(tabCursor);
        panel.Content = side; var card = new Border { Background = Card, CornerRadius = new CornerRadius(14), Child = panel, Padding = new Thickness(0, 4, 2, 4) };
        var right = new DockPanel { Width = 310, Margin = new Thickness(18, 0, 0, 0) }; DockPanel.SetDock(tabs, Dock.Top); right.Children.Add(tabs); right.Children.Add(card);
        var mid = new DockPanel { Margin = new Thickness(20, 0, 20, 0) }; DockPanel.SetDock(right, Dock.Right); mid.Children.Add(right); mid.Children.Add(left);

        // The shelf of styles
        delete = Pill("Delete", AskDelete);
        var bar = new DockPanel { Margin = new Thickness(20, 12, 20, 8), LastChildFill = false };
        bar.Children.Add(new TextBlock { Text = "Styles", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
        foreach (var b in new[] { delete, Pill("Copy this style", model.Duplicate), Pill("Surprise me", () => model.Add(Skin.Surprise())) }) { b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); bar.Children.Add(b); }
        shelf.Content = gallery; shelf.AddHandler(PointerWheelChangedEvent, (o, e) => { shelf.Offset = new Vector(shelf.Offset.X - (e.Delta.X + e.Delta.Y) * 90, 0); e.Handled = true; }, RoutingStrategies.Tunnel);
        var foot = new StackPanel(); foot.Children.Add(bar); foot.Children.Add(shelf);

        var all = new DockPanel(); DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); all.Children.Add(head);
        if (Program.Wayland) { var b = Warning(); DockPanel.SetDock(b, Dock.Top); all.Children.Add(b); }
        all.Children.Add(foot); all.Children.Add(mid); Content = all;
        Play(Act.idle); Tab(tab); Refresh();
        model.Changed += Refresh; model.Toggled += Refresh; Opened += (o, e) => RequestAnimationFrame(Tick);
        Closed += (o, e) => { model.Changed -= Refresh; model.Toggled -= Refresh; closed = true; canvas?.Dispose(); model.Save(); };
    }

    /// Wayland keeps the mouse a secret from apps, so the cat can't follow it there. Better to say so than to look broken.
    static Control Warning() => new Border { Background = B("F6DFA0"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 9), Margin = new Thickness(20, 0, 20, 10), Child = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 18, Text = "The cat can't follow your mouse yet, because this desktop session uses Wayland. Sign out, and choose a session with “X11” or “Xorg” in its name on the sign-in screen, if yours offers one. You can design characters here in the meantime." } };
    static WindowIcon Picture(System.Drawing.Bitmap b) { using (b) using (var m = new MemoryStream()) { b.Save(m, System.Drawing.Imaging.ImageFormat.Png); m.Position = 0; return new WindowIcon(m); } }
    static Button Pill(string t, Action a) { var b = new Button { Content = t, Classes = { "pill" } }; b.Click += (o, e) => a(); return b; }
    void Play(Act a) { moves[act].Background = Card; act = a; cue = a; moves[a].Background = Gold; anim.play(a, true); }
    void Tab(int i) { tab = i; tabStyle.Background = i == 0 ? Gold : Card; tabCursor.Background = i == 1 ? Gold : Card; form = ""; Fill(); panel.Offset = default; }

    bool closed;
    void Tick(TimeSpan now)
    {
        if (closed) return; RequestAnimationFrame(Tick); if (now == last || WindowState == WindowState.Minimized) return;
        float dt = last == TimeSpan.Zero ? 1 / 60f : M.clamp((float)(now - last).TotalSeconds, 0.001f, 0.05f); last = now;
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt);
        if (act.Duration() != null && anim.finished) Play(Act.idle);
        double z = 436 / 240.0 * RenderScaling; int w = (int)(240 * z), h = (int)(220 * z);
        if (canvas == null || canvas.w != w) { canvas?.Dispose(); canvas = new Surface(w, h); frame = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul); stage.Source = frame; light = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul); glow.Source = light; }
        Glow(dt, w, h);
        Still.Live(canvas, anim, model.Current, (float)z, 0, 0, bones);
        Copy(canvas, frame, stage);
    }

    static unsafe void Copy(Surface from, WriteableBitmap to, Image show)
    {
        using (var l = to.Lock()) for (int y = 0; y < from.h; y++) Buffer.MemoryCopy((byte*)from.bits + y * from.w * 4, (byte*)l.Address + y * l.RowBytes, l.RowBytes, from.w * 4);
        show.InvalidateVisual();
    }

    /// The preview runs on the spot, so its trail is carried backwards instead.
    void Glow(float dt, int w, int h)
    {
        const double k = 436 / 240.0, high = 220 * k; var s = model.Current; double g = anim.heading, v = anim.act == Act.run ? 420 * k : 0; var feet = new P2(120 * k, 58 * k);
        powers.Go(dt, s.Power, s, feet, k, anim.act, cue, new P2(feet.x + Math.Cos(g) * 33 * k, feet.y + Math.Sin(g) * 14 * k), new P2(-Math.Cos(g) * v, -Math.Sin(g) * v * 0.42)); cue = null;
        if (powers.Empty && !lit) return;
        lit = !powers.Empty; Renderer.Shared.Draw(powers.Sparks(s, k), canvas, w, h, 0, 0, 436, high); Copy(canvas, light, glow);
    }

    static readonly Dictionary<string, Bitmap> thumbs = new Dictionary<string, Bitmap>();
    static Bitmap Source(System.Drawing.Bitmap b) { using (b) return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, b.b.GetPixels(), new PixelSize(b.Width, b.Height), new Vector(96, 96), b.b.RowBytes); }
    public static System.Drawing.Bitmap ThumbPicture(Style s, int px) => Still.Image(s, heading: -2.2f, scale: px / (s.animal == Animal.picture ? 136f : 142f) + 0.0001f, crop: s.animal == Animal.picture ? new System.Drawing.RectangleF(52, 40, 136, 136) : new System.Drawing.RectangleF(52, 38, 142, 142));
    static Bitmap Thumb(Style s)
    {
        if (thumbs.TryGetValue(s.Key, out var hit)) return hit;
        if (thumbs.Count > 150) thumbs.Clear();
        return thumbs[s.Key] = Source(ThumbPicture(s, 144));
    }

    void Refresh()
    {
        var s = model.Current; power.IsChecked = model.set.enabled; power.Content = model.set.enabled ? "On" : "Off";
        delete.IsVisible = !s.IsBuiltin; bone.IsEnabled = s.animal != Animal.picture;
        if (shown != s.Key) { shown = s.Key; badge.Source = Source(Still.Head(s, 64)); }
        var list = model.custom.AsEnumerable().Reverse().Concat(Skin.Builtins).ToList(); string now = s.id + string.Join("\n", list.Select(x => x.Key));
        if (listed != now)
        {
            listed = now; gallery.Children.Clear(); Button on = null;
            foreach (var x in list)
            {
                var c = new StackPanel { Width = 78 }; c.Children.Add(new Image { Source = Thumb(x), Width = 72, Height = 72 });
                c.Children.Add(new TextBlock { Text = x.name, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = x.id == s.id ? FontWeight.Bold : FontWeight.Normal });
                var b = new Button { Content = c, Classes = { "tile" }, Margin = new Thickness(0, 0, 8, 0), Background = x.id == s.id ? B("E7D093") : Card }; AutomationProperties.SetName(b, x.name);
                string id = x.id; b.Click += (o, e) => model.Select(id); gallery.Children.Add(b); if (x.id == s.id) on = b;
            }
            if (on != null) Dispatcher.UIThread.Post(() => on.BringIntoView(), DispatcherPriority.Loaded);
        }
        Fill();
    }
    async void AskDelete() { var s = model.Current; if (await Ask("Delete “" + s.name + "”? You can't get it back.", "Delete")) model.Remove(s); }
    System.Threading.Tasks.Task<bool> Ask(string text, string yes)       // `yes` = null: just tell
    {
        var w = new Window { Title = "Cat Cursor", Width = 380, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Page, ShowInTaskbar = false };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 18, 0, 0) };
        var no = Pill(yes == null ? "OK" : "Cancel", () => w.Close(false)); no.IsCancel = no.IsDefault = true; row.Children.Add(no);
        if (yes != null) { var b = Pill(yes, () => w.Close(true)); b.Background = Gold; row.Children.Add(b); }
        var all = new StackPanel { Margin = new Thickness(20) }; all.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }); all.Children.Add(row); w.Content = all; return w.ShowDialog<bool>(this);
    }

    // ---- the form on the right. It is only rebuilt when different rows are needed, so typing keeps its place.
    readonly List<Action<Style>> updates = new List<Action<Style>>();
    void Fill()
    {
        var s = model.Current;
        string need = tab == 1 ? "cursor" : $"{s.animal} {s.pattern == Pattern.solid} {s.Suited} {s.accessory == Accessory.none} {s.hero == Power.none}";
        if (need != form) { form = need; filling = true; side.Children.Clear(); updates.Clear(); if (tab == 0) StyleForm(s); else CursorForm(); }
        filling = true; foreach (var u in updates) u(s); filling = false;
    }
    void Head(string t) => side.Children.Add(new TextBlock { Text = t, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 6) });
    TextBlock Note(string t) { var n = new TextBlock { Text = t, FontSize = 12, Foreground = Soft, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6), LineHeight = 18 }; side.Children.Add(n); return n; }
    void Row(string t, Control e, double label = 92)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8), MinHeight = 24 }; var l = new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Width = label };
        AutomationProperties.SetName(e, t); e.HorizontalAlignment = e is ColorPicker ? HorizontalAlignment.Right : HorizontalAlignment.Stretch; e.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(l); d.Children.Add(e); side.Children.Add(d);
    }
    /// Did the user change this? A control that is being filled in, or has just left the form, also reports changes.
    bool Real(Control c) => !filling && GetTopLevel(c) != null;
    void Words(string t, Func<Style, string> get, Action<Style, string> put, int max = 40)
    {
        var b = new TextBox { MaxLength = max, Padding = new Thickness(4, 3, 4, 3) }; b.PropertyChanged += (o, e) => { if (e.Property == TextBox.TextProperty && Real(b) && b.Text != get(model.Current)) model.Edit(s => put(s, b.Text ?? "")); };        // not TextChanged: that comes late, when another style may already be shown
        updates.Add(s => { if (b.Text != get(s)) b.Text = get(s); }); Row(t, b);
    }
    void Pick(string t, string[] names, Func<Style, int> get, Action<Style, int> put)
    {
        var b = new ComboBox { ItemsSource = names, Padding = new Thickness(6, 3, 4, 3) }; b.SelectionChanged += (o, e) => { if (Real(b) && b.SelectedIndex >= 0 && b.SelectedIndex != get(model.Current)) model.Edit(s => put(s, b.SelectedIndex)); };
        updates.Add(s => b.SelectedIndex = get(s)); Row(t, b);
    }
    void Slide(string t, double lo, double hi, Func<Style, double> get, Action<Style, double> put)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (Real(b)) model.Edit(s => put(s, b.Value)); };
        updates.Add(s => { if (Math.Abs(b.Value - get(s)) > 1e-4) b.Value = get(s); }); Row(t, b);
    }
    void Tint(string t, Func<Style, string> get, Action<Style, string> put)
    {
        var b = new ColorPicker { IsAlphaEnabled = false, IsAlphaVisible = false, Width = 64, Height = 24 };
        b.ColorChanged += (o, e) => { string h = Skin.Hex(b.Color.R, b.Color.G, b.Color.B); if (Real(b) && h != get(model.Current)) model.Edit(s => put(s, h)); };
        updates.Add(s => { var c = Skin.Rgb(get(s)); var n = Color.FromRgb(c.R, c.G, c.B); if (b.Color != n) b.Color = n; }); Row(t, b, 170);
    }
    CheckBox Check(string t, Func<bool> get, Action<bool> put)
    {
        var b = new CheckBox { Content = t, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Center }; b.IsCheckedChanged += (o, e) => { if (Real(b)) put(b.IsChecked == true); };
        updates.Add(s => b.IsChecked = get()); side.Children.Add(b); return b;
    }

    void StyleForm(Style s)
    {
        Words("Name", x => x.name, (x, v) => x.name = v);
        var n = Note("Change anything to start your own copy."); updates.Add(x => n.IsVisible = x.IsBuiltin);
        Pick("Character", Skin.AnimalLabels, x => (int)x.animal, (x, i) => { var a = (Animal)i; if (x.word == Skin.Word(x.animal)) x.word = Skin.Word(a); if (a == Animal.fox) x.fluff = 2.4f; else if (x.animal == Animal.fox) x.fluff = 1; x.animal = a; });
        if (s.animal == Animal.picture)
        {
            Words("Emoji", x => x.emoji, (x, v) => { x.emoji = Last(v); x.imageFile = null; });
            Note("Paste an emoji, or use your desktop's emoji list.");
            var b = Pill("Use my own picture…", ChoosePicture); b.HorizontalAlignment = HorizontalAlignment.Left; b.Background = B("E4E4E2"); side.Children.Add(b);
        }
        else
        {
            Head("Coat"); Pick("Pattern", Skin.PatternLabels, x => (int)x.pattern, (x, i) => x.pattern = (Pattern)i);
            Tint("Main colour", x => x.fur, (x, v) => x.fur = v);
            if (s.pattern != Pattern.solid || s.animal == Animal.bear) Tint("Second colour", x => x.fur2, (x, v) => x.fur2 = v);
            Tint("Inside of ears", x => x.inner, (x, v) => x.inner = v);
            Head("Face"); Tint("Eyes", x => x.eye, (x, v) => x.eye = v); Tint("Pupils", x => x.pupil, (x, v) => x.pupil = v);
            Slide("Eye size", 0.6, 1.4, x => x.eyeSize, (x, v) => x.eyeSize = (float)v); Slide("Pupil size", 0.3, 0.95, x => x.pupilSize, (x, v) => x.pupilSize = (float)v);
            if (s.animal == Animal.cat || s.animal == Animal.bunny || s.animal == Animal.bear) Check("Nose", () => model.Current.nose, v => model.Edit(x => x.nose = v));
            Head("Shape"); Slide("Body", 0.8, 1.35, x => x.chub, (x, v) => x.chub = (float)v); Slide("Head", 0.8, 1.25, x => x.head, (x, v) => x.head = (float)v);
            Slide("Ears", 0.5, 1.5, x => x.ears, (x, v) => x.ears = (float)v); Slide("Tail", 0.4, 1.3, x => x.tail, (x, v) => x.tail = (float)v);
            if (s.animal != Animal.bunny && s.animal != Animal.bear) Slide("Tail fluff", 0.8, 3, x => x.fluff, (x, v) => x.fluff = (float)v);
            Head("Extras"); Pick("Wearing", Skin.AccessoryLabels, x => (int)x.accessory, (x, i) => x.accessory = (Accessory)i);
            if (s.accessory != Accessory.none || s.Suited) Tint("Its colour", x => x.accessoryColor, (x, v) => x.accessoryColor = v);
            Pick("Power", Skin.PowerLabels, x => (int)x.hero, (x, i) => x.hero = (Power)i);
        }
        Head("Sticker"); Tint("Edge colour", x => x.outline, (x, v) => x.outline = v); Slide("Edge width", 0, 2, x => x.outlineWidth, (x, v) => x.outlineWidth = (float)v);
        Words("Says", x => x.word, (x, v) => x.word = v, 10); Tint(s.Power == Power.none ? "Hearts and stars" : "Power colour", x => x.accent, (x, v) => x.accent = v);
    }
    static string Last(string v) { var e = System.Globalization.StringInfo.GetTextElementEnumerator(v); string l = ""; while (e.MoveNext()) { var t = e.GetTextElement(); l = l.EndsWith("\u200D") || t == "\uFE0F" || t == "\u200D" || t.StartsWith("\u200D") ? l + t : t; } return l; }
    async void ChoosePicture()
    {
        var l = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Pick a picture. A PNG with a transparent background looks best.", FileTypeFilter = new[] { new FilePickerFileType("Pictures") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.gif", "*.bmp", "*.webp" }, MimeTypes = new[] { "image/*" } } } });
        if (l.Count == 0 || l[0].TryGetLocalPath() is not string file) return;
        try { using (System.Drawing.Image.FromFile(file)) { } model.UsePicture(file); }
        catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException) { await Ask("That picture can't be opened. Try a PNG or JPEG.", null); }
    }

    void CursorForm()
    {
        var c = model.set; Slider vol = null; CheckBox dot = null;
        Slider Level(string t, double lo, double hi, Func<double> get, Action<double> put) { var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (Real(b)) { put(b.Value); model.SaveSoon(); } }; updates.Add(s => b.Value = get()); Row(t, b, 66); return b; }
        void Line() => side.Children.Add(new Border { Height = 1, Background = B("DEDEDC"), Margin = new Thickness(0, 4, 0, 12) });
        Level("Size", 36, 150, () => c.size, v => c.size = v); Level("Opacity", 0.3, 1, () => c.opacity, v => c.opacity = v); Line();
        Check("Hide the normal arrow", () => c.hidePointer, v => { c.hidePointer = v; dot.IsEnabled = v; model.SaveSoon(); });
        dot = Check("Show a dot where you click", () => c.showDot, v => { c.showDot = v; model.SaveSoon(); }); dot.IsEnabled = c.hidePointer;
        Check("Step aside while I type", () => c.hideTyping, v => { c.hideTyping = v; model.SaveSoon(); }); Check("Nap when I'm away", () => c.naps, v => { c.naps = v; model.SaveSoon(); }); Line();
        Check("Sound effects", () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level("Volume", 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }); vol.IsEnabled = c.sounds; Line();
        Check("Open when I sign in", () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is IOException) { _ = Ask("That didn't work: " + e.Message, null); } Fill(); }); Line();
        Head("What it reacts to");
        Note("Click: taps with a paw\nDrag: pulls with both paws\nScroll: rolls up\nVolume keys: talks\nGentle shake: purrs\nHard shake: gets dizzy\nAn app opening: waits with you\nLeft alone: sits, then sleeps");
        Note("Ctrl + Alt + Shift + C turns the cat on or off from anywhere.");
    }

    /// For the tests: a picture of the window's contents.
    public void Snap(string path) { var root = (Control)Content; using (var r = new RenderTargetBitmap(new PixelSize((int)Bounds.Width, (int)Bounds.Height))) { r.Render(this); r.Save(path); } }
    public IEnumerable<string> ClickEverything()     // for the tests: presses every move, tab and style
    {
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        foreach (var m in moves) { Press(m.Value); yield return "move " + m.Key; }
        Press(tabCursor); yield return "cursor tab"; Press(tabStyle); yield return "style tab"; Press(bone); yield return "bones on"; Press(bone); yield return "bones off";
        for (int i = 0; i < gallery.Children.Count; i++) { Press((Button)gallery.Children[i]); yield return "style " + model.Current.name; }
    }
}

/// Rows that wrap, each one centred.
sealed class Rows : Panel
{
    Size Place(double width, bool put)
    {
        double y = 0; var row = new List<Control>(); double x = 0;
        void Flush() { double h = 0, at = (width - x) / 2; foreach (var c in row) { if (put) c.Arrange(new Rect(new Point(at, y), c.DesiredSize)); at += c.DesiredSize.Width; h = Math.Max(h, c.DesiredSize.Height); } y += h; row.Clear(); x = 0; }
        foreach (Control c in Children) { if (x + c.DesiredSize.Width > width && row.Count > 0) Flush(); row.Add(c); x += c.DesiredSize.Width; }
        Flush(); return new Size(width, y);
    }
    protected override Size MeasureOverride(Size s) { foreach (Control c in Children) c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return Place(double.IsInfinity(s.Width) ? 480 : s.Width, false); }
    protected override Size ArrangeOverride(Size s) { Place(s.Width, true); return s; }
}
