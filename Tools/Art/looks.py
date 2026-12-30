"""Наряды Байта: шляпы, короны, очки. Нарисованы в координатах модели byte и крепятся к её кости body.
Запуск: python3 looks.py [имена]"""
from mm.bake import *
from mm.char import *

OUT = {}


def look(fn):
    OUT['byte_' + fn.__name__.strip('_')] = fn
    return fn


# Голова Байта — эллипсоид с центром (0, .335, 0) и полуосями (.232, .205, .205), макушка на y = .54.
def head(p, k=0.):
    return s_ell(p, (0, .335, 0), (.232 + k, .205 + k, .205 + k))


def tilt(parts, x=0, z=0, at=(0, .50, 0)):
    for p in parts:
        if x:
            p.rot('x', x, at)
        if z:
            p.rot('z', z, at)
    return parts


def star2(cx, cy, r, z, t, color, emit=.3):
    return sdf(lambda q: extr(s_poly(q[:, :2] - np.array([cx, cy], F), star(5, r, .52)) - .003, q[:, 2] - z, t, .006), (cx - r - .02, cy - r - .02, z - t), (cx + r + .02, cy + r + .02, z + t), .008, 160).color(color).gloss(.85).emit(emit)


@look
def shades(m):
    for s in (1, -1):
        m.add(sdf(lambda q, s=s: extr(s_poly(q[:, :2], np.array([(s * .012, .045), (s * .125, .050), (s * .130, .005), (s * .100, -.045), (s * .045, -.045), (s * .015, .0)])) - .008, q[:, 2], .020, .008), (-.16, -.07, -.03), (.16, .08, .03), .0085, 330).color(lambda v, n: mix(hexc('#7C3AED'), hexc('#170A33'), smooth(-.05, .05, v[:, 1]))).gloss(1).rot('x', -38).move(0, .492, .165))
        m.add(tube(bez((s * .13, .515, .14), (s * .215, .50, .10), (s * .235, .43, .02), (s * .235, .40, -.03), n=7), .009, 6).color('#170A33').gloss(.9))
    m.add(rbox(.05, .018, .02, .006, 1).rot('x', -38).move(0, .507, .176).color('#FFD447').gloss(.9))


@look
def bow(m):
    f = lambda q: smin(smin(s_ell(q, (.070, 0, 0), (.066, .050, .028)), s_ell(q, (-.070, 0, 0), (.066, .050, .028)), .02), s_ball(q, (0, 0, .006), .030), .012)
    parts = [sdf(f, (-.15, -.07, -.05), (.15, .07, .06), .010, 520).color('#FF7AB6').shade(1.15, .8).gloss(.55), ball(.027, 14, 10).move(0, 0, .018).color('#FFD447').gloss(.8)]
    for s in (1, -1):
        parts.append(tube([(s * .010, -.01, 0), (s * .035, -.055, .004), (s * .055, -.085, -.006)], [.018, .016, .010], 7).color('#F0569B').gloss(.5))
    for p in parts:
        m.add(p.rot('z', -24).rot('x', -18).move(.120, .515, .070))


@look
def cap(m):
    c, d = '#FF4267', '#C91F4A'
    m.add(sdf(lambda q: smax(np.maximum(head(q, .016), -head(q, -.004)), .455 - q[:, 1], .008), (-.27, .44, -.24), (.27, .58, .24), .0125, 620).color(c).shade(1.12, .82).gloss(.4))
    m.add(sdf(lambda q: smax(smax(s_ell(q, (0, .462, .16), (.165, .022, .175)), -(s_ell(q, (0, .452, .16), (.165, .020, .18))), .004), .13 - q[:, 2], .01), (-.19, .42, .11), (.19, .50, .35), .0095, 420).color(d).shade(1.1, .85).gloss(.5))
    m.add(ball(.018, 12, 8).move(0, .558, 0).color(d).gloss(.5), rbox(.09, .055, .012, .012, 2).rot('x', -34).move(0, .505, .168).color('#F8FAFC').gloss(.5), star2(0, 0, .024, 0, .012, '#8B5CF6', .1).rot('x', -34).move(0, .507, .176))


