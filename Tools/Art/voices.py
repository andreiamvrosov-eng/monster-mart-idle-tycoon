"""Голоса гостей: короткие возгласы, у каждого покупателя свой. Запуск вместе со всеми звуками: python3 audio.py voices"""
import numpy as np
from audio import (SR, PI2, t_, note, phase, sine, tri, additive, saw, noise, filt, adsr, decay, mix, room, save, bell, pluck, sweep, jingle, horn)
import audio

VOWEL = dict(a=((750, 1), (1200, .6), (2600, .2)), o=((480, 1), (850, .6), (2500, .12)), u=((330, 1), (750, .4), (2300, .08)),
             e=((480, 1), (1900, .5), (2600, .25)), i=((300, 1), (2300, .5), (3000, .25)), r=((500, 1), (1350, .6), (1700, .4)))


def voice(f, d, v='a', rough=0., br=26, a=.03, r=.1, vib=0., breath=0.):
    """Возглас: f — высота (число, пара «от и до» или опорные точки), v — гласные, которые плавно сменяют друг друга, rough — хрипота."""
    t = t_(d)
    f = np.interp(t / d, np.linspace(0, 1, len(f)), f) if isinstance(f, (tuple, list)) else np.full(len(t), float(f))
    f = f + vib * np.sin(PI2 * 6.3 * t) * np.minimum(t / (d * .4), 1)
    x = saw(f, d, br)
    if rough:
        x = x * (1 - rough * .5 * (1 + np.sin(PI2 * phase(f / 3, len(t))))) + x * filt(noise(d), None, 90) * rough * 3
    y = np.zeros(len(t))
    for k, c in enumerate(v):
        w = np.ones(len(t)) if len(v) == 1 else np.clip(1 - np.abs(t / d * (len(v) - 1) - k), 0, 1)
        y += sum(filt(x, h * .86, h * 1.16) * g for h, g in VOWEL[c]) * w
    if breath:
        y += filt(noise(d), 500, 3200) * breath * np.abs(y).max()
    return y * adsr(d, a, 0, 1, r)


def put(name, x, size=.3, wet=.12, peak=.48, tone=5200):
    save('voice_' + name, room(x, size, wet, tone), peak, half=True)


def zap(d=.16, g=1.):
    t = t_(d)
    return filt(np.sign(np.sin(PI2 * (90 + 900 * audio.rng.random(len(t))) * t)) * noise(d), 1200, 9000) * decay(d, 14, .001) * g


def blob(f0, f1, d):
    k = np.sin(np.pi * t_(d) / d) ** 2
    return sine(f0 + (f1 - f0) * k, d) * decay(d, 6 / d * .35, .008)


def meow(f, d):
    return voice((f * .8, f * 1.25, f * 1.15, f * .7), d, 'iau', br=16, a=.05, r=.16, vib=7)


def squeak(f0, f1, d):
    return sine((f0 + (f1 - f0) * t_(d) / d), d) * adsr(d, .008, 0, 1, .03)


