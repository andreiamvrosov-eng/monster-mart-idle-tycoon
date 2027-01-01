"""Покупатели Monster Mart, часть вторая: 44 гостя. Запуск: python3 customers.py [имя ...]"""
import sys
from mm.geo import *
from mm.char import *
from mm.guy import *

GOLD, VIOLET, DEEP = '#FFD447', '#8B5CF6', '#1E1338'


def opened(w):
    """Разрез одежды спереди: w(y) — половина ширины на высоте y."""
    return lambda p: np.where(p[:, 2] > 0, np.abs(p[:, 0]) - w(p[:, 1]), 9)
# ---------- обычные ----------

def goblin():
    g = Guy('goblin', hip=.38, neck=.76, arm=(.20, .70), leg=.10)
    c, d, l = '#84CC16', '#4D7C0F', '#BEF264'
    g.torso(grad((.38, d), (.62, c), (.82, l)), w=.185, h=.19, d=.165, y=.55)
    g.skull(grad((.80, d), (1.02, c), (1.30, l)), lambda p: smin(smin(s_ell(p, (0, 1.03, 0), (.335, .265, .30)), s_ell(p, (0, .915, .07), (.25, .14, .225)), .09), s_ell(p, (0, 1.17, .16), (.22, .05, .12)), .06))
    for s, _ in SIDES:   # длинные острые уши
        ear = lambda p: s_cap(np.stack([p[:, 0], p[:, 1], p[:, 2] * 1.9], 1), (s * .27, 1.03, -.04), (s * .64, 1.20, -.16), .100, .014)
        g.add(blob(lambda p: smax(ear(p), -s_cap(np.stack([p[:, 0], p[:, 1], p[:, 2] * 1.9], 1), (s * .34, 1.055, .055), (s * .56, 1.155, -.02), .052, .010), .012), .013, 420).color(lambda v, n: mix(hexc(c), hexc('#F9A8D4'), smooth(.25, .75, n[:, 2]) * smooth(.30, .36, np.abs(v[:, 0])) * smooth(.60, .52, np.abs(v[:, 0])) * .75)).gloss(.3).bone('head'))
    a = np.linspace(0, 2 * np.pi, 17)[:-1]
    g.add(tube([(.50 + np.cos(t) * .032, 1.02 + np.sin(t) * .032, -.06) for t in a], .010, 6, closed=True).color(GOLD).gloss(.95).emit(.1).bone('head'))
    g.eyes(.130, 1.055, .092, white='#FFF3A3', iris='#3B1D06', pr=.42, lid=40, skin=c, look=(-.12, -.05), sizes=(1, .92))
    g.brows(.135, 1.165, .15, .020, 16, '#3F6212')
    g.add(blob(lambda p: smin(s_cap(p, (0, 1.045, .285), (0, 1.000, .365), .030, .046), s_ball(p, (0, 1.000, .365), .050), .03), .011, 300).color(grad((.94, '#65A30D'), (1.06, c))).gloss(.5).bone('head'))
    g.grin(.905, .29, .085, teeth=((-.080, .036, .044, False), (.090, .032, .038, False)), tongue=None)
    for k, (x, z, t) in enumerate(((0, 0, 0), (-.05, .02, -18), (.055, -.01, 20))):
        g.add(tube(bez((x, 1.27, z), (x * 1.6, 1.38, z), (x * 3.2, 1.42 - abs(x), z - .03), n=6), [.022, .020, .016, .012, .008, .003], 6).color('#3F6212').gloss(.2).bone('head'))
    # Жилетка нараспашку, штаны, мешок за спиной.
    g.shell('#8B5A2B', .46, .80, out=.016, thick=.013, hem=.018, cut=opened(lambda y: .062 + .10 * np.abs(y - .56)), tris=620)
    for y in (.52, .60):
        g.add(ball(.014, 8, 6).move(*g.on(.092, y, g.tf, .030)).color(GOLD).gloss(.9).bone('body'))
    g.pants('#5B3A1E', w=.180, y=.42, top=.46).belt(.455, '#3B2412', GOLD, out=.022)
    g.arms(c, .043, hand='hand', size=1.05).legs(c, .046, pants='#5B3A1E', hem=.24, foot='bare', size=1.12, ragged=.012)
    sack = lambda p: smin(s_ell(p, (-.03, .66, -.27), (.20, .20, .165)), s_cap(p, (.02, .84, -.22), (.05, .90, -.20), .050, .070), .05)
    g.add(blob(sack, .016, 620).color(lambda v, n: mix(hexc('#A97B42'), hexc('#E3B873'), smooth(.48, .88, v[:, 1] + .03 * noise(v, 22)))).gloss(.12).bone('body'))
    g.add(tube([(.035 + np.cos(t) * .052, .845, -.215 + np.sin(t) * .052) for t in a], .014, 6, closed=True).color('#F43F5E').gloss(.3).bone('body'))
    g.add(rbox(.10, .10, .014, .010, 1).rot('y', 20).rot('z', 12).move(-.09, .64, -.432).color('#65A30D').gloss(.1).bone('body'))
    g.add(tube([(.09, .82, -.12), (.16, .79, .02), (.11, .70, .155), (0, .58, .20), (-.13, .50, .14)], .016, 7).color('#5B3A1E').gloss(.3).bone('body'))
    g.save(1.44, k=.96)


def mushroom_man():
    g = Guy('mushroom_man', hip=.26, neck=.84, arm=(.215, .50), leg=.095, reach=(.055, .09), fore=.14)
    stem = lambda p: smin(s_ell(p, (0, .42, 0), (.235, .20, .215)), smax(s_ell(p, (0, .66, 0), (.215, .34, .195)), p[:, 1] - .94, .03), .06)
    g.torso(grad((.24, '#D9B98C'), (.55, '#FFE9C7'), (.95, '#FFF7E8')), stem, tris=1000)
    g.hf = stem

    def cap(p):
        d = smax(s_ell(p, (0, .95, -.03), (.42, .34, .41)), -(p[:, 1] - .92 + .10 * p[:, 2] + .04 * np.cos(np.hypot(p[:, 0], p[:, 2]) * 6)), .035)
        return smax(d, -s_ell(p, (0, .86, -.03), (.31, .115, .30)), .03)
    dots = [(0, .3, .100), (72, .66, .078), (150, .54, .092), (225, .68, .068), (290, .52, .088), (18, .98, .058), (110, 1.06, .064), (185, 1.04, .060), (260, 1.06, .056), (325, 1.0, .062)]

    def paint(v, n):
        base = mix(hexc('#BE123C'), hexc('#FB4668'), smooth(.88, 1.22, v[:, 1]))
        return mix(base, mix(hexc('#E8C9A0'), hexc('#FFE9C7'), .5 + .5 * np.sin(np.arctan2(v[:, 0], v[:, 2]) * 34)), smooth(-.2, -.6, n[:, 1]))
    for a, t, r in dots:
        q = snap(cap, np.array([np.sin(np.radians(a)) * np.sin(t) * .5, .95 + np.cos(t) * .5, np.cos(np.radians(a)) * np.sin(t) * .5 - .03], F))
        g.add(sdf(lambda p: np.maximum(np.abs(cap(p) - .004) - .008, ln(p - q) - r) - .003, q - r * 1.2, q + r * 1.2, r / 8, 190).color('#FFF7E8').gloss(.5).noao().bone('head'))
    g.add(blob(cap, .0155, 1700).color(paint).gloss(.6).bone('head'))
    g.eyes(.092, .640, .080, iris='#3B1D06', pr=.52, lid=30, skin='#F3D9AE', parent='body', look=(-.06, .04))
    g.grin(.530, .14, .064, bone='body').cheeks(.158, .565, .034, bone='body')
    g.arms('#FFEBCB', .040, hand='mitten', size=.92).legs('#F3D9AE', .052, foot='boot', shoe='#92562B', sole='#5B3A1E', size=.98, boot=.17)
    # Листик на шляпке и улитка-пассажир.
    leaf = lambda p: smax(s_ell(p, (0, 0, 0), (.085, .010, .045)), np.abs(p[:, 0]) - .083, .004)
    g.add(blob(lambda p: leaf(p - np.array([0, .4, 0], F)), .009, 180).move(0, -.4, 0).rot('z', 24).rot('y', 35).move(.27, 1.195, .06).color('#65A30D').shade(1.3, .8).gloss(.5).bone('head'))
    sh = np.array([-.17, 1.265, .06], F)
    g.add(ball(.052, 14, 10).scale(1, 1, .72).move(*sh).color(lambda v, n: mix(hexc('#F59E0B'), hexc('#FDE68A'), .5 + .5 * np.sin(np.arctan2(v[:, 1] - sh[1], v[:, 0] - sh[0]) * 1.0 + np.hypot(v[:, 0] - sh[0], v[:, 1] - sh[1]) * 170))).gloss(.8).bone('head'))
    g.add(tube([sh + [-.055, -.040, 0], sh + [.03, -.046, 0], sh + [.080, -.030, 0], sh + [.092, .010, 0]], [.010, .020, .020, .017], 8).color('#C4B5FD').gloss(.6).bone('head'))
    for z in (-.012, .012):
        g.add(tube([sh + [.092, .015, z], sh + [.102, .052, z * 1.8]], .005, 5).color('#C4B5FD').bone('head'), ball(.009, 7, 5).move(*(sh + [.103, .058, z * 1.9])).color('#1B0F33').gloss(.9).bone('head'))
    g.save(1.34, hold=(.28, .28, .08))


def bat():
    g = Guy('bat', hip=.62, neck=.90, legs=False, arms=False, body=.62)
    c, d, l = '#7C3AED', '#4C1D95', '#A78BFA'
    body = lambda p: smin(s_ell(p, (0, .86, 0), (.285, .270, .265)), s_ell(p, (0, .70, 0), (.20, .15, .19)), .10)
    g.torso(lambda v, n: mix(mix(hexc(d), hexc(c), smooth(.55, .92, v[:, 1])), hexc('#C4B5FD'), smooth(.12, .24, v[:, 2]) * smooth(.80, .70, v[:, 1]) * .85), body, tris=1700, gloss=.22)
    g.hf = body
    g.ears('sharp', c, '#F9A8D4', at=(.155, 1.065), h=.27, w=.098, lean=20, bone='body')
    g.eyes(.105, .905, .094, iris='#1B0F33', pr=.56, lid=16, skin=c, parent='body', look=(-.10, .04))
    g.nose(.845, (.026, .020, .022), '#F472B6', bone='body').grin(.812, .17, .060, bone='body', teeth=((-.048, .020, .038, True), (.048, .020, .038, True)))
    g.cheeks(.185, .835, .034, bone='body')
    for k, x in enumerate((-.045, 0, .045)):
        g.add(tube(bez((x, 1.115, .03), (x * 1.5, 1.20, .05), (x * 2.4, 1.215, .09), n=6), [.024, .022, .017, .012, .007, .002], 6).color(d).gloss(.2).bone('body'))
    # Перепончатые крылья.
    for s, n in SIDES:
        g.bone('wing' + n, 'body', (s * .235, .90, -.03))
        top = bez((.22, .92), (.40, 1.16), (.66, 1.13), (.80, 1.02), n=10)[:, :2]
        low = [(.80, 1.02), (.755, .84), (.66, .775), (.60, .86), (.545, .70), (.455, .655), (.42, .765), (.36, .635), (.27, .625), (.22, .74)]
        w = prism(np.vstack([top, low[1:]]) * [s, 1], .020, .004)
        back = prism(np.vstack([top, low[1:]]) * [s, 1], .020, .004).scale(1, 1, -1)
        back.f = back.f[:, ::-1]
        for q in (w, fix_winding(back)):
            g.add(q.move(0, 0, -.05).color(lambda v, nn: mix(hexc('#6D28D9'), hexc('#C084FC'), smooth(.62, 1.05, v[:, 1]))).gloss(.35).bone('wing' + n))
        g.add(tube(np.column_stack([top * [s, 1], np.full(10, -.05)]), np.linspace(.030, .014, 10), 7).color(d).gloss(.3).bone('wing' + n))
        for q in ((.66, .775), (.455, .655), (.27, .625)):
            g.add(tube([(s * .52, 1.13, -.05), (s * (q[0] + .52) / 2, (q[1] + 1.13) / 2, -.055), (s * q[0], q[1], -.05)] if q[0] > .4 else [(s * .24, .92, -.05), (s * .27, .78, -.055), (s * q[0], q[1], -.05)], [.016, .012, .007], 6).color(d).gloss(.3).bone('wing' + n))
        g.add(tube([(s * .80, 1.02, -.05), (s * .835, 1.07, -.03)], [.013, .003], 6).color('#FFF3DC').gloss(.6).bone('wing' + n))
        g.add(tube([(s * .075, .575, .02), (s * .085, .52, .03)], .022, 7).color(d).gloss(.3).bone('body'))
        for z in (-.02, .02, .055):
            g.add(tube([(s * .085, .515, .03), (s * .087, .487, .035 + z), (s * .087, .470, .045 + z)], [.017, .015, .006], 6).color(d).gloss(.3).bone('body'))
    g.bow((0, .715, .205), .085, '#FF4267')
    g.save(1.24, hold=(.0, .47, .12), topbone='body', ground=False, strength=.8)


def rocks(name, k, cols, moss=None, seed=1, eyes=None, glow=None, extra=None, emit=0., gloss=.18, vary=.10, rough=.028, smoothness=.05):
    """Каменный великан: туловище, плечи, кулаки и ступни из гранёных валунов."""
    g = Guy(name, hip=.36, neck=.86, arm=(.375, .80), leg=.150, reach=(.055, .19), fore=.24)
    base, light = cols[0], cols[1]

    def paint(v, n):
        c = mix(hexc(base), hexc(light), smooth(-.2, .9, n[:, 1] * .55 + noise(v, 9, seed) * .7 + .25))
        return mix(c, hexc(moss), smooth(.55, .80, n[:, 1] + .30 * noise(v, 13, seed + 3)) * smooth(.62, .95, v[:, 1])) if moss else c

    def rock(f, tris, bone, sd=0):
        w = lambda p: f(p) + rough * noise(p, 15, seed + sd) + rough * .5 * noise(p, 31, seed + sd + 5)
        return g.add(facet(blob(w, .021, tris).color(paint), vary, seed + sd).gloss(gloss).emit(emit).bone(bone))
    g.tf = lambda p: smin(s_ell(p, (0, .70, 0), (.375, .275, .285)), s_ell(p, (0, .46, 0), (.265, .165, .225)), .08)
    rock(g.tf, 900, 'body')
    g.hf = lambda p: smin(s_ell(p, (0, 1.06, .045), (.250, .205, .225)), s_ell(p, (0, .955, .11), (.215, .095, .185)), .05)
    rock(g.hf, 760, 'head', 1)
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        rock(lambda p: smin(s_ell(p, sh, (.145, .140, .145)), s_cap(p, sh, el, .085, .080), .04), 340, 'arm' + n, 2 + s)
        rock(lambda p: smin(s_cap(p, el, el - [0, .12, 0], .085, .100), s_ell(p, el + [s * .005, -.205, .02], (.125, .125, .130)), .05), 460, 'hand' + n, 5 + s)
        rock(lambda p: smax(smin(s_cap(p, (s * .15, .34, 0), (s * .155, .15, 0), .105, .110), s_ell(p, (s * .155, .065, .040), (.130, .080, .160)), .05), -p[:, 1], .01), 460, 'leg' + n, 8 + s)
    g.palm = g.el + np.array([.005, -.30, .05], F)
    if glow:   # светящиеся трещины
        crack = lambda p: np.abs(noise(p, 11, seed + 20)) - .012
        for f, b in ((g.tf, 'body'), (g.hf, 'head')):
            g.add(blob(lambda p: np.maximum(np.abs(f(p) + rough * noise(p, 15, seed + (0 if b == 'body' else 1)) - .012) - .012, np.maximum(crack(p) * .12, .30 - p[:, 1] if b == 'body' else np.abs(p[:, 1] - 1.2) - .16)), .014, 700).color(glow).emit(1.7).noao().bone(b))
    return g


def stone_monster():
    g = rocks('stone_monster', 1, ('#6B7690', '#B6C1D4'), '#65A30D', seed=3)
    g.eyes(.098, 1.075, .066, .30, white='#FFFBEB', iris='#1F2937', pr=.50, lid=52, skin='#8391A8', look=(-.05, -.05))
    g.brows(.100, 1.165, .17, .030, -6, '#5A657D')
    g.grin(.965, .17, .040, dark='#2A3142', tongue=None, teeth=((-.035, .032, .026, False), (.040, .030, .024, False)))
    q = np.array([-.10, 1.255, .03], F)
    g.add(tube([q, q + [.004, .05, 0], q + [-.008, .095, .01]], .008, 6).color('#4D7C0F').bone('head'))
    for k in range(6):
        a = k * np.pi / 3
        g.add(ball(.024, 9, 6).scale(1, .45, 1).move(-.108 + np.cos(a) * .031, 1.352, .042 + np.sin(a) * .031).color('#F9A8D4').gloss(.3).emit(.08).bone('head'))
    g.add(ball(.021, 9, 7).move(-.108, 1.362, .042).color(GOLD).gloss(.4).emit(.15).bone('head'))
    g.save(1.42)


def little_alien():
    g = Guy('little_alien', hip=.37, neck=.74, arm=(.185, .68), leg=.095)
    c, d, l = '#4ADE80', '#15803D', '#BBF7D0'
    suit = '#D5DDF0'
    g.torso(suit, w=.170, h=.19, d=.150, y=.54, chest=.155, gloss=.55)
    g.skull(grad((.80, d), (1.00, c), (1.36, l)), lambda p: smin(s_ell(p, (0, 1.10, -.01), (.375, .295, .315)), s_ell(p, (0, .90, .05), (.205, .145, .185)), .13), gloss=.55)
    g.dark_eyes(.150, 1.045, .088, 1.38, -26)
    g.grin(.885, .11, .046).cheeks(.232, .945, .036, '#86EFAC')
    g.m.bone('antenna', 'head', (0, 1.36, -.02))
    g.pair(bez((.075, 1.36, -.02), (.10, 1.46, -.02), (.17, 1.54, .02), n=7), np.linspace(.016, .010, 7), c, 'antenna')
    for s, _ in SIDES:
        g.add(ball(.040, 12, 9).move(s * .172, 1.560, .022).color('#FDE047').gloss(.6).emit(1.5).noao().bone('antenna'))
    # Серебряный скафандрик с эмблемой.
    ring = lambda p: s_torus(p, (0, .775, .005), .125, .030)
    g.add(blob(ring, .012, 340).color('#8B5CF6').gloss(.6).bone('body'))
    g.star(0, .60, .050, '#8B5CF6', emit=.5)
    g.belt(.470, '#8B5CF6', GOLD, out=.012, r=.018)
    for x, k in ((.085, '#FF4267'), (-.085, '#38BDF8')):
        g.add(ball(.017, 9, 7).move(*g.on(x, .655, g.tf, .006)).color(k).emit(.9).noao().bone('body'))
    g.pants(suit, w=.168, y=.42, top=.46, gloss=.5)
    g.arms(suit, .042, sleeve=suit, cuff='#8B5CF6', hand='mitten', skin=c, size=.95).legs(suit, .050, pants=suit, hem=.16, foot='boot', shoe='#8B5CF6', sole='#5B34C9', boot=.16)
    g.save(1.62, k=.86)


def sand_monster():
    g = Guy('sand_monster', hip=.05, neck=.78, arm=(.29, .70), legs=False, reach=(.07, .14), fore=.17, body=.05)
    base = '#D99A2B'

    def f(p):
        a, y = np.arctan2(p[:, 0], p[:, 2]), p[:, 1]
        r = np.interp(y, [-.1, .03, .12, .30, .60, .85, 1.02, 1.18, 1.3], [.50, .49, .40, .315, .300, .310, .300, .20, .02]).astype(F)
        r = r + .014 * np.sin(y * 46 + a * 2) * smooth(1.05, .80, y) + .020 * np.sin(a * 5 + y * 9) * smooth(.3, .02, y)
        return smax(smax((np.hypot(p[:, 0], p[:, 2] / .94) - r) * .82, -y + .002, .02), y - 1.27, .03)
    sand = lambda v, n: np.clip(mix(mix(hexc('#A86A16'), hexc(base), smooth(0, .35, v[:, 1])), hexc('#FFE08A'), smooth(.45, 1.15, v[:, 1] + .1 * n[:, 1])) * (1 + .09 * noise(v, 90, 2) + .06 * noise(v, 38, 3))[:, None], 0, 1)
    g.torso(sand, f, tris=3000, gloss=.10)
    g.hf = f
    g.eyes(.115, .935, .088, iris='#3B1D06', pr=.46, lid=44, skin='#E7B14A', parent='body', look=(-.08, -.02))
    g.grin(.800, .20, .080, bone='body', dark='#5B3408', tongue='#FB923C', teeth=((.045, .036, .030, True),))
    # Замок из песка на голове.
    for x, z, r, h, y in ((0, -.02, .105, .16, 1.18), (.155, .02, .060, .10, 1.13), (-.150, .03, .060, .11, 1.135)):
        g.add(cyl(r * 1.08, h, .010, 16, r2=r * .94).move(x, y + h * .5, z).color(sand).gloss(.1).bone('head'))
        for k in range(6 if r > .1 else 5):
            a = 2 * np.pi * k / (6 if r > .1 else 5) + .3
            g.add(rbox(r * .42, .036, r * .36, .006, 1).rot('y', np.degrees(a)).move(x + np.sin(a) * r * .76, y + h + .012, z + np.cos(a) * r * .76).color('#F2C25B').gloss(.1).bone('head'))
    g.add(tube([(0, 1.33, -.02), (0, 1.49, -.02)], .008, 6).color('#F8FAFC').gloss(.4).bone('head'))
    flag = prism([(0, 0), (.115, -.034), (0, -.072)], .010, .002)
    fl2 = flag.copy().scale(1, 1, -1)
    for q in (flag, fix_winding(fl2)):
        g.add(q.move(.004, 1.488, -.02).color('#FF4267').gloss(.3).emit(.1).bone('head'))
    # Ракушки и морская звезда.
    for x, y, c, r in ((-.17, .52, '#F9A8D4', .050), (.20, .36, '#FFF7E8', .044), (-.24, .24, '#FDBA74', .046)):
        q = g.on(x, y, out=.012)
        for k in range(5):
            t = np.radians(-60 + k * 30)
            g.add(tube([q + [0, -r * .7, 0], q + [np.sin(t) * r, np.cos(t) * r * .8, -.006]], [r * .10, r * .30], 6).color(c).shade(1.1, .8).gloss(.6).bone('body'))
    g.star(.055, .545, .062, '#FB7185', f, .05, 'body', .012)
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(lambda p: s_cap(p, sh, el, .082, .072), .014, 260).color(sand).gloss(.1).bone('arm' + n))
        g.add(blob(lambda p: smin(s_cap(p, el, el + [s * .01, -.12, .03], .072, .080), s_ell(p, el + [s * .012, -.185, .04], (.092, .080, .092)), .04) - .006 * np.sin(p[:, 1] * 60), .014, 420).color(sand).gloss(.1).bone('hand' + n))
    g.palm = g.el + np.array([.012, -.26, .07], F)
    g.save(1.56, k=.95)


def slime_guy(name, col, h=.44, w=.40, spike=0., emit=.07, eyes=(.128, .108), k=1., extra=None, lid=58, top=.955):
    """Слизень-прыгун: капля на лужице."""
    g = Guy(name, hip=.02, neck=.36, legs=False, arms=False, body=.02)

    def f(p):
        d = s_ell(p, (0, h * .92, 0), (w, h, w * .95))
        a = np.arctan2(p[:, 0], p[:, 2])
        rr = 1 + .10 * np.sin(a * 5 + .6) + .045 * np.sin(a * 9) + spike * np.abs(((a * 9 / np.pi) % 2) - 1)
        d = smin(d, s_ell(p / np.stack([rr, np.ones_like(rr), rr], 1), (0, .045, 0), (w * 1.17, .075, w * 1.15)), .10)
        if top:
            d = smin(d, s_cap(p, (0, h * 1.82, -.01), (.035, top, -.045), .075, .022), .10)
        return smax(d, .004 - p[:, 1], .012)
    g.torso(grad(*col), f, tris=2000, gloss=.96, emit=emit)
    g.hf = f
    return g