@look
def chef(m):
    m.add(lathe([(0, .50), (.128, .50), (.132, .585), (.120, .590)], 26).color('#F1ECFA').shade(1.03, .9).gloss(.25))
    def f(q):
        d = s_ell(q, (0, .650, 0), (.120, .060, .120))
        for k in range(6):
            a = k * np.pi / 3
            d = smin(d, s_ball(q, (np.cos(a) * .098, .650, np.sin(a) * .098), .066), .024)
        return d
    m.add(sdf(f, (-.19, .55, -.19), (.19, .75, .19), .0125, 900).color('#FFFFFF').shade(1.02, .86).gloss(.2))
    m.add(cyl(.134, .016, .004, 26).move(0, .520, 0).color('#FF9F43').gloss(.4))


@look
def detective(m):
    c, d = '#8A5A2B', '#5B3818'
    m.add(sdf(lambda q: smax(np.hypot(q[:, 0] / 1.06, q[:, 2]) - .240, np.abs(q[:, 1] - .500 - .05 * (np.abs(q[:, 0]) / .25) ** 3 + .02 * (q[:, 2] / .25) ** 2) - .008, .008), (-.29, .44, -.27), (.29, .58, .27), .0115, 700).color(c).shade(1.1, .8).gloss(.25))
    m.add(sdf(lambda q: smax(smax(np.hypot(q[:, 0] / (1.05 - .5 * (q[:, 1] - .5)), q[:, 2] / (1. - .5 * (q[:, 1] - .5))) - .150, np.abs(q[:, 1] - .565) - .075, .03), -(s_ell(q, (0, .660, 0), (.040, .038, .110))), .02), (-.18, .48, -.18), (.18, .66, .18), .0115, 700).color(c).shade(1.12, .85).gloss(.25))
    m.add(lathe([(.150, .508), (.161, .510), (.158, .548), (.147, .550)], 28).color(d).gloss(.4), rbox(.035, .038, .014, .006, 1).move(.09, .53, .128).color('#FFD447').gloss(.8))


@look
def party(m):
    cols = ('#F43F5E', '#FDE047', '#38BDF8', '#F43F5E', '#73FF57', '#FDE047')
    n = len(m.parts)
    for k, c in enumerate(cols):
        y0, y1 = .505 + k * .0385, .505 + (k + 1) * .0385
        r0, r1 = .116 - k * .0182, .116 - (k + 1) * .0182
        m.add(lathe([(r0 - .008, y0), (r0, y0), (r1, y1), (max(r1 - .008, 0), y1)], 28).color(c).shade(1.08, .9).gloss(.5))
    m.add(blob_ball((0, .742, 0), .038, '#38BDF8'))
    t = np.linspace(0, 2 * np.pi, 17)[:-1]
    m.add(tube(np.stack([.116 * np.cos(t), .510 + .004 * np.cos(t * 8), .116 * np.sin(t)], 1), .015, 7, True).color('#F8FAFC').gloss(.3))
    tilt(m.parts[n:], z=-9)


def blob_ball(at, r, color):
    """Пушистый помпон."""
    b = ball(r, 14, 11)
    b.v *= (1 + .10 * np.sin(b.v[:, :1] / r * 9) * np.sin(b.v[:, 1:2] / r * 9 + 1) * np.sin(b.v[:, 2:3] / r * 9 + 2)).astype(F)
    return b.move(*at).color(color).shade(1.1, .82).gloss(.1)


@look
def helmet(m):
    m.add(ball(.305, 30, 20).move(0, .355, 0).color('#A5E3FF').rim(1.1))
    m.add(lathe([(.185, .118), (.215, .108), (.226, .135), (.214, .160), (.190, .156)], 34).color('#E2E8F0').shade(1.08, .85).gloss(.85), lathe([(.219, .128), (.231, .134), (.222, .146)], 34).color('#FF9F43').gloss(.8))
    m.add(cyl(.030, .040, .010, 16).rot('z', 90).move(.300, .36, 0).color('#E2E8F0').gloss(.8), ball(.020, 12, 9).move(.325, .36, 0).color('#FF4267').gloss(.7).emit(.9))


