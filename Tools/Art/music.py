"""Музыка и фон миров: у каждого мира своя спокойная мелодия, свои инструменты и свой воздух. Всё сочинено и синтезировано здесь.
Результат: Resources/Audio/music_<мир>.ogg и air_<мир>.ogg, петли без шва. Запуск: python3 audio.py world
Гараж живёт в audio.py: music_shop и street."""
import numpy as np
from audio import (SR, PI2, t_, note, sine, tri, additive, saw, noise, filt, adsr, decay, bell, marimba, pluck, horn, loop_add, loop_reverb, save_ogg)
import audio

_ = None


# ---------------------------------------------------------------- инструменты

def warm(f, d, a=.5, r=.7):
    return (additive(f, d, [(1, 1, 0), (2, .22, 0), (3, .07, 0)]) + additive(f * 1.004, d, [(1, .8, 0), (2, .15, 0)])) * adsr(d, a, 0, 1, r)


def strings(f, d, a=.5, r=.8, hi=1500):
    return filt(saw(f, d, 12) + saw(f * 1.006, d, 12) + saw(f * .995, d, 12), None, hi) * adsr(d, a, 0, 1, r) * .5


def choir(f, d, a=.6, r=.9, v=((480, 1), (850, .6), (2500, .1))):
    t = t_(d)
    x = saw(f * (1 + .004 * np.sin(PI2 * 4.7 * t)), d, 16) + saw(f * 1.007, d, 16)
    return sum(filt(x, c * .82, c * 1.2) * g for c, g in v) * adsr(d, a, 0, 1, r)


def glass(f, d, a=.3, r=.9):
    return additive(f, d, [(1, 1, 0), (2.76, .16, .6), (5.4, .05, 1.2)]) * adsr(d, a, 0, 1, r)


def flute(f, d):
    t = t_(d)
    f = f * (1 + .006 * np.sin(PI2 * 5.2 * t) * np.clip((t - .18) / .3, 0, 1))
    return (additive(f, d, [(1, 1, 0), (2, .16, 0), (3, .06, 0)]) + filt(noise(d), 1500, 4200) * .035) * adsr(d, .05, .08, .85, .12)


def kalimba(f, d=.9):
    return additive(f, d, [(1, 1, 4.6), (2.02, .10, 9), (5.4, .16, 22), (8.3, .05, 40)]) * decay(d, .6, .002)


def harp(f, d=1.4):
    return additive(f, d, [(k, .62 ** (k - 1), 2.2 + k * 1.3) for k in range(1, 8)]) * decay(d, .4, .003)


def soft_bass(f, d):
    return additive(f, d, [(1, 1, 1.4), (2, .38, 3), (3, .12, 6)]) * adsr(d, .008, .05, .85, .07)


def synth(f, d, hi=1400, k=5.):
    return filt(saw(f, d, 16) + saw(f * 1.005, d, 16), None, hi) * decay(d, k, .004)


def lead(f, d, hi=2600):
    t = t_(d)
    return filt(tri(f * (1 + .005 * np.sin(PI2 * 5.4 * t) * np.clip(t / .3, 0, 1)), d) + saw(f, d, 8) * .25, None, hi) * adsr(d, .03, .1, .8, .14)


KICK = sine(95 * np.exp(-t_(.2) * 16) + 46, .2) * decay(.2, 16)
SNARE = filt(noise(.16), 900, 6200) * decay(.16, 24, .004) + sine(190, .16) * decay(.16, 34) * .5
CLAP = filt(noise(.14), 1000, 4800) * decay(.14, 26, .003)
RIM = additive(820, .05, [(1, 1, 60), (1.9, .5, 80)]) * decay(.05, 40, .0006)
WOOD = additive(620, .09, [(1, 1, 34), (2.6, .3, 60)]) * decay(.09, 20, .001)


def shaker(k=62):
    return filt(noise(.05), 5200, 12000) * decay(.05, k, .006)


def tom(f):
    return sine(f * (1 + .5 * np.exp(-t_(.34) * 18)), .34) * decay(.34, 9, .003)