def electric_slime():
    g = slime_guy('electric_slime', ((.02, '#CA8A04'), (.35, '#FACC15'), (.80, '#FEF9C3')), spike=.13, emit=.22, top=0)
    g.eyes(.135, .490, .110, .40, iris='#3B1D06', pr=.42, lid=20, skin='#EAB308', parent='body', look=(-.10, .05), sizes=(1.05, .92))
    g.grin(.375, .26, .100, bone='body', teeth=((-.05, .046, .032, True), (.045, .046, .032, True)))
    g.cheeks(.270, .400, .034, '#FB923C', 'body')
    g.m.bone('tip', 'head', (0, .82, 0))
    for s, _ in SIDES:   # рожки-электроды с дугой между ними
        p = bez((s * .13, .76, -.02), (s * .20, .92, -.02), (s * .155, 1.04, -.01), n=7)
        g.add(tube(p, np.linspace(.050, .026, 7), 8).color('#FACC15').gloss(.9).emit(.2).bone('tip'), ball(.045, 12, 9).move(*p[-1]).color('#38BDF8').gloss(.8).emit(1.6).noao().bone('tip'))
    g.add(bolt((-.15, 1.045, -.01), (.15, 1.045, -.01), .045, 7, 3, .010, '#BAF3FF', 3).bone('tip'), bolt((-.15, 1.045, -.01), (.15, 1.045, -.01), .06, 6, 8, .007, '#BAF3FF', 3).bone('tip'))
    for a, y, sc in ((62, .42, 1.), (-66, .40, .95), (150, .46, 1.1), (-148, .44, 1.)):   # молнии на боках
        t = np.radians(a)
        q = snap(g.tf, (np.sin(t) * .5, y, np.cos(t) * .5))
        z = prism(zigzag(.15 * sc, .25 * sc), .020, .004).rot('y', 180 + a).move(*(q * [1.02, 1, 1.02]))
        g.add(z.color('#FFFBEB').emit(1.3).noao().bone('body'))
    g.save(1.10, hold=(0, .95, 0), ground=True, strength=.8, halo=(g.tf, .035, '#FDE047', .22))


def cat_head(g, c, d, l, y=1.05, ear='#F9A8D4', iris='#1B0F33', white='#FDE68A', muzzle=None, lid=24, nose='#F472B6'):
    muzzle = muzzle or l
    f = lambda p: smin(smin(s_ell(p, (0, y, 0), (.335, .275, .290)), s_ell(p, (0, y - .10, .06), (.275, .140, .230)), .08), s_ell(p, (0, y - .085, .245), (.105, .068, .075)), .05)
    g.skull(lambda v, n: mix(mix(hexc(d), hexc(c), smooth(y - .25, y + .02, v[:, 1])), hexc(muzzle), np.exp(-((v[:, 0] / .125) ** 4 + ((v[:, 1] - y + .10) / .080) ** 4)) * (v[:, 2] > .15)), f)
    g.ears('cat', c, ear, at=(.195, y + .185), h=.185, w=.125, lean=16)
    g.eyes(.140, y + .010, .098, .42, white=white, iris=iris, pr=.62, slit=.48, lid=lid, skin=c, look=(-.06, .02), glow=.18)
    g.nose(y - .062, (.027, .019, .018), nose)
    g.grin(y - .095, .12, .048, tongue='#FF6FA8', teeth=((-.034, .014, .020, True), (.034, .014, .020, True)))
    for s, _ in SIDES:
        for k, dy in enumerate((.018, -.012)):
            q = g.on(s * .115, y - .085 + dy * .8, out=.004)
            g.add(tube([q, q + np.array([s * .11, dy * 1.4 + .004, -.020], F), q + np.array([s * .20, dy * 3.2 - .010, -.070], F)], [.0055, .0042, .002], 5).color('#F8FAFC').gloss(.3).noao().bone('head'))
    return g


def night_cat():
    g = Guy('night_cat', hip=.38, neck=.77, arm=(.195, .70), leg=.100)
    c, d, l = '#6D6AF5', '#4338CA', '#C7D2FE'
    g.torso(grad((.38, d), (.80, c)), w=.180, h=.19, d=.160, y=.55)
    cat_head(g, c, d, l)
    # Толстовка с месяцем и капюшоном.
    g.shell('#1E1B4B', .42, .83, out=.018, thick=.016, tris=820, gloss=.12)
    g.add(blob(lambda p: s_torus(p, (0, .80, -.045), .150, .046), .013, 420).color('#312E81').gloss(.12).bone('body'))
    q = g.on(0, .625, g.tf)
    moon = lambda p: np.maximum(np.hypot(p[:, 0], p[:, 1] - .625) - .072, .060 - np.hypot(p[:, 0] - .036, p[:, 1] - .645))
    g.add(patch(lambda p: g.tf(p) - .036, moon, (-.10, .53, q[2] - .06), (.10, .72, q[2] + .09), .0065, 260, .003, .008).color('#FDE047').emit(.9).noao().bone('body'))
    for x in (-.045, .045):
        a = g.on(x, .775, g.tf, .036)
        g.add(tube([a, a + [0, -.06, .006], a + [x * .2, -.105, .006]], .0075, 5).color('#E0E7FF').gloss(.3).bone('body'))
    g.pants('#312E81', w=.176, y=.42, top=.45)
    g.arms(c, .043, sleeve='#1E1B4B', cuff='#4338CA', hand='mitten', skin=l, size=.98).legs(c, .050, pants='#312E81', hem=.15, foot='paw', shoe=l, size=1.05)
    g.tail(bez((0, .46, -.15), (.02, .42, -.38), (.20, .62, -.52), (.10, .90, -.42), n=12), np.linspace(.044, .036, 12), c, l)
    g.save(1.42)


def mech_spider():
    g = Guy('mech_spider', hip=.50, neck=.66, legs=False, arms=False, body=.50)
    c, d, metal = '#F97316', '#9A3412', '#C9BEE6'
    body = lambda p: smin(s_ell(p, (0, .56, .04), (.265, .215, .250)), s_ell(p, (0, .62, -.24), (.225, .205, .225)), .05)
    g.torso(grad((.36, d), (.55, c), (.80, '#FDBA74')), body, tris=1700, gloss=.75)
    g.hf = body
    for z, r in ((-.115, .238), (-.30, .214)):   # швы корпуса
        a = np.linspace(0, 2 * np.pi, 25)[:-1]
        g.add(tube([snap(body, (np.cos(t) * r, .60 + np.sin(t) * r, z)) for t in a], .011, 6, closed=True).color('#3B2C5C').gloss(.6).bone('body'))
    # Глаза-объективы: два больших и четыре маленьких.
    for s, n in SIDES:
        q = g.on(s * .105, .585)
        g.add(cyl(.088, .055, .014, 20).rot('x', 90).rot('y', s * 13).move(*(q - [0, 0, .005])).color('#3B2C5C').gloss(.7).bone('body'))
        g.add(cyl(.068, .050, .020, 18).rot('x', 90).rot('y', s * 13).move(*(q + [s * .004, 0, .010])).color('#FFF7D6').gloss(.95).emit(.35).bone('body'))
        g.m.bone('pupil' + n, 'body', tuple(q + [0, 0, -.05]))
        g.add(ball(.034, 12, 9).scale(1, 1, .5).move(*(q + [-s * .008, .002, .036])).color('#1B0F33').gloss(.98).noao().bone('pupil' + n), ball(.011, 8, 6).move(*(q + [-s * .008 - .012, .016, .052])).color('#FFFFFF').emit(1.4).noao().bone('pupil' + n))
        for x, y, r in ((.200, .675, .030), (.135, .720, .024)):
            w = g.on(s * x, y)
            g.add(ball(r, 11, 8).move(*w).color('#25D9DE').gloss(.9).emit(1.3).noao().bone('body'))
        # Жвалы.
        g.add(tube(bez((s * .075, .43, .21), (s * .115, .37, .30), (s * .035, .345, .315), n=6), [.026, .025, .021, .016, .010, .004], 7).color(metal).gloss(.85).bone('body'))
    g.grin(.480, .13, .040, bone='body', dark='#3A1030', tongue=None)
    for k in range(6):   # лапы: 0–2 справа, 3–5 слева
        s = 1 if k < 3 else -1
        i = k % 3
        a = np.radians((52, 92, 132)[i])
        o = np.array([s * np.sin(a), 0, np.cos(a)], F)
        b = np.array([0, .55, -.02 - i * .07], F) + o * [.22, 0, .16]
        g.m.bone(f'leg{k}', 'body', b)
        kn, an, ft = b + o * .20 + [0, .20, 0], b + o * .36 + [0, -.18, 0], b + o * .43 - [0, .545, 0]
        g.add(ball(.052, 12, 9).move(*b).color('#3B2C5C').gloss(.7).bone(f'leg{k}'))
        g.add(tube([b, kn], [.034, .029], 9).color(c).gloss(.75).bone(f'leg{k}'), ball(.042, 11, 8).move(*kn).color(metal).gloss(.85).bone(f'leg{k}'))
        g.add(tube([kn, an], [.031, .025], 9).color(c).gloss(.75).bone(f'leg{k}'), ball(.031, 10, 7).move(*an).color('#25D9DE').emit(.8).noao().bone(f'leg{k}'), tube([an, ft], [.022, .009], 8).color(metal).gloss(.85).bone(f'leg{k}'))
    # Гаечный узор и антенна.
    g.m.bone('antenna', 'body', (0, .80, -.25))
    g.add(cyl(.060, .030, .008, 6).move(0, .822, -.25).color(metal).gloss(.85).bone('antenna'), tube([(0, .83, -.25), (.01, .93, -.26), (.0, 1.0, -.27)], .009, 6).color(metal).gloss(.8).bone('antenna'), ball(.034, 11, 8).move(0, 1.015, -.27).color('#73FF57').emit(1.5).noao().bone('antenna'))
    g.save(.95, hold=(0, .84, .04), topbone='body')


def snowman():
    g = Guy('snowman', hip=.05, neck=.82, legs=False, arm=(.245, .70), reach=(.12, .02), fore=.17, body=.05)
    snow = lambda v, n: np.clip(mix(hexc('#A9CBEA'), hexc('#FFFFFF'), smooth(-.6, .5, n[:, 1])) * (1 + .03 * noise(v, 60, 1))[:, None], 0, 1)
    f = lambda p: smax(smin(s_ell(p, (0, .30, 0), (.365, .315, .355)), s_ell(p, (0, .665, 0), (.265, .225, .255)), .045), -p[:, 1] + .004, .02)
    g.torso(snow, f, tris=1500, gloss=.25)
    g.skull(snow, lambda p: s_ell(p, (0, 1.045, 0), (.285, .260, .275)), 1000, gloss=.25)
    g.eyes(.110, 1.075, .078, .40, iris='#1F2937', pr=.55, lid=30, skin='#DCEBFA', look=(-.06, 0))
    g.add(tube([(0, 1.02, .255), (.006, 1.012, .36), (.02, 1.02, .47)], [.044, .030, .004], 10).color('#F97316').shade(1.15, .85).gloss(.3).bone('head'))
    g.grin(.935, .19, .070, dark='#33264F', tongue='#FF6FA8').cheeks(.190, .975, .040)
    for y in (.70, .585, .40):
        g.add(ball(.027, 10, 7).scale(1, 1, .6).move(*g.on(0, y, f, .008)).color('#33264F').gloss(.7).noao().thin().bone('body'))
    # Вязаная шапка с помпоном.
    g.hair(lambda v, n: np.where((np.sin(v[:, 1] * 62) > .2)[:, None], hexc('#8B5CF6'), hexc('#6D45E0')), lambda p: 1.145 + .10 * p[:, 2] - p[:, 1], .026, 760, .08)
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(tube([(np.cos(t) * .272, 1.150 + .10 * np.sin(t) * .262, np.sin(t) * .262) for t in a], .038, 8, closed=True).color('#C4B5FD').gloss(.08).bone('head'))
    g.add(blob(lambda p: s_ball(p, (0, 1.385, -.01), .075) - .010 * noise(p, 70, 4), .013, 300).color('#FFFFFF').gloss(.08).bone('head'))
    # Шарф.
    g.add(tube([(np.cos(t) * .195, .845 + .012 * np.sin(2 * t), .005 + np.sin(t) * .185) for t in a], .050, 9, closed=True).color('#22C55E').shade(1.15, .8).gloss(.1).bone('body'))
    g.m.bone('scarf', 'body', (.11, .84, .17))
    g.add(rbox(.085, .25, .034, .012, 1, sub=.06).move(0, -.12, 0).rot('x', 9).rot('z', -8).move(.11, .845, .215).color(lambda v, n: np.where((((v[:, 1] - .5) / .05).astype(int) % 2 == 0)[:, None], hexc('#22C55E'), hexc('#FDE047'))).gloss(.1).bone('scarf'))
    for s, n in SIDES:   # руки-веточки в варежках
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(tube([sh, (sh + el) / 2 + [0, .012, 0], el], [.021, .019, .018], 7).color('#7C4A21').gloss(.12).bone('arm' + n), tube([(sh + el) / 2, (sh + el) / 2 + [s * .04, .062, .01]], [.012, .005], 6).color('#7C4A21').gloss(.12).bone('arm' + n))
        w = el + [s * .055, -.115, .05]
        g.add(tube([el, el + [s * .035, -.055, .02], w], [.018, .017, .016], 7).color('#7C4A21').gloss(.12).bone('hand' + n))
        c = w + [s * .012, -.050, .012]
        g.add(blob(lambda p: smin(s_ell(p, c, (.052, .066, .060)), s_cap(p, c + [-s * .02, .015, .035], c + [-s * .045, -.01, .070], .024, .021), .015), .012, 320).color('#FF4267').gloss(.1).bone('hand' + n), cyl(.047, .030, .010, 12).move(*(w + [0, .012, 0])).color('#F8FAFC').gloss(.1).bone('hand' + n))
    g.palm = g.el + np.array([.065, -.23, .08], F)
    g.save(1.50, k=.96)


# ---------- редкие ----------

def vampire():
    g = Guy('vampire', hip=.42, neck=.82, arm=(.200, .745), leg=.085)
    c = '#EAE2F8'
    g.torso('#2A1A48', w=.172, h=.20, d=.150, y=.60, chest=.165, gloss=.35)
    g.skull(grad((.86, '#BFB0E0'), (1.10, c)), lambda p: smin(s_ell(p, (0, 1.10, 0), (.310, .285, .290)), s_ell(p, (0, .955, .06), (.195, .130, .190)), .10))
    for s, _ in SIDES:
        g.add(blob(lambda p: s_cap(p * [1, 1, 1.7], (s * .285, 1.06, -.02), (s * .405, 1.175, -.06), .052, .010), .012, 200).color(c).gloss(.3).bone('head'))
    # Зачёсанные волосы с мысом на лбу.
    g.hair('#1E1338', lambda p: (1.235 - .115 * np.exp(-(p[:, 0] / .055) ** 2) + .06 * np.abs(p[:, 0]) / .3 - p[:, 1]) * .8 + np.where(p[:, 2] < -.02, np.clip((-.02 - p[:, 2]) * -2.6, -.34, 0), 0), .030, 1100, .75)
    g.eyes(.115, 1.075, .090, iris='#DC2626', pr=.46, lid=38, skin='#C9BCE6', look=(-.08, 0)).brows(.120, 1.190, .14, .015, 14, '#1E1338')
    g.nose(1.000, (.028, .030, .030), '#D9CDF0')
    g.grin(.935, .20, .062, dark='#5B0F1E', tongue='#FF4267', teeth=((-.052, .022, .050, True), (.052, .022, .050, True), (0, .060, .018, True)))
    # Жилет, жабо, медальон.
    g.shell('#DC2626', .47, .80, out=.012, cut=lambda p: np.where(p[:, 2] > 0, .105 - np.abs(p[:, 0]), -9), tris=420, gloss=.4)
    for y in (.52, .60, .68):
        g.add(ball(.013, 8, 6).move(*g.on(0, y, g.tf, .024)).color(GOLD).gloss(.95).noao().bone('body'))
    for k, (y, w) in enumerate(((.805, .080), (.765, .066), (.725, .048))):
        q = g.on(0, y, g.tf, .020)
        g.add(ball(1, 12, 8).scale(w, .030, .034).move(*q).color('#F8FAFC').gloss(.2).bone('body'))
    q = g.on(0, .815, g.tf, .052)
    g.add(ball(.030, 12, 9).scale(1, 1.2, .5).move(*q).color('#FF4267').gloss(.95).emit(.5).noao().bone('body'), tube([q + [np.cos(t) * .036, np.sin(t) * .043, -.004] for t in np.linspace(0, 2 * np.pi, 15)[:-1]], .009, 6, closed=True).color(GOLD).gloss(.95).bone('body'))
    g.pants('#1E1338', w=.165, y=.46, top=.50, gloss=.3)
    g.arms('#2A1A48', .042, sleeve='#2A1A48', cuff='#F8FAFC', skin=c).legs('#1E1338', .044, pants='#1E1338', hem=.14, foot='shoe', shoe='#0F0A1E', sole='#3B2C5C', gloss=.4)
    g.cape('#1E1338', '#DC2626', top=.82, bottom=.16, r0=.20, r1=.44, arc=112, collar=.27, gloss=.4)
    g.save(1.44, lift=.16, ground=False)


def werewolf():
    g = Guy('werewolf', hip=.42, neck=.84, arm=(.235, .765), leg=.115, reach=(.05, .17), fore=.20)
    c, d, l = '#A9743A', '#6B3F17', '#EBC793'
    fur = lambda v, n: np.clip(mix(mix(hexc(d), hexc(c), smooth(.4, 1.1, v[:, 1])), hexc(l), smooth(.05, .16, v[:, 2]) * smooth(.12, .06, np.abs(v[:, 0])) * smooth(.52, .60, v[:, 1]) * smooth(.86, .80, v[:, 1])) * (1 + .10 * noise(v, 70, 1))[:, None], 0, 1)
    g.torso(fur, w=.205, h=.21, d=.175, y=.62, chest=.215, tris=700, gloss=.12)
    base = lambda p: smin(smin(s_ell(p, (0, 1.11, -.01), (.315, .270, .280)), s_ell(p, (0, 1.015, .20), (.145, .105, .155)), .07), s_ell(p, (0, 1.00, .02), (.300, .130, .210)), .06)

    def head(p):   # бакенбарды клочьями
        a = np.abs(p[:, 0])
        tuft = s_cap(np.stack([a, p[:, 1], p[:, 2]], 1), (.23, 1.02, 0), (.385, .955, -.02), .080, .012)
        tuft = np.minimum(tuft, s_cap(np.stack([a, p[:, 1], p[:, 2]], 1), (.22, .96, .02), (.330, .845, 0), .070, .010))
        return smin(base(p), tuft, .04)
    g.skull(lambda v, n: np.clip(mix(mix(hexc(d), hexc(c), smooth(.86, 1.10, v[:, 1])), hexc(l), np.maximum(smooth(.17, .26, v[:, 2]) * smooth(1.09, 1.03, v[:, 1]), 0)) * (1 + .08 * noise(v, 60, 2))[:, None], 0, 1), head, 2000, gloss=.14)
    g.hf = base
    g.ears('sharp', c, '#E8A87C', at=(.175, 1.305), h=.21, w=.085, lean=16)
    g.eyes(.118, 1.145, .080, white='#FFF3A3', iris='#3B1D06', pr=.44, lid=34, skin=c, look=(-.10, 0)).brows(.120, 1.240, .16, .026, 14, d)
    g.nose(1.075, (.046, .034, .034), '#1F1410', out=.016, gloss=.9)
    g.grin(.985, .19, .058, tongue='#FF6FA8', teeth=((-.060, .022, .036, True), (.060, .022, .036, True), (-.022, .018, .018, True), (.022, .018, .018, True)))
    for k, (x, t) in enumerate(((0, 0), (-.06, -.05), (.06, .05), (-.02, -.02))):
        g.add(tube(bez((x, 1.34, .05), (x + t, 1.44, .08), (x + t * 1.6, 1.42, .17), n=6), [.036, .034, .026, .018, .010, .003], 7).color(d).gloss(.12).bone('head'))
    # Рваные джинсы и клетчатая рубаха на поясе.
    g.pants('#3B6FD4', w=.205, y=.46, top=.505, gloss=.15).belt(.498, '#5B3A1E', '#C9D3EA', out=.012, r=.018)
    plaid = lambda v, n: np.where(((np.sin(v[:, 1] * 95) > 0) ^ (np.sin(np.arctan2(v[:, 0], v[:, 2]) * 11) > 0))[:, None], hexc('#DC2626'), hexc('#7F1D1D'))
    g.add(blob(lambda p: smax(np.maximum(np.abs(g.tf(p) - .040) - .014, np.maximum(p[:, 1] - .500, (.30 + .05 * np.sin(p[:, 0] * 25)) - p[:, 1])), p[:, 2] + .02, .01), .014, 420).color(plaid).gloss(.1).bone('body'))
    g.arms(fur, .054, hand='claw', size=1.18, gloss=.14, claws='#F8FAFC').legs(fur, .056, pants='#3B6FD4', hem=.25, foot='claw', shoe=c, size=1.18, ragged=.016, gloss=.14)
    for s, n in SIDES:   # мохнатые запястья
        w = g.el * [s, 1, 1] + [s * .006, -.10, .01]
        g.add(blob(lambda p: s_ell(p, w, (.066, .055, .066)) - .010 * np.sin(np.arctan2(p[:, 0] - w[0], p[:, 2] - w[2]) * 8), .012, 220).color(d).gloss(.1).bone('hand' + n))
    g.tail(bez((0, .50, -.16), (.0, .52, -.34), (.10, .66, -.46), (.08, .86, -.42), n=12), [.045, .058, .070, .080, .086, .088, .084, .074, .060, .044, .026, .005], c, l, gloss=.12)
    g.save(1.52, k=1.04)


def alien():
    g = Guy('alien', hip=.42, neck=.86, arm=(.185, .775), leg=.085, reach=(.035, .17), fore=.19)
    c, d, l = '#22C55E', '#14803D', '#A7F3D0'
    coat, trim = '#6D28D9', '#FDE047'
    g.torso(grad((.4, d), (.9, c)), w=.165, h=.21, d=.145, y=.62, chest=.155)
    g.add(tube([(0, .80, 0), (0, .95, .01)], .060, 10).color(c).gloss(.4).bone('body'))
    g.skull(grad((.90, d), (1.10, c), (1.40, l)), lambda p: smin(s_ell(p, (0, 1.165, 0), (.270, .235, .245)), s_ell(p, (0, 1.02, .06), (.185, .110, .165)), .09), 1100, gloss=.5)
    g.eye1(0, 1.170, .098, .38, white='#FFFBEB', iris='#7C3AED', pr=.50, lid=26, skin=c)
    # Два глаза на стебельках.
    for s, n in SIDES:
        p = bez((s * .13, 1.33, 0), (s * .19, 1.45, 0), (s * .235, 1.50, .02), n=6)
        g.add(tube(p, [.030, .026, .024, .023, .023, .024], 8).color(c).gloss(.5).bone('head'))
        b, q = eye(s, p[-1] + [s * .012, .040, .02], .076, white='#FFFBEB', iris='#7C3AED', pr=.50, lid=26, skin=c, look=(-s * .10, 0))
        for x in b:
            g.m.bone(*x)
        g.add(*q)
    g.grin(1.035, .16, .055, tongue='#C084FC').cheeks(.165, 1.075, .032, '#86EFAC')
    # Дипломатический плащ со стоячим воротом.
    g.shell(coat, .30, .86, f=lambda p: smin(g.tf(p), s_cyl(p, (0, .38, 0), .205, .30, .05), .10), out=.016, thick=.014, tris=1100, gloss=.35, cut=opened(lambda y: .030 + np.abs(.62 - y) * .16))
    g.add(blob(lambda p: smax(np.maximum(np.abs(np.hypot(p[:, 0], p[:, 2] + .005) - (.115 + (p[:, 1] - .82) * .55)) - .012, np.maximum(.80 - p[:, 1], p[:, 1] - (.99 - .30 * np.clip(p[:, 2] + .02, 0, 1)))), -(np.hypot(p[:, 0], p[:, 1] - .99) - .10) - np.where(p[:, 2] < .04, 9, 0), .01), .012, 520).color(coat).gloss(.35).bone('body'))
    for s, _ in SIDES:
        pts = [g.on(s * (.040 + abs(.62 - y) * .16), y, lambda p: smin(g.tf(p), s_cyl(p, (0, .38, 0), .205, .30, .05), .10), .030) for y in (.80, .70, .60, .50, .40, .32)]
        g.add(tube(pts, .012, 6).color(trim).gloss(.8).emit(.25).bone('body'))
    q = g.on(.105, .68, g.tf, .036)
    g.add(cyl(.036, .014, .005, 16).rot('x', 90).move(*q).color(trim).gloss(.9).emit(.3).bone('body'), ball(.016, 9, 7).move(*(q + [0, 0, .012])).color('#38BDF8').emit(1.2).noao().bone('body'))
    g.arms(c, .036, sleeve=coat, cuff=trim, skin=c, size=1.05).legs('#312E81', .046, pants='#312E81', hem=.13, foot='boot', shoe='#1E1B4B', sole=trim, boot=.17)
    # Переводчик-планшет.
    w = g.palm
    g.hold(rbox(.13, .17, .020, .012, 1).rot('x', -28).move(*(w + [-.02, -.015, .070])).color('#1E1B4B').gloss(.6), rbox(.105, .135, .006, .004, 1).rot('x', -28).move(*(w + [-.02, -.010, .083])).color('#67E8F9').emit(.9).noao())
    g.save(1.66, left=True)


