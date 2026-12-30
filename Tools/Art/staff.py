"""Сотрудники Monster Mart. Всё фиолетовое — форма: у коллег по профессии она другого цвета. Запуск: python3 staff.py [имя ...]"""
import sys
from mm.geo import *
from mm.char import *
from mm.guy import *
from customers import opened

GOLD, UNI, UNI2, DARK = '#FFD447', '#8B5CF6', '#5B34C9', '#33264F'


def badge(g, x, y, f=None, out=.030):
    """Значок «NOVA»: золотая звезда на кружке."""
    q = g.on(x, y, f or g.tf, out)
    g.add(cyl(.036, .012, .005, 18).rot('x', 90).move(*q).color('#F8FAFC').gloss(.8).bone('body'), prism(star(5, .027, .5), .012, .003).rot('y', 180).move(*(q + [0, 0, .010])).color(GOLD).gloss(.9).emit(.2).noao().bone('body'))


def overalls(g, w, y=.44, bib=(.135, .74), straps=.80, f=None):
    """Комбинезон: штаны, нагрудник с карманом, лямки на золотых пуговицах."""
    f = f or g.tf
    g.shell(UNI, y - .06, .56, f=f, out=.016, thick=.014, tris=620, gloss=.2)
    bw, by = bib
    g.shell(UNI, .52, by, f=f, out=.018, thick=.014, tris=420, gloss=.2, cut=lambda p: np.where(p[:, 2] > 0, bw - np.abs(p[:, 0]), -9))
    q = g.on(0, .625, f, .034)
    g.add(rbox(bw * 1.15, .085, .014, .008, 1).move(*q).color(UNI2).gloss(.2).bone('body'))
    for s, _ in SIDES:
        a = [g.on(s * bw * .86, by - .015, f, .030), g.on(s * bw * .95, straps, f, .022)]
        b = np.array([a[1][0] * 1.02, straps + .010, -a[1][2] * .25], F)
        g.add(tube([a[0], a[1], b], [.020, .020, .020], 6).color(UNI2).gloss(.2).bone('body'), ball(.021, 11, 8).move(*(a[0] + [0, -.005, .012])).color(GOLD).gloss(.95).noao().bone('body'))
    return g


def cap(g, y, col=UNI, r=1.0, visor=True, badge_=True, k=0.):
    """Кепка на голове: купол, козырёк и звезда."""
    g.hair(col, lambda p: y + k * p[:, 2] - p[:, 1], .024, 820, .22)
    q = g.on(0, y + .012, out=.0)
    if visor:
        def f(p):
            z, x = p[:, 2] - q[2] + .03, p[:, 0]
            return np.maximum(np.abs(p[:, 1] - (y + .020 + k * q[2] - .55 * z ** 2 - .32 * x ** 2)) - .012, np.maximum(np.hypot(x / 1.35, z) - .135, -z)) - .004
        g.add(blob(f, .011, 420).color(UNI2 if col == UNI else col).gloss(.35).bone('head'))
    if badge_:
        w = g.on(0, y + .105, out=.028)
        g.add(prism(star(5, .046, .5), .020, .006).rot('y', 180).rot('x', -18).move(*w).color(GOLD).gloss(.95).emit(.2).noao().bone('head'))
    return g


def bobo():
    g = Guy('bobo', hip=.36, neck=.82, arm=(.335, .735), leg=.140, reach=(.050, .16), fore=.19)
    c, d, l = '#B9753A', '#7A4419', '#F0CB9A'
    fur = lambda v, n: np.clip(mix(mix(hexc(d), hexc(c), smooth(.30, .85, v[:, 1])), hexc(l), smooth(.14, .24, v[:, 2]) * smooth(.19, .13, np.abs(v[:, 0]))) * (1 + .07 * noise(v, 60, 1))[:, None], 0, 1)
    f = lambda p: smin(s_ell(p, (0, .585, .01), (.320, .285, .280)), s_ell(p, (0, .75, 0), (.270, .12, .215)), .08)
    g.torso(fur, f, tris=1200, gloss=.14)
    face = lambda v, n: np.clip(mix(mix(hexc(d), hexc(c), smooth(.84, 1.12, v[:, 1])), hexc(l), np.exp(-((v[:, 0] / .155) ** 4 + ((v[:, 1] - .985) / .105) ** 4)) * (v[:, 2] > .1)) * (1 + .06 * noise(v, 60, 2))[:, None], 0, 1)
    g.skull(face, lambda p: smin(smin(s_ell(p, (0, 1.095, 0), (.325, .280, .290)), s_ell(p, (0, .975, .05), (.270, .135, .225)), .08), s_ell(p, (0, .985, .215), (.150, .098, .115)), .05), 1700, gloss=.14)
    g.ears('round', c, l, at=(.270, 1.285), h=.105, w=.100, lean=30)
    g.eyes(.118, 1.110, .076, iris='#3B1D06', pr=.54, lid=26, skin=c, look=(-.06, .02), sizes=(1, 1.04)).brows(.122, 1.200, .14, .024, -4, d)
    g.nose(1.042, (.052, .036, .036), '#2A1410', out=.018, gloss=.9)
    g.grin(.945, .19, .070, tongue='#FF6FA8', teeth=((-.028, .034, .028, True), (.010, .034, .028, True))).cheeks(.225, 1.015, .040, '#F08A5D')
    cap(g, 1.245, k=.16)
    overalls(g, .32, y=.42, bib=(.165, .755), straps=.825)
    # Рулетка и карандаш: грузчик всё меряет на глаз, но носит.
    q = g.on(.20, .475, f, .045)
    g.add(cyl(.044, .034, .010, 18).rot('x', 90).move(*q).color(GOLD).gloss(.7).bone('body'), rbox(.014, .10, .008, .002, 0).move(*(q + [.036, -.045, 0])).color('#F8FAFC').gloss(.3).bone('body'))
    g.add(tube([(.300, 1.195, .10), (.345, 1.150, -.05)], [.013, .013], 6).color('#F59E0B').gloss(.4).bone('head'), tube([(.300, 1.195, .10), (.287, 1.208, .143)], [.013, .001], 6).color('#FDE7C8').gloss(.2).bone('head'))
    g.arms(c, .072, hand='mitten', skin='#F59E0B', size=1.34, gloss=.16)
    for s, n in SIDES:   # манжеты рабочих перчаток
        w = g.el * [s, 1, 1] + [s * .006, -.155, .012]
        g.add(cyl(.074, .040, .016, 16).move(*w).color('#FBBF24').gloss(.25).bone('hand' + n))
    g.legs(c, .098, pants=UNI, hem=.15, foot='boot', shoe='#7C4A21', sole='#33264F', size=1.30, boot=.17)
    g.save(1.58, k=1.10)


