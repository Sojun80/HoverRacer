"""Every sound effect in the game. python3 sfx.py outdir"""
import sys, os; from dsp import *
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
def loop(name, x, level=-18.0):
    """level = RMS in dBFS"""
    x = x / rms(x) * db(level); x = np.where(np.abs(x) > 0.7, np.sign(x) * (0.7 + 0.28 * np.tanh((np.abs(x) - 0.7) / 0.28)), x)
    # 64 samples of run-up and run-on, so the player's interpolation never reads past the loop's ends.
    write(f'{OUT}/{name}.wav', np.concatenate([x[-64:], x, x[:64]]))
def shot(name, x, top=-3.0, a=0.001, b=0.02):
    x = fade(x - np.mean(x) * 0, a, b); write(f'{OUT}/{name}.wav', x / np.abs(x).max() * db(top))

# ===== loops =====
N = 3 * SR
# Engine, low: a throaty hum of detuned harmonics around 58 Hz with a slow throb.
def harm(f0, n, amp, seed, spread=0.35):
    """Harmonic stack that loops: each partial is three close whole-cycle sines, so it beats gently."""
    r = rng(seed); y = np.zeros(n); t = np.arange(n) / SR; k = 1
    while k * f0 < 9000:
        a = amp(k, k * f0)
        if a > 1e-4:
            for d in (-1, 0, 1):
                y += a * (0.6 if d else 1.0) * np.sin(TAU * (snap(k * f0, n) + d * max(1, round(spread * k)) * SR / n) * t + r.random() * TAU)
        k += 1
    return y
f0 = 58.0
hum = harm(f0, N, lambda k, f: k ** -0.9 * (1.0 + 1.6 * np.exp(-((f - 190) / 70) ** 2) + 1.0 * np.exp(-((f - 520) / 150) ** 2)) * np.exp(-f / 900), 1)
hum *= 1 + 0.22 * ring_lfo(N, 3 * 14)          # 14 Hz throb from the hover pads
hum = np.tanh(1.6 * hum / np.abs(hum).max() * 1.4)
hum = ring_filter(hum, lambda f: band(f, 45, 2600))
loop('engine_classic_hum', hum)
# Engine, high: a turbine whine: two not-quite-fifths with a little wobble in pitch, and blade buzz.
def ring_tone(f, n, wob, cyc, ph): 
    p = snap(f, n) * np.arange(n) / SR + wob * ring_lfo(n, cyc, ph); return p
tw = np.zeros(N); r = rng(2)
for f, a in ((230, 1.0), (231.4, .8), (345.7, .5), (460, .55), (463, .4), (690, .3), (921, .28), (1150, .14), (1385, .12), (1842, .07), (2310, .04)):
    tw += a * np.sin(TAU * ring_tone(f, N, 0.10 * f / 230, r.integers(4, 9), r.random()) + r.random() * TAU)
buzz = harm(115, N, lambda k, f: (0.35 if k % 7 == 0 else 0.10) * k ** -0.45 * np.exp(-f / 2600), 3, 0.2)
air = ring_noise(N, lambda f: band(f, 900, 5200) * f ** -0.5, 4)
def tame(x, dbs, corner):
    """turn the sound down above a corner frequency by dbs, gently"""
    g = db(dbs); return ring_filter(x, lambda f: 1 + (g - 1) * (f / corner) ** 2 / (1 + (f / corner) ** 2)) if dbs else x
def as_loud(name, x, first):
    """like loop(), but set by how loud the first version was, so only what was taken away is missing"""
    x = x / rms(first) * db(-18); x = np.where(np.abs(x) > 0.7, np.sign(x) * (0.7 + 0.28 * np.tanh((np.abs(x) - 0.7) / 0.28)), x); write(f'{OUT}/{name}.wav', np.concatenate([x[-64:], x, x[:64]]))
