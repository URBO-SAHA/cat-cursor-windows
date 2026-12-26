using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

/// Short sounds for what the cat does. The files are made by promo/sound.py and live inside the .exe.
static partial class Sounds
{
    public static readonly string[] Names = new[] { "tap", "tap2", "roll", "purr", "fall" }.Concat(Enum.GetNames(typeof(Animal)).Select(a => "voice-" + a)).ToArray();
    static string Name(Act a, Animal n)
    {
        switch (a)
        {
            case Act.leftPaw: case Act.bothPaws: return "tap";
            case Act.rightPaw: return "tap2";
            case Act.roll: case Act.purr: case Act.fall: return a.ToString();
            case Act.meow: return "voice-" + n;
            default: return null;
        }
    }
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct Format { public ushort tag, channels; public uint rate, bytes; public ushort align, bits, extra; }

    sealed class Wave { public Format f; public short[] samples; }
    static readonly Dictionary<string, Wave> cache = new Dictionary<string, Wave>();
    static readonly Dictionary<string, DateTime> began = new Dictionary<string, DateTime>();
    static int playing;

    static Wave Load(string n)
    {
        lock (cache)
        {
            if (cache.TryGetValue(n, out var hit)) return hit;
            using (var r = new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".wav") ?? throw new FileNotFoundException(n)))
            {
                var w = new Wave(); r.ReadBytes(12);
                while (w.samples == null)
                {
                    string id = new string(r.ReadChars(4)); int size = r.ReadInt32();
                    if (id == "fmt ") { w.f = new Format { tag = r.ReadUInt16(), channels = r.ReadUInt16(), rate = r.ReadUInt32(), bytes = r.ReadUInt32(), align = r.ReadUInt16(), bits = r.ReadUInt16() }; r.ReadBytes(size - 16); }
                    else if (id == "data") { var b = r.ReadBytes(size); w.samples = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, w.samples, 0, w.samples.Length * 2); }
                    else r.ReadBytes(size);
                }
                return cache[n] = w;
            }
        }
    }
    public static void Play(Act a, Animal animal, double volume)
    {
        var n = Name(a, animal); if (n == null) return;
        lock (began)    // holding a volume key must not stutter
        {
            if (!n.StartsWith("tap") && began.TryGetValue(n, out var t) && (DateTime.UtcNow - t).TotalSeconds < 0.45) return;
            if (playing >= 6) return;
            began[n] = DateTime.UtcNow; playing++;
        }
        ThreadPool.QueueUserWorkItem(_ => { try { Out(n, volume); } finally { lock (began) playing--; } });      // waking the speakers must never stall the cat
    }
    /// For the tests: the sounds that are missing or empty.
    public static string[] Broken() => Names.Where(n => { try { var w = Load(n); return w.samples.Length < 1000 || w.f.bits != 16; } catch (IOException) { return true; } }).ToArray();
}