class Song:
    """Петля: такты, доли и кольцевой стереобуфер, в котором хвосты звуков переходят в начало."""
    def __init__(s, bpm, bars, beats=4, swing=0.):
        s.b, s.beats, s.bars, s.swing = 60 / bpm, beats, bars, swing
        s.buf, s.made = np.zeros((int(round(bars * beats * s.b * SR)), 2)), {}

    def put(s, x, bar, beat, g, pan=0.):
        half = beat * 2
        late = s.swing * s.b if s.swing and abs(half - round(half)) < .01 and round(half) % 2 else 0
        loop_add(s.buf, x, (bar * s.beats + beat) * s.b + late, g, pan)

    def play(s, tool, n, d, bar, beat, g, pan=0., **kw):
        """Нота инструментом tool; d — длина в долях. Одинаковые ноты считаются один раз."""
        key = (tool.__name__, n, d, tuple(sorted(kw.items())))
        if key not in s.made:
            s.made[key] = tool(note(n), d * s.b, **kw)
        s.put(s.made[key], bar, beat, g, pan)

    def chords(s, tool, form, g, length=1, spread=.04, **kw):
        for i, voices in enumerate(form):
            for v in voices:
                s.play(tool, v, length * s.beats + .6, i * length, 0, g, (v - 66) * spread, **kw)

    def line(s, tool, bars, start, g, pan=0., step=.5, hold=1.6, echo=0., **kw):
        """Мелодия: в каждом такте ноты через step долей, None — пауза. Нота длится до следующей, но не дольше hold."""
        seq = [(b * s.beats + k * step, n) for b, row in enumerate(bars) for k, n in enumerate(row) if n is not None]
        for i, (at, n) in enumerate(seq):
            end = seq[i + 1][0] if i + 1 < len(seq) else at + hold
            s.play(tool, n, min(hold, max(step, end - at)), start, at, g, pan, **kw)
            if echo:
                s.play(tool, n, min(hold, max(step, end - at)), start, at + .75, g * echo, -pan * 1.5 - .3, **kw)

    def done(s, name, size=1.4, wet=.26, tone=4800, drive=1.3, peak=.78, squeeze=.82):
        x = loop_reverb(s.buf, size, wet, tone)
        x -= x.mean(0)
        x = np.tanh(x / np.abs(x).max() * drive)
        save_ogg('music_' + name, x / np.abs(x).max() * peak, squeeze)


# ---------------------------------------------------------------- мелодии миров

def night_city():
    """Неон и мокрый асфальт: мягкий синтезатор, 100 ударов."""
    s = Song(100, 16)
    A = [(45, (57, 60, 64, 67)), (41, (57, 60, 65, 69)), (48, (55, 60, 64, 71)), (43, (55, 59, 62, 69))]
    B = [(50, (57, 62, 65, 69)), (45, (57, 60, 64, 67)), (41, (57, 60, 64, 65)), (40, (56, 59, 64, 68))]
    form = A + A + B + A
    s.chords(strings, [v for x, v in form], .020, hi=1100)
    for i, (b, v) in enumerate(form):
        for k in range(8):
            s.play(synth, b if k % 4 else b - 12 + 12, .45, i, k * .5, .085 if k % 2 == 0 else .060, hi=520, k=7.)
        for k in range(16):
            s.play(pluck, v[(0, 2, 1, 3, 2, 3, 1, 2)[k % 8]] + 12 * (k % 8 > 3), .7, i, k * .25, .028 if k % 4 else .038, .5 * np.sin(k * .8))
        s.put(KICK, i, 0, .26)
        s.put(KICK, i, 2, .22)
        s.put(CLAP, i, 1, .050, .08)
        s.put(CLAP, i, 3, .050, .08)
        for k in range(8):
            s.put(shaker(80), i, k * .5, .010 if k % 2 == 0 else .018, -.3)
    m = [[76, _, _, 74, 72, _, 69, _], [72, _, _, _, 69, _, 67, _], [64, _, 67, _, 71, _, 72, _], [71, _, _, _, _, _, 67, 69]]
    n = [[74, _, 77, _, 81, _, 79, 77], [76, _, _, _, 72, _, 69, _], [69, _, 72, _, 76, _, 74, 72], [71, _, _, 68, 71, _, 74, _]]
    s.line(lead, m, 4, .050, -.1, hold=2, echo=.3)
    s.line(lead, n, 8, .050, .1, hold=2, echo=.3)
    s.line(lead, m[:3] + [[71, _, 69, _, 67, _, _, _]], 12, .046, -.1, hold=2, echo=.3)
    s.done('night_city', 1.6, .26, 4400)


