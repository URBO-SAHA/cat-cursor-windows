"""Sound for the superhero film, made from scratch: sound.py <out folder> writes heroes.wav (20.5 s). Times match main.swift. Needs numpy."""
import sys, os
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, "../sound.py")).read()
head, rest = src.split("groove(0.0, 13.75)")
exec(head.replace("LEN = 48000, 36.0", "LEN = 48000, 20.5"))
exec(rest[rest.index("def voice("):rest.index('if sys.argv[1] == "app"')])
clock = np.arange(N) / SR
def curve(*pts): return np.interp(clock, *zip(*pts))
def animal(n):
    w = wave.open(os.path.join(here, "../../Sounds", n + ".wav")); a = np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, w.getnchannels()).mean(1) / 32768
    return np.interp(np.arange(int(len(a) * SR / w.getframerate())) * w.getframerate() / SR, np.arange(len(a)), a)

# ---- instruments
def brass(m, d, bright=1.0):
    t = T(d); f = hz(m) * (1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.minimum(1, t * 2)); a = np.minimum(1, t / 0.05); out = 0
    for det in (-0.004, 0.0, 0.005):
        p = glide(f * (1 + det)); out = out + sum(np.sin(p * k) / k * np.exp(-((k - 1) * (0.34 - 0.2 * bright * a)) ** 1.3) for k in range(1, 13))
    return fade(out / 4 * a, 0.02, min(0.16, d / 2))
def strings(m, d=0.2): t = T(d); return fade(sum(np.sin(2 * np.pi * hz(m) * k * t + k) / k for k in range(1, 9)) * np.exp(-t * 7), 0.008, 0.05)
def pad(m, d): t = T(d); return fade(sum(np.sin(2 * np.pi * hz(m) * r * t + r) for r in (0.997, 1, 1.004, 2.003)) / 4, 0.4, 0.5)
def boom(d=1.4): t = T(d); return fade(np.tanh(2.2 * np.sin(glide(34 + 70 * np.exp(-t * 14))) * np.exp(-t * 3.2)) + 0.25 * band(noise(d), 40, 400) * np.exp(-t * 9) / 3, 0.002, 0.2)
def tom(f=90): t = T(0.4); return fade(np.sin(glide(f * (1 + 0.7 * np.exp(-t * 22)))) * np.exp(-t * 8) + 0.05 * band(noise(0.4), 200, 3000) * np.exp(-t * 40), 0.002)
def crash(d=1.8): t = T(d); x = band(noise(d), 3500, 14000); return fade(x / np.abs(x).max() * np.exp(-t * 2.6), 0.002, 0.3)
def rise(d): t = T(d); x = band(noise(d), 700, 7000); return fade(x / np.abs(x).max() * (t / d) ** 2.4, 0.01, 0.02)

# ---- score: D minor at 104 beats a minute, four beats to each hero
B, S0 = 0.575, 1.8
START = [S0 + 2.3 * i for i in range(7)]
for n in (38, 45, 50, 57): put(music, 0.0, pad(n, 2.0), 0.11)
put(music, 0.0, boom(), 0.5); put(music, 0.45, boom(1.0), 0.45)
for t0, n in ((0.75, 62), (0.94, 65), (1.13, 69), (1.32, 74)): put(music, t0, brass(n, 0.3 if n < 74 else 0.5), 0.2)
put(music, 0.7, rise(1.1), 0.2)
CHORDS = [(38, [62, 65, 69]), (34, [62, 65, 70]), (41, [60, 65, 69]), (36, [60, 64, 67]), (38, [62, 65, 69]), (43, [62, 67, 70])]
TUNE = [[(0, 74, 1.5), (1.5, 72, .5), (2, 69, 1), (3, 72, 1)], [(0, 74, 1.5), (1.5, 77, .5), (2, 77, 1), (3, 74, 1)], [(0, 72, 1.5), (1.5, 69, .5), (2, 65, 1), (3, 69, 1)], [(0, 67, 1), (1, 72, 1), (2, 76, 2)], [(0, 74, 1.5), (1.5, 76, .5), (2, 77, 1), (3, 81, 1)], [(0, 79, 1), (1, 77, 1), (2, 76, 1), (3, 79, 1)]]
def bar(t0, root, ch, tune, beats=4, loud=1.0):
    for i in range(beats * 4):
        t = t0 + i * B / 4; put(music, t, strings(root + 12 + (0, 0, 12, 0, 7, 0, 12, 7)[i % 8]), 0.17 * loud * (1.25 if i % 4 == 0 else 0.8), -0.35); put(music, t, shaker(), 0.07 if i % 2 else 0.12, 0.4)
    for b in range(beats):
        put(music, t0 + b * B, kick(), 0.65); put(music, t0 + b * B, bass(root, 0.5), 0.36)
        if b % 2: put(music, t0 + b * B, snap(), 0.42); put(music, t0 + b * B, tom(170), 0.2)
    for n in ch: put(music, t0, brass(n - 12, B * beats * 0.96, 0.4), 0.055 * loud, 0.25)
    for b, n, d in tune: put(music, t0 + b * B, brass(n, d * B * 0.94, 1.1), 0.17 * loud, 0.1); put(music, t0 + b * B, brass(n - 12, d * B * 0.94, 0.8), 0.08 * loud, -0.2)