def bubble():
    g = Guy('bubble', hip=.30, neck=.80, arm=(.275, .665), leg=.110, reach=(.060, .13), fore=.17)
    foam = lambda v, n: np.clip(mix(mix(hexc('#38BDF8'), hexc('#A5F3FC'), smooth(-.5, .5, n[:, 1])), hexc('#FFFFFF'), smooth(.35, 1., n[:, 1])), 0, 1)
    rnd = np.random.default_rng(8)

    def suds(center, rad, count, seed, size):
        """Пена: пузыри по поверхности эллипсоида, сплавленные вместе."""
        r = np.random.default_rng(seed)
        pts = []
        for i in range(count):
            y = 1 - 2 * (i + .5) / count
            a = i * 2.39996 + r.uniform(-.25, .25)
            o = np.array([np.sin(a) * np.sqrt(1 - y * y), y, np.cos(a) * np.sqrt(1 - y * y)], F)
            pts.append((np.array(center, F) + o * rad, size * r.uniform(.78, 1.18), o))
        return pts
    fb = lambda p: smin(s_ell(p, (0, .53, 0), (.255, .235, .235)), s_ell(p, (0, .70, 0), (.215, .13, .190)), .07)
    body = suds((0, .56, 0), np.array([.225, .235, .205], F), 26, 1, .088)

    def lumpy(base, pts, clear=None):
        def f(p):
            q = base(p)
            for c, r, o in pts:
                if clear is not None and clear(c, o):
                    continue
                q = smin(q, s_ball(p, c, r), .030)
            return q
        return f
    g.torso(foam, lumpy(fb, body, lambda c, o: o[2] > .45), tris=1700, gloss=.55, emit=.05)
    g.tf = fb
    base = lambda p: smin(s_ell(p, (0, 1.06, 0), (.300, .270, .275)), s_ell(p, (0, .94, .05), (.230, .120, .195)), .09)
    head = suds((0, 1.075, -.01), np.array([.285, .260, .265], F), 30, 2, .092)
    g.skull(foam, lumpy(base, head, lambda c, o: o[2] > .42 and c[1] < 1.24), 1900, gloss=.55, emit=.05)
    g.hf = base
    g.eyes(.112, 1.065, .092, iris='#0C4A6E', pr=.52, lid=18, skin='#7DD3FC', look=(-.06, .03), sizes=(1, 1.05))
    g.grin(.935, .20, .085, tongue='#FB7185', teeth=((-.024, .036, .028, True),)).cheeks(.200, .980, .040, '#F9A8D4')
    # Косынка в горошек с узлом и резиновая уточка.
    def scarf(v, n):
        a = np.arctan2(v[:, 0], v[:, 2]) * 3.2
        k = (np.cos(a * 2) * np.cos(v[:, 1] * 52) > .62)
        return np.where(k[:, None], hexc('#F8FAFC'), hexc(UNI))
    g.add(blob(lambda p: smax(lumpy(base, head, lambda c, o: o[2] > .42 and c[1] < 1.24)(p) - .022, 1.185 + .10 * p[:, 2] - p[:, 1], .02), .014, 2200).color(scarf).gloss(.15).bone('head'))
    for s in (-1, 1):
        g.add(blob(lambda p: s_cap(np.stack([p[:, 0], p[:, 1], p[:, 2] * 1.8], 1), (s * .015, 1.165, -.58), (s * .105, 1.115 + .06 * s, -.66), .022, .050), .012, 150).color(UNI).gloss(.15).bone('head'))
    y = 1.405
    duck = lambda p: smin(smin(s_ell(p, (0, y, -.02), (.082, .055, .098)), s_cap(p, (0, y + .01, -.08), (0, y + .055, -.135), .040, .010), .03), s_ball(p, (0, y + .095, .045), .058), .018)
    g.add(blob(duck, .011, 420).color(lambda v, n: mix(hexc('#F59E0B'), hexc('#FDE047'), smooth(-.8, .3, n[:, 1]))).gloss(.8).bone('head'))
    g.add(ball(1, 10, 7).scale(.026, .012, .030).move(0, y + .085, .105).color('#F97316').gloss(.7).bone('head'))
    for s in (-1, 1):
        g.add(ball(.010, 8, 6).move(s * .026, y + .112, .090).color('#1B0F33').gloss(.95).noao().bone('head'))
    # Фартук с карманом и тряпкой, сапоги и перчатки.
    g.shell(UNI, .345, .735, f=fb, out=.030, thick=.012, tris=700, gloss=.2, cut=lambda p: np.where(p[:, 2] > -.02, .185 - .10 * np.clip(p[:, 1] - .56, 0, 1) * 1.4 - np.abs(p[:, 0]), -9))
    g.add(blob(lambda p: np.maximum(np.abs(fb(p) - .034) - .010, np.abs(p[:, 1] - .555) - .017) - .003, .012, 380).color(UNI2).gloss(.2).bone('body'))
    q = g.on(0, .455, fb, .046)
    g.add(rbox(.17, .105, .018, .012, 1).move(*q).color(UNI2).gloss(.2).bone('body'), rbox(.080, .085, .014, .010, 1).rot('z', 9).move(*(q + [.035, .058, -.002])).color('#FDE047').gloss(.1).bone('body'))
    badge(g, -.060, .660, fb, .048)
    g.arms('#A5F3FC', .050, hand='mitten', skin=GOLD, size=1.12, gloss=.55)
    for s, n in SIDES:
        w = g.el * [s, 1, 1] + [s * .006, -.105, .012]
        g.add(cyl(.066, .11, .016, 16, r2=.054).move(*w).color(GOLD).gloss(.6).bone('hand' + n), cyl(.072, .022, .010, 16).move(*(w + [0, .056, 0])).color('#F59E0B').gloss(.6).bone('hand' + n))
    g.legs('#A5F3FC', .062, foot='boot', shoe=GOLD, sole='#F59E0B', size=1.16, boot=.20, gloss=.5)
    # Швабра: появляется в руках на время уборки.
    w = g.palm + np.array([0, -.01, .040], F)
    g.m.bone('tool', 'handR', w)
    lean = np.array([0, -.52, .30], F)
    e = w + lean
    g.add(tube([w - lean * .95, e], .015, 8).color('#92562B').gloss(.4).bone('tool'), cyl(.030, .055, .010, 12).rot('x', -30).move(*e).color('#F8FAFC').gloss(.5).bone('tool'))
    for i in range(11):
        a = 2 * np.pi * i / 11
        o = np.array([np.sin(a), 0, np.cos(a)], F)
        g.add(tube(bez(e, e + o * .10 + [0, -.03, .02], e + o * .15 + [0, -.115, .05], n=6), [.024, .028, .030, .028, .024, .012], 6).color('#E0F2FE' if i % 2 else '#BAE6FD').gloss(.1).bone('tool'))
    for i in range(6):
        a = rnd.uniform(0, 6.28)
        g.add(ball(rnd.uniform(.018, .036), 10, 8).move(*(e + [np.sin(a) * .16, rnd.uniform(-.09, .0), np.cos(a) * .16 + .04])).color('#E0F7FF').gloss(.95).emit(.15).noao().bone('tool'))
    g.save(1.62)