@look
def pirate(m):
    c = '#1C1830'
    shape = np.array([(-.265, .545), (-.215, .490), (.215, .490), (.265, .545), (.215, .630), (.115, .668), (0, .682), (-.115, .668), (-.215, .630)])
    m.add(sdf(lambda q: extr(s_poly(q[:, :2], shape) - .006, q[:, 2] - .165 + .9 * q[:, 0] ** 2, .030, .012), (-.30, .46, .07), (.30, .71, .21), .0115, 700).color(c).shade(1.35, .85).gloss(.35))
    m.add(sdf(lambda q: smax(np.hypot(q[:, 0] / 1.05, q[:, 2]) - .150, np.abs(q[:, 1] - .545) - .055, .035), (-.19, .47, -.19), (.19, .62, .19), .013, 420).color(c).shade(1.2, .85).gloss(.3))
    rim = np.array([(-.262, .548), (-.213, .634), (-.115, .672), (0, .686), (.115, .672), (.213, .634), (.262, .548)], F)
    m.add(tube(np.stack([rim[:, 0], rim[:, 1], .172 - .9 * rim[:, 0] ** 2], 1), .011, 7).color('#FFD447').gloss(.9))
    m.add(sdf(lambda q: smin(s_ell(q, (0, .598, .186), (.050, .045, .024)), s_box(q, (0, .555, .186), (.026, .013, .012), .008), .012), (-.08, .52, .15), (.08, .66, .23), .0075, 300).color('#F8FAFC').gloss(.5).emit(.1))
    for s in (1, -1):
        m.add(ball(.0145, 10, 8).move(s * .020, .596, .207).color(c).gloss(.4))


@look
def wizard(m):
    c = '#4F46E5'
    m.add(sdf(lambda q: smax(np.hypot(q[:, 0], q[:, 2]) - .235, np.abs(q[:, 1] - .500 - .018 * np.sin(np.arctan2(q[:, 0], q[:, 2]) * 3)) - .008, .008), (-.25, .46, -.25), (.25, .54, .25), .0115, 620).color('#4338CA').shade(1.12, .85).gloss(.3))
    def f(q):
        t = np.clip((q[:, 1] - .50) / .36, 0, 1)
        x, z = q[:, 0] - .13 * t ** 2.4, q[:, 2] + .03 * t ** 2
        return smax(np.hypot(x, z) - (.145 * (1 - t) ** .9 + .012), np.maximum(.495 - q[:, 1], q[:, 1] - .86), .012) * .82
    m.add(sdf(f, (-.18, .48, -.18), (.22, .88, .18), .0125, 760).color(c).shade(1.18, .85).gloss(.3))
    m.add(lathe([(.140, .508), (.153, .510), (.142, .545), (.130, .545)], 26).color('#FFD447').gloss(.85))
    for x, y, z, r, a in ((.02, .605, .108, .026, 4), (-.052, .650, .068, .017, -20), (.080, .690, .048, .019, 24)):
        m.add(star2(0, 0, r, 0, .016, '#FDE68A', .6).rot('z', a).rot('x', -14).move(x, y, z))
    m.add(ball(.022, 12, 9).move(.146, .858, -.03).color('#FDE68A').gloss(.8).emit(.8))


@look
def ninja(m):
    m.add(sdf(lambda q: smax(np.maximum(head(q, .013), -head(q, -.004)), np.abs(q[:, 1] - .475 - .10 * q[:, 2]) - .026, .006), (-.26, .40, -.24), (.26, .54, .24), .0115, 620).color('#FF4267').shade(1.1, .85).gloss(.3))
    m.add(rbox(.115, .042, .014, .012, 2).rot('x', -30).move(0, .487, .175).color('#CBD5E1').shade(1.1, .85).gloss(.95), star2(0, 0, .016, 0, .010, '#1E293B', 0).rot('x', -30).move(0, .490, .183))
    for s in (1, -1):
        m.add(tube(bez((s * .015, .455, -.205), (s * .05, .43, -.26), (s * .085, .47, -.30), (s * (.10 if s > 0 else .16), .38 if s > 0 else .43, -.35), n=7), [.020, .021, .022, .022, .021, .018, .010], 6).scale(1, 1, 1).color('#F0325A').gloss(.3))
    m.add(ball(.026, 12, 9).move(0, .455, -.212).color('#C91F4A').gloss(.3))


