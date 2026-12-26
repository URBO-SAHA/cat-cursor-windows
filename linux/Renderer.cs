using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

/// A picture in memory that both the GPU copy and Skia can write to. Premultiplied, top row first.
sealed unsafe class Surface : IDisposable
{
    public readonly int w, h; public readonly IntPtr bits; public readonly Bitmap bmp;
    public Surface(int w, int h) { this.w = w; this.h = h; bits = (IntPtr)NativeMemory.AllocZeroed((nuint)w * (nuint)h * 4); bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); }
    public void Clear() => new Span<byte>((void*)bits, w * h * 4).Clear();
    public void Dispose() { bmp.Dispose(); NativeMemory.Free((void*)bits); }
}

/// Draws the cat with OpenGL 3.3, off screen. It has its own thread, because OpenGL belongs to one thread at a time.
sealed unsafe class Renderer
{
    static Renderer shared; static readonly object gate = new object();
    public static Renderer Shared { get { lock (gate) return shared ??= new Renderer(); } }
    public bool Software { get; private set; }
    public string Card { get; private set; }

    readonly BlockingCollection<Action> jobs = new BlockingCollection<Action>();
    Renderer()
    {
        new Thread(() => { foreach (var j in jobs.GetConsumingEnumerable()) j(); }) { IsBackground = true, Name = "drawing" }.Start();
        Do(Create);
    }
    void Do(Action a)
    {
        ExceptionDispatchInfo bad = null;
        using (var done = new ManualResetEventSlim()) { jobs.Add(() => { try { a(); } catch (Exception e) { bad = ExceptionDispatchInfo.Capture(e); } finally { done.Set(); } }); done.Wait(); }
        bad?.Throw();
    }

    const string EGL = "libEGL.so.1";
    [DllImport(EGL)] static extern IntPtr eglGetProcAddress(string n);
    [DllImport(EGL)] static extern IntPtr eglGetDisplay(IntPtr native);
    [DllImport(EGL)] static extern int eglInitialize(IntPtr d, out int major, out int minor);
    [DllImport(EGL)] static extern int eglTerminate(IntPtr d);
    [DllImport(EGL)] static extern int eglBindAPI(int api);
    [DllImport(EGL)] static extern int eglChooseConfig(IntPtr d, int[] want, out IntPtr config, int size, out int n);
    [DllImport(EGL)] static extern IntPtr eglCreateContext(IntPtr d, IntPtr config, IntPtr share, int[] want);
    [DllImport(EGL)] static extern IntPtr eglCreatePbufferSurface(IntPtr d, IntPtr config, int[] want);
    [DllImport(EGL)] static extern int eglMakeCurrent(IntPtr d, IntPtr draw, IntPtr read, IntPtr ctx);

    bool Open(IntPtr d)
    {
        if (d == IntPtr.Zero || eglInitialize(d, out _, out _) == 0) return false;
        if (eglBindAPI(0x30A2) != 0 && eglChooseConfig(d, new[] { 0x3033, 1, 0x3040, 8, 0x3024, 8, 0x3021, 8, 0x3038 }, out var config, 1, out int n) != 0 && n > 0)      // small off-screen surface, desktop OpenGL
        {
            var ctx = eglCreateContext(d, config, IntPtr.Zero, new[] { 0x3098, 3, 0x30FB, 3, 0x30FD, 1, 0x3038 });
            var s = eglCreatePbufferSurface(d, config, new[] { 0x3057, 1, 0x3056, 1, 0x3038 });
            if (ctx != IntPtr.Zero && eglMakeCurrent(d, s, s, ctx) != 0) return true;
        }
        eglTerminate(d); return false;
    }
    void Connect()
    {
        var get = (delegate* unmanaged<int, IntPtr, int*, IntPtr>)eglGetProcAddress("eglGetPlatformDisplayEXT");
        // The graphics card the screen uses comes first. The others also work without a screen.
        if (Environment.GetEnvironmentVariable("DISPLAY") is string s && s != "") { var x = X.XOpenDisplay(null); if (x != IntPtr.Zero && Open(eglGetDisplay(x))) return; }
        if (get != null && Open(get(0x31DD, IntPtr.Zero, null))) return;
        var list = (delegate* unmanaged<int, IntPtr*, int*, int>)eglGetProcAddress("eglQueryDevicesEXT"); IntPtr* dev = stackalloc IntPtr[8]; int n = 0;
        if (get != null && list != null && list(8, dev, &n) != 0) for (int i = 0; i < n; i++) if (Open(get(0x313F, dev[i], null))) return;
        throw new InvalidOperationException("OpenGL 3.3 isn't available. Installing your graphics card's driver, or the Mesa drivers, should fix this.");
    }
    static IntPtr Gl(string n) { var p = eglGetProcAddress("gl" + n); return p != IntPtr.Zero ? p : throw new InvalidOperationException("OpenGL has no gl" + n); }