# Engine, thrust: the roar behind you with the throttle down.
roar = ring_noise(N, lambda f: band(f, 70, 1500, 1) * peak(f, 210, 1.2, 2.6) * peak(f, 780, 2.0, 1.8) * f ** -0.35, 5)
flut = np.clip(ring_noise(N, lambda f: band(f, 5, 40), 6), -2, 2)
crk = ring_noise(N, lambda f: band(f, 400, 5000), 7) * np.maximum(0, ring_noise(N, lambda f: band(f, 8, 60), 8)) ** 2
turbine = lambda a: tw + 0.7 * buzz / rms(buzz) * rms(tw) * 0.5 + a * air * rms(tw)
thrust = lambda flutter, crackle, hiss: tame(roar, hiss, 1100) * (1 + flutter * flut) + crackle * crk
# The first version was turbine(0.16) and thrust(0.22, 0.16, 0): Sojun liked it but heard a rasp, "like a radio not
# tuned in". classic is that engine with the hiss, flutter and crackle turned down; classic_soft goes a step further.
for name, a, flutter, crackle, hiss in (('classic', 0.07, 0.09, 0.04, -9), ('classic_soft', 0.03, 0.05, 0.015, -16)):
    as_loud(f'engine_{name}_turbine', turbine(a), turbine(0.16)); as_loud(f'engine_{name}_thrust', thrust(flutter, crackle, hiss), thrust(0.22, 0.16, 0))
# ----- Two smooth engines kept for later cars. Each is four loops: body, drive (comes in with the
# throttle), sing (comes in with speed) and air. The three tonal loops are built on one base note and the game
# bends them together, so they stay in tune with each other at every speed. Smooth on purpose: harmonics stop well
# below hiss, nothing flutters faster than a couple of times a second, and the noise in "air" is low and soft.
def engine(name, f0, body, drive, sing, air):
    def stack(part, seed):
        """{harmonic: level}: each is a main tone and two quiet ones a hair away, for a slow swell"""
        r = rng(seed); y = np.zeros(N); t = np.arange(N) / SR; c0 = round(f0 * N / SR)
        for k, a in part.items():
            for d, g in ((-1, .22), (0, 1.0), (1, .22)): y += a * g * np.sin(TAU * (c0 * k + d) * t * SR / N + r.random() * TAU)
        return y
    for i, (n, p) in enumerate((('body', body), ('drive', drive), ('sing', sing))): loop(f'engine_{name}_{n}', stack(p, 200 + i + int(f0)))
    lo, hi = air; loop(f'engine_{name}_air', ring_noise(N, lambda f: band(f, lo, hi, 3), 210 + int(f0)))