def ice_monster():
    g = Guy('ice_monster', hip=.38, neck=.86, arm=(.330, .82), leg=.135, reach=(.05, .19), fore=.23)
    c, d, face = '#DDF3FF', '#7CC4F5', '#3B7FC4'
    hairy = lambda f, a, s: (lambda p: f(p) + a * noise(p * [1, .45, 1], 42, s) + a * .4 * noise(p, 80, s + 1))
    fur = lambda v, n: np.clip(mix(hexc(d), hexc(c), smooth(-.5, .55, n[:, 1] + .5 * noise(v * [1, .45, 1], 42, 3))), 0, 1)
    g.tf = lambda p: smin(s_ell(p, (0, .70, -.01), (.345, .300, .280)), s_ell(p, (0, .47, 0), (.265, .170, .225)), .10)
    g.add(blob(hairy(g.tf, .020, 3), .019, 1900).color(fur).gloss(.18).bone('body'))
    g.hf = lambda p: smin(s_ell(p, (0, 1.10, .02), (.295, .265, .260)), s_ell(p, (0, .97, .08), (.240, .110, .180)), .07)
    mask = lambda p: np.maximum(np.hypot(p[:, 0] / .205, (p[:, 1] - 1.065) / .155) - 1, -p[:, 2]) * .15
    g.add(blob(hairy(lambda p: smax(g.hf(p), -np.maximum(mask(p), -(p[:, 2] - .05)), .03), .018, 5), .0165, 1500).color(fur).gloss(.18).bone('head'))
    g.add(blob(lambda p: smax(g.hf(p) + .014, np.maximum(mask(p) - .02, .05 - p[:, 2]), .02), .014, 420).color(face).gloss(.45).bone('head'))
    hf, g.hf = g.hf, (lambda p: hf_in(p))
    hf_in = lambda p: hf(p) + .014
    g.eyes(.092, 1.105, .070, .34, white='#E0F7FF', iris='#0B3A66', pr=.46, lid=36, skin='#5B9BDB', look=(-.10, 0)).brows(.100, 1.190, .15, .026, 12, '#F8FDFF')
    g.nose(1.040, (.036, .028, .030), '#2B5F9E').grin(.985, .20, .060, dark='#0B2440', tongue='#7DD3FC', teeth=((-.062, .026, .042, False), (.062, .026, .042, False)))
    # Ледяные шипы на плечах, спине и голове.
    for k, (a, b, r) in enumerate((((.10, 1.30, -.04), (.17, 1.56, -.10), .050), ((-.09, 1.31, -.04), (-.14, 1.52, -.10), .044), ((.01, 1.33, -.05), (.02, 1.66, -.12), .058),
                                   ((.30, .92, -.04), (.47, 1.16, -.10), .060), ((-.30, .92, -.04), (-.46, 1.18, -.08), .060), ((.21, .96, -.12), (.29, 1.26, -.24), .055), ((-.20, .96, -.12), (-.30, 1.24, -.24), .055),
                                   ((0, .84, -.22), (.02, 1.10, -.46), .062), ((.05, .64, -.24), (.09, .78, -.48), .050), ((-.09, .60, -.22), (-.16, .72, -.45), .046))):
        g.add(shard(a, b, r, '#7DD3FC', top='#F0FBFF', emit=.28, seed=k).bone('head' if a[1] > 1.2 else 'body'))
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(hairy(lambda p: s_cap(p, sh, el, .118, .096), .016, 7), .017, 460).color(fur).gloss(.18).bone('arm' + n))
        w = el + [s * .004, -.15, .012]
        g.add(blob(hairy(lambda p: s_cap(p, el, w, .100, .108), .016, 9), .017, 480).color(fur).gloss(.18).bone('hand' + n))
        c0 = w + [0, -.095, .02]

        def fist(p):
            q = s_ell(p, c0, (.082, .080, .080))
            for a in (-.055, 0, .055):
                q = smin(q, s_cap(p, c0 + [0, -.03, a], c0 + [-s * .012, -.095, a * 1.05 + .01], .030, .025), .02)
            return smin(q, s_cap(p, c0 + [-s * .04, 0, .035], c0 + [-s * .085, -.045, .075], .030, .024), .02)
        g.add(blob(fist, .014, 420).color(face).gloss(.45).bone('hand' + n))
        x = s * g.leg
        g.add(blob(hairy(lambda p: smax(s_cap(p, (x, .36, 0), (x * 1.05, .13, 0), .105, .112), .07 - p[:, 1], .02), .014, 11), .017, 420).color(fur).gloss(.18).bone('leg' + n))
        g.add(blob(lambda p: smax(np.minimum(s_ell(p, (x * 1.06, .055, .055), (.105, .062, .140)), np.minimum(np.minimum(s_ball(p, (x * 1.06 - .062, .042, .175), .038), s_ball(p, (x * 1.06, .042, .190), .040)), s_ball(p, (x * 1.06 + .062, .042, .175), .038))), .002 - p[:, 1], .006), .014, 420).color(face).gloss(.45).bone('leg' + n))
    g.palm = g.el + np.array([0, -.29, .05], F)
    g.save(1.70)


def fire_monster():
    g = Guy('fire_monster', hip=.62, neck=.84, arm=(.235, .80), legs=False, reach=(.09, .10), fore=.16, body=.60)
    hot = grad((.20, '#B91C1C'), (.45, '#EA580C'), (.80, '#FB923C'), (1.15, '#FDE047'), (1.45, '#FFFBEB'))

    def body(p):
        y = p[:, 1]
        sw = np.stack([.05 * np.sin((y - .3) * 9), y * 0, .04 * np.cos((y - .3) * 8)], 1) * np.clip((.62 - y) * 3, 0, 1)[:, None]
        q = p - sw
        return smin(s_ell(p, (0, .76, 0), (.225, .215, .200)), s_cap(q, (0, .62, 0), (0, .24, 0), .150, .012), .08)
    g.torso(hot, body, tris=900, gloss=.25, emit=.85)
    g.skull(hot, lambda p: smin(s_ell(p, (0, 1.07, 0), (.315, .270, .285)), s_ell(p, (0, .955, .05), (.225, .120, .195)), .08), 1200, gloss=.25, emit=.85)
    g.eyes(.122, 1.080, .092, white='#FFFBEB', iris='#7F1D1D', pr=.44, lid=26, skin='#F97316', look=(-.10, 0), glow=.5).brows(.125, 1.195, .15, .020, 14, '#7F1D1D')
    g.grin(.945, .23, .080, dark='#5B0F0F', tongue='#FDE047', teeth=((-.060, .028, .034, True), (.060, .028, .034, True)))
    # Пламя вместо волос.
    g.m.bone('flame', 'head', (0, 1.22, -.03))
    for k, (x, z, h, r, t) in enumerate(((0, 0, .40, .125, .05), (.15, -.02, .28, .090, .10), (-.15, -.02, .30, .092, -.09), (.08, -.14, .26, .090, .04), (-.08, -.14, .24, .086, -.05), (.06, .10, .22, .070, .03), (-.07, .10, .19, .066, -.04))):
        p = bez((x, 1.22, z - .03), (x + t * .2, 1.22 + h * .45, z - .02), (x + t * 1.5, 1.22 + h * .72, z - .05), (x + t * .6, 1.22 + h, z - .07), n=8)
        g.add(tube(p, r * np.array([.95, 1.05, 1.0, .85, .64, .42, .22, .03]), 9).color(grad((1.18, '#F97316'), (1.36, '#FDE047'), (1.58, '#FFFBEB'))).emit(1.15).gloss(.2).noao().bone('flame'))
    # Каменный ошейник и наручи с трещинами.
    a = np.linspace(0, 2 * np.pi, 9)[:-1]
    for k, t in enumerate(a):
        q = np.array([np.sin(t) * .190, .905 - .02 * np.cos(t), np.cos(t) * .172], F)
        g.add(facet(blob(lambda p: s_ell(p, q, (.068, .052, .056)) + .012 * noise(p, 26, k), .014, 90).color('#4A3440'), .14, k).gloss(.2).bone('body'))
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(lambda p: s_cap(p, sh, el, .062, .054), .013, 220).color(hot).emit(.85).gloss(.25).bone('arm' + n))
        w = el + [s * .02, -.13, .04]
        g.add(facet(blob(lambda p: s_cap(p, el - [0, .01, 0], w, .070, .080) + .012 * noise(p, 26, 5), .0145, 260).color('#4A3440'), .14, 3).gloss(.2).bone('hand' + n))
        g.add(blob(lambda p: np.maximum(np.abs(s_cap(p, el - [0, .01, 0], w, .070, .080)) - .012, np.abs(noise(p, 24, 9)) * .08 - .004), .011, 220).color('#FDE047').emit(1.8).noao().bone('hand' + n))
        c0 = w + [s * .006, -.085, .015]
        f = lambda p: smin(smin(s_ell(p, c0, (.062, .070, .062)), s_cap(p, c0 + [0, -.03, .01], c0 + [s * .01, -.12, .0], .035, .006), .03), s_cap(p, c0 + [-s * .02, .02, .03], c0 + [-s * .055, -.01, .06], .025, .018), .02)
        g.add(blob(f, .012, 320).color(grad((w[1] - .20, '#FDE047'), (w[1], '#F97316'))).emit(1.05).gloss(.25).bone('hand' + n))
    g.palm = g.el + np.array([.025, -.235, .07], F)
    for k, (x, y, z) in enumerate(((.30, .36, .12), (-.26, .30, -.10), (.12, .22, -.22), (-.34, 1.30, .05), (.36, 1.36, -.06))):
        g.add(ball(.018 + .005 * (k % 3), 8, 6).move(x, y, z).color('#FDE047').emit(2.2).noao().bone('body'))
    g.save(1.66, halo=(body, .05, '#FB923C', .30), ground=False, strength=.35)


def space_tourist():
    g = Guy('space_tourist', hip=.34, neck=.80, arm=(.265, .70), leg=.120, reach=(.045, .15), fore=.17)
    skin, suit, trim = '#F9A8D4', '#F1F5F9', '#F472B6'
    f = lambda p: smin(s_ell(p, (0, .575, .01), (.270, .245, .235)), s_ell(p, (0, .74, 0), (.225, .11, .19)), .07)
    palm = lambda v, n: mix(np.tile(hexc(suit), (len(v), 1)), np.where((noise(v, 34, 8) > .30)[:, None], hexc('#25D9DE'), hexc('#FB923C')), (smooth(.26, .34, np.abs(noise(v, 34, 8)))) * smooth(.42, .47, v[:, 1]))
    g.torso(palm, f, tris=1500, gloss=.4)
    g.skull(grad((.86, '#DB2777'), (1.02, skin), (1.3, '#FCE7F3')), lambda p: smin(s_ell(p, (0, 1.075, 0), (.265, .225, .235)), s_ell(p, (0, .975, .05), (.215, .11, .175)), .07), 1000, gloss=.5)
    g.eyes(.095, 1.075, .078, iris='#831843', pr=.52, lid=20, skin=skin, look=(-.06, .05)).grin(.965, .16, .070, tongue='#FB7185', teeth=((0, .070, .020, True),)).cheeks(.170, 1.000, .034, '#FB7185')
    g.pair(bez((.07, 1.28, 0), (.10, 1.36, 0), (.15, 1.385, .02), n=6), [.018, .016, .014, .013, .012, .012], skin, 'head')
    for s, _ in SIDES:
        g.add(ball(.030, 10, 8).move(s * .152, 1.392, .022).color('#FDE047').emit(1.1).noao().bone('head'))
    # Тёмные очки на лбу.
    for s, _ in SIDES:
        q = g.on(s * .075, 1.200, out=.014)
        g.add(cyl(.050, .018, .006, 16).rot('x', 62).rot('y', s * 18).move(*q).color('#1E1338').gloss(.98).bone('head'))
    # Стеклянный шлем и ворот.
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(tube([(np.cos(t) * .235, .835, .01 + np.sin(t) * .215) for t in a], .045, 9, closed=True).color(trim).gloss(.6).bone('body'))
    m = lathe(np.stack([np.cos(np.linspace(-.72, np.pi / 2, 13)) * .385, np.sin(np.linspace(-.72, np.pi / 2, 13)) * .375], 1), 26).move(0, 1.125, .01).color('#BFEFFF').halo(.15).bone('head')
    g.add(m, tube(bez((-.20, 1.27, .275), (-.13, 1.38, .235), (-.02, 1.44, .185), n=8), [.003, .011, .015, .016, .015, .012, .008, .002], 6).color('#FFFFFF').glow().emit(.6).bone('head'))
    # Ранец с флажком и фотоаппарат.
    g.add(rbox(.32, .34, .17, .055, 2).move(0, .61, -.285).color(trim).shade(1.05, .85).gloss(.5).bone('body'), rbox(.20, .10, .05, .02, 1).move(0, .55, -.385).color('#F8FAFC').gloss(.5).bone('body'))
    for s, _ in SIDES:
        g.add(cyl(.045, .20, .03, 12).move(s * .185, .60, -.29).color('#C9D3EA').gloss(.7).bone('body'))
    g.add(tube([(.12, .76, -.29), (.12, 1.16, -.30)], .007, 5).color('#C9D3EA').gloss(.7).bone('body'), rbox(.13, .08, .008, .003, 1).move(.19, 1.115, -.30).color('#FDE047').gloss(.3).bone('body'))
    q = g.on(0, .62, f, .045)
    g.add(rbox(.150, .100, .062, .018, 2).move(*q).color('#33264F').gloss(.4).bone('body'), rbox(.050, .022, .040, .006, 1).move(*(q + [.035, .058, 0])).color('#33264F').gloss(.4).bone('body'))
    g.add(cyl(.036, .045, .010, 16).rot('x', 90).move(*(q + [0, -.004, .045])).color('#C9D3EA').gloss(.8).bone('body'), ball(.026, 12, 9).scale(1, 1, .4).move(*(q + [0, -.004, .068])).color('#38BDF8').gloss(.98).emit(.4).noao().bone('body'))
    for s, _ in SIDES:
        g.add(tube([q + [s * .072, .035, 0], g.on(s * .14, .74, f, .020), (s * .175, .80, .06)], .009, 5).color('#FDE047').gloss(.3).bone('body'))
    g.arms(suit, .056, sleeve=suit, cuff=trim, hand='mitten', skin='#F8FAFC', size=1.1).legs(suit, .070, pants=suit, hem=.15, foot='boot', shoe=trim, sole='#BE185D', size=1.16, boot=.17)
    g.save(1.60)


def magnet_monster():
    g = Guy('magnet_monster', hip=.10, neck=.50, arm=(.335, .56), legs=False, reach=(.09, .10), fore=.13, body=.10)
    red, tip = '#EF4444', '#DCE4F2'

    def f(p):   # подкова полюсами вверх
        q = p - np.array([0, .52, 0], F)
        low = np.maximum(np.abs(np.hypot(q[:, 0], q[:, 1]) - .235) - .115, q[:, 1])
        up = np.maximum(np.abs(np.abs(q[:, 0]) - .235) - .115, np.maximum(-q[:, 1], q[:, 1] - .50))
        d = np.minimum(low, up)
        return extr(d, q[:, 2], .27, .055)
    g.torso(grad((.15, '#991B1B'), (.60, red)), lambda p: np.maximum(f(p), p[:, 1] - .86), tris=1900, gloss=.75)
    g.add(blob(lambda p: np.maximum(f(p), .86 - p[:, 1]), .0165, 700).color(tip).gloss(.9).bone('body'))
    g.hf = f
    g.add(blob(lambda p: np.maximum(np.abs(f(p)) - .010, np.abs(p[:, 1] - .862) - .012) - .003, .012, 380).color('#FDE047').emit(.35).gloss(.7).bone('body'))
    for s, n in SIDES:   # глаза на изгибе подковы
        b, q = eye(s, (s * .150, .335, .100), .098, parent='body', white='#FFFBEB', iris='#1E1338', pr=.46, lid=22, skin=red, look=(-s * .14, .04))
        for x in b:
            g.m.bone(*x)
        g.add(*q)
        g.add(ball(.075, 12, 8).scale(1, .62, 1.35).move(s * .125, .052, .045).color('#33264F').shade(1.2, .8).gloss(.5).bone('body'))
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(ball(.045, 11, 8).move(*sh).color('#33264F').gloss(.6).bone('arm' + n), tube([sh, el], [.030, .027], 8).color('#C9BEE6').gloss(.85).bone('arm' + n))
        w = el + [s * .015, -.09, .04]
        g.add(tube([el, w], [.027, .026], 8).color('#C9BEE6').gloss(.85).bone('hand' + n), blob(lambda p: smin(s_ell(p, w + [0, -.045, .010], (.052, .060, .056)), s_cap(p, w + [-s * .02, -.02, .04], w + [-s * .05, -.05, .07], .022, .019), .015), .012, 280).color('#FDE047').gloss(.4).bone('hand' + n))
        # Прилипшие мелочи.
        g.add(facet(cyl(.045, .030, .006, 6)).rot('x', 90).rot('z', 14 * s).move(s * .27, 1.050, .02).color('#A7B4CC').gloss(.9).bone('body') if s > 0 else tube(bez((-.27, 1.02, .02), (-.34, 1.16, .02), (-.22, 1.18, .02), (-.27, 1.06, .02), n=10), .010, 6).color('#A7B4CC').gloss(.9).bone('body'))
        g.add(cyl(.036, .012, .004, 14).rot('z', 70 * s).move(s * .352, .95, .03).color(GOLD).gloss(.95).bone('body'))
    g.palm = g.el + np.array([.02, -.17, .09], F)
    q = np.array([0, .245, .140], F)
    g.add(*smile(lambda p: s_box(p, (0, .28, 0), (.5, .5, .135), .05), (0, .245, .135), .17, .070, bone='body', tongue='#FF6FA8', teeth=((-.035, .030, .024, True),)))
    for k in range(3):
        g.add(bolt((-.125, 1.0 - k * .035, 0), (.125, .985 - k * .035, 0), .042, 7, k + 2, .009 - k * .002, '#BAE6FD', 3.).bone('body'))
    g.save(1.10, hold=(0, 1.02, 0), topbone='body')


def living_fridge():
    g = Guy('living_fridge', hip=.20, neck=.84, arm=(.325, .72), leg=.135, reach=(.055, .13), fore=.16)
    mint, dark = '#A7F3E8', '#3FA89B'
    f = lambda p: s_box(p, (0, .755, 0), (.300, .545, .235), .075)
    g.tf = g.hf = f
    g.add(rbox(.60, 1.09, .47, .085, 3, sub=.16).move(0, .755, 0).color(grad((.2, '#6FD3C6'), (.8, mint), (1.3, '#E3FFFA'))).gloss(.80).bone('body'))
    for y0, y1 in ((.235, .800), (.822, 1.275)):   # дверцы
        g.add(rbox(.555, y1 - y0, .050, .022, 2, sub=.16).move(0, (y0 + y1) / 2, .240).color(grad((.2, '#7FDDD0'), (1.3, '#EAFFFB'))).gloss(.82).bone('body'))
    d = lambda p: s_box(p, (0, .755, .02), (.2775, .52, .245), .03)
    g.hf = d
    g.eyes(.115, 1.095, .092, .30, iris='#134E4A', pr=.50, lid=24, skin=mint, parent='body', look=(-.08, .03), sizes=(1, 1.08))
    g.grin(.945, .22, .085, bone='body', tongue='#FF6FA8', teeth=((-.045, .040, .026, True), (.030, .040, .026, True))).cheeks(.205, .975, .036, bone='body')
    for y, h in ((.905, .10), (.700, .15)):
        g.add(tube([(-.235, y + h / 2, .262), (-.235, y + h / 2, .300), (-.235, y - h / 2, .300), (-.235, y - h / 2, .262)], .014, 7).color('#E2E8F0').gloss(.95).bone('body'))
    # Магнитики и записка.
    g.add(rbox(.135, .150, .006, .003, 1).rot('z', -7).move(.115, .640, .268).color('#FEF08A').gloss(.1).bone('body').thin())
    for k in range(3):
        g.add(rbox(.090 - k * .014, .009, .004, .002, 0).rot('z', -7).move(.113 + k * .004, .672 - k * .032, .273).color('#8B5CF6').gloss(.1).noao().thin().bone('body'))
    st = prism(star(5, .036, .5), .014, .004).rot('y', 180).move(.112, .722, .276)
    g.add(st.color('#FF4267').gloss(.6).emit(.15).noao().bone('body'), cyl(.030, .014, .005, 14).rot('x', 90).move(-.06, .50, .270).color('#FDE047').gloss(.7).bone('body'), cyl(.028, .014, .005, 14).rot('x', 90).move(.06, .42, .270).color('#8B5CF6').gloss(.7).bone('body'))
    # Иней и молоко на крыше.
    snow = lambda p: smin(smin(s_ell(p, (-.10, 1.295, .02), (.17, .060, .17)), s_ell(p, (.12, 1.290, -.05), (.14, .050, .14)), .05), s_cap(p, (-.16, 1.29, .20), (-.16, 1.19, .262), .045, .016), .03)
    g.add(blob(snow, .015, 520).color('#FFFFFF').gloss(.3).emit(.08).bone('body'))
    g.add(rbox(.095, .13, .095, .012, 1).rot('y', 24).move(.13, 1.385, -.03).color('#F8FAFC').gloss(.5).bone('body'), rbox(.097, .045, .097, .010, 1).rot('y', 24).move(.13, 1.372, -.03).color('#38BDF8').gloss(.5).bone('body'))
    for q in (1, -1):
        g.add(rbox(.095, .072, .010, .003, 1).rot('x', q * 42).move(0, 1.473, -q * .024).rot('y', 24, (0, 0, 0)).move(.13, 0, -.03).color('#E0F2FE').gloss(.5).bone('body'))
    g.arms(mint, .042, hand='mitten', skin='#F8FAFC', size=1.05, gloss=.6)
    for s, n in SIDES:
        x = s * g.leg
        g.add(tube([(x, .24, 0), (x, .10, 0)], .050, 9).color(dark).gloss(.6).bone('leg' + n))
        g.add(blob(lambda p: smax(s_ell(p, (x, .055, .050), (.090, .062, .135)), .002 - p[:, 1], .006), .013, 300).color('#FF7AB6').gloss(.12).bone('leg' + n), ball(.030, 9, 7).move(x, .115, .125).color('#FFFFFF').gloss(.1).bone('leg' + n))
    for k in range(4):   # решётка сзади
        g.add(tube([(-.20, .40 + k * .12, -.262), (.20, .40 + k * .12, -.262)], .012, 5).color('#475569').gloss(.5).bone('body'))
    g.save(1.55, topbone='body')


# ---------- эпические ----------

def dragon_guy(name, c, d, l, belly, horn, k, old=False):
    g = Guy(name, hip=.34, neck=.80, arm=(.265, .68), leg=.140, reach=(.045, .13), fore=.16)
    f = lambda p: smin(s_ell(p, (0, .52, 0), (.300, .275, .275)), s_ell(p, (0, .74, .01), (.215, .13, .185)), .09)
    front = lambda v: smooth(.10, .17, v[:, 2]) * smooth(.185, .150, np.abs(v[:, 0]) + .10 * np.abs(v[:, 1] - .55))
    g.torso(lambda v, n: mix(mix(np.tile(hexc(d), (len(v), 1)), hexc(c), smooth(.25, .75, v[:, 1])), mix(hexc(belly), hexc(belly) * .72, np.where(np.sin(v[:, 1] * 68) > .72, 1., 0.)), front(v)), f, tris=2600, gloss=.38)
    head = lambda p: smin(smin(s_ell(p, (0, 1.055, -.02), (.300, .260, .270)), s_ell(p, (0, .985, .185), (.205, .125, .175)), .10), np.minimum(s_ball(p, (.070, 1.075, .300), .040), s_ball(p, (-.070, 1.075, .300), .040)), .05)
    g.skull(grad((.84, d), (1.05, c), (1.32, l)), head, 1700, gloss=.40)
    for s, _ in SIDES:
        q = g.on(s * .070, 1.075, out=-.002)
        g.add(ball(.018, 9, 7).scale(1, .8, .5).move(*q).color('#3A0F0F').gloss(.3).noao().thin().bone('head'))
    g.eyes(.135, 1.165, .086, .30, white='#FFF3A3', iris='#3B0F0F', pr=.52, slit=.55, lid=30, skin=c, look=(-.08, 0)).brows(.140, 1.262, .15, .024, 12, d)
    g.grin(.955, .26, .070, dark='#3A0F0F', tongue='#FB923C', teeth=((-.085, .028, .036, True), (.085, .028, .036, True), (-.030, .022, .020, True), (.030, .022, .020, True)))
    hs = [.050, .046, .038, .028, .016, .003] if not old else [.062, .058, .050, .038, .022, .004]
    g.pair(bez((.155, 1.25, -.08), (.23, 1.42, -.10), (.36 if old else .30, 1.44 if old else 1.46, -.22 if old else -.14), (.44 if old else .30, 1.62 if old else 1.56, -.14), n=6), hs, horn, 'head', 9, .6)
    for s, _ in SIDES:   # ушки-плавники
        g.add(blob(lambda p: smax(s_ell(p, (s * .335, 1.075, -.06), (.090, .062, .022)), -(s * p[:, 0] - .24), .01), .012, 160).color(l).gloss(.4).bone('head'))
    # Гребень по спине и голове.
    sp = [((0, 1.30, -.05), .075, 'head'), ((0, 1.24, -.19), .075, 'head'), ((0, 1.08, -.275), .065, 'head'), ((0, .80, -.18), .070, 'body'), ((0, .64, -.255), .075, 'body'), ((0, .48, -.27), .070, 'body')]
    for (x, y, z), h, b in sp:
        o = np.array([0, y - (1.05 if b == 'head' else .55), z], F)
        o = o / np.linalg.norm(o) * h
        g.add(blob(lambda p: s_cap(np.stack([p[:, 0] * 2.2, p[:, 1], p[:, 2]], 1), (0, y, z), (0, y + o[1], z + o[2]), .050, .008), .012, 130).color(horn).gloss(.5).bone(b))
    # Крылья.
    W = 1.35 if old else 1.
    for s, n in SIDES:
        g.bone('wing' + n, 'body', (s * .14, .76, -.19))
        top = bez((.14, .76), (.28, 1.02 + .1 * old), (.48 * W, 1.06 + .16 * old), (.60 * W, .92 + .16 * old), n=9)[:, :2]
        low = [(.60 * W, .92 + .16 * old), (.53 * W, .74), (.44 * W, .78), (.38 * W, .62), (.29 * W, .68), (.22, .58), (.14, .68)]
        out = np.vstack([top, low[1:]]) * [s, 1]
        w1, w2 = prism(out, .020, .004), prism(out, .020, .004).scale(1, 1, -1)
        for q in (w1, fix_winding(w2)):
            g.add(q.rot('y', s * -24, (s * .14, 0, 0)).move(0, 0, -.20).color(lambda v, nn: mix(hexc(horn if old else '#FDBA74'), hexc(belly), smooth(.6, 1.0, v[:, 1]))).gloss(.35).bone('wing' + n))
        g.add(tube(np.column_stack([top * [s, 1], np.zeros(9)]), np.linspace(.034, .016, 9), 7).rot('y', s * -24, (s * .14, 0, 0)).move(0, 0, -.20).color(d).gloss(.35).bone('wing' + n))
        for q in ((.44 * W, .78), (.29 * W, .68)):
            g.add(tube([(s * .30, 1.0, 0), (s * q[0], q[1], 0)], [.015, .008], 6).rot('y', s * -24, (s * .14, 0, 0)).move(0, 0, -.205).color(d).gloss(.35).bone('wing' + n))
    g.arms(c, .056, hand='claw', size=1.05, claws=horn, gloss=.38).legs(c, .085, foot='claw', shoe=c, size=1.32, claws=horn, gloss=.38)
    g.tail(bez((0, .36, -.20), (0, .16, -.42), (.18, .10, -.60), (.34, .22, -.52), n=12), np.linspace(.120, .030, 12), c, gloss=.38)
    g.add(blob(lambda p: s_poly(np.stack([(p[:, 0] - .345), p[:, 1] - .255], 1), [(-.075, 0), (0, -.045), (.075, 0), (0, .115)]) * .8 + np.maximum(np.abs(p[:, 2] + .515) - .016, 0), .011, 150).color(horn).gloss(.5).bone('tail2'))
    return g


