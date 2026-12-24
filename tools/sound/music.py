"""The five pieces of music. python3 music.py outdir [name...]
Everything wraps round: a note or echo that runs past the last bar lands on the first, so each piece loops with no seam.
They share one six-note tune (long, long, short, long, long, short) and all sit on D, so the chimes in sfx.py fit over any of them."""
import sys, os, functools, subprocess
from dsp import *

class Song:
    def __init__(s, bpm, bars, seed=1):
        s.bpm, s.bars = bpm, bars; s.b16 = 60 / bpm / 4; s.n = int(round(bars * 16 * s.b16 * SR)); s.tr = {}; s.r = rng(seed); s.kicks = []; s.mel = []; s.ch = {}
    def track(s, name): return s.tr.setdefault(name, np.zeros((2, s.n)))
    def at(s, bar, six): return int(round((bar * 16 + six) * s.b16 * SR))
    def add(s, name, bar, six, x, gain=1.0, pan=0.0):
        """pan -1 left .. 1 right"""
        t = s.track(name); x = np.atleast_2d(x); i = s.at(bar, six) % s.n; m = x.shape[1]
        if m > s.n: x = x[:, :s.n]; m = s.n
        g = (np.cos((pan + 1) * np.pi / 4) * 1.414 * gain, np.sin((pan + 1) * np.pi / 4) * 1.414 * gain); k = min(m, s.n - i)
        for c in (0, 1):
            src = x[c % x.shape[0]]; t[c, i:i + k] += src[:k] * g[c]
            if k < m: t[c, :m - k] += src[k:] * g[c]
    def duck(s, name, depth, sec):
        """dip a track under every kick"""
        e = np.ones(s.n); L = int(sec * SR); d = 1 - depth * (1 - np.sin(np.pi / 2 * np.arange(L) / L)) * np.minimum(1, np.arange(L) / 90)
        for i in s.kicks:
            j = (i + np.arange(L)) % s.n; e[j] = np.minimum(e[j], d)
        s.tr[name] *= e
    def auto(s, points):
        """(bar, value) points joined by straight lines, over the whole piece"""
        return np.interp(np.arange(s.n) / (16 * s.b16 * SR), [p[0] for p in points], [p[1] for p in points])
    def echo(s, name, six, fb, wet, hi=3500, lo=300):
        x = s.tr[name]; y = np.zeros_like(x); w = ring_filter(x, lambda f: band(f, lo, hi)); step = int(six * s.b16 * SR)
        for k in range(1, 8):
            w2 = np.roll(w, k * step, 1) * fb ** (k - 1)
            y += w2 if k % 2 else w2[::-1]
        s.tr[name] = x + wet * y
    def reverb(s, sends, sec, hi=6000, seed=5):
        """sends: {track: amount}. Returns the wet sound."""
        x = sum(s.tr[k] * a for k, a in sends.items() if k in s.tr); n = int(sec * 1.3 * SR); out = np.zeros((2, s.n))
        for c in (0, 1):
            ir = rng(seed + c).normal(size=n) * np.exp(-np.arange(n) / SR * 6.9 / sec); ir = lp(ir, np.linspace(hi, hi * .25, n)); ir[:int(.018 * SR)] = 0
            ir = hp(ir, 220); ir /= np.sqrt((ir ** 2).sum()); out[c] = ring_conv(x[c] * .8 + x[1 - c] * .2, ir)
        s.tr['reverb'] = s.tr.get('reverb', 0) + out

# ---------------------------------------------------------------- instruments (cached: same note, same sound)
C = functools.lru_cache(None)
def T(n): return np.arange(n) / SR
def ln(sec): return int(sec * SR)
@C
def kick(kind='house'):
    n = ln(.34); t = T(n); lo, hi, d, c = dict(house=(48, 150, .13, .35), dnb=(52, 190, .09, .55), soft=(46, 90, .15, .1))[kind]
    y = np.sin(TAU * np.cumsum(lo + hi * np.exp(-t / .022) + 60 * np.exp(-t / .07)) / SR) * np.exp(-t / d) + c * lp(rng(1).normal(size=n), 5000) * np.exp(-t / .004)
    return fade(np.tanh(1.7 * y) * .8, .0005, .05)
@C
def snare(kind='dnb', v=0):
    n = ln(.32); t = T(n); r = rng(10 + v); f = dict(dnb=205, soft=180)[kind]; nd = dict(dnb=.075, soft=.06)[kind]
    y = .75 * np.sin(TAU * np.cumsum(f + 120 * np.exp(-t / .012)) / SR) * np.exp(-t / .055) + .3 * np.sin(TAU * f * 1.62 * t) * np.exp(-t / .035)
    y += .75 * hp(lp(r.normal(size=n), 10500), 1500) * np.exp(-t / nd); return fade(np.tanh(1.5 * y) * .62, .0005, .06)
@C
def clap(v=0):
    n = ln(.3); t = T(n); x = bp(rng(20 + v).normal(size=n), 1500, .8) + .5 * hp(rng(30 + v).normal(size=n), 3500); e = np.zeros(n)
    for o in (0, .009, .019, .028): e = np.maximum(e, np.where(t >= o, np.exp(-(t - o) / (.006 if o < .028 else .07)), 0))
    return fade(x * e * .55, .0005, .05)
@C
def hat(open_=False, v=0):
    n = ln(.28 if open_ else .07); t = T(n); m = sum(np.sign(np.sin(TAU * f * t + i)) for i, f in enumerate((3170, 4310, 5423, 6791, 8017, 9241))) / 6
    x = hp(m * .5 + rng(40 + v).normal(size=n) * .5, 7500); return fade(x * np.exp(-t / (.085 if open_ else .018)) * .5, .0005, .01)
@C
def shaker(v=0):
    n = ln(.09); t = T(n); return fade(bp(rng(50 + v).normal(size=n), 6200, .9) * np.sin(np.pi * np.minimum(1, t / .075)) ** 1.5 * .5, .001, .01)
@C
def ride(v=0):
    n = ln(.7); t = T(n); m = sum(np.sin(TAU * f * t + i) * a for i, (f, a) in enumerate(((3120, .5), (4177, .5), (5380, .6), (6811, .5), (8543, .4), (10260, .3))))
    return fade((m * .12 + hp(rng(60 + v).normal(size=n), 8000) * .22 * np.exp(-t / .08)) * np.exp(-t / .22), .0005, .1)
@C
def crash():
    n = ln(2.4); t = T(n); L = [hp(lp(rng(70 + c).normal(size=n), 13000), 2600) * np.exp(-t / .55) * .4 for c in (0, 1)]; return fade(np.array(L), .001, .5)
@C
def bongo(f, v=0):
    n = ln(.22); t = T(n); return fade(np.sin(TAU * np.cumsum(f * (1 + .25 * np.exp(-t / .012))) / SR) * np.exp(-t / .055) + .12 * bp(rng(v).normal(size=n), 2500, 1) * np.exp(-t / .008), .0008, .03)
def riser(sec, seed=3):
    n = ln(sec); t = T(n) / sec; return np.array([bp(rng(seed + c).normal(size=n), 300 * 2 ** (4.6 * t), 1.1) * t ** 2 * .5 for c in (0, 1)])
@C
def pad(m, sec, cut=1600, att=.35, bright=0.0):
    n = ln(sec + .9); e = adsr(n, att, .8, .85, .28, sec); f = hz(m); out = []
    for c in (0, 1):
        r = rng(m * 7 + c); y = sum(saw(f * 2 ** (d / 1200) * (1 + .0009 * np.sin(TAU * (.31 + .1 * k) * T(n) + r.random() * 6)), n, r.random()) for k, d in enumerate((-9, -3, 4, 10)))
        out.append(lp(y, cut * (1 + bright * T(n) / sec), .7) * e)
    return fade(np.array(out) * .16, .002, .05)