bump = lambda c, w, ks, f0: {k: float(np.exp(-((k * f0 - c) / w) ** 2) * k ** -.25) for k in ks}
# 1. Glide: light and electric, a clean rising note with octaves and fifths on top.
engine('glide', 55, {1: 1.0, 2: .85, 3: .30, 4: .42, 5: .10, 6: .14, 8: .07}, bump(330, 190, range(2, 13), 55) | {13: .05, 14: .06, 16: .05}, {4: 1.0, 6: .50, 8: .46, 12: .26, 16: .20, 20: .09, 24: .06}, (110, 520))
# 2. Deep: lower and rounder, a warm hollow hum like a big electric motor.
engine('deep', 42, {1: 1.0, 2: .55, 3: .75, 4: .20, 5: .36, 7: .16, 9: .07}, bump(240, 150, range(2, 13), 42) | {12: .10, 14: .08, 16: .06, 18: .04}, {3: 1.0, 5: .60, 7: .42, 9: .30, 11: .20, 13: .14, 15: .10, 19: .06, 23: .04}, (80, 380))
# Wind. The hiss on top is well down from the first version, because at speed it sounded like part of the engine.
gust = ring_noise(4 * SR, lambda f: band(f, .2, 1.6), 9)
w = ring_noise(4 * SR, lambda f: band(f, 240, 2600, 1) * f ** -0.6 * peak(f, 640, 1.5, 1.6), 10) * (1 + 0.22 * np.clip(gust, -2, 2))
w2 = ring_noise(4 * SR, lambda f: band(f, 2500, 9000, 1) * f ** -0.7, 11) * (1 + 0.35 * np.clip(np.roll(gust, SR), -2, 2))
as_loud('wind', tame(w, -7, 1500) + 0.12 * w2, w + 0.35 * w2); as_loud('wind_soft', tame(w, -12, 1300) + 0.04 * w2, w + 0.35 * w2)
# Sliding: air tearing under the pads, with a flutter and a hollow edge.
M = 2 * SR
fl = 0.62 + 0.38 * ring_lfo(M, 2 * 23) * (0.7 + 0.3 * ring_lfo(M, 3))
s = ring_noise(M, lambda f: band(f, 500, 4200, 2) * peak(f, 1250, 5, 3.5) * peak(f, 2650, 6, 2.6), 12) * fl
s2 = harm(172, M, lambda k, f: k ** -0.4 * np.exp(-((f - 1100) / 700) ** 2), 13, 0.8)
loop('slide', s + 0.34 * s2 / rms(s2) * (0.8 + 0.2 * ring_lfo(M, 2 * 23)) + 0.4 * ring_noise(M, lambda f: band(f, 90, 420), 14) * fl)
# Side jets: a thin steady hiss.
loop('jets', ring_noise(M, lambda f: band(f, 1800, 9500, 2) * peak(f, 3600, 2, 1.8) * f ** -0.4, 15) + 0.35 * ring_noise(M, lambda f: band(f, 300, 900), 16))
# Boost charging: a tight buzzing tone the game bends upward as the charge fills; level 2 is a brighter fifth.
def charge(f, extra, trem, seed):
    y = harm(f, M, lambda k, fr: k ** -0.8 * np.exp(-fr / 2400), seed, 0.6)
    for m, a in extra: y += a * harm(f * m, M, lambda k, fr: k ** -1.1 * np.exp(-fr / 3200), seed + 1, 0.4)
    y = y / rms(y) * (0.72 + 0.28 * np.sign(ring_lfo(M, 2 * trem)) * 0 + 0.28 * ring_lfo(M, 2 * trem))
    return y
loop('charge_1', charge(220, [(2, .5)], 11, 20))
loop('charge_2', charge(330, [(1.5, .6), (3, .5)], 17, 24) + 0.10 * ring_noise(M, lambda f: band(f, 4000, 11000), 26))
# Braking: air brakes, a hard rush with a low groan.
b = ring_noise(M, lambda f: band(f, 350, 3400, 1) * peak(f, 900, 4, 3.0) * f ** -0.3, 30) * (0.8 + 0.2 * ring_lfo(M, 2 * 31))
g = harm(92, M, lambda k, f: k ** -0.5 * np.exp(-((f - 420) / 330) ** 2), 31, 0.7)
loop('brake', b + 0.55 * g / rms(g))
# Scraping along a wall: gritty metal.
grit = np.maximum(0, ring_noise(M, lambda f: band(f, 30, 160), 32)) ** 1.5
met = sum(a * ring_noise(M, (lambda c, q: lambda f: 1 / (1 + (q * (f / c - c / f)) ** 2))(c, q), 33 + i) for i, (c, q, a) in enumerate(((610, 14, .9), (1370, 18, .8), (2230, 20, .7), (3480, 24, .5), (5120, 20, .3))))
loop('scrape', met * (0.35 + grit) + 0.5 * ring_noise(M, lambda f: band(f, 700, 6500, 1), 40) * (0.25 + grit) + 0.4 * ring_noise(M, lambda f: band(f, 60, 260), 41))
# Surfaces: water spray, sand hiss, rough ground.
def grains(n, count, seed, fr, dec, tone):
    r = rng(seed); y = np.zeros(n)
    for _ in range(count):
        L = int(r.uniform(*dec) * SR); t = np.arange(L) / SR; f = r.uniform(*fr); i = r.integers(n)
        g = np.exp(-t * 6 / (L / SR)) * (np.sin(TAU * f * t * (1 + 1.2 * t / (L / SR)) ) * tone + (1 - tone) * r.normal(size=L)) * r.uniform(.3, 1) ** 2
        g[:40] *= np.linspace(0, 1, 40); np.add.at(y, (i + np.arange(L)) % n, g)
    return y