@look
def earmuffs(m):
    for s in (1, -1):
        m.add(blob_ball((s * .262, .345, 0), .072, '#FFFFFF'))
        m.add(cyl(.045, .020, .008, 18).rot('z', 90).move(s * .322, .345, 0).color('#38BDF8').gloss(.7))
    t = np.radians(np.linspace(14, 166, 17))
    m.add(tube(np.stack([.278 * np.cos(t), .345 + .222 * np.sin(t), np.zeros(17)], 1), .017, 8).color('#38BDF8').shade(1.1, .85).gloss(.7))
    m.add(tube(np.stack([.262 * np.cos(t[3:-3]), .345 + .206 * np.sin(t[3:-3]), np.zeros(11)], 1), .021, 8).color('#E0F2FE').gloss(.1))


@look
def horns(m):
    for s in (1, -1):
        p = bez((s * .105, .475, .02), (s * .215, .535, .02), (s * .235, .60, .0), (s * .185, .695, -.02), n=9)
        m.add(tube(p, [.045, .043, .040, .036, .031, .025, .019, .012, .004], 11).color(lambda v, n: mix(hexc('#FFE8C2'), hexc('#FF7A1A'), smooth(.52, .70, v[:, 1]))).gloss(.75).emit(.12))
        for k, a in ((1, .050), (3, .044)):
            m.add(ball(a, 12, 5).scale(1, .30, 1).rot('z', -s * (38 - k * 12)).move(*p[k]).color('#E8B878').gloss(.6))


@look
def crest(m):
    m.add(sdf(lambda q: smax(np.maximum(head(q, .015), -head(q, -.004)), np.minimum(np.abs(q[:, 1] - .478) - .014, np.maximum(np.abs(q[:, 0]) - .022, .44 - q[:, 1])), .006), (-.26, .43, -.24), (.26, .57, .24), .0115, 700).color('#CBD5E1').shade(1.1, .82).gloss(.98))
    def f(q):
        a = np.arctan2(q[:, 1] - .40, q[:, 2])
        r = np.hypot(q[:, 1] - .40, q[:, 2])
        ridge = .235 + .030 * np.sin(np.clip(a, 0, np.pi)) + .008 * np.abs(np.sin(a * 11))
        return smax(smax(np.abs(q[:, 0]) - .024, r - ridge, .014), smax(.150 - r, .44 - q[:, 1], .01), .01)
    m.add(sdf(f, (-.05, .42, -.29), (.05, .70, .27), .0115, 800).color(lambda v, n: mix(hexc('#0EA5A8'), hexc('#5EEAD4'), smooth(.50, .66, v[:, 1]))).gloss(.35))
    m.add(ball(.017, 12, 8).move(0, .488, .180).color('#25D9DE').gloss(1).emit(.6))


@look
def crown(m):
    m.add(lathe([(.118, .505), (.132, .505), (.140, .548), (.127, .550)], 32).color('#FFD447').shade(1.1, .85).gloss(.98).emit(.05))
    for k in range(7):
        a = 2 * np.pi * k / 7 + np.pi / 2
        o = np.array([np.cos(a), 0, np.sin(a)], F)
        m.add(tube([o * .134 + np.array([0, .535, 0], F), o * .143 + np.array([0, .580, 0], F), o * .152 + np.array([0, .628, 0], F)], [.034, .022, .006], 8).color('#FFD447').shade(1.12, .85).gloss(.98).emit(.05), ball(.0145, 10, 8).move(*(o * .154 + np.array([0, .636, 0], F))).color('#FFF4C2').gloss(1).emit(.2))
        m.add(ball(.0135, 10, 8).move(*(o * .137 + np.array([0, .527, 0], F))).color(('#FF4267', '#38BDF8', '#73FF57')[k % 3]).gloss(1).emit(.35))
    m.add(lathe([(0, .575), (.085, .560), (.120, .520)], 22).color('#7C3AED').shade(1.15, .85).gloss(.3))