def monster_forest():
    """Лесная поляна: калимба, флейта и деревянный перестук, ре дорийский."""
    s = Song(84, 14, swing=.09)
    A = [(38, (57, 62, 65, 69)), (43, (55, 59, 62, 67)), (36, (55, 60, 64, 67)), (45, (57, 60, 64, 69))]
    B = [(41, (57, 60, 65, 69)), (43, (55, 59, 62, 71)), (38, (57, 62, 65, 69))]
    form = A + A + B + B
    s.chords(warm, [v for x, v in form], .018)
    for i, (b, v) in enumerate(form):
        for at, d in ((0, 1.4), (1.5, .4), (2, 1.2), (3.5, .4)):
            s.play(soft_bass, b + (7 if at == 2 and i % 2 else 0), d, i, at, .17)
        for k, x in enumerate((0, 2, 3, 1, 2, 3, 2, 1)):
            if not (k == 6 and i % 2):
                s.play(kalimba, v[x] + 12, 1.3, i, k * .5, .062 if k % 2 == 0 else .044, .4 * np.sin(k * 1.3))
        s.put(tom(92), i, 0, .15)
        s.put(tom(122), i, 2.5, .09, .2)
        for at in (1, 1.5, 3):
            s.put(WOOD, i, at, .045, -.35)
        for k in range(8):
            s.put(shaker(), i, k * .5, .016 if k % 2 else .009, .35)
    m = [[69, _, 72, 74, _, 77, 76, 74], [71, _, _, 67, _, 69, 71, _], [72, _, 76, _, 79, _, 76, 74], [72, _, 71, _, 69, _, _, _]]
    n = [[77, _, 76, 77, _, 81, _, 79], [74, _, 71, _, 74, _, 79, _], [77, _, 76, 74, _, _, _, _]]
    s.line(flute, m, 4, .060, .12, hold=1.8, echo=.22)
    s.line(flute, n, 8, .060, .12, hold=1.8, echo=.22)
    s.line(kalimba, n[:2] + [[74, _, 69, _, 74, _, _, _]], 11, .060, -.1, hold=1.4, echo=.35)
    s.done('monster_forest', 1.3, .24, 4600)


def underground():
    """Подземелье: крадущийся шаг, капли и далёкие своды, до минор гармонический."""
    s = Song(80, 14)
    A = [(36, (55, 60, 63, 67)), (44, (56, 60, 63, 68)), (41, (53, 56, 60, 65)), (43, (55, 59, 62, 65))]
    B = [(39, (55, 58, 63, 67)), (44, (56, 60, 63, 68)), (43, (55, 59, 62, 67))]
    form = A + A + B + B
    s.chords(choir, [v[:3] for x, v in form], .013)
    for i, (b, v) in enumerate(form):
        for at, n in ((0, b), (1, b + 7), (2, b + 12), (3, b + 7)):
            s.play(pluck, n, .8, i, at, .15, b=.55)
        for k, x in enumerate((_, 1, _, 2, _, 3, 2, _)):
            if x is not None:
                s.play(marimba, v[x], .8, i, k * .5, .070, .3 * np.cos(k))
        s.put(tom(64), i, 0, .20)
        s.put(RIM, i, 1.5, .035, .4)
        s.put(RIM, i, 3.5, .028, -.4)
        for at, n, pan in (((i * 1.7) % 4, 91 + (i * 5) % 12, -.6), ((i * 2.3 + 1) % 4, 86 + (i * 7) % 9, .6)):
            s.play(bell, n, 1.6, i, at, .012, pan)
            s.play(bell, n, 1.6, i, at + .66, .005, -pan)
    m = [[72, _, _, 74, 75, _, 74, _], [72, _, 68, _, _, _, 67, 68], [72, _, _, 68, 65, _, 68, _], [71, _, _, _, 67, _, _, _]]
    n = [[75, _, 79, _, 77, 75, _, 74], [72, _, 75, _, 80, _, 79, _], [78, _, 79, _, 74, _, 71, _]]
    clar = lambda f, d: additive(f, d, [(1, 1, 0), (3, .34, 0), (5, .12, 0), (2, .05, 0)]) * adsr(d, .04, .06, .8, .1)
    clar.__name__ = 'clar'
    s.line(clar, m, 4, .040, -.1, hold=1.5, echo=.3)
    s.line(clar, n, 8, .040, .1, hold=1.5, echo=.3)
    s.line(bell, [[72, _, _, _, 75, _, _, _], [80, _, _, _, 79, _, _, _], [74, _, _, _, 71, _, _, _]], 11, .050, 0, hold=2, echo=.4)
    s.done('underground', 2.2, .34, 3600)


