"""Звуки и музыка Monster Mart: всё синтезируется здесь, без сторонних записей.
Результат: Resources/Audio/*.wav (эффекты) и *.ogg (музыка и фон улицы). Запуск: python3 audio.py [имя ...]
Голоса гостей лежат в voices.py, музыка и фон остальных миров — в music.py; отсюда запускается всё сразу."""
import os
import sys
import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt, fftconvolve, resample_poly

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../UnityProject/Assets/MonsterMart/Resources/Audio'))
SR = 44100
PI2 = 2 * np.pi
rng = np.random.default_rng(7)


def t_(d):
    return np.arange(int(d * SR)) / SR


def note(n):
    """Нота MIDI → Гц."""
    return 440 * 2 ** ((n - 69) / 12)


def phase(f, n):
    return np.cumsum(np.broadcast_to(np.asarray(f, float), (n,))) / SR


def sine(f, d):
    n = int(d * SR)
    return np.sin(PI2 * phase(f, n))


def tri(f, d):
    p = phase(f, int(d * SR)) % 1
    return 4 * np.abs(p - .5) - 1


def additive(f, d, partials):
    """Сумма гармоник [(кратность, громкость, затухание)]."""
    t = t_(d)
    f = np.asarray(f, float)
    y = np.zeros(len(t))
    for k, a, dec in partials:
        fr = f * k
        if np.max(fr) > SR * .45:
            continue
        y += a * np.sin(PI2 * phase(fr, len(t))) * np.exp(-t * dec)
    return y


def saw(f, d, bright=18):
    return additive(f, d, [(k, 1 / k, 0) for k in range(1, bright)]) * .6


def noise(d):
    return rng.standard_normal(int(d * SR))


def filt(x, lo=None, hi=None, order=2):
    if lo and hi:
        s = butter(order, [lo, hi], 'band', fs=SR, output='sos')
    elif lo:
        s = butter(order, lo, 'high', fs=SR, output='sos')
    else:
        s = butter(order, hi, 'low', fs=SR, output='sos')
    return sosfilt(s, x)


def adsr(d, a=.004, dec=.0, s=1., r=.05):
    n = int(d * SR)
    e = np.ones(n) * s
    na, nd, nr = int(a * SR), int(dec * SR), min(int(r * SR), n)
    if na:
        e[:na] = np.linspace(0, 1, na)[:n]
    if nd:
        e[na:na + nd] = np.linspace(1, s, nd)[:max(0, n - na)]
    e[n - nr:] *= np.linspace(1, 0, nr) ** 1.5
    return e


def decay(d, k, a=.003):
    t = t_(d)
    return np.minimum(t / a, 1) * np.exp(-t * k) * np.minimum((d - t) / .01, 1)


def mix(*parts):
    """Складывает [(сигнал, время начала, громкость)]."""
    n = max(int(s * SR) + len(x) for x, s, _ in parts)
    y = np.zeros(n)
    for x, s, g in parts:
        i = int(s * SR)
        y[i:i + len(x)] += x * g
    return y


def room(x, size=.5, wet=.2, tone=5200):
    """Небольшое помещение: свёртка с затухающим шумом."""
    n = int(size * SR)
    ir = filt(noise(size), 220, tone) * np.exp(-np.arange(n) / SR * (6.5 / size))
    ir /= np.sqrt((ir ** 2).sum())
    w = fftconvolve(x, ir)
    y = np.zeros(len(w))
    y[:len(x)] = x
    return y * (1 - wet * .4) + w * wet


def soft(x, drive=1.2):
    return np.tanh(x * drive) / np.tanh(drive)