def small():
    """Первые миры: малыши и соседи."""
    put('goblin', mix((voice((230, 300), .12, 'e', .4, r=.05), 0, .8), (voice((320, 210), .24, 'a', .5), .13, 1)))
    put('mushroom_man', mix((voice((270, 350), .11, 'o', br=9, r=.05), 0, 1), (voice((350, 250), .2, 'u', br=9), .12, 1)), peak=.44)
    put('bat', mix((squeak(2500, 3500, .07), 0, 1), (squeak(3300, 2500, .06), .09, .8), (squeak(2700, 3700, .09), .18, 1)), peak=.28)
    put('little_alien', mix((sine(900 + 300 * np.sin(PI2 * 9 * t_(.36)), .36) * adsr(.36, .03, 0, 1, .1), 0, 1), (sine(1350 + 300 * np.sin(PI2 * 9 * t_(.36) + 1), .36) * adsr(.36, .03, 0, 1, .1), 0, .3)), .5, .24, .36)
    put('electric_slime', mix((blob(190, 480, .22), 0, 1), (blob(290, 640, .13), .12, .5), (zap(.14), .05, .3)))
    put('night_cat', meow(520, .5), peak=.42)
    put('space_cat', mix((meow(640, .46), 0, 1), *[(bell(note(n), .6, 1.2), .2 + k * .07, .16) for k, n in enumerate((96, 100, 103))]), .6, .24, .42)
    put('snowman', mix((voice((205, 165), .17, 'o', br=12, r=.07), 0, 1), (voice((195, 150), .22, 'o', br=12), .2, .9)))
    put('space_tourist', mix((filt(voice((190, 240), .28, 'ao'), 500, 2400), 0, 1), (sine(2100, .07) * adsr(.07, .003, 0, 1, .01), .33, .1)), .2, .1, .46)
    put('golden_byte', mix(*[((tri(f, .07) * .7 + sine(f * 2, .07) * .2) * adsr(.07, .004, 0, 1, .02), k * .085, .8) for k, f in enumerate((780, 1040, 1400))], *[(bell(note(n), .7, 1.2), .1 + k * .07, .3) for k, n in enumerate((91, 96, 100))]), .4, .18, .42)
    t = t_(.5)
    f = np.interp(t / .5, (0, .25, .6, 1), (1250, 1760, 1680, 1400)) + 16 * np.sin(PI2 * 6 * t)
    put('invisible_millionaire', (sine(f, .5) + filt(noise(.5), 1200, 2600) * .12) * adsr(.5, .04, 0, 1, .12), .5, .2, .3)


def heavy():
    """Крупные и каменные: низко и хрипло."""
    gravel = lambda d: filt(noise(d), 120, 900) * np.abs(filt(noise(d), None, 40)) * 14
    put('stone_monster', mix((voice((66, 54), .5, 'o', .8), 0, 1), (gravel(.45) * adsr(.45, .05, 0, 1, .2), 0, .25)), peak=.6)
    put('sand_monster', mix((voice((92, 74), .46, 'a', .7), 0, .9), (filt(noise(.5), 1800, 6500) * np.sin(np.pi * t_(.5) / .5) ** 1.4, 0, .22)))
    put('ice_monster', mix((voice((98, 80), .46, 'o', .6), 0, 1), *[(bell(note(n), .7, 1.4), .06 + k * .05, .14) for k, n in enumerate((96, 103, 99))]), .5, .2, .55)
    cr = mix(*[(filt(noise(.02), 1500, 8000) * decay(.02, 180, .0005), s, g) for s, g in zip(np.sort(audio.rng.uniform(0, .45, 14)), audio.rng.uniform(.2, .7, 14))])
    put('fire_monster', mix((voice((112, 84), .46, 'a', .7), 0, 1), (cr, 0, .35), (filt(noise(.5), 300, 1600) * np.sin(np.pi * t_(.5) / .5), 0, .18)), peak=.55)
    put('diamond_golem', mix((voice((78, 62), .5, 'o', .5), 0, 1), *[(bell(note(n), .8, 1.5), .08 + k * .06, .16) for k, n in enumerate((98, 105, 110))]), .5, .2, .58)
    put('golden_monster', mix((voice((124, 100), .36, 'a', .4), 0, 1), (jingle(9), .12, 1.1)), peak=.52)
    put('magnet_monster', additive(176 + 12 * np.sin(PI2 * 7 * t_(.5)), .5, [(1, 1, 3), (2.4, .6, 4), (3.9, .3, 6)]) * (.55 + .45 * np.sin(PI2 * 14 * t_(.5))) * adsr(.5, .02, 0, 1, .2), .4, .2, .48)
    door = mix((sine(120 * np.exp(-t_(.16) * 12) + 60, .16) * decay(.16, 22), 0, 1), (filt(noise(.05), 300, 2400) * decay(.05, 70, .001), 0, .5))
    put('living_fridge', mix((door, 0, 1), ((sine(100, .5) + sine(200, .5) * .5) * adsr(.5, .08, 0, 1, .2), .05, .28), *[(bell(note(n), .3, 1.3), .07 + k * .035, .12) for k, n in enumerate((93, 97, 94))]), .3, .14, .52)
    sq = lambda f, d: sum(filt(np.sign(sine(f, d)), h * .85, h * 1.2) * g for h, g in VOWEL['o']) * adsr(d, .006, 0, 1, .03)
    put('huge_robot', mix((sq(131, .15), 0, 1), (sq(98, .15), .18, 1), (sq(165, .24), .36, 1)), .4, .18, .58)
    put('slime_king', mix((blob(110, 300, .34), 0, 1), (blob(160, 420, .2), .2, .6), (blob(240, 620, .12), .36, .4), (voice((95, 80), .3, 'o'), .05, .4)), peak=.58)
    put('planet_eater', mix((voice((62, 48), .7, 'ou', .5), 0, 1), (sine(170 * np.exp(-t_(.3) * 9) + 45, .3) * decay(.3, 9), .52, .9)), .7, .24, .66, 2600)
    clunk = sine(130 * np.exp(-t_(.14) * 12) + 64, .14) * decay(.14, 26)
    put('giant_register', mix((clunk, 0, 1), (bell(note(79), .9, 1.1), .08, .7), (bell(note(86), .8, 1), .1, .4), (clunk, .24, .7)), .4, .16, .58)