@C
def ep(m, sec, vel=1.0):
    """electric piano"""
    n = ln(sec + .35); t = T(n); f = hz(m); e = adsr(n, .002, 1.1, .12, .07, sec)
    y = np.sin(TAU * f * t + (1.1 * vel * np.exp(-t / .35) + .15) * np.sin(TAU * f * t)) + .22 * vel * np.sin(TAU * f * 14 * t + 0) * np.exp(-t / .05) * (f * 14 < 15000)
    y += .35 * np.sin(TAU * f * 1.0015 * 2 * t) * np.exp(-t / .3); return fade(y * e * .4, .001, .03)
@C
def steel(m, sec=.6):
    """steel-pan mallet"""
    n = ln(sec); t = T(n); f = hz(m) * (1 + .006 * np.exp(-t / .03)); p = TAU * np.cumsum(f) / SR
    y = np.sin(p) * np.exp(-t / .22) + .55 * np.sin(2 * p + .4 * np.sin(TAU * 6 * t)) * np.exp(-t / .13) + .28 * np.sin(3.01 * p) * np.exp(-t / .07) + .12 * np.sin(5.4 * p) * np.exp(-t / .025)
    return fade(y * .45 * (1 - np.exp(-t / .0012)), 0, .05)
@C
def pluck(m, sec=.25, cut=3200, dec=.08, w=.35):
    n = ln(sec + .12); t = T(n); f = hz(m); y = pulse(f * 1.002, n, w) * .6 + saw(f * .998, n, .3) * .7
    return fade(lp4(y, 250 + cut * np.exp(-t / dec), 1.3) * adsr(n, .002, .25, .25, .04, sec) * .42, 0, .02)
@C
def lead(m, sec, cut=3400, prev=None, vib=.006):
    """singing lead: slides in from the note before, vibrato after a moment"""
    n = ln(sec + .28); t = T(n); f = hz(m) * np.ones(n)
    if prev is not None: f = f * 2 ** ((prev - m) / 12 * np.exp(-t / .018))
    f = f * (1 + vib * np.sin(TAU * 5.4 * t) * np.clip((t - .22) / .25, 0, 1)); e = adsr(n, .012, .5, .75, .07, sec); out = []
    for c in (0, 1):
        y = saw(f * (1.0035 if c else .9965), n, .1 + .3 * c) * .7 + pulse(f, n, .32 + .08 * np.sin(TAU * .7 * t), .5) * .45 + .4 * np.sin(TAU * np.cumsum(f) / SR)
        out.append(lp(y, cut * (.55 + .45 * np.exp(-t / .3)) , .8) * e)
    return fade(np.array(out) * .33, 0, .04)
@C
def bell_(m, sec=1.6):
    n = ln(sec); t = T(n); f = hz(m); return fade((np.sin(TAU * f * t + 1.3 * np.exp(-t / .25) * np.sin(TAU * f * 3.5 * t)) + .4 * np.sin(TAU * f * 2.003 * t) * np.exp(-t / .3)) * np.exp(-t / .45) * (1 - np.exp(-t / .002)) * .4, 0, .2)
@C
def bass(m, sec, cut=900, q=1.4, env=.10, drive=1.4):
    n = ln(sec + .06); t = T(n); f = hz(m); y = saw(f, n, .2) * .6 + pulse(f, n, .45) * .4
    y = lp4(y, 130 + cut * np.exp(-t / env), q) + .75 * np.sin(TAU * f * t); return fade(np.tanh(drive * y * adsr(n, .003, .4, .7, .02, sec)) * .62, 0, .015)
def reese(m, sec, cuts, seed=0):
    """growling detuned bass; cuts = (start, end) of the filter over the note"""
    n = ln(sec + .05); t = T(n); f = hz(m); e = adsr(n, .006, 9, 1, .02, sec); c0, c1 = cuts; cut = c0 * (c1 / c0) ** np.clip(t / sec, 0, 1); sub = np.sin(TAU * f * t) * .85; out = []
    for c in (0, 1):
        y = sum(saw(f * 2 ** (d / 1200), n, p) for d, p in ((-14 - 3 * c, .1 + c * .4), (0, .5), (13 + 4 * c, .8 - c * .3))) * .33
        out.append(np.tanh(1.8 * lp4(y, cut, 1.5)) * .7 + sub)
    return fade(np.array(out) * e * .55, 0, .012)
@C
def acid(m, sec, cut, accent):
    n = ln(sec + .03); t = T(n); y = saw(hz(m), n, .3); return fade(np.tanh(2.0 * lp4(y, 160 + cut * np.exp(-t / (.07 + .05 * accent)), 3.2 + accent) * adsr(n, .002, .3, .5, .012, sec)) * (.42 + .14 * accent), 0, .01)
@C
def stab(ms, sec, cut=3600):
    n = ln(sec + .15); t = T(n); out = []
    for c in (0, 1): out.append(lp(sum(saw(hz(m) * 2 ** (d / 1200), n, (i * .37 + c * .5 + k * .21) % 1) for i, m in enumerate(ms) for k, d in enumerate((-8 - 2 * c, 7 + 2 * c))), 400 + cut * np.exp(-t / .11), 1.0) * adsr(n, .003, .2, .35, .05, sec) / len(ms) ** .7)
    return fade(np.array(out) * .3, 0, .03)
@C
def mute(m, seed=0):
    """muted funk guitar string"""
    n = ln(.14); p = int(SR / hz(m)); buf = lp(rng(seed + m).uniform(-1, 1, p), 5000); y = np.empty(n)
    for i in range(n): y[i] = buf[i % p]; buf[i % p] = .5 * .972 * (buf[i % p] + buf[(i + 1) % p])
    return fade(hp(y, 250) * np.exp(-T(n) / .045) * .8, .0005, .02)

def N(x): return note(x) if isinstance(x, str) else x
def chord(s): return tuple(note(x) for x in s.split())
def tune(song, tr, inst, bar, line, gain=1.0, pan=0.0, scale=1.0, legato=.92, up=0, slide=False, **k):
    """line: 'F#5:6 D5:6 E5:4 -:16' = note:length in 16ths, - is a rest"""
    pos = 0.0; prev = None
    for w in line.split():
        m, L = w.split(':'); L = float(L) * scale
        if m != '-':
            m = note(m) + up; sec = L * song.b16 * legato; song.mel.append((tr, bar + pos / 16, L, m))
            song.add(tr, bar, pos, inst(m, round(sec, 4), prev=prev, **k) if slide else inst(m, round(sec, 4), **k), gain, pan); prev = m if L <= 8 * scale else None
        else: prev = None
        pos += L
    return pos