def ice_planet():
    """Ледяной вальс: музыкальная шкатулка и стеклянные аккорды, фа лидийский."""
    s = Song(92, 24, beats=3)
    A = [(41, (57, 60, 64)), (43, (59, 62, 67)), (41, (57, 60, 65)), (40, (55, 59, 64))]
    B = [(38, (57, 62, 65)), (45, (57, 60, 64)), (46, (58, 62, 65)), (43, (59, 62, 65))]
    form = A + A + A + B + B + A
    s.chords(glass, [tuple(n + 0 for n in v) for x, v in form], .024)
    s.chords(strings, [v[:2] for x, v in form], .010, hi=900)
    for i, (b, v) in enumerate(form):
        s.play(soft_bass, b, 2.4, i, 0, .15)
        for at, x in ((1, 1), (2, 2)):
            s.play(harp, v[x], 1.2, i, at, .055, .2)
        for k in range(6):
            if i >= 2:
                s.play(bell, v[(0, 1, 2, 1, 2, 0)[k]] + 24, 1.3, i, k * .5, .018 if k % 2 else .026, .6 * np.sin(k * 1.7 + i))
        if i % 4 == 3:
            s.put(shaker(20), i, 2, .010)
    m = [[72, _, _, 76, 79, _], [77, _, 74, _, 71, _], [72, _, _, 69, 72, _], [76, _, _, _, _, _]]
    n = [[74, _, 77, _, 81, _], [79, _, 76, _, 72, _], [77, _, 74, _, 70, 72], [74, _, _, _, 71, _]]
    box = lambda f, d: bell(f, max(d, .9), 1.3)
    box.__name__ = 'box'
    for start, line in ((4, m), (8, [[84, _, _, 83, 79, _], [79, _, 77, _, 74, _], [72, _, 77, _, 81, _], [79, _, _, _, 76, _]]), (12, n), (16, n), (20, m)):
        s.line(box, line, start, .060, 0, hold=2.4, echo=.3)
    s.done('ice_planet', 2.6, .38, 7000)


