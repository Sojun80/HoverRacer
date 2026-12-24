"""Small synth toolkit shared by the effects (sfx.py) and the music (music_*.py). All output is made here from maths and noise."""
import numpy as np, numba as nb, scipy.signal as sg, wave
SR = 44100
TAU = 2 * np.pi

def rng(seed): return np.random.default_rng(seed)
def t_(sec): return np.arange(int(round(sec * SR))) / SR
def db(x): return 10 ** (x / 20)
def hz(n): return 440.0 * 2 ** ((n - 69) / 12)
NAMES = {'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def note(s):
    """'F#5' -> midi number"""
    n = NAMES[s[0]]; i = 1
    while s[i] in '#b': n += 1 if s[i] == '#' else -1; i += 1
    return n + 12 * (int(s[i:]) + 1)

# ---- oscillators -------------------------------------------------------
@nb.njit(cache=True)
def _blep(p, d):
    if p < d:
        x = p / d; return x + x - x * x - 1.0
    if p > 1.0 - d:
        x = (p - 1.0) / d; return x * x + x + x + 1.0
    return 0.0

@nb.njit(cache=True)
def _saw(f, phase, sr):
    y = np.empty(len(f)); p = phase
    for i in range(len(f)):
        d = f[i] / sr
        y[i] = 2 * p - 1 - _blep(p, d)
        p += d
        if p >= 1: p -= 1
    return y

@nb.njit(cache=True)
def _pulse(f, w, phase, sr):
    y = np.empty(len(f)); p = phase
    for i in range(len(f)):
        d = f[i] / sr
        q = p + 1 - w[i]
        if q >= 1: q -= 1
        y[i] = (2 * p - 1 - _blep(p, d)) - (2 * q - 1 - _blep(q, d)) 
        p += d
        if p >= 1: p -= 1
    return y

def arr(x, n): return np.full(n, float(x)) if np.isscalar(x) else np.asarray(x, float)
def saw(f, n=None, phase=0.0): return _saw(arr(f, n), phase, SR)
def pulse(f, n=None, w=0.5, phase=0.0):
    f = arr(f, n); return _pulse(f, arr(w, len(f)), phase, SR)
def sine(f, n=None, phase=0.0):
    f = arr(f, n); return np.sin(TAU * (np.cumsum(f) / SR + phase))

# ---- filters -----------------------------------------------------------
@nb.njit(cache=True)
def _svf(x, fc, res, mode, sr):
    """Topology-preserving state-variable filter with a moving cutoff. mode 0 low, 1 band, 2 high."""
    y = np.empty(len(x)); a = 0.0; b = 0.0
    for i in range(len(x)):
        g = np.tan(np.pi * min(fc[i], sr * 0.45) / sr); k = 1.0 / res[i]
        h = 1.0 / (1.0 + g * (g + k))
        v3 = x[i] - b
        v1 = h * a + g * h * v3
        v2 = b + g * v1
        a = 2 * v1 - a; b = 2 * v2 - b
        y[i] = v2 if mode == 0 else (v1 * k if mode == 1 else x[i] - k * v1 - v2)
    return y
def lp(x, fc, q=0.707): return _svf(x, arr(fc, len(x)), arr(q, len(x)), 0, SR)
def bp(x, fc, q=1.0): return _svf(x, arr(fc, len(x)), arr(q, len(x)), 1, SR)
def hp(x, fc, q=0.707): return _svf(x, arr(fc, len(x)), arr(q, len(x)), 2, SR)
def lp4(x, fc, q=0.9): return lp(lp(x, fc, 0.6), fc, q)

# ---- envelopes ---------------------------------------------------------
def adsr(n, a, d, s, r, gate):
    """gate = note length in seconds, release follows; n samples in all"""
    t = np.arange(n) / SR
    e = np.where(t < a, t / max(a, 1e-5), s + (1 - s) * np.exp(-(t - a) / max(d, 1e-5)))
    g = min(gate, n / SR); at = min(1.0, g / max(a, 1e-5)) if g < a else s + (1 - s) * np.exp(-(g - a) / max(d, 1e-5))
    return np.where(t < g, e, at * np.exp(-(t - g) / max(r, 1e-5)))
def fade(x, a=0.002, b=0.01):
    x = x.copy(); na, nb_ = int(a * SR), int(b * SR)
    ramp = lambda n: 0.5 - 0.5 * np.cos(np.pi * np.arange(n) / max(n, 1))
    if na: x[..., :na] *= ramp(na)
    if nb_: x[..., -nb_:] *= ramp(nb_)[::-1]
    return x

# ---- things that wrap round, for loops with no seam --------------------
def ring_noise(n, shape, seed):
    """Noise of n samples whose end runs into its start. shape(f) = level at each frequency."""
    f = np.fft.rfftfreq(n, 1 / SR); r = rng(seed)
    s = (r.normal(size=len(f)) + 1j * r.normal(size=len(f))) * shape(np.maximum(f, 1e-3)); s[0] = 0
    y = np.fft.irfft(s, n); return y / np.sqrt(np.mean(y ** 2))
def ring_filter(x, shape):
    f = np.fft.rfftfreq(x.shape[-1], 1 / SR); return np.fft.irfft(np.fft.rfft(x) * shape(np.maximum(f, 1e-3)), x.shape[-1])
def ring_conv(x, ir):
    n = x.shape[-1]; h = np.zeros(n); 
    for i in range(0, len(ir), n): p = ir[i:i + n]; h[:len(p)] += p
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(h), n)
def band(f, lo, hi, order=2): return 1 / np.sqrt(1 + (lo / f) ** (2 * order)) / np.sqrt(1 + (f / hi) ** (2 * order))
def peak(f, c, q, g): return 1 + (g - 1) / (1 + (q * (f / c - c / f)) ** 2)
def snap(f, n):
    """nearest frequency that fits a whole number of cycles in an n-sample loop"""
    return max(1, round(f * n / SR)) * SR / n
def ring_lfo(n, cycles, phase=0): return np.sin(TAU * (cycles * np.arange(n) / n + phase))

# ---- out ---------------------------------------------------------------
def rms(x): return np.sqrt(np.mean(x ** 2))
def limit(x, ceil=0.97): return ceil * np.tanh(x / ceil)
def write(path, x):
    x = np.atleast_2d(x); assert np.abs(x).max() <= 1.0, (path, np.abs(x).max())
    r = rng(1); d = (r.random(x.shape) - r.random(x.shape)) / 32768
    q = np.clip(np.round((x + d) * 32767), -32768, 32767).astype('<i2')
    with wave.open(path, 'wb') as w: w.setnchannels(x.shape[0]); w.setsampwidth(2); w.setframerate(SR); w.writeframes(q.T.tobytes())