spray = ring_noise(M, lambda f: band(f, 700, 7000, 1) * f ** -0.35, 42) * (1 + 0.3 * np.clip(ring_noise(M, lambda f: band(f, 4, 25), 43), -2, 2))
dr = grains(M, 420, 44, (500, 2600), (.012, .05), .85)
loop('water', spray + 0.75 * dr / rms(dr) + 0.5 * ring_noise(M, lambda f: band(f, 150, 600), 45))
sd = ring_filter(grains(M, 5200, 46, (2000, 6000), (.0015, .006), 0.0), lambda f: band(f, 1300, 7500))
loop('sand', sd / rms(sd) + 0.5 * ring_noise(M, lambda f: band(f, 250, 1200, 1), 47))
rg = ring_noise(M, lambda f: band(f, 40, 420, 1), 48) * (0.55 + np.maximum(0, ring_noise(M, lambda f: band(f, 9, 30), 49)))
loop('ground', rg / rms(rg) + 0.45 * sd / rms(sd))

# Icefall Pass. Smooth ice: hardly any hiss, mostly the ice itself ringing under the pads, slow and glassy.
Q = 4 * SR
def rings(n, fs, seed, q=60):
    """noise heard through a row of very narrow filters: long, wavering rings"""
    return sum(a * ring_noise(n, lambda f, c=c: 1 / (1 + (q * (f / c - c / f)) ** 2), seed + i) for i, (c, a) in enumerate(fs))
glassy = rings(Q, ((587, .8), (880, 1.0), (1318, .8), (1760, .55), (2349, .38), (3520, .18)), 300, 90)   # D, A and E, like every other pitched sound
skim = ring_noise(Q, lambda f: band(f, 900, 3000, 1) * f ** -.5, 310)
loop('ice', glassy / rms(glassy) + .30 * skim / rms(skim) + .45 * ring_noise(Q, lambda f: band(f, 90, 380), 311))
# Sideways on ice: a skate's edge carving. Fine grains pushed through a couple of moving resonances.
g1 = grains(M, 3000, 312, (1500, 3800), (.002, .010), .35); edge = ring_filter(g1, lambda f: band(f, 700, 4200) * peak(f, 1500, 5, 3.2) * peak(f, 2750, 7, 2.2))
cut_ = rings(M, ((740, .9), (1110, 1.0), (1650, .7), (2480, .4)), 314, 22) * (1 + .35 * np.clip(ring_noise(M, lambda f: band(f, 3, 14), 318), -2, 2))
loop('ice_slide', edge / rms(edge) + .75 * cut_ / rms(cut_) + .5 * ring_noise(M, lambda f: band(f, 110, 480), 319) * (1 + .3 * ring_lfo(M, 2 * 19)))
# The ice runs: a bobsled in its trough. A low hollow rumble with the bumps of the ice in it, and a tube's own notes.
bumps = 1 + .55 * np.clip(ring_noise(Q, lambda f: band(f, 7, 22), 320), -1.6, 2.4)
low = ring_noise(Q, lambda f: band(f, 48, 230, 2) * peak(f, 92, 2.5, 2.0), 321) * bumps
hollow = rings(Q, ((147, 1.0), (294, .9), (440, .7), (587, .45), (881, .25)), 322, 9)
chat = ring_filter(grains(Q, 900, 330, (300, 1100), (.006, .02), .5), lambda f: band(f, 200, 1500))
loop('tube', low / rms(low) + .62 * hollow / rms(hollow) + .28 * chat / rms(chat) * bumps + .10 * skim / rms(skim))
# Deep snow: soft and packed, with the crunch well down and nothing sharp on top.
soft = ring_noise(M, lambda f: band(f, 60, 520, 1), 331) * (.7 + .5 * np.maximum(0, ring_noise(M, lambda f: band(f, 6, 20), 332)))
crunch = ring_filter(grains(M, 1500, 333, (500, 1500), (.006, .022), .25), lambda f: band(f, 320, 1900))
loop('snow', soft / rms(soft) + .52 * crunch / rms(crunch) + .16 * ring_noise(M, lambda f: band(f, 1500, 4200, 1) * f ** -.5, 334))