def volcano_city():
    """Вулкан: барабаны, низкая медь и восточный перебор, ми фригийский."""
    s = Song(104, 16)
    A = [(40, (52, 59, 64, 67)), (41, (53, 60, 65, 69)), (40, (52, 59, 64, 67)), (38, (50, 57, 62, 65))]
    B = [(45, (57, 60, 64, 69)), (43, (55, 59, 62, 67)), (41, (53, 57, 60, 65)), (40, (52, 56, 59, 64))]
    form = A + A + B + A
    s.chords(strings, [v for x, v in form], .016, hi=950)
    for i, (b, v) in enumerate(form):
        for at, d in ((0, .9), (1.5, .4), (2, .4), (2.5, .9), (3.5, .4)):
            s.play(soft_bass, b, d, i, at, .17)
        for at, f, g in ((0, 70, .26), (.75, 104, .10), (1.5, 104, .15), (2, 70, .20), (2.5, 128, .11), (3, 104, .15), (3.5, 150, .10), (3.75, 128, .08)):
            s.put(tom(f), i, at, g, (f - 100) / 130)
        for k in range(8):
            s.put(shaker(50), i, k * .5, .020 if k % 2 else .012, .3)
        for k, x in enumerate((0, 1, 2, 3, 2, 1, 2, 3)):
            s.play(pluck, v[x] + 12, .6, i, k * .5, .050 if k % 2 == 0 else .034, -.3, b=.9)
        if i % 4 in (0, 2):
            s.play(horn, b + 12, 2.6, i, 0, .055, 0, hi=700)
    m = [[76, _, 77, 76, 74, _, 76, _], [77, _, _, 81, 79, 77, 76, 77], [76, _, 74, 72, 71, _, _, _], [74, _, _, 72, 71, 69, 71, _]]
    n = [[84, _, 83, 81, _, 79, 81, _], [79, _, _, 77, 79, _, 74, _], [77, _, 76, 77, _, 81, 79, 77], [76, _, 80, _, 83, _, 80, _]]
    oud = lambda f, d: (additive(f, max(d, .7), [(k, .74 ** (k - 1), 3.4 + k * 1.2) for k in range(1, 10)]) + additive(f * 1.006, max(d, .7), [(k, .6 ** (k - 1), 3.6 + k * 1.2) for k in range(1, 8)]) * .6) * decay(max(d, .7), 1, .002)
    oud.__name__ = 'oud'
    s.line(oud, m, 4, .062, .1, hold=1.4, echo=.22)
    s.line(oud, n, 8, .062, .1, hold=1.4, echo=.22)
    s.line(flute, m, 12, .040, -.15, hold=1.4, echo=.2)
    s.done('volcano_city', 1.2, .22, 3800)


def underwater():
    """Глубина: арфа, тёплые волны и протяжная мелодия, ре мажор с лидийским светом."""
    s = Song(84, 20, beats=3)
    A = [(38, (57, 61, 66)), (43, (59, 62, 66)), (35, (57, 62, 66)), (45, (57, 61, 64))]
    B = [(40, (55, 59, 62)), (42, (57, 61, 64)), (43, (59, 62, 66)), (45, (57, 61, 67))]
    form = A + A + B + B + A
    s.chords(warm, [v for x, v in form], .024)
    for i, (b, v) in enumerate(form):
        s.play(soft_bass, b, 2.6, i, 0, .16)
        up = (b + 12, v[0], v[1], v[2], v[0] + 12, v[1] + 12, v[2] + 12, v[0] + 12, v[2], v[1], v[0], v[1])
        for k in range(12):
            s.play(harp, up[k], 1.6, i, k * .25, .046 if k % 3 == 0 else .030, .7 * np.sin(k * .52))
        if i % 2:
            f = 380 + 90 * (i % 3)
            x = sine(f * (1 + 1.1 * (t_(.12) / .12) ** 2), .12) * decay(.12, 16, .004)
            for k in range(3):
                s.put(x, i, 1.2 + k * .17, .020, -.5 + k * .4)
    m = [[78, _, _, _, 76, 74], [78, _, 81, _, _, _], [83, _, 81, _, 78, _], [76, _, _, _, _, _]]
    n = [[79, _, _, 78, 76, _], [78, _, 76, _, 73, _], [74, _, 78, _, 83, _], [81, _, _, _, 79, _]]
    call = lambda f, d: additive(f * (1 - .03 * np.exp(-t_(d) * 9)) * (1 + .005 * np.sin(PI2 * 4.6 * t_(d))), d, [(1, 1, 0), (2, .28, 0), (3, .08, 0)]) * adsr(d, .09, .1, .85, .25)
    call.__name__ = 'call'
    for start, line in ((4, m), (8, n), (12, n), (16, m)):
        s.line(call, line, start, .046, .1, hold=2.6, echo=.34)
    s.done('underwater', 2.8, .42, 2600)