def save(name, x, peak=.8, trim=True, half=False):
    """half — писать с половинной частотой: голосам и длинным сигналам хватает, а места нужно вдвое меньше."""
    x = np.asarray(x, float)
    x = x - x.mean(0)
    if trim:
        e = np.abs(x) if x.ndim == 1 else np.abs(x).max(1)
        k = np.nonzero(e > e.max() * .0015)[0]
        x = x[:k[-1] + 1]
        f = min(len(x), int(.006 * SR))
        x[-f:] = (x[-f:].T * np.linspace(1, 0, f)).T
    if half:
        x = resample_poly(x, 1, 2)
    x = x / np.abs(x).max() * peak
    sf.write(os.path.join(OUT, name + '.wav'), x, SR // 2 if half else SR, subtype='PCM_16')


def save_ogg(name, x, squeeze=None):
    """Пишет по частям: кодировщик Vorbis падает на очень длинном блоке. squeeze — сжатие от 0 до 1."""
    with sf.SoundFile(os.path.join(OUT, name + '.ogg'), 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=squeeze) as f:
        for i in range(0, len(x), 16384):
            f.write(x[i:i + 16384])


# ---------------------------------------------------------------- голоса инструментов

def bell(f, d=1.2, bright=1.):
    return additive(f, d, [(1, 1, 3.2), (2.0, .45 * bright, 5), (3.01, .26 * bright, 7), (4.7, .14 * bright, 10), (6.8, .07 * bright, 14)]) * decay(d, .0, .002)


def marimba(f, d=.6):
    return additive(f, d, [(1, 1, 6.5), (3.93, .32, 17), (9.2, .10, 34)]) * decay(d, .5, .002)


def pluck(f, d=.5, b=1.):
    return additive(f, d, [(k, b ** (k - 1) / k, 4.5 + k * 2.6) for k in range(1, 9)]) * decay(d, 1.5, .002)


# ---------------------------------------------------------------- эффекты

def tap():
    f = 520 * np.exp(-t_(.09) * 9) + 190
    save('tap', mix((sine(f, .09) * decay(.09, 38), 0, 1), (filt(noise(.02), 1800, 7000) * decay(.02, 240), 0, .16)), .62)


def scan():
    x = additive(1318.5, .11, [(1, 1, 5), (2, .35, 8), (3, .18, 12)]) * adsr(.11, .002, .02, .85, .04)
    save('scan', room(x, .18, .12), .5)


def coin():
    a = additive(note(88), .10, [(1, 1, 12), (2.01, .5, 18), (3.9, .28, 26)])
    b = additive(note(95), .42, [(1, 1, 8), (2.01, .5, 13), (3.9, .26, 20), (5.4, .12, 30)])
    save('coin', room(mix((a * decay(.10, 4, .001), 0, .8), (b * decay(.42, 2, .001), .055, 1)), .3, .12), .6)


def register():
    tick = filt(noise(.05), 1500, 9000) * decay(.05, 90, .0005)
    clunk = sine(150 * np.exp(-t_(.12) * 12) + 70, .12) * decay(.12, 30)
    ding = bell(note(91), .9, 1.1) + bell(note(98), .9) * .55
    jing = mix(*[(additive(rng.uniform(4200, 7800), .16, [(1, 1, 22)]) * decay(.16, 8, .001), .05 + k * .021, .16) for k in range(7)])
    save('register', room(mix((tick, 0, .5), (clunk, .01, .8), (ding, .07, .62), (jing, .09, .5), (tick, .10, .3)), .5, .14), .72)


def crystal():
    ns = [84, 88, 91, 95, 100]
    save('crystal', room(mix(*[(bell(note(n), .9, 1.5), k * .055, 1 - k * .1) for k, n in enumerate(ns)]), .9, .30, 9000), .62)


def upgrade():
    t = t_(.42)
    rise = saw(220 * 2 ** (t / .42 * 1.6), .42, 9) * np.linspace(.15, 1, len(t)) * decay(.42, 0, .02)
    ch = mix(*[(pluck(note(n), .8, .8), k * .035, .7) for k, n in enumerate((72, 76, 79, 84))])
    sh = mix(*[(bell(note(n), .7, 1.3), k * .05, .4) for k, n in enumerate((91, 96, 100))])
    save('upgrade', room(mix((filt(rise, None, 2600), 0, .34), (ch, .30, .8), (sh, .36, .55), (sine(110 * np.exp(-t_(.2) * 5), .2) * decay(.2, 14), .30, .8)), .6, .2), .75)


def levelup():
    seq = [(72, 0, .16), (76, .12, .16), (79, .24, .16), (84, .36, .7), (76, .36, .7), (79, .36, .7)]
    br = mix(*[(filt(saw(note(n), d + .1, 12), None, 3800) * adsr(d + .1, .012, .05, .8, .1), s, .4) for n, s, d in seq])
    be = mix(*[(bell(note(n + 12), 1.1, 1.2), s, .4) for n, s, d in seq])
    dr = mix(*[(filt(noise(.12), 300, 6000) * decay(.12, 34), s, .3) for s in (0, .12, .24, .36)], (sine(95 * np.exp(-t_(.3) * 6), .3) * decay(.3, 10), .36, 1))
    save('levelup', room(mix((br, 0, .8), (be, 0, .7), (dr, 0, .7)), .9, .24), .78)


def door():
    save('door', room(mix((bell(note(88), 1.0, 1.3), 0, 1), (bell(note(84), 1.1, 1.3), .16, .9), (additive(5200, .3, [(1, .3, 14)]) * decay(.3, 6), .01, .4)), .7, .22), .42)


def restock():
    ps = []
    for k in range(6):
        f = 260 * 1.10 ** k
        ps.append((sine(f * (1 + .6 * np.exp(-t_(.09) * 40)), .09) * decay(.09, 34), k * .055, .7))
        ps.append((filt(noise(.05), 500, 3000) * decay(.05, 80), k * .055, .22))
    save('restock', room(mix(*ps), .25, .1), .62)


def error():
    a = additive(196, .14, [(1, 1, 6), (2, .4, 9), (3, .3, 12)]) * adsr(.14, .004, .02, .8, .05)
    b = additive(155.6, .22, [(1, 1, 6), (2, .4, 9), (3, .3, 12)]) * adsr(.22, .004, .02, .8, .1)
    save('error', filt(mix((a, 0, .8), (b, .12, 1)), None, 2400), .5)


def button():
    save('button', mix((sine(880 * np.exp(-t_(.05) * 14) + 240, .05) * decay(.05, 60, .001), 0, .8), (filt(noise(.012), 2500, 9000) * decay(.012, 300, .0005), 0, .22)), .42)


def whoosh(name, up):
    t = t_(.24)
    n = noise(.24)
    y = np.zeros(len(t))
    for k in range(12):
        c = (420 * 2 ** (k / 11 * 2.6)) if up else (420 * 2 ** ((11 - k) / 11 * 2.6))
        w = np.exp(-((t - .02 - k * .017) / .030) ** 2)
        y += filt(n, c * .75, c * 1.35) * w
    save(name, y, .30)


def pop():
    f = 300 + 900 * (t_(.075) / .075) ** 1.6
    save('pop', sine(f, .075) * decay(.075, 26, .002), .5)


def combo():
    save('combo', room(mix((pluck(note(76), .4, .9), 0, 1), (bell(note(88), .5, 1.2), .0, .45), (pluck(note(83), .4, .9), .045, .7)), .35, .15), .58)


def turbo_start():
    t = t_(.75)
    rise = saw(110 * 2 ** (t / .75 * 2.4), .75, 12) * (t / .75) ** 1.4
    nz = filt(noise(.75), 900, 9000) * (t / .75) ** 2.2
    boom = sine(120 * np.exp(-t_(.8) * 5) + 42, .8) * decay(.8, 5.5)
    ch = mix(*[(filt(saw(note(n), 1.1, 14), None, 5200) * decay(1.1, 3.2, .004), 0, .30) for n in (57, 64, 69, 73, 76)])
    sp = mix(*[(bell(note(n), .8, 1.4), k * .045, .34) for k, n in enumerate((93, 97, 100, 105))])
    save('turbo_start', room(soft(mix((filt(rise, None, 4200), 0, .4), (nz, 0, .18), (boom, .74, 1), (ch, .74, .8), (sp, .78, .8))), .9, .22), .85)


def turbo_end():
    t = t_(.6)
    x = saw(440 * 2 ** (-t / .6 * 2.2), .6, 9) * decay(.6, 3.2, .01)
    save('turbo_end', room(filt(x, None, 2200), .4, .15), .45)


def lamp():
    b = lambda d: filt(np.sign(sine(100, d)) + noise(d) * .4, 300, 5200) * adsr(d, .002, 0, 1, .02)
    cl = filt(noise(.03), 1200, 8000) * decay(.03, 160, .0005)
    hum = (sine(100, 1.0) + sine(200, 1.0) * .5 + sine(300, 1.0) * .25) * decay(1.0, 3.2, .02)
    save('lamp', room(mix((cl, 0, 1), (b(.05), .01, .35), (cl, .22, .7), (b(.035), .23, .3), (b(.03), .34, .25), (cl, .52, 1.1), (hum, .53, .32), (bell(note(84), .9, .6), .55, .22)), .6, .18), .6)


def box():
    rip = filt(noise(.16), 1400, 8000) * np.abs(np.sin(PI2 * 46 * t_(.16))) * decay(.16, 9, .004)
    th = lambda f: mix((filt(noise(.09), 180, 1500) * decay(.09, 40), 0, .6), (sine(f * np.exp(-t_(.1) * 9), .1) * decay(.1, 26), 0, .9))
    save('box', room(mix((th(150), 0, .9), (rip, .05, .45), (th(190), .20, .7), (sine(300 + 700 * (t_(.09) / .09), .09) * decay(.09, 22), .24, .35)), .3, .1), .62)


def build():
    def hit(f):
        return mix((filt(noise(.05), 900, 6500) * decay(.05, 85, .0005), 0, .7), (additive(f, .16, [(1, 1, 22), (2.7, .5, 34), (5.1, .25, 50)]) * decay(.16, 5, .001), 0, .8))
    ps = [(hit(310), 0, .8), (hit(350), .15, .85), (hit(400), .30, 1)]
    sp = mix(*[(bell(note(n), .9, 1.3), k * .06, .5) for k, n in enumerate((79, 84, 88, 91))])
    save('build', room(mix(*ps, (sp, .45, .8)), .6, .2), .74)


def reward():
    ns = [(76, 0), (79, .09), (83, .18), (88, .27), (91, .36), (95, .36)]
    save('reward', room(mix(*[(marimba(note(n), .7), s, .9) for n, s in ns], *[(bell(note(n + 12), .8, 1.2), s + .01, .3) for n, s in ns]), .7, .22), .7)


def star():
    save('star', room(bell(note(96), .5, 1.2), .4, .18), .4)


def step():
    save('step', filt(noise(.05), 140, 900) * decay(.05, 70, .002), .3)


def drone():
    t = t_(1.5)
    f = 92 + 10 * np.sin(PI2 * .8 * t)
    x = sum(saw(f * k, 1.5, 10) for k in (1, 1.012, 1.5)) * np.sin(np.pi * t / 1.5) ** .8
    save('drone', filt(x + filt(noise(1.5), 500, 2400) * .25 * np.sin(np.pi * t / 1.5), 120, 2600), .34)


def angry():
    t = t_(.42)
    f = 118 - 30 * t / .42 + 9 * np.sin(PI2 * 21 * t)
    save('angry', filt(saw(f, .42, 22), 180, 1300) * adsr(.42, .02, .05, .85, .14), .5)


def vowel(f, d, formants, br=30):
    x = saw(f, d, br)
    return sum(filt(x, c * .86, c * 1.16) * g for c, g in formants)


def voices():
    t = t_(.34)
    save('voice_zombie', room(vowel(104 + 22 * np.sin(np.pi * t / .34) - 16 * t, .34, ((430, 1), (900, .5), (2300, .14))) * adsr(.34, .05, 0, 1, .12), .3, .1), .5)
    cl = lambda f: additive(f, .05, [(1, 1, 60), (2.4, .7, 80), (4.3, .4, 110)]) * decay(.05, 20, .0005)
    save('voice_skeleton', room(mix(*[(cl(f), s, 1) for f, s in ((920, 0), (1180, .05), (860, .095), (1320, .15), (1020, .185))]), .3, .16), .44)
    f = 190 + 260 * np.sin(np.pi * t_(.2) / .2) ** 2
    save('voice_slime', mix((sine(f, .2) * decay(.2, 9, .008), 0, 1), (sine(f[:int(.12 * SR)] * 1.5 + 60, .12) * decay(.12, 18, .005), .10, .5)), .5)
    t2 = t_(.6)
    f = 520 + 210 * np.sin(np.pi * t2 / .6) + 14 * np.sin(PI2 * 6.5 * t2)
    save('voice_little_ghost', room((sine(f, .6) + sine(f * 2, .6) * .15 + filt(noise(.6), 700, 2200) * .05) * np.sin(np.pi * t2 / .6) ** 1.2, .8, .4), .4)
    sq = lambda f, d: filt(np.sign(sine(f, d)), None, 3600) * adsr(d, .002, 0, 1, .012)
    save('voice_robot', mix(*[(sq(f, .06), k * .075, 1) for k, f in enumerate((523, 784, 659))]), .3)
    t = t_(.36)
    save('voice_octavia', room(vowel(330 + 90 * np.sin(np.pi * t / .36), .36, ((620, 1), (1250, .6), (2700, .2)), 20) * adsr(.36, .04, 0, 1, .12), .3, .12), .44)


def byte():
    """Голос Байта: короткие весёлые «бип-буп» фразы."""
    def bip(f0, f1, d, wob=0):
        t = t_(d)
        f = f0 + (f1 - f0) * (t / d) + wob * np.sin(PI2 * 28 * t)
        x = tri(f, d) * .7 + filt(np.sign(sine(f, d)), None, 3000) * .22 + sine(f * 2, d) * .15
        return x * adsr(d, .004, 0, 1, .025)
    ph = dict(byte_1=[(620, 820, .07), (980, 1100, .06), (760, 700, .09)], byte_2=[(880, 660, .06), (740, 990, .08), (1240, 1320, .05), (990, 1180, .08)],
              byte_3=[(700, 760, .05), (700, 760, .05), (1050, 1400, .10)], byte_4=[(1180, 880, .08), (790, 830, .05), (930, 1240, .09)],
              byte_happy=[(780, 1040, .07), (1040, 1400, .07), (1400, 1880, .12)], byte_sad=[(900, 700, .13), (640, 420, .2)], byte_alert=[(1400, 1500, .06), (1050, 1050, .05), (1400, 1500, .06), (1050, 1050, .05)])
    for n, seq in ph.items():
        s, ps = 0, []
        for f0, f1, d in seq:
            ps.append((bip(f0, f1, d, 14), s, 1))
            s += d + .022
        save(n, room(mix(*ps), .25, .12), .42)


# ---------------------------------------------------------------- задания, секреты, подарки, портал

def horn(f, d, hi=1500, r=.18):
    """Мягкая медь: пила через фильтр, неспешная атака."""
    return filt(saw(f, d, 24), None, hi) * adsr(d, .05, .1, .85, r)


def sweep(f0, f1, d, lo=.75, hi=1.35, steps=14):
    """Шум, у которого плавно меняется высота: ветер, взмах, портал."""
    t, n = t_(d), noise(d)
    y = np.zeros(len(t))
    for k in range(steps):
        c = f0 * (f1 / f0) ** (k / (steps - 1))
        y += filt(n, c * lo, min(c * hi, SR * .45)) * np.exp(-((t / d * (steps - 1) - k) / .9) ** 2)
    return y


def quest():
    ns = (76, 79, 84, 88)
    save('quest', room(mix(*[(pluck(note(n), .5, .85), k * .07, .8) for k, n in enumerate(ns)], *[(bell(note(n + 12), .7, 1.1), k * .07, .3) for k, n in enumerate(ns)]), .5, .18), .6)


def secret():
    ns = ((69, 0), (73, .13), (76, .26), (80, .39), (87, .56))
    save('secret', room(mix(*[(bell(note(n + 12), 1.3, .9), s, .8) for n, s in ns], *[(tri(note(n), .2) * decay(.2, 12, .006), s, .16) for n, s in ns]), 1.2, .36, 7000), .55)


def breakdown():
    clank = additive(640, .3, [(1, 1, 14), (1.51, .7, 18), (2.74, .5, 26), (4.1, .3, 36)]) * decay(.3, 6, .0008)
    t = t_(.5)
    spring = sine(420 + 260 * np.exp(-t * 4) * np.sin(PI2 * 15 * t), .5) * decay(.5, 6.5, .004)
    down = filt(saw(330 * 2 ** (-t / .5 * 1.5), .5, 10), None, 1900) * decay(.5, 5, .01)
    save('break', room(mix((clank, 0, 1), (filt(noise(.06), 900, 7000) * decay(.06, 70, .0005), 0, .5), (spring, .09, .5), (down, .12, .45)), .35, .14), .6)


def repair():
    def hit(f, g):
        return additive(f, .14, [(1, g, 20), (2.76, .5 * g, 30), (5.4, .2 * g, 46)]) * decay(.14, 8, .0008)
    turn = mix(*[(filt(noise(.014), 2200, 9000) * decay(.014, 260, .0004), k * .022, .5) for k in range(7)])
    save('repair', room(mix((hit(900, 1), 0, .7), (turn, .10, .8), (hit(1180, 1), .27, .8), (bell(note(91), .5, 1), .33, .35)), .3, .12), .5)


def sweep_floor():
    b = sweep(900, 2600, .17) * .8
    save('sweep', mix((b, 0, 1), (sweep(1200, 3200, .16), .17, .9), (pluck(note(91), .25, .8), .27, .5)), .34)


def travel():
    d = 1.5
    t = t_(d)
    up = sweep(180, 5200, d, steps=22) * (t / d) ** .7
    hum = sum(sine(f * 2 ** (t / d * .5), d) for f in (110, 164.8, 220.6)) * np.sin(np.pi * t / d) ** 1.3 * .4
    gl = mix(*[(bell(note(n), 1.1, 1.2), .25 + k * .085, .25) for k, n in enumerate((76, 81, 83, 88, 93, 95, 100, 105))])
    boom = sine(150 * np.exp(-t_(.9) * 5) + 40, .9) * decay(.9, 5)
    save('travel', room(mix((up, 0, .55), (hum, 0, .5), (gl, 0, .9), (boom, 1.18, .9), (bell(note(88), 1.4, 1.2), 1.2, .4)), 1.1, .30), .66, half=True)


def gift():
    tear = filt(noise(.24), 1800, 8500) * np.abs(np.sin(PI2 * 38 * t_(.24))) * np.linspace(.3, 1, len(t_(.24))) * adsr(.24, .01, 0, 1, .03)
    sp = mix(*[(bell(note(n), .8, 1.3), k * .042, .5) for k, n in enumerate((84, 88, 91, 96, 100, 103))])
    chord = mix(*[(pluck(note(n), .9, .85), 0, .5) for n in (60, 67, 72, 76, 79)])
    f = 260 + 900 * (t_(.1) / .1) ** 1.5
    save('gift', room(mix((tear, 0, .4), (sine(f, .1) * decay(.1, 18, .002), .21, .8), (chord, .28, .9), (sp, .30, .8)), .8, .24), .72)


def shutter():
    c = lambda lo, hi, k: filt(noise(.03), lo, hi) * decay(.03, k, .0004)
    save('shutter', room(mix((c(1500, 9000, 180), 0, .8), (sine(210, .05) * decay(.05, 60, .001), .004, .5), (c(2400, 11000, 210), .075, .9), (sweep(2500, 5200, .12), .09, .12)), .2, .1), .45)


def giant_step():
    low = sine(78 * np.exp(-t_(.55) * 5) + 30, .55) * decay(.55, 7, .004)
    save('giant_step', room(mix((low, 0, 1), (filt(noise(.3), 60, 420) * decay(.3, 13, .004), 0, .9), (filt(noise(.35), 900, 3800) * decay(.35, 12, .03), .05, .07)), .7, .24, 1800), .85, half=True)


def roof():
    t = t_(.9)
    f = 92 + 46 * t / .9 + 9 * filt(rng.standard_normal(len(t)), None, 24) * 20
    creak = filt(saw(f, .9, 30), 380, 2600) * (np.sin(PI2 * (9 + 9 * t) * t) > -.3) * np.sin(np.pi * t / .9) ** .7
    save('roof', room(mix((filt(creak, None, 2600), 0, .5), (filt(noise(.9), 90, 500) * np.sin(np.pi * t / .9), 0, .6), (sine(70 * np.exp(-t_(.5) * 5) + 34, .5) * decay(.5, 8), .78, 1), (filt(noise(.2), 200, 2400) * decay(.2, 22, .002), .78, .5)), .7, .2, 3000), .7, half=True)


def ufo():
    t = t_(1.7)
    f = 430 + 120 * np.sin(PI2 * 1.2 * t) + 26 * np.sin(PI2 * 7.5 * t)
    x = (sine(f, 1.7) + sine(f * 1.505, 1.7) * .5 + sine(f * .5, 1.7) * .6) * np.sin(np.pi * t / 1.7) ** .9
    save('ufo', room(x, .9, .3), .36, half=True)


# ---------------------------------------------------------------- события: у каждого свой сигнал

MOAN = ((430, 1), (900, .5), (2300, .12))


def moan(f, d):
    t = t_(d)
    return vowel(f + 20 * np.sin(np.pi * t / d) - 14 * t, d, MOAN) * adsr(d, .09, 0, 1, .22)


def jingle(k=9, s=0., g=.12):
    return mix(*[(additive(rng.uniform(4000, 7600), .18, [(1, 1, 20)]) * decay(.18, 7, .001), s + i * .026 + rng.uniform(0, .01), g) for i in range(k)])


def events():
    h = lambda name, x, size, wet, peak=.66, tone=5200: save('event_' + name, room(x, size, wet, tone), peak, half=True)
    # Вторжение зомби: колокол и стон толпы.
    h('zombie_invasion', mix((bell(note(45), 1.9, .9), 0, 1), (moan(96, .8), .12, .7), (moan(82, .9), .42, .7), (moan(121, .7), .74, .5)), .9, .26)
    # Золотая минута: звонкая россыпь монет.
    c = lambda n: additive(note(n), .4, [(1, 1, 8), (2.01, .5, 13), (3.9, .26, 20)]) * decay(.4, 2, .001)
    h('golden_minute', mix(*[(c(n), k * .075, .7) for k, n in enumerate((84, 88, 91, 96, 91, 96, 100, 103))], *[(pluck(note(n), .9, .8), .6, .4) for n in (60, 67, 76, 84)], (jingle(14), .55, 1)), .7, .22)
    # Гигантский покупатель: тяжёлые шаги и низкий рог.
    st = mix((sine(80 * np.exp(-t_(.5) * 5) + 32, .5) * decay(.5, 7, .004), 0, 1), (filt(noise(.3), 60, 400) * decay(.3, 13, .004), 0, .8))
    h('giant_customer', mix((st, 0, .9), (st, .55, 1), (horn(note(36), 1.0, 700), .62, .9), (horn(note(43), 1.0, 700), .62, .6), (horn(note(48), .9, 900), .72, .35)), 1.0, .3, .8, 2600)
    # Гравитация: всё плавно поднимается вверх и покачивается.
    t = t_(1.5)
    f = 170 * 2 ** (1.7 * (t / 1.5) ** .8) + 12 * np.sin(PI2 * 5 * t)
    h('gravity_glitch', mix((tri(f, 1.5) * np.sin(np.pi * t / 1.5) ** .7, 0, .45), (sine(f * 1.5, 1.5) * np.sin(np.pi * t / 1.5), 0, .25), *[(bell(note(n), .9, .8), .5 + k * .13, .3) for k, n in enumerate((79, 83, 86, 90, 93))]), .9, .3)
    # Портал: закрученный ветер и мерцание.
    h('portal', mix((sweep(300, 3600, .9, steps=18), 0, .5), (sweep(3600, 420, .9, steps=18), .55, .4), *[(bell(note(n), 1.2, 1.1), .18 + k * .1, .3) for k, n in enumerate((74, 81, 85, 88, 93, 97))], (sine(110, 1.4) * np.sin(np.pi * t_(1.4) / 1.4), 0, .3)), 1.1, .34)
    # Ночная распродажа: ленивый джазовый перебор и касса.
    h('night_sale', mix(*[(pluck(note(n), 1.1, .8), s, .6) for n, s in ((45, 0), (60, .03), (64, .06), (67, .09), (71, .12), (74, .15), (50, .52), (60, .55), (65, .58), (69, .61), (76, .64))], (bell(note(91), .9, 1), .98, .45), (jingle(7), 1.0, .9)), .7, .22)
    # Бунт роботов: сирена.
    sq = lambda f, d: filt(np.sign(sine(f, d)), 200, 2600) * adsr(d, .006, 0, 1, .03)
    h('robot_riot', mix(*[(sq(f, .15), k * .17, .5) for k, f in enumerate((740, 554, 740, 554, 740, 554))], (filt(saw(92, 1.0, 20), None, 900) * adsr(1.0, .05, 0, 1, .2), 0, .5)), .4, .16, .55)
    # Космическая доставка: тарелка и радиосигнал.
    t = t_(1.2)
    f = 520 + 170 * np.sin(PI2 * 1.5 * t) + 30 * np.sin(PI2 * 8 * t)
    h('space_delivery', mix((sine(f, 1.2) * np.sin(np.pi * t / 1.2), 0, .6), *[(sine(x, .07) * adsr(.07, .004, 0, 1, .02), .95 + k * .1, .5) for k, x in enumerate((1318, 1318, 1760))]), .9, .3, .55)
    # Золотой покупатель: маленькие фанфары.
    br = lambda n, d: filt(saw(note(n), d, 14), None, 4200) * adsr(d, .012, .05, .8, .1)
    h('golden_customer', mix(*[(br(n, d), s, .4) for n, s, d in ((67, 0, .13), (72, .13, .13), (76, .26, .13), (79, .39, .6), (72, .39, .6), (76, .39, .6))], (jingle(16), .42, 1), *[(bell(note(n), 1, 1.2), .42 + k * .05, .3) for k, n in enumerate((91, 96, 100))]), .8, .24)
    # Кристальный дождь: хрустальные капли.
    ns = (100, 95, 98, 91, 96, 88, 93, 84, 91, 86, 88, 79)
    h('crystal_rain', mix(*[(bell(note(n), 1.1, 1.5), k * .095 + rng.uniform(0, .03), .5) for k, n in enumerate(ns)]), 1.3, .36, .6, 8500)
    # День дракона: рёв и барабаны.
    t = t_(1.1)
    f = 128 - 46 * t / 1.1 + 10 * np.sin(PI2 * 9 * t)
    roar = vowel(f, 1.1, ((620, 1), (1150, .7), (2400, .3)), 34) * (1 - .45 * (1 + np.sin(PI2 * phase(f / 3, len(t))))) + filt(noise(1.1), 400, 2600) * .35
    drum = sine(105 * np.exp(-t_(.35) * 7) + 48, .35) * decay(.35, 9, .003)
    h('dragon_day', mix((drum, 0, .9), (drum, .2, .7), (drum, .4, 1), (roar * adsr(1.1, .08, 0, 1, .4), .42, .9)), .9, .26, .78)
    # Обратная реальность: колокольчики, проигранные задом наперёд.
    x = room(mix(*[(bell(note(n), 1.0, 1.1), k * .12, .6) for k, n in enumerate((88, 84, 79, 76, 72))]), 1.0, .4)
    h('reverse_reality', x[::-1], .3, .1, .6)
    # Чёрная дыра: звук падает в глубину.
    t = t_(1.7)
    f = 620 * 2 ** (-t / 1.7 * 4.2)
    h('black_hole', mix((saw(f, 1.7, 10) * np.sin(np.pi * t / 1.7) ** .6, 0, .35), (sweep(4200, 90, 1.7, steps=24), 0, .6), (sine(38, 1.2) * np.sin(np.pi * t_(1.2) / 1.2), .7, .8)), 1.1, .3, .78, 3000)
    # Магазин великанов: огромные двери и рог.
    h('giants_shop', mix((st, 0, 1), (horn(note(41), .5, 900), .25, .8), (horn(note(48), 1.0, 1000), .62, .8), (horn(note(53), 1.0, 1000), .62, .5), (st, .62, .9)), 1.1, .3, .8, 2800)
    # Фестиваль монстров: весёлый туш.
    cl = lambda: filt(noise(.05), 900, 5200) * decay(.05, 70, .001)
    h('monster_festival', mix(*[(marimba(note(n), .6), s, .7) for n, s in ((72, 0), (76, .1), (79, .2), (84, .3), (79, .45), (84, .55), (88, .7), (91, .7), (84, .7), (72, .7))], *[(br(n, .5), .7, .25) for n in (72, 76, 79)], *[(cl(), .7 + k * .034 + rng.uniform(0, .02), .22) for k in range(22)]), .6, .2)


# ---------------------------------------------------------------- музыка

# ---------------------------------------------------------------- улица, звонок, удача

def street_sounds():
    # Легковой гудок: два коротких «би-бип» в два тона.
    beep = lambda d: filt(saw(370, d, 20) + saw(466, d, 20) * .8, 260, 2600) * adsr(d, .008, .03, .85, .05)
    save('horn', room(mix((beep(.11), 0, 1), (beep(.24), .17, 1)), .35, .14), .46)
    # Клаксон-груша: высота ныряет, звук гнусавый.
    def honk(f0, f1, d):
        t = t_(d)
        f = f0 + (f1 - f0) * (t / d) ** .7 + 7 * np.sin(PI2 * 31 * t)
        return vowel(f, d, ((640, 1), (1150, .8), (2500, .3)), 26) * adsr(d, .012, .03, .8, .06)
    save('horn_toy', room(mix((honk(330, 410, .13), 0, .9), (honk(410, 250, .24), .15, 1)), .3, .12), .46)
    # Автобус-дракон: низкий добродушный аккорд с рыком.
    d = .62
    low = mix(*[(horn(note(n), d, 1900, .2), .012 * k, .6) for k, n in enumerate((50, 57, 62, 66))])
    growl = filt(saw(73 + 6 * np.sin(PI2 * 23 * t_(d)), d, 20), 90, 900) * adsr(d, .03, .1, .5, .25)
    save('horn_bus', room(mix((low, 0, 1), (growl, .02, .5)), .6, .2), .56)
    # Остановка: шипят тормоза, открывается дверь.
    hiss = filt(noise(.7), 2200, 9500) * np.exp(-t_(.7) * 6) * np.minimum(t_(.7) / .03, 1)
    sigh = filt(noise(.28), 1500, 7000) * decay(.28, 15, .01)
    save('bus', room(mix((hiss, 0, .55), (sigh, .52, .35), (sine(95 * np.exp(-t_(.2) * 6) + 45, .2) * decay(.2, 16), .5, .5), (bell(note(83), .8, 1.1), .62, .32), (bell(note(88), .9, 1.1), .78, .36)), .5, .18), .5)


def counter_bell():
    # Настольный звонок: щелчок кнопки и чистое «дзинь».
    click = filt(noise(.02), 1800, 9000) * decay(.02, 220, .0005)
    ding = additive(note(95), .8, [(1, 1, 5.5), (2.76, .5, 9), (5.4, .28, 14), (8.9, .14, 22)]) * decay(.8, 1.2, .001)
    save('bell', room(mix((click, 0, .5), (ding, .004, 1)), .4, .14), .5)


def lucky():
    run = mix(*[(bell(note(n), .6, 1.5), k * .052, .5 + k * .05) for k, n in enumerate((76, 79, 83, 88, 91, 95, 100, 103))])
    brass = mix(*[(horn(note(n), .75, 3200, .35), 0, .42) for n in (64, 68, 71, 76)], (horn(note(83), .6, 3600, .3), .09, .3))
    jing = mix(*[(additive(rng.uniform(3800, 7600), .2, [(1, 1, 18)]) * decay(.2, 6, .001), .40 + k * .034, .2) for k in range(20)])
    boom = sine(115 * np.exp(-t_(.45) * 6) + 44, .45) * decay(.45, 8)
    save('lucky', room(soft(mix((run, 0, .8), (brass, .40, .8), (jing, 0, .8), (boom, .40, .9))), .8, .2), .8)


def loop_add(buf, x, s, g, pan=0.):
    """Добавляет звук в кольцевой стереобуфер: хвосты переходят в начало, петля без щелчка."""
    n = len(buf)
    i = int(s * SR) % n
    l, r = g * np.sqrt(.5 * (1 - pan)), g * np.sqrt(.5 * (1 + pan))
    k = 0
    while k < len(x):
        m = min(n - i, len(x) - k)
        buf[i:i + m, 0] += x[k:k + m] * l
        buf[i:i + m, 1] += x[k:k + m] * r
        k += m
        i = 0


def loop_reverb(buf, size, wet, tone):
    n = len(buf)
    m = int(size * SR)
    out = buf.copy()
    for c in (0, 1):
        ir = filt(rng.standard_normal(m), 250, tone) * np.exp(-np.arange(m) / SR * (6.2 / size))
        ir /= np.sqrt((ir ** 2).sum())
        h = np.zeros(n)
        h[:m] = ir
        out[:, c] += np.fft.irfft(np.fft.rfft(buf[:, c]) * np.fft.rfft(h), n) * wet
    return out


def music():
    """Спокойная мелодия лавки: 92 удара в минуту, 32 такта, ля минор с тёплыми поворотами."""
    bpm = 92
    b = 60 / bpm
    bars = 32
    buf = np.zeros((int(round(bars * 4 * b * SR)), 2))
    swing = lambda k: k * b / 2 + (b * .085 if k % 2 else 0)
    # аккорды: бас, голоса
    A = [(45, (60, 64, 67, 71)), (41, (60, 64, 65, 69)), (48, (59, 64, 67, 72)), (43, (59, 62, 65, 67))]
    B = [(50, (60, 65, 69, 72)), (43, (59, 65, 67, 71)), (48, (60, 64, 67, 71)), (45, (61, 64, 67, 70))]
    form = [A, A, A, A, B, B, A, A]
    # мелодия: по 8 восьмых на такт, None — пауза
    m1 = [[76, None, 79, 76, None, 72, 74, None], [72, None, None, 69, None, 72, 74, 76], [79, None, 76, None, 74, 72, None, 71], [74, None, None, None, 71, 74, 76, None]]
    m2 = [[76, None, 79, 81, None, 79, 76, None], [81, None, 79, None, 76, 74, None, 72], [76, 79, None, 83, None, 79, 76, None], [74, None, 71, None, 67, None, None, None]]
    m3 = [[77, None, 81, None, 84, 81, None, 77], [79, None, 77, 74, None, 71, 74, None], [76, None, 79, None, 83, None, 79, 76], [73, None, 76, None, 79, 76, 73, None]]
    mel = [None, None, m1, m2, m3, m3, m1, m2]
    mar = {}
    for sec, chords in enumerate(form):
        for bar, (bass, vo) in enumerate(chords):
            t0 = (sec * 4 + bar) * 4 * b
            # мягкая подложка
            for v in vo:
                d = 4 * b + .5
                x = (additive(note(v), d, [(1, 1, 0), (2, .22, 0), (3, .07, 0)]) + additive(note(v) * 1.004, d, [(1, .8, 0), (2, .15, 0)])) * adsr(d, .55, 0, 1, .7)
                loop_add(buf, x, t0, .021, (v - 66) * .04)
            # бас
            for s, n, d in ((0, bass, 1.3), (1.5, bass, .4), (2, bass + 7 if bar % 2 else bass, .9), (3.5, bass + 12, .35)):
                x = additive(note(n - 0), d * b, [(1, 1, 1.4), (2, .38, 3), (3, .12, 6)]) * adsr(d * b, .008, .05, .85, .07)
                loop_add(buf, x, t0 + s * b, .19)
            # арпеджио маримбы
            if sec != 0 or bar >= 2:
                pat = (0, 2, 1, 3, 2, 1, 3, 2)
                for k in range(8):
                    n = vo[pat[k]] + 12
                    if (k == 3 or k == 6) and bar % 2 == 0:
                        continue
                    if n not in mar:
                        mar[n] = marimba(note(n), .8)
                    loop_add(buf, mar[n], t0 + swing(k), .055 * (1 if k % 2 == 0 else .72), .35 * np.sin(k * 1.1))
            # мелодия: челеста с лёгким эхом
            line = mel[sec]
            if line:
                for k, n in enumerate(line[bar]):
                    if n is None:
                        continue
                    x = bell(note(n), 1.3, .75)
                    loop_add(buf, x, t0 + swing(k), .078, -.12)
                    loop_add(buf, x, t0 + swing(k) + b * .75, .022, .45)
            # ритм: мягкий бочонок, щётка, шейкер
            if sec >= 1:
                kick = sine(95 * np.exp(-t_(.2) * 16) + 46, .2) * decay(.2, 16)
                loop_add(buf, kick, t0, .30)
                loop_add(buf, kick, t0 + (2.5 if bar % 2 else 2) * b, .24)
                sn = filt(noise(.16), 900, 6200) * decay(.16, 24, .004) + sine(190, .16) * decay(.16, 34) * .5
                for s in (1, 3):
                    loop_add(buf, sn, t0 + s * b, .040, .1)
                for k in range(8):
                    sh = filt(noise(.05), 5200, 12000) * decay(.05, 62, .006)
                    loop_add(buf, sh, t0 + swing(k), .020 if k % 2 else .012, -.3)
            if bar == 3 and sec % 2 == 1:   # переход: перебор колокольчиков
                for k, n in enumerate((79, 83, 86, 91)):
                    loop_add(buf, bell(note(n), .9, .8), t0 + 3 * b + k * b / 4, .03, -.4 + k * .27)
    buf = loop_reverb(buf, 1.4, .26, 4800)
    buf -= buf.mean(0)
    buf = np.tanh(buf / np.abs(buf).max() * 1.35)
    save_ogg('music_shop', buf / np.abs(buf).max() * .80)


def ambience():
    """Ночная улица: ветер, сверчки, далёкий гул. Петля 16 секунд."""
    d = 16
    n = d * SR
    f = np.fft.rfftfreq(n, 1 / SR)

    def band(lo, hi, seed):
        r = np.random.default_rng(seed)
        sp = np.exp(1j * r.uniform(0, PI2, len(f))) / np.maximum(f, 20) ** .5
        sp *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
        x = np.fft.irfft(sp, n)
        return x / np.abs(x).max()
    t = np.arange(n) / SR
    y = np.zeros((n, 2))
    for c in (0, 1):
        y[:, c] = band(90, 420, 3 + c) * (.55 + .25 * np.sin(PI2 * t / 8 + c)) + band(40, 110, 9 + c) * .5
    for s0, fr, pan in ((.7, 4300, -.5), (5.1, 4650, .6), (9.4, 4150, -.2), (12.8, 4500, .4)):
        for k in range(3):
            tt = t_(.34)
            x = sine(fr, .34) * (np.sin(PI2 * 27 * tt) > -.2) * np.sin(np.pi * tt / .34) ** 2
            loop_add(y, filt(x, 3000, 6500), s0 + k * .52, .035, pan)
    save_ogg('street', y / np.abs(y).max() * .5)


ALL = dict(tap=tap, scan=scan, coin=coin, register=register, crystal=crystal, upgrade=upgrade, levelup=levelup, door=door, restock=restock, error=error, button=button,
           panel=lambda: (whoosh('panel_open', True), whoosh('panel_close', False)), pop=pop, combo=combo, turbo_start=turbo_start, turbo_end=turbo_end, lamp=lamp, box=box, build=build,
           reward=reward, star=star, step=step, drone=drone, angry=angry, voices=voices, byte=byte, music=music, ambience=ambience,
           quest=quest, secret=secret, breakdown=breakdown, repair=repair, sweep=sweep_floor, travel=travel, gift=gift, shutter=shutter, giant_step=giant_step, roof=roof, ufo=ufo,
           events=events, street_sounds=street_sounds, counter_bell=counter_bell, lucky=lucky)
def run(n):
    ALL[n]()


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    import music as worlds
    import voices as guests
    ALL.update({'voices_' + n: f for n, f in guests.ALL.items()})
    ALL.update({'world_' + n: f for n, f in worlds.ALL.items()})
    os.makedirs(OUT, exist_ok=True)
    names = [n for a in sys.argv[1:] for n in ALL if n == a or n.startswith(a + '_') and a in ('voices', 'world')] or list(ALL)
    with ProcessPoolExecutor(4) as pool:
        for r in [pool.submit(run, n) for n in names]:
            r.result()
    fs = sorted(os.listdir(OUT))
    tot = 0
    for f in fs:
        if f.endswith(('.wav', '.ogg')):
            i = sf.info(os.path.join(OUT, f))
            tot += os.path.getsize(os.path.join(OUT, f))
            x, _ = sf.read(os.path.join(OUT, f))
            print(f'{f}: {i.duration:.2f} с, пик {np.abs(x).max():.2f}, СКЗ {np.sqrt((x ** 2).mean()):.3f}')
    print(f'Всего {tot // 1024} КБ')