    delegate* unmanaged<int, int, void> bindBuffer, bindFramebuffer, bindTexture, blendFunc; delegate* unmanaged<int, void> enable, disable, useProgram, clear, bindVertexArray;
    delegate* unmanaged<int, nint, void*, int, void> bufferData; delegate* unmanaged<int, nint, nint, void*, void> bufferSubData; delegate* unmanaged<int, int, int, int, void> viewport;
    delegate* unmanaged<int, int, int, void> drawArrays; delegate* unmanaged<int, int, int, int, void> drawInstanced; delegate* unmanaged<int, int, int, int, int, int, void*, void> readPixels; delegate* unmanaged<int> getError;
    delegate* unmanaged<int, int*, void> genTextures, genFramebuffers, deleteTextures, deleteFramebuffers;
    delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void> texImage; delegate* unmanaged<int, int, int, int, int, void> attach; delegate* unmanaged<int, int> status;
    int cat, sparks, cbU, cbP, cbS;
    sealed class Target { public int w, h, tex, fbo; public long used; }
    readonly List<Target> targets = new List<Target>(); long clock;

    void Create()
    {
        Connect();
        bindBuffer = (delegate* unmanaged<int, int, void>)Gl("BindBuffer"); bindFramebuffer = (delegate* unmanaged<int, int, void>)Gl("BindFramebuffer"); bindTexture = (delegate* unmanaged<int, int, void>)Gl("BindTexture"); blendFunc = (delegate* unmanaged<int, int, void>)Gl("BlendFunc");
        enable = (delegate* unmanaged<int, void>)Gl("Enable"); disable = (delegate* unmanaged<int, void>)Gl("Disable"); useProgram = (delegate* unmanaged<int, void>)Gl("UseProgram"); clear = (delegate* unmanaged<int, void>)Gl("Clear"); bindVertexArray = (delegate* unmanaged<int, void>)Gl("BindVertexArray");
        bufferData = (delegate* unmanaged<int, nint, void*, int, void>)Gl("BufferData"); bufferSubData = (delegate* unmanaged<int, nint, nint, void*, void>)Gl("BufferSubData"); viewport = (delegate* unmanaged<int, int, int, int, void>)Gl("Viewport");
        drawArrays = (delegate* unmanaged<int, int, int, void>)Gl("DrawArrays"); drawInstanced = (delegate* unmanaged<int, int, int, int, void>)Gl("DrawArraysInstanced"); readPixels = (delegate* unmanaged<int, int, int, int, int, int, void*, void>)Gl("ReadPixels"); getError = (delegate* unmanaged<int>)Gl("GetError");
        genTextures = (delegate* unmanaged<int, int*, void>)Gl("GenTextures"); genFramebuffers = (delegate* unmanaged<int, int*, void>)Gl("GenFramebuffers"); deleteTextures = (delegate* unmanaged<int, int*, void>)Gl("DeleteTextures"); deleteFramebuffers = (delegate* unmanaged<int, int*, void>)Gl("DeleteFramebuffers");
        texImage = (delegate* unmanaged<int, int, int, int, int, int, int, int, void*, void>)Gl("TexImage2D"); attach = (delegate* unmanaged<int, int, int, int, int, void>)Gl("FramebufferTexture2D"); status = (delegate* unmanaged<int, int>)Gl("CheckFramebufferStatus");
        Card = Marshal.PtrToStringUTF8(((delegate* unmanaged<int, IntPtr>)Gl("GetString"))(0x1F01)); Software = Card.Contains("llvmpipe") || Card.Contains("softpipe") || Card.Contains("swrast");
        int vao; ((delegate* unmanaged<int, int*, void>)Gl("GenVertexArrays"))(1, &vao); bindVertexArray(vao);

        cat = Program("void main() { vec2 p = vec2(gl_VertexID & 2, (gl_VertexID << 1) & 2); gl_Position = vec4(p * 2 - 1, 0, 1); }",
            "struct Prim { vec4 a, b, sh, up, info; };\nstruct U { vec4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, lineC, inner, acc, p1, p2, p3; };\nlayout(std140) uniform C0 { U u; };\nlayout(std140) uniform C1 { Prim pr[100]; };\n" + Translate("cat.hlsl", "float cross2(") + "void main() { colour = fs(vec4(gl_FragCoord.x, u.view.y - gl_FragCoord.y, 0, 1)); }", "C0", "C1");
        const string spark = "struct S { vec4 ab, color, shape; };\nlayout(std140) uniform C0 { vec4 view; S s[256]; };\n";
        sparks = Program(spark + @"out vec2 vp; flat out vec4 vc, va, vh;
void main() {
    S q = s[gl_InstanceID]; vec2 a = q.ab.xy, b = q.ab.zw, d = b - a; float l = length(d); d = l > .001 ? d / max(l, .001) : vec2(1, 0);
    float r = max(q.shape.x, q.shape.y), pad = q.shape.z == 0 ? r * 4 + 3 : r * 1.5 + 2;
    vec2 c = vec2((gl_VertexID & 1) != 0 ? 1 : -1, (gl_VertexID & 2) != 0 ? 1 : -1), p = (c.x > 0 ? b : a) + d * c.x * pad + vec2(d.y, -d.x) * c.y * pad;
    gl_Position = vec4((p - view.xy) / view.zw * 2 - 1, 0, 1); vp = p; vc = q.color; va = q.ab; vh = q.shape;
}", "in vec2 vp; flat in vec4 vc, va, vh;\nstruct V { vec2 p; vec4 color, ab, shape; };\n" + Translate("sparks.hlsl", "float4 fs(V i)") + "void main() { colour = fs(V(vp, vc, va, vh)); }", "C0");
        cbU = Buffer(sizeof(Uniforms)); cbP = Buffer(sizeof(Prim) * 100); cbS = Buffer(sizeof(V4) + sizeof(Spark) * Batch);
        blendFunc(1, 0x303);       // sparks are laid over each other: new colour + old colour * (1 - alpha)
    }

    /// The Windows app's shaders, so a character looks the same everywhere. HLSL and GLSL differ in a few names only.
    static string Translate(string file, string from)
    {
        string t; using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file))) t = r.ReadToEnd();
        t = t.Substring(t.IndexOf(from, StringComparison.Ordinal)); t = Regex.Replace(t, @"\[(loop|unroll)\]", ""); t = Regex.Replace(t, @"\(\(float3\)\(([\d.]+)\)\)", "vec3($1)"); t = Regex.Replace(t, @"float4 fs\((float4 \w+|V i)[^)]*\) : SV_Target", "vec4 fs($1)");
        return @"float sstep(float a, float b, float x) { float t = clamp((x - a) / (b - a), 0.0, 1.0); return t * t * (3 - 2 * t); }
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
#define frac fract
#define atan2 atan
#define smoothstep sstep
" + t + "\n";
    }
    int Program(string vertex, string pixel, params string[] blocks)
    {
        var get = (delegate* unmanaged<int, int, int*, void>)Gl("GetProgramiv"); int id = ((delegate* unmanaged<int>)Gl("CreateProgram"))(), ok;
        foreach (var (type, src) in new[] { (0x8B31, "#version 330 core\n" + vertex), (0x8B30, "#version 330 core\nout vec4 colour;\n" + pixel) })
        {
            int s = ((delegate* unmanaged<int, int>)Gl("CreateShader"))(type); var bytes = Encoding.UTF8.GetBytes(src); int len = bytes.Length;
            fixed (byte* b = bytes) { byte* p = b; ((delegate* unmanaged<int, int, byte**, int*, void>)Gl("ShaderSource"))(s, 1, &p, &len); }
            ((delegate* unmanaged<int, void>)Gl("CompileShader"))(s); ((delegate* unmanaged<int, int, int*, void>)Gl("GetShaderiv"))(s, 0x8B81, &ok);
            if (ok == 0) throw new InvalidOperationException("Shader: " + Log("GetShaderInfoLog", s));
            ((delegate* unmanaged<int, int, void>)Gl("AttachShader"))(id, s);
        }
        ((delegate* unmanaged<int, void>)Gl("LinkProgram"))(id); get(id, 0x8B82, &ok); if (ok == 0) throw new InvalidOperationException("Shader: " + Log("GetProgramInfoLog", id));
        for (int i = 0; i < blocks.Length; i++) fixed (byte* n = Encoding.ASCII.GetBytes(blocks[i] + "\0")) ((delegate* unmanaged<int, int, int, void>)Gl("UniformBlockBinding"))(id, ((delegate* unmanaged<int, byte*, int>)Gl("GetUniformBlockIndex"))(id, n), i);
        return id;
    }
    static string Log(string how, int id) { byte* b = stackalloc byte[4096]; int n; ((delegate* unmanaged<int, int, int*, byte*, void>)Gl(how))(id, 4096, &n, b); return Encoding.UTF8.GetString(b, n); }
    int Buffer(int size) { int b; ((delegate* unmanaged<int, int*, void>)Gl("GenBuffers"))(1, &b); bindBuffer(0x8A11, b); bufferData(0x8A11, size, null, 0x88E8); return b; }
    void Fill(int buffer, void* data, int size) { bindBuffer(0x8A11, buffer); bufferSubData(0x8A11, 0, size, data); }
    void Use(int slot, int buffer) { if (bindBase == null) bindBase = (delegate* unmanaged<int, int, int, void>)Gl("BindBufferBase"); bindBase(0x8A11, slot, buffer); }
    delegate* unmanaged<int, int, int, void> bindBase;

    void For(int w, int h)
    {
        var t = targets.Find(x => x.w == w && x.h == h);
        if (t == null)
        {
            if (targets.Count >= 6) { targets.Sort((a, b) => a.used.CompareTo(b.used)); int f = targets[0].fbo, x = targets[0].tex; deleteFramebuffers(1, &f); deleteTextures(1, &x); targets.RemoveAt(0); }
            int tex, fbo; genTextures(1, &tex); bindTexture(0xDE1, tex); texImage(0xDE1, 0, 0x8058, w, h, 0, 0x80E1, 0x8367, null);
            genFramebuffers(1, &fbo); bindFramebuffer(0x8D40, fbo); attach(0x8D40, 0x8CE0, 0xDE1, tex, 0);
            if (status(0x8D40) != 0x8CD5) throw new InvalidOperationException("OpenGL could not make a picture of " + w + " x " + h);
            targets.Add(t = new Target { w = w, h = h, tex = tex, fbo = fbo });
        }
        t.used = ++clock; bindFramebuffer(0x8D40, t.fbo);
    }

    /// Fills the surface with one frame. `ox`, `oy` is the canvas point at the bottom left corner.
    public void Draw(RigFrame f, Surface to, float scale, float ox = 0, float oy = 0) => Do(() =>
    {
        var u = f.u; int n = Math.Min(100, f.prims.Count); u.view.x = scale; u.view.y = to.h; u.view.z = n; u.headC.x -= ox; u.headC.y -= oy;
        Prim* pr = stackalloc Prim[100];
        for (int i = 0; i < n; i++) { var q = f.prims[i]; q.a.x -= ox; q.a.y -= oy; q.b.x -= ox; q.b.y -= oy; q.sh.x -= ox; q.sh.y -= oy; q.sh.z -= ox; q.sh.w -= oy; pr[i] = q; }
        For(to.w, to.h); viewport(0, 0, to.w, to.h); disable(0xBE2); useProgram(cat); Fill(cbU, &u, sizeof(Uniforms)); Fill(cbP, pr, sizeof(Prim) * n); Use(0, cbU); Use(1, cbP);
        drawArrays(4, 0, 3); Fetch(to, to.w, to.h);
    });

    const int Batch = 256;     // small enough for every graphics card
    static readonly byte[] block = new byte[sizeof(V4) + sizeof(Spark) * Batch];
    /// Fills the top left w x h pixels of the surface with sparks. (x, y) is the bottom left corner of the part of the world that is shown, wide x high its size.
    public void Draw(List<Spark> l, Surface to, int w, int h, double x, double y, double wide, double high) => Do(() =>
    {
        For(to.w, to.h); viewport(0, 0, w, h); clear(0x4000); enable(0xBE2); useProgram(sparks); Use(0, cbS);
        fixed (byte* b = block) for (int at = 0; at < l.Count; at += Batch)
            {
                int n = Math.Min(Batch, l.Count - at); *(V4*)b = new V4((float)x, (float)y, (float)wide, (float)high);
                CollectionsMarshal.AsSpan(l).Slice(at, n).CopyTo(new Span<Spark>(b + sizeof(V4), n)); Fill(cbS, b, sizeof(V4) + sizeof(Spark) * n); drawInstanced(5, 0, 4, n);
            }
        Fetch(to, w, h);
    });
    byte[] back = new byte[0];
    void Fetch(Surface to, int w, int h)       // OpenGL's first row is the bottom one
    {
        if (back.Length < w * h * 4) back = new byte[w * h * 4];
        fixed (byte* b = back) { readPixels(0, 0, w, h, 0x80E1, 0x8367, b); for (int y = 0; y < h; y++) System.Buffer.MemoryCopy(b + (h - 1 - y) * w * 4, (byte*)to.bits + y * to.w * 4, w * 4, w * 4); }
        int e = getError(); if (e != 0) throw new InvalidOperationException("OpenGL error 0x" + e.ToString("X"));
    }
}