# ===== one-shots =====
def noise(n, seed): return rng(seed).normal(size=n)
def ex(n, d): return np.exp(-np.arange(n) / SR / d)
def room(x, sec=0.5, wet=0.2, seed=90, hi=5000):
    n = int(sec * SR); ir = noise(n, seed) * ex(n, sec / 5); ir = lp(ir, hi); ir[:int(.008*SR)] = 0; ir /= np.sqrt((ir ** 2).sum())
    x = fade(x, 0, min(.06, len(x) / SR * .25)); y = np.concatenate([x, np.zeros(n)]); return y + wet * sg.fftconvolve(y, ir)[:len(y)]
# Kick into a slide: a puff of air and a soft thump.
n = int(.32 * SR); t = np.arange(n) / SR
puff = bp(noise(n, 60), 700 + 2600 * np.exp(-t / .05), 1.4) * (1 - np.exp(-t / .004)) * np.exp(-t / .07)
th = np.sin(TAU * np.cumsum(70 + 130 * np.exp(-t / .03)) / SR) * np.exp(-t / .075)
shot('drift_in', puff * 1.3 + th * 0.8, -4)
n = int(.22 * SR); t = np.arange(n) / SR
shot('drift_swap', bp(noise(n, 61), 1200 + 2400 * (t / .1).clip(0, 1), 1.6) * np.sin(np.pi * (t / .2).clip(0, 1)) ** 2 + 0.35 * np.sin(TAU * np.cumsum(110 + 60 * np.exp(-t / .03)) / SR) * np.exp(-t / .05), -6)
# Charge levels: a bright two-note tick, then a higher three-note one. All pitched sounds use D, A and E
# only: every piece of music is centred on D or A, so they fit over all of them, major or minor.
def bell(f, n, d, idx=1.6, ratio=2.0): 
    t = np.arange(n) / SR; return np.sin(TAU * f * t + idx * np.exp(-t / (d * .35)) * np.sin(TAU * f * ratio * t)) * np.exp(-t / d) * (1 - np.exp(-t / .0015))
def seq(notes, step, d, tail=.35, **k):
    n = int((step * (len(notes) - 1) + tail + d * 2) * SR); y = np.zeros(n)
    for i, m in enumerate(notes): o = int(i * step * SR); y[o:] += bell(hz(m), n - o, d, **k)
    return y
shot('level_1', room(seq([note('D5'), note('A5')], .055, .11), .3, .12), -6)
shot('level_2', room(seq([note('A5'), note('D6'), note('A6')], .05, .16, idx=2.2), .4, .16), -5)
# Boosts: a punch, then a rush that tails off as the push runs out.
def boost(sec, lo, hi, bright, seed, notes):
    n = int((sec + .55) * SR); t = np.arange(n) / SR; e = (1 - np.exp(-t / .006)) * np.where(t < sec, 1 - .45 * t / sec, .55 * np.exp(-(t - sec) / .13))
    rush = bp(noise(n, seed), lo + (hi - lo) * np.exp(-t / (sec * .5)), .9) * 1.6 + 0.6 * hp(lp(noise(n, seed + 1), 9000), 2500) * np.exp(-t / (sec * .45)) * bright
    f = 90 + 190 * np.exp(-t / .05); punch = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / .13)
    glide = 2 ** (.35 * np.exp(-t / .12) * -1); tone = sum(saw(hz(m) * d * glide) for m in notes for d in (.996, 1.004)) / len(notes)
    tone = lp4(tone, 500 + bright * 3600 * np.exp(-t / (sec * .55)), 1.2)
    return np.tanh(1.1 * (rush * e * .55 + punch * .95 + tone * e * .30))
