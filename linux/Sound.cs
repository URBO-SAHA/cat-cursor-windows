using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

/// Plays a sound through PulseAudio or PipeWire, or straight through ALSA where neither is there.
static unsafe partial class Sounds
{
    [StructLayout(LayoutKind.Sequential)] struct Spec { public int format; public uint rate; public byte channels; }
    const string P = "libpulse-simple.so.0", A = "libasound.so.2";
    [DllImport(P)] static extern IntPtr pa_simple_new(string server, string app, int dir, string dev, string what, ref Spec s, IntPtr map, IntPtr buffer, out int error);
    [DllImport(P)] static extern int pa_simple_write(IntPtr s, short[] data, nint bytes, out int error);
    [DllImport(P)] static extern int pa_simple_drain(IntPtr s, out int error);
    [DllImport(P)] static extern void pa_simple_free(IntPtr s);
    [DllImport(A)] static extern int snd_pcm_open(out IntPtr h, string name, int dir, int mode);
    [DllImport(A)] static extern int snd_pcm_set_params(IntPtr h, int format, int access, uint channels, uint rate, int resample, uint latency);
    [DllImport(A)] static extern nint snd_pcm_writei(IntPtr h, short[] data, nint frames);
    [DllImport(A)] static extern int snd_pcm_drain(IntPtr h);
    [DllImport(A)] static extern int snd_pcm_close(IntPtr h);

    [DllImport(A)] static extern int snd_lib_error_set_handler(delegate* unmanaged<IntPtr, int, IntPtr, int, IntPtr, void> f);
    [UnmanagedCallersOnly] static void Quiet(IntPtr file, int line, IntPtr where, int code, IntPtr text) { }

    static bool Out(string n, double volume)
    {
        var w = Load(n); var s = Array.ConvertAll(w.samples, x => (short)(x * volume));
        try
        {
            var spec = new Spec { format = 3, rate = w.f.rate, channels = (byte)w.f.channels }; var h = pa_simple_new(null, "Cat Cursor", 1, null, "Cat", ref spec, IntPtr.Zero, IntPtr.Zero, out _);
            if (h != IntPtr.Zero) { bool ok = pa_simple_write(h, s, s.Length * 2, out _) == 0 && pa_simple_drain(h, out _) == 0; pa_simple_free(h); return ok; }
        }
        catch (DllNotFoundException) { }
        try
        {
            snd_lib_error_set_handler(&Quiet); if (snd_pcm_open(out var h, "default", 0, 0) != 0) return false;       // no speakers
            bool ok = snd_pcm_set_params(h, 2, 3, w.f.channels, w.f.rate, 1, 100000) == 0 && snd_pcm_writei(h, s, s.Length / w.f.channels) > 0; if (ok) snd_pcm_drain(h);
            snd_pcm_close(h); return ok;
        }
        catch (DllNotFoundException) { return false; }
    }
}

/// How loud the computer is, from PulseAudio or PipeWire. They call back when it changes.
static unsafe class SystemVolume
{
    const string P = "libpulse.so.0";
    [DllImport(P)] static extern IntPtr pa_threaded_mainloop_new();
    [DllImport(P)] static extern IntPtr pa_threaded_mainloop_get_api(IntPtr m);
    [DllImport(P)] static extern int pa_threaded_mainloop_start(IntPtr m);
    [DllImport(P)] static extern IntPtr pa_context_new(IntPtr api, string name);
    [DllImport(P)] static extern int pa_context_connect(IntPtr c, string server, int flags, IntPtr spawn);
    [DllImport(P)] static extern int pa_context_get_state(IntPtr c);
    [DllImport(P)] static extern void pa_context_set_state_callback(IntPtr c, delegate* unmanaged<IntPtr, IntPtr, void> f, IntPtr data);
    [DllImport(P)] static extern void pa_context_set_subscribe_callback(IntPtr c, delegate* unmanaged<IntPtr, int, uint, IntPtr, void> f, IntPtr data);
    [DllImport(P)] static extern IntPtr pa_context_subscribe(IntPtr c, int mask, IntPtr f, IntPtr data);
    [DllImport(P)] static extern IntPtr pa_context_get_sink_info_by_name(IntPtr c, string name, delegate* unmanaged<IntPtr, IntPtr, int, IntPtr, void> f, IntPtr data);
    [DllImport(P)] static extern void pa_operation_unref(IntPtr o);

    static int started; static volatile float now = -1;
    public static float? Read() { if (Interlocked.Exchange(ref started, 1) == 0) Start(); float v = now; return v < 0 ? null : v; }
    static void Start()
    {
        try
        {
            var m = pa_threaded_mainloop_new(); var c = pa_context_new(pa_threaded_mainloop_get_api(m), "Cat Cursor");
            pa_context_set_state_callback(c, &State, IntPtr.Zero); pa_context_set_subscribe_callback(c, &Changed, IntPtr.Zero);
            if (pa_context_connect(c, null, 1, IntPtr.Zero) == 0) pa_threaded_mainloop_start(m);
        }
        catch (DllNotFoundException) { }        // then the cat just doesn't talk when the volume changes
    }
    static void Drop(IntPtr op) { if (op != IntPtr.Zero) pa_operation_unref(op); }
    static void Ask(IntPtr c) => Drop(pa_context_get_sink_info_by_name(c, "@DEFAULT_SINK@", &Told, IntPtr.Zero));
    [UnmanagedCallersOnly] static void State(IntPtr c, IntPtr data) { if (pa_context_get_state(c) == 4) { Drop(pa_context_subscribe(c, 1 | 0x80, IntPtr.Zero, IntPtr.Zero)); Ask(c); } }
    [UnmanagedCallersOnly] static void Changed(IntPtr c, int what, uint index, IntPtr data) => Ask(c);
    [UnmanagedCallersOnly]
    static void Told(IntPtr c, IntPtr info, int end, IntPtr data)
    {
        if (end != 0 || info == IntPtr.Zero) return;
        int n = Math.Min(32, (int)*(byte*)(info + 172)); uint top = 0; for (int i = 0; i < n; i++) top = Math.Max(top, *(uint*)(info + 176 + i * 4));      // pa_cvolume inside pa_sink_info
        now = *(int*)(info + 304) != 0 ? 0 : top / 65536f;
    }
}
