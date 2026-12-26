using System;

/// Draws an emoji in colour. GDI+ only knows black and white ones, Direct2D has the coloured set.
static unsafe class ColorText
{
    struct Props { public int type, format, alpha; public float dpiX, dpiY; public int usage, minLevel; }
    [System.Runtime.InteropServices.DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int type, ref Guid iid, IntPtr options, out IntPtr factory);
    [System.Runtime.InteropServices.DllImport("dwrite.dll")] static extern int DWriteCreateFactory(int type, ref Guid iid, out IntPtr factory);
    static void* Fn(IntPtr o, int i) => (*(void***)o)[i];
    static void Ok(int hr) { if (hr < 0) throw new InvalidOperationException("Direct2D 0x" + hr.ToString("X8")); }

    public static void Draw(Surface to, string s, float size)
    {
        IntPtr d2 = IntPtr.Zero, dw = IntPtr.Zero, rt = IntPtr.Zero, brush = IntPtr.Zero, fmt = IntPtr.Zero;
        try
        {
            var i2 = new Guid("06152247-6f50-465a-9245-118bfd3b6007"); var iw = new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");
            Ok(D2D1CreateFactory(0, ref i2, IntPtr.Zero, out d2)); Ok(DWriteCreateFactory(0, ref iw, out dw));
            var p = new Props { format = 87, alpha = 1, dpiX = 96, dpiY = 96 }; IntPtr o;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, Props*, IntPtr*, int>)Fn(d2, 16))(d2, &p, &o)); rt = o;
            int* rc = stackalloc int[4]; rc[2] = to.w; rc[3] = to.h;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int*, int>)Fn(rt, 57))(rt, to.dc, rc));
            fixed (char* fam = "Segoe UI Emoji", loc = "en-us")
                Ok(((delegate* unmanaged[Stdcall]<IntPtr, char*, IntPtr, int, int, int, float, char*, IntPtr*, int>)Fn(dw, 15))(dw, fam, IntPtr.Zero, 400, 0, 5, size, loc, &o));
            fmt = o;
            ((delegate* unmanaged[Stdcall]<IntPtr, int, int>)Fn(fmt, 3))(fmt, 2); ((delegate* unmanaged[Stdcall]<IntPtr, int, int>)Fn(fmt, 4))(fmt, 2);     // centred both ways
            float* black = stackalloc float[4]; black[0] = black[1] = black[2] = 0; black[3] = 1;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, float*, IntPtr, IntPtr*, int>)Fn(rt, 8))(rt, black, IntPtr.Zero, &o)); brush = o;
            float* box = stackalloc float[4]; box[0] = -100; box[1] = 0; box[2] = to.w + 100; box[3] = to.h;
            float* none = stackalloc float[4]; none[0] = none[1] = none[2] = none[3] = 0;
            ((delegate* unmanaged[Stdcall]<IntPtr, void>)Fn(rt, 48))(rt);
            ((delegate* unmanaged[Stdcall]<IntPtr, float*, void>)Fn(rt, 47))(rt, none);
            fixed (char* c = s) ((delegate* unmanaged[Stdcall]<IntPtr, char*, int, IntPtr, float*, IntPtr, int, int, void>)Fn(rt, 27))(rt, c, s.Length, fmt, box, brush, 4, 0);     // 4 = colour fonts
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Fn(rt, 49))(rt, IntPtr.Zero, IntPtr.Zero));
            Native.GdiFlush();
        }
        finally { foreach (var x in new[] { brush, fmt, rt, dw, d2 }) if (x != IntPtr.Zero) System.Runtime.InteropServices.Marshal.Release(x); }
    }
}