for i, (root, ch) in enumerate(CHORDS):
    bar(START[i], root, ch, TUNE[i]); put(music, START[i], crash(), 0.2, 0.3); put(music, START[i], boom(1.0), 0.42)
    for k in range(3): put(music, START[i] + 2.3 - 0.43 + k * B / 4, tom(130 - 22 * k), 0.4, -0.4 + 0.4 * k)      # fill into the next hero
F = START[6]
put(music, F, crash(), 0.24); put(music, F, boom(), 0.5)
bar(F, 34, [62, 65, 70], [(0, 74, 1), (1, 77, 1), (2, 82, 2)], 4, 1.05)
for k in range(8): put(music, F + 1.72 + k * 0.072, tom(100 + 9 * k), 0.14 + 0.05 * k, -0.5 + k / 7)
E0 = F + 2.32
put(music, E0, crash(2.2), 0.36); put(music, E0, boom(1.8), 0.75)
for n, g in ((38, .16), (50, .14), (57, .12), (62, .14), (66, .14), (69, .14), (74, .17), (78, .12)): put(music, E0, brass(n, 2.3, 0.9), g)      # ends in the major
for k, n in enumerate((74, 78, 81, 86, 90, 93)): put(music, E0 + 0.32 + k * 0.09, bell(n, 1.4), 0.09, -0.5 + 0.2 * k)