def dragon():
    dragon_guy('dragon', '#EF4444', '#991B1B', '#FCA5A5', '#FDE68A', '#FFF3DC', 1).save(1.50, k=1.04)


def ancient_dragon():
    g = dragon_guy('ancient_dragon', '#9F1D1D', '#4C0D0D', '#DC4B3E', '#F59E0B', '#FBBF24', 1.2, True)
    # Борода, усы, золотой ошейник и раскалённая грудь.
    for k, (x, l) in enumerate(((0, .26), (-.06, .20), (.06, .20), (-.11, .13), (.11, .13))):
        q = np.array([x, .885, .20 - abs(x) * .4], F)
        g.add(tube(bez(q, q + [x * .3, -l * .55, .05], q + [x * .2, -l, .01], n=7), [.036, .038, .034, .026, .018, .010, .002], 7).color('#F8FAFC').gloss(.15).bone('head'))
    for s, _ in SIDES:
        g.add(tube(bez((s * .13, 1.02, .32), (s * .32, 1.05, .38), (s * .40, .88, .30), (s * .50, .92, .22), n=9), np.linspace(.018, .003, 9), 6).color('#F8FAFC').gloss(.2).bone('head'))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(tube([(np.cos(t) * .235, .800 - .03 * np.sin(t), .005 + np.sin(t) * .215) for t in a], .036, 9, closed=True).color(GOLD).gloss(.95).emit(.08).bone('body'))
    q = g.on(0, .755, g.tf, .040)
    g.add(shard(q + [0, .055, .01], q + [0, -.085, .02], .042, '#38BDF8', emit=.9).bone('body'))
    g.crown((0, 1.285, -.02), .150, .10, gem='#38BDF8', n=6)
    g.save(1.62, k=1.16)


def space_pirate():
    g = Guy('space_pirate', hip=.42, neck=.83, arm=(.225, .755), leg=.105)
    c, d, l = '#A855F7', '#6B21A8', '#E9D5FF'
    g.torso('#F8FAFC', w=.190, h=.21, d=.165, y=.61, chest=.185, gloss=.2)
    for y in np.arange(.46, .80, .068):   # тельняшка
        g.add(blob(lambda p: np.maximum(np.abs(g.tf(p) - .004) - .006, np.abs(p[:, 1] - y) - .017) - .002, .013, 260).color('#38BDF8').gloss(.2).bone('body'))
    g.skull(grad((.84, d), (1.06, c), (1.36, l)), lambda p: smin(s_ell(p, (0, 1.09, 0), (.320, .275, .295)), s_ell(p, (0, .965, .06), (.235, .130, .205)), .09), gloss=.5)
    g.eye1(-.125, 1.090, .100, prefix='L', white='#FFFBEB', iris='#1E1338', pr=.46, lid=28, skin=c, look=(.08, 0))
    q = g.on(.125, 1.090, out=.008)
    g.add(patch(lambda p: g.hf(p) - .012, disc((.125, 1.085), .082, 1.05), (.02, .98, .05), (.24, 1.20, .40), .009, 220, .004, .010).color('#1E1338').gloss(.4).bone('head'))
    st = [snap(lambda p: g.hf(p) - .014, np.array([np.cos(t) * .5, 1.10 + .10 * np.cos(t - .4), np.sin(t) * .5], F)) for t in np.linspace(0, 2 * np.pi, 25)[:-1]]
    g.add(tube(st, .010, 6, closed=True).color('#1E1338').gloss(.4).bone('head'))
    g.grin(.950, .24, .075, tongue='#FF6FA8', teeth=((-.060, .034, .034, True), (.020, .032, .030, True)))
    g.add(rbox(.030, .030, .012, .004, 1).move(*g.on(.062, .930, out=.014)).color(GOLD).gloss(.95).bone('head'))
    # Щупальца-борода.
    for k, x in enumerate((-.14, -.07, 0, .07, .14)):
        b = g.on(x, .875, out=-.01)
        g.add(tube(bez(b, b + [x * .4, -.09, .05], b + [x * .7 + .02 * (-1) ** k, -.17, .01], n=7), [.036, .035, .031, .026, .020, .013, .006], 8).color(c).shade(1.05, .8).gloss(.5).bone('head'))
    # Треуголка с эмблемой.
    g.m.bone('hat', 'head', (0, 1.30, -.02))
    hat = lambda p: smax(s_ell(p, (0, 1.275, -.02), (.275, .235, .255)), 1.275 - p[:, 1], .01)
    g.add(blob(hat, .015, 520).color('#312E81').gloss(.25).bone('hat'))

    def brim(p):
        a = np.arctan2(p[:, 0], p[:, 2])
        r = np.hypot(p[:, 0], p[:, 2] + .02)
        up = 1.285 + .15 * np.clip((r - .25) / .17, 0, 1) * (.5 + .5 * np.cos(a * 3))
        return np.maximum(np.abs(p[:, 1] - up) - .016, np.maximum(r - .425 + .045 * (.5 + .5 * np.cos(a * 3)), .22 - r)) * .75
    g.add(blob(brim, .0145, 1300).color('#3730A3').gloss(.25).bone('hat'))
    rim = [(np.sin(t) * (.425 - .045 * (.5 + .5 * np.cos(t * 3))), 1.285 + .15 * (.5 + .5 * np.cos(t * 3)), np.cos(t) * (.425 - .045 * (.5 + .5 * np.cos(t * 3))) - .02) for t in np.linspace(0, 2 * np.pi, 49)[:-1]]
    g.add(tube(rim, .015, 6, closed=True).color(GOLD).gloss(.8).emit(.1).bone('hat'))
    sk = lambda p: smin(np.hypot(p[:, 0], p[:, 1] - .012) - .044, s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, -.034, 0), (.022, .016, .5), .006), .012)
    em = lambda p: np.maximum(np.maximum(sk(p), -(np.minimum(np.hypot(p[:, 0] - .017, p[:, 1] - .012), np.hypot(p[:, 0] + .017, p[:, 1] - .012)) - .012)), np.abs(p[:, 2]) - .012)
    g.add(sdf(em, (-.07, -.07, -.03), (.07, .07, .03), .006, 260).rot('x', 14).move(0, 1.385, .392).color('#F8FAFC').emit(.35).gloss(.4).noao().bone('hat'))
    # Камзол, пояс, крюк, протез.
    g.shell('#3730A3', .34, .84, f=lambda p: smin(g.tf(p), s_cyl(p, (0, .42, 0), .200, .18, .05), .08), out=.022, thick=.016, tris=1000, gloss=.25, cut=opened(lambda y: .080 + np.abs(y - .62) * .12))
    for s, _ in SIDES:
        for y in (.50, .60, .70):
            g.add(ball(.016, 9, 6).move(*g.on(s * .115, y, g.tf, .040)).color(GOLD).gloss(.95).noao().bone('body'))
    g.pants('#1E1338', w=.185, y=.46, top=.50).belt(.485, '#7C2D12', GOLD, out=.012, r=.022)
    g.arms(c, .046, sleeve='#3730A3', cuff=GOLD, skin=c, size=1.05, sides=(-1,)).arms('#3730A3', .046, sleeve='#3730A3', cuff=GOLD, hand='none', sides=(1,))
    w = g.el + np.array([.012, -.155, .012], F)
    g.add(cyl(.046, .045, .010, 14).move(*(w + [0, .01, 0])).color('#C9D3EA').gloss(.9).bone('handR'), tube(bez(w, w + [0, -.10, 0], w + [0, -.15, .06], w + [0, -.09, .115], w + [0, -.045, .080], n=10), np.linspace(.020, .005, 10), 8).color('#C9D3EA').gloss(.95).bone('handR'))
    g.legs('#1E1338', .050, pants='#1E1338', hem=.22, foot='boot', shoe='#7C2D12', sole=GOLD, boot=.21)
    g.save(1.62, k=1.02, hold=(.26, .40, .10))


def huge_robot():
    g = Guy('huge_robot', hip=.42, neck=.92, arm=(.385, .84), leg=.165, reach=(.045, .20), fore=.24)
    y, d, m, t = '#F59E0B', '#3B2C5C', '#C9BEE6', '#25D9DE'
    g.add(rbox(.62, .46, .46, .100, 3, sub=.16).move(0, .755, 0).color(grad((.5, '#B45309'), (.75, y), (1.0, '#FCD34D'))).gloss(.70).bone('body'))
    g.tf = lambda p: s_box(p, (0, .755, 0), (.31, .23, .23), .10)
    g.add(rbox(.40, .20, .32, .06, 2).move(0, .50, 0).color(d).gloss(.5).bone('body'))
    for k in range(5):   # предупреждающие полосы на поясе
        g.add(rbox(.045, .075, .012, .004, 1).rot('z', 28).move(-.14 + k * .07, .505, .163).color(y if k % 2 == 0 else '#1E1338').gloss(.4).bone('body').thin())
    # Реактор на груди.
    g.add(cyl(.105, .050, .016, 22).rot('x', 90).move(0, .765, .235).color(d).gloss(.6).bone('body'), cyl(.078, .040, .012, 20).rot('x', 90).move(0, .765, .250).color(t).emit(1.5).noao().bone('body'), cyl(.040, .040, .010, 16).rot('x', 90).move(0, .765, .262).color('#FFFFFF').emit(2.4).noao().bone('body'))
    for s, _ in SIDES:
        for k in range(3):
            g.add(rbox(.085, .016, .012, .005, 1).move(s * .195, .84 - k * .040, .232).color(d).gloss(.4).bone('body').thin())
        g.add(ball(.022, 9, 7).move(s * .23, .615, .222).color('#FF4267').emit(1.).noao().bone('body'))
    # Голова с экраном между плечами.
    head = lambda p: s_box(p, (0, 1.115, .02), (.205, .150, .175), .065)
    g.add(cyl(.10, .08, .02, 16).move(0, .985, 0).color(d).gloss(.5).bone('head'), rbox(.41, .30, .35, .065, 3, sub=.18).move(0, 1.115, .02).color(grad((.95, '#B45309'), (1.1, y), (1.28, '#FCD34D'))).gloss(.70).bone('head'))
    g.add(screen(head, (0, 1.12), .325, .205, .050, .1, .26, 'head', out=.005))
    rim = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, 1.12, 0), (.170, .110, .5), .055)) - .014, np.abs(p[:, 2] - .190) - .022) - .005
    g.add(sdf(rim, (-.21, .97, .14), (.21, 1.27, .25), .0115, 520).color(d).gloss(.6).bone('head'))
    g.m.bone('antenna', 'head', (.13, 1.26, 0))
    g.add(tube([(.13, 1.25, 0), (.135, 1.37, -.01), (.13, 1.44, -.02)], .011, 6).color(m).gloss(.85).bone('antenna'), ball(.036, 11, 8).move(.13, 1.46, -.02).color('#FF4267').emit(1.3).noao().bone('antenna'))
    g.add(cyl(.050, .060, .012, 14).move(-.12, 1.285, -.02).color(d).gloss(.5).bone('head'), ball(.046, 12, 9).move(-.12, 1.315, -.02).color('#FF9F43').emit(1.4).noao().bone('head'))
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(lambda p: s_box(p, sh + [s * .035, .035, 0], (.130, .115, .150), .070), .018, 560).color(grad((.75, '#B45309'), (.9, y), (1.0, '#FCD34D'))).gloss(.7).bone('arm' + n))
        g.add(cyl(.052, .024, .008, 16).rot('z', 90).move(*(sh + [s * .168, .035, 0])).color(t).emit(.9).noao().bone('arm' + n))
        g.add(tube([sh, el], .062, 11).color(d).gloss(.5).bone('arm' + n))
        w = el + [s * .010, -.13, .010]
        g.add(cyl(.100, .20, .040, 18, r2=.085).move(*(el + [s * .005, -.085, .005])).color(grad((.4, '#B45309'), (.6, y))).gloss(.7).bone('hand' + n), cyl(.108, .030, .010, 18).move(*(w + [0, -.045, 0])).color(d).gloss(.6).bone('hand' + n))
        c0 = w + [s * .002, -.135, .015]
        g.add(rbox(.155, .125, .175, .045, 2).move(*c0).color(m).gloss(.8).bone('hand' + n))
        for k in range(3):
            g.add(rbox(.060, .075, .046, .018, 1).move(*(c0 + [-s * .010, -.082, -.055 + k * .055])).color(m).gloss(.8).bone('hand' + n))
        g.add(rbox(.050, .080, .052, .018, 1).move(*(c0 + [-s * .088, -.01, .045])).color(m).gloss(.8).bone('hand' + n))
        x = s * g.leg
        g.add(tube([(x, .42, 0), (x, .20, 0)], .070, 11).color(d).gloss(.5).bone('leg' + n), rbox(.19, .20, .21, .050, 2).move(x, .245, .005).color(grad((.1, '#B45309'), (.35, y))).gloss(.7).bone('leg' + n))
        g.add(rbox(.245, .115, .340, .045, 2).move(x, .0575, .040).color(d).gloss(.5).bone('leg' + n), rbox(.215, .055, .13, .020, 1).move(x, .090, .165).color(y).gloss(.7).bone('leg' + n))
    g.palm = g.el + np.array([.012, -.33, .05], F)
    for s, _ in SIDES:   # выхлопные трубы
        g.add(cyl(.045, .30, .012, 14).move(s * .17, 1.00, -.235).color(m).gloss(.85).bone('body'), cyl(.054, .040, .010, 14).move(s * .17, 1.145, -.235).color(d).gloss(.5).bone('body'))
    g.add(rbox(.42, .30, .12, .04, 2).move(0, .78, -.245).color(d).gloss(.5).bone('body'))
    g.save(1.54, k=1.12)


def slime_king():
    g = slime_guy('slime_king', ((.02, '#0F766E'), (.35, '#14B8A6'), (.90, '#99F6E4')), h=.50, w=.47, emit=.08, top=0)
    f = g.tf
    g.eyes(.150, .600, .112, .40, iris='#134E4A', pr=.46, lid=40, skin='#0D9488', parent='body', look=(-.08, 0)).brows(.155, .735, .17, .022, -8, '#F8FAFC', 'body')
    g.grin(.425, .24, .080, bone='body', tongue='#FF6FA8', teeth=((-.030, .040, .026, True),)).cheeks(.270, .490, .038, '#5EEAD4', 'body')
    g.mustache(.490, .24, .036, '#F8FAFC', .07, .02, 'body')
    g.crown((0, .885, .0), .185, .165, gem='#FF4267', n=7, tilt=(4, -7), parent='body')
    # Мантия с горностаем.
    a = np.linspace(np.radians(128), np.radians(412), 26)
    pts = [snap(f, (np.sin(t) * .8, .640 + .055 * np.cos(t), np.cos(t) * .8)) * [1.03, 1, 1.03] for t in a]
    fur = lambda p: np.min([ln(p - q) for q in pts], 0) - .058 - .006 * noise(p, 60, 3)
    robe = lambda p: np.maximum(np.maximum(np.abs(f(p) - .020) - .014, .05 - p[:, 1]), np.maximum(p[:, 1] - .640 - .055 * np.cos(np.arctan2(p[:, 0], p[:, 2])), np.cos(np.arctan2(p[:, 0], p[:, 2])) - .60 + (.64 - p[:, 1]) * .35)) - .003
    g.add(blob(robe, .018, 1500).color(grad((.0, '#7F1D1D'), (.6, '#DC2626'))).gloss(.3).bone('body'), blob(fur, .019, 900).color(lambda v, n: np.where((noise(v, 48, 9) > .42)[:, None], hexc('#33264F'), hexc('#FFFFFF'))).gloss(.1).bone('body'))
    q = snap(f, (0, .33, .7)) + [0, 0, .02]
    for k in range(9):
        rnd = np.random.default_rng(k)
        p = snap(f, (np.sin(k * 2.4) * .5, .25 + .07 * k, np.cos(k * 2.4) * .5))
        if p[2] < .2:
            continue
        g.add(ball(rnd.uniform(.018, .036), 9, 7).move(*(p * .97)).color('#CCFBF1').emit(.25).gloss(.9).noao().thin().bone('body'))
    g.save(1.16, hold=(0, 1.02, 0), k=1.06, strength=.8, topbone='body')


def witch():
    g = Guy('witch', hip=.46, neck=.84, arm=(.190, .755), leg=.095, reach=(.05, .13), fore=.17)
    c, robe = '#86EFAC', '#7E22CE'
    dress = lambda p: smin(smin(s_ell(p, (0, .68, 0), (.165, .20, .145)), s_ell(p, (0, .80, 0), (.150, .085, .125)), .06), smax(s_ell(p, (0, .44, 0), (.300 + .02 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 7), .24, .275)), .33 - p[:, 1], .03), .10)
    g.torso(grad((.30, '#4C1D75'), (.6, robe), (.9, '#A855F7')), dress, tris=1300, gloss=.25)
    g.skull(grad((.84, '#4ADE80'), (1.10, c)), lambda p: smin(s_ell(p, (0, 1.085, 0), (.295, .260, .275)), s_ell(p, (0, .950, .06), (.190, .125, .180)), .09))
    g.eyes(.112, 1.090, .092, iris='#6B21A8', pr=.52, lid=28, skin=c, look=(-.08, .02), sizes=(1, 1.06)).brows(.115, 1.200, .13, .014, 10, '#EA580C')
    for s, _ in SIDES:
        for k in range(3):
            t = np.radians(40 + k * 22)
            q = g.on(s * .112, 1.090) + np.array([s * np.cos(t) * .092, np.sin(t) * .092, .010], F)
            g.add(tube([q, q + [s * np.cos(t) * .036, np.sin(t) * .030, .010]], [.007, .003], 5).color('#3B0764').bone('head'))
    g.add(blob(lambda p: smin(s_cap(p, (0, 1.045, .25), (0, .985, .375), .032, .028), s_ball(p, (0, .965, .392), .022), .02), .010, 260).color('#4ADE80').gloss(.45).bone('head'), ball(.011, 8, 6).move(.026, .995, .368).color('#15803D').bone('head'))
    g.grin(.915, .20, .065, tongue='#C084FC', teeth=((.045, .030, .034, True),)).cheeks(.180, .985, .034, '#F9A8D4')
    # Рыжие волосы и шляпа.
    g.hair('#F97316', lambda p: smin(1.215 + .02 * np.sin(p[:, 0] * 60) - p[:, 1], p[:, 2] + .02, .05), .036, 1000, .3)
    for s, _ in SIDES:
        for k, (x, z, l) in enumerate(((.245, .10, .30), (.275, .0, .36), (.245, -.12, .38))):
            p0 = np.array([s * x, 1.10, z], F)
            g.add(tube(bez(p0, p0 + [s * .10, -l * .5, 0], p0 + [s * .02, -l * .8, .02], p0 + [s * .09, -l, .01], n=8), [.050, .056, .056, .050, .042, .032, .020, .004], 8).color('#EA580C' if k % 2 else '#FB923C').gloss(.3).bone('head'))
    g.m.bone('hat', 'head', (0, 1.27, -.02)).bone('capEnd', 'hat', (-.02, 1.60, -.06))
    g.add(blob(lambda p: np.maximum(np.abs(p[:, 1] - 1.265 - .035 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 2 + .6)) - .015, np.hypot(p[:, 0], p[:, 2] + .01) - .455) - .006, .016, 700).color('#581C87').gloss(.25).bone('hat'))
    g.add(blob(lambda p: smax(smin(s_cap(p, (0, 1.27, -.02), (-.02, 1.60, -.06), .230, .085), s_cap(p, (-.02, 1.60, -.06), (-.05, 1.64, -.07), .085, .072), .04), 1.27 - p[:, 1], .01), .015, 620).color('#6B21A8').shade(1.15, .85).gloss(.25).bone('hat'))
    g.add(blob(lambda p: s_cap(p, (-.04, 1.62, -.065), (-.22, 1.67, -.08), .074, .016), .013, 200).color('#6B21A8').shade(1.15, .85).gloss(.25).bone('capEnd'), ball(.030, 10, 8).move(-.235, 1.665, -.08).color(GOLD).emit(.6).noao().bone('capEnd'))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(tube([(np.cos(t) * .228, 1.312, -.022 + np.sin(t) * .226) for t in a], .026, 8, closed=True).scale(1, 1.3, 1, at=(0, 1.312, 0)).color('#F97316').gloss(.3).bone('hat'), rbox(.085, .080, .022, .010, 1).move(0, 1.312, .232).color(GOLD).gloss(.95).bone('hat'), rbox(.048, .044, .026, .006, 1).move(0, 1.312, .234).color('#581C87').gloss(.3).bone('hat'))
    # Метла под ней и полосатые чулки.
    g.add(tube([(.01, .40, -.42), (0, .385, .10), (.01, .42, .60)], [.026, .024, .022], 8).color('#92562B').gloss(.3).bone('body'))
    g.add(blob(lambda p: smax(s_ell(p, (.012, .40, -.60), (.115 + .010 * np.sin(np.arctan2(p[:, 0], p[:, 1] - .40) * 13), .105 + .010 * np.sin(np.arctan2(p[:, 0], p[:, 1] - .40) * 13), .24)), -.80 - p[:, 2], .01), .016, 520).color('#F2C25B').gloss(.12).bone('body'), cyl(.055, .050, .012, 14).rot('x', 90).move(.011, .40, -.405).color('#FF4267').gloss(.3).bone('body'))
    for s, n in SIDES:
        g.add(tube([(s * .13, .42, .06), (s * .17, .27, .12), (s * .165, .16, .08)], .036, 9).color(lambda v, nn: np.where((np.sin(v[:, 1] * 130) > 0)[:, None], hexc('#F8FAFC'), hexc('#F97316'))).gloss(.2).bone('leg' + n))
        g.add(blob(lambda p: smin(s_ell(p, (s * .165, .115, .11), (.050, .048, .075)), s_cap(p, (s * .165, .115, .16), (s * .165, .175, .27), .034, .006), .03), .011, 240).color('#1E1338').gloss(.6).bone('leg' + n))
    g.arms(c, .036, sleeve=robe, cuff='#F97316', skin=c, size=.95)
    g.save(1.70, ground=False)