def space_station():
    """Станция на орбите: ровный пульс, бегущий перебор и невесомые аккорды, до минор."""
    s = Song(96, 16)
    A = [(36, (55, 58, 62, 63)), (44, (56, 60, 63, 67)), (41, (56, 60, 63, 65)), (43, (55, 58, 62, 65))]
    B = [(39, (55, 58, 62, 67)), (46, (53, 58, 62, 65)), (44, (56, 60, 63, 67)), (43, (55, 59, 62, 65))]
    form = A + A + B + A
    s.chords(strings, [v for x, v in form], .018, hi=1300)
    s.chords(warm, [(v[3] + 12,) for x, v in form], .012)
    for i, (b, v) in enumerate(form):
        for k in range(8):
            s.play(soft_bass, b, .42, i, k * .5, .15 if k in (0, 3, 6) else .055)
        for k in range(16):
            n = v[(0, 1, 2, 3, 1, 2, 3, 2)[k % 8]] + (24 if k % 5 == 4 else 12)
            s.play(synth, n, .5, i, k * .25, .026 if k % 4 else .036, .6 * np.sin(k * 1.1), hi=2200, k=9.)
        s.put(KICK, i, 0, .22)
        s.put(KICK, i, 2.5, .14)
        s.put(RIM, i, 1, .030, .2)
        s.put(RIM, i, 3, .030, .2)
        for k in range(4):
            s.put(shaker(95), i, k + .5, .013, -.4)
        if i % 4 == 1:
            for k, f in enumerate((1318.5, 1318.5, 1760)):
                s.put(sine(f, .06) * adsr(.06, .004, 0, 1, .02), i, 3 + k * .18, .012, .7)
    m = [[75, _, _, _, 74, _, 70, _], [72, _, _, _, 75, _, 79, _], [80, _, _, 79, 77, _, 75, _], [74, _, _, _, _, _, _, _]]
    n = [[79, _, _, 82, _, _, 79, _], [77, _, _, 74, _, _, 70, _], [72, _, _, 75, _, _, 79, _], [77, _, 74, _, 71, _, 74, _]]
    for start, line in ((4, m), (8, n), (12, m)):
        s.line(lead, line, start, .040, .1, hold=2.5, echo=.4, hi=1900)
    s.done('space_station', 2.2, .32, 5200)


def crystal_galaxy():
    """Кристаллы: хор, переливы колокольчиков и светлые аккорды, ре-бемоль мажор."""
    s = Song(88, 16)
    A = [(37, (56, 60, 65, 68)), (42, (58, 61, 65, 70)), (46, (58, 61, 65, 68)), (44, (56, 60, 63, 70))]
    B = [(42, (58, 61, 65, 68)), (41, (56, 60, 63, 68)), (39, (54, 58, 61, 66)), (44, (56, 60, 66, 68))]
    form = A + A + B + A
    s.chords(choir, [v[:3] for x, v in form], .014)
    s.chords(glass, [v for x, v in form], .014)
    for i, (b, v) in enumerate(form):
        for at, d in ((0, 1.9), (2, .9), (3, .9)):
            s.play(soft_bass, b + (12 if at == 3 else 0), d, i, at, .14)
        run = (v[0] + 12, v[1] + 12, v[2] + 12, v[3] + 12, v[1] + 24, v[3] + 12, v[2] + 12, v[1] + 12)
        for k in range(16):
            s.play(bell, run[k % 8], 1.1, i, k * .25, .020 if k % 4 else .030, .75 * np.sin(k * .8 + i))
        s.put(KICK, i, 0, .15)
        s.put(SNARE, i, 2, .020, .1)
        for k in range(8):
            s.put(shaker(90), i, k * .5, .008 if k % 2 == 0 else .013, .35)
    m = [[80, _, _, 77, _, 75, 77, _], [82, _, _, _, 80, _, 77, _], [85, _, 84, _, 80, _, 77, _], [75, _, _, 80, _, _, 75, _]]
    n = [[77, _, 78, _, 80, _, 85, _], [84, _, _, 80, _, _, 77, _], [78, _, 77, _, 75, _, 73, _], [75, _, _, _, 80, _, _, _]]
    for start, line in ((4, m), (8, n), (12, m)):
        s.line(harp, line, start, .085, -.1, hold=2, echo=.35)
    s.done('crystal_galaxy', 2.6, .38, 7500)


