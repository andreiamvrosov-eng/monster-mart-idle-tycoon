"""Музыка ролика: 16 тактов по 128 ударов в минуту, ровно 30 секунд. Мелодия — та же, что играет в магазине, только быстрее и громче.
Каждая сцена ролика начинается на сильной доле, план сцен лежит в trailer.py. Запуск: python3 trailer_music.py выход.wav"""
import os
import sys
import numpy as np
import soundfile as sf
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Art'))
from audio import SR, PI2, t_, note, sine, saw, noise, filt, decay, adsr, bell, marimba, pluck, horn, sweep, loop_reverb
from music import Song, warm, strings, choir, glass, kalimba, soft_bass, synth, lead, tom

BPM, BEATS, SECONDS = 128, 64, 30.0
_ = None


def kick():
    return sine(130 * np.exp(-t_(.30) * 22) + 47, .30) * decay(.30, 11, .001) + filt(noise(.30), 1800, 7000) * decay(.30, 190, .0005) * .22


def clap():
    x = filt(noise(.24), 950, 7200)
    t = t_(.24)
    return x * (sum(np.exp(-np.abs(t - d) * 420) for d in (.004, .014, .024)) * .55 + np.exp(-np.maximum(t - .030, 0) * 26) * (t > .030)) * np.minimum((.24 - t) / .02, 1)


def hat(k=70.):
    return filt(noise(.12), 7200, 15000) * decay(.12, k, .001)


def crash(d=2.6, k=1.9):
    return filt(noise(d), 2600, 14500) * decay(d, k, .002)


def boom(f=120, d=1.5, k=3.2):
    return sine(f * np.exp(-t_(d) * 6) + 31, d) * decay(d, k, .002) + filt(noise(d), 40, 260) * decay(d, 8, .002) * .8


def riser(d, hi=9000):
    return sweep(260, hi, d, steps=20) * (t_(d) / d) ** 2.2


def wide(f, d, hi=4200, a=.006, r=.06):
    """Яркий расстроенный синтезатор: пила в несколько голосов."""
    x = sum(saw(f * k, d, 22) for k in (.992, .996, 1, 1.0045, 1.0085))
    return filt(x, 180, hi) * adsr(d, a, .12, .62, r) * .34


def brass(f, d, hi=2600):
    return horn(f, d, hi, .07) + horn(f * 1.004, d, hi, .07)


CHORDS = {'Am': (45, (57, 60, 64, 69)), 'F': (41, (57, 60, 65, 69)), 'C': (48, (55, 60, 64, 67)), 'G': (43, (55, 59, 62, 67)), 'E': (40, (56, 59, 62, 64)), 'Dm': (38, (57, 62, 65, 69))}
M1 = [[76, _, 79, 76, _, 72, 74, _], [72, _, _, 69, _, 72, 74, 76]]
M2 = [[76, _, 79, 81, _, 79, 76, _], [81, _, 79, _, 76, 74, _, 72]]