def electric_titan():
    g = Guy('electric_titan', hip=.42, neck=.88, arm=(.325, .82), leg=.140, reach=(.045, .19), fore=.23)
    y, d, m = '#FACC15', '#2B2350', '#7C8DB5'
    f = lambda p: smin(s_ell(p, (0, .72, 0), (.300, .235, .230)), s_ell(p, (0, .50, 0), (.200, .15, .175)), .08)
    g.torso(grad((.35, '#1A1538'), (.9, '#3D3270')), f, tris=900, gloss=.6)
    g.shell(y, .58, .92, out=.026, thick=.020, tris=1000, gloss=.75, cut=lambda p: np.abs(p[:, 0]) - .030 - .25 * np.clip(p[:, 1] - .80, 0, 1))
    for x, yy, h in ((0, .755, .30),):   # знак молнии на груди
        z = prism(zigzag(.17, h), .040, .010).rot('y', 180).move(x, yy, g.on(0, .755, f)[2] + .038)
        g.add(z.color('#FFFBEB').emit(1.8).noao().bone('body'))
    g.belt(.500, '#1A1538', y, out=.010, r=.026)
    g.skull(grad((.90, '#1A1538'), (1.2, '#4A3D8F')), lambda p: smin(s_ell(p, (0, 1.115, 0), (.245, .235, .235)), s_ell(p, (0, .99, .05), (.185, .095, .165)), .07), 1000, gloss=.65)
    g.hair(y, lambda p: smin(1.215 - p[:, 1], p[:, 2] + .06, .04), .026, 900, .75)
    vis = lambda p: np.maximum(np.abs(p[:, 0]) - .175, np.abs(p[:, 1] - 1.115 - .10 * np.abs(p[:, 0])) - .040)
    q = g.on(0, 1.115)
    g.add(patch(g.hf, vis, (-.21, 1.03, .05), (.21, 1.21, .30), .009, 420, .010, .012).color('#0F0A2A').gloss(.95).bone('head'))
    for s, n in SIDES:
        g.m.bone('pupil' + n, 'head', (s * .085, 1.12, .12))
        e0 = g.on(s * .085, 1.125, out=.020)
        g.add(ball(.034, 12, 9).scale(1.25, .85, .5).move(*e0).color('#BAF3FF').emit(2.2).noao().bone('pupil' + n))
    g.grin(.985, .17, .045, dark='#0F0A2A', tongue=None, teeth=tuple((x, .030, .022, True) for x in (-.05, -.017, .017, .05)))
    # Рога-молнии.
    for s, _ in SIDES:
        z = prism(zigzag(.17, .30) * [s, 1], .034, .008).rot('y', 180).move(s * .22, 1.40, 0)
        z2 = prism(zigzag(.17, .30) * [-s, 1], .034, .008).move(s * .22, 1.40, 0)
        g.add(z.color(y).emit(.9).gloss(.7).noao().bone('head'), z2.color(y).emit(.9).gloss(.7).noao().bone('head'))
    # Катушки Теслы на плечах.
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(lambda p: s_ell(p, sh + [s * .01, .01, 0], (.135, .120, .135)), .017, 320).color(y).gloss(.75).bone('arm' + n))
        b = sh + [s * .035, .12, -.01]
        for k in range(4):
            g.add(tube([b + [np.cos(t) * (.058 - k * .006), k * .034, np.sin(t) * (.058 - k * .006)] for t in np.linspace(0, 2 * np.pi, 15)[:-1]], .0165, 6, closed=True).color('#F97316' if k % 2 else m).gloss(.85).bone('arm' + n))
        g.add(cyl(.034, .15, .008, 12).move(*(b + [0, .05, 0])).color(d).gloss(.6).bone('arm' + n), ball(.056, 13, 10).move(*(b + [0, .165, 0])).color('#38BDF8').emit(1.5).gloss(.8).noao().bone('arm' + n))
        g.add(bolt(b + [0, .165, 0], b + [-s * .17, .22, .03], .035, 6, 4, .008, '#BAF3FF', 3).bone('arm' + n))
        g.add(tube([sh, el], .060, 10).color(d).gloss(.6).bone('arm' + n))
        w = el + [s * .010, -.15, .012]
        g.add(cyl(.090, .17, .030, 16, r2=.075).move(*(el + [s * .005, -.075, .005])).color(y).gloss(.75).bone('hand' + n), bolt(el + [s * .09, -.01, .03], el + [s * .085, -.15, .05], .02, 5, 6, .008).bone('hand' + n))
        c0 = w + [s * .002, -.075, .015]
        g.add(blob(lambda p: smin(s_ell(p, c0, (.078, .078, .080)), s_cap(p, c0 + [-s * .03, 0, .04], c0 + [-s * .075, -.04, .075], .030, .025), .02) + .006 * np.cos(p[:, 2] * 90) * (p[:, 1] < c0[1]), .014, 380).color(d).gloss(.6).bone('hand' + n))
        x = s * g.leg
        g.add(tube([(x, .42, 0), (x * 1.04, .16, 0)], [.092, .070], 11).color(d).gloss(.6).bone('leg' + n), cyl(.100, .17, .030, 16, r2=.090).move(x * 1.04, .185, .005).color(y).gloss(.75).bone('leg' + n))
        g.add(blob(lambda p: smax(s_ell(p, (x * 1.05, .055, .045), (.100, .072, .150)), .002 - p[:, 1], .008), .014, 320).color(d).gloss(.6).bone('leg' + n))
    g.palm = g.el + np.array([.012, -.27, .06], F)
    g.save(1.62, k=1.10)


def gem_guy(name, cols, seed, spikes, k, face='#0B3A46', glow=.30, base=None):
    """Великан из кристаллов: гранёное тело и пучки самоцветов."""
    g = Guy(name, hip=.40, neck=.88, arm=(.355, .82), leg=.150, reach=(.05, .19), fore=.23)
    c0, c1, c2 = cols
    rnd = np.random.default_rng(seed)

    def cut(f, tris, bone, vary=.16):
        m = facet(blob(f, .024, tris).color(lambda v, n: mix(mix(hexc(c0), hexc(c1), smooth(-.4, .5, n[:, 1] + .3 * noise(v, 8, seed))), hexc(c2), smooth(.45, 1., n[:, 1]))), vary, seed)
        g.add(m.gloss(.98).emit(glow).bone(bone))
    g.tf = lambda p: smin(s_ell(p, (0, .72, 0), (.360, .265, .270)), s_ell(p, (0, .49, 0), (.235, .16, .20)), .06)
    cut(g.tf, 330, 'body')
    g.hf = lambda p: smin(s_ell(p, (0, 1.09, .02), (.245, .215, .225)), s_ell(p, (0, .985, .08), (.190, .095, .160)), .05)
    cut(g.hf, 250, 'head')
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        cut(lambda p: smin(s_ell(p, sh, (.150, .140, .145)), s_cap(p, sh, el, .080, .070), .03), 130, 'arm' + n)
        cut(lambda p: smin(s_cap(p, el, el - [0, .11, 0], .078, .100), s_ell(p, el + [s * .004, -.205, .02], (.118, .120, .122)), .04), 170, 'hand' + n)
        x = s * g.leg
        cut(lambda p: smax(smin(s_cap(p, (x, .38, 0), (x * 1.03, .16, 0), .105, .100), s_ell(p, (x * 1.03, .070, .040), (.120, .085, .155)), .04), -p[:, 1], .01), 170, 'leg' + n)
    g.palm = g.el + np.array([.005, -.30, .05], F)
    for j, (a, b, r, bone) in enumerate(spikes):
        g.add(shard(a, b, r, c1, top=c2, emit=glow * 1.4, seed=seed + j).bone(bone))
    return g


def diamond_golem():
    sp = [((.0, 1.27, -.02), (.0, 1.60, -.06), .085, 'head'), ((.12, 1.24, -.03), (.22, 1.46, -.06), .058, 'head'), ((-.12, 1.24, -.03), (-.22, 1.46, -.06), .058, 'head'),
          ((.36, .92, 0), (.50, 1.18, -.03), .075, 'armR'), ((-.36, .92, 0), (-.50, 1.18, -.03), .075, 'armL'), ((.42, .88, -.06), (.62, 1.00, -.12), .055, 'armR'), ((-.42, .88, -.06), (-.62, 1.00, -.12), .055, 'armL')]
    g = gem_guy('diamond_golem', ('#0E7490', '#67E8F9', '#F0FDFF'), 5, sp, 1.)
    g.eyes(.094, 1.105, .064, .28, white='#FFFFFF', iris='#0B3A46', pr=.48, lid=36, skin='#22D3EE', look=(-.08, 0), glow=.5).grin(.985, .17, .048, dark='#0B3A46', tongue=None, teeth=((-.030, .030, .024, False), (.036, .030, .024, False)))
    # Бриллиант на груди.
    q = g.on(0, .755, g.tf, .012)
    top = [(np.cos(t) * .085, np.sin(t) * .085) for t in np.linspace(0, 2 * np.pi, 9)[:-1]]
    g.add(facet(prism(top, .060, .034)).rot('y', 180).move(*q).color('#FFFFFF').gloss(.98).emit(.9).noao().bone('body'))
    g.save(1.62, k=1.10)


# ---------- легендарные ----------

def time_lord():
    g = Guy('time_lord', hip=.42, neck=.84, arm=(.205, .760), leg=.095)
    coat, gold = '#7C2D12', '#F59E0B'
    g.torso('#FDE9C8', w=.180, h=.21, d=.158, y=.61, chest=.170, gloss=.2)
    # Голова — карманные часы.
    dial = lambda p: extr(np.hypot(p[:, 0], p[:, 1] - 1.115) - .300, p[:, 2], .30, .090)
    g.skull('#D97706', dial, 1700, gloss=.92)
    g.add(cyl(.262, .020, .008, 30).rot('x', 90).move(0, 1.115, .150).color('#FFF7E0').gloss(.55).emit(.10).noao().bone('head'))
    a = np.linspace(0, 2 * np.pi, 33)[:-1]
    g.add(tube([(np.cos(t) * .272, 1.115 + np.sin(t) * .272, .150) for t in a], .024, 8, closed=True).color(GOLD).gloss(.95).emit(.05).bone('head'))
    for k in range(12):
        t = k * np.pi / 6
        big = k % 3 == 0
        g.add(rbox(.020 if big else .011, .046 if big else .026, .010, .003, 1).rot('z', -np.degrees(t)).move(np.sin(t) * .222, 1.115 + np.cos(t) * .222, .164).color('#7C2D12').gloss(.4).noao().thin().bone('head'))
    g.hf = lambda p: np.maximum(np.hypot(p[:, 0], p[:, 1] - 1.115) - .262, np.abs(p[:, 2]) - .161)
    g.eyes(.095, 1.165, .072, .20, white='#FFFFFF', iris='#7C2D12', pr=.48, lid=36, skin='#FDE9C8', look=(-.06, 0)).brows(.095, 1.262, .12, .014, -8, '#7C2D12')
    for s, _ in SIDES:   # усы-стрелки
        ang = 74 if s > 0 else -62
        L = .185 if s > 0 else .150
        h = prism([(-.022, 0), (-.012, L * .72), (-.034, L * .74), (0, L), (.034, L * .74), (.012, L * .72), (.022, 0)], .020, .006).rot('y', 180).rot('z', -ang)
        g.add(h.move(0, 1.075, .178).color('#33264F').gloss(.7).noao().bone('head'))
    g.add(cyl(.024, .030, .008, 14).rot('x', 90).move(0, 1.075, .182).color(GOLD).gloss(.95).bone('head'))
    g.add(*smile(g.hf, (0, 1.010, .165), .12, .036, tongue='#FF6FA8'))
    g.add(cyl(.042, .055, .012, 14).move(0, 1.430, 0).color(GOLD).gloss(.95).bone('head'), tube([(np.cos(t) * .052, 1.500 + np.sin(t) * .052, 0) for t in np.linspace(0, 2 * np.pi, 19)[:-1]], .014, 7, closed=True).color(GOLD).gloss(.95).bone('head'))
    # Сюртук, плащ и посох с песочными часами.
    g.shell(coat, .30, .84, f=lambda p: smin(g.tf(p), s_cyl(p, (0, .40, 0), .195, .22, .05), .08), out=.018, thick=.015, tris=1000, gloss=.3, cut=opened(lambda y: .055 + np.abs(y - .60) * .20))
    for y in (.52, .60, .68):
        g.add(facet(cyl(.020, .012, .003, 8)).rot('x', 90).move(*g.on(0, y, g.tf, .008)).color(GOLD).gloss(.95).noao().bone('body'))
    g.add(tube(bez(g.on(.03, .60, g.tf, .012), g.on(.075, .54, g.tf, .030), g.on(.12, .56, g.tf, .036), n=7), .007, 5).color(GOLD).gloss(.95).bone('body')).bow((0, .800, .165), .080, gold)
    g.pants('#33264F', w=.172, y=.46, top=.50).legs('#33264F', .044, pants='#33264F', hem=.13, foot='shoe', shoe='#451A03', sole='#1E1338', gloss=.5)
    g.arms(coat, .043, sleeve=coat, cuff=GOLD, hand='hand', skin='#F8FAFC')
    g.cape('#451A03', gold, top=.82, bottom=.16, r0=.20, r1=.40, arc=100, gloss=.35)
    w = g.palm + np.array([.0, -.02, .045], F)
    g.hold(tube([w + [0, -.38, 0], w + [0, .42, 0]], .015, 8).color('#92400E').gloss(.6))
    b = w + [0, .52, 0]
    for y0 in (-.10, .10):
        g.hold(cyl(.068, .022, .007, 16).move(*(b + [0, y0, 0])).color(GOLD).gloss(.95))
    glass = lathe([(.052, -.088), (.050, -.050), (.014, 0), (.050, .050), (.052, .088)], 16).move(*b)
    g.hold(glass.color('#BAE6FD').halo(.55), lathe([(0, -.086), (.046, -.086), (.040, -.052), (0, -.030)], 14).move(*b).color('#FDE047').emit(.9).noao(), lathe([(0, .002), (.012, .004), (.034, .040), (0, .044)], 14).move(*b).color('#FDE047').emit(.9).noao())
    # Шестерёнки, кружащие вокруг.
    g.m.bone('orbit', 'head', (0, 1.115, 0))
    for k in range(3):
        t = 2 * np.pi * k / 3
        gear = lambda p: np.maximum(np.maximum(np.hypot(p[:, 0], p[:, 1]) - .044 - .012 * (np.cos(np.arctan2(p[:, 0], p[:, 1]) * 8) > 0), .018 - np.hypot(p[:, 0], p[:, 1])), np.abs(p[:, 2]) - .010)
        g.add(sdf(gear, (-.07, -.07, -.02), (.07, .07, .02), .006, 330).rot('y', np.degrees(t)).move(np.sin(t) * .47, 1.12 + .10 * np.sin(k * 2.), np.cos(t) * .47).color(GOLD).gloss(.95).emit(.25).noao().bone('orbit'))
    g.save(1.60, k=1.06, left=True)
def intergalactic_emperor():
    g = Guy('intergalactic_emperor', hip=.40, neck=.88, arm=(.225, .800), legs=False, reach=(.07, .14), fore=.18, body=.30)
    c, robe = '#C4B5FD', '#581C87'
    f = lambda p: smin(smin(s_ell(p, (0, .72, 0), (.190, .20, .165)), s_ell(p, (0, .82, 0), (.185, .09, .150)), .06), smax(np.hypot(p[:, 0], p[:, 2]) - np.interp(p[:, 1], [.0, .22, .60, .80], [.36, .335, .17, .12]) - .014 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 8) * np.clip(.6 - p[:, 1], 0, 1) * 1.6, np.maximum(.22 - p[:, 1], p[:, 1] - .78), .03) * .85, .06)
    rnd = np.random.default_rng(7)
    stars = rnd.uniform([-3.14, .26], [3.14, .74], (46, 2))

    def sky(v, n):
        a = np.arctan2(v[:, 0], v[:, 2])
        return mix(mix(hexc('#1E0B3B'), hexc('#7E22CE'), smooth(.25, .85, v[:, 1])), hexc('#DB2777'), smooth(.1, .6, noise(v, 7, 2)) * .45)
    g.torso(sky, f, tris=2000, gloss=.4, emit=.05)
    for a, y in stars:   # звёзды на мантии
        q = snap(f, (np.sin(a) * .5, y, np.cos(a) * .5))
        g.add(ball(rnd.uniform(.005, .012), 6, 5).move(*q).color('#FFFFFF').emit(2.).noao().bone('body'))
    a = np.linspace(0, 2 * np.pi, 41)[:-1]
    g.add(tube([(np.sin(t) * (.332 + .014 * np.sin(t * 8) * .6), .232, np.cos(t) * (.332 + .014 * np.sin(t * 8) * .6)) for t in a], .024, 7, closed=True).color(GOLD).gloss(.95).emit(.1).bone('body'))
    for s in (-1, 1):
        g.add(tube([g.on(s * .035, y, f, .008) for y in (.84, .70, .56, .42, .26)], .014, 6).color(GOLD).gloss(.95).emit(.1).bone('body'))
    # Вытянутая голова с третьим глазом.
    g.skull(grad((.90, '#7C3AED'), (1.12, c), (1.5, '#EDE9FE')), lambda p: smin(s_ell(p, (0, 1.215, -.02), (.265, .285, .255)), s_ell(p, (0, 1.02, .05), (.175, .130, .160)), .10), 1300, gloss=.5)
    g.eyes(.108, 1.150, .078, white='#FEF3C7', iris='#7E22CE', pr=.44, lid=42, skin=c, look=(-.08, 0)).brows(.110, 1.248, .13, .015, 14, '#4C1D95')
    g.add(ball(.036, 12, 9).scale(.75, 1.15, .5).move(*g.on(0, 1.315, out=.004)).color('#F472B6').gloss(.98).emit(1.3).noao().bone('head'))
    g.grin(1.000, .15, .040, tongue='#DB2777').nose(1.070, (.026, .024, .024), '#A78BFA')
    for k, x in enumerate((-.05, 0, .05)):
        q = g.on(x, .935, out=-.005)
        g.add(tube(bez(q, q + [x * .3, -.08, .05], q + [x * .1, -.17 + abs(x), .02], n=6), [.030, .028, .023, .016, .009, .002], 7).color('#4C1D95').gloss(.3).bone('head'))
    g.crown((0, 1.400, -.03), .205, .165, gem='#25D9DE', n=8, tilt=(-4, 0))
    # Огромный ворот-веер.
    def collar(p):
        a = np.arctan2(p[:, 0], -(p[:, 2] + .02))
        y = np.clip((p[:, 1] - .84) / .52, 0, 1)
        R = .175 + .22 * y ** 1.25
        top = .84 + .52 * (.60 + .40 * np.cos(a * .8) + .05 * np.cos(a * 10))
        return smax(np.maximum(np.abs(np.hypot(p[:, 0], p[:, 2] + .02) - R) - .012, np.maximum(.82 - p[:, 1], p[:, 1] - top)), np.abs(a) - 1.85, .01)
    g.add(blob(collar, .0145, 1500).color(lambda v, n: np.where(((v * [1, 0, 1] + [0, 0, .02]) * n).sum(1)[:, None] > 0, hexc('#581C87'), mix(hexc('#DB2777'), hexc(GOLD), smooth(.95, 1.35, v[:, 1])))).gloss(.4).bone('body'))
    g.arms(robe, .042, sleeve=robe, cuff=GOLD, skin=c, size=1.02)
    w = g.palm + np.array([0, -.01, .045], F)
    g.hold(tube([w + [0, -.30, 0], w + [0, .34, 0]], .017, 9).color(GOLD).gloss(.95), ball(.085, 18, 13).move(*(w + [0, .435, 0])).color(lambda v, n: mix(hexc('#1D4ED8'), hexc('#67E8F9'), smooth(-.1, .5, noise(v, 26, 4)))).emit(.8).gloss(.9))
    g.hold(tube([w + [np.cos(t) * .135, .435 + .035 * np.cos(t), np.sin(t) * .135] for t in np.linspace(0, 2 * np.pi, 25)[:-1]], .012, 6, closed=True).color(GOLD).gloss(.95).emit(.2))
    # Планеты вокруг короны.
    g.m.bone('orbit', 'head', (0, 1.42, 0))
    for k, (col, r) in enumerate((('#F97316', .050), ('#38BDF8', .040), ('#F472B6', .034), ('#73FF57', .028))):
        t = 2 * np.pi * k / 4
        g.add(ball(r, 13, 10).move(np.sin(t) * .43, 1.42, np.cos(t) * .43).color(col).shade(1.2, .7).gloss(.6).emit(.35).noao().bone('orbit'))
    g.add(tube([(np.cos(t) * .43, 1.42, np.sin(t) * .43) for t in np.linspace(0, 2 * np.pi, 41)[:-1]], .004, 5, closed=True).color('#C4B5FD').emit(.8).noao().bone('orbit'))
    g.save(1.78, ground=False, topbone='head', left=True)


def golden_monster():
    g = Guy('golden_monster', hip=.24, neck=.60, arm=(.375, .62), leg=.155, reach=(.055, .12), fore=.15)
    gold = grad((.10, '#B45309'), (.45, '#F59E0B'), (.80, '#FBBF24'), (1.05, '#FDE68A'))
    f = lambda p: smin(s_ell(p, (0, .64, 0), (.415, .430, .360)), s_ell(p, (0, .34, 0), (.36, .20, .31)), .08)
    g.torso(gold, f, tris=1700, gloss=.97, emit=.10)
    g.hf = f
    g.eyes(.145, .800, .100, .40, white='#FFFBEB', iris='#7C2D12', pr=.46, lid=34, skin='#F59E0B', parent='body', look=(-.06, .02))
    q = g.on(.145, .800, out=.045)
    g.add(tube([q + [np.cos(t) * .118, np.sin(t) * .118, .010] for t in np.linspace(0, 2 * np.pi, 25)[:-1]], .013, 7, closed=True).color('#FFFFFF').gloss(.98).emit(.3).bone('body'))
    g.add(tube(bez(q + [.115, -.02, 0], q + [.19, -.14, -.05], q + [.14, -.30, -.02], n=8), .006, 5).color('#FFFFFF').gloss(.95).bone('body'))
    g.grin(.600, .40, .130, bone='body', dark='#451A03', tongue='#FB7185', teeth=((-.125, .050, .042, True), (-.060, .050, .046, True), (.005, .050, .046, True), (.070, .050, .046, True), (.130, .044, .040, True)))
    g.add(shard(g.on(-.060, .545, out=.012) + [0, .012, 0], g.on(-.060, .545, out=.016) + [0, -.020, .01], .014, '#38BDF8', emit=1.).noao().bone('body')).cheeks(.290, .660, .040, '#FB923C', 'body')
    g.pair(bez((.20, .97, -.02), (.28, 1.12, -.02), (.40, 1.13, .02), (.40, 1.26, .02), n=7), [.060, .056, .048, .038, .028, .016, .003], '#FFF7E0', 'body', 10, .9)
    # Стопка монет вместо шляпы, цилиндр мешка.
    for k in range(5):
        g.add(cyl(.105, .030, .009, 20).move(.012 * np.sin(k * 2.2), 1.075 + k * .031, .010 * np.cos(k * 1.7)).color('#FDE047' if k % 2 else '#F59E0B').gloss(.98).emit(.12).bone('body'))
    for x, y, c in ((-.17, .335, '#FF4267'), (0, .300, '#38BDF8'), (.17, .335, '#73FF57')):
        w = g.on(x, y, out=.004)
        g.add(ball(.036, 12, 9).scale(1, 1, .6).move(*w).color(c).gloss(.98).emit(.55).noao().bone('body'), tube([w + [np.cos(t) * .042, np.sin(t) * .042, .002] for t in np.linspace(0, 2 * np.pi, 15)[:-1]], .010, 6, closed=True).color('#FFFBEB').gloss(.98).bone('body'))
    g.arms('#F59E0B', .056, hand='mitten', skin='#FBBF24', size=1.15, gloss=.95)
    for s, n in SIDES:
        x = s * g.leg
        g.add(blob(lambda p: smax(smin(s_ell(p, (x, .062, .05), (.105, .070, .150)), s_cap(p, (x, .08, 0), (x, .20, 0), .080), .04), .002 - p[:, 1], .006), .015, 380).color('#D97706').gloss(.95).bone('leg' + n))
    g.save(1.30, topbone='body')


