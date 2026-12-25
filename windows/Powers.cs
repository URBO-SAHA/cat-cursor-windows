using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;

/// One glowing or solid thing: a line between two points with a radius at each end.
[StructLayout(LayoutKind.Sequential)]
struct Spark
{
    public V4 ab;       // x, y, x, y
    public V4 color;
    public V4 shape;    // radius a, radius b, kind, turn
    /// How far the picture reaches past the two points. The shader uses the same sum.
    public float Pad { get { float r = Math.Max(shape.x, shape.y); return shape.z == 0 ? r * 4 + 3 : r * 1.5f + 2; } }
}
enum Glow { bolt = 0, flame, flake, star, ring, smoke, rock, core }

/// What a hero leaves behind: lightning, flames, snow, stones, smoke or stars. Works in points, y up.
sealed class Powers
{
    sealed class Bit { public P2 p, v; public double age, life, r, grow, turn, spin, fall, floor = double.NegativeInfinity; public Glow kind; public V4 color; }
    sealed class Arc { public P2[] pts; public double age, life, w; public V4 color; }
    struct Step { public P2 p; public double t; public bool on; }
    const double Memory = 0.34;     // seconds of path that lightning follows
    readonly List<Bit> bits = new List<Bit>(); readonly List<Arc> arcs = new List<Arc>(); readonly List<Step> trail = new List<Step>();
    readonly List<Spark> sparks = new List<Spark>(), cores = new List<Spark>();
    double[][] strands; double clock, owed, nextIdle = 1.5, strandAt; Power kind = Power.none;

    public bool Empty => bits.Count == 0 && arcs.Count == 0 && !trail.Exists(x => x.on);
    public void Clear() { bits.Clear(); arcs.Clear(); trail.Clear(); }
    static V4 C(string hex, float a = 1) { var c = Style.Vec(hex); c.w = a; return c; }
    static double R(double a, double b) => M.random(a, b);
    static bool Chance(double k) => R(0, 1) < k;