def shelf(g): return lambda f: 1 + (db(g) - 1) * (f / 1800) ** 2 / (1 + (f / 1800) ** 2)
def finish(song, gains, out, name, tilt=None, lufs=-15.0, q=5):
    mix = sum(song.tr[k] * db(g) for k, g in gains.items() if k in song.tr)
    missing = set(song.tr) - set(gains); assert not missing, missing
    shape = lambda f: 1 / np.sqrt(1 + (28 / f) ** 6) * (tilt(f) if tilt else 1); mix = ring_filter(mix, shape)
    if os.environ.get('REPORT'): report(song, gains, mix)
    # keep the low end in the middle
    mid, side = mix.sum(0) / 2, (mix[0] - mix[1]) / 2; side = ring_filter(side, lambda f: 1 / np.sqrt(1 + (130 / f) ** 4)); mix = np.array([mid + side, mid - side])
    mix /= np.sqrt(np.mean(mix ** 2)) / db(-16)
    # gentle bus compression, run twice round so its state at the end matches the start
    env = comp(np.abs(np.tile(mix, 2)).max(0), db(-15), 2.0, .012, .16)[song.n:]; mix = mix * env
    for _ in range(4):
        y = mix * limiter(np.abs(np.tile(mix, 2)).max(0), db(-1.6))[song.n:]; write('/tmp/_%s.wav' % name, np.clip(y, -1, 1)); l = loud('/tmp/_%s.wav' % name); mix = mix * db(lufs - l)
        if abs(lufs - l) < .15: break
    write(f'{out}/{name}.wav', np.clip(y, -1, 1))
    subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', f'{out}/{name}.wav', '-c:a', 'libvorbis', '-q:a', str(q), '-map_metadata', '-1', f'{out}/{name}.ogg'], check=True); print(name, '%.1f s' % (song.n / SR), 'LUFS %.1f' % l, 'min gain %.1f dB' % (20 * np.log10(env.min())))
def report(song, gains, mix):
    f = np.fft.rfftfreq(song.n, 1 / SR); kw = lambda f: (f / 60) ** 2 / (1 + (f / 60) ** 2) * (1 + .58 * (f / 1500) ** 2 / (1 + (f / 1500) ** 2))
    L = lambda x: 10 * np.log10(np.mean(ring_filter(x, kw) ** 2) + 1e-12); ref = L(mix); print('level of each part against the mix (heard loudness), and against 16-second sections:')
    sec = int(8 * 16 * song.b16 * SR)
    for k, g in gains.items():
        if k in song.tr:
            y = ring_filter(song.tr[k] * db(g), kw); print('  %-8s %6.1f  ' % (k, L(song.tr[k] * db(g)) - ref), ' '.join('%5.0f' % (10 * np.log10(np.mean(y[:, i:i + sec] ** 2) + 1e-12) - ref) for i in range(0, song.n - 9, sec)))
    P = np.abs(np.fft.rfft(mix.mean(0))) ** 2; print('octave bands:', ' '.join('%d:%.0f' % (c, 10 * np.log10(P[(f > c / 1.414) & (f < c * 1.414)].sum() / P.sum())) for c in (31, 63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000)))
    for tr, b, L_, m in song.mel:   # long tune notes a semitone above a chord note, the one clash that sounds wrong
        c = song.ch.get(int(b)) or song.ch.get(int(b) - 1)
        if L_ >= 4 and any((m - x) % 12 == 1 for x in c): print('  clash?', tr, 'bar %.2f' % b, 'note', m, 'len', L_, 'chord', c)
@nb.njit(cache=True)
def comp(a, th, ratio, at, rel):
    e = 0.0; g = np.empty(len(a)); ka = np.exp(-1 / (at * 44100)); kr = np.exp(-1 / (rel * 44100))
    for i in range(len(a)):
        k = ka if a[i] > e else kr; e = a[i] + k * (e - a[i]); g[i] = (max(e, th) / th) ** (1 / ratio - 1)
    return g
@nb.njit(cache=True)
def limiter(a, ceil, look=132):
    n = len(a); g = np.ones(n); cur = 1.0; kr = np.exp(-1 / (.09 * 44100)); need = np.minimum(1.0, ceil / np.maximum(a, 1e-9)); lo = np.empty(n)
    for i in range(n): lo[i] = need[i:min(n, i + look)].min()
    for i in range(n):
        cur = lo[i] if lo[i] < cur else lo[i] + kr * (cur - lo[i]); g[i] = cur
    s = np.empty(n); acc = 0.0
    for i in range(n):
        acc += g[i] - (g[i - look] if i >= look else 0); s[i] = min(acc / min(i + 1, look), need[i])
    return s