shot('boost_1', boost(.5, 420, 1900, .55, 62, [note('D3'), note('A3')]), -3, b=.15)
b2 = boost(1.1, 380, 3000, 1.0, 64, [note('D3'), note('A3'), note('D4')]); tb = np.arange(len(b2)) / SR
b2 += .35 * np.sin(TAU * np.cumsum(46 + 40 * np.exp(-tb / .1)) / SR) * np.exp(-tb / .35)
shot('boost_2', np.tanh(b2), -1.5, b=.2)
n = int(.3 * SR); t = np.arange(n) / SR
shot('charge_lost', lp(saw(hz(note('D5')) * 2 ** (-1.4 * t / .3)) , 2200 - 1600 * t / .3) * np.exp(-t / .1) + .4 * bp(noise(n, 66), 1500, 1) * np.exp(-t / .06), -9)
# Wall hits: body thump, crunch, and ringing panels.
def hit(sec, weight, seed, modes, crunch):
    n = int(sec * SR); t = np.arange(n) / SR; r = rng(seed)
    y = weight * np.sin(TAU * np.cumsum(48 + 120 * np.exp(-t / .025)) / SR) * np.exp(-t / .11)
    y += crunch * bp(noise(n, seed), 500 + 2300 * np.exp(-t / .03), .8) * np.exp(-t / .055) * 1.5
    for f, d, a in modes: y += a * np.sin(TAU * f * r.uniform(.97, 1.03) * t + r.random() * 6) * np.exp(-t / d)
    return room(np.tanh(1.3 * y), .45, .18, seed + 5)
pan = [(212, .10, .35), (431, .13, .30), (763, .09, .22), (1290, .07, .14), (1973, .05, .10), (2890, .03, .07)]
for i in (1, 2, 3): shot(f'wall_hard_{i}', hit(.6, 1.0, 70 + i, pan, .9), -1.5)
for i in (1, 2): shot(f'wall_soft_{i}', hit(.35, .55, 80 + i, [(f * 1.35, d * .6, a * .8) for f, d, a in pan], .45), -5)
# Landing: the pads catching the weight, a low cushion of air.
n = int(.6 * SR); t = np.arange(n) / SR
land = np.sin(TAU * np.cumsum(42 + 75 * np.exp(-t / .05)) / SR) * np.exp(-t / .14) * (1 - np.exp(-t / .003)) + .8 * bp(noise(n, 85), 260 + 900 * np.exp(-t / .06), .9) * (1 - np.exp(-t / .01)) * np.exp(-t / .12)
shot('land', land, -2)
# Into a puddle, and into the sea.
def splash(sec, lo, seed, body):
    n = int(sec * SR); t = np.arange(n) / SR; y = bp(noise(n, seed), lo + 2600 * np.exp(-t / (sec * .2)), .7) * (1 - np.exp(-t / .008)) * np.exp(-t / (sec * .23)) * 1.5
    d = grains(n, int(260 * sec), seed + 1, (500, 2400), (.01, .05), .9) * np.exp(-t / (sec * .3)); y += .5 * d / rms(d) * rms(y)
    return y + body * np.sin(TAU * np.cumsum(55 + 120 * np.exp(-t / .06)) / SR) * np.exp(-t / .16)