    /// `feet` is where the hero stands, `k` points per rig unit, `drift` moves everything (the preview runs on the spot).
    public void Go(double dt, Power power, Style s, P2 feet, double k, Act act, Act? cue, P2 paw, P2 drift = default, bool quiet = false)
    {
        if (power != kind) { Clear(); kind = power; }
        clock += dt; V4 main = C(s.accent), second = C(s.accessoryColor); double drag = Math.Exp(-2.2 * dt);
        foreach (var b in bits)
        {
            b.age += dt; b.v.y -= b.fall * k * dt;
            b.p.x += (b.v.x + drift.x) * dt; b.p.y += (b.v.y + drift.y) * dt;
            if (b.fall > 0 && b.p.y < b.floor) { b.p.y = b.floor; b.v.y *= -0.35; b.v.x *= 0.6; }
            b.v.x *= drag; if (b.fall == 0) b.v.y *= drag;
            b.r += b.grow * k * dt; b.turn += b.spin * dt;
        }
        bits.RemoveAll(b => b.age >= b.life || b.r <= 0);
        foreach (var a in arcs) { a.age += dt; for (int i = 0; i < a.pts.Length; i++) { a.pts[i].x += drift.x * dt; a.pts[i].y += drift.y * dt; } }
        arcs.RemoveAll(a => a.age >= a.life);
        for (int i = 0; i < trail.Count; i++) { var q = trail[i]; q.p.x += drift.x * dt; q.p.y += drift.y * dt; trail[i] = q; }
        trail.RemoveAll(q => clock - q.t > Memory);
        if (power == Power.none || quiet) return;

        var last = trail.Count > 0 ? trail[trail.Count - 1].p : feet; double dx = feet.x - last.x, dy = feet.y - last.y, dist = M.hypot(dx, dy), speed = dist / Math.Max(dt, 0.001) / k;
        bool fast = act == Act.run || (act == Act.drag || act == Act.walk) && speed > 170;
        trail.Add(new Step { p = feet, t = clock, on = fast });
        var body = new P2(feet.x, feet.y + 30 * k);

        if (fast && power != Power.lightning && dist < 600)
        {
            owed += Math.Min(16, dist / k / (power == Power.fire ? 3.2 : power == Power.shadow ? 4.5 : 6) + 0.25);
            for (; owed >= 1; owed--)
            {
                double u = R(0, 1); var at = new P2(last.x + dx * u + R(-9, 9) * k, last.y + dy * u + R(8, 48) * k);
                switch (power)
                {
                    case Power.fire: Flame(at, k, main, second); break;
                    case Power.ice:
                        if (Chance(0.55)) bits.Add(new Bit { p = at, v = new P2(R(-20, 20) * k, R(-25, 15) * k), life = R(0.6, 1.1), r = R(3, 6.5) * k, grow = -1, turn = R(0, 3), spin = R(-2, 2), kind = Glow.flake, color = main });
                        else bits.Add(new Bit { p = new P2(at.x, feet.y + R(-2, 5) * k), life = 0.9, r = R(4, 8) * k, grow = -4, kind = Glow.smoke, color = C("EAF8FF", 0.55f) });
                        break;
                    case Power.quake:
                        if (Chance(0.35)) Rock(new P2(at.x, feet.y + 3 * k), k, new P2(R(-60, 60) * k, R(60, 150) * k), feet.y + R(-6, 4) * k);
                        else bits.Add(new Bit { p = new P2(at.x, feet.y + R(0, 6) * k), v = new P2(R(-14, 14) * k, R(5, 24) * k), life = 0.55, r = R(4, 8) * k, grow = 12, kind = Glow.smoke, color = C("CBB79C", 0.5f) });
                        break;
                    case Power.shadow: Smoke(at, k, main, second); break;
                    case Power.stars: bits.Add(new Bit { p = at, v = new P2(R(-18, 18) * k, R(-18, 18) * k), life = R(0.5, 1), r = R(6, 13) * k, grow = -7, turn = R(-0.4, 0.4), spin = R(-1, 1), kind = Glow.star, color = Chance(0.65) ? main : second }); break;
                }
            }
        }
        // Lightning: the path just run, redrawn with new kinks many times a second.
        if (clock - strandAt > 0.045 || strands == null) { strandAt = clock; strands = Enumerable.Range(0, 4).Select(_ => Enumerable.Range(0, 64).Select(i => R(-1, 1)).ToArray()).ToArray(); }

        // Tapping lets the power out.
        if (cue == Act.leftPaw || cue == Act.rightPaw || cue == Act.bothPaws) Burst(paw, k, main, second, cue == Act.bothPaws ? 1.5 : 1, feet.y);
        if (cue == Act.meow || cue == Act.fall) Burst(body, k, main, second, 1.3, feet.y);

        // Standing still, a little of it leaks out now and then.
        if ((act == Act.idle || act == Act.sit) && clock > nextIdle)
        {
            nextIdle = clock + R(0.35, 1.1); double side = Chance(0.5) ? 1 : -1; var at = new P2(body.x + side * R(16, 34) * k, body.y + R(-18, 26) * k);
            switch (power)
            {
                case Power.lightning: Bolt(at, new P2(at.x + side * R(8, 20) * k, at.y + R(-20, 20) * k), k, 0.16, Chance(0.5) ? main : second, k); break;
                case Power.fire: Flame(at, k * 0.7, main, second); break;
                case Power.ice: bits.Add(new Bit { p = new P2(at.x, at.y + 26 * k), v = new P2(R(-6, 6) * k, -22 * k), life = 1.6, r = 4 * k, grow = -1.5, spin = 1, kind = Glow.flake, color = main }); break;
                case Power.shadow: Smoke(new P2(at.x, feet.y + 6 * k), k * 0.8, main, second); break;
                case Power.stars: bits.Add(new Bit { p = at, v = new P2(0, 9 * k), life = 0.9, r = 9 * k, grow = -5, spin = 0.8, kind = Glow.star, color = main }); break;
            }
        }
    }

