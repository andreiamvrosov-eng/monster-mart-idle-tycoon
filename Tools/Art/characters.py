"""Персонажи Monster Mart. Запуск: python3 characters.py [имя ...]"""
import sys
from mm.geo import *
from mm.char import *
from mm.bake import Model


def zombie():
    m = Model('zombie')
    skin, dark = '#8BE364', '#4FA848'
    m.bone('hips', 'root', (0, .40, 0)).bone('body', 'hips', (0, .44, 0)).bone('head', 'body', (0, .80, 0))
    m.bone('brain', 'head', (0, 1.28, -.02))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .215, .735, 0)).bone('hand' + n, 'arm' + n, (s * .245, .575, 0))
        m.bone('leg' + n, 'hips', (s * .105, .38, 0))

    # Голова: большая приплюснутая, с щеками, ушами и отверстием под мозги.
    def base(p):
        d = s_ell(p, (0, 1.06, 0), (.375, .315, .33))
        d = smin(d, s_ell(p, (0, .955, .075), (.27, .165, .24)), .10)
        q = p * np.array([1, 1, 1], F)
        d = smin(d, s_ball(q, (0, 1.015, .335), .034), .035)
        return d

    def head(p):
        d = base(p)
        x = np.abs(p[:, 0])
        q = np.stack([x, p[:, 1], p[:, 2]], 1)
        ear = s_ell(q, (.385, 1.06, -.02), (.075, .095, .045))
        d = smin(d, ear, .035)
        d = smax(d, -s_ball(p, (-.455, 1.125, 0), .042), .012)      # надкушенное ухо
        d = smax(d, -s_ell(p, (0, 1.40, -.02), (.232, .135, .222)), .022)  # чаша под мозги
        return d
    hm = sdf(head, (-.5, .72, -.4), (.5, 1.42, .42), .016, 1500)
    hm.color(lambda v, n: mix(mix(hexc(dark), hexc(skin), smooth(.80, 1.12, v[:, 1])), hexc('#B8F58A'), smooth(1.10, 1.36, v[:, 1]) * .55)).gloss(.32).bone('head')
    blush = np.exp(-((np.abs(hm.v[:, 0]) - .245) / .055) ** 2 - ((hm.v[:, 1] - .955) / .045) ** 2) * (hm.v[:, 2] > 0)
    hm.c = mix(hm.c, hexc('#D9E26A'), blush * .7)
    m.add(hm)
    # Глаза разного размера.
    for s, r, c, l in ((1, .098, (.135, 1.115, .262), 34), (-1, .122, (-.142, 1.105, .248), 22)):
        b, p = eye(s, c, r, look=(-s * .10, -.02), pr=.42, lid=l, skin='#74CB57')
        for x in b:
            m.bone(*x)
        m.add(*p)
    m.add(*smile(base, (.015, .945, .30), .24, .085, teeth=((-.055, .042, .036, True), (.062, .034, .028, False)), tongue='#C2477E'))
    m.add(*stitches(head, (.17, 1.27, .20), (.33, 1.12, .14), 4))
    m.add(*stitches(base, (-.30, .93, .16), (-.20, .885, .235), 3, w=.036))

    # Желейные мозги.
    def brain(p):
        q = p - np.array([0, 1.335, -.02], F)
        d = s_ell(p, (0, 1.335, -.02), (.205, .125, .195))
        w = np.sin(26 * q[:, 0] + 5 * np.sin(17 * q[:, 2]) + 3 * np.sin(21 * q[:, 1])) * np.sin(23 * q[:, 2] + 5 * np.sin(15 * q[:, 0]))
        d = d - .013 * np.tanh(w * 2.2)
        return smax(d, -(np.abs(q[:, 0]) - .006 - .02 * np.clip(q[:, 1] * 3, 0, 1)), .025) if False else smin(d, d, .01) + .016 * np.exp(-(q[:, 0] / .016) ** 2)
    m.add(sdf(brain, (-.24, 1.19, -.24), (.24, 1.49, .2), .0105, 900).color(lambda v, n: mix(hexc('#E0508F'), hexc('#FF9CCB'), smooth(1.30, 1.46, v[:, 1]))).gloss(.88).bone('brain'))

    # Тело: живот, рваная футболка с полосами, шорты.
    def torso(p):
        return smin(s_ell(p, (0, .575, .012), (.198, .20, .168)), s_ell(p, (0, .725, 0), (.175, .12, .135)), .07)
    m.add(sdf(lambda p: torso(p) + .006, (-.25, .36, -.22), (.25, .86, .22), .018, 360).color(dark).gloss(.3).bone('body'))

    def shirt(p):
        a = np.arctan2(p[:, 0], p[:, 2])
        z = .455 + .030 * np.abs(((a * 7 / np.pi) % 2) - 1) + .022 * np.sin(a * 3 + 1)
        d = np.abs(torso(p) - .012) - .012
        d = smax(d, z - p[:, 1], .008)
        d = smax(d, p[:, 1] - .815, .01)
        return smax(d, -(ln((p - np.array([.10, .60, .19], F)) * np.array([1, 1.3, .6], F)) - .040), .008)   # дырка
    for k in range(5):
        y0, y1 = .42 + k * .083, .42 + (k + 1) * .083
        band = lambda p, y0=y0, y1=y1: np.maximum(shirt(p), np.maximum(y0 - p[:, 1], p[:, 1] - y1))
        m.add(sdf(band, (-.27, y0 - .02, -.24), (.27, y1 + .02, .24), .0125, 520).color('#F4EEFF' if k % 2 else '#8E6BF0').gloss(.16).bone('body'))
    m.add(sdf(lambda p: smax(smin(s_ell(p, (0, .44, .005), (.192, .115, .165)), s_ell(p, (0, .40, .005), (.17, .09, .15)), .03), p[:, 1] - .475, .01), (-.25, .28, -.22), (.25, .5, .22), .015, 420).color('#5B3CC4').shade().gloss(.2).bone('hips'))

    for s, n in ((1, 'R'), (-1, 'L')):
        x = s * .215
        # Рукав, плечо, предплечье с кистью.
        m.add(sdf(lambda p: smax(s_cap(p, (x, .735, 0), (s * .238, .62, 0), .066, .078), .628 + .014 * np.sin(p[:, 0] * 95) - p[:, 1], .008), (x - .13, .56, -.12), (x + .13, .84, .12), .013, 260).color('#F4EEFF').gloss(.16).bone('arm' + n))
        m.add(tube([(x + s * .01, .69, 0), (s * .245, .575, 0)], [.05, .046], 10).color(skin).gloss(.32).bone('arm' + n))

        def hand(p):
            d = s_cap(p, (s * .245, .575, 0), (s * .255, .455, .008), .047, .042)
            d = smin(d, s_ell(p, (s * .257, .405, .012), (.048, .056, .042)), .03)
            for k, a in enumerate((-.032, 0, .032)):
                d = smin(d, s_cap(p, (s * .257, .385, .012 + a * .8), (s * .255, .335, .018 + a), .0185, .017), .012)
            return smin(d, s_cap(p, (s * .235, .405, .03), (s * .205, .37, .055), .019, .017), .015)
        m.add(sdf(hand, (s * .25 - .1, .30, -.08), (s * .25 + .1, .64, .10), .0105, 460).color(lambda v, nn: mix(hexc('#6CC654'), hexc(skin), smooth(.36, .55, v[:, 1]))).gloss(.32).bone('hand' + n))
        # Нога: штанина, голень; на одной ноге кед, другая босая.
        lx = s * .105
        m.add(sdf(lambda p: smax(s_cap(p, (lx, .40, 0), (lx * 1.08, .235, .005), .088, .083), .232 + .012 * np.sin(p[:, 0] * 80 + p[:, 2] * 60) - p[:, 1], .008), (lx - .12, .17, -.12), (lx + .12, .5, .12), .014, 260).color('#5B3CC4').shade().gloss(.2).bone('leg' + n))
        m.add(tube([(lx, .27, 0), (lx * 1.05, .09, 0)], .052, 10).color(dark).gloss(.3).bone('leg' + n))
        if s > 0:
            shoe = lambda p: smax(smin(s_ell(p, (lx + .006, .062, .045), (.074, .062, .115)), s_ell(p, (lx, .095, -.012), (.064, .062, .068)), .03), .022 - p[:, 1], .006)
            m.add(sdf(shoe, (lx - .1, 0, -.1), (lx + .1, .18, .19), .0125, 300).color('#FF4267').gloss(.45).bone('leg' + n))
            m.add(sdf(lambda p: np.maximum(np.abs(p[:, 1] - .018) - .016, np.hypot((p[:, 0] - lx - .006) / .72, p[:, 2] - .034) - .122) - .004, (lx - .12, -.01, -.12), (lx + .12, .05, .2), .012, 180).color('#F8FAFC').gloss(.35).bone('leg' + n))
            for k in range(3):
                m.add(tube([(lx - .03, .118 - k * .011, .048 + k * .028), (lx + .006, .126 - k * .013, .052 + k * .028), (lx + .042, .118 - k * .011, .048 + k * .028)], .006, 5).color('#FFFFFF').gloss(.2).bone('leg' + n))
        else:
            def foot(p):
                d = smin(s_ell(p, (lx - .004, .045, .035), (.062, .048, .098)), s_ell(p, (lx, .08, -.01), (.052, .06, .056)), .03)
                for k in range(4):
                    d = smin(d, s_ball(p, (lx - .046 + k * .029, .030, .132 - abs(k - 2.4) * .012), .020 + (.006 if k == 3 else 0)), .010)
                return smax(d, .002 - p[:, 1], .006)
            m.add(sdf(foot, (lx - .1, -.01, -.1), (lx + .1, .16, .18), .011, 380).color(lambda v, nn: mix(hexc(dark), hexc(skin), smooth(.02, .10, v[:, 1]))).gloss(.3).bone('leg' + n))
    m.socket('top', 'head', (0, 1.50, 0)).socket('hold', 'handR', (.255, .37, .05))
    m.save(ao=.32, ground=True)



