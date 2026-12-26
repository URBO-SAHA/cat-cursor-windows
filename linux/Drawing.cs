using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

// The shared code draws with the few Windows (GDI+) calls below. Linux doesn't have them, so here they are on top of Skia.
namespace System.Drawing.Imaging
{
    enum PixelFormat { Format32bppPArgb, Format32bppArgb }
    enum ImageFormat { Png }
    sealed class ColorMatrix { public readonly float[][] m; public ColorMatrix(float[][] m) { this.m = m; } }
    sealed class ImageAttributes : IDisposable
    {
        public SKColorFilter filter;
        public void SetColorMatrix(ColorMatrix c) { var k = new float[20]; for (int r = 0; r < 4; r++) for (int i = 0; i < 5; i++) k[r * 5 + i] = c.m[i][r]; filter = SKColorFilter.CreateColorMatrix(k); }
        public void Dispose() => filter?.Dispose();
    }
}
namespace System.Drawing.Drawing2D
{
    enum SmoothingMode { AntiAlias }
    enum InterpolationMode { HighQualityBicubic }
    enum PixelOffsetMode { Half }
    enum LineCap { Flat, Round }
    enum LineJoin { Miter, Round }
    sealed class GraphicsState { public int n; }

    sealed class GraphicsPath : IDisposable
    {
        public readonly SKPath p = new SKPath(); bool open;
        void To(float x, float y) { if (open) p.LineTo(x, y); else p.MoveTo(x, y); open = true; }
        public void AddBezier(PointF a, PointF b, PointF c, PointF d) { To(a.X, a.Y); p.CubicTo(b.X, b.Y, c.X, c.Y, d.X, d.Y); }
        public void AddPolygon(PointF[] l) { p.AddPoly(l.Select(q => new SKPoint(q.X, q.Y)).ToArray()); open = false; }
        public void AddEllipse(float x, float y, float w, float h) { p.AddOval(SKRect.Create(x, y, w, h)); open = false; }
        public void AddArc(float x, float y, float w, float h, float from, float sweep) { p.ArcTo(SKRect.Create(x, y, w, h), from, sweep, !open); open = true; }
        public void CloseFigure() { p.Close(); open = false; }
        public void AddString(string s, FontFamily f, int style, float size, PointF at, StringFormat format)
        {
            using (var q = new SKPaint { Typeface = f.For(s), TextSize = size, IsAntialias = true }) using (var t = q.GetTextPath(s, at.X, at.Y - q.FontMetrics.Ascent)) p.AddPath(t);
            open = false;
        }
        public RectangleF GetBounds() { var b = p.TightBounds; return p.IsEmpty ? RectangleF.Empty : new RectangleF(b.Left, b.Top, b.Width, b.Height); }
        public void Dispose() => p.Dispose();
    }
    sealed class LinearGradientBrush : Brush
    {
        public LinearGradientBrush(PointF a, PointF b, Color c, Color d) { p.Shader = SKShader.CreateLinearGradient(new SKPoint(a.X, a.Y), new SKPoint(b.X, b.Y), new[] { Sk(c), Sk(d) }, SKShaderTileMode.Clamp); }
    }
}
namespace System.Drawing
{
    enum FontStyle { Bold = 1 }
    enum GraphicsUnit { Pixel }
    sealed class StringFormat { public static readonly StringFormat GenericTypographic = new StringFormat(); }