    Bit Flame(P2 p, double k, V4 a, V4 b) { var x = new Bit { p = p, v = new P2(R(-14, 14) * k, R(28, 85) * k), life = R(0.3, 0.62), r = R(9, 17) * k, grow = -20, kind = Glow.flame, color = Chance(0.6) ? a : b }; bits.Add(x); return x; }
    Bit Smoke(P2 p, double k, V4 a, V4 b) { var c = Chance(0.7) ? b : a; c.w = 0.55f; var x = new Bit { p = p, v = new P2(R(-16, 16) * k, R(2, 26) * k), life = R(0.5, 0.95), r = R(9, 16) * k, grow = 12, turn = R(0, 6), spin = R(-2, 2), kind = Glow.smoke, color = c }; bits.Add(x); return x; }
    void Rock(P2 p, double k, P2 v, double floor) => bits.Add(new Bit { p = p, v = v, life = R(0.55, 0.9), r = R(4, 8) * k, grow = -1, turn = R(0, 6), spin = R(-9, 9), kind = Glow.rock, color = C("8B7B6B"), fall = 620, floor = floor });
    void Bolt(P2 a, P2 b, double w, double life, V4 c, double k)
    {
        const int n = 7; double dx = b.x - a.x, dy = b.y - a.y, l = Math.Max(M.hypot(dx, dy), 1); var pts = new P2[n + 1];
        for (int i = 0; i <= n; i++) { double u = (double)i / n, j = i == 0 || i == n ? 0 : R(-1, 1) * Math.Min(9 * k, l * 0.2); pts[i] = new P2(a.x + dx * u - dy / l * j, a.y + dy * u + dx / l * j); }
        arcs.Add(new Arc { pts = pts, life = life, w = w, color = c });
    }
    void Burst(P2 p, double k, V4 a, V4 b, double big, double floor)
    {
        void Around(double count, Action<double, double, int> f) { int n = (int)count; double off = R(0, 6); for (int i = 0; i < n; i++) { double g = off + i * 2 * Math.PI / n + R(-0.2, 0.2); f(Math.Cos(g), Math.Sin(g), i); } }
        switch (kind)
        {
            case Power.lightning:
                Around(7 * big, (x, y, i) => { double l = R(26, 52) * k * big; Bolt(p, new P2(p.x + x * l, p.y + y * l * 0.75), 1.5 * k, R(0.14, 0.3), i % 2 == 0 ? a : b, k); });
                bits.Add(new Bit { p = p, life = 0.22, r = 6 * k, grow = 130 * big, kind = Glow.ring, color = a });
                break;
            case Power.fire: Around(16 * big, (x, y, i) => Flame(p, k, a, b).v = new P2(x * R(50, 130) * k * big, y * R(30, 80) * k * big + 35 * k)); break;
            case Power.ice:
                Around(8 * big, (x, y, i) => { double l = R(16, 30) * k * big; arcs.Add(new Arc { pts = new[] { p, new P2(p.x + x * l, p.y + y * l * 0.7) }, life = 0.4, w = 2.6 * k, color = a }); });
                Around(8 * big, (x, y, i) => bits.Add(new Bit { p = p, v = new P2(x * R(40, 110) * k, y * R(30, 80) * k + 20 * k), life = 0.75, r = R(4, 7) * k, grow = -3, spin = R(-4, 4), kind = Glow.flake, color = a }));
                break;
            case Power.quake:
                for (int i = 0; i < 2; i++) bits.Add(new Bit { p = p, life = 0.42 + i * 0.14, r = (4 - i * 2) * k + 1, grow = (120 - i * 35) * big, kind = Glow.ring, color = i == 0 ? a : b });
                Around(9 * big, (x, y, i) => Rock(p, k, new P2(x * R(50, 130) * k, R(110, 230) * k * big), floor + R(-10, 4) * k));
                break;
            case Power.shadow: Around(12 * big, (x, y, i) => Smoke(p, k, a, b).v = new P2(x * R(40, 100) * k * big, y * R(25, 60) * k * big)); break;
            case Power.stars: Around(12 * big, (x, y, i) => bits.Add(new Bit { p = p, v = new P2(x * R(60, 150) * k * big, y * R(50, 110) * k * big), life = R(0.45, 0.8), r = R(8, 15) * k, grow = -9, turn = R(-0.5, 0.5), spin = R(-2, 2), kind = Glow.star, color = i % 3 == 0 ? b : a })); break;
        }
    }

    void Seg(P2 a, P2 b, double ra, double rb, V4 c, Glow g, double turn = 0)
    {
        var q = new Spark { ab = new V4((float)a.x, (float)a.y, (float)b.x, (float)b.y), color = c, shape = new V4((float)ra, (float)rb, (float)g, (float)turn) }; sparks.Add(q);
        if (g == Glow.bolt) { q.shape.z = (float)Glow.core; cores.Add(q); }     // white middles go on last, so they never break at a kink
    }
    static double Left(double x) => Math.Max(0, 1 - x);

