"""Товары второго и следующих миров: 45 штук, каждый со своей формой. Запуск: python3 products.py [имя ...]
Лицом к +Z, стоят на y=0, высота около 25 см. Облегчённая копия shelf_product_* стоит на полке по 15 штук."""
import sys
import mm.geo as geo
from mm.geo import *
from mm.char import patch, snap, disc
from mm.guy import shard, facet, bolt, blob, grad, noise, zigzag
from mm.bake import Model

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'
INDIGO, DARK, PINK = '#2B1B52', '#33264F', '#FF7AB6'
RAINBOW = ('#FB4D6D', '#FF9F43', '#FFE14D', '#4ADE80', '#38BDF8', '#A855F7')
LITE = False
TAU = 2 * np.pi


# ---------------------------------------------------------------- приёмы

def tube(points, r, seg=8, closed=False, caps=True):
    return geo.tube(points, r, seg, closed, caps and (not LITE or float(np.max(np.asarray(r))) > .012))


def ball(r=1, seg=18, rings=12):
    if LITE and r < .0125:   # на полке такие мелочи видны точками
        a = np.arange(5) * TAU / 5
        v = np.vstack([[[0, -r, 0]], np.stack([np.cos(a) * r, a * 0, np.sin(a) * r], 1), [[0, r, 0]]])
        t = [(0, 1 + i, 1 + (i + 1) % 5) for i in range(5)] + [(6, 1 + i, 1 + (i + 1) % 5) for i in range(5)]
        return fix_winding(Mesh(v, v / r, t))
    return geo.ball(r, seg, rings)


def rbox(w, h, d, r=.03, seg=2, sub=None):
    return geo.rbox(w, h, d, r, (0 if min(w, h, d) < .034 else 1) if LITE else seg, sub)


def cyl(r, h, bevel=.02, seg=20, r2=None, bs=2):
    if not LITE:
        return geo.cyl(r, h, bevel, seg, r2, bs)
    r2 = r if r2 is None else r2
    b = min(bevel, h * .5, r2 * .5)
    return lathe([(r, -h / 2), (r2, h / 2 - b), (r2 - b, h / 2), (0, h / 2)], seg)

def shape(f, step=.0075, tris=500, lo=(-.18, -.02, -.18), hi=(.18, .36, .18)):
    """Поверхность в пределах товара: границы уточняются сами."""
    c = .016
    g = np.stack(np.meshgrid(*[np.arange(lo[i], hi[i] + c, c, dtype=F) for i in range(3)], indexing='ij'), -1).reshape(-1, 3)
    q = g[f(g) < c * .9]
    return sdf(f, q.min(0) - c * 1.3, q.max(0) + c * 1.3, step, tris)


def plate(pts, t, bev=.003):
    """Плоская фигура с двух сторон; лицом к +Z и к -Z, центр в нуле."""
    p = np.asarray(pts, F)
    if LITE:
        return prism(p * [-1, 1], t, 0).rot('y', 180)
    return join(prism(p * [-1, 1], t / 2, bev).rot('y', 180).move(0, 0, t / 4), prism(p, t / 2, bev).move(0, 0, -t / 4))


def ring(c, R, r, n=28, axis='y', tilt=(), seg=7):
    """Кольцо радиуса R; tilt — повороты (ось, градусы)."""
    n = max(10, int(n * (.5 if LITE else 1)))
    a = np.arange(n) * TAU / n
    o = {'y': (np.cos(a), a * 0, np.sin(a)), 'z': (np.cos(a), np.sin(a), a * 0), 'x': (a * 0, np.cos(a), np.sin(a))}[axis]
    m = tube(np.stack(o, 1) * R, r, seg, closed=True)
    for ax, d in tilt:
        m.rot(ax, d)
    return m.move(*c)


def face(m, f, y, dx=.030, r=.0115, z=.2, smile=.020, dy=.026, c='#2A1646', blush=None, x0=0.):
    """Милая мордочка: глаза-бусины, улыбка, румянец — прямо по поверхности f."""
    for s in (-1, 1):
        q = snap(f, (x0 + s * dx, y, z))
        m.add(ball(r, 10, 8).scale(.88, 1.15, .5).move(*q).color(c).gloss(.95).noao())
        if not LITE:
            m.add(ball(r * .34, 6, 5).move(*(q + np.array([-r * .32, r * .5, r * .42], F))).color('#FFFFFF').emit(.9).noao())
            if blush:
                w = snap(f, (x0 + s * dx * 1.75, y - dy * .75, z))
                m.add(ball(r * .8, 8, 6).scale(1.1, .7, .35).move(*w).color(blush).noao())
    if smile:
        t = np.linspace(-1, 1, 4 if LITE else 7)
        m.add(tube([snap(f, (x0 + u * smile * .8, y - dy + .007 * u * u, z)) + np.array([0, 0, .001], F) for u in t], r * .22 if not LITE else r * .3, 5).color(c).noao())


def on_can(m, r, pts, y, color, k=1., emit=0., out=.004, gloss=.6, z=1):
    """Наклейка по форме pts на цилиндре радиуса r."""
    p = np.asarray(pts, F) * k + [0, y]
    lo, hi = p.min(0) - .006, p.max(0) + .006
    c = lambda q: np.hypot(q[:, 0], q[:, 2]) - r
    m.add(patch(c, lambda q: s_poly(q[:, :2], p), (lo[0], lo[1], .0), (hi[0], hi[1], r * 1.35), .0052 if LITE else .0040, 320, out, .006).color(color).gloss(gloss).emit(emit).noao())


def can(m, r, h, body, trim='#DDE7F5', gloss=.9):
    b = np.array([(0, .002), (r * .74, 0), (r * .83, .006), (r * .97, .024), (r, .034), (r, h - .030), (r * .94, h - .016), (r * .83, h - .004), (r * .83, h + .002), (r * .74, h + .003), (r * .70, h - .004), (0, h - .004)], F)
    col = body if callable(body) else (lambda v, n: np.tile(hexc(body), (len(v), 1)))
    k = lambda v: np.maximum(1 - smooth(.026, .032, v[:, 1]), smooth(h - .026, h - .018, v[:, 1]))
    m.add(lathe(b, 22).color(lambda v, n: mix(col(v, n), hexc(trim), k(v))).gloss(gloss))