    sealed class FontFamily
    {
        readonly SKTypeface face; readonly Dictionary<int, SKTypeface> spare = new Dictionary<int, SKTypeface>();
        FontFamily(SKTypeface f) { face = f; }
        public FontFamily(string name)
        {
            face = SKTypeface.FromFamilyName(name, SKFontStyle.Bold);
            if (face == null || !face.FamilyName.Equals(name, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("There is no font called " + name);
        }
        public static FontFamily GenericSansSerif => new FontFamily(SKTypeface.FromFamilyName("Comic Neue", SKFontStyle.Bold) ?? SKTypeface.Default);
        /// Another font if this one can't write the text, for example in another alphabet.
        public SKTypeface For(string s)
        {
            foreach (var r in s.EnumerateRunes())
            {
                if (r.Value <= 32 || face.ContainsGlyph(r.Value)) continue;
                lock (spare) { if (!spare.TryGetValue(r.Value, out var f)) spare[r.Value] = f = SKFontManager.Default.MatchCharacter(null, SKFontStyle.Bold, null, r.Value); return f ?? face; }
            }
            return face;
        }
    }

    abstract class Image : IDisposable
    {
        public readonly SKBitmap b;
        protected Image(SKBitmap b) { this.b = b; }
        public int Width => b.Width; public int Height => b.Height;
        public static Bitmap FromFile(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            return new Bitmap(SKBitmap.Decode(path) ?? throw new ArgumentException("That is not a picture: " + path));
        }
        public void Save(Stream to, ImageFormat f) { using (var d = b.Encode(SKEncodedImageFormat.Png, 100)) d.SaveTo(to); }
        public void Save(string path, ImageFormat f) { using (var s = File.Create(path)) Save(s, f); }
        public void Dispose() => b.Dispose();
    }
    sealed class Bitmap : Image
    {
        static SKImageInfo Info(int w, int h) => new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul);
        public Bitmap(SKBitmap b) : base(b) { }
        public Bitmap(int w, int h, PixelFormat f = PixelFormat.Format32bppPArgb) : base(new SKBitmap(Info(w, h))) { b.Erase(SKColors.Transparent); }
        public Bitmap(Bitmap o) : base(o.b.Copy()) { }
        public Bitmap(int w, int h, int stride, PixelFormat f, IntPtr bits) : base(new SKBitmap()) { b.InstallPixels(Info(w, h), bits, stride); }
    }

    abstract class Brush : IDisposable
    {
        public readonly SKPaint p = new SKPaint { IsAntialias = true };
        public static SKColor Sk(Color c) => new SKColor(c.R, c.G, c.B, c.A);
        public void Dispose() { p.Shader?.Dispose(); p.Dispose(); }
    }
    sealed class SolidBrush : Brush { public SolidBrush(Color c) { p.Color = Sk(c); } }
    sealed class TextureBrush : Brush { public TextureBrush(Bitmap i) { p.Shader = SKShader.CreateBitmap(i.b, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat); } }
    static class Brushes { public static readonly Brush White = new SolidBrush(Color.White); }
    sealed class Pen : IDisposable
    {
        public readonly SKPaint p = new SKPaint { IsAntialias = true, IsStroke = true, StrokeMiter = 10 };
        public Pen(Color c, float w = 1) { p.Color = Brush.Sk(c); p.StrokeWidth = w; }
        public Pen(Brush b, float w) { p.Color = b.p.Color; p.StrokeWidth = w; }
        public LineCap StartCap { set => p.StrokeCap = value == LineCap.Round ? SKStrokeCap.Round : SKStrokeCap.Butt; }
        public LineCap EndCap { set => StartCap = value; }
        public LineJoin LineJoin { set => p.StrokeJoin = value == LineJoin.Round ? SKStrokeJoin.Round : SKStrokeJoin.Miter; }
        public void Dispose() => p.Dispose();
    }