# ---- the powers
def zap(d=0.35): t = T(d); g = np.repeat(rng.random(int(d * 90) + 1), SR // 90 + 1)[:len(t)]; x = np.sign(np.sin(glide(90 + 1500 * g ** 3))) * 0.35 + band(noise(d), 1500, 9000) * 0.5; return fade(x * (g > 0.25) * np.exp(-t * 6), 0.002, 0.04)
def thunder(d=1.3): t = T(d); x = band(noise(d), 40, 900); return fade(x / np.abs(x).max() * np.exp(-t * 2.8) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t)), 0.003, 0.3)
def fire(d=0.9): t = T(d); x = band(noise(d), 120, 2200); x /= np.abs(x).max(); cr = band(noise(d), 2500, 9000) * (np.repeat(rng.random(int(d * 160) + 1), SR // 160 + 1)[:len(t)] > 0.93); return fade((x + 0.25 * cr) * np.minimum(1, t / 0.06) * np.exp(-t * 3), 0.01, 0.2)
def ice(d=0.8): return fade(sum(np.sin(2 * np.pi * f * T(d) + f) * np.exp(-T(d) * r) for f, r in ((2093, 7), (3136, 9), (4186, 11), (5274, 13), (6645, 16))) / 4 + band(noise(d), 4000, 12000) * np.exp(-T(d) * 30) * 0.3, 0.002, 0.1)
def stones(d=0.8):
    x = np.zeros(int(SR * d))
    for _ in range(12): i = int(rng.random() ** 1.5 * (d - 0.12) * SR); q = band(noise(0.08), 200, 1600) * np.exp(-T(0.08) * 60); x[i:i + len(q)] += q * rng.random()
    return x
def puff(d=0.6): t = T(d); x = band(noise(d), 200, 1500); return fade(x / np.abs(x).max() * np.sin(np.pi * np.minimum(1, t / d * 1.4)) ** 0.7 * np.exp(-t * 4), 0.02, 0.2)

for i in range(6): put(fx, START[i] - 0.13, whoosh(0.32, 700, 6000), 0.4, -0.5 + 0.2 * i)                # panel cuts
for t0 in (0.45, 0.53, 0.6): put(fx, t0, zap(0.08), 0.12, 0.6)                                          # the lamp flickers on
v = START[0]                                                                                             # Voltpaw
put(fx, v + 0.02, thunder(), 0.6)
for t in (0.05, 0.3, 0.52, 0.8, 1.45, 1.7, 1.95): put(fx, v + t, zap(), 0.24, rng.random() - 0.7)
for t in np.arange(0.1, 0.8, 0.085): put(fx, v + t, step(), 0.4)
for t in np.arange(1.6, 2.2, 0.085): put(fx, v + t, step(), 0.4)
put(fx, v + 0.85, whoosh(0.6, 200, 1200), 0.4)
v = START[1]                                                                                             # Emberfox
put(fx, v + 0.05, fire(1.0), 0.5, 0.5)
for t, g in ((1.05, 0.8), (1.58, 0.5), (1.85, 0.9)): put(fx, v + t, fire(), g); put(fx, v + t, boom(0.6), 0.4 * g)
put(fx, v + 1.12, animal("voice-fox"), 0.7)
v = START[2]                                                                                             # Frostbun
for t, g in ((0.52, 0.45), (1.02, 0.45), (1.52, 0.7)): put(fx, v + t, ice(), g, rng.random() - 0.5); put(fx, v + t, tap(), 0.7)
for t in (0.02, 0.55, 1.05): put(fx, v + t, slide(420, 900, 0.3), 0.1)
put(fx, v + 1.6, animal("voice-bunny"), 0.55)
v = START[3]                                                                                             # Bouldor
put(fx, v, slide(1300, 300, 0.42), 0.16); put(fx, v, whoosh(0.44, 300, 3000), 0.35)
for t in (0.46, 1.33): put(fx, v + t, boom(1.3), 0.95); put(fx, v + t, thunder(0.9), 0.4); put(fx, v + t + 0.06, stones(), 0.9)
put(fx, v + 1.5, animal("voice-bear"), 0.8)
v = START[4]                                                                                             # Duskclaw
for t, p in ((0.0, -0.7), (0.5, 0.5), (1.2, -0.3)): put(fx, v + t, puff(), 0.5, p); put(fx, v + t, whoosh(0.35, 1500, 300), 0.3, -p)
put(fx, v + 1.6, tap(), 0.8); put(fx, v + 1.95, puff(0.4), 0.7); put(fx, v + 1.65, animal("voice-cat"), 0.45)
v = START[5]                                                                                             # Novahound
for k, n in enumerate((74, 77, 81, 86, 89, 93, 98, 93, 98, 101)): put(fx, v + 0.08 + k * 0.11, bell(n, 0.6), 0.09, np.sin(k))
put(fx, v + 1.35, crash(0.8), 0.14); put(fx, v + 1.35, tap(), 0.8); put(fx, v + 1.8, animal("voice-dog"), 0.8); put(fx, v + 1.8, bell(98, 1), 0.12)
v = START[6]                                                                                             # all of them
for k in range(6): put(fx, v + 0.1 + k * 0.11, whoosh(0.5, 400, 3000), 0.18, (-1) ** k * 0.7)
for i, t in enumerate(np.arange(0.2, 1.6, 0.07)): put(fx, v + t, step(), 0.28, 0.5 * (-1) ** i)
for s, g in ((zap(0.6), 0.35), (fire(), 0.5), (ice(), 0.4), (stones(), 0.6), (puff(), 0.4), (thunder(1.6), 0.6)): put(fx, E0, s, g, rng.random() - 0.5)

duck = np.ones(N)
for t0 in (START[1] + 1.12, START[2] + 1.6, START[3] + 0.46, START[3] + 1.33, START[4] + 1.65, START[5] + 1.8): i = int(t0 * SR); n = int(0.45 * SR); duck[i:i + n] = np.minimum(duck[i:i + n], 0.55 + 0.45 * np.linspace(0, 1, n) ** 2)
music *= duck[:, None]
for b in (music, fx):
    for d, g in ((0.037, 0.15), (0.061, 0.12), (0.097, 0.09), (0.151, 0.06)): k = int(d * SR); b[k:] += b[:-k, ::-1] * g
mix = (music * 0.72 + fx * 0.8) * curve((0, 0), (0.03, 1), (19.7, 1), (20.45, 0))[:, None]
mix = np.tanh(mix * 1.05); save(f"{sys.argv[1]}/heroes.wav", mix * 0.9 / np.abs(mix).max())