def owlbert():
    """Сидит на складе: лапы у самого края, крылья сложены."""
    g = Guy('owlbert', hip=.12, neck=.52, arm=(.225, .50), leg=.095, reach=(.035, .13), fore=.15, body=.12)
    c, d, l = '#A06A3C', '#6B4220', '#F6DFB8'

    def coat(v, n):
        front = smooth(.05, .13, v[:, 2]) * smooth(.175, .135, np.abs(v[:, 0]))
        scale = np.where(np.sin(v[:, 1] * 78 + 3 * np.abs(np.sin(v[:, 0] * 46))) > .55, 1., 0.)
        return mix(mix(np.tile(hexc(d), (len(v), 1)), hexc(c), smooth(.10, .50, v[:, 1])), mix(hexc(l), hexc('#D9AE74'), scale * .8), front)
    f = lambda p: smin(s_ell(p, (0, .335, 0), (.235, .270, .215)), s_ell(p, (0, .50, 0), (.215, .13, .190)), .06)
    g.torso(coat, f, tris=2300, gloss=.14)
    head = lambda p: smin(s_ell(p, (0, .755, 0), (.285, .235, .245)), s_ell(p, (0, .645, .03), (.225, .11, .195)), .07)
    disk = lambda v: np.minimum(np.hypot(v[:, 0] - .105, v[:, 1] - .755), np.hypot(v[:, 0] + .105, v[:, 1] - .755))
    g.skull(lambda v, n: mix(mix(np.tile(hexc(d), (len(v), 1)), hexc(c), smooth(.55, .85, v[:, 1])), hexc(l), smooth(.160, .125, disk(v)) * (v[:, 2] > .05)), head, 2200, gloss=.14)
    g.eyes(.105, .760, .098, .36, white='#FFFBEB', iris='#92400E', pr=.60, lid=30, skin=c, look=(-.05, .0))
    # Очки в тонкой золотой оправе.
    a = np.linspace(0, 2 * np.pi, 27)[:-1]
    for s, _ in SIDES:
        q = g.on(s * .105, .757, out=.055)
        g.add(tube([q + [np.cos(t) * .112, np.sin(t) * .112, -.012 * np.cos(t) * s] for t in a], .0115, 7, closed=True).color(GOLD).gloss(.98).emit(.08).noao().bone('head'))
        g.add(tube([q + [s * .110, .015, -.01], (s * .285, .775, .02)], .009, 5).color(GOLD).gloss(.98).bone('head'))
    z = g.on(0, .757, out=.055)[2]
    g.add(tube(bez((-.018, .772, z), (0, .790, z + .01), (.018, .772, z), n=5), .010, 6).color(GOLD).gloss(.98).bone('head'))
    # Клюв, кисточки-ушки, хохолок.
    g.add(blob(lambda p: s_cap(np.stack([p[:, 0] * 1.15, p[:, 1], p[:, 2]], 1), (0, .705, .215), (0, .615, .285), .048, .008), .010, 240).color(lambda v, n: mix(hexc('#C2410C'), hexc('#FBBF24'), smooth(.60, .72, v[:, 1]))).gloss(.7).bone('head'))
    for s, _ in SIDES:
        for k, (dx, dy, r) in enumerate(((.10, .20, .050), (.135, .145, .040), (.055, .215, .038))):
            b = np.array([s * .165, .905, -.01], F)
            g.add(tube(bez(b, b + [s * dx * .3, dy * .6, -.01], b + [s * dx, dy, -.03], n=6), [r, r * .95, r * .8, r * .58, r * .3, .002], 7).color(d if k else c).gloss(.12).bone('head'))
    # Галстук и жилет — форма управляющего.
    g.shell(UNI, .155, .575, f=f, out=.014, thick=.013, tris=900, gloss=.25, cut=opened(lambda y: .050 + .34 * np.clip(y - .33, 0, 1)))
    for y in (.215, .285):
        g.add(ball(.013, 9, 7).move(*g.on(.075, y, f, .030)).color(GOLD).gloss(.95).noao().bone('body'))
    q = [g.on(0, y, f, .018) for y in (.545, .490, .420, .335)]
    g.add(tube(q, [.020, .028, .036, .003], 9).scale(1, 1, .5, at=tuple(q[1])).color(UNI2).gloss(.5).bone('body'), ball(1, 10, 7).scale(.026, .020, .018).move(*(q[0] + [0, .008, .008])).color(UNI).gloss(.5).bone('body'))
    badge(g, -.135, .455, f, .034)
    # Крылья-руки: планшет с заказами в левом, перо в правом.
    for s, n in SIDES:
        sh = np.array([s * .220, .505, -.01], F)
        el = np.array([s * .285, .345, .035], F)
        g.bone('arm' + n, 'body', sh).bone('hand' + n, 'arm' + n, el)
        g.add(blob(lambda p: s_cap(np.stack([p[:, 0] * 1.35, p[:, 1], p[:, 2]], 1), sh * [1.35, 1, 1], el * [1.35, 1, 1], .088, .084), .013, 260).color(c).shade(1.05, .8).gloss(.12).bone('arm' + n))
        w = np.array([s * .235, .245, .155], F)

        def feathers(p, s=s):
            q = s_cap(np.stack([p[:, 0] * 1.35, p[:, 1], p[:, 2]], 1), el * [1.35, 1, 1], w * [1.35, 1, 1], .080, .052)
            for k in range(3):
                q = smin(q, s_cap(p, w + [0, .035 - k * .042, .0], w + [-s * (.050 - k * .008), .010 - k * .050, .055 - k * .014], .030, .012), .018)
            return q
        g.add(blob(feathers, .0125, 460).color(lambda v, nn: mix(hexc(c), hexc(d), smooth(.10, .22, v[:, 2]))).gloss(.12).bone('hand' + n))
    b = np.array([-.175, .265, .245], F)
    g.add(rbox(.185, .235, .016, .012, 1).rot('x', -24).rot('y', 12).move(*b).color('#92562B').gloss(.3).bone('handL'), rbox(.158, .195, .008, .003, 1).rot('x', -24).rot('y', 12).move(*(b + [.0, .002, .012])).color('#FFFDF5').gloss(.1).noao().bone('handL'))
    g.add(rbox(.060, .026, .022, .008, 1).rot('x', -24).rot('y', 12).move(*(b + [.005, .108, .052 - .098])).color('#C9D3EA').gloss(.9).bone('handL'))
    for k in range(4):
        g.add(rbox(.105 - .02 * (k % 2), .010, .004, .002, 0).rot('x', -24).rot('y', 12).move(*(b + [-.006, .060 - k * .036, .017 + (.060 - k * .036) * -.445])).color('#A5B4FC' if k else '#4ADE80').gloss(.1).noao().thin().bone('handL'))
    w = np.array([.205, .245, .215], F)
    g.add(tube(bez(w + [-.02, -.055, .02], w + [.02, .06, .01], w + [.075, .17, -.03], n=7), [.004, .008, .009, .009, .008, .006, .003], 6).color('#F8FAFC').gloss(.3).bone('handR'), ball(1, 12, 8).scale(.026, .072, .008).rot('z', -24).move(*(w + [.055, .125, -.012])).color('#F8FAFC').gloss(.2).bone('handR'))
    g.palm = w
    for s, n in SIDES:   # лапки обхватывают край
        x = s * g.leg
        g.add(ball(1, 11, 8).scale(.062, .050, .065).move(x, .058, .055).color(c).gloss(.12).bone('leg' + n))
        for k in (-1, 0, 1):
            g.add(tube(bez((x + k * .012, .040, .085), (x + k * .032, .046, .150), (x + k * .038, .008, .178), n=5), [.020, .021, .019, .014, .004], 7).color('#F59E0B').gloss(.5).bone('leg' + n))
    # Хвост.
    g.add(blob(lambda p: s_cap(np.stack([p[:, 0], (p[:, 1] - .12) * 2.4, p[:, 2]], 1), (0, .10, -.17), (0, -.12, -.33), .095, .070), .014, 240).color(d).gloss(.12).bone('body'))
    g.save(1.12, k=.94, hold=(.20, .25, .22))


def vjik():
    g = Guy('vjik', hip=.33, neck=.72, arm=(.190, .655), leg=.095, reach=(.045, .12), fore=.155)
    skin, d, sp, sp2 = '#F6D5A8', '#C08A4E', '#6B4528', '#A97546'
    g.torso(skin, w=.175, h=.18, d=.155, y=.51, gloss=.2)
    face = lambda p: smin(smin(s_ell(p, (0, 1.005, 0), (.300, .265, .275)), s_ell(p, (0, .895, .05), (.225, .115, .195)), .08), s_cap(p, (0, .930, .20), (0, .945, .335), .088, .036), .06)
    g.skull(grad((.80, d), (.98, skin), (1.2, '#FFEFD2')), face, 1500, gloss=.2)
    # Иголки: растут назад и вверх.
    rnd = np.random.default_rng(5)
    for i in range(50):
        t = i / 50
        y = 1 - 1.55 * t
        a = i * 2.39996
        o = np.array([np.sin(a) * np.sqrt(max(1 - y * y, 0)), y, np.cos(a) * np.sqrt(max(1 - y * y, 0))], F)
        if o[2] > .30 + .35 * max(o[1] - .55, 0) or (o[1] < -.15 and o[2] > -.1):
            continue
        b = np.array([0, 1.005, -.01], F) + o * [.285, .250, .262]
        dirn = o * [1, .9, 1] + np.array([0, .10, -.62], F)
        dirn = dirn / np.linalg.norm(dirn) * rnd.uniform(.135, .185)
        g.add(tube([b, b + dirn], [.056, .002], 5).color(lambda v, n, b=b, q=dirn: mix(hexc(sp), hexc(sp2), smooth(.02, .15, ln(v - b)))).gloss(.25).bone('head'))
    for i in range(22):
        y, a = .44 + .30 * (i / 22), np.pi + ((i * 2.39996) % (2 * np.pi) - np.pi) * .50
        b = np.array([np.sin(a) * .150, y, np.cos(a) * .135], F)
        o = np.array([np.sin(a), .25, np.cos(a)], F)
        g.add(tube([b, b + o * .125 + [0, -.02, 0]], [.046, .002], 5).color(lambda v, n, b=b: mix(hexc(sp), hexc(sp2), smooth(.02, .11, ln(v - b)))).gloss(.25).bone('body'))
    g.ears('round', d, '#F9A8D4', at=(.215, 1.180), h=.085, w=.080, lean=34, z=.05)
    g.eyes(.108, 1.030, .088, iris='#3B1D06', pr=.54, lid=14, skin=skin, look=(-.06, .02), sizes=(1, 1.04)).brows(.112, 1.145, .11, .017, 10, sp)
    g.add(ball(.036, 13, 10).scale(1.15, .95, .9).move(0, .955, .375).color('#1F1410').gloss(.95).bone('head'), ball(.010, 7, 5).move(-.012, .970, .402).color('#FFFFFF').emit(.8).noao().bone('head'))
    g.grin(.862, .16, .062, tongue='#FF6FA8', teeth=((0, .036, .024, True),)).cheeks(.190, .945, .036)
    # Лётные очки на лбу, шарф, форменная жилетка со светлой полосой.
    st = [snap(lambda p: s_ell(p, (0, 1.005, 0), (.300, .265, .275)), np.array([np.cos(t) * .6, 1.175 - .030 * np.sin(t), np.sin(t) * .6], F)) for t in np.linspace(0, 2 * np.pi, 27)[:-1]]
    g.add(tube(st, .021, 7, closed=True).color(DARK).gloss(.3).bone('head'))
    for s, _ in SIDES:
        q = g.on(s * .084, 1.172, out=.026)
        m = cyl(.066, .040, .012, 20).rot('x', 68).rot('y', s * 15).move(*q)
        g.add(m.color(GOLD).gloss(.9).bone('head'), cyl(.052, .044, .012, 18).rot('x', 68).rot('y', s * 15).move(*(q + [s * .002, .003, .008])).color('#67E8F9').gloss(.98).emit(.35).bone('head'))
    g.shell(UNI, .385, .690, out=.018, thick=.015, tris=760, gloss=.25, cut=opened(lambda y: .020 + .16 * np.clip(y - .56, 0, 1)))
    g.add(blob(lambda p: np.maximum(np.maximum(np.abs(g.tf(p) - .034) - .008, np.abs(p[:, 1] - .505) - .018), .020 - np.abs(p[:, 0]) - np.where(p[:, 2] < 0, 9, 0)) - .002, .011, 420).color('#FDE68A').emit(.35).gloss(.5).bone('body'))
    a = np.linspace(0, 2 * np.pi, 23)[:-1]
    g.add(tube([(np.cos(t) * .150, .735 + .012 * np.sin(3 * t), np.sin(t) * .140) for t in a], .043, 8, closed=True).color('#F43F5E').shade(1.1, .8).gloss(.12).bone('body'))
    g.m.bone('scarf', 'body', (-.09, .73, -.13))
    g.add(tube(bez((-.09, .735, -.14), (-.16, .74, -.26), (-.13, .64, -.36), n=7), [.030, .036, .038, .038, .037, .034, .026], 6).scale(1.2, 1, 1).color('#F43F5E').gloss(.12).bone('scarf'))
    # Рюкзак с посылкой.
    g.add(rbox(.245, .275, .150, .045, 2).move(0, .575, -.245).color(UNI).shade(1.05, .85).gloss(.25).bone('body'), rbox(.190, .100, .040, .018, 1).move(0, .510, -.330).color(UNI2).gloss(.25).bone('body'))
    g.add(rbox(.210, .150, .130, .014, 1).rot('y', 7).move(0, .785, -.255).color('#D9A066').gloss(.15).bone('body'), rbox(.040, .153, .133, .006, 1).rot('y', 7).move(0, .785, -.255).color('#F8E3B4').gloss(.3).bone('body'))
    g.arms(skin, .040, hand='mitten', skin='#F8FAFC', size=1.0, gloss=.2).legs(skin, .046, pants=UNI2, hem=.20, foot='shoe', shoe='#F43F5E', sole='#F8FAFC', size=1.16)
    for s, n in SIDES:   # крылышки на кроссовках
        for k in range(3):
            b = np.array([s * .152, .085 + k * .020, -.015 - k * .006], F)
            g.add(tube([b, b + [s * .030, .030 + k * .010, -.055], b + [s * .040, .052 + k * .022, -.105]], [.014, .015, .003], 6).color('#F8FAFC').gloss(.3).bone('leg' + n))
    g.save(1.42, k=.94)