def limb_bone(a, b, r, knob, seg=8):
    """Косточка: стержень и два утолщения на концах."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    d = (b - a) / max(np.linalg.norm(b - a), 1e-6)
    u = np.cross(d, [0, 0, 1])
    u = u / max(np.linalg.norm(u), 1e-6) * knob * .55
    return join(tube([a, a + (b - a) * .5, b], [r * 1.1, r * .85, r * 1.1], seg), ball(knob, 7, 5).move(*(a + u)), ball(knob, 7, 5).move(*(a - u)), ball(knob, 7, 5).move(*(b + u)), ball(knob, 7, 5).move(*(b - u)))


def skeleton():
    m = Model('skeleton')
    ivory, shade = '#FBF4E4', '#C9B8E0'
    m.bone('hips', 'root', (0, .44, 0)).bone('body', 'hips', (0, .47, 0)).bone('head', 'body', (0, .82, 0)).bone('jaw', 'head', (0, .93, .02)).bone('hat', 'head', (.03, 1.36, -.02)).bone('scarf', 'body', (.09, .775, .10))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .185, .745, 0)).bone('hand' + n, 'arm' + n, (s * .225, .575, 0)).bone('leg' + n, 'hips', (s * .09, .41, 0)).bone('pupil' + n, 'head', (s * .125, 1.085, .27))

    def skull(p):
        d = s_ell(p, (0, 1.13, -.015), (.325, .285, .315))
        d = smin(d, s_ell(p, (0, 1.00, .10), (.20, .13, .20)), .09)
        for s in (1, -1):
            d = smin(d, s_ell(p, (s * .185, 1.00, .175), (.065, .045, .075)), .05)
            d = smax(d, -s_ell(p, (s * .125, 1.085, .335), (.098, .112, .115)), .022)
        d = smax(d, -s_ell(p, (0, .985, .325), (.028, .038, .06)), .012)
        return smax(d, .925 - p[:, 1], .02)
    hm = sdf(skull, (-.4, .86, -.4), (.4, 1.46, .4), .0135, 2100).gloss(.38).bone('head')
    dark = np.maximum(np.exp(-(((np.abs(hm.v[:, 0]) - .125) / .080) ** 4 + ((hm.v[:, 1] - 1.085) / .092) ** 4)), np.exp(-((hm.v[:, 0] / .026) ** 4 + ((hm.v[:, 1] - .985) / .034) ** 4))) * (hm.v[:, 2] > .12)
    hm.c = mix(mix(np.tile(hexc(shade), (len(hm.v), 1)), hexc(ivory), smooth(.88, 1.12, hm.v[:, 1])), hexc('#2A1440'), np.clip(dark * 1.7, 0, 1))
    m.add(hm)
    for s, n in ((1, 'R'), (-1, 'L')):
        m.add(ball(.112, 14, 10).scale(1, 1.12, .55).move(s * .125, 1.085, .222).color('#26123B').gloss(.3).bone('head').noao())
        m.add(ball(.043, 12, 8).scale(1, 1.15, .6).move(s * .118, 1.082, .290).color('#4DEBFF').emit(1.5).noao().bone('pupil' + n))
        m.add(ball(.014, 8, 6).move(s * .118 + .014, 1.100, .315).color('#FFFFFF').emit(2.2).noao().bone('pupil' + n))
    for k in range(-2, 3):
        a = k * .30
        m.add(rbox(.040, .050, .026, .011, 1).rot('y', np.degrees(a)).move(np.sin(a) * .175, .925, .055 + np.cos(a) * .195).color('#FFFFFF').gloss(.6).bone('head'))
        m.add(rbox(.036, .040, .024, .010, 1).rot('y', np.degrees(a)).move(np.sin(a) * .160, .878, .052 + np.cos(a) * .180).color('#F6EEDC').gloss(.6).bone('jaw'))

    def jaw(p):
        d = s_ell(p, (0, .885, .055), (.180, .055, .195))
        d = smax(d, -s_ell(p, (0, .935, .03), (.135, .055, .15)), .015)
        for s in (1, -1):
            d = smin(d, s_cap(p, (s * .165, .885, .01), (s * .185, .965, -.01), .026, .024), .03)
        return d
    m.add(sdf(jaw, (-.26, .80, -.2), (.26, 1.02, .3), .0125, 620).color(ivory).shade(1, .82).gloss(.35).bone('jaw'))
    m.add(tube([(-.20, 1.335, .13), (-.225, 1.29, .175), (-.195, 1.262, .205), (-.215, 1.225, .225)], .0065, 5).color('#8C76A8').gloss(.1).bone('head').noao())

    # Цилиндр набекрень.
    hat = [lathe([(0, 1.355), (.205, 1.350), (.218, 1.362), (.205, 1.376), (.135, 1.380), (.128, 1.395)], 20).color('#2B1A4A').gloss(.35), cyl(.127, .175, .014, 20, r2=.142).move(0, 1.465, 0).color('#2B1A4A').gloss(.35), cyl(.1345, .040, .006, 20, r2=.1365).move(0, 1.407, 0).color('#A855F7').gloss(.5).emit(.12)]
    for h in hat:
        m.add(h.rot('z', -13, (0, 1.36, 0)).rot('x', -7, (0, 1.36, 0)).move(.045, -.012, -.03).bone('hat'))
    # Шея, позвоночник, рёбра, таз.
    for y in (.80, .845):
        m.add(cyl(.036, .036, .012, 10).move(0, y, -.01).color(ivory).gloss(.3).bone('body'))
    m.add(tube([(0, .80, -.04), (0, .66, -.075), (0, .52, -.05), (0, .46, -.02)], .027, 8).color(ivory).shade().gloss(.3).bone('body'))
    for y, w, z in ((.735, .165, .115), (.675, .180, .128), (.615, .165, .118), (.560, .130, .092)):
        a = np.linspace(-np.pi * .5, np.pi * 1.5, 23)
        pts = [(np.cos(t) * w, y - .018 * np.sin(t), np.sin(t) * z + .005) for t in a[:-1]]
        m.add(tube(pts, .0185, 7, closed=True).color(ivory).gloss(.32).bone('body'))
    m.add(rbox(.046, .185, .024, .011, 1).move(0, .665, .125).color(ivory).gloss(.32).bone('body'))
    m.add(tube([(-.19, .765, -.005), (-.09, .782, .055), (0, .772, .075), (.09, .782, .055), (.19, .765, -.005)], .020, 7).color(ivory).gloss(.32).bone('body'))
    pel = lambda p: smax(smax(s_ell(p, (0, .455, 0), (.145, .078, .10)), -s_ell(p, (0, .52, .01), (.095, .06, .08)), .015), -s_ball(p, (0, .40, .09), .042), .02)
    m.add(sdf(pel, (-.2, .33, -.15), (.2, .56, .15), .012, 420).color(ivory).shade().gloss(.3).bone('hips'))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.add(limb_bone((s * .200, .735, 0), (s * .222, .60, 0), .019, .025).color(ivory).gloss(.32).bone('arm' + n))
        m.add(limb_bone((s * .226, .555, 0), (s * .236, .435, .012), .017, .021).color(ivory).gloss(.32).bone('hand' + n))
        m.add(ball(.034, 10, 8).scale(1, 1.05, .75).move(s * .238, .395, .018).color(ivory).gloss(.32).bone('hand' + n))
        for k, dz in enumerate((-.024, 0, .024)):
            m.add(tube([(s * .242, .378, .018 + dz), (s * .248, .345, .022 + dz * 1.2), (s * .240, .312, .030 + dz * 1.2)], [.0125, .012, .0125], 6).color(ivory).gloss(.3).bone('hand' + n))
        m.add(tube([(s * .222, .395, .040), (s * .196, .365, .058)], .0125, 6).color(ivory).gloss(.3).bone('hand' + n))
        m.add(limb_bone((s * .09, .385, 0), (s * .098, .245, .004), .023, .029).color(ivory).gloss(.32).bone('leg' + n))
        m.add(limb_bone((s * .099, .205, .004), (s * .101, .085, 0), .020, .025).color(ivory).shade(1, .85).gloss(.32).bone('leg' + n))
        for k in range(3):
            m.add(tube([(s * .101 + (k - 1) * .022, .040, -.01), (s * .101 + (k - 1) * .030, .034, .055), (s * .101 + (k - 1) * .034, .022, .105)], [.021, .018, .017], 6).color(ivory).shade(1, .8).gloss(.3).bone('leg' + n))
    # Фиолетовый шарф.
    a = np.linspace(0, 2 * np.pi, 19)[:-1]
    m.add(tube([(np.cos(t) * .150, .786 + .014 * np.sin(2 * t), .01 + np.sin(t) * .135) for t in a], .048, 9, closed=True).color('#8B5CF6').shade(1.15, .8).gloss(.12).bone('body'))
    m.add(rbox(.072, .245, .030, .012, 1, sub=.07).move(0, -.12, 0).rot('x', 7).move(.075, .790, .185).color(lambda v, nn: np.where((((v[:, 1] - .5) / .045).astype(int) % 3 == 0)[:, None], hexc('#FFD447'), hexc('#8B5CF6'))).gloss(.12).bone('scarf'))
    m.socket('top', 'head', (0, 1.62, 0)).socket('hold', 'handR', (.24, .33, .05))
    m.save(ao=.30, ground=True)


def slime():
    m = Model('slime')
    m.bone('body', 'root', (0, .02, 0)).bone('head', 'body', (0, .36, 0)).bone('tip', 'head', (0, .82, -.02))

    def f(p):
        d = s_ell(p, (0, .40, 0), (.40, .44, .38))
        a = np.arctan2(p[:, 0], p[:, 2])
        rr = .44 + .045 * np.sin(a * 5 + .6) + .02 * np.sin(a * 9)
        d = smin(d, s_ell(p / np.stack([rr / .44, np.ones_like(rr), rr / .44], 1), (0, .045, 0), (.47, .075, .46)), .10)
        d = smin(d, s_cap(p, (0, .80, -.01), (.035, .955, -.045), .075, .022), .10)
        return smax(d, .004 - p[:, 1], .012)
    m.add(sdf(f, (-.6, -.02, -.6), (.6, 1.02, .6), .021, 1900).color(lambda v, n: mix(mix(hexc('#0FA9C4'), hexc('#2FE3DC'), smooth(.02, .42, v[:, 1])), hexc('#A6FFF0'), smooth(.55, .98, v[:, 1]) * .75)).gloss(.96).emit(.07).bone('body'))
    rnd = np.random.default_rng(5)
    for k in range(15):
        a, y = rnd.uniform(0, 2 * np.pi), rnd.uniform(.16, .72)
        q = snap(f, (np.sin(a) * .5, y, np.cos(a) * .5))
        if q[2] > .20 and .30 < q[1] < .66 and abs(q[0]) < .30:
            continue
        r = rnd.uniform(.016, .042)
        m.add(ball(r, 9, 7).move(*(q * .975)).color('#C9FFF7').gloss(.95).emit(.22).noao().bone('body'))
    for s, r, c in ((1, .108, (.128, .505, .285)), (-1, .108, (-.128, .505, .285))):
        b, p = eye(s, c, r, look=(-s * .06, .03), pr=.50, lid=62, skin='#27C9D2', iris='#1B1140')
        for x in b:
            m.bone(*x)
        m.add(*p)
    m.add(*smile(f, (0, .385, .37), .20, .085, tongue='#FF6FA8', teeth=()))
    m.add(*[ball(.034, 10, 8).scale(1, .7, .35).move(*snap(f, (s * .245, .40, .30))).color('#FF9CCB').gloss(.4).noao().bone('head') for s in (1, -1)])
    leaf = lambda p: smax(s_ell(p, (0, 0, 0), (.075, .012, .040)), -.5 + 0 * p[:, 0], .01)
    for s in (1, -1):
        m.add(sdf(leaf, (-.1, -.03, -.06), (.1, .03, .06), .010, 170).rot('z', s * 24).move(s * .062, .028, 0).rot('y', 20).move(.036, 1.005, -.046).color('#73FF57').shade(1.1, .7).gloss(.5).bone('tip'))
    m.add(tube([(.035, .94, -.045), (.037, .985, -.046), (.036, 1.012, -.046)], .010, 6).color('#3FBF3A').gloss(.4).bone('tip'))
    m.socket('top', 'tip', (0, 1.06, 0)).socket('hold', 'head', (0, .95, 0))
    m.save(ao=.30, ground=True, strength=.8)


def little_ghost():
    m = Model('little_ghost')
    m.bone('body', 'root', (0, .55, 0)).bone('head', 'body', (0, .80, 0)).bone('cap', 'head', (0, 1.20, -.03)).bone('capEnd', 'cap', (-.20, 1.36, -.09))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .27, .80, .03))

    def f(p):
        t = np.clip((p[:, 1] - .22) / .60, 0, 1)
        a = np.arctan2(p[:, 0], p[:, 2])
        d = s_ell(p, (0, .94, 0), (.335, .33, .305))
        rr = .235 + .10 * t + .030 * (1 - t) * np.sin(a * 6)
        cz = -.10 * (1 - t) ** 2
        sk = np.hypot(p[:, 0], p[:, 2] - cz) - rr
        low = .27 + .055 * np.cos(a * 6)
        sk = smax(smax(sk, low - p[:, 1], .03), p[:, 1] - .95, .05)
        return smin(d, sk * .85, .07)
    m.add(sdf(f, (-.45, .1, -.45), (.45, 1.32, .42), .0185, 1900).color(lambda v, n: mix(mix(hexc('#9C86F0'), hexc('#E6DCFF'), smooth(.22, .72, v[:, 1])), hexc('#FFFFFF'), smooth(.85, 1.2, v[:, 1]))).gloss(.55).emit(.10).bone('body'))
    for s, n in ((1, 'R'), (-1, 'L')):
        c = (s * .118, .965)
        m.add(patch(f, disc(c, .056, 1.45), (c[0] - .09, .87, .15), (c[0] + .09, 1.07, .42), .009, 260, .004, .010).color('#2A1646').gloss(.95).bone('eye' + n if False else 'head').noao() if False else patch(f, disc(c, .056, 1.45), (c[0] - .09, .87, .15), (c[0] + .09, 1.07, .42), .009, 260, .004, .010).color('#2A1646').gloss(.95).noao().bone('head'))
        for dx, dy, r in ((-.018, .035, .019), (.016, -.030, .010)):
            q = snap(f, (c[0] + dx, c[1] + dy, .32))
            m.add(ball(r, 9, 7).scale(1, 1, .5).move(*(q + np.array([0, 0, .012]))).color('#FFFFFF').emit(1.0).noao().bone('head'))
        q = snap(f, (s * .205, .880, .25))
        m.add(ball(.042, 12, 8).scale(1, .62, .30).move(*q).color('#FF9CCB').gloss(.3).emit(.1).noao().bone('head'))

        def arm(p, s=s):
            return smin(s_cap(p, (s * .27, .80, .03), (s * .395, .735, .10), .062, .040), s_ball(p, (s * .405, .735, .105), .048), .03)
        m.add(sdf(arm, (min(s * .2, s * .5), .64, -.06), (max(s * .2, s * .5), .90, .19), .015, 330).color('#EDE5FF').shade(1.05, .85).gloss(.55).emit(.08).bone('arm' + n))
    m.add(patch(f, lambda p: np.maximum(np.hypot(p[:, 0] / 1.15, p[:, 1] - .868) - .044, p[:, 1] - .880), (-.08, .79, .2), (.08, .91, .4), .007, 220, .004, .010).color('#5A1B4A').gloss(.6).noao().bone('head'))
    m.add(patch(f, lambda p: np.hypot(p[:, 0] / 1.3, p[:, 1] - .828) - .020, (-.06, .79, .2), (.06, .88, .4), .006, 100, .010, .010).color('#FF7AB6').gloss(.6).noao().bone('head'))

    # Ночной колпак со звёздами и помпоном.
    def cap(p):
        d = s_cap(p, (0, 1.16, -.03), (-.055, 1.35, -.05), .225, .105)
        d = smin(d, s_cap(p, (-.055, 1.35, -.05), (-.20, 1.37, -.09), .100, .050), .05)
        return smax(d, -(p[:, 1] - 1.165 + .10 * p[:, 2]), .012)
    m.add(sdf(cap, (-.35, 1.08, -.33), (.28, 1.52, .25), .016, 760).color('#6D45E0').shade(1.2, .85).gloss(.22).bone('cap'))
    m.add(sdf(lambda p: s_cap(p, (-.20, 1.37, -.09), (-.315, 1.27, -.10), .050, .024), (-.40, 1.18, -.20), (-.12, 1.46, .02), .015, 220).color('#6D45E0').shade(1.2, .85).gloss(.22).bone('capEnd'))
    m.add(ball(.052, 12, 9).move(-.330, 1.235, -.10).color('#FFD447').gloss(.3).emit(.35).bone('capEnd'))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    m.add(tube([(np.cos(t) * .236, 1.175 - .10 * np.sin(t) * .235, -.03 + np.sin(t) * .228) for t in a], .036, 8, closed=True).color('#F3ECFF').gloss(.15).bone('cap'))
    st = star(5, .034, .48)
    for x, y in ((.085, 1.275), (-.065, 1.300), (.020, 1.375)):
        m.add(patch(cap, lambda p, x=x, y=y: s_poly(np.stack([p[:, 0] - x, p[:, 1] - y], 1), st), (x - .05, y - .05, 0), (x + .05, y + .05, .28), .006, 130, .003, .008).color('#FFD447').emit(.5).gloss(.4).noao().bone('cap'))
    m.socket('top', 'cap', (0, 1.52, 0)).socket('hold', 'armR', (.40, .72, .13))
    m.save(ao=.30, strength=.75)


def robot():
    m = Model('robot')
    orange, teal, dark = '#FF8B3D', '#25D9DE', '#3B2C5C'
    m.bone('body', 'root', (0, .30, 0)).bone('head', 'body', (0, .83, 0)).bone('antenna', 'head', (.12, 1.27, -.03)).bone('wheel', 'root', (0, .13, 0))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .27, .72, 0)).bone('hand' + n, 'arm' + n, (s * .335, .55, .02))
    # Гусеницы.
    for s in (1, -1):
        a = np.linspace(0, 2 * np.pi, 21)[:-1]
        track = lambda p, s=s: extr(s_cap(np.stack([p[:, 2], p[:, 1], p[:, 1] * 0], 1), (-.12, .115, 0), (.12, .115, 0), .112), p[:, 0] - s * .165, .115, .022)
        m.add(sdf(track, (s * .165 - .08, -.02, -.27), (s * .165 + .08, .26, .27), .016, 420).color('#33264F').gloss(.25).bone('root'))
        for t in np.linspace(0, 1, 15)[:-1]:
            L = .24 * 2 + 2 * np.pi * .112
            u = t * L
            if u < .24:
                c, ang = (0, .115 + .112, -.12 + u), 0
            elif u < .24 + np.pi * .112:
                g = (u - .24) / .112
                c, ang = (0, .115 + .112 * np.cos(g), .12 + .112 * np.sin(g)), np.degrees(g)
            elif u < .48 + np.pi * .112:
                c, ang = (0, .115 - .112, .12 - (u - .24 - np.pi * .112)), 0
            else:
                g = (u - .48 - np.pi * .112) / .112
                c, ang = (0, .115 - .112 * np.cos(g), -.12 - .112 * np.sin(g)), np.degrees(g)
            m.add(rbox(.122, .018, .034, .006, 0).rot('x', ang).move(s * .165, c[1], c[2]).color('#54417E').gloss(.3).bone('root'))
        for z in (-.12, .12):
            m.add(cyl(.062, .018, .006, 14).rot('z', 90).move(s * .228, .115, z).color(teal).gloss(.6).bone('root'))
    m.add(rbox(.24, .09, .26, .03, 2).move(0, .20, 0).color(dark).gloss(.4).bone('root'))
    # Корпус.
    m.add(rbox(.47, .47, .38, .085, 2, sub=.2).move(0, .525, 0).color(orange).shade(1.06, .84).gloss(.62).bone('body'))
    m.add(rbox(.30, .19, .03, .014, 1).move(0, .555, .190).color('#FFE2C2').gloss(.5).bone('body'))
    m.add(cyl(.062, .02, .008, 18).rot('x', 90).move(-.065, .56, .207).color('#F8FAFC').gloss(.7).bone('body'))
    m.add(rbox(.010, .048, .008, .003, 1).move(0, .018, 0).rot('z', 35).move(-.065, .56, .220).color('#FF4267').emit(.3).bone('body').noao())
    for k, c in enumerate(('#73FF57', '#FFD447', '#FF4267')):
        m.add(ball(.019, 10, 7).move(.045 + k * .042, .59, .208).color(c).gloss(.7).emit(.9).noao().bone('body'))
    m.add(rbox(.12, .022, .012, .005, 1).move(.087, .535, .207).color(dark).gloss(.3).bone('body'))
    m.add(rbox(.49, .055, .40, .024, 1, sub=.25).move(0, .335, 0).color(teal).gloss(.6).bone('body'))
    m.add(rbox(.20, .22, .07, .028, 2).move(0, .55, -.205).color(dark).gloss(.4).bone('body'))
    for k in range(3):
        m.add(rbox(.13, .014, .012, .005, 1).move(0, .51 + k * .04, -.243).color(teal).emit(.7).noao().bone('body'))
    # Пружина-шея.
    for k in range(3):
        a = np.linspace(0, 2 * np.pi, 17)[:-1]
        m.add(tube([(np.cos(t) * .070, .775 + k * .024, np.sin(t) * .070) for t in a], .0125, 6, closed=True).color('#8C7BB8').gloss(.7).bone('body'))
    # Голова с экраном.
    head = lambda p: s_box(p, (0, 1.045, 0), (.285, .205, .205), .085)
    m.add(rbox(.57, .41, .41, .085, 2, sub=.2).move(0, 1.045, 0).color(orange).shade(1.08, .86).gloss(.62).bone('head'))
    rim = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, 1.05, 0), (.232, .150, .5), .07)) - .017, np.abs(p[:, 2] - .200) - .024) - .006
    m.add(sdf(rim, (-.29, .85, .15), (.29, 1.25, .26), .0125, 760).color('#FFE2C2').gloss(.55).bone('head'))
    m.add(screen(head, (0, 1.05), .455, .290, .065, .1, .3, 'head', out=.004))
    for s in (1, -1):
        m.add(cyl(.072, .052, .014, 16).rot('z', 90).move(s * .305, 1.045, 0).color(teal).gloss(.65).bone('head'))
        m.add(cyl(.038, .022, .008, 12).rot('z', 90).move(s * .338, 1.045, 0).color('#FFD447').gloss(.6).emit(.3).bone('head'))
    m.add(cyl(.036, .03, .01, 12).move(.12, 1.262, -.03).color(dark).gloss(.5).bone('antenna'))
    m.add(tube([(.12, 1.27, -.03), (.125, 1.34, -.035), (.118, 1.40, -.04)], .0105, 6).color('#C9BEE6').gloss(.8).bone('antenna'))
    m.add(ball(.040, 12, 9).move(.118, 1.425, -.04).color('#FF4267').gloss(.7).emit(.9).bone('antenna'))
    m.add(tube([(-.17, 1.245, 0), (-.165, 1.31, 0), (-.05, 1.31, 0), (-.045, 1.245, 0)], .016, 7).color(teal).gloss(.6).bone('head'))
    # Руки-шланги с клешнями.
    for s, n in ((1, 'R'), (-1, 'L')):
        m.add(ball(.062, 14, 10).move(s * .262, .72, 0).color(teal).gloss(.65).bone('arm' + n))
        for k in range(5):
            t = k / 4
            m.add(cyl(.036, .030, .011, 12).rot('z', s * 22 * (1 - t)).move(s * (.285 + .050 * np.sin(t * 1.4)), .675 - t * .108, .004 + t * .014).color(dark if k % 2 else '#6B5698').gloss(.5).bone('arm' + n))
        m.add(cyl(.050, .085, .018, 14, r2=.044).move(s * .338, .510, .022).color(orange).gloss(.6).bone('hand' + n))
        m.add(cyl(.053, .018, .006, 14).move(s * .338, .465, .022).color(teal).gloss(.6).bone('hand' + n))
        for q in (1, -1):
            m.add(tube([(s * .338, .455, .022 + q * .018), (s * .338, .415, .022 + q * .050), (s * .338, .365, .022 + q * .030)], [.018, .017, .012], 7).color('#C9BEE6').gloss(.75).bone('hand' + n))
    m.socket('top', 'head', (0, 1.50, 0)).socket('hold', 'handR', (.338, .38, .03))
    m.save(ao=.32, ground=True)


def byte():
    m = Model('byte')
    violet, light, green = '#8B5CF6', '#B794FF', '#73FF57'
    m.bone('body', 'root', (0, .30, 0)).bone('antenna', 'body', (0, .53, -.02)).bone('jet', 'body', (0, .075, 0))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .235, .275, .01)).bone('hand' + n, 'arm' + n, (s * .285, .195, .035)).bone('ear' + n, 'body', (s * .215, .345, 0))

    def f(p):
        d = s_ell(p, (0, .335, 0), (.232, .205, .205))
        return smin(d, s_ell(p, (0, .225, 0), (.165, .125, .155)), .09)
    m.add(sdf(f, (-.3, .05, -.28), (.3, .60, .28), .0125, 1700).color(lambda v, n: mix(mix(hexc('#5B34C9'), hexc(violet), smooth(.12, .30, v[:, 1])), hexc(light), smooth(.36, .54, v[:, 1]) * .8)).gloss(.72).bone('body'))
    m.add(screen(f, (0, .345), .345, .215, .085, .04, .25, 'body', .0085, 700, .004))
    ring = lambda p: np.maximum(np.abs(f(p) - .006) - .011, np.abs(s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, .345, 0), (.182, .117, .5), .092)) - .010) - .003
    m.add(sdf(lambda p: np.maximum(ring(p), -p[:, 2]), (-.23, .20, .0), (.23, .49, .26), .0082, 900).color('#E9DEFF').gloss(.75).bone('body'))
    # Наушники-диски с зелёным свечением.
    for s, n in ((1, 'R'), (-1, 'L')):
        m.add(cyl(.066, .040, .014, 18).rot('z', 90).move(s * .230, .345, 0).color('#6D45E0').gloss(.7).bone('ear' + n))
        m.add(cyl(.047, .014, .006, 16).rot('z', 90).move(s * .253, .345, 0).color('#E9DEFF').gloss(.7).bone('ear' + n))
        m.add(cyl(.031, .012, .005, 14).rot('z', 90).move(s * .260, .345, 0).color(green).emit(1.3).noao().bone('ear' + n))
        # Механические руки.
        m.add(ball(.034, 12, 9).move(s * .222, .262, .012).color('#3B2C5C').gloss(.6).bone('arm' + n))
        m.add(tube([(s * .232, .255, .014), (s * .262, .222, .022), (s * .285, .195, .035)], [.020, .017, .016], 8).color('#C9BEE6').gloss(.8).bone('arm' + n))
        m.add(ball(.026, 12, 9).move(s * .286, .193, .036).color(green).gloss(.6).emit(.5).bone('hand' + n))
        m.add(cyl(.032, .046, .010, 12, r2=.038).rot('x', 180).rot('z', s * 10).move(s * .292, .152, .044).color(violet).gloss(.72).bone('hand' + n))
        for k in range(3):
            a = np.radians(90 + k * 120)
            o = np.array([np.cos(a), 0, np.sin(a)], F)
            c = np.array([s * .296, .128, .046], F)
            m.add(tube([c + o * .020, c + o * .036 - np.array([0, .024, 0], F), c + o * .018 - np.array([0, .050, 0], F)], [.0105, .010, .0075], 6).color('#E9DEFF').gloss(.75).bone('hand' + n))
    # Антенна.
    m.add(cyl(.030, .022, .008, 14).move(0, .538, -.012).color('#6D45E0').gloss(.7).bone('antenna'))
    m.add(tube([(0, .54, -.012), (.006, .585, -.016), (.024, .625, -.026)], .0085, 6).color('#C9BEE6').gloss(.8).bone('antenna'))
    m.add(ball(.034, 14, 10).move(.030, .652, -.030).color(green).emit(1.7).gloss(.6).noao().bone('antenna'))
    # Звезда на груди и сопло.
    m.add(patch(f, lambda p: s_poly(np.stack([p[:, 0], p[:, 1] - .185], 1), star(5, .034, .5)), (-.05, .13, .05), (.05, .24, .25), .0055, 190, .004, .009).color('#FFD447').gloss(.7).emit(.4).noao().bone('body'))
    m.add(lathe([(0, .120), (.075, .118), (.090, .108), (.082, .088), (.060, .076), (.048, .082), (0, .096)], 18).color('#3B2C5C').gloss(.6).bone('body'))
    m.add(lathe([(0, .094), (.042, .086), (.046, .080), (.030, .072), (0, .068)], 14).color(green).emit(1.6).noao().bone('jet'))
    m.socket('top', 'antenna', (0, .70, 0)).socket('hold', 'handR', (.296, .10, .046)).socket('jet', 'jet', (0, .07, 0))
    m.save(ao=.16)


def octavia():
    m = Model('octavia')
    c0, c1, c2 = '#8E3BD6', '#D269F2', '#F7A6EC'
    m.bone('hips', 'root', (0, .30, 0)).bone('body', 'hips', (0, .42, 0)).bone('head', 'body', (0, .76, 0)).bone('crown', 'head', (0, 1.18, -.05))
    for s, n in ((1, 'R'), (-1, 'L')):
        m.bone('arm' + n, 'body', (s * .20, .64, .06)).bone('hand' + n, 'arm' + n, (s * .32, .50, .17))
    for k in range(5):
        a = np.radians(180 + (k - 2) * 58)
        m.bone(f'leg{k}', 'hips', (np.sin(a) * .12, .22, np.cos(a) * .12))

    def f(p):
        d = s_ell(p, (0, 1.085, -.055), (.315, .325, .300))
        d = smin(d, s_ell(p, (0, .905, .045), (.275, .190, .235)), .11)
        d = smin(d, s_ell(p, (0, .62, 0), (.185, .22, .165)), .10)
        return smin(d, s_ell(p, (0, .36, 0), (.215, .15, .20)), .09)
    b = sdf(f, (-.42, .16, -.45), (.42, 1.48, .38), .0185, 2300).gloss(.62)
    rnd = np.random.default_rng(3)
    spots = np.zeros(len(b.v), F)
    for _ in range(11):
        a, y, r = rnd.uniform(-2.6, 2.6) + np.pi, rnd.uniform(1.05, 1.36), rnd.uniform(.035, .062)
        q = snap(f, (np.sin(a) * .5, y, np.cos(a) * .5 - .05))
        spots = np.maximum(spots, 1 - smooth(r * .75, r * 1.1, np.linalg.norm(b.v - q, axis=1)))
    b.c = mix(mix(mix(np.tile(hexc(c0), (len(b.v), 1)), hexc(c1), smooth(.25, .95, b.v[:, 1])), hexc(c2), smooth(.02, .22, b.v[:, 2]) * smooth(1.10, .80, b.v[:, 1]) * .55), hexc('#A63FE0'), spots * .75)
    # Верх головы качается отдельно не нужно — одна кость на всю форму головы и туловища.
    top = b.v[b.f].mean(1)[:, 1] > .76
    h, t = b.copy(), b.copy()
    h.f, t.f = b.f[top], b.f[~top]
    m.add(h.bone('head'), t.bone('body'))
    for s in (1, -1):
        bb, p = eye(s, (s * .128, .960, .205), .098, look=(-s * .05, 0), pr=.50, lid=48, skin='#B751E3', iris='#33104F')
        for x in bb:
            m.bone(*x)
        m.add(*p)
        for k in range(3):  # ресницы
            a = np.radians(35 + k * 22)
            o = np.array([s * np.cos(a) * .102, np.sin(a) * .102, .032], F) + np.array([s * .128, .960, .205], F)
            m.add(tube([o, o + np.array([s * np.cos(a) * .040, np.sin(a) * .030 + .010, .012], F)], [.0075, .004], 5).color('#3A1159').bone('lid' + ('R' if s > 0 else 'L')))
        q = snap(f, (s * .205, .865, .22))
        m.add(ball(.040, 12, 8).scale(1, .62, .32).move(*q).color('#FF7FC0').gloss(.3).noao().bone('head'))
    m.add(*smile(f, (0, .862, .26), .150, .062, tongue='#FF6FA8', teeth=((0, .085, .020, True),)))
    # Щупальца-руки с присосками.
    for s, n in ((1, 'R'), (-1, 'L')):
        up = lambda p, s=s: s_cap(p, (s * .165, .655, .04), (s * .32, .50, .17), .064, .050)
        m.add(sdf(up, (min(s * .06, s * .42), .40, -.06), (max(s * .06, s * .42), .76, .26), .016, 330).color(c1).shade(1.05, .85).gloss(.6).bone('arm' + n))
        pts = bez((s * .32, .50, .17), (s * .37, .42, .24), (s * .30, .42, .33), (s * .235, .475, .345), n=12)
        m.add(tube(pts, np.linspace(.050, .022, 12), 10).color(c1).shade(1.08, .85).gloss(.6).bone('hand' + n))
        for k in range(2, 11, 2):
            m.add(ball(.0135, 8, 6).scale(1, .5, 1).move(*(pts[k] - np.array([0, .042 - k * .0025, -.010], F))).color('#FFD3F4').gloss(.5).bone('hand' + n))
    for k in range(5):
        a = np.radians(180 + (k - 2) * 58)
        d, sd = np.array([np.sin(a), 0, np.cos(a)], F), np.array([np.cos(a), 0, -np.sin(a)], F)
        tw = 1 if k % 2 else -1
        pts = bez(d * .10 + [0, .27, 0], d * .23 + [0, .14, 0], d * .30 + [0, .015, 0] + sd * .03 * tw, d * .42 + [0, .045, 0] + sd * .10 * tw, d * .36 + [0, .10, 0] + sd * .15 * tw, n=14)
        pts[:, 1] = np.maximum(pts[:, 1], np.linspace(.085, .028, 14))
        m.add(tube(pts, np.linspace(.088, .026, 14), 10).color(lambda v, nn: mix(hexc(c0), hexc(c1), smooth(.02, .24, v[:, 1]))).gloss(.6).bone(f'leg{k}'))
    # Фартук кассира со звездой.
    apron = lambda p: np.maximum(np.maximum(np.abs(f(p) - .010) - .007, .345 - p[:, 1]), np.maximum(p[:, 1] - .690, np.abs(p[:, 0]) - (.105 + (.69 - p[:, 1]) * .16))) - .003
    m.add(sdf(lambda p: np.maximum(apron(p), .02 - p[:, 2]), (-.24, .30, 0), (.24, .74, .30), .0135, 560).color('#F8FAFC').shade(1.02, .9).gloss(.2).bone('body'))
    m.add(patch(lambda p: f(p) - .018, lambda p: s_poly(np.stack([p[:, 0], p[:, 1] - .575], 1), star(5, .046, .5)), (-.07, .51, .05), (.07, .65, .30), .0065, 200, .002, .008).color('#8B5CF6').emit(.15).gloss(.4).noao().bone('body'))
    # Козырёк кассира и гарнитура.
    a = np.linspace(0, 2 * np.pi, 29)[:-1]
    m.add(tube([(np.cos(t) * .305, 1.140 - .045 * np.sin(t), -.045 + np.sin(t) * .292) for t in a], .030, 9, closed=True).scale(1, 1.25, 1, at=(0, 1.14, 0)).color('#25D9DE').gloss(.35).bone('head'))
    brim = lambda p: smax(smax(s_ell(p, (0, 1.165, .20), (.265, .030, .255)), .175 - p[:, 2], .01), -s_ell(p, (0, 1.085, -.055), (.300, .32, .285)), .01)
    m.add(sdf(brim, (-.32, 1.08, .1), (.32, 1.24, .50), .0135, 420).rot('x', 12, (0, 1.165, .2)).color('#15B4C0').gloss(.45).bone('head'))
    m.add(cyl(.036, .016, .006, 16).rot('x', 78).move(0, 1.120, .272).color('#FFD447').emit(.3).gloss(.7).bone('head'))
    t = np.linspace(np.radians(8), np.radians(172), 17)
    m.add(tube([(np.cos(q) * .318, 1.045 + np.sin(q) * .392, -.075) for q in t], .017, 8).color('#33264F').gloss(.6).bone('head'))
    for s in (1, -1):
        m.add(cyl(.062, .046, .016, 16).rot('z', 90).move(s * .312, 1.045, -.055).color('#33264F').gloss(.5).bone('head'))
        m.add(cyl(.040, .012, .005, 14).rot('z', 90).move(s * .338, 1.045, -.055).color('#73FF57').emit(.9).noao().bone('head'))
    m.add(tube(bez((.315, 1.02, -.04), (.34, .88, .12), (.22, .835, .27), (.125, .835, .305), n=10), .0085, 6).color('#33264F').gloss(.5).bone('head'))
    m.add(ball(.022, 10, 7).move(.118, .836, .308).color('#33264F').gloss(.3).bone('head'))
    m.socket('top', 'head', (0, 1.52, 0)).socket('hold', 'handR', (.235, .475, .345)).socket('scan', 'handR', (.235, .475, .36))
    m.save(ao=.32, ground=True)


ALL = dict(zombie=zombie, skeleton=skeleton, slime=slime, little_ghost=little_ghost, robot=robot, byte=byte, octavia=octavia)


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