def portal_king():
    g = Guy('portal_king', hip=.40, neck=.86, arm=(.215, .790), legs=False, reach=(.075, .12), fore=.17, body=.32)
    c, robe = '#8B5CF6', '#2E1065'
    f = lambda p: smin(smin(s_ell(p, (0, .70, 0), (.185, .20, .160)), s_ell(p, (0, .81, 0), (.190, .09, .150)), .06), smax(np.hypot(p[:, 0], p[:, 2]) - np.interp(p[:, 1], [.2, .30, .62, .80], [.06, .24, .165, .12]) - .020 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 6) * np.clip(.62 - p[:, 1], 0, 1) * 2, np.maximum(.24 + .05 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 6) - p[:, 1], p[:, 1] - .78), .03) * .8, .06)
    g.torso(grad((.24, '#A855F7'), (.36, robe), (.9, '#4C1D95')), f, tris=1500, gloss=.35)
    # Капюшон, под ним тёмное лицо с горящими глазами.
    g.skull('#0F0620', lambda p: s_ell(p, (0, 1.085, .01), (.250, .245, .235)), 600, gloss=.6)
    inner = g.hf

    def hood(p):
        d = np.abs(smin(s_ell(p, (0, 1.10, -.03), (.330, .310, .310)), s_cap(p, (0, 1.30, -.14), (0, 1.42, -.30), .10, .02), .10)) - .022
        cutf = np.maximum(np.hypot(p[:, 0] / .235, (p[:, 1] - 1.075) / .235) - 1, -p[:, 2]) * .23
        return smax(smax(d, -cutf, .02), .86 - p[:, 1], .02)
    g.add(blob(hood, .017, 1800).color(grad((.86, robe), (1.4, '#6D28D9'))).gloss(.3).bone('head'))
    a = np.linspace(0, 2 * np.pi, 33)[:-1]
    g.add(tube([(np.sin(t) * .240, 1.075 + np.cos(t) * .240, .205 - .10 * abs(np.sin(t)) ** 2) for t in a], .018, 7, closed=True).color(GOLD).gloss(.95).emit(.15).bone('head'))
    for s, n in SIDES:
        g.m.bone('pupil' + n, 'head', (s * .092, 1.10, .10))
        q = g.on(s * .092, 1.105, out=.004)
        g.add(ball(.048, 13, 10).scale(1.05, 1.15, .45).move(*q).color('#C084FC').emit(2.).noao().bone('pupil' + n), ball(.020, 9, 7).move(*(q + [-s * .006, 0, .020])).color('#FFFFFF').emit(3.).noao().bone('pupil' + n))
    g.grin(.985, .17, .055, dark='#A855F7', tongue=None)
    g.crown((0, 1.395, -.05), .190, .150, gem='#25D9DE', n=7, tilt=(-8, 0))
    g.arms(robe, .042, sleeve=robe, cuff=GOLD, hand='claw', skin='#A78BFA', claws='#E9D5FF', size=1.05)
    # Портал за спиной и маленький портал в руке.
    g.m.bone('spin', 'body', (0, .86, -.30))

    def swirl(cx, cy, cz, R, bone, arms=3):
        n, k = 40, 9
        t = np.linspace(0, 2 * np.pi, n + 1)
        r = np.linspace(.04, 1, k) * R
        T, Rr = np.meshgrid(t, r)
        P = np.stack([cx + np.cos(T) * Rr, cy + np.sin(T) * Rr, np.full_like(T, cz) + .05 * R * (1 - (Rr / R) ** 2) * -1], 2)
        i, j = np.meshgrid(np.arange(k - 1), np.arange(n), indexing='ij')
        q = (i * (n + 1) + j).ravel()
        fs = np.vstack([np.stack([q, q + n + 1, q + n + 2], 1), np.stack([q, q + n + 2, q + 1], 1)])
        w = (.5 + .5 * np.sin(T * arms + Rr / R * 9)).reshape(-1)
        rr = (Rr / R).reshape(-1)
        for sg in (1, -1):
            m = fix_winding(Mesh(P.reshape(-1, 3), np.tile([0, 0, sg], (P.shape[0] * P.shape[1], 1)), fs.copy()))
            m.c = mix(mix(np.tile(hexc('#4C1D95'), (len(w), 1)), hexc('#25D9DE'), w * (1 - rr * .5)), hexc('#F0ABFC'), smooth(.80, 1., rr))
            m.g[:] = .3
            m.e = (.5 + 1.1 * w * (1 - rr) + smooth(.85, 1., rr) * 1.2).astype(F)
            g.add(m.noao().bone(bone))
        g.add(tube([(cx + np.cos(x) * R, cy + np.sin(x) * R, cz) for x in t[:-1]], R * .055, 8, closed=True).color('#F0ABFC').emit(1.3).noao().bone(bone))
    swirl(0, .86, -.30, .52, 'spin')
    w = g.palm + np.array([.02, -.02, .11], F)
    swirl(w[0], w[1], w[2], .085, 'handR')
    g.save(1.72, ground=False, left=True)


def lightning_lord():
    g = Guy('lightning_lord', hip=.46, neck=.90, arm=(.255, .840), legs=False, reach=(.07, .14), fore=.19, body=.34)
    c, y = '#93C5FD', '#FDE047'
    g.torso(grad((.45, '#1E3A8A'), (.95, '#3B82F6')), lambda p: smin(s_ell(p, (0, .74, 0), (.215, .205, .175)), s_ell(p, (0, .86, 0), (.225, .10, .160)), .07), tris=900, gloss=.55)
    # Туча вместо ног.
    puffs = [(0, .42, 0, .19), (.19, .36, .04, .14), (-.19, .37, .05, .145), (.10, .33, .16, .13), (-.09, .32, .17, .13), (.12, .35, -.15, .14), (-.13, .36, -.14, .14), (0, .27, .02, .12), (.27, .43, -.05, .095), (-.28, .44, -.03, .10)]

    def cloud(p):
        d = np.full(len(p), 9., F)
        for x, yy, z, r in puffs:
            d = smin(d, s_ball(p, (x, yy, z), r), .05)
        return d
    g.add(blob(cloud, .019, 1700).color(lambda v, n: mix(hexc('#475569'), hexc('#E2E8F0'), smooth(-.6, .8, n[:, 1]))).gloss(.12).bone('body'))
    for k, (x, z, b) in enumerate(((.10, .12, .05), (-.12, .06, .02), (.02, -.10, .08))):
        g.add(bolt((x, .26, z), (x * 1.5, b, z * 1.3), .04, 6, k + 3, .013).bone('body'))
    g.add(prism(zigzag(.16, .27), .036, .010).rot('y', 180).move(0, .790, g.on(0, .79, g.tf)[2] + .014).color(y).emit(1.5).noao().bone('body'))
    for s, n in SIDES:
        g.add(blob(lambda p: smax(s_ell(p, (s * .270, .885, 0), (.135, .085, .130)), -(p[:, 1] - .855), .01), .015, 280).color(y).gloss(.85).emit(.1).bone('arm' + n))
    g.skull(grad((.94, '#60A5FA'), (1.2, c)), lambda p: smin(s_ell(p, (0, 1.165, 0), (.270, .245, .250)), s_ell(p, (0, 1.03, .05), (.200, .115, .175)), .08), 1100)
    g.eyes(.105, 1.170, .082, white='#FFFFFF', iris='#1D4ED8', pr=.42, lid=32, skin=c, look=(-.08, 0), glow=.35).brows(.108, 1.272, .16, .026, 16, '#FFFFFF')
    g.nose(1.095, (.036, .034, .040), '#60A5FA').grin(1.005, .13, .040)
    # Борода и волосы из белых зигзагов.
    for k, (x, l) in enumerate(((0, .30), (-.075, .25), (.075, .25), (-.145, .17), (.145, .17))):
        q = np.array([x, .985 + abs(x) * .45, .205 - abs(x) * .55], F)
        g.add(tube([q, q + [.025, -l * .33, .035], q + [-.020, -l * .62, .030], q + [.008, -l, .010]], [.050, .044, .032, .003], 7).color('#F8FAFC').shade(1.05, .88).gloss(.2).emit(.08).bone('head'))
    g.hair('#F8FAFC', lambda p: smin(1.295 - p[:, 1], p[:, 2] + .07, .04), .034, 800, .2)
    for k in range(7):
        t = np.radians(-72 + k * 24)
        q = np.array([np.sin(t) * .24, 1.17 + np.cos(t) * .24, -.03], F)
        o = np.array([np.sin(t), np.cos(t), 0], F)
        g.add(tube([q, q + o * .09 + [.025, 0, 0], q + o * .13 - [.02, 0, 0], q + o * .24], [.040, .034, .028, .003], 7).color('#F8FAFC').gloss(.2).emit(.1).bone('head'))
    g.add(prism(zigzag(.12, .19), .030, .008).rot('y', 180).move(0, 1.375, .235).color(y).emit(1.4).noao().bone('head'))
    g.arms(c, .050, size=1.12, gloss=.35)
    w = g.palm + np.array([.0, -.01, .06], F)
    for q in (prism(zigzag(.17, .62), .040, .010).rot('y', 180), prism(zigzag(.17, .62) * [-1, 1], .040, .010)):
        g.hold(q.rot('x', 12).move(*(w + [0, .12, 0])).color('#FFFBEB').emit(1.9).noao())
    g.save(1.66, ground=False, k=1.04, left=True)


def space_whale():
    g = Guy('space_whale', hip=.70, neck=.80, legs=False, arms=False, body=.72)
    body = lambda p: smin(smin(s_ell(p, (0, .84, .10), (.385, .335, .46)), s_ell(p, (0, .82, -.36), (.200, .175, .30)), .16), s_cap(p, (0, .84, -.55), (0, .98, -.80), .085, .045), .08)
    rnd = np.random.default_rng(11)

    def sky(v, n):
        top = mix(mix(hexc('#1E3A8A'), hexc('#3B82F6'), smooth(.7, 1.1, v[:, 1])), hexc('#A855F7'), smooth(.05, .6, noise(v, 6, 5)) * .55)
        w = smooth(.80, .70, v[:, 1] + .10 * smooth(.3, -.3, v[:, 2]))
        return mix(top, mix(hexc('#E0F2FE'), hexc('#BAE6FD'), .5 + .5 * np.sin(v[:, 0] * 70)), w)
    g.torso(sky, body, tris=2600, gloss=.75)
    g.hf = body
    for _ in range(44):
        t, z = rnd.uniform(-1.25, 1.25), rnd.uniform(-.62, .45)
        q = snap(body, (np.sin(t) * .45, .84 + np.cos(t) * .42, z))
        g.add(ball(rnd.uniform(.005, .013), 6, 5).move(*q).color('#FFFFFF').emit(2.2).noao().bone('body'))
    for s, n in SIDES:   # глаза по бокам морды
        c = snap(body, (s * .30, .885, .46))
        g.m.bone('pupil' + n, 'body', c)
        e, q = eye(s, c - np.array([s * .012, 0, .020], F), .066, parent='body', prefix='x' + n, white='#FFFFFF', iris='#1E1338', pr=.62, lid=24, skin='#3B82F6', look=(s * .10, 0))
        for x in e:
            g.m.bone(x[0].replace('x', 'q') if x[0].startswith('pupil') else x[0].replace('x', ''), *x[1:])
        for x in q:
            x.bone({'pupilx' + n: 'pupilq' + n, 'lidx' + n: 'lid' + n}.get(x.b, x.b))
        g.add(*q)
        q = snap(body, (s * .24, .765, .50))
        g.add(ball(.040, 11, 8).scale(1, .62, .4).move(*q).color('#F9A8D4').noao().bone('body'))
        g.bone('wing' + n, 'body', (s * .33, .72, .08))
        g.add(blob(lambda p: s_cap(np.stack([p[:, 0], p[:, 1] * 2.0, p[:, 2]], 1), (s * .32, 1.44, .08), (s * .60, 1.22, -.10), .105, .040), .015, 300).color(grad((.55, '#1E40AF'), (.75, '#3B82F6'))).gloss(.7).bone('wing' + n))
    g.grin(.745, .40, .080, bone='body', dark='#0F172A', tongue='#FB7185')
    g.m.bone('tail', 'body', (0, .94, -.74))
    for s, _ in SIDES:
        g.add(blob(lambda p: s_cap(np.stack([p[:, 0], (p[:, 1] - 1.02) * 2.2, p[:, 2]], 1), (s * .04, -.02, -.80), (s * .27, .14, -.95), .095, .020), .014, 240).color('#3B82F6').gloss(.7).bone('tail'))
    # Кольцо Сатурна-шляпа и звёздный фонтан.
    g.m.bone('orbit', 'body', (0, 1.17, .08))
    g.add(tube([(np.cos(t) * .235, 1.19 + .03 * np.cos(t), .08 + np.sin(t) * .235) for t in np.linspace(0, 2 * np.pi, 33)[:-1]], .020, 7, closed=True).scale(1, .45, 1, at=(0, 1.19, 0)).color('#FDE047').gloss(.8).emit(.5).noao().bone('orbit'))
    for k in range(5):
        t = 2 * np.pi * k / 5
        g.add(ball(.026, 9, 7).move(np.cos(t) * .235, 1.19 + .013 * np.cos(t), .08 + np.sin(t) * .235).color('#F472B6' if k % 2 else '#67E8F9').emit(1.2).noao().bone('orbit'))
    for k in range(4):
        a = 2 * np.pi * k / 4 + .4
        g.add(tube(bez((0, 1.15, .08), (np.cos(a) * .04, 1.36, .08 + np.sin(a) * .04), (np.cos(a) * .14, 1.30, .08 + np.sin(a) * .14), n=7), np.linspace(.022, .010, 7), 6).color('#A5F3FC').emit(1.1).noao().bone('body'))
    g.save(1.42, topbone='body', hold=(0, .5, .45), ground=False, k=1.05)


# ---------- мифические ----------

def planet_eater():
    g = Guy('planet_eater', hip=.25, neck=.70, arm=(.405, .60), legs=False, reach=(.09, .06), fore=.13, body=.30)
    f = lambda p: s_ball(p, (0, .72, 0), .43) - .010 * noise(p, 9, 3)

    def paint(v, n):
        y, a = v[:, 1] - .72, np.arctan2(v[:, 0], v[:, 2])
        band = .5 + .5 * np.sin(y * 26 + np.sin(a * 3 + y * 8) * .9)
        c = mix(mix(hexc('#9D174D'), hexc('#DB2777'), band), hexc('#F9A8D4'), smooth(.55, .95, band) * .6)
        return mix(c, hexc('#FDF2F8'), smooth(.30, .40, y + .02 * np.sin(a * 7)))
    g.torso(paint, f, tris=2300, gloss=.45, emit=.05)
    g.hf = f
    for x, y, r in ((-.27, .93, .050), (.31, .52, .042), (-.33, .50, .034), (.10, 1.06, .036)):   # кратеры
        q = g.on(x, y, f)
        g.add(sdf(lambda p: np.maximum(np.abs(f(p)) - .010, np.abs(ln(p - q) - r) - .010) - .002, q - r * 1.6, q + r * 1.6, r / 5, 150).color('#831843').gloss(.4).noao().bone('body'))
    g.eyes(.155, .915, .118, .40, white='#FFFBEB', iris='#4C0519', pr=.42, lid=24, skin='#DB2777', parent='body', look=(-.08, -.10)).brows(.165, 1.060, .18, .026, 14, '#500724', 'body')
    # Огромная пасть с планеткой на обед.
    g.grin(.610, .62, .250, bone='body', dark='#3B0220', tongue='#FB7185', teeth=((-.200, .055, .058, True), (-.125, .055, .066, True), (-.045, .055, .068, True), (.040, .055, .068, True), (.120, .055, .066, True), (.195, .055, .058, True),
                                                                                (-.140, .050, .046, False), (-.065, .050, .050, False), (.065, .050, .050, False), (.140, .050, .046, False)))
    q = np.array([.02, .520, .455], F)
    g.add(ball(.066, 16, 12).move(*q).color(lambda v, n: np.where((noise(v, 34, 6) > .15)[:, None], hexc('#22C55E'), hexc('#38BDF8'))).gloss(.8).emit(.25).noao().bone('body'))
    g.add(tube([q + [np.cos(t) * .105, np.cos(t) * .030, np.sin(t) * .105] for t in np.linspace(0, 2 * np.pi, 25)[:-1]], .009, 6, closed=True).color('#FDE047').gloss(.7).emit(.4).noao().bone('body'))
    # Кольца: спереди опущены, чтобы не закрывать лицо.
    ring = lathe([(.505, 0), (.515, .010), (.630, .010), (.640, 0), (.630, -.010), (.515, -.010), (.505, 0)], 56)

    def bands(v, n):
        r = np.hypot(v[:, 0], v[:, 2])
        return mix(mix(np.tile(hexc('#5B21B6'), (len(v), 1)), hexc('#C084FC'), smooth(.505, .56, r)), hexc('#FDE68A'), smooth(.60, .64, r) * .9)
    g.add(ring.color(bands).gloss(.6).emit(.10).noao().rot('x', 33).rot('z', -7).move(0, .72, 0).bone('body'))
    g.m.bone('orbit', 'body', (0, 1.06, 0))
    for k, (c, r, y) in enumerate((('#CBD5E1', .062, .05), ('#FB923C', .046, -.02), ('#A78BFA', .038, .09))):
        t = 2 * np.pi * k / 3
        g.add(ball(r, 14, 10).move(np.sin(t) * .56, 1.06 + y, np.cos(t) * .56).color(lambda v, n, c=c: mix(hexc(c), hexc(c) * .72, smooth(.1, .4, noise(v, 40, 2)))).gloss(.4).emit(.12).noao().bone('orbit'))
    g.arms('#BE185D', .046, hand='mitten', skin='#F472B6', size=1.15)
    g.save(1.20, topbone='body', ground=False, strength=.8)


def infinity_guardian():
    g = Guy('infinity_guardian', hip=.46, neck=.88, arm=(.300, .825), legs=False, reach=(.06, .16), fore=.21, body=.36)
    w, t, d = '#F1F5F9', '#06B6D4', '#164E63'
    f = lambda p: smin(smin(s_ell(p, (0, .745, 0), (.235, .180, .185)), s_ell(p, (0, .57, 0), (.140, .11, .125)), .06), s_cap(p, (0, .52, 0), (0, .25, 0), .125, .015), .06)
    g.torso(grad((.25, '#0E7490'), (.60, d), (.9, '#1E6E86')), f, tris=900, gloss=.65)
    g.shell(w, .585, .915, f=lambda p: s_ell(p, (0, .745, 0), (.235, .180, .185)), out=.022, thick=.018, tris=900, gloss=.80, cut=lambda p: np.minimum(np.abs(p[:, 0]) - .022, .9 - p[:, 1] + .35 * np.abs(p[:, 0])))
    loop = lambda a, k: np.stack([a * np.cos(k) / (1 + np.sin(k) ** 2), a * 1.25 * np.sin(k) * np.cos(k) / (1 + np.sin(k) ** 2)], 1)
    k = np.linspace(0, 2 * np.pi, 41)[:-1]
    g.add(tube([g.on(x, .765 + y, g.tf, .056) for x, y in loop(.105, k)], .0155, 7, closed=True).color('#A5F3FC').emit(2.2).noao().bone('body'))
    for i in range(7):   # пластины юбки
        a = 2 * np.pi * i / 7 + .22
        o = np.array([np.sin(a), 0, np.cos(a)], F)
        g.add(shard(o * .135 + [0, .555, 0], o * .215 + [0, .285 + .03 * (i % 2), 0], .062, w, sides=5, tip=.5, gloss=.85, emit=.02, top=t, seed=i).bone('body'))
    # Шлем с визором, гребень и боковые крылья.
    g.skull(w, lambda p: smin(s_ell(p, (0, 1.13, 0), (.245, .245, .245)), s_ell(p, (0, 1.00, .05), (.185, .110, .175)), .07), 1000, gloss=.85)
    vis = lambda p: np.maximum(np.abs(p[:, 0]) - .190, np.abs(p[:, 1] - 1.125) - .072 + .10 * np.abs(p[:, 0])) - .01
    g.add(patch(g.hf, vis, (-.23, 1.02, .02), (.23, 1.23, .31), .010, 420, .008, .012).color('#0C2A36').gloss(.98).bone('head'))
    for s, n in SIDES:
        g.m.bone('pupil' + n, 'head', (s * .088, 1.125, .10))
        g.add(ball(.040, 13, 10).scale(1, 1.25, .42).move(*g.on(s * .088, 1.128, out=.014)).color('#A5F3FC').emit(2.2).noao().bone('pupil' + n))
        g.add(shard((s * .225, 1.12, -.03), (s * .40, 1.36, -.13), .055, w, sides=4, tip=.6, gloss=.85, emit=.03, top=t, seed=3).bone('head'), shard((s * .22, 1.06, -.03), (s * .37, 1.18, -.13), .040, w, sides=4, tip=.6, gloss=.85, emit=.03, top=t, seed=4).bone('head'))
    g.add(blob(lambda p: np.maximum(s_ell(p, (0, 1.275, -.05), (.026, .175, .215)), 1.10 - p[:, 1]), .013, 260).color(t).gloss(.7).emit(.45).bone('head'))
    g.add(tube([g.on(x, .975, out=.006) for x in np.linspace(-.075, .075, 7)], .0085, 6).color(t).emit(.9).noao().bone('head'))
    # Знак бесконечности за спиной.
    p = loop(.46, np.linspace(0, 2 * np.pi, 61)[:-1])
    g.add(tube(np.column_stack([p[:, 0], 1.10 + p[:, 1], np.full(len(p), -.30)]), .026, 9, closed=True).color(lambda v, n: mix(hexc('#06B6D4'), hexc('#CFFAFE'), .5 + .5 * np.sin(v[:, 0] * 9))).emit(1.25).noao().bone('body'))
    g.arms(d, .044, hand='mitten', skin=w, size=1.12, gloss=.65)
    for s, n in SIDES:
        sh, el = g.sh * [s, 1, 1], g.el * [s, 1, 1]
        g.add(blob(lambda p: smax(s_ell(p, sh + [s * .015, .020, 0], (.120, .105, .125)), sh[1] - .035 - p[:, 1], .012), .015, 360).color(w).gloss(.82).bone('arm' + n), ball(.036, 11, 8).move(*(sh + [s * .125, .035, .02])).color(t).emit(1.1).noao().bone('arm' + n))
        g.add(cyl(.078, .15, .026, 16, r2=.062).move(*(el + [s * .010, -.090, .010])).color(w).gloss(.82).bone('hand' + n), cyl(.080, .020, .007, 16).move(*(el + [s * .012, -.120, .012])).color(t).emit(.9).noao().bone('hand' + n))
    g.m.bone('orbit', 'body', (0, .68, 0))
    for i in range(5):
        a = 2 * np.pi * i / 5
        c = np.array([np.sin(a) * .56, .68 + .10 * np.sin(i * 2.4), np.cos(a) * .56], F)
        g.add(shard(c - [0, .075, 0], c + [0, .075, 0], .034, t, sides=5, tip=.48, emit=.9, top='#ECFEFF', seed=i).noao().bone('orbit'))
    g.save(1.62, ground=False, k=1.06)


def crystal_titan():
    g = rocks('crystal_titan', 1, ('#134E4A', '#3E9E93'), None, seed=9, glow='#5EEAD4', gloss=.35, vary=.14)
    g.eyes(.098, 1.080, .066, .30, white='#CCFBF1', iris='#042F2E', pr=.46, lid=34, skin='#2F7F79', look=(-.08, 0), glow=.7).brows(.100, 1.165, .16, .028, 12, '#0F3D3A')
    g.grin(.965, .19, .046, dark='#042F2E', tongue=None, teeth=((-.055, .028, .026, False), (0, .028, .024, False), (.055, .028, .026, False)))
    sp = [((0, 1.22, -.02), (0, 1.62, -.08), .080, 'head'), ((.11, 1.20, -.04), (.24, 1.48, -.10), .058, 'head'), ((-.11, 1.20, -.04), (-.22, 1.50, -.10), .058, 'head'), ((.05, 1.19, -.13), (.09, 1.42, -.28), .050, 'head'), ((-.06, 1.19, -.13), (-.11, 1.40, -.28), .050, 'head'),
          ((.36, .90, -.01), (.52, 1.26, -.05), .080, 'armR'), ((-.36, .90, -.01), (-.52, 1.26, -.05), .080, 'armL'), ((.43, .86, .03), (.66, 1.04, .02), .058, 'armR'), ((-.43, .86, .03), (-.66, 1.04, .02), .058, 'armL'), ((.40, .88, -.09), (.58, 1.12, -.20), .056, 'armR'), ((-.40, .88, -.09), (-.58, 1.12, -.20), .056, 'armL'),
          ((0, .84, -.20), (0, 1.18, -.46), .078, 'body'), ((.13, .74, -.20), (.25, .98, -.44), .062, 'body'), ((-.13, .74, -.20), (-.25, .98, -.44), .062, 'body')]
    for i, (a, b, r, bone) in enumerate(sp):
        g.add(shard(a, b, r, '#2DD4BF', top='#F0FDFA', emit=.70, seed=i).bone(bone))
    q = g.on(0, .755, g.tf, .015)
    for a, r, l in ((0, .046, .105), (58, .034, .075), (-58, .034, .075), (118, .030, .062), (-118, .030, .062)):
        o = np.array([np.sin(np.radians(a)), np.cos(np.radians(a)), .55], F)
        g.add(shard(q - [0, 0, .03], q + o * l, r, '#2DD4BF', top='#FFFFFF', emit=1.1, seed=int(a) + 200).noao().bone('body'))
    g.save(1.66, k=1.13)