def gaechka():
    g = Guy('gaechka', hip=.36, neck=.76, arm=(.205, .690), leg=.100, reach=(.045, .13), fore=.165)
    c, d, l = '#94A3B8', '#3F4A60', '#EEF2FA'
    g.torso(grad((.38, d), (.75, c)), w=.190, h=.19, d=.165, y=.545, gloss=.14)

    def face(v, n):
        x, y = np.abs(v[:, 0]), v[:, 1]
        base = mix(mix(np.tile(hexc(d), (len(v), 1)), hexc(c), smooth(.86, 1.10, y)), hexc(l), smooth(.93, .87, y) * (v[:, 2] > .05))
        mask = np.exp(-(((x - .125) / .125) ** 4 + ((y - 1.040 + .25 * (x - .12)) / .070) ** 4)) * (v[:, 2] > 0)
        brow = np.exp(-(((x - .13) / .13) ** 4 + ((y - 1.150) / .032) ** 4)) * (v[:, 2] > 0)
        return mix(mix(base, hexc(l), brow), hexc('#1E2433'), mask * .92)
    g.skull(face, lambda p: smin(smin(s_ell(p, (0, 1.045, 0), (.310, .265, .275)), s_ell(p, (0, .925, .06), (.260, .125, .215)), .08), s_cap(p, (0, .950, .20), (0, .945, .285), .082, .050), .05), 2100, gloss=.14)
    g.ears('round', d, '#F9A8D4', at=(.225, 1.240), h=.110, w=.092, lean=28)
    g.eyes(.125, 1.045, .086, white='#FFFBEB', iris='#065F46', pr=.52, lid=22, skin='#2A3245', look=(-.07, .02), sizes=(1, 1.05))
    g.nose(.965, (.036, .028, .028), '#111827', out=.012, gloss=.95).grin(.878, .20, .068, tongue='#FF6FA8', teeth=((-.050, .026, .032, True), (.050, .026, .032, True)))
    for s, _ in SIDES:
        for k, dy in enumerate((.02, -.01)):
            q = g.on(s * .105, .925 + dy * .7, out=.003)
            g.add(tube([q, q + [s * .10, dy * 1.5, -.02], q + [s * .175, dy * 3 - .01, -.07]], [.0052, .004, .002], 5).color('#F8FAFC').gloss(.3).noao().bone('head'))
    # Сварочные очки на лбу.
    st = [snap(lambda p: s_ell(p, (0, 1.045, 0), (.310, .265, .275)), np.array([np.cos(t) * .6, 1.205 - .035 * np.sin(t), np.sin(t) * .6], F)) for t in np.linspace(0, 2 * np.pi, 27)[:-1]]
    g.add(tube(st, .023, 7, closed=True).color('#5B3A1E').gloss(.3).bone('head'))
    for s, _ in SIDES:
        q = g.on(s * .088, 1.200, out=.028)
        g.add(cyl(.070, .046, .012, 20).rot('x', 66).rot('y', s * 15).move(*q).color('#F59E0B').gloss(.85).bone('head'), cyl(.054, .050, .012, 18).rot('x', 66).rot('y', s * 15).move(*(q + [s * .002, .004, .008])).color('#22D3EE').gloss(.98).emit(.35).bone('head'))
    overalls(g, .19, y=.42, bib=(.110, .695), straps=.745)
    # Пояс с инструментами.
    g.belt(.468, '#7C4A21', GOLD, out=.038, r=.024)
    for x, col, tip in ((.150, '#FF4267', '#C9D3EA'), (.185, GOLD, '#C9D3EA'), (-.160, '#73FF57', '#C9D3EA')):
        q = g.on(x, .455, g.tf, .055)
        g.add(tube([q + [0, .055, 0], q + [0, -.010, 0]], .016, 8).color(col).gloss(.6).bone('body'), tube([q + [0, .055, 0], q + [0, .105, 0]], .007, 6).color(tip).gloss(.95).bone('body'))
    q = g.on(-.195, .435, g.tf, .055)
    g.add(facet(cyl(.040, .026, .006, 6)).rot('x', 90).rot('y', -45).move(*q).color('#C9D3EA').gloss(.95).bone('body'))
    g.arms(c, .045, hand='claw', skin=d, size=1.08, claws='#E2E8F0', gloss=.14).legs(c, .052, pants=UNI, hem=.15, foot='boot', shoe='#7C4A21', sole=DARK, size=1.10, boot=.16)
    pts = bez((0, .44, -.16), (.02, .36, -.42), (.30, .50, -.56), (.24, .82, -.46), n=15)
    r = np.array([.040, .055, .068, .078, .085, .090, .093, .094, .092, .088, .080, .068, .050, .028, .004])
    g.m.bone('tail', 'body', pts[0]).bone('tail2', 'tail', pts[8])
    for k in range(7):   # полосатый хвост
        i = k * 2
        g.add(tube(pts[i:i + 3], r[i:i + 3], 10).color(d if k % 2 else c).gloss(.12).bone('tail' if k < 4 else 'tail2'))
    # Гаечный ключ.
    w = g.palm + np.array([0, -.01, .030], F)
    g.m.bone('tool', 'handR', w)
    jaw = lambda p: np.maximum(np.maximum(np.hypot(p[:, 0], p[:, 1]) - .080, np.abs(p[:, 2]) - .018), -np.maximum(np.abs(p[:, 0]) - .033, -p[:, 1] - .012)) - .004
    g.add(sdf(jaw, (-.10, -.10, -.03), (.10, .10, .03), .008, 420).rot('x', 90).move(*(w + [0, .0, .300])).color('#DCE4F2').gloss(.96).bone('tool'))
    g.add(rbox(.040, .026, .280, .010, 1, sub=.08).move(*(w + [0, 0, .105])).color('#DCE4F2').gloss(.96).bone('tool'), rbox(.046, .034, .110, .014, 1).move(*(w + [0, 0, .010])).color('#FF4267').gloss(.5).bone('tool'))
    g.save(1.46)