def beasts():
    """Звери, драконы и хозяева ночи."""
    put('vampire', voice((175, 190, 138), .55, 'ea', .12, vib=7), .7, .28, .5)
    put('werewolf', voice((250, 430, 520, 500, 400), 1.0, 'auou', .1, br=14, a=.08, r=.3, vib=6), .9, .34, .46)
    put('dragon', voice((160, 190, 96), .62, 'ao', .7, br=34, r=.2, breath=.22), .6, .22, .62)
    put('ancient_dragon', voice((104, 130, 62), .95, 'aou', .8, br=38, a=.06, r=.35, breath=.25), .9, .28, .7)
    put('space_pirate', voice((150, 170, 118), .52, 'ar', .35), .4, .16, .52)
    put('witch', mix(*[(voice((f, f * .88), .085, 'e' if k % 2 else 'a', .15, br=18, a=.008, r=.03), k * .105, 1 - k * .1) for k, f in enumerate((470, 540, 510, 470, 420))]), .5, .22, .44)
    cl = lambda f: additive(f, .04, [(1, 1, 70), (2.7, .6, 90), (5.2, .3, 120)]) * decay(.04, 24, .0005)
    put('mech_spider', mix(*[(cl(1500 + 260 * (k % 3)), s, .8) for k, s in enumerate((0, .07, .13, .18, .22, .255, .285))], (squeak(700, 1500, .14) * .5, .3, .3)), peak=.4)
    t = t_(1.5)
    f = np.interp(t / 1.5, (0, .3, .55, 1), (190, 340, 300, 170)) + 5 * np.sin(PI2 * 4 * t)
    put('space_whale', additive(f, 1.5, [(1, 1, 0), (2, .35, 0), (3, .12, 0)]) * np.sin(np.pi * t / 1.5) ** .9, 1.6, .5, .5, 3200)