def wirecube(s, color, emit):
    c = [np.array([x, y, z], F) * s for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    e = [(i, j) for i in range(8) for j in range(i + 1, 8) if np.sum(np.abs(c[i] - c[j]) > 1e-6) == 1]
    return join(*[tube([c[i], c[j]], s * .13, 5) for i, j in e]).color(color).emit(emit).noao()


def dimension_lord():
    g = Guy('dimension_lord', hip=.44, neck=.88, arm=(.235, .810), legs=False, reach=(.09, .13), fore=.19, body=.34)
    f = lambda p: smin(smin(s_ell(p, (0, .72, 0), (.185, .20, .155)), s_ell(p, (0, .83, 0), (.200, .085, .150)), .06), smax(np.hypot(p[:, 0], p[:, 2]) - np.interp(p[:, 1], [.2, .30, .60, .80], [.10, .275, .170, .12]) - .026 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 7) * np.clip(.62 - p[:, 1], 0, 1) * 2, np.maximum(.26 + .06 * np.cos(np.arctan2(p[:, 0], p[:, 2]) * 7) - p[:, 1], p[:, 1] - .78), .03) * .8, .06)
    g.torso(grad((.24, '#22D3EE'), (.33, '#A21CAF'), (.60, '#701A75'), (.92, '#C026D3')), f, tris=1700, gloss=.4, emit=.04)
    for s in (-1, 1):
        g.add(tube([g.on(s * (.030 + .10 * (.84 - y) ** 1.5), y, f, .008) for y in (.86, .76, .66, .56, .46, .36)], .012, 6).color('#F0ABFC').emit(.8).noao().bone('body'))
    g.add(facet(prism([(0, .052), (.040, 0), (0, -.052), (-.040, 0)], .036, .018)).rot('y', 180).move(*g.on(0, .770, f, .014)).color('#22D3EE').emit(1.6).noao().bone('body'))
    # Голова в капюшоне, маска из двух половин.
    g.skull('#3B0764', lambda p: s_ell(p, (0, 1.10, -.02), (.265, .270, .250)), 900, gloss=.4)
    mask = lambda p: smin(np.hypot(p[:, 0] / 1., (p[:, 1] - 1.115) / 1.10) - .205, np.hypot(p[:, 0] * 1.25, (p[:, 1] - .975)) - .105, .06)
    for s, c, gl in ((1, '#F8FAFC', .08), (-1, '#160A2A', .0)):
        g.add(patch(lambda p: g.hf(p) - .022, lambda p, s=s: np.maximum(mask(p), .004 - s * p[:, 0]), (-.26, .84, -.02), (.26, 1.38, .34), .012, 520, .010, .016).color(c).gloss(.85).emit(gl).noao().bone('head'))
    g.hf2, g.hf = g.hf, (lambda p, h=g.hf: h(p) - .032)
    for s, n, c in ((1, 'R', '#C026D3'), (-1, 'L', '#22D3EE')):
        g.m.bone('pupil' + n, 'head', (s * .092, 1.12, .08))
        q = g.on(s * .092, 1.125, out=.006)
        g.add(ball(1, 14, 10).scale(.056, .034, .020).rot('z', s * 16).move(*q).color('#1E0B3B' if s > 0 else c).emit(0 if s > 0 else 2.).gloss(.9).noao().bone('pupil' + n), ball(.017, 9, 7).move(*(q + [-s * .008, 0, .016])).color(c if s > 0 else '#FFFFFF').emit(2.6).noao().bone('pupil' + n))
        g.add(tube([g.on(s * .100, 1.045, out=.004), g.on(s * .092, .985, out=.004), g.on(s * .074, .930, out=.004)], [.012, .009, .003], 6).color(c).emit(1.1).noao().bone('head'))
    g.add(tube([g.on(x, .958 - .020 * np.cos(x * 24), out=.004) for x in np.linspace(-.070, .070, 9)], .0075, 6).color('#F0ABFC').emit(1.1).noao().bone('head'))
    # Рога, замыкающиеся в кольцо, в нём — звезда-портал.
    g.pair(bez((.17, 1.28, -.06), (.40, 1.42, -.08), (.34, 1.74, -.08), (.045, 1.76, -.08), n=12), [.060, .060, .056, .051, .046, .041, .036, .031, .026, .020, .013, .004], '#1E0B3B', 'head', 9, .8)
    g.pair(bez((.235, 1.345, -.045), (.36, 1.45, -.045), (.31, 1.68, -.045), n=9), .010, '#F0ABFC', 'head', 6, .5, 1.2)
    g.add(facet(shard((0, 1.44, -.08), (0, 1.70, -.08), .058, '#22D3EE', sides=6, tip=.48, emit=1.5, top='#FFFFFF')).noao().bone('head'))
    # Острые наплечники и рукава.
    for s, n in SIDES:
        sh = g.sh * [s, 1, 1]
        g.add(blob(lambda p: smax(smin(s_ell(p, sh + [s * .02, .015, 0], (.120, .070, .125)), s_cap(p, sh + [s * .07, .03, 0], sh + [s * .24, .155, -.02], .050, .004), .05), sh[1] - .04 - p[:, 1], .01), .014, 420).color('#1E0B3B').gloss(.8).bone('arm' + n))
        g.add(tube([sh + [s * -.05, .078, .08], sh + [s * .09, .080, .07], sh + [s * .24, .160, -.01]], .0085, 6).color('#22D3EE').emit(1.1).noao().bone('arm' + n))
    g.arms('#701A75', .044, sleeve='#A21CAF', cuff='#22D3EE', hand='claw', skin='#D8B4FE', claws='#22D3EE', size=1.08)
    g.cape('#3B0764', '#22D3EE', top=.84, bottom=.30, r0=.20, r1=.42, arc=105, gloss=.4)
    g.m.bone('orbit', 'body', (0, .72, 0))
    for i in range(4):
        a = 2 * np.pi * i / 4 + .5
        c = (np.sin(a) * .60, .72 + .16 * np.cos(i * 1.9), np.cos(a) * .60)
        s = .058 + .014 * (i % 2)
        g.add(wirecube(s, '#F0ABFC' if i % 2 else '#67E8F9', 1.3).rot('y', 30 * i).rot('x', 24 + 17 * i).move(*c).bone('orbit'), rbox(s * .85, s * .85, s * .85, .006, 1).rot('y', 40 + 25 * i).rot('z', 20 * i).move(*c).color('#FFFFFF').emit(1.6).noao().bone('orbit'))
    g.save(1.84, ground=False)


# ---------- секретные ----------

def living_black_hole():
    g = Guy('living_black_hole', hip=.45, neck=.70, arm=(.235, .690), legs=False, reach=(.11, .06), fore=.13, body=.48)
    f = lambda p: s_ball(p, (0, .80, 0), .285)
    g.torso(lambda v, n: mix(hexc('#05020D'), hexc('#4C1D95'), smooth(.55, .0, n[:, 2] * .7 + n[:, 1] * .7) * .75), f, tris=1300, gloss=.96)
    g.hf = f
    g.eyes(.108, .920, .080, .30, white='#F5F3FF', iris='#6D28D9', pr=.44, lid=30, skin='#1E0B3B', parent='body', look=(-.08, -.04), glow=.9)
    g.grin(.842, .17, .042, bone='body', dark='#C084FC', tongue=None)
    # Светящееся кольцо вокруг тени и диск раскалённого вещества.
    a = np.linspace(0, 2 * np.pi, 49)[:-1]
    g.add(tube([(np.cos(t) * .335, .80 + np.sin(t) * .335, -.05) for t in a], lambda_radius(a, .013, .008), 8, closed=True).color(lambda v, n: mix(hexc('#FB923C'), hexc('#FFFBEB'), smooth(.7, 1.12, v[:, 1]))).emit(2.2).noao().bone('body'))
    g.m.bone('orbit', 'body', (0, .80, 0))
    n, k = 64, 9
    t, r = np.linspace(0, 2 * np.pi, n + 1), np.linspace(.35, .62, k)
    T, R = np.meshgrid(t, r)
    u = (R - .35) / .27
    for sg in (1, -1):
        P = np.stack([np.cos(T) * R, .80 + sg * .014 * np.sin(np.pi * u), np.sin(T) * R], 2).reshape(-1, 3)
        i, j = np.meshgrid(np.arange(k - 1), np.arange(n), indexing='ij')
        q = (i * (n + 1) + j).ravel()
        m = fix_winding(Mesh(P, np.tile([0, sg, 0], (len(P), 1)), np.vstack([np.stack([q, q + n + 1, q + n + 2], 1), np.stack([q, q + n + 2, q + 1], 1)])))
        w = (.5 + .5 * np.sin(T * 3 + u * 7)) * .6 + .4 * (.5 + .5 * np.sin(T * 7 + u * 15))
        w, uu = w.reshape(-1), u.reshape(-1)
        m.c = mix(mix(mix(np.tile(hexc('#FFF7D6'), (len(uu), 1)), hexc('#FB923C'), smooth(.0, .35, uu)), hexc('#DB2777'), smooth(.3, .7, uu)), hexc('#4C1D95'), smooth(.62, 1., uu))
        m.e = ((2.3 * (1 - uu) ** 1.5 + .35) * (.45 + .75 * w)).astype(F)
        g.add(m.noao().bone('orbit'))
    for i in range(7):   # звёзды и планетка, которым не повезло
        b, rr = 2 * np.pi * i / 7 + .3, .56 + .10 * (i % 3)
        g.add(ball(.014 + .006 * (i % 3), 8, 6).move(np.cos(b) * rr, .80 + .055 * np.sin(i * 2.), np.sin(b) * rr).color('#FDE68A' if i % 2 else '#A5F3FC').emit(2.).noao().bone('orbit'))
    g.add(ball(.050, 14, 10).move(.66, .83, .10).color(lambda v, nn: np.where((noise(v, 40, 4) > .1)[:, None], hexc('#38BDF8'), hexc('#22C55E'))).gloss(.7).emit(.25).noao().bone('orbit'))
    g.arms('#1E0B3B', .038, hand='mitten', skin='#4C1D95', size=1.05, gloss=.8)
    g.save(1.10, hold=(0, 1.10, 0), topbone='body', ground=False, strength=.5, halo=(f, .035, '#A855F7', .55))


def lambda_radius(a, base, amp):
    """Толщина кольца меняется по окружности: сверху толще."""
    return (base + amp * np.sin(a)).astype(F)