def bip():
    g = Guy('bip', hip=.24, neck=.66, legs=False, arm=(.215, .560), reach=(.060, .10), fore=.125, body=.30)
    w, d, t = '#F1F5F9', DARK, '#25D9DE'
    f = lambda p: smin(s_ell(p, (0, .475, 0), (.200, .175, .185)), s_ell(p, (0, .370, 0), (.150, .11, .14)), .06)
    g.torso(w, f, tris=900, gloss=.75)
    g.add(blob(lambda p: np.maximum(np.abs(f(p) - .006) - .010, np.abs(p[:, 1] - .400) - .030) - .003, .012, 420).color(UNI).gloss(.7).bone('body'))
    q = g.on(0, .520, f, .004)
    g.add(cyl(.052, .020, .007, 20).rot('x', 90).move(*q).color(d).gloss(.7).bone('body'), cyl(.036, .022, .006, 18).rot('x', 90).move(*(q + [0, 0, .004])).color(t).emit(1.4).noao().bone('body'))
    g.add(cyl(.070, .060, .012, 16).move(0, .665, 0).color(d).gloss(.6).bone('body'))
    # Голова-монитор со скруглениями и наушниками.
    head = lambda p: s_box(p, (0, .905, 0), (.255, .195, .190), .120)
    g.skull(w, head, 1100, gloss=.78)
    g.add(screen(head, (0, .905), .400, .270, .090, .06, .26, 'head', out=.006))
    rim = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, .905, 0), (.212, .147, .5), .095)) - .014, np.abs(head(p) - .002) - .014) - .004
    g.add(sdf(lambda p: np.maximum(rim(p), .03 - p[:, 2]), (-.27, .70, .02), (.27, 1.10, .24), .0125, 620).color(UNI).gloss(.75).bone('head'))
    for s, _ in SIDES:
        g.add(cyl(.072, .052, .018, 18).rot('z', 90).move(s * .262, .905, 0).color(UNI).gloss(.75).bone('head'), cyl(.040, .060, .012, 16).rot('z', 90).move(s * .266, .905, 0).color(t).emit(.9).noao().bone('head'))
    g.m.bone('antenna', 'head', (.08, 1.09, 0))
    g.add(cyl(.034, .026, .008, 14).move(.08, 1.102, 0).color(d).gloss(.6).bone('antenna'), tube([(.08, 1.10, 0), (.09, 1.19, 0), (.075, 1.255, 0)], .009, 6).color('#C9BEE6').gloss(.9).bone('antenna'), ball(.032, 12, 9).move(.074, 1.275, 0).color('#73FF57').emit(1.5).noao().bone('antenna'))
    # Одно большое колесо-шар в вилке.
    for s, _ in SIDES:
        g.add(tube(bez((s * .125, .345, 0), (s * .175, .27, 0), (s * .150, .165, 0), n=6), .028, 9).color(d).gloss(.6).bone('body'), cyl(.045, .030, .010, 14).rot('z', 90).move(s * .152, .160, 0).color(UNI).gloss(.75).bone('body'))
    g.m.bone('wheel', 'body', (0, .160, 0))
    g.add(ball(1, 22, 15).scale(.120, .160, .160).move(0, .160, 0).color(lambda v, n: np.where((np.abs(v[:, 0]) < .028)[:, None], hexc(t), hexc('#3B2C5C'))).gloss(.6).bone('wheel'))
    for k in range(8):
        a = 2 * np.pi * k / 8
        g.add(rbox(.060, .012, .034, .004, 0).rot('x', np.degrees(a)).move(0, .160 + np.cos(a) * .158, np.sin(a) * .158).color('#F1F5F9').gloss(.6).bone('wheel'))
    g.arms(d, .028, hand='mitten', skin=w, size=.98, gloss=.75)
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(ball(.052, 13, 10).move(*sh).color(UNI).gloss(.75).bone('arm' + n), ball(.036, 11, 8).move(*el).color('#C9BEE6').gloss(.85).bone('hand' + n), cyl(.048, .050, .014, 14).move(*(el + [s * .006, -.085, .010])).color(UNI).gloss(.75).bone('hand' + n))
    g.save(1.36, k=1.0)


def ada():
    g = Guy('ada', hip=.42, neck=.82, arm=(.190, .755), leg=.088, reach=(.040, .15), fore=.185)
    w, d, t = '#EEF2FA', DARK, '#25D9DE'
    f = lambda p: smin(smin(s_ell(p, (0, .70, 0), (.165, .135, .135)), s_ell(p, (0, .56, 0), (.110, .10, .105)), .06), s_ell(p, (0, .46, 0), (.150, .085, .135)), .05)
    g.torso(UNI, f, tris=900, gloss=.45)
    for y, h in ((.640, .018), (.455, .016)):   # светоотражающие полосы
        g.add(blob(lambda p: np.maximum(np.abs(f(p) - .004) - .008, np.abs(p[:, 1] - y) - h) - .002, .010, 420).color('#FDE68A').emit(.4).gloss(.6).bone('body'))
    q = g.on(0, .735, f, .004)
    g.add(cyl(.044, .018, .006, 20).rot('x', 90).move(*q).color(d).gloss(.7).bone('body'), cyl(.030, .020, .006, 18).rot('x', 90).move(*(q + [0, 0, .004])).color(t).emit(1.5).noao().bone('body'))
    # Гладкое лицо андроида, линии-швы, каска.
    g.add(tube([(0, .79, 0), (0, .90, .005)], .050, 12).color(d).gloss(.5).bone('body'))
    g.skull(grad((.86, '#C7D0E4'), (1.05, w)), lambda p: smin(s_ell(p, (0, 1.095, 0), (.290, .265, .270)), s_ell(p, (0, .960, .055), (.180, .120, .175)), .10), 1300, gloss=.70)
    g.eyes(.108, 1.075, .094, white='#F0FDFF', iris='#0891B2', pr=.56, lid=16, skin='#B8C4DC', look=(-.05, .02), sizes=(1, 1.10), glow=.15)
    for s, _ in SIDES:
        for k in range(3):   # ресницы
            a = np.radians(38 + k * 24)
            q = g.on(s * .108, 1.075) + np.array([s * np.cos(a) * .096, np.sin(a) * .102, .008], F)
            g.add(tube([q, q + [s * np.cos(a) * .034, np.sin(a) * .030, .012]], [.007, .002], 5).color(d).bone('head'))
        p = [g.on(s * x, y, out=.002) for x, y in ((.110, .960), (.165, .985), (.205, 1.030), (.262, 1.040))]
        g.add(tube(p, .005, 5).color(t).emit(1.0).noao().thin().bone('head'))
        g.add(cyl(.058, .040, .014, 16).rot('z', 90).move(s * .285, 1.080, -.01).color(UNI).gloss(.7).bone('head'), ball(.020, 9, 7).move(s * .308, 1.080, -.01).color(t).emit(1.2).noao().bone('head'))
    g.grin(.925, .11, .044, tongue='#67E8F9').cheeks(.180, .985, .032, '#F9A8D4')
    g.hair('#F59E0B', lambda p: 1.205 + .22 * p[:, 2] - p[:, 1], .030, 900, .70)
    brim = lambda p: np.maximum(np.abs(p[:, 1] - (1.212 + .22 * p[:, 2])) - .010, np.hypot(p[:, 0] / .325, p[:, 2] / .325) * .325 - .325) - .005
    g.add(blob(brim, .013, 700).color('#D97706').gloss(.70).bone('head'))
    g.add(blob(lambda p: np.maximum(np.maximum(np.abs(g.hf(p) - .036) - .014, np.abs(p[:, 0]) - .030), 1.225 + .22 * p[:, 2] - p[:, 1]) - .003, .011, 300).color('#FBBF24').gloss(.7).bone('head'))
    q = g.on(0, 1.300, out=.045)
    g.add(cyl(.038, .040, .010, 16).rot('x', 78).move(*q).color('#C9D3EA').gloss(.9).bone('head'), cyl(.027, .044, .010, 14).rot('x', 78).move(*(q + [0, .001, .005])).color('#FFFBEB').emit(2.2).noao().bone('head'))
    # Хвост из светящихся проводов.
    g.m.bone('tail2', 'head', (0, 1.10, -.26))
    for k, (x, col) in enumerate(((-.045, UNI), (0, t), (.045, '#F472B6'), (-.022, d), (.022, UNI))):
        g.add(tube(bez((x, 1.13, -.255), (x * 1.6, 1.10, -.42), (x * 2.4, .86, -.40), (x * 1.6, .74, -.30), n=9), np.linspace(.021, .014, 9), 7).color(col).gloss(.6).emit(.8 if col == t else .0).bone('tail2'), ball(.020, 9, 7).move(x * 1.6, .735, -.295).color('#C9D3EA').gloss(.9).bone('tail2'))
    g.add(cyl(.070, .040, .012, 14).rot('x', 80).move(0, 1.125, -.275).color('#F59E0B').gloss(.7).bone('tail2'))
    g.arms(w, .036, sleeve=UNI, cuff=d, skin=w, size=.98, gloss=.7).legs(w, .042, pants=UNI, hem=.17, foot='boot', shoe=d, sole=t, size=1.0, boot=.18, gloss=.5)
    g.belt(.500, d, GOLD, f=f, out=.012, r=.018)
    # Планшет с чертежом в левой руке, отвёртка-сканер в правой.
    b = g.palm * [-1, 1, 1] + np.array([.03, .0, .075], F)
    g.add(rbox(.175, .225, .018, .014, 1).rot('x', -30).move(*b).color(d).gloss(.7).bone('handL'), rbox(.150, .195, .006, .004, 1).rot('x', -30).move(*(b + [0, .005, .011])).color('#0E7490').emit(.6).noao().bone('handL'))
    for k in range(3):
        g.add(rbox(.100 - k * .02, .008, .004, .001, 0).rot('x', -30).move(*(b + [0, .058 - k * .042, .016 - (.058 - k * .042) * .577])).color('#A5F3FC').emit(1.6).noao().thin().bone('handL'))
    w0 = g.palm + np.array([0, -.005, .030], F)
    g.m.bone('tool', 'handR', w0)
    g.add(tube([w0 + [0, 0, -.045], w0 + [0, 0, .080]], .021, 10).color('#F59E0B').gloss(.6).bone('tool'), tube([w0 + [0, 0, .080], w0 + [0, 0, .200]], .010, 8).color('#DCE4F2').gloss(.95).bone('tool'), ball(.022, 10, 8).move(*(w0 + [0, 0, .212])).color(t).emit(2.2).noao().bone('tool'))
    g.save(1.55)


