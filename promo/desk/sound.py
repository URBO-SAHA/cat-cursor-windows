"""Sound for the desktop video, made from scratch: sound.py <out folder> writes desk.wav (25 s). Times match main.swift. Needs numpy."""
import sys, os
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../sound.py")).read()
head, rest = src.split("groove(0.0, 13.75)")                     # the instruments, not the other video's score
exec(head.replace("LEN = 48000, 36.0", "LEN = 48000, 25.0"))
exec(rest[rest.index("def voice("):rest.index('if sys.argv[1] == "app"')])
clock = np.arange(N) / SR
def curve(*pts): return np.interp(clock, *zip(*pts))

# the score: quiet while the cat works, it moves into the player and gets loud, then a lullaby
groove(0.525, 13.6)
music *= curve((0, 0.3), (1.5, 0.5), (13.3, 0.5), (13.6, 0.15))[:, None]
own = music.copy(); music[:] = 0
groove(13.7, 18.2, first=4)
music *= curve((13.7, 0.45), (14.0, 0.45), (14.2, 0.8), (14.8, 0.8), (15.0, 1.25), (16.2, 1.0), (17.2, 0.6), (18.2, 0.0))[:, None]
for i, n in enumerate([72, 76, 79, 84, 81, 77, 76, 72, 67, 71, 74, 72]): put(music, 18.4 + i * 0.42, bell(n), 0.13, 0.2 * (-1) ** i)
for n in (48, 55, 64): put(music, 18.4, fade(np.sin(2 * np.pi * hz(n) * T(6.0)), 0.8, 1.6), 0.04)
music += own

# the room: air, birds outside in the morning, crickets at night
air = band(rng.standard_normal(N), 60, 500); air /= np.abs(air).max()
for ch in (0, 1): fx[:, ch] += np.roll(air, ch * 9000) * 0.05
def chirp(f, d=0.09): t = T(d); return fade(np.sin(glide(f + 900 * np.sin(np.pi * t / d))) * np.sin(np.pi * t / d), 0.01, 0.02)
for t0, f, pan in ((0.2, 3300, -0.8), (1.9, 2900, 0.8), (4.4, 3500, -0.7), (7.8, 3000, 0.8), (11.3, 3400, -0.8)):
    for k in range(3 + int(f) % 2): put(fx, t0 + k * 0.13, chirp(f + 160 * k), 0.045, pan)
for t0 in np.arange(18.3, 24.6, 0.62):
    for k in range(3): put(fx, t0 + k * 0.045, fade(np.sin(2 * np.pi * 4300 * T(0.03)), 0.008, 0.012), 0.03, 0.75)

# paws while it runs, louder when it runs faster
for a, b in ((0.55, 1.65), (5.05, 5.95), (7.75, 8.65), (9.55, 10.45), (10.95, 12.0), (12.75, 13.65), (17.25, 17.65)):
    for i, t in enumerate(np.arange(a, b, 0.095)): put(fx, t, step(), 0.2 + 0.2 * np.sin(np.pi * (t - a) / (b - a)), 0.25 * (-1) ** i)

# reading: wheel ticks and paper
for i, t in enumerate(np.arange(2.55, 4.75, 0.08)): put(fx, t, fade(band(noise(0.02), 1800, 6000)), 0.16, 0.2)
for t0 in (2.5, 3.3, 4.1): put(fx, t0, whoosh(0.6, 1500, 5000), 0.09)
# budget: tap, a coin, a higher coin, a till
for i, t0 in enumerate((6.2, 6.6, 7.0)):
    put(fx, t0 + 0.07, tap(), 0.9)
    put(fx, t0 + 0.1, bell(84 + 5 * i, 0.5), 0.14, 0.3); put(fx, t0 + 0.17, bell(91 + 5 * i, 0.7), 0.14, 0.3)
for k in range(9): put(fx, 7.22 + k * 0.035, bell(98 + (k * 5) % 7, 0.25), 0.06, 0.3)
# notification, then the swat
for n, d in ((79, 0), (84, 0.13)): put(fx, 7.75 + d, bell(n, 1.0), 0.24, 0.5)
put(fx, 9.07, tap(), 1.0); put(fx, 9.08, kick(), 0.55); put(fx, 9.08, whoosh(0.55, 500, 3500), 0.5, 0.5); put(fx, 9.1, slide(700, 1500, 0.35), 0.08, 0.5)
# file: pick up, drag, crumple into the bin
put(fx, 10.82, tap(), 0.7); put(fx, 10.95, whoosh(1.1, 500, 2200), 0.17)
crumple = band(noise(0.55), 1500, 7000) * np.repeat(rng.random(56) ** 3, 480)[:int(SR * 0.55)]
put(fx, 12.15, fade(crumple / np.abs(crumple).max(), 0.004, 0.2), 0.6, 0.1); put(fx, 12.17, kick(), 0.5); put(fx, 12.36, bell(52, 0.5), 0.12)
# volume and its critic
for t0 in (13.98, 14.78): put(fx, t0, pop(520 if t0 < 14.5 else 700), 0.4)
put(fx, 14.05, meow(0.55, 560), 0.45); put(fx, 14.85, meow(0.95, 610), 0.9)
# petting, then sleep
t = T(3.6); p = band(noise(3.6), 90, 650) * (0.12 + np.maximum(0, np.sin(glide(25 + 2 * np.sin(2 * np.pi * 0.7 * t)))) ** 2) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.7 * t))
put(fx, 16.1, fade(p / np.abs(p).max(), 0.3, 1.4), 0.8)
for t0 in (19.4, 21.2, 23.0): put(fx, t0, whoosh(0.8, 300, 1100), 0.16); put(fx, t0 + 0.9, whoosh(0.7, 200, 700), 0.12)
put(fx, 21.0, pop(420), 0.22)

music *= curve((0, 1), (14.0, 1), (14.1, 0.5), (14.6, 0.6), (14.85, 0.45), (15.8, 0.5), (16.0, 1), (25, 1))[:, None]
for b in (music, fx):
    for d, g in ((0.031, 0.13), (0.047, 0.10), (0.071, 0.07)):
        k = int(d * SR); b[k:] += b[:-k, ::-1] * g
mix = (music * 0.85 + fx) * curve((0, 0), (0.25, 1), (23.8, 1), (24.95, 0))[:, None]
save(f"{sys.argv[1]}/desk.wav", np.tanh(mix * 1.1))