def flame(a, b, r, c0='#FF3D2E', c1='#FFE14D', bend=(0, .03, 0), emit=.9, n=7):
    """Язык пламени от a к b."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    p = bez(a, (a + b) / 2 + np.asarray(bend, F), b, n=n)
    t = np.linspace(0, 1, n)
    return tube(p, r * np.maximum(np.sin(np.pi * np.clip(t * .75 + .25, 0, 1)) ** .8, .04), 8).color(lambda v, nn: mix(hexc(c1), hexc(c0), smooth(0, 1, ln(v - a) / max(ln((b - a)[None])[0], 1e-6)))).emit(emit).gloss(.5).noao()


def glass(prof, power=.16, seg=22, c='#DFF6FF'):
    return lathe(prof, seg).color(c).halo(power)


def bag(m, c0, c1, w=.088, h=.235, d=.050):
    """Пухлый пакет с рифлёными краями."""
    def f(p):
        u, v = np.clip(np.abs(p[:, 0]) / w, 0, 1), np.clip(np.abs(p[:, 1] - h / 2) / (h / 2 - .014), 0, 1)
        t = d * (1 - u ** 4) ** .6 * (1 - v ** 3) ** .55 + .003 + .0012 * np.sin(p[:, 0] * 90 + p[:, 1] * 30) * v
        return smax(smax(np.abs(p[:, 2]) - t, np.abs(p[:, 0]) - w + .004 * np.sin(p[:, 1] * 60), .006), np.abs(p[:, 1] - h / 2) - h / 2 + .012, .006) * .75
    m.add(shape(f, .0080, 900).color(grad((.0, c1), (h * .5, c0), (h, c0))).gloss(.75))
    n = 9 if LITE else 15
    for y, s in ((.007, -1), (h - .007, 1)):
        x = np.linspace(-w, w, n)
        z = np.where(np.arange(n) % 2 == 0, .004, -.004)
        for sg in (1, -1):
            v = np.concatenate([np.stack([x, x * 0 + y - .012, z], 1), np.stack([x, x * 0 + y + .012, z], 1)])
            q = np.arange(n - 1)
            t = np.vstack([np.stack([q, q + 1, q + n + 1], 1), np.stack([q, q + n + 1, q + n], 1)])
            m.add(fix_winding(Mesh(v + [0, 0, sg * .003], np.tile([0, 0, sg], (len(v), 1)), t)).color(c1).gloss(.8))
    return f


def crown_s(at, r, h, n=5, c=GOLD, gem=RED):
    a = np.arange(n * 4) * TAU / (n * 4)
    y = np.where(np.arange(n * 4) % 4 == 0, h, np.where(np.arange(n * 4) % 2 == 0, h * .42, h * .66))
    P = [np.stack([np.cos(a) * rr, yy, np.sin(a) * rr], 1) for rr, yy in ((r, a * 0), (r * 1.10, y), (r * 1.02, y), (r * .92, a * 0))]
    k = n * 4
    v = np.vstack(P)
    t = [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k) for i in range(3) for j in range(k)] + [(i * k + j, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(3) for j in range(k)]
    nn = np.vstack([np.stack([np.cos(a), a * 0, np.sin(a)], 1)] * 2 + [np.stack([-np.cos(a), a * 0, -np.sin(a)], 1)] * 2)
    parts = [fix_winding(Mesh(v, nn, t)).color(c).gloss(.98).emit(.12)]
    if not LITE:
        parts += [ball(.008, 7, 5).move(np.cos(q) * r * 1.09, h, np.sin(q) * r * 1.09).color(gem).gloss(.95) for q in a[::4]]
    return [p.move(*at) for p in parts]


def hexnut(r, h, c='#DCE4F2'):
    p = np.array([(np.cos(a), np.sin(a)) for a in np.arange(6) * TAU / 6], F) * r
    f = lambda q: np.maximum(extr(s_poly(q[:, :2], p), q[:, 2], h, r * .10), r * .50 - np.hypot(q[:, 0], q[:, 1]))
    return sdf(f, (-r * 1.2, -r * 1.2, -h), (r * 1.2, r * 1.2, h), r * .13, 260).color(c).gloss(.96)


# ---------------------------------------------------------------- ночной город

def robo_donuts(m):
    R, r, y = .074, .046, .138
    f = lambda p: s_torus(p, (0, y, 0), R, r, 2)
    m.add(shape(f, .0085, 760).color('#C77B3B').gloss(.3))
    wave = lambda p: .004 + .010 * np.sin(np.arctan2(p[:, 0], p[:, 1] - y) * 9)
    m.add(shape(lambda p: smax(f(p) - .007, wave(p) - p[:, 2], .005), .0070, 820).color(lambda v, n: mix(hexc('#FF7A1A'), hexc('#FFB347'), smooth(-.2, .8, n[:, 1]))).gloss(.96))
    for k in range(7 if LITE else 12):   # подшипники вместо посыпки
        a = k * TAU / (7 if LITE else 12) + .3
        q = snap(f, (np.sin(a) * (R + .010 * (-1) ** k), y + np.cos(a) * (R + .010 * (-1) ** k), .2))
        m.add(ball(.0095, 8, 6).move(*(q + [0, 0, .008])).color('#E6EDF8').gloss(.98).noao())
    m.add(cyl(.036, .040, .008, 18).rot('x', 90).move(0, y, 0).color(DARK).gloss(.7), ball(1, 14, 9).scale(.026, .026, .014).move(0, y, .022).color(TEAL).emit(1.4).gloss(.9).noao())
    m.add(tube([(0, y + .115, 0), (.004, y + .148, 0)], .0055, 6).color('#C9BEE6').gloss(.9), ball(.0125, 9, 7).move(.005, y + .158, 0).color(GREEN).emit(1.3).noao())
    for s in (-1, 1):
        m.add(cyl(.030, .026, .008, 16).rot('x', 90).move(s * .062, .030, .026).color(DARK).gloss(.5), cyl(.013, .030, .004, 10).rot('x', 90).move(s * .062, .030, .027).color('#E6EDF8').gloss(.9))


def quantum_coffee(m):
    m.add(cyl(.050, .165, .008, 22, r2=.068).move(0, .0825, 0).color('#F6EBDD').gloss(.3), cyl(.0585, .075, .004, 22, r2=.0665).move(0, .085, 0).color('#B7791F').gloss(.2))
    m.add(cyl(.074, .016, .006, 22).move(0, .172, 0).color(DARK).gloss(.6), cyl(.064, .020, .008, 22, r2=.058).move(0, .188, 0).color(DARK).gloss(.6))
    on_can(m, .0625, star(4, .020, .36), .085, GOLD, emit=.5)
    for tilt, col, a in (((('z', 24), ('y', 20)), '#38E8F2', .5), ((('z', -34), ('y', -24)), '#F0ABFC', 2.6)):
        m.add(ring((0, .115, 0), .112, .0042, 34, tilt=tilt, seg=5).color(col).emit(1.5).noao())
        e = ball(.0125, 9, 7).move(np.cos(a) * .112, 0, np.sin(a) * .112)
        for ax, d in tilt:
            e.rot(ax, d)
        m.add(e.move(0, .115, 0).color(col).emit(2.0).noao())
    for s, h in ((-1, .058), (1, .076)):
        m.add(tube(bez((s * .018, .196, 0), (s * .050, .205 + h * .4, .006), (s * .000, .205 + h * .7, -.004), (s * .028, .205 + h, 0), n=8), [.005, .009, .011, .011, .010, .008, .005, .001], 6).color('#FDF4E3').emit(.35).noao())


def fog_can(m):
    can(m, .070, .150, grad((.02, '#5B6B8C'), (.13, '#94A3B8')))
    on_can(m, .070, [(np.cos(a) * .040, np.sin(a) * .026) for a in np.linspace(0, TAU, 17)[:-1]], .078, '#E9EEF8')
    m.add(cyl(.052, .005, .002, 18).rot('x', -62).move(0, .185, -.062).color('#C9D3EA').gloss(.95))
    f = lambda p: smin(smin(smin(s_ell(p, (0, .195, 0), (.060, .050, .052)), s_ball(p, (.052, .225, .005), .040), .03), s_ball(p, (-.050, .232, -.004), .042), .03), smin(s_ball(p, (.006, .272, .0), .044), s_cap(p, (.020, .300, 0), (.060, .325, .0), .020, .004), .03), .03)
    m.add(shape(f, .0080, 760).color(lambda v, n: mix(hexc('#A9B7D6'), hexc('#FFFFFF'), smooth(-.6, .7, n[:, 1]))).gloss(.35).emit(.18))
    face(m, f, .238, .026, .0125, blush='#F9A8D4')


def invisible_burger(m):
    # Коробка открыта: внутри точно что-то есть.
    def tray(w, h, d, c):
        f = lambda p: np.maximum(s_box(np.stack([p[:, 0] / (1 + .18 * p[:, 1] / h), p[:, 1], p[:, 2] / (1 + .18 * p[:, 1] / h)], 1), (0, 0, 0), (w, h, d), .016), -s_box(p, (0, .012 + h, 0), (w - .010, h * 2 - .012, d - .010), .012))
        return sdf(f, (-w * 1.3, -h * 1.2, -d * 1.3), (w * 1.3, h * 1.2, d * 1.3), .0070, 460).color(c).gloss(.3)
    m.add(tray(.092, .036, .086, '#7DD3FC').move(0, .037, 0), tray(.092, .034, .086, '#BAE6FD').rot('x', -108).move(0, .125, -.100))
    m.add(cyl(.074, .034, .014, 24).move(0, .068, 0).color('#E9A45B').gloss(.3))
    a = np.linspace(0, TAU, 25 if LITE else 37)[:-1]
    m.add(tube([(np.cos(t) * .074, .098 + .008 * np.sin(t * 9), np.sin(t) * .074) for t in a], .010, 5, closed=True).color('#5BE36B').gloss(.5), cyl(.062, .010, .003, 20).move(0, .098, 0).color('#4ADE80'))
    m.add(rbox(.112, .008, .112, .003, 1).rot('y', 40).move(0, .122, 0).color('#FFC93C').gloss(.6))
    top = [(.082, .150), (.084, .162), (.074, .186), (.052, .205), (.024, .214), (0, .216)]
    m.add(glass(top, .30, 22, '#BAE6FD'), ring((0, .150, 0), .082, .0038, 30, seg=5).color('#E0F7FF').emit(.8).noao())
    for k in range(5 if LITE else 9):
        t = k * 2.4
        q = np.array([np.sin(t) * .013 * (k + 1) ** .75, 0, np.cos(t) * .013 * (k + 1) ** .75], F)
        m.add(ball(1, 7, 5).scale(.0065, .0040, .0045).move(q[0], .2175 - 3.4 * (q[0] ** 2 + q[2] ** 2), q[2]).color('#FFF7D6').emit(.4).noao())


def choco(m, x0, x1, y0, y1, nx, ny, d=.026, c='#5A2D18', top='#8A4B28'):
    """Плитка шоколада из долек."""
    w, h = (x1 - x0) / nx, (y1 - y0) / ny
    m.add(rbox(x1 - x0, y1 - y0, d * .62, .005, 1).move((x0 + x1) / 2, (y0 + y1) / 2, 0).color(c).gloss(.6))
    for i in range(nx):
        for j in range(ny):
            m.add(rbox(w * .86, h * .86, d, .007, 1).move(x0 + w * (i + .5), y0 + h * (j + .5), 0).color(top).gloss(.8))


def electric_chocolate(m):
    choco(m, -.066, .066, .070, .222, 3, 3)
    m.add(rbox(.150, .112, .036, .008, 1).move(0, .056, 0).color(V2).gloss(.85))
    x = np.linspace(-.075, .075, 11)
    m.add(plate(np.concatenate([np.stack([x, np.full(11, .100)], 1), np.stack([x[::-1], .114 + .008 * (np.arange(11) % 2)], 1)]), .040, .002).color('#E9D5FF').gloss(.95))
    m.add(plate(zigzag(.075, .098), .010, .003).move(0, .054, .021).color(GOLD).emit(.8).noao())
    for s in (-1, 1):   # штырьки вилки и дуга между ними
        m.add(tube([(s * .036, .215, 0), (s * .036, .262, 0)], .0075, 7).color('#DCE4F2').gloss(.97))
    m.add(bolt((-.036, .262, 0), (.036, .262, 0), .012, 5, 3, .0042, '#A5F3FC', 2.0), bolt((-.036, .248, 0), (.036, .250, 0), .009, 4, 9, .0034, '#F0ABFC', 2.0))


# ---------------------------------------------------------------- лес

def apple(at, k, c0, c1, emit=.42):
    prof = np.array([(0, .022), (.030, .004), (.056, .006), (.082, .034), (.094, .080), (.088, .124), (.064, .152), (.036, .156), (.014, .140), (0, .134)], F) * k
    return lathe(prof, 20).color(grad((0, c0), (.10 * k, c1), (.16 * k, '#F7FEE7'))).gloss(.96).emit(emit).move(*at)


def glow_apples(m):
    m.add(apple((.018, 0, .016), 1.12, '#4D9E0A', '#A3E635'), apple((-.078, 0, -.052), .74, '#4D9E0A', '#BEF264', .5))
    m.add(tube([(.018, .148, .016), (.024, .180, .016), (.040, .204, .014)], [.0065, .0055, .0075], 6).color('#7C4A21'))
    f = np.array([(0, 0), (.022, .014), (.050, .016), (.072, .002), (.048, -.012), (.020, -.012)], F)
    m.add(plate(f, .007, .002).rot('z', 22).rot('x', -24).move(.034, .186, .020).color('#22C55E').gloss(.5), tube([(-.078, .098, -.052), (-.082, .124, -.052)], .005, 5).color('#7C4A21'))
    body = lambda p: s_ell(p, (.018, .088, .016), (.103, .088, .103))
    face(m, body, .082, .030, .0120, blush='#FB923C', x0=.018)


def magic_cheese(m):
    tri = np.array([(-.118, .066), (.112, .070), (.040, -.092)], F)   # вид сверху: острый угол смотрит вбок
    holes = ((-.070, .105, .066, .026), (.010, .062, .070, .030), (.070, .118, .062, .020), (.045, .150, .030, .024), (-.036, .152, .030, .018), (.086, .050, .010, .022), (-.020, .030, .070, .015))
    base = lambda p: smax(s_poly(np.stack([p[:, 0], p[:, 2]], 1), tri), np.abs(p[:, 1] - .078) - .078, .014)

    def f(p):
        q = base(p)
        for x, y, z, r in holes:
            q = smax(q, r - ln(p - np.array([x, y, z], F)), .004)
        return q
    m.add(shape(f, .0070, 1500).color(lambda v, n: mix(hexc('#F5A80B'), hexc('#FFE15A'), smooth(-.6, .7, n[:, 1] + n[:, 2] * .5))).gloss(.55))
    for i, (x, y, z, r) in enumerate(holes):   # из дырок светится другой сыр
        m.add(ball(r * .80, 10, 8).move(x, y, z - r * .36).color(('#A855F7', '#22D3EE', '#F472B6')[i % 3]).emit(1.1).noao())
    for x, y, r in ((-.070, .196, .017), (.030, .222, .023), (.088, .188, .013)):
        m.add(plate(star(4, r, .34), .006, .002).move(x, y, .02).color('#FFFBEB').emit(1.3).noao())


def magic_mushrooms(m):
    for (x, z, h, k, tilt, col) in ((.014, .012, .118, 1.0, -4, '#F43F5E'), (-.070, -.010, .070, .66, 14, '#FB7185'), (.084, -.026, .084, .58, -16, '#E11D48')):
        st = lambda p: smin(s_cap(p, (0, .024 * k, 0), (0, h, 0), .036 * k, .024 * k), s_ell(p, (0, .026 * k, 0), (.042 * k, .028 * k, .040 * k)), .01)
        parts = [shape(st, .0090, 300).color(grad((0, '#E7D3B5'), (h, '#FFF7E8'))).gloss(.2)]
        prof = np.array([(0, .0), (.050, -.006), (.082, -.004), (.088, .006), (.080, .034), (.058, .062), (.028, .078), (0, .082)], F) * k
        parts.append(lathe(prof, 20).color(lambda v, n, k=k, col=col: mix(hexc('#FDE7F3'), hexc(col), smooth(-.45, .05, n[:, 1]))).gloss(.8).emit(.10).move(0, h, 0))
        cap = lambda p: s_ell(p, (0, h, 0), (.086 * k, .083 * k, .086 * k))
        for a, u in ((.3, .62), (1.5, .8), (-.9, .75), (2.6, .55), (3.9, .8), (5.0, .5)):
            q = snap(cap, np.array([np.sin(a) * u, .75, np.cos(a) * u], F) * .2 + [0, h, 0])
            o = (q - [0, h, 0]) / np.linalg.norm(q - [0, h, 0])
            parts.append(ball(.016 * k, 9, 6).scale(1, .45, 1).rot('x', np.degrees(np.arctan2(o[2], o[1]))).rot('z', -np.degrees(np.arcsin(np.clip(o[0], -1, 1)))).move(*q).color('#FFFFFF').gloss(.5).noao())
        for p in parts:
            m.add(p.rot('z', tilt).move(x, 0, z))
    face(m, lambda p: s_cap(p - np.array([.014, 0, .012], F), (0, .024, 0), (0, .118, 0), .036, .024), .072, .014, .0085, smile=.012, dy=.018, x0=.020)
    if not LITE:   # поют
        m.add(tube([(.088, .205, .03), (.088, .252, .03), (.112, .244, .03)], .0045, 5).color(GOLD).emit(.8).noao(), ball(.012, 8, 6).scale(1.2, .85, .7).move(.079, .205, .03).color(GOLD).emit(.8).noao())


def unicorn_milk(m):
    prof = [(0, .0), (.050, .0), (.062, .006), (.068, .020), (.068, .105), (.060, .135), (.040, .165), (.036, .182), (.041, .186), (.041, .196), (0, .197)]
    m.add(lathe(prof, 22).color(grad((0, '#F3E8FF'), (.12, '#FFFFFF'), (.2, '#FFF1F7'))).gloss(.96).emit(.10))
    for k, c in enumerate(('#FB7185', '#FDE047', '#38BDF8')):
        m.add(cyl(.0700, .0135, .003, 22).move(0, .030 + k * .0135, 0).color(c).gloss(.8))
    a = np.linspace(0, 1, 9 if LITE else 22)   # витой рог-пробка
    m.add(tube([(0, .190 + .098 * t, .006 * t) for t in a], .019 * (1 - a) + .002, 9).color('#FFD447').gloss(.95).emit(.2))
    if not LITE:
        m.add(tube([(np.cos(t * 21) * (.0185 * (1 - t) + .003), .194 + .090 * t, np.sin(t * 21) * (.0185 * (1 - t) + .003) + .006 * t) for t in a], .0032, 5).color('#F59E0B').gloss(.9))
    for s in (-1, 1):
        m.add(ball(1, 10, 7).scale(.012, .028, .008).rot('z', -s * 24).move(s * .045, .196, 0).color('#FFFFFF').gloss(.4), ball(1, 8, 6).scale(.007, .019, .005).rot('z', -s * 24).move(s * .045, .196, .006).color('#F9A8D4'))
    body = lambda p: np.hypot(p[:, 0], p[:, 2]) - .068
    for s in (-1, 1):   # довольно прикрытые глаза
        m.add(tube([snap(body, (s * .026 + u * .012, .104 - .006 * (1 - u * u), .1)) for u in np.linspace(-1, 1, 5)], .0028, 5).color('#4C1D95').noao())
        m.add(ball(.0085, 8, 6).scale(1.1, .7, .35).move(*snap(body, (s * .044, .090, .1))).color('#F9A8D4').noao())
    m.add(tube([snap(body, (u * .011, .086 + .005 * u * u, .1)) for u in np.linspace(-1, 1, 5)], .0024, 5).color('#4C1D95').noao())


def lucky_cookies(m):
    c, d = '#F0B357', '#C97A2B'

    def f(p):
        q = p - np.array([0, .100, 0], F)
        x = np.abs(q[:, 0])
        a = np.stack([x, q[:, 1], q[:, 2]], 1)
        lobe = s_ell(rotm((0, 0, 1), 0, a) if False else np.stack([(a[:, 0] - .052) * .80 + (a[:, 1] + .012) * .60, -(a[:, 0] - .052) * .60 + (a[:, 1] + .012) * .80, a[:, 2]], 1), (0, 0, 0), (.054, .092, .056))
        notch = .040 - np.hypot(np.hypot(q[:, 0], (q[:, 1] + .100)) * .9, q[:, 2] * .4)
        return smax(lobe, notch, .02) + .004 * np.sin(q[:, 0] * 60) * np.sin(q[:, 1] * 50) * .3
    m.add(shape(f, .0075, 900).color(lambda v, n: mix(hexc(d), hexc(c), smooth(-.5, .6, n[:, 1] + n[:, 2] * .4))).gloss(.55))
    m.add(rbox(.150, .038, .004, .0015, 1).rot('z', 12).move(.062, .128, .046).color('#FFFDF5').gloss(.1).noao())
    for k in range(4):   # клевер-четырёхлистник
        t = k * TAU / 4 + .78
        m.add(ball(1, 10, 7).scale(.019, .019, .006).move(.004 + np.cos(t) * .017 + .0, .188 + np.sin(t) * .017, .034).color('#22C55E').gloss(.6).emit(.15).noao())
    m.add(tube([(.004, .186, .032), (.012, .158, .036), (.006, .142, .040)], .0040, 5).color('#15803D'))
    if not LITE:
        for x in (-.028, -.004, .020, .044):
            m.add(rbox(.015, .0055, .002, .0005, 0).rot('z', 12).move(.066 + x, .129 + x * .21, .0495).color('#E11D48').noao())


# ---------------------------------------------------------------- подземелье

def magnet(at, k, c=RED, z=0., t=.024):
    """Подкова-магнит."""
    a = np.linspace(np.pi, 0, 15)
    p = [(-.040, -.044)] + [(np.cos(q) * .040, np.sin(q) * .040) for q in a] + [(.040, -.044)]
    i = [(.018, -.044)] + [(np.cos(q) * .018, np.sin(q) * .018) for q in a[::-1]] + [(-.018, -.044)]
    pts = np.array(p + i, F) * k
    f = lambda q: extr(s_poly(q[:, :2], pts), q[:, 2], t / 2, .004)
    s = .050 * k
    g = sdf(f, (-s, -s, -t), (s, s, t), .0052 * max(k, .8), 520).color(lambda v, n: np.where((v[:, 1] < -.022 * k)[:, None], hexc('#E6EDF8'), hexc(c))).gloss(.9)
    return g.move(*at)


def magnet_flakes(m):
    m.add(rbox(.160, .232, .078, .010, 1).move(0, .117, 0).color(grad((0, '#C81E3A'), (.23, '#F8536B'))).gloss(.45), rbox(.162, .034, .080, .008, 1).move(0, .214, 0).color('#FFE9A8').gloss(.45))
    m.add(cyl(.064, .010, .004, 24).rot('x', 90).move(0, .112, .040).color('#FFF7E0').gloss(.4), magnet((0, .118, .054), 1.05))
    rnd = np.random.default_rng(4)
    for k in range(6 if LITE else 13):   # хлопья прилипли к магниту
        a, r = rnd.uniform(0, TAU), rnd.uniform(.010, .056)
        m.add(ball(1, 9, 6).scale(.0125, .0060, .0100).rot('x', rnd.uniform(20, 120)).rot('z', rnd.uniform(0, 180)).move(np.cos(a) * r, .070 + np.sin(a) * .022, .062 + rnd.uniform(-.006, .012)).color(('#F5B041', '#E0943A', '#FFD27A')[k % 3]).gloss(.5))
    m.add(magnet((.020, .258, .0), .72, '#38BDF8').rot('z', 0))


def mech_nuts(m):
    f = lambda p: smin(s_ell(p, (-.022, .064, 0), (.066, .064, .060)), s_ell(p, (.052, .074, 0), (.052, .052, .050)), .035)
    m.add(shape(f, .0080, 700).color(lambda v, n: mix(hexc('#8A5A06'), hexc('#E8B530'), smooth(-.7, .8, n[:, 1] + n[:, 2] * .3))).gloss(.95))
    m.add(patch(f, lambda p: np.abs(p[:, 1] - .068 - .10 * p[:, 0]) - .0052, (-.12, .02, -.08), (.13, .13, .08), .0065, 520, .001, .006).color('#5B3A05').gloss(.6))
    for x, y in ((-.062, .096), (-.030, .110), (.030, .108), (.072, .104), (-.054, .034), (-.010, .026), (.050, .040)):
        q = snap(f, (x, y, .2))
        m.add(ball(.0085, 8, 6).scale(1, 1, .6).move(*q).color('#FFE59A').gloss(.98).noao())
    m.add(hexnut(.042, .026).rot('x', -78).rot('y', 20).move(-.060, .014, .074), hexnut(.034, .024, '#F5C542').rot('x', -14).rot('y', -26).move(.082, .034, .058))
    g = np.array([(np.cos(a) * r, np.sin(a) * r) for k in range(9) for a, r in (((k - .28) * TAU / 9, .036), ((k - .18) * TAU / 9, .046), ((k + .18) * TAU / 9, .046), ((k + .28) * TAU / 9, .036))], F)
    m.add(plate(g, .014, .003).rot('y', 12).move(-.018, .166, .004).color('#C9D3EA').gloss(.96), cyl(.012, .022, .004, 12).rot('x', 90).rot('y', 12).move(-.018, .166, .004).color('#8A5A06').gloss(.8), tube([(-.018, .120, 0), (-.018, .160, 0)], .007, 6).color('#8A5A06').gloss(.8))


def gem(R, h0, h1, c, n=8, table=.56):
    """Бриллиант: корона h1, павильон h0."""
    a = np.arange(n) * TAU / n
    rg = lambda r, y, o=0.: np.stack([np.cos(a + o) * r, np.full(n, y, F), np.sin(a + o) * r], 1)
    v = np.vstack([[[0, -h0, 0]], rg(R, 0), rg(R * table, h1, np.pi / n), [[0, h1, 0]]])
    t = []
    for i in range(n):
        j = (i + 1) % n
        t += [(0, 1 + i, 1 + j), (1 + i, 1 + j, 1 + n + i), (1 + j, 1 + n + j, 1 + n + i), (1 + n + i, 1 + n + j, 1 + 2 * n)]
    g = facet(fix_winding(Mesh(v, v - [0, h1 * .2, 0], t)).color(c), .20, 5)
    return g.gloss(1).emit(.30).noao()


def diamond_candy(m):
    m.add(cyl(.052, .022, .008, 22).move(0, .011, 0).color(V).gloss(.7), tube([(0, .02, 0), (0, .150, 0)], .0080, 8).color('#FFFFFF').gloss(.6))
    m.add(gem(.092, .098, .046, lambda v, n: mix(hexc('#18B7D8'), hexc('#C9FBFF'), smooth(-.09, .05, v[:, 1]))).rot('x', 10).move(0, .212, 0))
    for s in (-1, 1):
        m.add(ball(1, 12, 8).scale(.027, .015, .009).rot('z', s * 22).move(s * .025, .110, .010).color(PINK).gloss(.7), tube([(0, .108, .010), (s * .018, .078, .012), (s * .024, .058, .010)], [.005, .008, .009], 5).color(PINK).gloss(.7))
    m.add(ball(.010, 8, 6).move(0, .110, .014).color('#EC4899').gloss(.7))
    for x, y, r in ((.084, .272, .017), (-.078, .160, .012)):
        m.add(plate(star(4, r, .30), .005, .002).move(x, y, .045).color('#FFFFFF').emit(1.5).noao())


def rainbow_jelly(m):
    m.add(cyl(.116, .012, .005, 26).move(0, .006, 0).color('#F3E8FF').gloss(.9), ring((0, .012, 0), .114, .0055, 30).color(GOLD).gloss(.95))
    y = np.array([.012, .046, .078, .108, .136, .160, .180], F)
    R = lambda q: np.interp(q, [.012, .05, .10, .14, .165, .180], [.098, .094, .082, .062, .038, .004])
    for k in range(6):
        t = np.linspace(y[k], y[k + 1], 4)
        m.add(lathe([(float(R(q)), float(q)) for q in t], 22).color(RAINBOW[5 - k]).gloss(1).emit(.22))
    body = lambda p: np.hypot(p[:, 0], p[:, 2]) - R(np.clip(p[:, 1], .012, .18))
    face(m, body, .098, .030, .0125, blush='#FFFFFF')
    m.add(ball(.017, 10, 8).move(0, .190, 0).color('#FF3D5E').gloss(.98), tube([(0, .200, 0), (.012, .226, 0)], .003, 5).color('#15803D'))


def golden_pizza(m):
    c = np.array([0, .122, 0], F)
    P = [cyl(.108, .020, .006, 30).rot('x', 90).color('#D98E04').gloss(.9), ring((0, 0, .002), .108, .0175, 30, 'z').color('#F2B01E').gloss(.98).emit(.10),
         cyl(.098, .012, .004, 28).rot('x', 90).move(0, 0, .012).color('#FFE27A').gloss(.9).emit(.12)]
    for k, (x, y) in enumerate(((0, .004), (.052, .042), (-.050, .046), (.056, -.036), (-.042, -.044), (.006, -.070), (.002, .074))[:5 if LITE else 7]):
        P += [cyl(.0215, .010, .004, 16).rot('x', 90).move(x, y, .020).color('#F59E0B').gloss(.98), plate(star(5, .0135, .5), .006, .002).move(x, y, .026).color('#FFF3B0').emit(.5).noao()]
    for x, y, a in ((.026, .020, 30), (-.024, .006, -50), (.028, -.052, 100), (-.076, .000, 10)):
        P.append(ball(1, 8, 6).scale(.013, .0065, .003).rot('z', a).move(x, y, .021).color('#22C55E').gloss(.6))
    for p in P:
        m.add(p.rot('x', -12).move(*c))
    m.add(rbox(.110, .018, .075, .007, 1).move(0, .009, .006).color(V).gloss(.6), tube([(-.040, .015, .035), (-.040, .036, .045)], .006, 6).color(GOLD).gloss(.95), tube([(.040, .015, .035), (.040, .036, .045)], .006, 6).color(GOLD).gloss(.95))


# ---------------------------------------------------------------- лёд

def ice_pizza(m):
    tri = np.array([(0, .268), (-.098, .052), (.098, .052)], F)
    m.add(shape(lambda p: extr(s_poly(p[:, :2], tri) - .006, p[:, 2], .013, .006), .0080, 420).color(grad((.04, '#7CC4F4'), (.27, '#D9FBFF'))).gloss(.96).emit(.12))
    m.add(tube(bez((-.112, .044, 0), (0, .020, .004), (.112, .044, 0), n=9), [.022, .026, .027, .028, .028, .028, .027, .026, .022], 10).color(lambda v, n: mix(hexc('#5AA5E8'), hexc('#CDEBFF'), smooth(-.3, .8, n[:, 1]))).gloss(.6))
    for x, y in ((-.030, .104), (.036, .098), (.002, .168)):
        m.add(cyl(.021, .010, .004, 16).rot('x', 90).move(x, y, .016).color('#4F7DF0').gloss(.9), plate(star(6, .0150, .36), .005, .0015).move(x, y, .023).color('#FFFFFF').emit(.6).noao())
    for k, (x, l) in enumerate(((-.082, .030), (-.052, .042), (-.018, .034), (.018, .046), (.050, .032), (.080, .038))):   # сосульки
        m.add(shard((x, .070, .014), (x + .002, .070 - l - .012, .030), .0085, '#A5F3FC', 5, .75, 1, .25, '#FFFFFF', k))
    for x, y, r in ((.080, .216, .016), (-.076, .196, .012)):
        m.add(plate(star(6, r, .30), .005, .0015).move(x, y, .004).color('#FFFFFF').emit(1.0).noao())


def crystal_water(m):
    prof = [(.0, 0), (.058, 0), (.076, .030), (.076, .110), (.034, .162), (.028, .196), (.034, .200), (.034, .212), (0, .213)]
    m.add(facet(lathe(prof, 9).color(grad((0, '#0EA5C6'), (.10, '#5EEAF7'), (.2, '#E6FDFF'))), .16, 3).gloss(1).emit(.22))
    m.add(shard((0, .205, 0), (0, .290, 0), .024, '#22D3EE', 6, .55, 1, .5, '#FFFFFF', 2))
    m.add(ring((0, .204, 0), .034, .0060, 20).color(GOLD).gloss(.98))
    for x, z, h, a, s in ((-.084, .020, .078, 14, 3), (.086, .012, .060, -18, 4), (.060, .058, .046, -10, 5), (-.050, .062, .038, 8, 6)):
        m.add(shard((x, 0, z), (x + np.sin(np.radians(-a)) * h * .5, h, z), .0165, '#38BDF8', 5, .45, 1, .35, '#E0FBFF', s))
    drop = lambda p: smin(s_ball(p, (0, .074, .072), .018), s_cap(p, (0, .080, .072), (0, .112, .066), .012, .002), .012)
    m.add(shape(drop, .0050, 220).color('#FFFFFF').gloss(1).emit(.5).noao())


def puffs(cs, k=.02):
    def f(p):
        q = None
        for x, y, z, r in cs:
            d = s_ball(p, (x, y, z), r)
            q = d if q is None else smin(q, d, k)
        return q
    return f


def cloud_candy(m):
    n = 9
    for k in range(n):   # полосатый бумажный кулёк
        a0, a1 = k * TAU / n, (k + 1) * TAU / n
        t = np.linspace(a0, a1, 4)
        v = np.vstack([np.stack([np.cos(t) * .012, t * 0, np.sin(t) * .012], 1), np.stack([np.cos(t) * .044, t * 0 + .128, np.sin(t) * .044], 1)])
        nn = np.tile(np.stack([np.cos(t), t * 0 - .25, np.sin(t)], 1), (2, 1))
        q = np.arange(3)
        m.add(fix_winding(Mesh(v, nn, np.vstack([np.stack([q, q + 1, q + 5], 1), np.stack([q, q + 5, q + 4], 1)]))).color('#FFFFFF' if k % 2 else PINK).gloss(.4))
    f = puffs(((0, .172, 0, .062), (.056, .180, .006, .046), (-.056, .178, .004, .048), (.026, .228, -.004, .050), (-.030, .226, .002, .048), (0, .176, .040, .044), (.004, .266, 0, .032), (.0, .180, -.046, .042)), .022)
    m.add(shape(f, .0085, 1050).color(lambda v, n: mix(hexc('#F39AD0'), hexc('#FFF3FB'), smooth(-.7, .6, n[:, 1]))).gloss(.2).emit(.12))
    face(m, f, .198, .027, .0125, blush='#FB7185')
    if not LITE:
        for x, y in ((-.070, .112), (.066, .104), (.090, .130)):
            m.add(ball(.0070, 7, 6).scale(.8, 1.5, .8).move(x, y, .012).color('#7DD3FC').gloss(1).emit(.4).noao())


def frozen_lightning(m):
    z = zigzag(.215, .226) + [0, .172]
    f = lambda p: extr(s_poly(p[:, :2], z) - .010, p[:, 2], .020, .010)
    m.add(shape(f, .0075, 760).color(grad((.06, '#2F7BF0'), (.15, '#8FD3FF'), (.28, '#F2FCFF'))).gloss(1).emit(.30))
    m.add(plate(zigzag(.110, .160) + [0, .172], .050, .004).color('#FFF27A').emit(1.1).noao())
    m.add(rbox(.030, .092, .012, .006, 1).move(-.012, .046, 0).color('#E3B27A').gloss(.2))
    for x, y, zc, h, r, s in ((.050, .196, .018, .050, .010, 1), (-.056, .176, .016, .044, .009, 2), (.020, .256, .014, .040, .009, 3), (-.030, .092, .016, .036, .008, 4)):
        m.add(shard((x, y, zc - .01), (x * 1.4, y + h * .7, zc + h * .35), r, '#C9F4FF', 5, .6, 1, .5, '#FFFFFF', s))
    m.add(shape(puffs(((-.012, .012, .0, .034), (.028, .008, .012, .026), (-.048, .008, .010, .026), (.006, .006, .034, .024)), .016), .0095, 260, lo=(-.12, -.001, -.1)).color('#F2FAFF').gloss(.3))


def nano_cookies(m):
    m.add(rbox(.150, .205, .070, .012, 1).move(-.006, .1025, -.024).color(grad((0, '#0E9F74'), (.2, '#4FE3B0'))).gloss(.5), rbox(.152, .026, .072, .008, 1).move(-.006, .188, -.024).color('#FFFFFF').gloss(.5))
    c = np.array([.018, .118, .052], F)
    m.add(ring(c, .062, .0095, 28, 'z').color(GOLD).gloss(.98), tube([c + [.046, -.046, 0], c + [.092, -.096, .004]], [.0095, .0125], 8).color(DARK).gloss(.6))
    m.add(cyl(.055, .006, .002, 24).rot('x', 90).move(*(c + [0, 0, -.006])).color('#D9FBFF').gloss(1).emit(.35))
    ck = lambda p: s_cyl(np.stack([p[:, 0] - c[0], p[:, 2] - c[2] - .004, p[:, 1] - c[1]], 1), (0, 0, 0), .042, .010, .007)
    m.add(sdf(ck, c - [.05, .05, .02], c + [.05, .05, .03], .0065, 380).color(lambda v, n: mix(hexc('#C97A2B'), hexc('#FFD08A'), smooth(-.2, .9, n[:, 2]))).gloss(.3))
    for x, y in ((-.018, .016), (.016, .020), (.004, -.006), (-.020, -.018), (.022, -.016), (.0, .030)):
        m.add(ball(.0072, 7, 5).scale(1, 1, .6).move(*(c + [x, y, .0145])).color('#4A2416').gloss(.6).noao())
    for k in range(4 if LITE else 9):
        a = k * 2.4
        m.add(ball(.0042, 6, 4).move(-.060 + .011 * (k % 4), .046 + .012 * (k // 4), .013).color('#FFD08A').noao())


# ---------------------------------------------------------------- вулкан

def fire_candy(m):
    c = np.array([0, .098, 0], F)
    b = ball(.074, 24, 18)
    a = np.arctan2(b.v[:, 0], b.v[:, 1]) + np.hypot(b.v[:, 0], b.v[:, 1]) * 16
    b.c = mix(hexc('#E11D2E'), hexc('#FFB020'), smooth(-.25, .25, np.sin(a * 3)))
    m.add(b.gloss(1).emit(.30).move(*c))
    for s in (-1, 1):   # вместо фантика — пламя
        o = c + np.array([s * .064, .004, 0], F)
        for e, r in (((s * .080, .112, .0), .028), ((s * .092, .040, .014), .024), ((s * .070, -.038, .010), .021)):
            m.add(flame(o, o + e, r, bend=(s * .034, .0, 0)))
        m.add(ball(.022, 9, 7).move(*o).color('#FFE14D').emit(.9).noao())
    m.add(flame(c + [0, .058, 0], c + [.016, .166, 0], .030, bend=(-.026, .010, 0)), flame(c + [.026, .052, 0], c + [.058, .124, 0], .019, bend=(.022, 0, 0)))
    m.add(ring((0, .014, 0), .040, .012, 18).color('#3B2A2A').gloss(.3))


def dragon_chips(m):
    f = bag(m, '#EF3340', '#8E1022')
    for s in (-1, 1):
        q = snap(f, (s * .034, .150, .2))
        m.add(ball(1, 12, 9).scale(.021, .023, .008).move(*q).color('#FFE14D').gloss(.9).emit(.5).noao(), ball(1, 9, 7).scale(.0055, .0185, .004).move(*(q + [0, 0, .0075])).color('#1B0F14').noao())
        b = snap(f, (s * .034, .176, .2))
        m.add(tube([b + [-s * .022, -.004, .004], b + [s * .022, .010, .000]], [.0055, .0080], 6).color('#7A0C1C').noao())
        m.add(tube(bez((s * .052, .218, 0), (s * .090, .250, .004), (s * .074, .300, .010), n=7), [.017, .0165, .015, .012, .009, .005, .001], 8).color(lambda v, n: mix(hexc('#C98A1B'), hexc('#FFF0B8'), smooth(.22, .30, v[:, 1]))).gloss(.7))
    mouth = [(-.050, .108), (-.034, .090), (0, .082), (.034, .090), (.050, .108), (0, .098)]
    m.add(patch(f, lambda p: s_poly(p[:, :2], np.array(mouth, F)), (-.056, .076, 0), (.056, .114, .09), .0050, 260, .002, .006).color('#3B0710').noao())
    for x, y in ((-.030, .100), (-.011, .0965), (.011, .0965), (.030, .100)):
        q = snap(f, (x, y - .002, .2))
        m.add(tube([q + [0, .004, .002], q + [0, -.010, .005]], [.0060, .001], 5).color('#FFFFFF').gloss(.8).noao())
    q = snap(f, (0, .040, .2))
    m.add(plate(np.array([(0, .024), (-.026, -.018), (.026, -.018)], F), .012, .004).move(*(q + [0, 0, .002])).color('#FFC93C').gloss(.4).noao())
    for x, z, a in ((-.024, .0, 14), (.012, .006, -10)):
        m.add(plate(np.array([(0, .040), (-.036, -.030), (.036, -.030)], F), .010, .004).rot('z', a).move(x, .240, z).color('#FFC93C').gloss(.4))


def volcano_soup(m):
    prof = [(0, 0), (.112, 0), (.118, .010), (.098, .048), (.074, .098), (.060, .140), (.062, .150), (.054, .152), (.046, .138), (0, .136)]
    b = lathe(prof, 15)
    k = 1 + .07 * noise(b.v, 46, 3)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    m.add(facet(b.color(grad((0, '#4A3340'), (.10, '#7A4A48'), (.15, '#9A5A48'))), .14, 2).gloss(.25))
    m.add(cyl(.052, .012, .005, 20).move(0, .142, 0).color('#FFB020').emit(1.1).noao())
    side = lambda p: np.hypot(p[:, 0], p[:, 2]) - np.interp(p[:, 1], [0, .048, .098, .140, .16], [.118, .099, .075, .062, .060]) - .003
    for a, l, r in ((.2, .078, .013), (-.7, .050, .010), (1.05, .046, .010), (2.5, .070, .012), (4.0, .056, .011)):
        ps = [snap(side, (np.sin(a + .16 * np.sin(t * 5)) * .1, .152 - l * t, np.cos(a + .16 * np.sin(t * 5)) * .1)) for t in np.linspace(0, 1, 6)]
        m.add(tube(ps, r * np.array([.75, .8, .85, .95, 1.05, 1.15]), 7).color(lambda v, n: mix(hexc('#FF3D1A'), hexc('#FFD23F'), smooth(.07, .15, v[:, 1]))).emit(.95).noao())
    m.add(flame((0, .140, 0), (-.012, .246, 0), .030, bend=(.024, 0, 0), emit=1.0), flame((.020, .140, .006), (.046, .206, .0), .018, emit=1.0), flame((-.022, .140, .004), (-.050, .196, .0), .016, emit=1.0))
    m.add(tube(bez((.030, .150, .010), (.070, .200, .012), (.128, .250, .010), n=6), [.0075, .0065, .0065, .007, .008, .0095], 7).color('#DCE4F2').gloss(.97))
    for x, y, r in ((-.076, .232, .010), (.004, .276, .008), (.074, .270, .0)):
        if r:
            m.add(ball(r, 7, 6).move(x, y, .01).color('#FF8A1F').emit(1.2).noao())


def plasma_tea(m):
    cup = [(0, .020), (.034, .018), (.040, .024), (.066, .060), (.078, .104), (.082, .108), (.078, .112), (.072, .104), (.060, .074), (0, .070)]
    m.add(cyl(.100, .012, .005, 26).move(0, .012, 0).color('#F3E8FF').gloss(.9), ring((0, .018, 0), .098, .005, 28).color('#E879F9').gloss(.9))
    m.add(lathe(cup, 24).color(grad((.02, '#C084FC'), (.06, '#F5E6FF'), (.11, '#FFFFFF'))).gloss(.96), tube(bez((.072, .092, 0), (.126, .098, 0), (.120, .044, 0), (.058, .050, 0), n=9), .0075, 7).color('#E9D5FF').gloss(.95))
    m.add(cyl(.070, .008, .003, 22).move(0, .098, 0).color('#F5A8FF').emit(.9).noao())
    c = np.array([0, .178, 0], F)
    m.add(ball(.046, 18, 13).move(*c).color(lambda v, n: mix(hexc('#C026D3'), hexc('#FFE3FF'), smooth(-.2, 1., n[:, 1] * .6 + n[:, 2] * .5))).emit(.85).gloss(.9).noao())
    m.add(ball(.062, 18, 13).move(*c).color('#F0ABFC').halo(.30))
    for i, e in enumerate(((.078, .036, .010), (-.080, .030, .012), (.052, -.062, .040), (-.050, -.062, .042), (.020, .084, .006), (-.034, .070, .02))[:4 if LITE else 6]):
        e = np.array(e, F)
        m.add(bolt(c + e / np.linalg.norm(e) * .042, c + e, .009, 4, i + 2, .0036, '#FDF4FF', 2.2))
    m.add(tube(bez((-.066, .108, .040), (-.080, .100, .058), (-.076, .060, .066), n=5), .0022, 4).color('#FFFFFF'), rbox(.030, .034, .005, .003, 1).rot('y', -40).move(-.076, .046, .068).color('#E879F9').gloss(.5))


def energy_cubes(m):
    for x, y, z, a, k in ((-.056, .047, .012, 8, 1.), (.052, .045, -.012, -14, .95), (.002, .136, .002, 24, .92)):
        s = .092 * k
        P = [rbox(s * .90, s * .90, s * .90, .014, 2).color(lambda v, n: mix(hexc('#FFA800'), hexc('#FFE93B'), smooth(-.5, .8, n[:, 1] + n[:, 2] * .4))).gloss(1).emit(.55)]
        h = s * .48
        e = .0055 * k
        for u in (-1, 1):
            for w in (-1, 1):
                P += [tube([(-h, u * h, w * h), (h, u * h, w * h)], e, 5, caps=False), tube([(u * h, -h, w * h), (u * h, h, w * h)], e, 5, caps=False), tube([(u * h, w * h, -h), (u * h, w * h, h)], e, 5, caps=False)]
                for q in () if LITE else (-1, 1):
                    P.append(ball(.0095 * k, 7, 5).move(u * h, w * h, q * h))
        for p in P[1:]:
            p.color(DARK).gloss(.8)
        P.append(plate(zigzag(.048 * k, .062 * k), .006, .002).move(0, 0, s * .455).color('#7C2D12').gloss(.4).noao())
        for p in P:
            m.add(p.rot('y', a).move(x, y, z))


# ---------------------------------------------------------------- океан

def galaxy_lemonade(m):
    R = lambda y: np.interp(y, [0, .19], [.046, .070])
    m.add(lathe([(0, .008), (R(.01) - .004, .008), (R(.08) - .003, .080), (R(.16) - .003, .165), (0, .166)], 22).color(lambda v, n: np.clip(mix(mix(hexc('#2A1A86'), hexc('#7C5CF6'), smooth(.02, .09, v[:, 1] + .012 * np.sin(np.arctan2(v[:, 0], v[:, 2]) * 2))), hexc('#FF8AD8'), smooth(.08, .165, v[:, 1] + .014 * np.sin(np.arctan2(v[:, 0], v[:, 2]) * 2 + 1))), 0, 1)).gloss(.95).emit(.35))
    m.add(cyl(.050, .012, .005, 22).move(0, .006, 0).color('#C7D2FE').gloss(.98), glass([(.049, .010), (R(.1) + .003, .10), (R(.19) + .003, .196)], .20), ring((0, .196, 0), .073, .0042, 28).color('#EEF2FF').gloss(1).emit(.2))
    c = lambda p: np.hypot(p[:, 0], p[:, 2]) - R(p[:, 1])
    rnd = np.random.default_rng(6)
    for k in range(6 if LITE else 14):
        q = snap(c, (rnd.uniform(-.05, .05), rnd.uniform(.03, .155), .09))
        r = rnd.uniform(.0045, .0095)
        m.add((plate(star(4, r, .34), .004, .001) if k % 3 == 0 else ball(r * .45, 6, 5)).move(*(q + [0, 0, .001])).color('#FFFFFF' if k % 2 else '#FDE68A').emit(1.4).noao())
    m.add(tube([(-.020, .120, .0), (-.050, .268, -.004), (-.082, .282, .0)], .0072, 7).color('#FF7AB6').gloss(.6))
    L = [cyl(.040, .010, .003, 24).rot('x', 90).color('#FFD21F').gloss(.7), cyl(.034, .0125, .002, 22).rot('x', 90).color('#FFF8C9').gloss(.7)]
    for k in range(7):
        a = k * TAU / 7
        L.append(plate(np.array([(np.cos(a + d) * r, np.sin(a + d) * r) for d, r in ((0, .006), (-.36, .029), (0, .0315), (.36, .029))], F), .015, .001).color('#FFE24A').gloss(.9))
    for p in L:
        m.add(p.rot('y', -18).move(.066, .200, .008))


def rainbow_water(m):
    y = np.linspace(.004, .150, 7)
    R = lambda q: np.interp(q, [0, .004, .03, .07, .11, .14, .165, .19], [.05, .052, .078, .088, .072, .044, .026, .025])
    for k in range(6):
        t = np.linspace(y[k], y[k + 1], 4)
        m.add(lathe(([(0, float(t[0]))] if k == 0 else []) + [(float(R(q)), float(q)) for q in t], 22).color(RAINBOW[5 - k]).gloss(1).emit(.25))
    m.add(lathe([(R(.150), .150), (R(.17), .170), (.026, .186), (.032, .190), (.032, .200), (0, .201)], 20).color('#E6F7FF').gloss(1).emit(.12))
    f = puffs(((0, .222, 0, .030), (.032, .216, 0, .022), (-.032, .216, .002, .023), (.012, .240, -.002, .024), (-.014, .238, .004, .022)), .012)
    m.add(shape(f, .0070, 460).color(lambda v, n: mix(hexc('#B9D9F5'), hexc('#FFFFFF'), smooth(-.6, .4, n[:, 1]))).gloss(.2).emit(.12))
    m.add(tube(bez((-.052, .108, .046), (-.074, .072, .044), (-.052, .034, .052), n=5), [.002, .0055, .006, .0055, .002], 5).color('#FFFFFF').emit(.7).noao())
    m.add(tube([(.030, .186, .014), (.052, .166, .030), (.060, .142, .052)], .0022, 4).color('#FFFFFF'), plate(star(5, .021, .5), .007, .002).rot('y', 40).move(.062, .128, .056).color(GOLD).gloss(.95).emit(.3).noao())


def glow_bananas(m):
    top = np.array([.010, .238, -.020], F)
    for (x, z, b) in ((.092, .012, -.03), (-.004, .072, -.02), (-.088, .010, .03)):
        p = bez(top, top + [x * .9, -.030, z * 1.2], (x * 1.15, .080, z * 1.1), (x * .55 + b * .2, .010, z * .55), n=8 if LITE else 12)
        t = np.linspace(0, 1, len(p))
        r = np.interp(t, [0, .10, .25, .5, .8, .94, 1], [.010, .014, .027, .032, .026, .013, .007])
        m.add(tube(p, r, 9).color(lambda v, n: mix(hexc('#F0A800'), hexc('#FFF04A'), smooth(-.7, .7, n[:, 1] * .5 + n[:, 2] * .7))).gloss(.75).emit(.55), ball(.0085, 8, 6).move(*p[-1]).color('#6B4A12'))
    m.add(tube([top + [0, -.008, 0], top + [.002, .022, -.004]], [.017, .0125], 8).color('#7A5A14').gloss(.3))
    for x, y, r in ((.104, .200, .014), (-.100, .172, .011), (.040, .262, .010)):
        m.add(plate(star(4, r, .32), .005, .0015).move(x, y, .03).color('#FFFFFF').emit(1.5).noao())


def space_noodles(m):
    def bx(p):
        k = 1 + (p[:, 1] - .07) * 2.0
        return s_box(np.stack([p[:, 0] / k, p[:, 1], p[:, 2] / k], 1), (0, .072, 0), (.066, .072, .056), .010) * .8
    m.add(shape(lambda p: smax(bx(p), p[:, 1] - .138, .004), .0085, 420).color(grad((0, '#6D28D9'), (.14, '#C084FC'))).gloss(.5))
    m.add(plate(star(5, .031, .5), .010, .003).rot('x', -8).move(0, .076, .058).color(GOLD).gloss(.8).emit(.35).noao())
    for s in (-1, 1):   # отогнутые клапаны
        m.add(plate(np.array([(-.066, 0), (.066, 0), (.046, .036), (-.046, .036)], F), .005, .001).rot('x', s * 52).move(0, .138, s * .064).color('#E9D5FF').gloss(.4))
    rnd = np.random.default_rng(12)
    for k in range(6 if LITE else 11):
        a, b = rnd.uniform(0, TAU), rnd.uniform(.02, .05)
        p0 = np.array([np.cos(a) * b, .134, np.sin(a) * b * .8], F)
        h = .030 + .045 * rnd.random()
        m.add(tube(bez(p0, p0 + [np.cos(a) * .02, h * 1.6, .01], p0 + [-np.cos(a) * .07, h * 1.5, .01], p0 + [-np.cos(a) * b * 2, .0, -np.sin(a) * b], n=8), .0068, 5).color('#FFD98A' if k % 2 else '#FFE9B8').gloss(.8))
    p = bez((.018, .140, .01), (.110, .190, .03), (-.050, .240, .02), (.052, .286, .01), n=9 if LITE else 14)   # лапша до Луны
    m.add(tube(p, .0066, 6).color('#FFE9B8').gloss(.8), ball(.021, 12, 9).move(.060, .292, .008).color('#F1F5F9').gloss(.3).emit(.25))
    for s in (0, 1):
        m.add(tube([(-.020 + s * .018, .120, -.012), (-.094 + s * .022, .272, -.030)], [.0040, .0062], 6).color(RED).gloss(.7))


def star_pasta(m):
    bowl = [(0, .0), (.046, .0), (.052, .008), (.088, .042), (.108, .086), (.112, .090), (.108, .096), (.098, .086), (0, .070)]
    m.add(lathe(bowl, 26).color(grad((0, '#5B34C9'), (.09, '#A78BFA'))).gloss(.92), ring((0, .092, 0), .109, .0048, 30).color(GOLD).gloss(.95))
    m.add(ball(1, 20, 10).scale(.098, .036, .098).move(0, .078, 0).color('#F2562B').gloss(.9))
    rnd = np.random.default_rng(3)
    for k in range(8 if LITE else 15):
        a, r = k * 2.39996, .082 * np.sqrt((k + .5) / (8 if LITE else 15))
        q = np.array([np.sin(a) * r, .112 - 2.6 * r * r + .004 * (k % 3), np.cos(a) * r], F)
        m.add(plate(star(5, .030, .55), .013, .004).rot('x', -62 + rnd.uniform(-24, 24)).rot('y', rnd.uniform(-180, 180)).move(*q).color(('#FFD98A', '#FFC24D', '#FFE9B8')[k % 3]).gloss(.6))
    for x, z in ((.030, .040), (-.046, .020), (.010, -.040)):
        m.add(ball(1, 7, 5).scale(.012, .004, .007).move(x, .124, z).color('#22C55E'))
    m.add(tube(bez((-.040, .112, -.020), (-.080, .180, -.030), (-.120, .232, -.034), n=5), [.0055, .005, .0055, .0065, .0080], 7).color('#DCE4F2').gloss(.97))
    m.add(plate(star(5, .038, .55), .015, .005).rot('y', 14).move(.022, .168, .0).color('#FFD98A').gloss(.6).emit(.10), tube([(.018, .112, 0), (.020, .150, 0)], .003, 4).color('#F2562B'))


# ---------------------------------------------------------------- станция

def martian_potato(m):
    f = lambda p: smin(smin(s_ell(p, (-.018, .078, 0), (.080, .076, .066)), s_ell(p, (.048, .100, .004), (.058, .064, .056)), .05), s_ball(p, (-.066, .040, .018), .034), .035) + .0022 * np.sin(p[:, 0] * 70 + 2 * np.sin(p[:, 1] * 60)) * np.sin(p[:, 2] * 65)
    m.add(shape(f, .0085, 900).color(lambda v, n: np.clip(mix(hexc('#B4441C'), hexc('#FFA05C'), smooth(-.7, .8, n[:, 1] + n[:, 2] * .3)) * (1 + .10 * noise(v, 70, 4))[:, None], 0, 1)).gloss(.35))
    for x, y, r in ((-.034, .100, .0200), (.024, .118, .0230), (.066, .088, .0150)):   # глазки у этой картошки настоящие
        q = snap(f, (x, y, .2))
        m.add(ball(r, 13, 10).move(*(q + [0, 0, -r * .15])).color('#FFFFFF').gloss(1).noao(), ball(r * .56, 10, 8).move(*(q + [-r * .10, -r * .05, r * .50])).color('#166534').gloss(1).noao(), ball(r * .32, 8, 6).move(*(q + [-r * .12, -r * .06, r * .84])).color('#0B1F12').gloss(1).noao())
        if not LITE:
            m.add(ball(r * .16, 6, 5).move(*(q + [-r * .32, r * .22, r * .98])).color('#FFFFFF').emit(1).noao())
    m.add(tube([snap(f, (x + .010, .066 + 9 * x * x, .2)) for x in np.linspace(-.028, .028, 6)], .0032, 5).color('#5A1B0C').noao())
    for x, e, c in ((-.010, (-.034, .222, .0), GREEN), (.050, (.082, .232, .004), '#67E8F9')):
        b = snap(f, (x, .30, 0))
        m.add(tube(bez(b, b + [0, .040, 0], e, n=5), [.0060, .0050, .0044, .004, .004], 6).color('#65A30D').gloss(.5), ball(.0135, 10, 8).move(*e).color(c).emit(1.1).noao())
    for k in range(5):
        a = k * 1.3
        m.add(facet(ball(.013, 6, 4)).scale(1, .7, 1).move(np.cos(a) * .088, .006, np.sin(a) * .066).color('#9A3412'))


def antigravity_juice(m):
    m.add(cyl(.070, .018, .006, 24).move(0, .009, 0).color(DARK).gloss(.7), ring((0, .019, 0), .052, .0055, 26).color('#67E8F9').emit(1.5).noao(), ring((0, .040, 0), .040, .0028, 22).color('#67E8F9').emit(1.2).noao())
    R = lambda y: np.interp(y, [.066, .246], [.072, .052])   # стакан вверх дном
    m.add(cyl(.0525, .013, .005, 22).move(0, .243, 0).color('#E6F7FF').gloss(1), glass([(R(.066) + .002, .066), (R(.15) + .002, .15), (R(.240) + .002, .240)], .22), ring((0, .066, 0), .073, .0042, 28).color('#EFFDF5').gloss(1).emit(.25))
    j = [(0, .112), (.034, .106), (.058, .116), (R(.13) - .003, .132), (R(.19) - .003, .190), (R(.236) - .003, .236), (0, .237)]
    m.add(lathe(j, 22).color(grad((.10, '#15A34A'), (.16, '#4ADE80'), (.24, '#BBF7D0'))).gloss(1).emit(.35))
    for x, y, z, r in ((.018, .086, .012, .0110), (-.026, .074, .004, .0080), (.002, .060, .020, .0060)):   # капли летят вверх
        m.add(ball(r, 9, 8).scale(.85, 1.25, .85).move(x, y, z).color('#86EFAC').gloss(1).emit(.5).noao())
    m.add(tube([(.012, .170, .010), (.034, .052, .046), (.060, .040, .066)], .0066, 7).color('#FF7AB6').gloss(.6))
    c = lambda p: np.hypot(p[:, 0], p[:, 2]) - R(p[:, 1])
    m.add(plate(np.array([(0, .030), (-.022, .004), (-.009, .004), (-.009, -.026), (.009, -.026), (.009, .004), (.022, .004)], F), .008, .002).move(*(snap(c, (0, .182, .1)) + [0, 0, .002])).color('#FFFFFF').emit(.6).noao())


def mini_planet(m):
    c = np.array([0, .142, 0], F)
    m.add(cyl(.046, .014, .005, 20).move(0, .007, 0).color(GOLD).gloss(.97), tube(bez((0, .010, -.010), (0, .030, -.070), (0, .062, -.066), n=6), .0065, 7).color(GOLD).gloss(.97))
    m.add(ball(.076, 26, 18).move(*c).color(lambda v, n: mix(hexc('#1D6FD8'), hexc('#5CC8FF'), smooth(-.6, .7, n[:, 1]))).gloss(.95).emit(.12))
    f = lambda p: ln(p - c) - .076
    land = lambda p: -(noise((p - c) / .076, 2.6, 50) - .10) * .06
    m.add(sdf(lambda p: smax(np.abs(f(p) - .001) - .0045, land(p), .004), c - .09, c + .09, .0072, 760).color(lambda v, n: mix(hexc('#1F9D55'), hexc('#86EFAC'), smooth(-.4, .8, n[:, 1]))).gloss(.3))
    for s in (1, -1):
        m.add(ball(1, 14, 7).scale(.034, .010, .034).move(0, .142 + s * .0725, 0).color('#FFFFFF').gloss(.3))
    a = np.linspace(0, TAU, 25 if LITE else 41)
    for r0, r1, col in ((.094, .112, '#FFD98A'), (.115, .126, '#F0ABFC')):
        for sg in (1, -1):
            v = np.vstack([np.stack([np.cos(a) * r, a * 0 + sg * .0014, np.sin(a) * r], 1) for r in (r0, r1)])
            k = len(a)
            q = np.arange(k - 1)
            g = fix_winding(Mesh(v, np.tile([0, sg, 0], (len(v), 1)), np.vstack([np.stack([q, q + 1, q + k + 1], 1), np.stack([q, q + k + 1, q + k], 1)])))
            m.add(g.color(col).gloss(.8).emit(.30).noao().rot('x', 16).rot('z', 18).move(*c))
    m.add(ball(.0165, 11, 8).move(-.100, .222, .020).color('#E2E8F0').gloss(.3).emit(.10))


def wings(m, at, k=1., n=4, c='#FFFFFF'):
    for s in (-1, 1):
        for i in range(n):
            t = i / max(n - 1, 1)
            b = np.array([s * at[0], at[1] - .010 * i * k, at[2]], F)
            e = b + np.array([s * (.092 - .030 * t), .060 - .062 * t, -.016], F) * k
            m.add(tube(bez(b, b + (e - b) * .5 + [0, .016 * k, 0], e, n=5), np.array([.010, .0165, .017, .013, .003], F) * k, 6).scale(1, 1, .55, at=tuple(b)).color(c).gloss(.4).emit(.12))


def flying_cake(m):
    y = .044
    for r, h, y0, c0 in ((.080, .058, y, '#FFD9EC'), (.054, .048, y + .062, '#FFF3E0')):
        m.add(cyl(r, h, .012, 26).move(0, y0 + h / 2, 0).color(c0).gloss(.4))
        n = 9
        a = np.arange(n * 4) * TAU / (n * 4)
        d = .012 + .010 * np.sin(a * n) ** 2
        g = lambda p, r=r, h=h, y0=y0, n=n: smax(s_cyl(p, (0, y0 + h, 0), r + .006, .034, .010), (y0 + h - .014 - .009 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * n)) - p[:, 1], .004)
        m.add(shape(g, .0075, 520).color(lambda v, nn: mix(hexc('#E64B93'), hexc('#FF9CCB'), smooth(-.3, .8, nn[:, 1]))).gloss(.95))
    for k in range(5):
        a = k * TAU / 5 + .4
        m.add(ball(.0125, 9, 7).move(np.cos(a) * .068, y + .070, np.sin(a) * .068).color('#FF3D5E').gloss(.95))
    m.add(tube([(0, y + .115, 0), (0, y + .165, 0)], .0065, 8).color(BLUE).gloss(.5), flame((0, y + .164, 0), (.003, y + .200, 0), .0105, bend=(-.006, 0, 0), emit=1.6))
    wings(m, (.076, .098, -.012), 1.08)
    for x, z, r in ((-.040, .020, .010), (.034, -.018, .0085), (.010, .046, .0065)):   # звёздный след под тортом
        m.add(plate(star(4, r, .34), .004, .001).move(x, .022, z).color('#FDE68A').emit(1.4).noao())


def invisible_soda(m):
    r, h = .066, .205
    m.add(lathe([(0, .002), (r * .74, 0), (r * .83, .006), (r * .97, .024), (r, .030), (r * .95, .031), (0, .030)], 22).color('#DDE7F5').gloss(.98))
    m.add(lathe([(r, h - .030), (r * .94, h - .016), (r * .83, h - .004), (r * .83, h + .002), (r * .74, h + .003), (r * .70, h - .004), (0, h - .004)], 22).color('#DDE7F5').gloss(.98))
    m.add(glass([(r, .030), (r, h - .030)], .34, 26, '#A5DCFF'))
    for k in range(4):   # пузырьки внутри
        m.add(ball(.0085 - .001 * k, 8, 6).move((-1) ** k * .018, .054 + k * .030, .010).color('#FFFFFF').emit(.8).noao())
    c = lambda p: np.hypot(p[:, 0], p[:, 2]) - r
    q = [(-.022, .128), (-.018, .147), (0, .156), (.019, .146), (.020, .127), (.006, .112), (.001, .100), (.0, .090)]
    m.add(tube([snap(c, (x, y, .1)) for x, y in q], .0062, 6).color(BLUE).emit(.8).noao(), ball(.0082, 8, 6).move(*snap(c, (0, .070, .1))).color(BLUE).emit(.8).noao())
    n = 10
    for k in range(n):   # пунктир там, где должна быть этикетка
        a = k * TAU / n
        for y in (.046, h - .046):
            m.add(tube([(np.sin(a + d) * r, y, np.cos(a + d) * r) for d in (-.13, 0, .13)], .0026, 4, caps=False).color('#E0F2FE').emit(.9).noao())
    m.add(tube([(.018, h - .004, .0), (.028, h + .060, .004), (.056, h + .084, .012)], .0080, 7).color(PINK).gloss(.5))


# ---------------------------------------------------------------- галактика

def crystal_watermelon(m):
    n = 9 if LITE else 13
    a = np.linspace(np.pi, TAU, n)
    c = np.array([0, .162, 0], F)
    rim = lambda r: np.stack([np.cos(a) * r, np.sin(a) * r], 1)
    red = np.concatenate([rim(.106), [(.0, .012)]])
    z = .030
    for sg in (1, -1):
        v, nn, cc = [], [], []
        core = np.array([0, -.044, sg * (z + .012)], F)
        P = np.column_stack([red, np.full(len(red), sg * z)])
        for i in range(len(P)):
            v += [core, P[i], P[(i + 1) % len(P)]]
        g = facet(fix_winding(Mesh(np.array(v, F), np.tile([0, 0, sg], (len(v), 1)), np.arange(len(v)).reshape(-1, 3))).color('#FF4F6D'), .22, 3 + sg)
        m.add(g.gloss(1).emit(.30).noao().move(*c))
    for r0, r1, col, w in ((.106, .118, '#E9FFE8', z), (.118, .138, '#10B981', z + .006)):
        A, B = rim(r0), rim(r1)
        v = []
        for i in range(n - 1):
            q = [np.array([*A[i], w]), np.array([*A[i + 1], w]), np.array([*B[i + 1], w * .72]), np.array([*B[i], w * .72])]
            b = [x * [1, 1, -1] for x in q]
            v += [q[0], q[1], q[2], q[0], q[2], q[3], b[0], b[2], b[1], b[0], b[3], b[2], q[3], q[2], b[2], q[3], b[2], b[3]]
        for i, s in ((0, -1), (n - 1, 1)):
            q = [np.array([*A[i], w]), np.array([*B[i], w * .72]), np.array([*B[i], -w * .72]), np.array([*A[i], -w])]
            v += [q[0], q[1], q[2], q[0], q[2], q[3]]
        v = np.array(v, F)
        mid = np.column_stack([np.repeat(v.reshape(-1, 3, 3).mean(1)[:, :2], 3, 0) * [.8, .8], np.zeros(len(v), F)])
        m.add(facet(fix_winding(Mesh(v, v - mid.astype(F), np.arange(len(v)).reshape(-1, 3))).color(col), .20, 7).gloss(1).emit(.25).noao().move(*c))
    for x, y in ((-.052, -.030), (-.020, -.062), (.024, -.058), (.056, -.026), (.0, -.024)):
        m.add(gem(.0095, .014, .005, '#3B1B4D', 6).rot('x', 90).move(*(c + [x, y, z + .008])))
    for x, h, r, s in ((-.066, .056, .0125, 1), (-.024, .086, .0165, 2), (.026, .064, .0135, 3), (.070, .046, .0110, 4)):
        m.add(shard(c + [x, 0, 0], c + [x * 1.25, h, .004], r, '#FF7A93', 5, .45, 1, .4, '#FFE1E8', s))


def dimension_chocolate(m):
    choco(m, -.064, .064, .064, .192, 3, 2, .028, '#4A2412', '#7C4223')
    m.add(rbox(.146, .080, .038, .008, 1).move(0, .040, 0).color('#7C3AED').gloss(.9), rbox(.150, .012, .040, .004, 1).move(0, .080, 0).color('#DDD6FE').gloss(.98))
    m.add(plate(star(4, .026, .34), .008, .002).move(0, .040, .021).color('#67E8F9').emit(.9).noao())
    # Верх плитки уходит в портал, а её край выглядывает из соседнего.
    m.add(ring((0, .200, 0), .096, .0090, 30, tilt=(('x', 12),)).color('#22D3EE').emit(1.6).noao(), cyl(.090, .004, .001, 26).rot('x', 12).move(0, .199, 0).color('#4C1D95').emit(.8).noao())
    for k in range(3):
        a = k * TAU / 3
        m.add(tube([np.array([np.cos(a + u) * (.082 - .060 * u / 2), .204 - np.sin(a + u) * (.082 - .060 * u / 2) * .21, np.sin(a + u) * (.082 - .060 * u / 2)]) for u in np.linspace(0, 2, 6)], [.006, .0055, .005, .004, .003, .001], 5).color('#F0ABFC').emit(1.5).noao())
    P = [rbox(.036, .040, .026, .007, 1).move(0, .020, 0).color('#7C4223').gloss(.8)]
    for p in P:
        m.add(p.rot('z', -24).move(.074, .250, .010))
    m.add(ring((.066, .246, .010), .034, .0052, 20, tilt=(('z', -24),)).color('#F0ABFC').emit(1.6).noao())


def time_caramel(m):
    for y in (.011, .247):
        m.add(cyl(.076, .022, .008, 26).move(0, y, 0).color(V).gloss(.7), ring((0, y, 0), .0765, .0045, 28).color(GOLD).gloss(.97))
    for k in range(3):
        a = k * TAU / 3 + np.pi / 2 + .55
        m.add(tube([(np.cos(a) * .064, .02, np.sin(a) * .064), (np.cos(a) * .064, .238, np.sin(a) * .064)], .0062, 7).color(GOLD).gloss(.97))
    G = [(.050, .024), (.054, .048), (.044, .084), (.018, .116), (.0105, .129), (.018, .142), (.044, .174), (.054, .210), (.050, .234)]
    m.add(glass(G, .26, 24, '#FFF3D6'))
    low = [(0, .024), (.047, .024), (.050, .044), (.038, .066), (.016, .088), (0, .092)]
    up = [(0, .124), (.009, .130), (.016, .143), (.040, .173), (.048, .192), (.020, .184), (0, .180)]
    for pr in (low, up):
        m.add(lathe(pr, 22).color(lambda v, n: mix(hexc('#C2690A'), hexc('#FFC35A'), smooth(-.6, .8, n[:, 1] + n[:, 2] * .4))).gloss(1).emit(.22))
    m.add(tube([(0, .126, 0), (.001, .090, 0)], [.0050, .0042], 6).color('#FFB347').gloss(1).emit(.25))
    m.add(cyl(.026, .010, .003, 20).rot('x', 90).move(0, .247, .074).color('#FFFBEB').gloss(.6).noao(), tube([(0, .247, .081), (0, .261, .081)], .0024, 5).color(DARK).noao(), tube([(0, .247, .081), (.010, .243, .081)], .0024, 5).color(DARK).noao())


def swirl(m, c, R, col, arms=3, turns=2.2, r=.006, emit=1.4, dz=0.):
    """Воронка портала в плоскости XY."""
    for k in range(arms):
        a = k * TAU / arms
        n = 6 if LITE else 11
        u = np.linspace(0, 1, n)
        p = np.stack([np.cos(a + u * turns) * R * (1 - u * .92), np.sin(a + u * turns) * R * (1 - u * .92), u * dz], 1) + np.asarray(c, F)
        m.add(tube(p, r * (1 - u * .75), 5).color(col).emit(emit).noao())


def portal_gum(m):
    m.add(rbox(.158, .096, .046, .010, 1).move(0, .049, 0).color(grad((0, '#6D28D9'), (.1, '#B57BFF'))).gloss(.8), rbox(.026, .098, .048, .006, 1).move(-.064, .049, 0).color('#FFFFFF').gloss(.8))
    m.add(cyl(.036, .006, .002, 24).rot('x', 90).move(.014, .049, .023).color('#1E0B3B').gloss(.6).noao(), ring((.014, .049, .026), .036, .0046, 24, 'z').color('#67E8F9').emit(1.4).noao())
    swirl(m, (.014, .049, .027), .032, '#F0ABFC', 3, 2.4, .0052)
    for x, a in ((.040, -10), (.060, -22)):
        m.add(rbox(.024, .080, .008, .003, 1).rot('z', a).move(x, .110, -.004).color('#FF9CCB').gloss(.4))
    f = lambda p: s_ell(p, (-.028, .186, 0), (.076, .074, .072))
    m.add(ball(1, 22, 16).scale(.076, .074, .072).move(-.028, .186, 0).color(lambda v, n: mix(hexc('#F0509F'), hexc('#FFC2E2'), smooth(-.5, .8, n[:, 1] + n[:, 2] * .3))).gloss(1).emit(.18))
    q = np.array([-.022, .190, .0735], F)   # внутри пузыря — выход с другой стороны
    m.add(cyl(.036, .006, .002, 22).rot('x', 90).move(*(q - [0, 0, .004])).color('#2E1065').noao(), ring(q, .036, .0055, 24, 'z').color('#67E8F9').emit(1.5).noao())
    swirl(m, q + [0, 0, .001], .031, '#A5F3FC', 3, 2.4, .0050)
    m.add(ball(1, 9, 7).scale(.016, .010, .006).rot('z', 34).move(-.066, .232, .040).color('#FFFFFF').emit(.8).noao())


def heart(k=1.):
    t = np.linspace(0, TAU, 31)[:-1]
    return np.stack([16 * np.sin(t) ** 3, 13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)], 1) / 17. * k


def star_heart(m):
    h = heart(.100) + [0, .168]
    f = lambda p: extr(s_poly(p[:, :2], h) + .012, p[:, 2], .040, .030) - .012
    m.add(shape(f, .0085, 820).color(lambda v, n: mix(hexc('#E11D62'), hexc('#FF9DB6'), smooth(-.5, .9, n[:, 1] * .6 + n[:, 2] * .5))).gloss(1).emit(.35))
    m.add(plate(star(5, .046, .52), .020, .006).move(0, .174, .046).color(GOLD).gloss(.95).emit(.7).noao())
    m.add(cyl(.054, .016, .006, 22).move(0, .008, 0).color(GOLD).gloss(.97), cyl(.018, .050, .006, 14, r2=.010).move(0, .038, 0).color(GOLD).gloss(.97))
    for tilt in ((('x', 14), ('z', 20)),):
        m.add(ring((0, .160, 0), .124, .0040, 34, tilt=tilt, seg=5).color('#FDE68A').emit(1.2).noao())
    for x, y, z, r in ((.108, .206, .05, .015), (-.108, .118, .06, .013), (-.074, .262, .02, .012)):
        m.add(plate(star(4, r, .32), .005, .0015).move(x, y, z).color('#FFFFFF').emit(1.6).noao())


# ---------------------------------------------------------------- бесконечность

def infinity_donut(m):
    n = 24 if LITE else 44
    t = np.arange(n) * TAU / n
    d = 1 + np.sin(t) ** 2
    p = np.stack([.118 * np.cos(t) / d, .118 * np.sin(t) * np.cos(t) / d * 1.55 + .110, .017 * np.sin(t)], 1)
    m.add(tube(p, .0310, 10, closed=True).color('#C77B3B').gloss(.35))
    m.add(tube(p + [0, .0055, .0085], .0275, 10, closed=True).color(lambda v, nn: mix(hexc('#D92B87'), hexc('#FF9CD0'), smooth(-.4, .9, nn[:, 1] * .5 + nn[:, 2] * .6))).gloss(1).emit(.12))
    rnd = np.random.default_rng(2)
    for k in range(12 if LITE else 26):
        i = int(k * n / (12 if LITE else 26))
        a = rnd.uniform(-1.0, 1.0)
        q = p[i] + np.array([0, .0055, .0085], F) + np.array([0, np.sin(a), np.cos(a)], F) * .0275
        e = rnd.normal(size=3) * [1, 1, .2]
        e = e / np.linalg.norm(e) * .0065
        m.add(tube([q - e, q + e], .0030, 5).color(RAINBOW[k % 6]).gloss(.7).noao())
    m.add(cyl(.060, .014, .005, 22).move(0, .007, 0).color(DARK).gloss(.7), tube([(0, .010, 0), (0, .085, -.012)], [.012, .008], 8).color(GOLD).gloss(.97), ring((0, .015, 0), .050, .0045, 24).color('#F0ABFC').emit(1.2).noao())


def golden_batteries(m):
    for x, z, h, r, ang in ((-.044, .024, .192, .056, 8), (.066, -.030, .158, .048, -16)):
        P = [lathe([(0, 0), (r * .86, 0), (r, .010), (r, h - .014), (r * .90, h), (0, h)], 22).color(grad((0, '#C27C07'), (h * .5, '#FFBE1A'), (h, '#FFDD55'))).gloss(1).emit(.25),
             cyl(r * 1.02, .046, .004, 22).move(0, h * .22, 0).color('#5B21B6').gloss(.8), cyl(r * 1.03, .006, .002, 22).move(0, h * .22 + .026, 0).color('#FFF3C4').gloss(.98),
             cyl(r * .42, .026, .006, 14).move(0, h + .010, 0).color('#FFF3C4').gloss(1)]
        c = lambda p, r=r: np.hypot(p[:, 0], p[:, 2]) - r
        b = np.array([(.012, .046), (-.020, -.004), (-.002, -.004), (-.012, -.046), (.020, .008), (.002, .008)], F) * (r / .055)
        P.append(patch(c, lambda p, h=h, b=b: s_poly(np.stack([p[:, 0], p[:, 1] - h * .64], 1), b[::-1]), (-.035, h * .30, 0), (.035, h * .98, r * 1.4), .0042, 220, .003, .006).color('#7C2D12').noao())
        if x < 0:
            P += crown_s((0, h + .006, 0), r * .74, .050)
        for p in P:
            m.add(p.rot('y', ang).move(x, 0, z))
    m.add(plate(star(4, .018, .32), .005, .0015).move(.070, .224, .02).color('#FFFFFF').emit(1.6).noao())


def void_energy(m):
    r, h = .064, .212
    can(m, r, h, grad((.03, '#12081F'), (.12, '#241040'), (.20, '#3B1A66')), '#8B7BB0')
    c = lambda p: np.hypot(p[:, 0], p[:, 2]) - r
    q = snap(c, (0, .112, .1))
    m.add(ball(1, 16, 11).scale(.034, .040, .010).move(*q).color('#A855F7').emit(1.2).noao(), ball(1, 12, 9).scale(.0095, .034, .008).move(*(q + [0, 0, .0085])).color('#05010A').noao())
    for k, a in enumerate((-1.25, -.75, .8, 1.3, 2.2, 3.4, 4.4)):   # трещины, из которых светит пустота
        rnd = np.random.default_rng(k)
        ps = [snap(c, (np.sin(a + rnd.uniform(-.12, .12)) * .08, y, np.cos(a + rnd.uniform(-.12, .12)) * .08)) for y in np.linspace(.040, .172, 6)]
        m.add(tube(ps, [.0015, .0038, .0030, .0042, .0030, .001], 5).color('#D946EF').emit(1.5).noao())
    for k in range(3):   # тёмное пламя из банки
        a = k * TAU / 3
        m.add(flame((np.cos(a) * .020, h - .006, np.sin(a) * .020), (np.cos(a + 1.2) * .024, h + .056 + .018 * (k == 0), np.sin(a + 1.2) * .024), .020, '#3B0764', '#E879F9', (np.cos(a) * .030, 0, np.sin(a) * .030), .9))
    m.add(ring((0, h + .020, 0), .050, .0036, 24, tilt=(('x', 16),)).color('#F0ABFC').emit(1.4).noao())
    for s in (-1, 1):
        for y in (.176, .050):
            m.add(shard((s * r * .92, y, 0), (s * (r + .034), y + .016, 0), .0095, '#4C1D95', 5, .8, .95, .15, '#C084FC', int(y * 100)))


def galaxy_jar(m):
    body = [(.052, .010), (.080, .026), (.088, .060), (.088, .120), (.074, .160), (.052, .176), (.050, .190)]
    m.add(cyl(.066, .018, .007, 24).move(0, .010, 0).color('#2E2A78').gloss(.95), glass(body, .30, 26, '#C7D2FE'), ring((0, .190, 0), .052, .0060, 26).color('#EEF2FF').gloss(1).emit(.2))
    m.add(cyl(.050, .036, .009, 20, r2=.056).move(0, .206, 0).color('#C08A4E').gloss(.15))
    m.add(cyl(.076, .003, .001, 26).rot('x', 20).move(0, .100, 0).color('#3730A3').emit(.6).noao())
    n = 16 if LITE else 46
    rnd = np.random.default_rng(5)
    for k in range(n):   # два рукава галактики
        t = (k // 2) / (n / 2)
        a = t * 4.2 + (k % 2) * np.pi + rnd.uniform(-.12, .12)
        q = np.array([np.cos(a) * (.012 + .062 * t), rnd.uniform(-.003, .005), np.sin(a) * (.012 + .062 * t)], F)
        q = np.array([q[0], q[1] * .94 - q[2] * .342, q[1] * .342 + q[2] * .94], F) + [0, .100, 0]
        m.add(ball(.0085 - .0050 * t, 7, 5).move(*q).color(('#FFFFFF', '#C4B5FD', '#7DD3FC', '#F9A8D4')[k % 4]).emit(1.5).noao())
    m.add(ball(.020, 12, 9).scale(1, .7, 1).move(0, .100, 0).color('#FFF7D6').emit(1.8).noao())
    for x, y, z in ((.036, .140, .034), (-.040, .060, .044), (.030, .052, .050), (-.026, .150, .020)):
        m.add(plate(star(4, .0085, .34), .003, .001).move(x, y, z).color('#FFFFFF').emit(1.6).noao())
    m.add(tube([(np.cos(a) * .057, .180 + .002 * np.sin(a * 3), np.sin(a) * .057) for a in np.linspace(0, TAU, 21)[:-1]], .0042, 5, closed=True).color(PINK).gloss(.4))
    for s in (-1, 1):
        m.add(ball(1, 9, 7).scale(.018, .010, .006).rot('z', s * 24).move(s * .017, .182, .060).color(PINK).gloss(.4))


def infinity_crystal(m):
    n = 6
    a = np.arange(n) * TAU / n + .26
    rg = lambda r, y: np.stack([np.cos(a) * r, np.full(n, y, F), np.sin(a) * r], 1)
    v = np.vstack([[[0, .030, 0]], rg(.062, .108), rg(.070, .180), [[0, .300, 0]]])
    t = []
    for i in range(n):
        j = (i + 1) % n
        t += [(0, 1 + i, 1 + j), (1 + i, 1 + j, 1 + n + i), (1 + j, 1 + n + j, 1 + n + i), (1 + n + i, 1 + n + j, 1 + 2 * n)]
    m.add(facet(fix_winding(Mesh(v, v - [0, .15, 0], t)).color(grad((.03, '#A21CAF'), (.11, '#7C3AED'), (.19, '#22D3EE'), (.30, '#ECFEFF'))), .22, 9).gloss(1).emit(.45).noao())
    k = 26 if LITE else 44
    u = np.arange(k) * TAU / k
    d = 1 + np.sin(u) ** 2
    p = np.stack([.140 * np.cos(u) / d, .152 + .165 * np.sin(u) * np.cos(u) / d, .088 * np.sin(u)], 1)
    m.add(tube(p, .0060, 7, closed=True).color(GOLD).gloss(.98).emit(.45))
    for x, z, h, s in ((-.050, .026, .056, 1), (.052, .020, .048, 2), (.010, .056, .036, 3), (-.016, -.050, .050, 4), (.044, -.040, .040, 5)):
        m.add(shard((x, 0, z), (x * 1.35, h, z * 1.35), .0155, '#8B5CF6', 5, .5, 1, .35, '#A5F3FC', s))
    m.add(cyl(.074, .014, .005, 22).move(0, .007, 0).color(INDIGO).gloss(.7))
    for x, y, z, r in ((.090, .262, .03, .018), (-.086, .226, .04, .013), (.078, .070, .06, .012)):
        m.add(plate(star(4, r, .30), .005, .0015).move(x, y, z).color('#FFFFFF').emit(1.8).noao())


ORDER = (robo_donuts, quantum_coffee, fog_can, invisible_burger, electric_chocolate, glow_apples, magic_cheese, magic_mushrooms, unicorn_milk, lucky_cookies,
         magnet_flakes, mech_nuts, diamond_candy, rainbow_jelly, golden_pizza, ice_pizza, crystal_water, cloud_candy, frozen_lightning, nano_cookies,
         fire_candy, dragon_chips, volcano_soup, plasma_tea, energy_cubes, galaxy_lemonade, rainbow_water, glow_bananas, space_noodles, star_pasta,
         martian_potato, antigravity_juice, mini_planet, flying_cake, invisible_soda, crystal_watermelon, dimension_chocolate, time_caramel, portal_gum, star_heart,
         infinity_donut, golden_batteries, void_energy, galaxy_jar, infinity_crystal)


def product(name, fn, light=False):
    global LITE
    keep = geo.QUALITY, geo.SEG
    LITE = light
    if light:
        geo.QUALITY, geo.SEG = .15, .42
    m = Model(name)
    fn(m)
    m.save(ao=.12, ground=True, strength=.9)
    geo.QUALITY, geo.SEG = keep
    LITE = False


ALL = {}
for _f in ORDER:
    ALL['product_' + _f.__name__] = lambda f=_f: product('product_' + f.__name__, f)
    ALL['shelf_product_' + _f.__name__] = lambda f=_f: product('shelf_product_' + f.__name__, f, True)


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    names = []
    for a in sys.argv[1:]:   # «ice_pizza» — и товар, и его копия для полки
        names += [a] if a in ALL else ['product_' + a, 'shelf_product_' + a]
    run_all(ALL, build, names)