def madam_veil():
    g = Guy('madam_veil', hip=.48, neck=.86, arm=(.180, .795), legs=False, reach=(.045, .15), fore=.185, body=.42)
    c, l = '#E4DEF5', '#FFFFFF'
    skirt = [.115, .115, .150, .205, .255, .285, .275]
    f = lambda p: smin(smin(s_ell(p, (0, .755, 0), (.150, .125, .120)), s_ell(p, (0, .64, 0), (.105, .09, .095)), .05),
                       smax(np.hypot(p[:, 0], p[:, 2]) - np.interp(p[:, 1], [.24, .30, .38, .48, .56, .64, .70], skirt[::-1]) - .020 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 8 + p[:, 1] * 6) * np.clip(.62 - p[:, 1], 0, 1) * 2.4,
                            np.maximum(.245 + .040 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 8 + 1) - p[:, 1], p[:, 1] - .68), .02) * .8, .04)
    g.torso(lambda v, n: mix(mix(hexc('#C4B5FD'), hexc(UNI), smooth(.25, .42, v[:, 1])), hexc(UNI2), smooth(.62, .80, v[:, 1])), f, tris=2100, gloss=.40, emit=.04)
    rim = [np.array([np.sin(a), 0, np.cos(a)]) * (.281 + .020 * np.sin(a * 8 + 1.6)) + [0, .252 + .040 * np.sin(a * 8 + 1), 0] for a in np.linspace(0, 2 * np.pi, 65)[:-1]]
    g.add(tube(rim, .011, 6, closed=True).color(GOLD).gloss(.95).emit(.15).bone('body'))
    g.add(tube([(0, .84, 0), (0, .93, .005)], .042, 12).color(c).gloss(.4).bone('body'))
    # Жемчуг и бейдж администратора.
    for k in range(15):
        a = 2 * np.pi * k / 15
        g.add(ball(.017, 9, 7).move(np.sin(a) * .092, .872 - .030 * np.cos(a), np.cos(a) * .078 + .012).color('#FFFDF5').gloss(.95).emit(.08).bone('body'))
    badge(g, .070, .765, f, .016)
    g.belt(.640, GOLD, None, f=f, out=.006, r=.014)
    g.skull(grad((.90, '#B9AEDB'), (1.10, c), (1.4, l)), lambda p: smin(s_ell(p, (0, 1.135, 0), (.275, .260, .260)), s_ell(p, (0, 1.005, .055), (.170, .115, .165)), .10), 1300, gloss=.35, emit=.05)
    g.eyes(.102, 1.120, .090, white='#FFFFFF', iris='#6D28D9', pr=.54, lid=40, skin='#A78BFA', look=(-.06, .0), sizes=(1, 1.10)).brows(.106, 1.232, .11, .011, -14, '#4C1D95')
    for s, _ in SIDES:
        for k in range(3):
            a = np.radians(34 + k * 22)
            q = g.on(s * .102, 1.120) + np.array([s * np.cos(a) * .094, np.sin(a) * .100, .010], F)
            g.add(tube([q, q + [s * np.cos(a) * .044, np.sin(a) * .036, .014]], [.008, .002], 5).color('#2E1065').bone('head'))
    lips = lambda p: smin(np.minimum(s_ell(p, (-.020, .985, .222), (.026, .014, .020)), s_ell(p, (.020, .985, .222), (.026, .014, .020))), s_ell(p, (0, .972, .222), (.032, .014, .020)), .01)
    g.add(blob(lips, .0065, 200).color('#E11D48').gloss(.9).bone('head')).cheeks(.170, 1.035, .034, '#F9A8D4')
    # Волосы-пучок, шляпка с пером и вуаль.
    g.hair('#4C1D95', lambda p: smin(1.262 + .05 * np.abs(p[:, 0]) - p[:, 1], p[:, 2] + .02 + .30 * np.clip(1.12 - p[:, 1], 0, 1), .05), .036, 1100, .55)
    g.add(blob(lambda p: s_ell(p, (0, 1.250, -.265), (.120, .115, .105)) - .006 * np.sin(p[:, 1] * 70 + p[:, 0] * 30), .014, 420).color('#4C1D95').gloss(.55).bone('head'))
    g.m.bone('hat', 'head', (.085, 1.375, .02))
    h = join(cyl(.200, .020, .008, 28), cyl(.120, .095, .022, 24).move(0, .050, 0)).rot('z', -17).rot('x', 9).move(.085, 1.385, .02)
    g.add(h.color(UNI).gloss(.45).bone('hat'), tube([np.array([np.cos(t) * .124, .022, np.sin(t) * .124]) for t in np.linspace(0, 2 * np.pi, 25)[:-1]], .014, 7, closed=True).rot('z', -17).rot('x', 9).move(.085, 1.385, .02).color(GOLD).gloss(.95).bone('hat'))
    g.add(tube(bez((.175, 1.40, .02), (.30, 1.58, -.02), (.40, 1.56, -.12), (.42, 1.44, -.16), n=10), [.010, .028, .042, .050, .052, .049, .042, .031, .018, .003], 7).scale(1, 1, .45, at=(.3, 1.5, -.06)).color('#F9A8D4').gloss(.2).bone('hat'))
    veil = lambda p: np.maximum(np.maximum(np.abs(g.hf(p) - .060) - .003, .5 * (np.abs(p[:, 0] - .02) - .245)), np.maximum(1.130 + .10 * np.abs(p[:, 0]) - p[:, 1], p[:, 1] - 1.36))
    g.add(blob(lambda p: np.maximum(veil(p), .02 - p[:, 2]), .017, 420).color('#DDD6FE').halo(.09).bone('head'))
    # Гарнитура.
    g.add(tube(bez((.268, 1.09, .02), (.255, .98, .16), (.11, .955, .265), n=8), .009, 6).color(DARK).gloss(.6).bone('head'), ball(.022, 10, 8).move(.108, .955, .267).color('#73FF57').emit(.8).noao().bone('head'), cyl(.050, .036, .014, 16).rot('z', 90).move(.278, 1.095, .0).color(DARK).gloss(.6).bone('head'))
    g.arms(c, .032, hand='hand', sleeve=UNI2, cuff=GOLD, skin='#F8FAFC', size=.94, gloss=.35)
    b = g.palm * [-1, 1, 1] + np.array([.03, .0, .070], F)
    g.add(rbox(.160, .210, .016, .012, 1).rot('x', -30).move(*b).color('#F8FAFC').gloss(.7).bone('handL'), rbox(.136, .180, .006, .004, 1).rot('x', -30).move(*(b + [0, .005, .010])).color('#4C1D95').emit(.25).noao().bone('handL'))
    for k, wd in enumerate((.04, .07, .055, .09)):
        yy = -.055 + k * .036
        g.add(rbox(wd, .020, .004, .001, 0).rot('x', -30).move(*(b + [-.050 + wd / 2, yy + .005, .015 - yy * .577])).color('#73FF57' if k == 3 else '#C4B5FD').emit(1.3).noao().thin().bone('handL'))
    g.save(1.70, ground=False)