shot('splash', splash(.55, 900, 86, .2), -6, b=.08); shot('splash_big', room(splash(1.4, 500, 88, 1.0), .6, .2), -2, b=.2)
# Into deep snow: a heavy, soft whump and a spray falling back.
n = int(1.0 * SR); t = np.arange(n) / SR; fl_ = ring_filter(grains(n, 900, 340, (500, 1700), (.005, .02), .2), lambda f: band(f, 350, 2300))
whump = 1.1 * np.sin(TAU * np.cumsum(44 + 70 * np.exp(-t / .05)) / SR) * np.exp(-t / .13) + 1.0 * bp(noise(n, 341), 260 + 900 * np.exp(-t / .05), .7) * (1 - np.exp(-t / .006)) * np.exp(-t / .11) + .42 * fl_ / rms(fl_) * (1 - np.exp(-t / .05)) * np.exp(-t / .22) * .35
shot('snow_hit', whump, -3, b=.2)
# On to the lake: a frozen lake sings when something heavy hits it, a note that drops away very fast, high part first.
n = int(1.3 * SR); t = np.arange(n) / SR; y = np.zeros(n)
for d, g in ((0, 1.0), (.09, .45), (.21, .28), (.37, .16)):
    u = np.maximum(t - d, 0); f = 170 + 2900 * np.exp(-u / .028) + 420 * np.exp(-u / .16); y += g * (t > d) * np.sin(TAU * np.cumsum(f * (t > d)) / SR) * np.exp(-u / .15) * (1 - np.exp(-u / .001))
y += .35 * sum(np.sin(TAU * hz(note(m)) * t) * np.exp(-t / .3) * a for m, a in (('D5', 1), ('A5', .6), ('E6', .35)))
shot('ice_sing', room(lp(y, 6500), .9, .45, hi=4200), -6, b=.25)
# Back on the track: a quick upward shimmer.
n = int(.7 * SR); t = np.arange(n) / SR
sh = sum(np.sin(TAU * np.cumsum(hz(m) * 2 ** (-1.0 * np.exp(-t / .09))) / SR) / (i + 1) ** .5 for i, m in enumerate((62, 69, 74, 76, 81))) * (1 - np.exp(-t / .05)) * np.exp(-t / .17)
shot('put_back', room(sh * .5 + .5 * bp(noise(n, 91), 600 + 5000 * (t / .3).clip(0, 1), 2) * np.sin(np.pi * (t / .4).clip(0, 1)) ** 2, .5, .25), -7, b=.1)
# Start lights, GO, wrong way.
def beep(notes, sec, d):
    n = int((sec + .25) * SR); t = np.arange(n) / SR; e = adsr(n, .003, .4, .7, d, sec)
    return room(lp(sum(pulse(hz(m), n, .5) + .8 * np.sin(TAU * hz(m) * t) for m in notes) * e, 3800), .35, .12)
shot('count', beep([note('D4'), note('D5')], .16, .04), -7); shot('go', beep([note('D5'), note('A5'), note('E5'), note('D4')], .5, .12), -5, b=.08)
ww = np.concatenate([fade(beep([note('Eb5'), note('A4')], .11, .02)[:int(.17 * SR)], 0, .03), beep([note('Eb5'), note('A4')], .11, .02)[:int(.3 * SR)]]); shot('wrong_way', ww, -8)
# Lap done, and a new best lap (the game's own six-note theme, see music.py).
shot('lap', room(seq([note('A4'), note('D5')], .11, .3, tail=.6, idx=1.2), .5, .22), -7, b=.1)
def fan(ns):
    n = int(2.0 * SR); y = np.zeros(n)
    for s, L, ch in ns:
        o = int(s * SR); m = n - o; e = adsr(m, .004, .25, .55, .16, L); t = np.arange(m) / SR
        y[o:] += sum(lp(saw(hz(note(c)) * d, m), 900 + 3800 * np.exp(-t / .2)) for c in ch for d in (.997, 1.003)) * e / len(ch) ** .6
        y[o:] += .5 * bell(hz(note(ch[0]) + 12), m, .3)
    return y
shot('best_lap', room(fan([(0, .16, ['A4', 'D4']), (.18, .16, ['D5', 'A4']), (.36, .12, ['E5', 'A4']), (.50, .14, ['A5', 'D5']), (.66, .7, ['D6', 'A5', 'D5', 'D4'])]), .7, .25), -4, b=.3)
# Menu: move, pick, back.
n = int(.06 * SR); shot('ui_move', bell(hz(note('A5')), n, .014, .8), -14, b=.01)
shot('ui_pick', seq([note('D5'), note('A5')], .045, .06, tail=.12), -9); shot('ui_back', seq([note('A5'), note('D5')], .045, .05, tail=.12), -11)