    sealed class Graphics : IDisposable
    {
        readonly SKCanvas c;
        Graphics(SKCanvas c) { this.c = c; }
        public static Graphics FromImage(Bitmap b) => new Graphics(new SKCanvas(b.b));
        public SmoothingMode SmoothingMode { set { } }      // Skia always draws the way these ask for
        public InterpolationMode InterpolationMode { set { } }
        public PixelOffsetMode PixelOffsetMode { set { } }
        public void Flush() => c.Flush();
        public void Clear(Color k) => c.Clear(Brush.Sk(k));
        public void ResetTransform() => c.ResetMatrix();
        public void TranslateTransform(float x, float y) => c.Translate(x, y);
        public void ScaleTransform(float x, float y) => c.Scale(x, y);
        public void RotateTransform(float degrees) => c.RotateDegrees(degrees);
        public GraphicsState Save() => new GraphicsState { n = c.Save() };
        public void Restore(GraphicsState s) => c.RestoreToCount(s.n);
        public void SetClip(GraphicsPath p) => c.ClipPath(p.p, SKClipOperation.Intersect, true);
        public void FillRectangle(Brush b, float x, float y, float w, float h) => c.DrawRect(x, y, w, h, b.p);
        public void FillEllipse(Brush b, float x, float y, float w, float h) => c.DrawOval(SKRect.Create(x, y, w, h), b.p);
        public void FillEllipse(Brush b, RectangleF r) => FillEllipse(b, r.X, r.Y, r.Width, r.Height);
        public void DrawEllipse(Pen p, float x, float y, float w, float h) => c.DrawOval(SKRect.Create(x, y, w, h), p.p);
        public void DrawEllipse(Pen p, RectangleF r) => DrawEllipse(p, r.X, r.Y, r.Width, r.Height);
        public void FillPath(Brush b, GraphicsPath p) => c.DrawPath(p.p, b.p);
        public void DrawPath(Pen q, GraphicsPath p) => c.DrawPath(p.p, q.p);
        public void DrawLines(Pen q, PointF[] l) { using (var p = new SKPath()) { p.AddPoly(l.Select(a => new SKPoint(a.X, a.Y)).ToArray(), false); c.DrawPath(p, q.p); } }
        public void DrawBezier(Pen q, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3) { using (var p = new SKPath()) { p.MoveTo(x0, y0); p.CubicTo(x1, y1, x2, y2, x3, y3); c.DrawPath(p, q.p); } }
        void Put(Bitmap i, SKRect to, SKColorFilter f = null) { using (var p = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true, ColorFilter = f }) c.DrawBitmap(i.b, to, p); }
        public void DrawImage(Bitmap i, float x, float y, float w, float h) => Put(i, SKRect.Create(x, y, w, h));
        public void DrawImage(Bitmap i, Rectangle r) => DrawImage(i, r.X, r.Y, r.Width, r.Height);
        /// The three points are where the picture's top left, top right and bottom left corners go.
        public void DrawImage(Bitmap i, PointF[] p, SKColorFilter f = null)
        {
            int n = c.Save(); var m = new SKMatrix((p[1].X - p[0].X) / i.Width, (p[2].X - p[0].X) / i.Height, p[0].X, (p[1].Y - p[0].Y) / i.Width, (p[2].Y - p[0].Y) / i.Height, p[0].Y, 0, 0, 1);
            c.Concat(ref m); Put(i, SKRect.Create(0, 0, i.Width, i.Height), f); c.RestoreToCount(n);
        }
        public void DrawImage(Bitmap i, PointF[] p, RectangleF from, GraphicsUnit u, ImageAttributes a) => DrawImage(i, p, a.filter);
        public void Dispose() => c.Dispose();
    }
}

/// Draws an emoji in colour, with the system's emoji font.
static class ColorText
{
    public static void Draw(Surface to, string s, float size)
    {
        int first = char.ConvertToUtf32(s, 0);
        using (var face = SKFontManager.Default.MatchCharacter(null, SKFontStyle.Normal, new[] { "und-Zsye" }, first) ?? SKTypeface.FromFamilyName("Noto Color Emoji"))
        using (var p = new SKPaint { Typeface = face, TextSize = size, IsAntialias = true, FilterQuality = SKFilterQuality.High }) using (var c = new SKCanvas(to.bmp.b)) using (var shape = new SKShaper(face))
        {
            var r = shape.Shape(s, p); var m = p.FontMetrics;     // shaping joins emoji that are made of several signs, like families and flags
            c.DrawShapedText(shape, s, to.w / 2f - r.Width / 2, to.h / 2f - (m.Ascent + m.Descent) / 2, p);
        }
    }
}