    /// Everything to draw, furthest back first. The list is reused by the next call.
    public List<Spark> Sparks(Style s, double k)
    {
        sparks.Clear(); cores.Clear(); V4 main = C(s.accent), second = C(s.accessoryColor);
        if (kind == Power.lightning && trail.Count > 2 && strands != null)
        {
            // Points along the path at even distances, so the kinks are the same size at every speed.
            var path = new List<(P2 p, double age)>(); double carry = 0, gap = 13 * k;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                if (!trail[i].on) continue;
                P2 a = trail[i].p, b = trail[i - 1].p; double l = M.hypot(b.x - a.x, b.y - a.y); if (l <= 0.01 || l >= 900) continue;
                for (; carry <= l && path.Count < 62; carry += gap) { double u = carry / l; path.Add((new P2(a.x + (b.x - a.x) * u, a.y + (b.y - a.y) * u), clock - trail[i].t)); }
                carry -= l;
            }
            var highs = new double[] { 50, 34, 20, 8 };
            for (int n = 0; n < 4 && path.Count > 1; n++)
            {
                double[] wave = strands[n], sway = strands[(n + 1) % 4], fork = strands[(n + 2) % 4], lift = strands[(n + 3) % 4]; double high = highs[n], w = n == 1 ? 3 : 2;
                P2 At(int i) { double o = Math.Min(1, i / 3.0); return new P2(path[i].p.x + sway[i] * 6 * k * o, path[i].p.y + (high + wave[i] * 11 * o) * k); }
                for (int i = 0; i < path.Count - 1; i++)
                {
                    double f = Left(path[i].age / Memory), g = Left(path[i + 1].age / Memory); if (f <= 0.02) break;
                    var c = n % 2 == 0 ? main : second; c.w = (float)Math.Min(1, f * 1.6);
                    var q = At(i); Seg(q, At(i + 1), w * k * f, w * k * g, c, Glow.bolt);
                    if (i > 1 && Math.Abs(fork[i]) > 0.86) Seg(q, new P2(q.x + wave[i + 1] * 18 * k, q.y + lift[i] * 20 * k), 1.1 * k * f, 0.3 * k, c, Glow.bolt);
                }
            }
        }
        foreach (var b in bits) { var c = b.color; c.w *= (float)Math.Min(1, (1 - b.age / b.life) * (b.kind == Glow.smoke ? 1.2 : 2.2)); Seg(b.p, b.p, b.r, b.r, c, b.kind, b.turn); }
        foreach (var a in arcs)
        {
            double f = 1 - a.age / a.life, n = a.pts.Length - 1; var c = a.color; c.w = (float)Math.Min(1, f * 1.8);
            for (int i = 0; i < n; i++) Seg(a.pts[i], a.pts[i + 1], a.w * (1 - i / n * 0.8), a.w * (1 - (i + 1) / n * 0.8), c, Glow.bolt);
        }
        sparks.AddRange(cores); return sparks;
    }
}

/// The see-through window behind the hero that shows the trail. It is only as big as what it shows, because every pixel has to travel back from the graphics card.
sealed class PowerLayer : IDisposable
{
    readonly Powers powers = new Powers(); readonly Layer win = new Layer(false), cat;
    public bool Showing { get; private set; }
    public PowerLayer(Layer cat) { this.cat = cat; }

    /// `S` is screen pixels per point.
    public void Step(double dt, Style s, Follower f, double S, double fade, double opacity)
    {
        double k = f.size * f.shrink, h = f.anim.heading; var paw = new P2(f.pos.x + Math.Cos(h) * 33 * k, f.pos.y + Math.Sin(h) * 33 * 0.42 * k);
        powers.Go(dt, s.Power, s, f.pos, k, f.anim.act, f.cue, paw, quiet: fade < 0.5);
        if (powers.Empty || fade < 0.01) { Hide(); return; }
        var info = new Native.MONITORINFO { size = 40 }; Native.GetMonitorInfo(Native.MonitorFromPoint(new Native.POINT { x = (int)(f.pos.x * S), y = (int)(-f.pos.y * S) }, 2), ref info);
        var l = powers.Sparks(s, k); var box = Bounds(l, S, info.all);
        if (box.Width <= 0 || box.Height <= 0) { Hide(); return; }
        // The picture only grows or shrinks in big steps, so it isn't made anew for every frame.
        var c = win.Canvas((box.Width + 255) / 256 * 256, (box.Height + 255) / 256 * 256);
        Renderer.Shared.Draw(l, c, box.Width, box.Height, box.Left / S, -box.Bottom / S, box.Width / S, box.Height / S);
        win.Present(box.Left, box.Top, fade * opacity, box.Width, box.Height);
        if (!Showing) { Showing = true; win.Show(true); Raise(); }
    }
    static Rectangle Bounds(List<Spark> l, double S, Native.RECT screen)
    {
        double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
        foreach (var q in l)
        {
            double p = q.Pad * 1.42;        // a tilted rectangle's corners reach further
            x0 = Math.Min(x0, Math.Min(q.ab.x, q.ab.z) - p); x1 = Math.Max(x1, Math.Max(q.ab.x, q.ab.z) + p); y0 = Math.Min(y0, Math.Min(q.ab.y, q.ab.w) - p); y1 = Math.Max(y1, Math.Max(q.ab.y, q.ab.w) + p);
        }
        if (x1 < x0) return Rectangle.Empty;
        return Rectangle.Intersect(Rectangle.FromLTRB((int)Math.Floor(x0 * S), (int)Math.Floor(-y1 * S), (int)Math.Ceiling(x1 * S), (int)Math.Ceiling(-y0 * S)), Rectangle.FromLTRB(screen.l, screen.t, screen.r, screen.b));
    }
    public void Raise() => win.Under(cat);
    public void Clear() { powers.Clear(); Hide(); }
    void Hide() { if (Showing) { Showing = false; win.Show(false); } }
    public void Dispose() => win.Dispose();
}