def voxels(cells, s, at=(0, 0, 0), shift=None):
    """Сетка из кубиков: рисуются только наружные грани. cells: {(i, j, k): цвет}; shift: {j: (dx, dz)} — сбитые ряды."""
    shift = shift or {}
    V, N, C = [], [], []
    for (i, j, k), c in cells.items():
        dx, dz = shift.get(j, (0, 0))
        o = np.array([i * s + dx, j * s, k * s + dz], F) + np.asarray(at, F)
        for ax in range(3):
            for sg in (1, -1):
                d = [0, 0, 0]
                d[ax] = sg
                nb = (i + d[0], j + d[1], k + d[2])
                if nb in cells and (ax != 1 or shift.get(j, (0, 0)) == shift.get(nb[1], (0, 0))):
                    continue
                n = np.array(d, F)
                u = np.roll(n, 1) * s * .5
                w = np.cross(n, u)
                b = o + n * s * .5
                V += [b - u - w, b + u - w, b + u + w, b - u + w]
                N += [n] * 4
                C += [hexc(c)] * 4
    q = np.arange(len(V) // 4) * 4
    m = fix_winding(Mesh(np.array(V, F), np.array(N, F), np.vstack([np.stack([q, q + 1, q + 2], 1), np.stack([q, q + 2, q + 3], 1)])))
    m.c = np.array(C, F)
    return m


def fill(f, s, at, lo, hi, paint):
    """Кубики внутри тела f: оставляет только те, что видны снаружи."""
    r = [np.arange(int(np.floor(lo[a] / s)), int(np.ceil(hi[a] / s)) + 1) for a in range(3)]
    g = np.stack(np.meshgrid(*r, indexing='ij'), -1)
    inside = f(((g * s).reshape(-1, 3) + np.asarray(at, F)).astype(F)).reshape(g.shape[:3]) < 0
    pad = np.pad(inside, 1)
    deep = pad[2:, 1:-1, 1:-1] & pad[:-2, 1:-1, 1:-1] & pad[1:-1, 2:, 1:-1] & pad[1:-1, :-2, 1:-1] & pad[1:-1, 1:-1, 2:] & pad[1:-1, 1:-1, :-2]
    full = {tuple(int(x) for x in g[q]) for q in zip(*np.nonzero(inside))}
    return {tuple(int(x) for x in g[q]): paint(*[int(x) for x in g[q]]) for q in zip(*np.nonzero(inside & ~deep))}, full


def reality_glitch():
    g = Guy('reality_glitch', hip=.45, neck=.86, arm=(.31, .78), legs=False, arms=False, body=.40)
    s = .062
    rnd = np.random.default_rng(404)
    pink, cyan, mag = '#F0ABFC', '#22D3EE', '#D946EF'

    def paint(i, j, k):
        q = rnd.random()
        if j in (4, 9, 15):
            return cyan if i + k > 0 else mag
        return pink if q < .72 else '#E879F9' if q < .86 else '#A78BFA' if q < .93 else '#FFFFFF' if q < .965 else '#160A2A'
    body = lambda p: np.minimum(s_box(p, (0, .66, 0), (.20, .19, .14), .02), s_box(p, (0, .43, 0), (.13, .07, .10), .02))
    c, _ = fill(body, s, (0, 0, 0), (-.3, .2, -.3), (.3, .95, .3), paint)
    g.add(voxels(c, s, shift={9: (.055, 0), 10: (.055, 0), 7: (-.030, .02)}).gloss(.35).emit(.10).bone('body'))
    head = lambda p: s_box(p, (0, 1.12, 0), (.28, .23, .23), .02)
    c, _ = fill(head, s, (0, 0, 0), (-.4, .8, -.4), (.4, 1.5, .4), paint)
    c.pop((4, 21, -3), None)
    sh = {15: (-.075, 0), 20: (.050, .01), 21: (.090, .01)}
    g.add(voxels(c, s, shift=sh).gloss(.35).emit(.10).bone('head'))
    z = 4 * s + .012
    px = lambda x, y, w, h, col, e=0., dz=0.: g.add(rbox(w, h, .030, .003, 0).move(x, y, z + dz).color(col).emit(e).gloss(.5).noao().thin().bone('head'))
    # Глаза-пиксели: правый на месте, левый «съехал».
    px(.115, 1.150, s * 2.6, s * 2.6, '#FFFFFF', .35), px(.100, 1.135, s * 1.45, s * 1.45, '#160A2A', 0, .012), px(.078, 1.160, s * .55, s * .55, '#FFFFFF', 1.5, .022)
    px(-.150, 1.195, s * 2.9, s * 1.7, '#FFFFFF', .35), px(-.172, 1.190, s * 1.3, s * 1.2, '#160A2A', 0, .012), px(-.195, 1.210, s * .5, s * .5, '#FFFFFF', 1.5, .022)
    px(-.128, 1.110, s * 1.9, s * .7, cyan, 1.1)
    for i, x in enumerate(np.linspace(-.11, .13, 6)):
        px(x, .995 + (.022 if i % 2 else 0), s * .86, s * .62, '#160A2A' if i != 4 else mag, 0 if i != 4 else 1.)
    for sd, n in SIDES:   # руки парят отдельно от тела
        g.bone('arm' + n, 'body', (sd * .30, .80, 0)).bone('hand' + n, 'arm' + n, (sd * .37, .66, .02))
        arm = {(i, j, k): paint(i, j + 1, k) for i in (0, 1) for j in range(2) for k in (0, 1)}
        g.add(voxels(arm, s * .92, (sd * .37 - s * .46, .70, -s * .46)).gloss(.35).emit(.10).bone('arm' + n))
        hand = {(i, j, k): (cyan if j == 0 else pink) if sd > 0 else (mag if j == 0 else '#A78BFA') for i in range(2) for j in range(2) for k in range(3)}
        g.add(voxels(hand, s * .92, (sd * .42 - s * .46, .50, -s * .5)).gloss(.35).emit(.12).bone('hand' + n))
    g.palm = np.array([.42, .47, .06], F)
    g.m.bone('orbit', 'body', (0, .80, 0))
    for i in range(12):   # выпавшие из реальности кубики
        a, r = 2 * np.pi * i / 12, .46 + .16 * ((i * 7) % 5) / 5
        q = s * (.45 + .5 * ((i * 5) % 4) / 4)
        g.add(rbox(q, q, q, .003, 0).rot('y', 31 * i).move(np.cos(a) * r, .40 + .95 * ((i * 5) % 12) / 12, np.sin(a) * r).color((cyan, mag, pink, '#FFFFFF')[i % 4]).emit(.9).noao().bone('orbit'))
    for j, (x, y) in enumerate(((0, .30), (.07, .22), (-.06, .24), (.02, .13))):
        q = s * (.9 - j * .15)
        g.add(rbox(q, q, q, .003, 0).move(x, y, .01 * j).color((pink, cyan, mag, pink)[j]).emit(.35).gloss(.3).bone('body'))
    g.save(1.48, ground=False)


def giant_register():
    g = Guy('giant_register', hip=.10, neck=.70, legs=False, arms=False, body=.10)
    c, d, l = '#FB923C', '#9A3412', '#FED7AA'
    paint = grad((.05, '#C2410C'), (.45, c), (1.1, '#FDBA74'))
    base = lambda p: s_box(p, (0, .27, 0), (.42, .17, .31), .055)
    slope = lambda p: smax(s_box(p, (0, .60, -.035), (.365, .22, .265), .055), (p[:, 2] - .235) * .78 + (p[:, 1] - .46) * .62, .03)
    g.torso(paint, base, tris=1300, gloss=.72)
    g.add(blob(slope, .018, 1100).color(paint).gloss(.72).bone('body'))
    # Табло с глазами.
    head = lambda p: s_box(p, (0, .985, -.12), (.300, .165, .115), .055)
    g.skull(paint, head, 900, gloss=.72, bone='body')
    g.add(patch(head, lambda p: s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, .985, 0), (.240, .110, .5), .05), (-.27, .84, -.08), (.27, 1.13, .06), .011, 420, .008, .010).color('#2B1A4A').gloss(.9).bone('body'))
    g.eyes(.118, .990, .098, .36, white='#FFFBEB', iris='#7C2D12', pr=.48, lid=24, skin=c, parent='body', look=(-.06, -.04))
    g.add(tube(bez((-.225, 1.150, -.10), (0, 1.185, -.08), (.225, 1.150, -.10), n=9), .020, 7).color(GOLD).gloss(.95).bone('body'))
    # Клавиши на скате.
    cols = ('#F8FAFC', '#38BDF8', '#73FF57', '#FF4267', GOLD)
    n = np.array([0, .62, .78], F) / np.hypot(.62, .78)
    for r in range(3):
        for k in range(5):
            q = np.array([-.22 + k * .11, .700 - r * .088, 0], F)
            q[2] = .235 - (q[1] - .46) * .62 / .78 + .004
            g.add(rbox(.080, .064, .050, .016, 1).rot('x', -38.5).move(*(q + n * .012)).color(cols[(k + r * 2) % 5] if k < 4 else '#FDBA74' if r else '#FF4267').gloss(.6).bone('body'))
    # Ящик-рот: зубы, купюры-язык и монеты.
    g.add(rbox(.66, .165, .050, .030, 2, sub=.16).move(0, .285, .300).color('#3B1206').gloss(.3).bone('body'))
    for k in range(6):
        g.add(rbox(.076, .052, .030, .010, 1).move(-.235 + k * .094, .335, .327).color('#FFFBEB').gloss(.6).bone('body'))
    g.add(rbox(.64, .070, .200, .024, 2, sub=.16).move(0, .205, .385).color(paint).gloss(.7).bone('body'), rbox(.60, .020, .170, .006, 1).move(0, .243, .380).color('#7C2D12').gloss(.3).bone('body'))
    for x, a in ((-.16, 8), (-.03, -5)):
        g.add(rbox(.105, .012, .20, .004, 1, sub=.05).rot('y', a).rot('x', 9).move(x, .262, .420).color('#4ADE80').gloss(.2).bone('body'), cyl(.026, .006, .002, 14).rot('x', 9).move(x, .275, .425).color('#BBF7D0').gloss(.2).noao().bone('body'))
    for i in range(7):
        g.add(cyl(.036, .012, .004, 14).rot('x', 12 * np.sin(i)).rot('z', 14 * np.cos(i * 2)).move(.13 + .06 * (i % 3), .258 + .010 * (i // 3), .345 + .035 * (i // 2 % 3)).color(GOLD).gloss(.98).emit(.08).bone('body'))
    # Ручка сбоку и рожок-чек.
    g.bone('armR', 'body', (.43, .50, -.02))
    g.add(cyl(.050, .060, .014, 16).rot('z', 90).move(.430, .50, -.02).color('#C9D3EA').gloss(.9).bone('armR'), tube([(.47, .50, -.02), (.50, .64, .02), (.50, .74, .05)], .018, 8).color('#C9D3EA').gloss(.9).bone('armR'), ball(.048, 13, 10).move(.50, .765, .06).color('#FF4267').gloss(.85).bone('armR'))
    p = bez((-.25, 1.10, -.16), (-.25, 1.34, -.20), (-.32, 1.32, -.02), n=9)
    for s in (1, -1):
        rib = np.vstack([p + [-.055, 0, 0], p + [.055, 0, 0]]).astype(F)
        nn = np.tile(np.array([0, .3, s], F) / np.hypot(.3, 1), (18, 1))
        q = np.arange(8)
        g.add(fix_winding(Mesh(rib + nn * .003, nn, np.vstack([np.stack([q, q + 9, q + 10], 1), np.stack([q, q + 10, q + 1], 1)]))).color(lambda v, _: np.where((np.sin(v[:, 1] * 150) > .5)[:, None], hexc('#CBD5E1'), hexc('#FFFFFF'))).gloss(.1).noao().bone('body'))
    for s, _ in SIDES:
        g.add(blob(lambda p: smax(s_ell(p, (s * .215, .055, .05), (.125, .075, .175)), .002 - p[:, 1], .008), .016, 360).color('#2B1A4A').gloss(.7).bone('body'))
    g.save(1.20, topbone='body', hold=(0, 1.17, -.08))


def space_cat():
    g = Guy('space_cat', hip=.34, neck=.80, arm=(.235, .70), leg=.110, reach=(.045, .14), fore=.17)
    suit, trim, fur = '#6366F1', '#FB923C', '#F8FAFC'
    f = lambda p: smin(s_ell(p, (0, .575, .01), (.225, .235, .200)), s_ell(p, (0, .745, 0), (.195, .10, .170)), .07)
    g.torso(grad((.35, '#3730A3'), (.75, suit)), f, tris=900, gloss=.45)
    cat_head(g, fur, '#CBD5E1', '#FFFFFF', y=1.06, iris='#0B2A4A', white='#7DD3FC', nose='#F472B6', ear='#FB923C')
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(tube([(np.cos(t) * .225, .835, .005 + np.sin(t) * .205) for t in a], .042, 9, closed=True).color(trim).gloss(.6).bone('body'))
    e = np.linspace(-.66, np.pi / 2, 14)
    g.add(lathe(np.stack([np.cos(e) * .420, np.sin(e) * .415], 1), 28).move(0, 1.115, .0).color('#C7D2FE').halo(.14).bone('head'))
    g.add(tube(bez((-.23, 1.27, .290), (-.15, 1.40, .250), (-.03, 1.47, .200), n=8), [.003, .011, .015, .016, .015, .012, .008, .002], 6).color('#FFFFFF').glow().emit(.6).bone('head'))
    # Пульт на груди, нашивка-рыбка, ранец с соплами.
    q = g.on(0, .62, f, .020)
    g.add(rbox(.150, .100, .040, .016, 1).move(*q).color('#E0E7FF').gloss(.6).bone('body'))
    for x, y, c in ((-.045, .018, '#FF4267'), (0, .018, '#73FF57'), (.045, .018, GOLD)):
        g.add(ball(.013, 9, 7).move(*(q + [x, y, .022])).color(c).emit(1.1).noao().bone('body'))
    g.add(rbox(.110, .022, .010, .004, 1).move(*(q + [0, -.022, .020])).color('#25D9DE').emit(.8).noao().bone('body'))
    g.belt(.485, trim, GOLD, f=f, out=.010, r=.018)
    g.add(rbox(.30, .32, .15, .050, 2).move(0, .62, -.255).color('#E0E7FF').shade(1.05, .85).gloss(.55).bone('body'))
    g.m.bone('flame', 'body', (0, .40, -.27))
    for s, _ in SIDES:
        g.add(cyl(.060, .24, .030, 14).move(s * .125, .60, -.315).color(trim).gloss(.6).bone('body'), cyl(.042, .050, .010, 14, r2=.055).move(s * .125, .455, -.315).color('#3B2C5C').gloss(.6).bone('body'))
        g.add(tube([(s * .125, .435, -.315), (s * .125, .37, -.315), (s * .125, .29, -.315)], [.034, .026, .002], 8).color(grad((.29, '#FB923C'), (.43, '#FEF9C3'))).emit(1.6).noao().bone('flame'))
    g.arms(suit, .050, sleeve=suit, cuff=trim, hand='mitten', skin=fur, size=1.05).legs(suit, .066, pants=suit, hem=.15, foot='boot', shoe=trim, sole='#7C2D12', size=1.1, boot=.17)
    g.tail(bez((0, .42, -.17), (.05, .36, -.42), (.30, .52, -.56), (.22, .84, -.50), n=12), np.linspace(.052, .040, 12), suit, '#FB923C')
    g.save(1.55)


def upside_down():
    """Строится стоя с поднятыми руками, затем целиком переворачивается."""
    g = Guy('upside_down', hip=.42, neck=.80, arm=(.235, .745), leg=.100, arms=False)
    c, d, l = '#FB7185', '#BE123C', '#FECDD3'
    g.torso(lambda v, n: np.where((np.sin((v[:, 1] - .42) * 62) > 0)[:, None], hexc('#FDE047'), hexc('#F8FAFC')), w=.190, h=.20, d=.165, y=.59, chest=.190, gloss=.2)
    g.skull(grad((.84, d), (1.05, c), (1.32, l)), lambda p: smin(s_ell(p, (0, 1.07, 0), (.300, .255, .275)), s_ell(p, (0, .955, .05), (.240, .125, .210)), .09), gloss=.4)
    # Лицо остаётся «правильным» для зрителя на голове: глаза ниже рта после переворота.
    g.eyes(.118, 1.080, .096, iris='#4C0519', pr=.50, lid=12, skin=c, look=(-.06, -.05), sizes=(1.05, .92))
    g.grin(.930, .26, .100, tongue='#FF9FB8', teeth=((-.045, .040, .036, True), (.050, .036, .034, True))).cheeks(.205, .995, .040, '#FDA4AF')
    g.nose(1.010, (.040, .032, .036), '#F43F5E')
    for k, x in enumerate((-.09, -.03, .03, .09)):   # чубчик свисает к полу
        g.add(tube(bez((x, 1.30, .02), (x * 1.3, 1.37, .03), (x * 1.7, 1.42 - .03 * (k % 2), .02), n=5), [.034, .030, .022, .012, .002], 7).color('#7C3AED').gloss(.3).bone('head'))
    # Галстук: тянется туда, куда на самом деле падает.
    q = g.on(0, .775, g.tf, .012)
    g.add(ball(.028, 10, 8).move(*q).color('#7C3AED').gloss(.4).bone('body'))
    for p, w in (([q + [0, .01, .02], q + [.02, .10, .10], q + [.03, .20, .115]], [.018, .036, .004]),):
        g.add(tube(p, w, 8).scale(1.3, 1, .5, at=tuple(q + [0, 0, .06])).color('#7C3AED').gloss(.4).bone('body'))
    g.pants('#2563EB', w=.182, y=.45, top=.49).belt(.475, '#5B3A1E', GOLD, out=.012, r=.018)
    g.legs(c, .050, pants='#2563EB', hem=.24, foot='shoe', shoe='#F8FAFC', sole='#FF4267', size=1.15)
    for s, n in SIDES:   # полосатые носки и длинные руки вверх
        x = s * g.leg
        g.add(blob(lambda p: np.maximum(s_cap(p, (x * 1.05, .23, 0), (x * 1.08, .12, .005), .058, .056), np.abs(p[:, 1] - .175) - .055) - .002, .012, 260).color(lambda v, nn: np.where((np.sin(v[:, 1] * 150) > 0)[:, None], hexc('#73FF57'), hexc('#8B5CF6'))).gloss(.15).bone('leg' + n))
        sh, el, wr = np.array([s * .235, .745, 0], F), np.array([s * .385, 1.06, .01], F), np.array([s * .365, 1.40, .02], F)
        g.bone('arm' + n, 'body', sh).bone('hand' + n, 'arm' + n, el)
        g.add(blob(lambda p: s_cap(p, sh, el, .054, .048), .013, 260).color(c).shade().gloss(.35).bone('arm' + n), blob(lambda p: s_cap(p, sh, sh + (el - sh) * .42, .068, .064), .014, 200).color('#FDE047').gloss(.2).bone('arm' + n))
        g.add(blob(lambda p: s_cap(p, el, wr, .048, .044), .013, 260).color(c).shade().gloss(.35).bone('hand' + n))

        def palm(p):
            q = s_ell(p, wr + [0, .050, .015], (.064, .040, .070))
            for a in (-.038, 0, .038):
                q = smin(q, s_cap(p, wr + [a * .9, .062, .05], wr + [a * 1.5, .076, .125], .023, .020), .015)
            return smin(q, s_cap(p, wr + [-s * .04, .058, .01], wr + [-s * .095, .072, .035], .023, .019), .015)
        g.add(blob(palm, .0125, 400).color(c).gloss(.35).bone('hand' + n))
    flip(g, 1.50)
    # Шляпа — на ноге, где же ещё.
    x = -g.leg * 1.08
    g.tophat((x, 1.485, .045), r=.080, h=.115, color='#7C3AED', band='#FDE047', tilt=(-8, 10), parent='legL')
    g.save(1.62, topbone='body', hold=(g.leg * 1.08, 1.50, .02), strength=1.)


def flip(g, h):
    """Поворот на 180° вокруг оси Z: персонаж встаёт на руки, стороны R и L меняются местами."""
    sw = lambda n: n[:-1] + {'R': 'L', 'L': 'R'}[n[-1]] if n[-1] in 'RL' and n[:-1] in ('arm', 'hand', 'leg', 'lid', 'pupil', 'ear') else n
    for p in g.m.parts:
        p.v = p.v * np.array([-1, -1, 1], F) + np.array([0, h, 0], F)
        p.n = p.n * np.array([-1, -1, 1], F)
        p.b = sw(p.b)
    g.m.bones = [(sw(b[0]), b[1], b[2] if b[0] == 'root' else (-b[2][0], h - b[2][1], b[2][2])) for b in g.m.bones]


def invisible_millionaire():
    g = Guy('invisible_millionaire', hip=.42, neck=.84, arm=(.215, .765), leg=.095)
    suit, gold = '#1E1B2E', GOLD
    g.torso(suit, w=.190, h=.21, d=.165, y=.61, chest=.180, gloss=.5)
    g.shell('#F8FAFC', .50, .86, out=.012, cut=lambda p: np.where(p[:, 2] > 0, (p[:, 1] - .50) * .30 - np.abs(p[:, 0]), -9), tris=420, gloss=.2)
    for s, _ in SIDES:   # лацканы с золотой каймой
        g.add(tube([g.on(s * (.004 + (y - .50) * .30), y, g.tf, .022) for y in (.51, .58, .66, .74, .82)], [.010, .016, .020, .020, .010], 6).color(gold).gloss(.95).emit(.08).bone('body'))
    for y in (.60, .67):
        g.add(ball(.014, 9, 7).move(*g.on(0, y, g.tf, .028)).color(gold).gloss(.95).noao().bone('body'))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    g.add(blob(lambda p: np.maximum(np.abs(np.hypot(p[:, 0], p[:, 2]) - .115) - .014, np.abs(p[:, 1] - .865) - .040) - .004, .012, 360).color('#F8FAFC').gloss(.2).bone('body'), cyl(.108, .012, .004, 20).move(0, .850, 0).color('#0B0814').gloss(.1).bone('body'))
    g.bow((0, .845, .150), .100, gold)
    g.pants(suit, w=.182, y=.46, top=.50, gloss=.45).legs(suit, .046, pants=suit, hem=.13, foot='shoe', shoe='#0B0814', sole=gold, gloss=.8)
    g.arms(suit, .044, sleeve=suit, cuff='#F8FAFC', skin='#F8FAFC', size=1.08)
    # Головы не видно — только лёгкое мерцание, шляпа, монокль и усы.
    g.hf = lambda p: smin(s_ell(p, (0, 1.10, 0), (.270, .245, .250)), s_ell(p, (0, .975, .05), (.190, .115, .175)), .09)
    g.m.bone('head', 'body', (0, g.neck, 0)) if not any(b[0] == 'head' for b in g.m.bones) else None
    g.add(blob(g.hf, .03, 700).color('#C4B5FD').halo(.10).bone('head'))
    g.tophat((0, 1.300, -.01), r=.190, h=.250, color=suit, band=gold, tilt=(-4, -8), brim=1.55)
    q = g.on(.105, 1.110, out=.012)
    g.add(tube([q + [np.cos(t) * .078, np.sin(t) * .078, 0] for t in a], .013, 7, closed=True).color(gold).gloss(.98).emit(.15).bone('head'), cyl(.070, .008, .003, 22).rot('x', 90).move(*q).color('#BFEFFF').halo(.45).bone('head'))
    g.add(tube(bez(q + [.076, -.02, 0], q + [.12, -.18, -.02], g.on(.10, .72, g.tf, .030), n=9), .005, 5).color(gold).gloss(.95).bone('head'))
    g.mustache(1.000, .26, .034, '#F8FAFC', .07, .02)
    for s, _ in SIDES:   # брови живут своей жизнью
        g.add(tube([g.on(s * (.105 + t * .055), 1.235 + .018 * (1 - t * t), out=.01) for t in (-1, -.4, .3, 1)], [.010, .017, .017, .008], 7).color('#F8FAFC').gloss(.3).noao().bone('head'))
    # Трость с набалдашником-бриллиантом и пачка купюр.
    w = g.palm + np.array([0, -.01, .045], F)
    g.hold(tube([w + [0, -.385, .0], w + [0, .030, 0]], .014, 8).color('#0B0814').gloss(.8), cyl(.020, .030, .006, 12).move(*(w + [0, -.375, 0])).color(gold).gloss(.95), cyl(.024, .040, .008, 12).move(*(w + [0, .040, 0])).color(gold).gloss(.95))
    g.hold(shard(w + [0, .055, 0], w + [0, .150, 0], .046, '#67E8F9', sides=8, tip=.45, emit=.7, top='#FFFFFF'))
    for i in range(3):
        a = 24 + 13 * i
        q = np.array([np.sin(np.radians(a)) * .198, 1.395, np.cos(np.radians(a)) * .198 - .01], F)
        g.add(rbox(.070, .125, .008, .003, 1).rot('z', -12 + 10 * i).rot('y', a).move(*q).color('#4ADE80').gloss(.2).bone('hat'), cyl(.018, .010, .002, 12).rot('x', 90).rot('y', a).move(*(q + [0, .022, 0])).color('#BBF7D0').gloss(.2).noao().bone('hat'))
    g.add(prism(star(5, .040, .5), .016, .005).rot('y', 180).move(*g.on(-.105, .73, g.tf, .026)).color(gold).gloss(.95).emit(.3).noao().bone('body'))
    g.save(1.62, left=True)


def checker(size, r, cell, one, two):
    """Коробка в клетку. У каждой клетки свои вершины одного цвета, поэтому модель остаётся лёгкой."""
    h, V, N, T, C = np.asarray(size, float) / 2, [], [], [], []
    for ax, (u, w) in enumerate(((1, 2), (2, 0), (0, 1))):
        nu, nw = (max(1, round(2 * h[k] / cell)) for k in (u, w))
        for side in (-1, 1):
            for i in range(nu):
                for j in range(nw):
                    p = np.zeros((9, 3))
                    p[:, ax] = side * h[ax]
                    p[:, u] = np.repeat(np.linspace(-h[u] + 2 * h[u] * i / nu, -h[u] + 2 * h[u] * (i + 1) / nu, 3), 3)
                    p[:, w] = np.tile(np.linspace(-h[w] + 2 * h[w] * j / nw, -h[w] + 2 * h[w] * (j + 1) / nw, 3), 3)
                    q = np.clip(p, -h + r, h - r)
                    n = (p - q) / np.linalg.norm(p - q, axis=1, keepdims=True)
                    o = 9 * len(V)
                    V.append(q + n * r)
                    N.append(n)
                    C.append(np.tile(hexc(one if (i + j + (side > 0)) % 2 else two), (9, 1)))
                    T += [(o + k, o + k + 1, o + k + 4) for k in (0, 1, 3, 4)] + [(o + k, o + k + 4, o + k + 3) for k in (0, 1, 3, 4)]
    c = np.vstack(C)
    return fix_winding(Mesh(np.vstack(V), np.vstack(N), T)).color(lambda v, n: c)


def unknown_404():
    from mm.text3d import text
    g = Guy('unknown_404', hip=.20, neck=.60, legs=False, arm=(.360, .72), reach=(.10, .08), fore=.17, body=.30)
    f = lambda p: s_box(p, (0, .78, -.01), (.345, .285, .235), .075)
    # Корпус «без текстуры»: клетка, которую видно, когда игра чего-то не нашла.
    m = checker((.69, .57, .47), .075, .098, '#E11DE8', '#120A1E').move(0, .78, -.01).gloss(.45)
    g.tf = g.hf = f
    g.add(m.bone('body'), rbox(.62, .46, .060, .040, 2, sub=.16).move(0, .80, .215).color('#33264F').gloss(.7).bone('body'))
    # Выпуклый экран.
    scr = lambda p: smax(s_ell(p, (0, .815, .02), (.43, .37, .255)), s_box(np.stack([p[:, 0], p[:, 1], p[:, 2] * 0], 1), (0, .815, 0), (.255, .180, .5), .055), .012)
    g.add(blob(lambda p: np.maximum(scr(p), .19 - p[:, 2]), .0135, 900).color(lambda v, n: mix(hexc('#04202B'), hexc('#0B4A5C'), .5 + .5 * np.sin(v[:, 1] * 330))).gloss(.96).emit(.12).bone('body'))
    z = .278
    for m, _ in text('404', .150, .026, .006, 260)[0]:
        g.add(m.rot('y', 180).move(0, .800, z).color('#67E8F9').emit(1.9).noao().bone('body'))
    pts = [(x, .725 + (.014 if i % 2 else -.012), z - .012) for i, x in enumerate(np.linspace(-.13, .13, 8))]
    g.add(tube(pts, .010, 6).color('#67E8F9').emit(1.7).noao().bone('body'))
    for y, c in ((.690, '#FF4267'), (.905, '#73FF57')):   # полосы помех
        g.add(rbox(.40, .012, .006, .002, 0).move(.03 if y < .8 else -.04, y, z - .012).color(c).emit(1.2).noao().thin().bone('body'))
    for x, c in ((.215, GOLD), (.255, '#FF4267')):
        g.add(cyl(.018, .030, .006, 12).rot('x', 90).move(x, .590, .245).color(c).gloss(.7).bone('body'))
    for k in range(4):
        g.add(rbox(.050, .010, .012, .003, 1).move(-.22 + k * .065, .590, .245).color('#120A1E').gloss(.3).noao().thin().bone('body'))
    # Антенны: одна гнутая. Наклейка со знаком вопроса.
    g.m.bone('antenna', 'body', (0, 1.06, -.04))
    g.add(ball(.062, 14, 10).scale(1, .55, 1).move(0, 1.066, -.04).color('#33264F').gloss(.7).bone('antenna'))
    g.add(tube([(.02, 1.08, -.04), (.20, 1.40, -.06)], .010, 6).color('#C9D3EA').gloss(.9).bone('antenna'), ball(.026, 10, 8).move(.205, 1.41, -.06).color('#22D3EE').emit(1.6).noao().bone('antenna'))
    g.add(tube([(-.02, 1.08, -.04), (-.13, 1.26, -.05), (-.27, 1.25, -.01), (-.24, 1.36, .02)], .010, 6).color('#C9D3EA').gloss(.9).bone('antenna'), ball(.026, 10, 8).move(-.24, 1.37, .02).color('#FF4267').emit(1.6).noao().bone('antenna'))
    q = text('?', .16, .030, .008, 260)[0][0][0]
    g.add(q.rot('y', 90).move(-.350, .72, .04).color('#FDE047').gloss(.5).emit(.3).bone('body'))
    # Шасси с двумя колёсами.
    g.add(rbox(.34, .13, .26, .045, 2).move(0, .445, -.01).color('#33264F').gloss(.6).bone('body'), tube([(0, .44, 0), (0, .23, 0)], .055, 12).color('#C9BEE6').gloss(.85).bone('body'))
    g.m.bone('wheel', 'body', (0, .165, 0))
    g.add(tube([(-.21, .165, 0), (.21, .165, 0)], .030, 10).color('#C9BEE6').gloss(.85).bone('wheel'))
    for x in (-.20, .20):
        g.add(cyl(.165, .100, .035, 26).rot('z', 90).move(x, .165, 0).color('#1E1338').gloss(.4).bone('wheel'), cyl(.090, .108, .012, 20).rot('z', 90).move(x, .165, 0).color('#E11DE8').gloss(.7).bone('wheel'))
        for k in range(8):
            a = 2 * np.pi * k / 8
            g.add(rbox(.085, .032, .036, .008, 1).rot('x', np.degrees(a)).move(x, .165 + np.cos(a) * .160, np.sin(a) * .160).color('#33264F').gloss(.4).bone('wheel'))
    for sd, n in SIDES:   # руки-провода со штепселями
        sh, el = g.sh * [sd, 1, 1], g.el * [sd, 1, 1]
        g.add(ball(.042, 11, 8).move(*sh).color('#33264F').gloss(.6).bone('arm' + n), tube([sh, (sh + el) / 2 + [sd * .015, -.03, 0], el], .021, 8).color('#22D3EE').gloss(.5).bone('arm' + n))
        w = el + [sd * .01, -.10, .05]
        g.add(tube([el, el + [sd * .02, -.05, .01], w], .021, 8).color('#22D3EE').gloss(.5).bone('hand' + n), cyl(.052, .085, .016, 16, r2=.040).rot('x', 155).move(*(w + [0, -.035, .015])).color('#F8FAFC').gloss(.6).bone('hand' + n))
        for x in (-.020, .020):
            g.add(tube([w + [x, -.07, .032], w + [x, -.13, .060]], .0095, 7).color('#C9D3EA').gloss(.95).bone('hand' + n))
    g.palm = g.el + np.array([.01, -.17, .10], F)
    g.save(1.45, topbone='body')


def master_of_shops():
    g = Guy('master_of_shops', hip=.42, neck=.86, arm=(.275, .790), leg=.125, reach=(.055, .16), fore=.20)
    c, d, l, suit = '#8B5CF6', '#5B21B6', '#DDD6FE', '#F8FAFC'
    f = lambda p: smin(smin(s_ell(p, (0, .60, .01), (.265, .225, .235)), s_ell(p, (0, .745, 0), (.235, .12, .185)), .08), s_ell(p, (0, .50, 0), (.225, .15, .195)), .06)
    g.torso(suit, f, tris=900, gloss=.35)
    # Золотой жилет, галстук и пуговицы.
    g.shell('#F59E0B', .46, .80, f=f, out=.008, cut=lambda p: np.where(p[:, 2] > 0, .115 - np.abs(p[:, 0]) - .10 * np.clip(p[:, 1] - .66, 0, 1), -9), tris=420, gloss=.85)
    tie = [g.on(0, y, f, .026) for y in (.80, .73, .65, .56)]
    g.add(tube(tie, [.018, .030, .042, .004], 9).scale(1, 1, .55, at=tuple(tie[1])).color(c).gloss(.5).bone('body'))
    for s, _ in SIDES:
        g.add(tube([g.on(s * (.120 - .10 * max(y - .66, 0)), y, f, .018) for y in (.46, .55, .64, .72, .80)], .013, 6).color(GOLD).gloss(.95).emit(.1).bone('body'))
        g.add(ball(.017, 9, 7).move(*g.on(s * .155, .56, f, .012)).color(GOLD).gloss(.95).noao().bone('body'))
    g.star(-.165, .70, .044, GOLD, f, .5)
    g.skull(grad((.88, d), (1.10, c), (1.42, l)), lambda p: smin(smin(s_ell(p, (0, 1.125, 0), (.330, .280, .300)), s_ell(p, (0, .985, .06), (.265, .140, .235)), .10), s_ell(p, (0, .955, .10), (.170, .085, .165)), .06), 1500, gloss=.42)
    g.pair(bez((.245, 1.26, -.03), (.36, 1.33, -.03), (.42, 1.47, -.01), n=7), [.062, .058, .051, .042, .031, .018, .003], '#FFF3DC', 'head', 10, .8)
    for s, _ in SIDES:
        g.add(tube([(s * .275 + s * np.cos(t) * .012, 1.275 + np.cos(t) * .060, -.03 + np.sin(t) * .062) for t in np.linspace(0, 2 * np.pi, 13)[:-1]], .012, 6, closed=True).color(GOLD).gloss(.95).bone('head'))
    g.eyes(.128, 1.130, .100, iris='#4C1D95', pr=.48, lid=30, skin=c, look=(-.06, 0)).brows(.132, 1.250, .17, .026, -6, suit)
    g.nose(1.055, (.052, .040, .046), '#A78BFA').mustache(1.000, .30, .046, suit, .09, .02)
    g.grin(.930, .24, .070, tongue='#FF6FA8', teeth=((-.050, .040, .030, True), (.000, .040, .032, True), (.050, .040, .030, True)))
    g.add(rbox(.040, .032, .016, .006, 1).move(*g.on(.050, .948, out=.024)).color(GOLD).gloss(.98).emit(.15).bone('head'))
    # Корона в виде магазинного навеса.
    n = 12
    y0, y1, r0, r1 = 1.330, 1.520, .330, .120
    g.m.bone('crown', 'head', (0, 1.36, -.02))

    for i in range(n):
        A, T = np.meshgrid(np.linspace(0, 1, 6), np.linspace(0, 1, 8), indexing='ij')
        ang = 2 * np.pi * (i + A) / n
        drop = .040 * np.sin(np.pi * A)
        for inner in (0, 1):   # наружная сторона и изнанка у края
            y = np.where(T == 0, y0 - .012 - drop, y0 + .03 + (y1 - y0 - .03) * np.clip((T - .143) / .857, 0, 1))
            r = np.interp(y, [y0 - .05, y0 + .03, y0 + .12, y1], [r0 + .020, r0 + .006, r0 * .80, r1]) - inner * .014
            P = np.stack([np.sin(ang) * r, y, np.cos(ang) * r - .02], 2)
            nr = np.stack([np.sin(ang), np.full_like(ang, .45), np.cos(ang)], 2) * (1 - 2 * inner)
            a, b = np.meshgrid(np.arange(5), np.arange(7 if not inner else 2), indexing='ij')
            q = (a * 8 + b).ravel()
            m = fix_winding(Mesh(P.reshape(-1, 3), (nr / np.linalg.norm(nr, axis=2, keepdims=True)).reshape(-1, 3), np.vstack([np.stack([q, q + 8, q + 9], 1), np.stack([q, q + 9, q + 1], 1)])))
            g.add(m.color(c if i % 2 else suit).gloss(.45).bone('crown'))
    g.add(cyl(.130, .040, .012, 26).move(0, y1 + .005, -.02).color(GOLD).gloss(.95).emit(.06).bone('crown'))
    for i in range(6):
        a = 2 * np.pi * i / 6
        g.add(tube([(np.sin(a) * .112, y1 + .01, -.02 + np.cos(a) * .112), (np.sin(a) * .135, y1 + .115, -.02 + np.cos(a) * .135)], [.034, .004], 6).color(GOLD).gloss(.95).emit(.06).bone('crown'), ball(.019, 9, 7).move(np.sin(a) * .137, y1 + .125, -.02 + np.cos(a) * .137).color('#73FF57' if i % 2 else '#FF4267').gloss(.9).emit(.7).noao().bone('crown'))
    st = star(5, .072, .5)
    for q in (prism(st, .034, .012), prism(st, .034, .012).rot('y', 180)):
        g.add(q.move(0, y1 + .165, -.02).color('#FFF3A3').emit(1.1).gloss(.8).noao().bone('crown'))
    # Мантия с белым мехом, трость-ключ.
    g.cape('#6D28D9', GOLD, top=.86, bottom=.10, r0=.24, r1=.50, arc=112, gloss=.4)
    fur = [(np.sin(t) * .245, .855 - .035 * np.cos(t), np.cos(t) * .205 - .01) for t in np.linspace(np.radians(62), np.radians(298), 19)]
    g.add(blob(lambda p: np.min([ln(p - np.array(q, F)) for q in fur], 0) - .060 - .007 * noise(p, 60, 4), .018, 760).color(lambda v, nn: np.where((noise(v, 46, 5) > .44)[:, None], hexc('#33264F'), hexc('#FFFFFF'))).gloss(.1).bone('body'))
    g.pants(suit, w=.228, y=.44, top=.475, gloss=.3).belt(.462, d, GOLD, f=f, out=.004, r=.020)
    g.arms(suit, .054, sleeve=suit, cuff=GOLD, skin=c, size=1.18).legs(suit, .062, pants=suit, hem=.13, foot='shoe', shoe=d, sole=GOLD, size=1.18, gloss=.6)
    w = g.palm + np.array([.0, -.01, .055], F)
    g.hold(tube([w + [0, -.36, 0], w + [0, .46, 0]], .018, 10).color(GOLD).gloss(.96).emit(.06))
    a = np.linspace(0, 2 * np.pi, 21)[:-1]
    for x, y in ((0, .62), (-.075, .52), (.075, .52)):   # головка ключа — трилистник
        g.hold(tube([w + [x + np.cos(t) * .058, y + np.sin(t) * .058, 0] for t in a], .018, 8, closed=True).color(GOLD).gloss(.96).emit(.06))
    g.hold(ball(.036, 12, 9).move(*(w + [0, .555, 0])).color('#A855F7').gloss(.95).emit(.9).noao(), rbox(.085, .030, .026, .008, 1).move(*(w + [.045, -.30, 0])).color(GOLD).gloss(.96), rbox(.065, .030, .026, .008, 1).move(*(w + [.036, -.24, 0])).color(GOLD).gloss(.96))
    g.save(1.80, k=1.10, left=True)
ALL = {f.__name__: f for f in (goblin, mushroom_man, bat, stone_monster, little_alien, sand_monster, electric_slime, night_cat, mech_spider, snowman, vampire, werewolf, alien, ice_monster,
                               fire_monster, space_tourist, magnet_monster, living_fridge, dragon, ancient_dragon, space_pirate, huge_robot, slime_king, witch,
                               electric_titan, diamond_golem, time_lord, intergalactic_emperor, golden_monster, portal_king, lightning_lord, space_whale,
                               planet_eater, infinity_guardian, crystal_titan, dimension_lord, living_black_hole, reality_glitch, giant_register, space_cat,
                               upside_down, invisible_millionaire, unknown_404, master_of_shops)}


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