def loud(f):
    import re; e = subprocess.run(['ffmpeg', '-hide_banner', '-i', f, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr; return float(re.search(r'I:\s+(-?[\d.]+)', e[e.rindex('Summary'):]).group(1))

# ================================================================ RIVIERA KEYS: sunny, quick, four to the floor. D major, 132.
def riviera(out):
    s = Song(132, 64, 7); M = {}
    # bars: 0-7 intro, 8-23 verse, 24-39 chorus, 40-47 bridge, 48-63 chorus again, bigger
    V = [('D2', 'F#3 A3 C#4 E4'), ('B1', 'F#3 A3 B3 D4'), ('G1', 'F#3 G3 B3 D4'), ('A1', 'E3 G3 B3 D4')]
    H = [('G1', 'F#3 B3 D4 F#4'), ('A1', 'E3 A3 C#4 E4'), ('F#1', 'E3 A3 C#4 E4'), ('B1', 'F#3 A3 D4 F#4'), ('G1', 'G3 B3 D4 F#4'), ('A1', 'E3 A3 C#4 E4'), ('D2', 'F#3 A3 D4 E4'), ('D2', 'F#3 A3 C4 E4')]
    B = [('A#1', 'F3 A3 A#3 D4'), ('A#1', 'F3 A3 A#3 D4'), ('C2', 'E3 G3 A3 D4'), ('C2', 'E3 G3 A3 D4'), ('A#1', 'F3 A3 A#3 D4'), ('C2', 'E3 G3 A3 D4'), ('A1', 'E3 G3 A3 D4'), ('A1', 'E3 G3 A3 C#4')]
    ch = V * 6 + H * 2 + B + H * 2
    for b, (root, c) in enumerate(ch):
        c = chord(c); rt = note(root); s.ch[b] = c + (rt,); nx = note(ch[(b + 1) % 64][0]); br = 40 <= b < 48; big = b >= 48; cho = 24 <= b < 40 or big
        # electric piano on a 3-3-4-3-3 lilt
        for i, (p, L) in enumerate(((0, 2.6), (3, 1.6), (6, 2.6), (10, 1.6), (13, 2.2))):
            if br and p: continue
            for k, m in enumerate(c): s.add('ep', b, p + (.12 if p % 4 else 0), ep(m, round((14 if br else L) * s.b16, 4), .7 if i % 2 else 1.0), .8 if i % 2 else 1.0, (-.35, -.1, .15, .4)[k])
        # muted guitar scratch
        if b >= 4 and not br:
            for p, k in ((2, 2), (4, 3), (5, 3), (7, 2), (9, 3), (11, 2), (12, 3), (15, 3)): s.add('gtr', b, p + .1, mute(c[k] + 12, p % 3), .8 if p % 4 else .55, .55)
        # bass
        if b >= 2:
            if br: s.add('bass', b, 0, bass(rt, round(13 * s.b16, 4), 420, 1.0, .5), .95)
            else:
                walk = nx - 1 if nx > rt else nx + 2
                for p, m, L, g in ((0, rt, 2.4, 1), (3, rt, 1.3, .85), (6, rt + 12, 1.5, .9), (8, rt, 1.6, .95), (10, rt + 7, 1.6, .85), (12, rt + 12, 1.0, .8), (14, rt + 12 if b % 2 == 0 else walk, 1.6, .9)): s.add('bass', b, p, bass(m if m > 26 else m + 12, round(L * s.b16, 4), 1000), g)
        # pads and brass in the choruses
        if cho or br:
            for k, m in enumerate(c): s.add('pad', b, 0, pad(m + 12, round(15.6 * s.b16, 4), 1500 if cho else 1000, .12 if cho else .4), .8)
        if cho and b % 2 == 1:
            for p in ((10, 13) if b % 4 == 1 else (3, 6, 10, 12, 14)): s.add('brass', b, p, stab(tuple(m + 12 for m in c[1:]), round(1.3 * s.b16, 4), 3200), .8 if big else .6)
        # drums
        if b >= 2 and not br:
            for p in (0, 4, 8, 12): s.add('kick', b, p, kick('house')); s.kicks.append(s.at(b, p))
        if br and b % 2 == 0: s.add('kick', b, 0, kick('house'), .9); s.kicks.append(s.at(b, 0))
        if b >= 4 and not br:
            for p in (4, 12): s.add('clap', b, p, clap(b % 3), 1, .05)
        for p in range(16):
            if not (br and b < 44): s.add('hats', b, p + (.16 if p % 2 else 0), shaker(p % 4), (.9, .45, .7, .5)[p % 4], -.3)
            if p % 4 == 2 and b >= 4 and not br: s.add('hats', b, p, hat(True, b % 2), .62, .2)
            if cho and p % 4 != 2: s.add('hats', b, p + (.16 if p % 2 else 0), hat(False, p % 4), .42, .25)
        for p, f, g in ((3, 330, .8), (6, 330, .6), (7, 247, .7), (11, 330, .8), (14, 196, .8)) if (b % 2 == 0) else ((2, 330, .6), (3, 247, .8), (6, 330, .7), (10, 330, .6), (11, 392, .7), (13, 247, .7), (14, 196, .8)): s.add('perc', b, p + (.12 if p % 2 else 0), bongo(f, p), g * (.6 if br else 1), -.5 if f > 300 else .45)
        if b in (7, 23, 39, 47, 63):
            for i, f in enumerate((262, 262, 220, 196, 196, 165)): s.add('perc', b, 10 + i, bongo(f, i), .9 + .06 * i, -.5 + .2 * i)
        if b in (8, 24, 48): s.add('crash', b, 0, crash(), .8)
    s.add('crash', 46, 0, riser(32 * s.b16), .8); s.add('crash', 22, 0, riser(32 * s.b16, 9), .55)
    # verse: steel-pan riff, answered an octave up the second time
    riff = ['F#5:3 A5:3 E5:2 D5:3 B4:3 D5:2', 'F#5:3 D5:3 B4:4 A4:2 B4:2 D5:2', 'B4:3 D5:3 F#5:2 G5:3 F#5:3 D5:2', 'E5:6 -:2 A4:2 B4:2 D5:2 E5:2']
    alt = ['F#5:3 A5:3 B5:2 A5:3 F#5:3 E5:2', 'D5:3 F#5:3 A5:4 F#5:2 E5:2 D5:2', 'B4:3 D5:3 G5:2 F#5:3 D5:3 B4:2', 'A4:4 -:4 E5:2 D5:2 E5:2 F#5:2']
    for rep in range(5):
        L = alt if rep in (2, 4) else riff; b0 = 4 + rep * 4
        for i in range(4): tune(s, 'steel', lambda m, sec: steel(m), b0 + i, L[i], .55 if rep == 0 else .9, .15)
        if rep == 4:
            for i in range(4): tune(s, 'steel', lambda m, sec: steel(m), b0 + i, riff[i], .4, -.35, up=12)
    # chorus: the tune
    A = ['F#5:6 D5:6 E5:4', 'E5:6 C#5:6 A4:4', 'C#5:2 E5:2 A5:6 F#5:4 E5:2', 'D5:8 -:4 F#5:2 A5:2', 'B5:6 A5:6 F#5:4', 'E5:6 F#5:2 E5:4 C#5:4', 'D5:12 -:4', '-:8 A4:2 B4:2 D5:2 E5:2']
    A2 = ['F#5:6 D5:6 E5:4', 'E5:6 C#5:6 A4:4', 'C#5:2 E5:2 A5:6 B5:4 A5:2', 'F#5:8 -:4 F#5:2 A5:2', 'B5:6 D6:6 B5:4', 'A5:6 F#5:2 E5:4 C#5:4', 'D5:14 -:2', '-:16']
    H2 = ['D5:6 B4:6 B4:4', 'C#5:6 A4:6 E4:4', 'A4:4 E5:6 C#5:6', 'B4:8 -:4 D5:2 F#5:2', 'F#5:6 F#5:6 D5:4', 'C#5:6 C#5:2 C#5:4 A4:4', 'A4:12 -:4', '-:16']
    for st in (24, 48):
        for i in range(8):
            tune(s, 'lead', lead, st + i, A[i], 1.0, slide=True); tune(s, 'lead', lead, st + 8 + i, A2[i], 1.0, slide=True)
            if st == 48:
                tune(s, 'harm', lead, st + i, H2[i], .8, -.3, slide=True, cut=2200); tune(s, 'steel', lambda m, sec: steel(m), st + 8 + i, A2[i], .55, .3, up=0)
                tune(s, 'harm', lead, st + 8 + i, H2[i], .8, .3, slide=True, cut=2200)
    # bridge: the tune's first bar in slow bells
    for b, l in ((40, 'F5:12 D5:12 C5:8'), (42, 'E5:12 D5:12 G4:8'), (44, 'F5:8 D5:8 E5:8 G5:8'), (46, 'E5:16 C#5:4 E5:4 G5:4 A5:4')): tune(s, 'steel', lambda m, sec: bell_(m, 1.4), b, l, .85, .1)
    s.echo('steel', 3, .42, .34); s.echo('lead', 6, .35, .22); s.echo('gtr', 3, .3, .2)
    for k, d, t in (('pad', .6, .3), ('ep', .32, .22), ('bass', .55, .16), ('brass', .3, .2), ('gtr', .3, .2)): s.duck(k, d, t)
    s.reverb(dict(ep=.25, pad=.4, steel=.45, lead=.35, harm=.4, brass=.4, clap=.3, perc=.25, gtr=.2, crash=.3), 1.5)
    finish(s, dict(kick=-3.5, bass=-3.5, clap=-8, hats=-11, perc=-13, crash=-8, ep=-17, gtr=-6, pad=-15, brass=-4.5, steel=-9.5, lead=-8.5, harm=-13, reverb=-13.5), out, 'riviera_keys', shelf(4.5))

# ================================================================ MIDNIGHT SKYWAY: fast, dark, neon. D minor, 174.
def skyway(out):
    s = Song(174, 88, 11)
    P = [('D2', 'F3 A3 C4 D4'), ('A#1', 'F3 A3 A#3 D4'), ('F1', 'F3 G3 A3 C4'), ('C2', 'E3 G3 C4 D4')]; Q = [('G1', 'F3 A#3 D4 F4'), ('A#1', 'F3 A3 D4 F4'), ('C2', 'E3 G3 C4 E4'), ('A1', 'E3 G3 C#4 E4')]
    cyc = [P, P, P, P, P, Q, P, P, Q, P, P]  # 8 bars each: intro, build, drop x3, break x2, drop x3, outro
    for b in range(88):
        cy = b // 8; root, c = cyc[cy][b % 8 // 2]; c = chord(c); rt = note(root); s.ch[b] = c + (rt,); second = b % 2; drop = 2 <= cy <= 4 or 7 <= cy <= 9; brk = cy in (5, 6); r = s.r
        if not second:
            for k, m in enumerate(c): s.add('pad', b, 0, pad(m + (12 if k < 2 else 0), round(31 * s.b16, 4), 900 if drop else 1500, .25, .8), 1.0, 0)
        # arpeggio
        if cy != 5:
            up = [c[0] + 12, c[1] + 12, c[2] + 12, c[3] + 12, c[1] + 24, c[3] + 12, c[2] + 12, c[1] + 12]; ph = (0, 3, 6, 1, 4, 7, 2, 5) if cy in (4, 9) else range(8)
            for p in range(16):
                m = up[list(ph)[p % 8]]; op = dict([(0, .35), (1, .7), (10, .5)]).get(cy, .8 if cy != 6 else .3 + .5 * (b % 8) / 8)
                s.add('arp', b, p, pluck(m, .09, int(700 + 3200 * op), .05, .3), (1, .6, .8, .65)[p % 4] * (.55 + .45 * op), (-.45, .45)[p % 2])
        # drums: two-step with ghost notes, half time in the break
        if drop or (cy == 1 and b % 8 >= 4):
            fill = b % 8 == 7
            for p, v in ((0, 1), (10, 1)) if not (fill and drop) else ((0, 1), (6, .8), (10, 1)): s.add('kick', b, p, kick('dnb'), v if drop else .6); s.kicks.append(s.at(b, p))
            for p in (4, 12): s.add('snare', b, p, snare('dnb', b % 3), 1 if drop else .55)
            for p, v in ((7, .22), (9, .16), (15, .2)) if b % 2 else ((7, .2), (14, .13)): s.add('snare', b, p + .1, snare('soft', p % 3), v if drop else v * .6, .1)
            if fill:
                for i, p in enumerate((13, 14, 14.5, 15, 15.5)): s.add('snare', b, p, snare('soft', i % 3), .35 + .1 * i)
        if cy >= 1 and not brk or cy == 6:
            for p in range(16):
                v = (.75, .3, 1.0, .38)[p % 4] * (1 if drop else .6)
                if p % 2 == 0 or drop: s.add('hats', b, p + (.1 if p % 2 else 0), hat(p in (6, 14) and drop, p % 4), v * (.55 if p in (6, 14) and drop else .7), .3 if p % 2 else .15)
        if cy >= 7 and drop:
            for p in (0, 2, 4, 6, 8, 10, 12, 14): s.add('hats', b, p, ride(p % 3), .55 if p % 4 else .8, -.3)
        if cy == 5 or cy == 6:
            s.add('kick', b, 0, kick('dnb'), .85); s.kicks.append(s.at(b, 0)); s.add('snare', b, 8, snare('dnb', 1), .6)
            if cy == 6 and b % 8 >= 4:
                step = 2 if b % 8 < 6 else 1
                for p in range(0, 16, step): s.add('snare', b, p, snare('soft', p % 3), .18 + .4 * ((b % 8 - 4) * 16 + p) / 64)
        # bass
        lo = rt if rt >= 29 else rt + 12
        if drop:
            pat = ((0, 5.5, 0, (260, 900)), (7, 2.5, 0, (1100, 400)), (10, 3.5, 0, (350, 1500)), (14, 1.7, 12, (1400, 700))) if not second else ((0, 3.5, 0, (300, 1300)), (4.5, 3, 0, (900, 300)), (8, 5.5, 0, (260, 1100)), (14, 1.7, -2 if lo > 31 else 7, (900, 500)))
            for i, (p, L, d, cu) in enumerate(pat): s.add('bass', b, p, reese(lo + d, L * s.b16, tuple(x * (1.25 if cy in (4, 9) else 1) for x in cu)), 1.0)
        elif not second and cy in (1, 5, 6, 10): s.add('bass', b, 0, reese(lo, 30 * s.b16, (180, 420 if cy != 6 else 700)), .7)
        if b in (16, 32, 56, 72): s.add('crash', b, 0, crash(), .9)
        if b == 40: s.add('crash', b, 0, crash(), .6)
    s.add('crash', 12, 0, riser(64 * s.b16), .9); s.add('crash', 50, 0, riser(96 * s.b16, 9), 1.0)
    # the tune, stretched over two bars a line
    A = ['F5:12 D5:12 E5:8', 'D5:12 A4:12 C5:8', 'C5:4 F5:4 A5:12 G5:8 F5:4', 'E5:16 -:4 D5:4 C5:4 E5:4']; A2 = ['F5:12 A5:12 G5:8', 'F5:12 D5:12 A4:8', 'C5:4 F5:4 A5:12 C6:8 A5:4', 'G5:16 E5:8 C5:8']
    B_ = ['D5:12 F5:12 A#5:8', 'A5:12 F5:12 D5:8', 'E5:4 G5:4 C6:12 A#5:8 G5:4', 'A5:16 G5:4 E5:4 C#5:8']
    for cy, L, g in ((3, A, 1), (4, A2, 1), (7, A, 1), (8, B_, 1), (9, A2, 1)):
        for i in range(4):
            tune(s, 'lead', lead, cy * 8 + i * 2, L[i], g, slide=True, cut=3000)
            if cy >= 8: tune(s, 'harm', lead, cy * 8 + i * 2, L[i], .8, slide=True, cut=1700, up=-12)
    for cy, L in ((5, B_), (6, A)):
        for i in range(4): tune(s, 'bell', lambda m, sec: bell_(m, 1.8), cy * 8 + i * 2, L[i], .9, .1)
    for i in range(4): tune(s, 'bell', lambda m, sec: bell_(m, 1.8), i * 2, ['F5:12 D5:12 E5:8', 'D5:12 A4:12 C5:8', 'A4:12 C5:12 F5:8', 'E5:24 -:8'][i], .6, -.1)
    s.echo('arp', 3, .5, .4); s.echo('lead', 6, .42, .3); s.echo('bell', 6, .5, .45)
    for k, d, t in (('pad', .55, .2), ('bass', .75, .11), ('arp', .35, .13), ('lead', .2, .1), ('harm', .2, .1)): s.duck(k, d, t)
    s.reverb(dict(pad=.5, arp=.35, lead=.4, harm=.4, bell=.7, snare=.16, crash=.4), 2.4, 5500)
    finish(s, dict(kick=-4, snare=-6, hats=-10.5, bass=-5.5, pad=-14, arp=-14, lead=-9.5, harm=-14, bell=-9, crash=-9, reverb=-15), out, 'midnight_skyway', shelf(4))

# ================================================================ PRACTICE (oval, figure 8, test space): bouncy electro. D dorian, 138.
def practice(out):
    s = Song(138, 48, 13); P = [('D2', 'F3 A3 C4 D4'), ('D2', 'F3 A3 C4 D4'), ('G1', 'F3 A3 B3 E4'), ('G1', 'F3 A3 B3 E4')]; Q = [('F1', 'F3 A3 C4 D4'), ('C2', 'E3 G3 B3 D4'), ('G1', 'F3 A3 B3 D4'), ('A1', 'E3 G3 B3 D4')]
    prog = P * 4 + Q * 2 + P * 2 + Q * 4; seq_ = [0, 0, 12, 0, 0, 10, 12, 0, 0, 12, 0, 7, 10, 0, 12, 15]; acc = (0, 6, 9, 12, 15)
    for b in range(48):
        root, c = prog[b]; c = chord(c); rt = note(root); s.ch[b] = c + (rt,); sec = b // 8  # 0 intro, 1 groove, 2 hook, 3 thin, 4-5 hook
        wob = .5 + .5 * np.sin(TAU * b / 8 - 1.2)
        for p in range(16):
            if p in (3, 8, 13) or (sec == 0 and b < 4 and p % 2): continue
            d = seq_[(p + (4 if b % 4 == 3 else 0)) % 16]; d = d if not (d in (10, 15) and root != 'D2') else 12; lo = rt if rt >= 29 else rt + 12
            s.add('bass', b, p, acid(lo + d, round(.8 * s.b16, 4), int(350 + (1100 if sec else 500) * wob) // 50 * 50, 1 if p in acc else 0), .95)
        for p in (0, 6, 10) if b % 2 == 0 else (0, 3, 10): s.add('kick', b, p, kick('house')); s.kicks.append(s.at(b, p))
        if b >= 2:
            for p in (4, 12): s.add('snare', b, p, snare('dnb', b % 3), .9); s.add('snare', b, p, clap(b % 3), .5)
            s.add('snare', b, 15 if b % 2 else 9, snare('soft', 1), .2)
        for p in range(16):
            if b >= 4: s.add('hats', b, p + (.14 if p % 2 else 0), hat(p == 14 or (p == 6 and b % 2 == 0), p % 4), (.8, .35, .9, .45)[p % 4], .2)
            if p % 2 == 0 and sec in (2, 4, 5): s.add('hats', b, p + 1.1, shaker(p % 4), .7, -.35)
        if sec >= 1:
            for p in ((3, 6, 11) if b % 2 == 0 else (3, 6, 10, 13)): s.add('stab', b, p, stab(tuple(m + 12 for m in c), round(1.1 * s.b16, 4), 2600 if sec != 3 else 1200), .9)
        if sec in (2, 3, 4, 5):
            for m in c: s.add('pad', b, 0, pad(m + 12, round(15.5 * s.b16, 4), 1100, .2), .8)
        if b in (8, 16, 32): s.add('crash', b, 0, crash(), .8)
        if b % 8 == 7:
            for i, p in enumerate((12, 13, 14, 15)): s.add('snare', b, p, snare('soft', i % 3), .4 + .12 * i)
    hook = ['A5:6 F5:6 G5:4', 'E5:6 D5:2 E5:4 G5:4', 'F5:6 D5:6 A4:4', 'B4:4 D5:4 E5:6 -:2']; hook2 = ['A5:6 C6:6 A5:4', 'G5:6 E5:2 D5:4 E5:4', 'F5:6 A5:6 F5:4', 'E5:12 -:4']
    for b0, L in ((16, hook), (20, hook2), (32, hook), (36, hook2), (40, hook), (44, hook2)):
        for i in range(4):
            tune(s, 'lead', lead, b0 + i, L[i], 1.0, slide=True, cut=2600)
            if b0 >= 40: tune(s, 'harm', lambda m, sec: pluck(m, .16, 3000, .07), b0 + i, L[i], .9, .3, up=12)
    for b0 in (8, 24):
        for i in range(0, 8, 2): tune(s, 'harm', lambda m, sec: pluck(m, .14, 3400, .06), b0 + i, ('D5:3 F5:3 A5:2 G5:3 F5:3 D5:2 -:16', 'E5:3 D5:3 B4:2 D5:3 E5:3 G5:2 -:16')[i // 2 % 2], .9, .2)
    s.echo('harm', 3, .5, .4); s.echo('lead', 6, .35, .22); s.echo('stab', 3, .35, .22)
    for k, d, t in (('pad', .5, .25), ('bass', .45, .12), ('stab', .25, .15)): s.duck(k, d, t)
    s.reverb(dict(stab=.35, pad=.4, lead=.35, harm=.5, snare=.15, crash=.35), 1.4)
    finish(s, dict(kick=-4, snare=-7, hats=-12.5, bass=-8, stab=-6.5, pad=-16, lead=-10, harm=-11.5, crash=-9, reverb=-14.5), out, 'practice', shelf(3.5))

# ================================================================ ICEFALL PASS: cold, wide and fast. B minor leaning on D, 150.
@C
def sleigh(v=0):
    """a shake of sleigh bells: a dozen tiny bells that don't quite hit together"""
    n = ln(.2); t = T(n); r = rng(120 + v); y = np.zeros(n)
    for _ in range(12): o = r.uniform(0, .022); u = np.maximum(t - o, 0); y += np.sin(TAU * r.uniform(4300, 9200) * u) * np.exp(-u / r.uniform(.02, .055)) * (t > o) * r.uniform(.4, 1)
    return fade(y * .11, .0008, .04)
@C
def glass(m, sec=.5, v=0):
    """struck ice: a clear note with a few high, uneven overtones, a little apart in each ear"""
    n = ln(sec); t = T(n); f = hz(m); out = []
    for d in (-1.5, 1.5):
        g = f * 2 ** (d / 1200); out.append(np.sin(TAU * g * t) * np.exp(-t / .20) + .34 * np.sin(TAU * g * 2.76 * t + v) * np.exp(-t / .07) * (g * 2.76 < 9000) + .13 * np.sin(TAU * g * 5.40 * t) * np.exp(-t / .03) * (g * 5.4 < 13000) + .25 * np.sin(TAU * g * .5 * t) * np.exp(-t / .12))
    return fade(np.array(out) * (1 - np.exp(-t / .0012)) * .42, 0, .06)
@C
def choir(m, sec, bright=1.0):
    """a far-off choir: detuned voices through the shape of an open "ah" """
    n = ln(sec + 1.0); t = T(n); f = hz(m); e = adsr(n, .45, .8, .9, .35, sec); out = []
    for c in (0, 1):
        r = rng(m * 11 + c); y = np.zeros(n)
        for d in (-13, -5, 3, 11): y += saw(f * 2 ** (d / 1200) * (1 + .0035 * np.sin(TAU * r.uniform(4.6, 5.6) * t + r.random() * 6) * np.clip(t / .7, 0, 1)), n, r.random())
        y = lp(y, 5200); out.append((1.0 * bp(y, 690, 4.5) + .62 * bp(y, 1120, 6) + .20 * bright * bp(y, 2650, 7) + .35 * lp(y, 380)) * e)
    return fade(np.array(out) * .30, .002, .05)
@C
def drum(f, v=0):
    """a big tom, for the fills"""
    n = ln(.7); t = T(n); y = np.sin(TAU * np.cumsum(f * (1 + .7 * np.exp(-t / .03))) / SR) * np.exp(-t / .16) + .22 * bp(rng(130 + v).normal(size=n), 900, .8) * np.exp(-t / .03)
    return fade(np.tanh(1.5 * y) * .6, .0006, .1)
@C
def wide(m, sec, cut=4200, prev=None):
    """the big lead: seven saws and an octave below, sliding in from the note before"""
    n = ln(sec + .3); t = T(n); f = hz(m) * np.ones(n)
    if prev is not None: f = f * 2 ** ((prev - m) / 12 * np.exp(-t / .014))
    f = f * (1 + .005 * np.sin(TAU * 5.2 * t) * np.clip((t - .25) / .25, 0, 1)); e = adsr(n, .008, .45, .78, .08, sec); out = []
    for c in (0, 1):
        y = sum(saw(f * 2 ** (d / 1200), n, (.13 * k + .47 * c) % 1) * g for k, (d, g) in enumerate(((-19, .5), (-11, .7), (-4, .8), (0, 1), (5, .8), (12, .7), (18, .5)))) / 2.6 + .5 * pulse(f * .5, n, .4)
        out.append(lp(y, cut * (.6 + .4 * np.exp(-t / .25)), .8) * e)
    return fade(np.array(out) * .33, 0, .04)

def icefall(out):
    s = Song(150, 64, 23)
    # bars: 0-7 intro, 8-23 verse, 24-39 chorus, 40-47 the frozen bit, 48-63 chorus again, bigger
    V = [('B1', 'F#3 B3 C#4 F#4'), ('B1', 'F#3 A3 D4 F#4'), ('G1', 'F#3 B3 D4 A4'), ('G1', 'G3 B3 D4 F#4'), ('D2', 'F#3 A3 E4 A4'), ('D2', 'F#3 A3 D4 F#4'), ('A1', 'E3 A3 B3 E4'), ('A1', 'E3 A3 C#4 E4')]
    H = [('B1', 'F#3 B3 D4 F#4'), ('G1', 'G3 B3 D4 A4'), ('D2', 'F#3 A3 D4 F#4'), ('A1', 'E3 A3 C#4 E4'), ('G1', 'G3 B3 D4 A4'), ('A1', 'E3 A3 C#4 E4'), ('F#1', 'F#3 A3 C#4 E4'), ('B1', 'F#3 B3 D4 F#4')]
    H2 = H[:4] + [('G1', 'G3 B3 D4 A4'), ('A1', 'E3 A3 C#4 E4'), ('E2', 'G3 B3 D4 E4'), ('B1', 'F#3 B3 D4 F#4')]
    B = [('C2', 'E3 G3 B3 F#4'), ('C2', 'E3 G3 B3 D4'), ('G1', 'F#3 B3 D4 F#4'), ('G1', 'G3 B3 D4 F#4'), ('E2', 'G3 B3 D4 E4'), ('E2', 'G3 B3 D4 E4'), ('A1', 'E3 A3 B3 E4'), ('A1', 'E3 A3 C#4 E4')]
    ch = V + V * 2 + H + H2 + B + H + H2; run = (0, 2, 1, 3, 4, 2, 5, 3, 6, 4, 5, 3, 7, 5, 6, 4)
    for b, (root, c) in enumerate(ch):
        c = chord(c); rt = note(root); s.ch[b] = c + (rt,); br = 40 <= b < 48; cho = 24 <= b < 40 or b >= 48; big = b >= 48; fill = b % 8 == 7; r = s.r
        for k, m in enumerate(c):
            s.add('pad', b, 0, pad(m + (12 if k < 2 else 0), round(15.8 * s.b16, 4), 1300 if cho else 900, .10 if cho else .35), .8)
            if (br or cho or b < 8) and (b < 8 or k > 0): s.add('choir', b, 0, choir(m + (12 if big and k == 3 else 0), round(15.6 * s.b16, 4)), .9 if br else .6, (-.4, -.15, .15, .4)[k])
        # ice arpeggio: runs up and tumbles back
        tones = sorted(set(m + 12 for m in c) | set(m + 24 for m in c))
        for p in range(16):
            if (b < 4 and p % 2) or (br and p % 4 == 3): continue
            m = tones[run[p] % len(tones)]; s.add('ice', b, p, glass(m, .42, p % 3), (1, .5, .72, .6)[p % 4] * (.62 if cho else 1) * (1 if b >= 4 else .7), (-.55, .2, .55, -.2)[p % 4])
        # bass: three quick notes between the kicks
        lo = rt if rt >= 29 else rt + 12
        if b >= 8 and not br:
            for p in range(16):
                if p % 4 == 0: continue
                up = 12 if (p in (7, 15) and b % 2) else (7 if p == 14 and b % 4 == 3 else 0); s.add('bass', b, p, bass(lo + up, round(.86 * s.b16, 4), 780 if cho else 520, 1.5, .05, 1.6), (0, .8, .9, 1.0)[p % 4])
        if (br or b < 8) and b % 2 == 0: s.add('sub', b, 0, reese(lo, 31 * s.b16, (170, 300 if b != 46 else 900)), .75)
        if cho: s.add('sub', b, 0, reese(lo, 15.6 * s.b16, (420, 700)), .8)
        if cho:
            for p in ((0, 3, 6, 10, 12) if b % 2 == 0 else (0, 3, 6, 9, 12, 14)): s.add('stab', b, p, stab(tuple(m + 12 for m in c), round(1.5 * s.b16, 4), 3400 if big else 2600), .75 if p else .9)
        # drums
        if b >= 4 and not br and not (fill and b in (23, 63)):
            for p in (0, 4, 8, 12): s.add('kick', b, p, kick('house')); s.kicks.append(s.at(b, p))
        if br and b < 46:
            s.add('kick', b, 0, kick('dnb'), .9); s.kicks.append(s.at(b, 0)); s.add('snare', b, 8, snare('dnb', 1), .7)
        if b >= 8 and not br:
            for p in (4, 12): s.add('clap', b, p, clap(b % 3), 1, .05); s.add('snare', b, p, snare('dnb', b % 3), .55 if cho else .35)
            if cho:
                for p, v in ((7, .25), (10, .2), (15, .28)) if b % 2 else ((3, .2), (9, .25), (14, .2)): s.add('snare', b, p, snare('soft', p % 3), v, .1)
        for p in range(0, 16, 2): s.add('sleigh', b, p, sleigh(p // 2 % 5), (1, .42, .7, .42)[p // 2 % 4] * (1 if b >= 8 else .7), .3)
        if b >= 8 and not br:
            for p in range(16):
                if p % 4 == 2: s.add('hats', b, p, hat(True, b % 2), .8, -.15)
                elif cho or b >= 16: s.add('hats', b, p, hat(False, p % 4), .5 if p % 2 == 0 else .32, -.25)
        if big:
            for p in range(0, 16, 4): s.add('hats', b, p, ride(p // 4 % 3), .55, -.35)
        if b in (7, 15, 23, 31, 39, 55, 63):
            for i, (p, f) in enumerate(((8, 150), (10, 150), (11, 118), (12, 118), (14, 92), (15, 92)) if b in (23, 39, 63) else ((12, 150), (13, 118), (14, 92))): s.add('toms', b, p, drum(f, i % 3), .85 + .05 * i, -.4 + .2 * i if i < 5 else .3)
        if b in (46, 47):
            for p in range(0, 16, 2 if b == 46 else 1): s.add('toms', b, p, drum(110 + 2.5 * ((b - 46) * 16 + p), p % 3), .25 + .65 * ((b - 46) * 16 + p) / 32, 0)
        if b in (8, 24, 40, 48, 56): s.add('crash', b, 0, crash(), .85)
    s.add('crash', 22, 0, riser(32 * s.b16), .7); s.add('crash', 44, 0, riser(64 * s.b16, 9), .95); s.add('crash', 6, 0, riser(32 * s.b16, 6), .4)
    # verse: a falling line in struck ice, answered the second time round
    F = ['F#6:3 D6:3 C#6:2 B5:3 F#5:5', '-:4 A5:2 B5:2 D6:4 C#6:4', 'B5:3 A5:3 F#5:2 D5:8', '-:8 B5:4 D6:4', 'A6:3 F#6:3 E6:2 D6:3 A5:5', '-:4 F#5:2 A5:2 D6:4 F#6:4', 'E6:3 C#6:3 B5:2 A5:8', '-:4 A5:4 B5:4 C#6:4']
    G = ['F#6:3 D6:3 C#6:2 B5:3 F#5:5', '-:4 F#5:2 B5:2 D6:4 F#6:4', 'A6:3 F#6:3 D6:2 B5:8', '-:8 D6:4 B5:4', 'A5:3 D6:3 E6:2 F#6:3 A6:5', '-:4 F#6:2 E6:2 D6:4 A5:4', 'C#6:3 B5:3 A5:2 E5:8', '-:16']
    for i, l in enumerate(['F#5:12 E5:4', 'C#5:16', 'B4:12 A4:4', 'D5:16', 'A5:12 F#5:4', 'E5:16', 'A4:12 B4:4', 'C#5:16']): tune(s, 'bell', lambda m, sec: bell_(m, 1.8), i, l, .8, .15)
    # chorus: the tune
    M = ['F#5:6 D5:6 C#5:4', 'B4:6 D5:6 F#5:4', 'A5:6 F#5:6 E5:4', 'E5:8 C#5:4 E5:4', 'B5:6 A5:6 G5:4', 'A5:6 E5:6 C#5:4', 'F#5:4 A5:6 C#6:6', 'B5:10 -:6']
    M2 = ['F#5:6 D5:6 C#5:4', 'B4:6 D5:6 F#5:4', 'A5:6 F#5:6 E5:4', 'E5:6 A5:6 C#6:4', 'D6:6 B5:6 G5:4', 'C#6:6 A5:6 E5:4', 'G5:6 F#5:6 E5:4', 'F#5:4 D5:4 B4:6 -:2']
    K = ['D5:6 B4:6 F#4:4', 'G4:6 B4:6 D5:4', 'F#5:6 D5:6 A4:4', 'C#5:8 A4:4 C#5:4', 'G5:6 D5:6 B4:4', 'E5:6 C#5:6 A4:4', 'C#5:4 E5:6 A5:6', 'F#5:10 -:6']
    K2 = K[:3] + ['C#5:6 E5:6 A5:4', 'B5:6 G5:6 D5:4', 'A5:6 E5:6 C#5:4', 'E5:6 D5:6 B4:4', 'D5:4 B4:4 F#4:6 -:2']
    for st in (24, 48):
        for i in range(8):
            tune(s, 'lead', wide, st + i, M[i], 1.0, slide=True); tune(s, 'lead', wide, st + 8 + i, M2[i], 1.0, slide=True)
            if st == 48: tune(s, 'harm', lead, st + i, K[i], .8, -.35, slide=True, cut=2400)
            tune(s, 'harm', lead, st + 8 + i, K2[i], .8 if st == 48 else .55, .35, slide=True, cut=2400)
    for b0, L, g in ((8, F, 1), (16, G, 1), (48, M, .5), (56, M2, .5)):
        for i in range(8): tune(s, 'bell', lambda m, sec: bell_(m, 1.1), b0 + i, L[i], g, -.1, up=12 if b0 >= 48 else 0)
    # the frozen bit: the tune in slow bells
    for b, l in ((40, 'F#5:12 D5:12 B4:8'), (42, 'D6:12 B5:12 F#5:8'), (44, 'G5:12 E5:12 B4:8'), (46, 'E5:8 A5:8 B5:8 C#6:8')): tune(s, 'bell', lambda m, sec: bell_(m, 2.0), b, l, 1.0, 0)
    s.echo('ice', 3, .45, .32, 6000); s.echo('bell', 6, .45, .4, 5000); s.echo('lead', 6, .34, .2); s.echo('stab', 3, .3, .2)
    for k, d, t in (('pad', .6, .28), ('choir', .4, .25), ('sub', .8, .22), ('ice', .3, .15), ('stab', .35, .16), ('lead', .15, .1), ('bass', .3, .06)): s.duck(k, d, t)
    s.reverb(dict(ice=.45, bell=.7, choir=.8, pad=.4, lead=.4, harm=.45, stab=.35, clap=.3, snare=.15, toms=.45, sleigh=.25, crash=.4), 2.8, 7500)
    finish(s, dict(kick=-3.5, sub=-13, bass=-5, clap=-9, snare=-10, hats=-12, sleigh=-13, toms=-7, crash=-10, pad=-16, choir=-9, stab=-9, ice=-15, bell=-9.5, lead=-7, harm=-14, reverb=-17), out, 'icefall_pass', shelf(3.5))

# ================================================================ MENU: calm, a slow version of the tune. D major, 96.
def menu(out):
    s = Song(96, 32, 17); P = [('G1', 'B3 D4 F#4 A4'), ('D2', 'A3 D4 E4 F#4'), ('E2', 'G3 B3 D4 F#4'), ('A1', 'A3 B3 D4 E4')]; Q = [('B1', 'A3 D4 F#4 A4'), ('G1', 'B3 D4 F#4 A4'), ('E2', 'G3 B3 D4 F#4'), ('A1', 'A3 C#4 E4 G4')]
    prog = P + P + P + Q + P + P + Q + P
    for b in range(32):
        root, c = prog[b]; c = chord(c); rt = note(root); s.ch[b] = c + (rt,)
        for k, m in enumerate(c): s.add('pad', b, 0, pad(m, round(15.8 * s.b16, 4), 1300, .5, .5), .9); s.add('ep', b, .1 * k, ep(m, round(7 * s.b16, 4), .6), .7, (-.4, -.1, .1, .4)[k])
        if b % 2: 
            for m in c[2:]: s.add('ep', b, 10, ep(m, round(5 * s.b16, 4), .5), .5, .2)
        for p in range(0, 16):
            if b < 4 and p % 2: continue
            m = [c[0], c[2], c[1], c[3]][(p * 3 + b) % 4] + 12 * (1 + (p % 8 == 4)); s.add('arp', b, p, pluck(m, .12, 900 + 200 * (b % 8), .07, .4), (.9, .5, .7, .55)[p % 4], (-.5, .5)[p // 2 % 2])
        s.add('bass', b, 0, bass(rt if rt > 28 else rt + 12, round(9 * s.b16, 4), 300, .8, .4, 1.1), .9); s.add('bass', b, 10, bass((rt if rt > 28 else rt + 12) + (7 if b % 2 else 0), round(5 * s.b16, 4), 300, .8, .4, 1.1), .7)
        if b >= 8:
            for p in (0, 10): s.add('kick', b, p, kick('soft'), .9); s.kicks.append(s.at(b, p))
            s.add('snare', b, 8, snare('soft', b % 3), .5)
            for p in range(0, 16, 2): s.add('hats', b, p + (.3 if p % 4 else 0), shaker(p % 4), .8 if p % 4 else .5, .3)
    L = ['F#5:12 D5:12 E5:8', 'E5:12 C#5:4 A4:12 -:4', 'F#5:12 A5:12 B5:8', 'A5:20 -:12']; K = ['F#5:12 D5:12 E5:8', 'B4:12 D5:12 E5:8']
    for b0, l in ((8, L[0]), (10, L[1].replace('C#5', 'D5')), (12, K[0]), (14, 'B4:12 D5:4 C#5:12 -:4'), (16, L[0]), (18, L[1].replace('C#5', 'D5')), (20, L[2]), (22, L[3]), (24, K[0]), (26, K[1])): tune(s, 'bell', lambda m, sec: bell_(m, 2.2), b0, l, .9, 0)
    s.echo('arp', 3, .5, .45); s.echo('bell', 6, .45, .4); s.duck('pad', .25, .3)
    s.reverb(dict(pad=.5, ep=.45, arp=.5, bell=.7, snare=.4), 3.0, 5000)
    finish(s, dict(kick=-7, snare=-9, hats=-13, bass=-7, pad=-14, ep=-11.5, arp=-15, bell=-7, reverb=-15), out, 'menu', shelf(4), lufs=-17.0)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); which = sys.argv[2:] or ['riviera', 'skyway', 'icefall', 'practice', 'menu']
    for w in which: globals()[w](out)