def infinity():
    """Измерение бесконечности: хор, медь и колокола, спокойное величие, ля минор с мажорным взлётом."""
    s = Song(90, 16)
    A = [(45, (57, 60, 64, 71)), (41, (57, 60, 65, 69)), (36, (55, 60, 64, 67)), (43, (55, 59, 62, 69))]
    B = [(38, (57, 62, 65, 69)), (43, (59, 62, 67, 71)), (42, (57, 60, 66, 69)), (40, (56, 59, 64, 68))]
    form = A + A + B + A
    s.chords(choir, [v[:3] for x, v in form], .016)
    s.chords(strings, [v for x, v in form], .014, hi=1200)
    for i, (b, v) in enumerate(form):
        for k in range(4):
            s.play(soft_bass, b + (12 if k == 3 else 0), .9, i, k, .15 if k == 0 else .10)
        for k, x in enumerate((0, 1, 2, 3, 2, 3, 1, 2)):
            s.play(harp, v[x] + 12, 1.2, i, k * .5, .050 if k % 2 == 0 else .036, .5 * np.sin(k))
        s.put(tom(62), i, 0, .24)
        s.put(tom(62), i, 2.5, .13)
        s.put(tom(92), i, 3.5, .10, .2)
        s.put(SNARE, i, 2, .018)
        if i % 4 == 0:
            s.play(bell, b + 36, 3.5, i, 0, .05, 0, bright=.8)
        if i % 4 == 3:
            for k, n in enumerate((83, 86, 88, 91, 95)):
                s.play(bell, n, 1.2, i, 2.75 + k * .25, .020, -.5 + k * .25)
    m = [[72, _, _, _, 71, _, 67, _], [69, _, _, _, 72, _, 77, _], [76, _, _, 74, 72, _, 74, _], [71, _, _, _, _, _, _, _]]
    n = [[74, _, _, 77, _, 81, _, _], [79, _, _, 74, _, 71, _, _], [72, _, _, 78, _, 81, _, _], [80, _, _, 76, _, 71, _, _]]
    for start, line in ((4, m), (8, n)):
        s.line(horn, line, start, .050, -.05, hold=3, echo=.25, hi=1300)
    s.line(bell, m, 12, .070, .05, hold=2.4, echo=.4)
    s.done('infinity', 2.8, .40, 4600)


# ---------------------------------------------------------------- воздух миров

def air(name, d, bands, events=(), peak=.5):
    """Петля окружающего звука: полосы шума (низ, верх, громкость, период волны) и звуки по расписанию [(время, сигнал, громкость, сторона)]."""
    n = int(d * SR)
    f, t = np.fft.rfftfreq(n, 1 / SR), np.arange(n) / SR
    y = np.zeros((n, 2))
    for k, (lo, hi, g, wave) in enumerate(bands):
        for c in (0, 1):
            r = np.random.default_rng(sum(map(ord, name)) * 10 + k * 2 + c)
            sp = np.exp(1j * r.uniform(0, PI2, len(f))) / np.maximum(f, 20) ** .5
            sp *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
            x = np.fft.irfft(sp, n)
            slow = 1 if not wave else .6 + .4 * np.sin(PI2 * t * max(1, round(d / wave)) / d + c * .9 + k)
            y[:, c] += x / np.abs(x).max() * g * slow
    for at, x, g, pan in events:
        loop_add(y, x, at, g, pan)
    y -= y.mean(0)
    save_ogg('air_' + name, y / np.abs(y).max() * peak, .9)


def drop(f, d=.16):
    return sine(f * (1 + .9 * (t_(d) / d) ** 2), d) * decay(d, 20, .003)