@look
def santa(m):
    def f(q):
        t = np.clip((q[:, 1] - .50) / .20, 0, 1.6)
        x = q[:, 0] - .16 * t ** 2
        return smax(np.hypot(x, q[:, 2]) - np.maximum(.150 - .085 * t, .02), np.maximum(.49 - q[:, 1], q[:, 1] - .735), .03) * .8
    m.add(sdf(f, (-.19, .47, -.19), (.36, .77, .19), .013, 700).color('#E11D48').shade(1.15, .82).gloss(.25))
    t = np.linspace(0, 2 * np.pi, 21)[:-1]
    m.add(tube(np.stack([.150 * np.cos(t), .505 + .005 * np.sin(t * 5), .150 * np.sin(t)], 1), .034, 9, True).color('#FFFFFF').shade(1.02, .85).gloss(.1))
    m.add(blob_ball((.250, .690, 0), .044, '#FFFFFF'))


@look
def pumpkin(m):
    def f(q):
        a = np.arctan2(q[:, 2], q[:, 0])
        r = .235 + .012 * np.abs(np.cos(a * 4))
        d = (np.sqrt((q[:, 0] / r) ** 2 + ((q[:, 1] - .445) / .135) ** 2 + (q[:, 2] / (r * .92)) ** 2) - 1) * .13
        zig = .462 + .022 * np.abs(((a / np.pi * 9) % 2) - 1)
        return smax(smax(d, zig - q[:, 1], .004), -head(q, .0), .004)
    m.add(sdf(f, (-.27, .43, -.25), (.27, .60, .25), .0115, 900).color(lambda v, n: mix(hexc('#E8590C'), hexc('#FFA94D'), np.abs(np.cos(np.arctan2(v[:, 2], v[:, 0]) * 4)))).gloss(.5))
    m.add(tube(bez((0, .575, 0), (0, .62, 0), (.02, .65, .01), (.055, .655, .01), n=6), [.026, .021, .018, .017, .017, .015], 8).color('#4D7C0F').shade(1.15, .85).gloss(.3))
    m.add(sdf(lambda q: extr(s_poly(q[:, [0, 2]], np.array([(0, 0), (.05, .035), (.115, .03), (.09, -.01), (.12, -.05), (.05, -.04)])) - .004, q[:, 1] - .59 + .9 * q[:, 0] ** 2, .010, .004), (-.02, .55, -.07), (.14, .61, .06), .0085, 160).color('#65A30D').gloss(.4))


@look
def visor(m):
    m.add(sdf(lambda q: smax(np.maximum(head(q, .022), -head(q, .004)), np.maximum(np.abs(q[:, 1] - .462 - .02 * np.abs(q[:, 0])) - .024, .02 - q[:, 2]), .006), (-.27, .40, .0), (.27, .52, .25), .0095, 620).color('#22D3EE').gloss(1).emit(1.1))
    for s in (1, -1):
        m.add(rbox(.030, .080, .105, .012, 2).move(s * .245, .455, .0).color('#1E293B').shade(1.2, .85).gloss(.8), rbox(.012, .012, .070, .004, 1).move(s * .262, .470, .0).color('#22D3EE').emit(1.4), tube([(s * .245, .49, -.03), (s * .262, .57, -.05), (s * .262, .64, -.055)], [.010, .007, .005], 6).color('#475569').gloss(.8), ball(.010, 9, 7).move(s * .262, .645, -.055).color('#FF4FD8').emit(1.5))


@look
def halo(m):
    t = np.linspace(0, 2 * np.pi, 33)[:-1]
    r = np.stack([.155 * np.cos(t), 0 * t, .155 * np.sin(t)], 1).astype(F) @ rotm('x', 27).T + np.array([0, .715, 0], F)
    m.add(tube(r, .016, 9, True).color('#FFE58A').gloss(.9).emit(1.1).noao(), tube(r, .036, 9, True).color('#FFD447').halo(.40))
    for k, a in enumerate((.5, 2.4, 4.2)):
        m.add(star2(0, 0, .024, 0, .016, '#FFFFFF', 1.0).move(.215 * np.cos(a), .72 + .03 * k, .12 * np.sin(a)))