def dr_flask():
    g = Guy('dr_flask', hip=.46, neck=.84, arm=(.205, .770), legs=False, reach=(.050, .14), fore=.18, body=.36)
    f = lambda p: smin(s_ell(p, (0, .725, 0), (.175, .150, .145)), smax(np.hypot(p[:, 0], p[:, 2] * 1.08) - np.interp(p[:, 1], [.28, .34, .50, .70], [.225, .225, .175, .140]), np.maximum(.30 - p[:, 1], p[:, 1] - .72), .02) * .9, .05)
    g.torso(UNI, lambda p: f(p) + .014, tris=700, gloss=.3)
    g.shell('#F8FAFC', .30, .86, f=f, out=.004, thick=.014, tris=1200, gloss=.2, cut=opened(lambda y: .018 + .30 * np.clip(y - .62, 0, 1) + .22 * np.clip(.42 - y, 0, 1)))
    for y in (.44, .53):
        g.add(ball(.014, 9, 7).move(*g.on(.045, y, f, .024)).color(UNI2).gloss(.6).noao().bone('body'))
    for s, _ in SIDES:   # лацканы, карман с ручками
        g.add(tube([g.on(s * (.018 + .30 * max(y - .62, 0)), y, f, .022) for y in (.62, .70, .78, .85)], [.006, .018, .022, .012], 6).color('#E2E8F0').gloss(.2).bone('body'))
    q = g.on(-.105, .690, f, .022)
    g.add(rbox(.075, .070, .014, .008, 1).move(*q).color('#E2E8F0').gloss(.2).bone('body'))
    for k, c in enumerate(('#FF4267', '#38BDF8', GOLD)):
        g.add(tube([q + [-.022 + k * .022, .0, .002], q + [-.022 + k * .022, .058, .002]], .0075, 6).color(c).gloss(.6).bone('body'))
    g.bow((0, .830, .130), .075, UNI2)
    # Антигравитационная подставка вместо ног.
    g.add(cyl(.175, .045, .016, 26).move(0, .305, 0).color('#C9BEE6').gloss(.85).bone('body'), cyl(.120, .060, .018, 24, r2=.075).rot('x', 180).move(0, .262, 0).color(DARK).gloss(.6).bone('body'))
    g.m.bone('jet', 'body', (0, .235, 0))
    g.add(lathe([(0, .225), (.085, .230), (.105, .215), (.060, .150), (.0, .085)], 20).color('#67E8F9').emit(1.4).noao().bone('jet'))
    # Голова-колба: стекло, зелёная жижа с глазами, пузырьки, пробка.
    prof = [(.05, .86), (.235, .880), (.285, .930), (.275, 1.000), (.190, 1.160), (.095, 1.300), (.085, 1.390), (.105, 1.405)]
    R = lambda y: np.interp(y, [a[1] for a in prof], [a[0] for a in prof])
    liquid = lambda p: smax((np.hypot(p[:, 0], p[:, 2]) - R(p[:, 1]) + .020) * .82, np.maximum(.885 - p[:, 1], p[:, 1] - 1.155 - .012 * np.sin(p[:, 0] * 22)), .02)
    g.skull(grad((.88, '#15803D'), (1.0, '#4ADE80'), (1.16, '#D9F99D')), liquid, 1100, gloss=.95, emit=.30)
    g.hf = lambda p: smax((np.hypot(p[:, 0], p[:, 2]) - R(p[:, 1])) * .82, np.maximum(.875 - p[:, 1], p[:, 1] - 1.40), .01)
    g.add(lathe([(.196, 1.150), (.146, 1.225), (.100, 1.300), (.090, 1.345), (.088, 1.392)], 28).color(grad((1.15, '#BBF7D0'), (1.26, '#CFF8F4'), (1.40, '#EFFFFD'))).gloss(.98).emit(.16).bone('head'))
    g.add(lathe(prof, 30).color('#D9FBFF').halo(.22).bone('head'), tube([(np.cos(t) * .100, 1.402, np.sin(t) * .100) for t in np.linspace(0, 2 * np.pi, 25)[:-1]], .015, 7, closed=True).color('#E0F7FF').gloss(.98).emit(.15).bone('head'))
    g.add(tube(bez((-.200, .950, .175), (-.165, 1.09, .125), (-.105, 1.22, .085), n=7), [.003, .012, .015, .015, .013, .009, .002], 6).color('#FFFFFF').glow().emit(.7).bone('head'))
    g.hf, glass = liquid, g.hf
    g.eyes(.100, 1.035, .090, .45, iris='#14532D', pr=.46, lid=22, skin='#4ADE80', look=(-.06, .02), sizes=(1.08, .94))
    g.grin(.925, .20, .058, dark='#052E16', tongue='#A3E635', teeth=((-.030, .034, .024, True), (.014, .034, .024, True)))
    # Очки поверх стекла и всклокоченные «брови».
    g.hf = glass
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    for s, _ in SIDES:
        q = g.on(s * .100, 1.035, out=.030)
        g.add(tube([q + [np.cos(t) * .098, np.sin(t) * .098, -.02 * np.cos(t) * s] for t in a], .012, 7, closed=True).color(DARK).gloss(.6).noao().bone('head'))
        for k in range(3):
            q = np.array([s * (.080 + k * .040), 1.185 - k * .012, .165 - k * .02], F)
            g.add(tube([q, q + [s * (.010 + k * .022), .055 - k * .006, .015], q + [s * (.030 + k * .034), .095 - k * .016, .0]], [.020, .017, .002], 6).color('#F8FAFC').gloss(.15).bone('head'))
    g.m.bone('cap', 'head', (0, 1.40, 0))
    g.add(cyl(.082, .085, .014, 18, r2=.095).move(0, 1.430, 0).color('#C08A4E').gloss(.12).bone('cap'))
    for k, (x, y, z, r) in enumerate(((.03, 1.20, .02, .022), (-.04, 1.245, -.02, .016), (.01, 1.300, .01, .013), (-.10, 1.12, .12, .018), (.12, 1.09, -.10, .024), (-.02, 1.165, .08, .014))):
        g.add(ball(r, 10, 8).move(x, y, z).color('#ECFCCB').emit(.6).gloss(.95).noao().bone('head'))
    g.arms('#F8FAFC', .042, sleeve='#F8FAFC', cuff='#E2E8F0', hand='hand', skin=UNI, size=1.05, gloss=.35)
    # Пробирка — появляется, когда идут опыты.
    w = g.palm + np.array([0, .0, .040], F)
    g.m.bone('tool', 'handR', w)
    tubev = lathe([(0, -.115), (.024, -.105), (.030, -.080), (.030, .085), (.036, .092)], 14)
    g.add(tubev.move(*w).color('#D9FBFF').halo(.45).bone('tool'), lathe([(0, -.108), (.020, -.100), (.024, -.080), (.024, .010), (0, .012)], 14).move(*w).color('#F472B6').emit(.9).noao().bone('tool'))
    for k in range(3):
        g.add(ball(.014 - k * .003, 8, 6).move(*(w + [.008 * (-1) ** k, .050 + k * .038, 0])).color('#FBCFE8').emit(1.).noao().bone('tool'))
    g.save(1.60, ground=False)