def airs():
    r = np.random.default_rng(12)
    echo = lambda at, x, g, pan: [(at, x, g, pan), (at + .31, x, g * .4, -pan), (at + .62, x, g * .17, pan)]
    # Ночной город: далёкие машины и редкий гудок.
    car = lambda d: filt(noise(d), 110, 760) * np.sin(np.pi * t_(d) / d) ** 2
    air('night_city', 14, [(50, 190, .6, 7), (200, 900, .18, 5)], [(1, car(4.2), .12, -.4), (7.5, car(3.6), .10, .5), (5.6, horn(note(57), .4, 900), .030, .7), (11.4, horn(note(60), .25, 900), .022, -.6)])
    # Лес: листва и птицы.
    def bird(f, k):
        return np.concatenate([np.concatenate((sine(f * (1 + .16 * np.sin(np.pi * t_(.09) / .09)), .09) * adsr(.09, .01, 0, 1, .03), np.zeros(int(.05 * SR)))) for i in range(k)])
    air('monster_forest', 14, [(300, 1700, .32, 7), (1800, 5200, .10, 3.5)], [(1.1, bird(2900, 3), .07, -.6), (4.3, bird(3700, 5), .045, .6), (7.9, bird(2400, 2), .06, .2), (10.2, bird(3300, 4), .05, -.3), (12.1, bird(2900, 2), .05, .7)])
    # Подземелье: капли и гул сводов.
    air('underground', 12, [(40, 150, .7, 6), (180, 460, .16, 4)], [e for at, f, g, p in ((.8, 1150, .20, -.5), (3.1, 860, .16, .6), (4.9, 1420, .14, .1), (7.2, 990, .20, -.3), (9.6, 1250, .15, .5)) for e in echo(at, drop(f), g, p)])
    # Ледяная планета: ветер и звон льдинок.
    air('ice_planet', 14, [(320, 1100, .5, 7), (1300, 3000, .15, 3.5)], [(at, bell(note(n), 1.2, 1.5), .035, p) for at, n, p in ((1.5, 103, -.6), (1.7, 108, -.4), (6.2, 100, .5), (9.8, 105, .1), (10.0, 110, .3))])
    # Вулкан: низкий рокот, бульканье лавы и треск.
    blub = lambda f: sine(f * (1 + .8 * (t_(.2) / .2) ** 1.5), .2) * decay(.2, 12, .01)
    air('volcano_city', 12, [(28, 110, .9, 6), (110, 330, .24, 3)], [(at, blub(f), .16, p) for at, f, p in ((.6, 95, -.3), (1.0, 120, .1), (3.8, 84, .5), (6.1, 105, -.5), (6.4, 132, -.2), (9.3, 90, .3))]
        + [(at, filt(noise(.02), 1500, 7000) * decay(.02, 190, .0005), .10, r.uniform(-.7, .7)) for at in np.sort(r.uniform(0, 11.5, 26))])
    # Под водой: приглушённая толща и пузыри.
    air('underwater', 12, [(40, 260, .8, 6), (260, 620, .18, 4)], [(s + k * .09, drop(430 + 70 * (k % 4) + 20 * i, .09), .055, p + k * .1) for i, (s, n, p) in enumerate(((.9, 5, -.6), (4.4, 7, .2), (8.1, 4, -.2), (10.3, 6, .4))) for k in range(n)])
    # Станция: вентиляция и тихие приборы.
    hum = lambda d: (sine(100, d) + sine(150, d) * .5 + sine(200, d) * .3)
    air('space_station', 12, [(60, 420, .5, 0), (900, 2400, .06, 4)], [(0, hum(12), .035, 0)] + [(at, sine(f, .08) * adsr(.08, .005, 0, 1, .03), .022, p) for at, f, p in ((1.2, 1400, .6), (1.4, 1400, .6), (5.3, 1050, -.6), (8.8, 1750, .3), (9.0, 1400, .3), (9.2, 1750, .3))])
    # Кристальная галактика: звёздный звон и мягкий ветер.
    air('crystal_galaxy', 14, [(200, 700, .4, 7), (2600, 6000, .07, 3.5)], [(at, bell(note(n), 1.6, 1.2), .030, p) for at, n, p in zip(np.sort(r.uniform(0, 13, 15)), r.choice((84, 87, 89, 92, 96, 99, 101, 104), 15), r.uniform(-.7, .7, 15))])
    # Измерение бесконечности: глубокий тон и обратные всплески.
    back = lambda n: (bell(note(n), 1.8, .8))[::-1]
    deep = lambda d: sine(55, d) + sine(82.5, d) * .5 + sine(110, d) * .3
    air('infinity', 12, [(40, 240, .5, 6), (700, 2200, .08, 4)], [(0, deep(12), .08, 0), (.8, back(81), .05, -.6), (4.6, back(88), .04, .6), (8.3, back(76), .05, 0)])


ALL = {f.__name__: f for f in (night_city, monster_forest, underground, ice_planet, volcano_city, underwater, space_station, crystal_galaxy, infinity, airs)}