@look
def aerial(m):
    m.add(sdf(lambda q: smax(s_ell(q, (0, .525, 0), (.075, .048, .075)), .505 - q[:, 1], .006), (-.1, .49, -.1), (.1, .59, .1), .010, 260).color('#6B4A2B').shade(1.15, .85).gloss(.7))
    for s in (1, -1):
        m.add(tube([(s * .020, .555, 0), (s * .110, .69, -.01), (s * .165, .775, -.015)], [.0085, .0070, .0055], 7).color('#D9DEE8').gloss(.95), ball(.017, 12, 9).move(s * .168, .782, -.015).color('#FF9F43').gloss(.7).emit(.6))
    for s in (1, -1):
        m.add(cyl(.026, .018, .006, 16).rot('z', 90).move(s * .283, .335, 0).color('#6B4A2B').gloss(.6), rbox(.010, .034, .008, .003, 1).move(s * .295, .335, 0).color('#F8FAFC').gloss(.6))


@look
def neon(m):
    for s in (1, -1):
        out = np.array([(s * .055, .530, .03), (s * .150, .690, .015), (s * .215, .470, .03)], F)
        m.add(tube(np.concatenate([bez(out[0], out[0] * .4 + out[1] * .6, out[1], out[1], n=6), bez(out[1], out[1], out[1] * .5 + out[2] * .5, out[2], n=7)[1:]]), .013, 8).color('#FF4FD8').gloss(.7).emit(1.6).noao())
        m.add(tube(np.concatenate([bez(out[0], out[0] * .4 + out[1] * .6, out[1], out[1], n=6), bez(out[1], out[1], out[1] * .5 + out[2] * .5, out[2], n=7)[1:]]), .034, 8).color('#FF4FD8').halo(.40))
    t = np.radians(np.linspace(20, 160, 13))
    m.add(tube(np.stack([.250 * np.cos(t), .345 + .216 * np.sin(t), .02 + 0 * t], 1), .013, 7).color('#1E1B3A').gloss(.8))
    t = np.linspace(0, 2 * np.pi, 25)[:-1]
    for s in (1, -1):
        m.add(tube(np.stack([np.full(24, s * .262), .345 + .060 * np.sin(t), .060 * np.cos(t)], 1), .010, 7, True).color('#22D3EE').emit(1.6).noao())


@look
def gear(m):
    a = np.linspace(0, 2 * np.pi, 65)[:-1]
    r = np.where((np.floor(a / (2 * np.pi) * 16).astype(int) % 2) == 0, .098, .074)
    pts = np.stack([r * np.cos(a), r * np.sin(a)], 1)
    m.add(sdf(lambda q: smax(extr(s_poly(q[:, :2], pts) - .003, q[:, 2], .024, .008), .034 - np.hypot(q[:, 0], q[:, 1]), .006), (-.11, -.11, -.03), (.11, .11, .03), .0085, 700).color('#D08C3C').shade(1.15, .85).gloss(.95).rot('z', 8).rot('x', -28).move(-.095, .545, .075))
    m.add(cyl(.024, .040, .008, 16).rot('x', 62).move(-.095, .545, .075).color('#FFD27A').gloss(.95))
    # Труба с паром.
    m.add(cyl(.036, .150, .008, 18).move(.110, .565, -.02).color('#8A4B1F').shade(1.15, .85).gloss(.85), cyl(.047, .030, .010, 18).move(.110, .645, -.02).color('#D08C3C').gloss(.95), cyl(.044, .018, .006, 18).move(.110, .515, -.02).color('#D08C3C').gloss(.95))
    m.add(cyl(.028, .010, .003, 16).move(.110, .656, -.02).color('#FF9F43').emit(.8))
    m.add(sdf(lambda q: smax(np.maximum(head(q, .012), -head(q, -.004)), np.abs(q[:, 1] - .470) - .012, .005), (-.26, .43, -.24), (.26, .51, .24), .0115, 460).color('#6B3A17').gloss(.4))


@look
def ghost(m):
    def f(q):
        a = np.arctan2(q[:, 2], q[:, 0])
        t = np.clip((.30 - q[:, 1]) / .26, 0, 1)
        r = .205 + .045 * t + (.018 * np.cos(a * 8)) * t
        d = np.abs(np.hypot(q[:, 0], q[:, 2] * 1.06) - r) - .010
        low = .045 + .030 * np.cos(a * 8)
        return smax(smax(d, low - q[:, 1], .008), q[:, 1] - .262, .012) * .85
    m.add(sdf(f, (-.30, .0, -.29), (.30, .29, .29), .0125, 1500).color('#FFFFFF').shade(1.02, .86).gloss(.45).emit(.18))
    for x, y, z, r in ((.21, .57, .05, .030), (-.23, .60, -.02, .022), (.02, .74, .0, .018)):
        m.add(ball(r, 12, 9).move(x, y, z).color('#E9E4FF').halo(.7))