def cosmic():
    """Повелители и загадки: космос, время, ошибки."""
    t = t_(.62)
    f = np.interp(t / .62, (0, .28, .32, .62, .68, 1), (590, 590, 880, 880, 740, 740)) + 14 * np.sin(PI2 * 6.5 * t)
    put('alien', (sine(f, .62) + sine(f * 2, .62) * .12) * adsr(.62, .05, 0, 1, .16), .8, .3, .38)
    buzz = filt(np.sign(sine(100, .55)) * (.5 + .5 * np.sin(PI2 * 23 * t_(.55))), 300, 4200) * adsr(.55, .02, 0, 1, .15)
    put('electric_titan', mix((voice((72, 58), .6, 'o', .6), 0, 1), (buzz, .02, .16), (zap(.2), .2, .25)), .5, .18, .62)
    put('lightning_lord', mix((zap(.28, 1.4), 0, .7), (sine(190 * np.exp(-t_(.3) * 8) + 50, .3) * decay(.3, 9), .01, .8), (voice((104, 88), .4, 'a', .35), .12, .7)), .7, .24, .6)
    tick = lambda f: additive(f, .05, [(1, 1, 70), (2.3, .5, 90)]) * decay(.05, 30, .0005)
    put('time_lord', mix((tick(1500), 0, .6), (tick(1100), .16, .6), (tick(1500), .32, .6), (bell(note(74), 1.0, .9), .34, .5), (voice((146, 138), .45, 'o', br=14), .34, .5)), .8, .3, .46)
    put('intergalactic_emperor', mix((horn(note(55), .24, 1700, .06), 0, .8), (horn(note(60), .6, 1900), .22, 1), (horn(note(64), .6, 1900), .22, .6)), .8, .28, .5)
    sw = mix((bell(note(81), .8, 1.1), 0, .7), (bell(note(88), .8, 1.1), .08, .5), (sweep(2600, 500, .6), 0, .4))[::-1]
    put('portal_king', mix((sw, 0, 1), (voice((120, 150), .3, 'o', .2), .5, .6)), .7, .26, .5)
    put('infinity_guardian', sum(voice(f, .95, 'oa', br=18, a=.16, r=.35, vib=3) for f in (130.8, 164.8, 196, 261.6, 329.6)), 1.2, .4, .5)
    put('crystal_titan', mix(*[(bell(note(n), 1.3, 1.3), k * .03, .6) for k, n in enumerate((60, 67, 72, 79, 88))]), 1.0, .32, .54)
    x = voice((118, 96), .6, 'ao', .2)
    put('dimension_lord', x * np.sin(PI2 * 37 * t_(.6)) + x * np.sin(PI2 * 223 * t_(.6)) * .6, .8, .3, .56)
    t = t_(.95)
    put('living_black_hole', mix((sine(300 * 2 ** (-t / .95 * 3.2), .95) * np.sin(np.pi * t / .95) ** .6, 0, 1), (sweep(3000, 90, .95, steps=18), 0, .5)), .9, .28, .66, 3000)
    r = np.random.default_rng(404)
    gl = mix(*[(np.round(tri(float(f), d) * 3) / 3 * adsr(d, .001, 0, 1, .004), s, .7) for f, d, s in zip(r.choice((220, 330, 440, 880, 1320, 1760, 2640), 11), r.uniform(.02, .07, 11), np.sort(r.uniform(0, .42, 11)))])
    put('reality_glitch', gl, .2, .08, .36)
    bits = np.repeat(r.choice((1200, 2200), 46), int(.01 * SR)).astype(float)
    put('unknown_404', mix((sine(bits, len(bits) / SR) * adsr(len(bits) / SR, .004, 0, 1, .03), 0, .8), (filt(noise(.3), 1800, 4200) * adsr(.3, .01, 0, 1, .05), .46, .3), (voice((90, 70), .3, 'u', .5), .46, .6)), .2, .08, .38)
    put('upside_down', voice((240, 300, 180), .42, 'aoe')[::-1], .3, .14, .46)
    br = lambda n, d: filt(saw(note(n), d, 14), None, 3600) * adsr(d, .014, .05, .8, .1)
    put('master_of_shops', mix((br(67, .14), 0, .6), (br(72, .14), .14, .6), (br(76, .6), .28, .6), (br(72, .6), .28, .5), (br(60, .6), .28, .6), (jingle(10), .32, 1)), .7, .24, .56)


ALL = dict(small=small, heavy=heavy, beasts=beasts, cosmic=cosmic)