def phasik():
    g = Guy('phasik', hip=.42, neck=.66, arm=(.185, .625), legs=False, reach=(.070, .09), fore=.13, body=.36)
    c, d, l = '#A855F7', '#6B21A8', '#E9D5FF'
    f = lambda p: smin(s_ell(p, (0, .545, 0), (.170, .165, .150)), s_ell(p, (0, .42, 0), (.130, .12, .12)), .05)
    g.torso(lambda v, n: mix(mix(np.tile(hexc(d), (len(v), 1)), hexc(c), smooth(.36, .60, v[:, 1])), hexc(l), smooth(.08, .13, v[:, 2]) * smooth(.105, .07, np.abs(v[:, 0]))), f, tris=900, gloss=.4)
    g.skull(grad((.70, d), (.90, c), (1.15, '#C084FC')), lambda p: smin(s_ell(p, (0, .930, 0), (.310, .250, .270)), s_ell(p, (0, .815, .05), (.225, .11, .190)), .09), 1400, gloss=.4)
    g.eyes(.118, .930, .104, white='#FDF4FF', iris='#4C1D95', pr=.58, slit=.75, lid=14, skin=c, look=(-.05, .03), sizes=(1, 1.05), glow=.2).brows(.122, 1.060, .12, .016, 14, d)
    g.grin(.800, .24, .080, tongue='#F472B6', teeth=((-.070, .026, .040, True), (.070, .026, .040, True))).cheeks(.205, .860, .036, '#F9A8D4').nose(.875, (.022, .018, .020), '#F472B6')
    g.ears('sharp', c, '#F9A8D4', at=(.270, 1.000), h=.20, w=.080, lean=62)
    # Рожки, между которыми искрит портал.
    g.pair(bez((.125, 1.130, .02), (.185, 1.26, .03), (.125, 1.345, .05), n=7), [.044, .041, .036, .029, .021, .012, .002], '#FDE68A', 'head', 9, .6)
    g.m.bone('spin', 'head', (0, 1.330, .045))
    a = np.linspace(0, 2 * np.pi, 21)[:-1]
    g.add(tube([(np.cos(t) * .066, 1.330 + np.sin(t) * .066, .045) for t in a], .012, 7, closed=True).color('#67E8F9').emit(1.8).noao().bone('spin'))
    for k in range(3):
        t = 2 * np.pi * k / 3
        g.add(tube([(np.cos(t + u) * (.056 - .044 * u / 1.6), 1.330 + np.sin(t + u) * (.056 - .044 * u / 1.6), .045) for u in np.linspace(0, 1.6, 6)], [.010, .009, .008, .006, .004, .002], 5).color('#F0ABFC').emit(1.8).noao().bone('spin'))
    # Крылышки, хвост со стрелкой, плащик.
    for s, n in SIDES:
        g.bone('wing' + n, 'body', (s * .10, .62, -.13))
        out = np.array([(.10, .62), (.20, .80), (.38, .80), (.36, .68), (.29, .665), (.27, .575), (.19, .60)], F) * [s, 1]
        w1, w2 = prism(out, .018, .004), prism(out, .018, .004).scale(1, 1, -1)
        for q in (w1, fix_winding(w2)):
            g.add(q.rot('y', s * -20, (s * .1, 0, 0)).move(0, 0, -.15).color('#D946EF').shade(1.1, .75).gloss(.4).bone('wing' + n))
    g.tail(bez((0, .42, -.12), (0, .34, -.34), (-.22, .42, -.42), (-.24, .66, -.36), n=11), np.linspace(.028, .016, 11), c, gloss=.4)
    g.add(blob(lambda p: s_poly(np.stack([(p[:, 0] + .245), p[:, 1] - .675], 1), [(-.055, 0), (0, -.018), (.055, 0), (0, .090)]) * .8 + np.maximum(np.abs(p[:, 2] + .355) - .012, 0), .010, 140).color('#D946EF').gloss(.4).bone('tail2'))
    g.belt(.468, UNI2, GOLD, f=f, out=.010, r=.016)
    g.arms(c, .038, hand='mitten', skin='#F8FAFC', size=1.05, gloss=.4)
    # Он наполовину вышел из портала: кольцо и воронка вместо ног.
    for r, yy, th, col, e in ((.260, .315, .030, '#22D3EE', 1.3), (.205, .322, .012, '#F0ABFC', 1.6)):
        g.add(tube([(np.cos(t) * r, yy, np.sin(t) * r) for t in np.linspace(0, 2 * np.pi, 33)[:-1]], th, 8, closed=True).color(col).emit(e).noao().bone('body'))
    n, k = 40, 7
    T, U = np.meshgrid(np.linspace(0, 2 * np.pi, n + 1), np.linspace(0, 1, k))
    rr = .255 * (1 - U) + .10 * U
    P = np.stack([np.cos(T) * rr, .315 - .055 * U, np.sin(T) * rr], 2).reshape(-1, 3)
    i, j = np.meshgrid(np.arange(k - 1), np.arange(n), indexing='ij')
    q = (i * (n + 1) + j).ravel()
    fs = np.vstack([np.stack([q, q + n + 1, q + n + 2], 1), np.stack([q, q + n + 2, q + 1], 1)])
    w = (.5 + .5 * np.sin(T * 4 + U * 6)).reshape(-1)
    for sg in (1, -1):
        m = fix_winding(Mesh(P + [0, .004 * sg, 0], np.tile([0, sg, 0], (len(P), 1)), fs.copy()))
        m.c = mix(mix(np.tile(hexc('#3B0764'), (len(P), 1)), hexc('#22D3EE'), w * .8), hexc('#1E0B3B'), U.reshape(-1))
        m.e = (.35 + 1.1 * w * (1 - U.reshape(-1))).astype(F)
        g.add(m.noao().bone('body'))
    for i in range(7):
        t = 2 * np.pi * i / 7 + .4
        g.add(ball(.012 + .005 * (i % 3), 8, 6).move(np.cos(t) * (.29 + .05 * (i % 2)), .36 + .07 * (i % 4), np.sin(t) * (.29 + .05 * (i % 2))).color('#A5F3FC' if i % 2 else '#F5D0FE').emit(2.).noao().bone('body'))
    g.save(1.42, ground=False, k=1.04)


def zhuzha():
    """Дрон-помощник в виде пчёлки: летает, под брюшком — захват для коробок."""
    g = Guy('zhuzha', hip=.60, neck=.62, legs=False, arms=False, body=.62)
    f = lambda p: smin(s_ell(p, (0, .74, .06), (.215, .195, .190)), s_ell(p, (0, .72, -.18), (.185, .170, .215)), .07)

    def coat(v, n):
        z = v[:, 2]
        k = ((np.floor((z + .42) / .085)).astype(int) % 2 == 0) & (z < .02)
        return np.where(k[:, None], hexc(UNI2), mix(hexc('#F59E0B'), hexc('#FDE047'), smooth(.58, .86, v[:, 1])))
    g.torso(coat, f, tris=3000, gloss=.55)
    g.hf = f
    g.add(tube([(0, .70, -.375), (0, .69, -.42), (0, .675, -.475)], [.040, .026, .002], 9).color('#C9D3EA').gloss(.95).bone('body'))
    # Экран-мордочка.
    g.add(screen(f, (0, .755), .300, .215, .085, .05, .30, 'body', out=.008))
    rim = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, .755, 0), (.160, .118, .5), .090)) - .012, np.abs(f(p) - .006) - .014) - .004
    g.add(sdf(lambda p: np.maximum(rim(p), .04 - p[:, 2]), (-.22, .58, .02), (.22, .93, .30), .0115, 560).color(DARK).gloss(.7).bone('body'))
    # Крылья из стекла, усики-антенны.
    for s, n in SIDES:
        g.bone('wing' + n, 'body', (s * .09, .90, -.08))
        for (a, b, r, q) in (((s * .10, .905, -.07), (s * .44, 1.02, -.12), .115, .42), ((s * .09, .90, -.13), (s * .33, .93, -.27), .085, .36)):
            L = np.subtract(b, a)
            w = ball(1, 20, 8).scale(np.linalg.norm(L) * .5, .007, r * .72).rot('z', np.degrees(np.arctan2(L[1], abs(L[0]))) * s).rot('y', np.degrees(np.arctan2(-L[2], abs(L[0]))) * s).move(*((np.array(a) + b) / 2))
            g.add(w.color(lambda v, n: mix(hexc('#A5F3FC'), hexc('#F4FEFF'), .5 + .5 * np.sin(v[:, 0] * 60))).gloss(.95).emit(.35).noao().bone('wing' + n))
        g.add(ball(.034, 11, 8).move(s * .09, .90, -.10).color(DARK).gloss(.7).bone('body'))
    g.m.bone('antenna', 'body', (0, .92, .10))
    g.pair(bez((.055, .91, .11), (.075, 1.03, .13), (.135, 1.08, .19), n=6), .011, DARK, 'antenna', 6)
    for s, _ in SIDES:
        g.add(ball(.028, 11, 8).move(s * .137, 1.083, .193).color('#73FF57').emit(1.4).noao().bone('antenna'))
    # Захват.
    g.add(rbox(.20, .040, .20, .016, 1).move(0, .565, -.03).color('#C9BEE6').gloss(.85).bone('body'))
    for s, _ in SIDES:
        for z in (-.10, .05):
            g.add(tube([(s * .085, .56, z), (s * .155, .50, z), (s * .150, .425, z), (s * .120, .405, z)], [.016, .015, .013, .009], 7).color(DARK).gloss(.7).bone('body'))
    g.add(ball(.024, 10, 8).move(0, .550, .085).color('#FF4267').emit(1.3).noao().bone('body'))
    g.save(1.22, topbone='body', hold=(0, .48, 0), ground=False, strength=.8, k=.98)


ALL = {f.__name__: f for f in (bobo, bubble, owlbert, vjik, gaechka, bip, ada, madam_veil, dr_flask, phasik, zhuzha)}


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