@look
def crystals(m):
    for x, y, z, r, h, ax, az, c in ((0, .575, -.02, .046, .135, 0, 0, '#A5F3FC'), (.075, .552, .01, .034, .100, 4, -26, '#67E8F9'), (-.078, .555, .0, .036, .108, -4, 26, '#C4B5FD'), (.03, .545, .075, .026, .075, 34, -8, '#F0ABFC'), (-.035, .545, .070, .024, .066, 30, 14, '#67E8F9'), (.135, .520, -.03, .024, .070, -8, -46, '#C4B5FD'), (-.138, .522, -.02, .024, .070, -8, 46, '#A5F3FC')):
        m.add(lathe([(0, -h * .5), (r, -h * .3), (r, h * .55), (0, h)], 6).color(c).shade(1.25, .8).gloss(1).emit(.45).rot('x', ax).rot('z', az).move(x, y, z))
    t = np.linspace(0, 2 * np.pi, 21)[:-1]
    m.add(tube(np.stack([.165 * np.cos(t), .492 + 0 * t, .150 * np.sin(t)], 1), .012, 7, True).color('#E0F2FE').gloss(1).emit(.2))


@look
def holo(m):
    t = np.linspace(0, 2 * np.pi, 37)[:-1]
    for r, y, slope, c, w in ((.318, .195, 9, '#38BDF8', .0075), (.292, .505, -11, '#F0ABFC', .0065)):
        ring_ = np.stack([r * np.cos(t), 0 * t, r * np.sin(t)], 1).astype(F) @ rotm('z', slope).T + np.array([0, y, 0], F)
        m.add(tube(ring_, w, 7, True).color(c).emit(1.3).noao(), tube(ring_, .022, 7, True).color(c).halo(.35))
        for a in (.3, 2.4, 4.5):
            o = np.array([r * np.cos(a), 0, r * np.sin(a)], F) @ rotm('z', slope).T + np.array([0, y, 0], F)
            m.add(ball(.017, 10, 8).move(*o).color('#FFFFFF').emit(1.1).gloss(.8))


@look
def rainbow(m):
    for k, c in enumerate(('#FF4267', '#FF9F1C', '#FFD447', '#73FF57', '#38BDF8', '#A855F7')):
        a = np.radians(np.linspace(14, 166, 17))
        r = .345 - k * .0190
        m.add(tube(np.stack([r * np.cos(a), .345 + r * np.sin(a) * .98, np.full(17, -.015)], 1), .0172, 7).color(c).gloss(.45).emit(.22))
    for s in (1, -1):
        for x, y, z, r in ((.30, .425, .0, .050), (.262, .405, .03, .042), (.335, .400, .02, .040), (.30, .395, .035, .044)):
            m.add(blob_ball((s * x, y, z), r, '#FFFFFF'))


@look
def tophat(m):
    c = '#16121F'
    m.add(lathe([(0, .500), (.195, .500), (.205, .508), (.195, .518), (.128, .520), (.118, .540), (.130, .720), (.126, .728), (0, .728)], 32).color(c).shade(1.5, .9).gloss(.7))
    m.add(lathe([(.121, .530), (.128, .532), (.131, .572), (.123, .574)], 32).color('#FFD447').gloss(.95).emit(.08), star2(0, 0, .034, 0, .016, '#FFE58A', .3).rot('x', -3).move(0, .556, .133))
    m.parts[-3:] = tilt(m.parts[-3:], z=-8, x=-3)


ALL = OUT


def build(name, out=None):
    m = Model(name)
    OUT[name](m)
    kw = {} if out is None else dict(out=out)
    m.save(ao=.05, ground=False, **kw)


if __name__ == '__main__':
    import sys
    run_all(ALL, build, sys.argv[1:])