def compose():
    s, d = Song(BPM, 18), Song(BPM, 18)     # мелодия и ударные отдельно: под бочку мелодия чуть приседает
    K, C, H, O = kick(), clap(), hat(), hat(16.)
    hits = []

    def drum(x, beat, g, pan=0.):
        d.put(x, 0, beat, g, pan)
        if x is K:
            hits.append(beat)

    def tune(tool, n, length, beat, g, pan=0., **kw):
        s.play(tool, n, length, 0, beat, g, pan, **kw)

    def hit(beat, chord, g=1.):
        """Большой удар: тарелка, бас, медь и хор."""
        bass, v = CHORDS[chord]
        drum(crash(), beat, .17 * g, .15)
        drum(boom(), beat, .62 * g)
        for n in v:
            tune(brass, n, 1.1, beat, .055 * g, (n - 63) * .05)
            tune(brass, n + 12, .7, beat, .026 * g, (63 - n) * .05)
        tune(soft_bass, bass - 12, 1.6, beat, .30 * g)

    def groove(start, length, chord, lift=0, full=True):
        bass, v = CHORDS[chord]
        for k in range(length):
            b = start + k
            drum(K, b, .80)
            if k % 2:
                drum(C, b, .30, .06)
            drum(O, b + .5, .085, -.22)
            if full:
                for q in (.25, .5, .75):
                    drum(H, b + q, .050, .3)
        # Бас прыгает в октаву между ударами бочки.
        for k in range(length * 2):
            b = start + k * .5
            tune(synth, bass + (0 if k % 2 == 0 else 12), .5, b, .20 if k % 2 else .15, hi=1100, k=6.)
            tune(soft_bass, bass - (0 if bass < 42 else 12), .46, b, .17 if k % 2 else .10)
        for k in range(length * 4):
            n = v[(0, 2, 3, 1, 2, 3, 1, 2)[k % 8]] + 12 + lift
            tune(marimba, n, .9, start + k * .25, .060 if k % 4 else .085, .55 * np.sin(k * 1.3))
        for n in v:
            tune(warm, n, length + .4, start, .020, (n - 63) * .05, a=.05, r=.3)

    def stabs(beats, chord, g=.05):
        for b in beats:
            for n in CHORDS[chord][1]:
                tune(brass, n + 12, .30, b, g, (n - 63) * .05)

    def song(rows, start, g, up=0, tools=(pluck, bell)):
        seq = [(start + i * 4 + k * .5, n) for i, row in enumerate(rows) for k, n in enumerate(row) if n is not None]
        for i, (b, n) in enumerate(seq):
            hold = min(1.6, (seq[i + 1][0] if i + 1 < len(seq) else b + 1.2) - b)
            for tool in tools:
                tune(tool, n + up, max(.6, hold + .25), b, g * (1 if tool is not bell else .62), -.08)
            tune(bell, n + up, .9, b + .75, g * .20, .5)

    # 0–4. Великан: удар, хор, барабаны издалека.
    hit(0, 'Am', 1.15)
    for n in (45, 52, 57, 60, 64, 69):
        tune(choir, n, 3.5, 0, .040, (n - 58) * .04, a=.05, r=.5)
    for b, f in ((1.5, 72), (2, 72), (2.5, 84), (3, 96), (3.25, 96), (3.5, 110), (3.75, 124)):
        drum(tom(f), b, .42, .2)
    d.put(riser(60 / BPM * 1.5, 7000), 0, 2.5, .12)
    # 4–8. Тёмный гараж: музыкальная шкатулка и тиканье, в конце разгон.
    for k, n in enumerate(M1[0]):
        if n is not None:
            tune(bell, n, 1.5, 4 + k * .5, .105, -.1)
            tune(kalimba, n - 12, 1.2, 4 + k * .5, .07, .2)
    for n in (57, 64, 72):
        tune(warm, n, 3.6, 4, .030, (n - 64) * .04)
    for k in range(6):
        drum(hat(120), 4 + k * .5, .06 if k % 2 == 0 else .035, -.3 if k % 2 else .3)
    for k in range(8):
        drum(C, 7 + k * .125, .05 + .022 * k, .1)
    d.put(riser(60 / BPM * 2), 0, 6, .16)
    # 8–16. Первые продажи.
    hit(8, 'Am', .7)
    groove(8, 4, 'Am')
    groove(12, 4, 'F')
    song(M1, 8, .125)
    # 16–24. Магазин растёт: каждый удар — ступенька вверх.
    for k, n in enumerate((72, 74, 76, 77, 79, 81, 83, 84)):
        b, chord = 16 + k, ('C', 'G', 'C', 'F', 'C', 'F', 'G', 'C')[k]
        bass, v = CHORDS[chord]
        drum(K, b, .85)
        drum(C, b, .18 + .02 * k)
        drum(crash(.9, 6), b, .05 + .008 * k, .2)
        for q in ((.5,) if k < 4 else (.25, .5, .75)):
            drum(C if k >= 6 else H, b + q, .05 + .012 * k, -.2)
        tune(soft_bass, bass - 12 if bass > 42 else bass, .8, b, .24)
        for m in (n, n + 4 if n in (72, 77, 79, 84) else n + 3, n + 7):
            tune(brass, m - 12, .55, b, .050 + .004 * k, (m - 80) * .04)
            tune(bell, m, 1.1, b, .060 + .006 * k, (80 - m) * .05)
            tune(wide, m - 12, .5, b, .05 + .01 * k, 0, hi=2200 + 350 * k)
    d.put(riser(60 / BPM * 4, 11000), 0, 20, .17)
    # 24–32. Гости: мелодия выше, на 28-м ударе общий кадр.
    hit(24, 'Am', .6)
    groove(24, 4, 'Am')
    hit(28, 'F', .75)
    groove(28, 4, 'F')
    song(M2, 24, .125)
    stabs((28.75, 29.5, 30.75, 31.5), 'F', .030)
    # 32–36. Команда: ровная машинная дробь.
    groove(32, 4, 'C', 12)
    for k in range(16):
        tune(synth, (60, 72, 67, 72, 64, 72, 67, 76)[k % 8] + (12 if k >= 8 else 0), .3, 32 + k * .25, .10, .4 * (-1) ** k, hi=3600, k=12.)
    stabs((32, 32.75, 33.5, 34, 34.75, 35.5), 'C', .040)
    for k in range(4):
        drum(C, 35 + k * .25, .10 + .05 * k)
    d.put(riser(60 / BPM * 2), 0, 34, .15)
    # 36–44. TURBO: всё сразу.
    for start, length, chord in ((36, 4, 'F'), (40, 2, 'G'), (42, 2, 'E')):
        if start != 42:
            hit(start, chord, .8)
        groove(start, length, chord, 12)
        for n in CHORDS[chord][1]:
            for k in range(length * 2):
                tune(wide, n + 12, .46, start + k * .5, .085 if k % 2 else .045, (n - 62) * .07)
    song([[77, _, 81, _, 84, 81, _, 84], [86, _, 83, 86, 88, _, _, _]], 36, .150, 0, (lead, pluck, bell))
    for k in range(8):
        drum(C, 43 + k * .125, .10 + .035 * k)
    d.put(riser(60 / BPM * 3, 12000), 0, 41, .22)
    # 44–52. Тишина, шаги, великан снимает крышу.
    for k in range(4):
        drum(boom(95 + 9 * k, 1.1, 4.2), 44 + k, .62 + .10 * k)
    for n in (33, 40, 45, 46):
        s.play(strings, n, 4, 0, 44, .050, (n - 40) * .07, a=1.5, r=.05, hi=900)
    d.put(riser(60 / BPM * 2, 6000), 0, 46, .16)
    hit(48, 'Am', 1.25)
    for n in (45, 52, 57, 60, 64, 69, 76):
        tune(choir, n, 3.8, 48, .042, (n - 60) * .04, a=.03, r=.4)
    for b, n in ((48, 33), (48.75, 33), (49.5, 36), (50, 38), (50.75, 36), (51.5, 31)):
        for o in (12, 24):
            tune(brass, n + o, .62, b, .16 if o == 12 else .09, hi=1700)
        tune(soft_bass, n, .7, b, .26)
    for b in (48, 48.75, 50, 50.75):
        drum(K, b, .85)
    for b in (49, 51):
        drum(C, b, .36)
        drum(tom(95), b, .30)
    for k in range(4):
        drum(C, 51.5 + k * .125, .10 + .05 * k)
    # 52–56. Миры: на каждый удар новый аккорд.
    for k, chord in enumerate(('Am', 'C', 'F', 'G')):
        hit(52 + k, chord, .55)
        groove(52 + k, 1, chord, 12)
        for n in CHORDS[chord][1]:
            tune(wide, n + 12, .8, 52 + k, .075, (n - 62) * .07)
    song([[81, _, 84, _, 81, _, 86, 88]], 52, .135, 0, (lead, pluck, bell))
    # 56–60. Секреты: стекло и звон, потом последний разгон.
    for k in range(8):
        tune(glass, (76, 80, 83, 86, 88, 86, 83, 80)[k], 1.2, 56 + k * .25, .055, .5 * np.sin(k), a=.01, r=.5)
        tune(bell, (76, 80, 83, 86, 88, 92, 95, 98)[k], 1.3, 56 + k * .25, .045, -.5 * np.sin(k))
    for n in (52, 59, 64, 68):
        tune(warm, n, 4, 56, .034, (n - 60) * .05, a=.1)
    drum(boom(90, 1.2, 4), 58, .5)
    for k, n in enumerate((83, 88, 92, 95, 100)):
        tune(bell, n, 1.8, 58 + k * .0625, .085, -.4 + .2 * k)
    for k in range(8):
        drum(C, 59 + k * .125, .06 + .035 * k)
        drum(K, 58 + k * .25, .30 + .06 * k)
    d.put(riser(60 / BPM * 2, 12000), 0, 58, .20)
    # 60–64. Название: мелодия приходит в до мажор.
    hit(60, 'C', 1.25)
    for b in (60, 60.75, 61.5):
        drum(K, b, .85)
    drum(C, 61, .32)
    drum(crash(), 61.5, .10, -.2)
    for b, n in ((60, 79), (60.5, 76), (60.75, 79), (61.5, 84)):
        for tool, g in ((pluck, .16), (bell, .11), (lead, .09)):
            tune(tool, n, 2.3 if n == 84 else .7, b, g)
    for n in (48, 55, 60, 64, 67, 72):
        tune(wide, n, 1.3, 60, .07, (n - 62) * .05, r=.3)
        tune(choir, n, 3, 60, .032, (n - 62) * .05, a=.03, r=1.4)
        tune(warm, n, 3.4, 61.5, .035, (n - 62) * .05, a=.02, r=1.6)
    tune(soft_bass, 36, 3, 61.5, .28)

    duck = np.ones(len(s.buf))
    t = np.arange(len(duck)) / SR
    for b in hits:
        i = int(b * s.b * SR)
        duck[i:] = np.minimum(duck[i:], 1 - .5 * np.exp(-(t[i:] - t[i]) * 9))
    x = loop_reverb(s.buf, 1.3, .20, 5200) * duck[:, None] * 1.3 + loop_reverb(d.buf, .5, .06, 6000)
    # Телефон почти не играет низ: убавляем его, а голоса и тарелки выводим вперёд.
    hz = np.fft.rfftfreq(len(x), 1 / SR)
    tone = 10 ** ((-6.5 / (1 + (hz / 170) ** 2.5) + 2.5 / (1 + (900 / np.maximum(hz, 1)) ** 2) + 3.5 / (1 + (4200 / np.maximum(hz, 1)) ** 3)) / 20) * (1 / (1 + (28 / np.maximum(hz, .1)) ** 6))
    x = np.fft.irfft(np.fft.rfft(x, axis=0) * tone[:, None], len(x), axis=0)
    x = x[:int(SECONDS * SR)]
    x -= x.mean(0)
    x = np.tanh(x / np.percentile(np.abs(x), 99.7) * .95)
    end = int(.55 * SR)
    x[-end:] *= np.linspace(1, 0, end)[:, None] ** 1.4
    return x / np.abs(x).max() * .9


if __name__ == '__main__':
    x = compose()
    sf.write(sys.argv[1], x.astype(np.float32), SR, subtype='PCM_16')
    b = 60 / BPM * SR
    for a, z in ((0, 4), (4, 8), (8, 16), (16, 24), (24, 32), (32, 36), (36, 44), (44, 48), (48, 52), (52, 56), (56, 60), (60, 64)):
        part = x[int(a * b):int(z * b)]
        f = np.abs(np.fft.rfft(part.mean(1))) ** 2
        hz = np.fft.rfftfreq(len(part), 1 / SR)
        low, mid, high = (f[(hz >= p) & (hz < q)].sum() for p, q in ((20, 200), (200, 2500), (2500, 16000)))
        print('доли %2d–%2d: СКЗ %.3f, пик %.2f, низ %2.0f%%, середина %2.0f%%, верх %2.0f%%' % (a, z, np.sqrt((part ** 2).mean()), np.abs(part).max(), *(100 * v / (low + mid + high) for v in (low, mid, high))))
