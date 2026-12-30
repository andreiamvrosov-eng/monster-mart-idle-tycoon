"""Окрестности десяти миров: дорога road_<мир>, крупные предметы scene_<мир>_a…d и мелкие _s, _t.
Запуск: python3 worlds.py [имя ...]. Камера смотрит вдоль +X +Z сверху, поэтому лицо предметов — к -Z и -X,
а невидимые ей стороны не сохраняются. Крупный предмет занимает около 4,4 x 4,2 м."""
import sys
from mm.geo import *
from mm.guy import shard, facet, grad, noise
from mm.bake import Model
from mm.text3d import text
from env import tile, flat

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'
PINK, DARK = '#FF7AB6', '#1E1338'
TAU = 2 * np.pi
VIEW = np.array([.55, -.62, .55], F) / np.linalg.norm([.55, -.62, .55])
WARM = ('#FFD98A', '#FFC46B', '#B79BFF', '#7FE7F2', '#FF9CCB')


# ---------------------------------------------------------------- приёмы

def cull(m):
    for p in m.parts:
        a, b, c = (p.v[p.f[:, i]] for i in range(3))
        n = np.cross(b - a, c - a)
        n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        p.f = p.f[n @ VIEW < .10]
    m.parts = [p for p in m.parts if len(p.f)]


def rock(at, size, col, seed=0, vary=.12, seg=10, rings=7, rough=.20, top=None):
    b = ball(1, seg, rings)
    b.v *= (1 + rough * noise(b.v, 2.6, seed))[:, None]
    b.v *= np.asarray(size, F)
    c0, c1 = hexc(col), hexc(top) if top else np.clip(hexc(col) * 1.35, 0, 1)
    b.c = mix(c0 * .72, c1, smooth(-size[1], size[1], b.v[:, 1]))
    b.n = b.v.copy()
    return facet(b, vary, seed).gloss(.15).move(*at)


def spike(at, h, r, col, seed=0, top=None, seg=9, bend=0., vary=.12):
    """Каменный зуб: сталагмит, скала, льдина."""
    b = lathe([(r, 0), (r * .80, h * .14), (r * .56, h * .40), (r * .30, h * .72), (.0, h)], seg)
    k = 1 + .22 * noise(b.v / max(r, .1), 1.7, seed)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    b.v[:, 0] += bend * (b.v[:, 1] / h) ** 2
    b.color(grad((0, col), (h, top or col))).shade(1.12, .78)
    return facet(b, vary, seed).gloss(.18).move(*at)


def lump(cs, step, tris, wave=.0, k=.35, freq=5.):
    """Крона, облако, холм: шары, слитые вместе."""
    cs = np.asarray(cs, F)

    def f(p):
        q = None
        for x, y, z, r in cs:
            d = s_ball(p, (x, y, z), r)
            q = d if q is None else smin(q, d, k)
        return q + wave * np.sin(p[:, 0] * freq) * np.sin(p[:, 1] * freq * 1.1 + 1) * np.sin(p[:, 2] * freq * .9 + 2) if wave else q
    lo, hi = (cs[:, :3] - cs[:, 3:]).min(0) - wave - step * 2, (cs[:, :3] + cs[:, 3:]).max(0) + wave + step * 2
    return sdf(f, lo, hi, step, tris)


def leaf(c0, c1, lo=-.7, hi=.8):
    return lambda v, n: mix(hexc(c0), hexc(c1), smooth(lo, hi, n[:, 1] - n[:, 0] * .2 - n[:, 2] * .2))


def pine(m, x, z, h, r, c0, c1, snow=None, trunk='#4A3326', n=4, seed=0):
    m.add(cyl(r * .16, h * .22, .02, 8).move(x, h * .10, z).color(trunk))
    for k in range(n):
        t = k / n
        y0, y1, rr = h * (.14 + .72 * t), h * (.14 + .72 * t) + h * .36, r * (1 - .74 * t)
        c = lathe([(rr * .55, y0 + .02 * h), (rr, y0), (rr * .52, y0 + (y1 - y0) * .42), (0, y1)], 10)
        a = np.arctan2(c.v[:, 0], c.v[:, 2])
        c.v[:, 1] += np.where(np.hypot(c.v[:, 0], c.v[:, 2]) > rr * .9, .035 * h * np.sin(a * 5 + k + seed), 0)
        col = (lambda v, nn, y0=y0, y1=y1, rr=rr: mix(mix(hexc(c0), hexc(c1), smooth(y0, y1, v[:, 1])), hexc(snow), smooth(.25, .62, (v[:, 1] - y0) / (y1 - y0) + .16 * np.sin(np.arctan2(v[:, 0], v[:, 2]) * 4 + k)))) if snow else grad((y0, c0), (y1, c1))
        m.add(facet(c.color(col), .10, k + seed).gloss(.12).move(x, 0, z))


def panes(m, x, y, z, w, h, cols, emit=.9, dark='#1E1338', side=False, frame=.07):
    """Окно на стене, смотрящей к -Z (или к -X)."""
    a, b = quad(w + frame * 2, h + frame * 2), quad(w, h)
    for q, o, c, e in ((a, .012, dark, 0.), (b, .024, cols, emit)):
        q = q.rot('y', 90).move(x - o, y, z) if side else q.move(x, y, z - o)
        m.add(q.color(c).emit(e).gloss(.7).noao())


def tower(m, x, z, w, d, h, col, trim, seed, win=WARM, lit=.58, y0=0., gx=1.05, gy=1.32, ww=.44, wh=.62, off='#231744', roof=True):
    rnd = np.random.default_rng(seed)
    m.add(rbox(w, h, d, .07, 1, sub=1.9).move(x, y0 + h / 2 - .06, z).color(col).shade(1.12, .70).gloss(.3))
    if roof:
        m.add(rbox(w + .22, .20, d + .22, .05, 1).move(x, y0 + h - .06, z).color(trim).gloss(.4))
    nx, nz, ny = max(1, int(w / gx)), max(1, int(d / gx)), max(1, int((h - .7) / gy))
    for j in range(ny):
        y = y0 + .85 + (h - 1.3) * j / max(ny - 1, 1)
        for side, n, L in ((False, nx, w), (True, nz, d)):
            for i in range(n):
                on = rnd.random() < lit
                u = -L / 2 + (i + .5) * L / n
                c = win[rnd.integers(len(win))] if on else off
                panes(m, x + u if not side else x - w / 2, y, z - d / 2 if not side else z + u, ww, wh, c, .85 if on else .0, side=side)


def neon(m, pts, c, r=.055, emit=1.5, closed=False, halo=.0):
    m.add(tube(pts, r, 6, closed=closed).color(c).emit(emit).noao())
    if halo:
        m.add(tube(pts, r * 4.2, 7, closed=closed, caps=not closed).color(c).halo(halo))


def gable(w, d, h, col, at, over=.25):
    t = np.array([(-w / 2 - over, 0), (w / 2 + over, 0), (0, h)], F)
    return prism(t, d + over * 2, .04).move(*at).color(col).shade(1.1, .8).gloss(.35)


def flame_big(at, h, r, c0='#FF3D1A', c1='#FFE14D', bend=.2):
    t = np.linspace(0, 1, 8)
    return tube(bez(at, np.add(at, (bend, h * .5, 0)), np.add(at, (0, h, 0)), n=8), r * np.maximum(np.sin(np.pi * np.clip(t * .74 + .26, 0, 1)), .03), 8).color(lambda v, n: mix(hexc(c1), hexc(c0), smooth(at[1], at[1] + h, v[:, 1]))).emit(1.1).noao()


# ---------------------------------------------------------------- 1. гараж

def garage_a(m):
    tower(m, 0, 0, 3.7, 3.3, 8.4, '#45307C', '#6D4FB8', 1)
    for a in range(4):
        t = np.radians(a * 90 + 45)
        m.add(tube([(np.sin(t) * .85, 8.3, np.cos(t) * .85), (np.sin(t) * .62, 9.6, np.cos(t) * .62)], .07, 5).color(DARK))
    m.add(cyl(1.0, 1.55, .08, 16).move(0, 10.2, 0).color('#8A5A7A').shade(1.1, .8).gloss(.3), lathe([(1.15, 10.95), (0, 11.9)], 14).color('#5B3F7A').gloss(.3))
    m.add(rbox(.16, 2.6, .80, .05, 1).move(-2.02, 5.0, -.7).color(DARK).gloss(.5))
    for k in range(4):
        m.add(rbox(.05, .36, .46, .02, 0).move(-2.12, 5.86 - k * .58, -.7).color(PINK).emit(1.35).noao())


def garage_b(m):
    tower(m, 0, .2, 4.2, 3.4, 4.4, '#4A2F78', '#5B45A0', 2, gy=2.2, lit=.8, roof=False)
    m.add(gable(4.2, 3.4, 2.4, '#7A3FA8', (0, 4.3, .2)))
    m.add(rbox(.6, 1.7, .6, .05, 1).move(1.1, 5.9, .6).color('#6A4A90').gloss(.2), rbox(.75, .18, .75, .04, 1).move(1.1, 6.75, .6).color('#8A66B8'))
    m.add(rbox(2.3, 2.1, .12, .05, 1).move(.3, 1.0, -1.55).color('#8B6BE8').gloss(.5))   # гаражные ворота
    for k in range(4):
        m.add(rbox(2.1, .05, .06, .01, 0).move(.3, .35 + k * .48, -1.63).color('#5A3FB0'))
    m.add(cyl(.42, .05, .02, 20).rot('x', 90).move(0, 5.2, -1.78).color('#FFE9B0').emit(1.1).noao(), prism(star(5, .30, .5), .05, .01).move(0, 5.2, -1.83).color('#FF9F43').emit(.5).noao())
    m.add(lathe([(0, 0), (.42, .08), (.62, .26), (.66, .28)], 16).rot('x', -52).rot('y', 30).move(-1.2, 6.1, -.4).color('#E9DEFF').gloss(.6), tube([(-1.2, 5.4, -.2), (-1.2, 6.1, -.4)], .05, 5).color(DARK))


def garage_c(m):
    tower(m, 0, 0, 3.4, 3.4, 7.0, '#3D2B70', '#6D4FB8', 3)
    m.add(cyl(1.45, .5, .06, 22).move(0, 7.2, 0).color('#5B45A0').gloss(.4), ball(1.38, 20, 12).scale(1, .92, 1).move(0, 7.45, 0).color('#C05BC9').shade(1.1, .8).gloss(.7).emit(.10))
    m.add(cyl(.26, 1.7, .05, 14, r2=.34).rot('x', -38).rot('y', 38).move(-.75, 8.9, -.95).color('#E9DEFF').gloss(.7), ball(.28, 12, 8).move(-1.13, 9.55, -1.42).color('#7FE7F2').emit(1.0).noao())


def garage_d(m):
    tower(m, 0, 0, 3.0, 3.0, 8.8, '#34255F', '#5B45A0', 4)
    m.add(lathe([(2.05, 8.7), (.95, 10.1), (0, 12.0)], 5).rot('y', 45).color('#6A35A5').shade(1.1, .8).gloss(.35), ball(.16, 10, 8).move(0, 12.1, 0).color(GOLD).emit(1.0).noao())
    tower(m, -1.4, .9, 1.7, 1.7, 5.4, '#45307C', '#6D4FB8', 5, lit=.7)


def bush(c0, c1, eyes=None, dots=None, seed=0):
    def run(m):
        m.add(lump([(0, .30, 0, .44), (.34, .24, .10, .30), (-.32, .22, -.06, .32), (.05, .22, .32, .28), (-.04, .24, -.32, .28)], .075, 420, .035, .12, 13).color(leaf(c0, c1)).gloss(.2))
        if eyes:
            for s in (-1, 1):
                for sg in (0, 180):
                    m.add(ball(.062, 10, 8).move(s * .11, .46, .37).rot('y', sg).color(eyes).emit(1.2).noao(), ball(.026, 7, 5).scale(.6, 1.4, .6).move(s * .11, .46, .425).rot('y', sg).color('#14101F').noao())
        if dots:
            rnd = np.random.default_rng(seed)
            for k in range(14):
                a, y = rnd.uniform(0, TAU), rnd.uniform(.25, .62)
                r = .46 * np.sqrt(max(1 - ((y - .28) / .46) ** 2, .05))
                m.add(ball(.045, 7, 5).move(np.sin(a) * r, y, np.cos(a) * r).color(dots[k % len(dots)]).emit(.45).noao())
    return run


garage_s = bush('#1F6B57', '#63CFA0')
garage_t = bush('#28705F', '#7ADBA8', dots=(PINK, GOLD, '#C4B5FD'), seed=2)


# ---------------------------------------------------------------- 2. ночной город

CITY = ('#FFE3A1', '#7FE7F2', '#8FB6FF', '#FF9CCB')


def night_city_a(m):
    kw = dict(win=CITY, off='#141B45', gx=.95, gy=1.15, ww=.52, wh=.60)
    tower(m, 0, 0, 3.8, 3.6, 5.4, '#26306B', '#4C5BB8', 11, **kw)
    tower(m, .2, .2, 2.8, 2.6, 3.7, '#2C3A80', '#5E70D8', 12, y0=5.3, **kw)
    tower(m, .3, .3, 1.7, 1.6, 2.2, '#34459A', '#7C90F0', 13, y0=8.9, **kw)
    m.add(tube([(.3, 11.0, .3), (.3, 13.2, .3)], [.09, .03], 6).color('#C7D2FE').gloss(.8), ball(.17, 9, 7).move(.3, 13.25, .3).color(RED).emit(1.8).noao())
    for y, w, d, c, o in ((5.45, 3.9, 3.7, '#22D3EE', 0.), (9.05, 2.9, 2.7, PINK, .2)):
        neon(m, [(o - w / 2 - .05, y, o + d / 2), (o - w / 2 - .05, y, o - d / 2 - .05), (o + w / 2, y, o - d / 2 - .05)], c, .06, 1.6)


def night_city_b(m):
    tower(m, .3, .3, 3.2, 3.2, 9.4, '#1F2A66', '#4C5BB8', 14, win=CITY, off='#121A40', gx=1.0, gy=1.2, ww=.56, wh=.44)
    letters, w = text('NOVA', 1.10, .16, .02, 260)
    y = 8.2
    for (g, _), k in zip(letters, range(4)):   # вертикальная вывеска
        lo, hi = g.v.min(0), g.v.max(0)
        g.v -= (lo + hi) / 2
        m.add(g.rot('y', 90).move(-1.62, y - k * 1.36, -.85).color((PINK, '#22D3EE', GOLD, '#A78BFA')[k]).emit(1.5).noao())
    m.add(rbox(.18, 5.9, 1.45, .08, 1).move(-1.42, 6.15, -.85).color('#0B1030').gloss(.6))
    neon(m, [(-1.50, 3.25, -1.60), (-1.50, 9.05, -1.60), (-1.50, 9.05, -.10), (-1.50, 3.25, -.10)], '#22D3EE', .045, 1.4, True)
    m.add(cyl(.9, .5, .06, 18).move(.6, 9.6, .6).color('#4C5BB8').gloss(.5), cyl(.6, .3, .05, 16).move(.6, 9.95, .6).color('#22D3EE').emit(.7).noao())


def night_city_c(m):
    m.add(cyl(1.75, 7.6, .10, 22).move(0, 3.75, 0).color('#27337A').shade(1.12, .7).gloss(.55))
    rnd = np.random.default_rng(15)
    for j in range(6):
        for i in range(9):
            on = rnd.random() < .66
            for s, o, c, e in ((.0, .010, '#101640', 0.), (.07, .022, CITY[rnd.integers(4)] if on else '#121A40', .85 if on else 0.)):
                m.add(quad(.40 - s, .78 - s).move(0, 0, -1.75 - o).rot('y', 99 - i * 13.5).move(0, .95 + j * 1.14, 0).color(c).emit(e).noao())
    for y, c in ((2.65, PINK), (5.05, '#22D3EE'), (7.55, PINK)):
        neon(m, [(np.cos(a) * 1.80, y, np.sin(a) * 1.80) for a in np.arange(26) * TAU / 26], c, .06, 1.6, True)
    # Неоновый полумесяц на крыше.
    a = np.linspace(-2.2, 2.2, 17)
    out = np.stack([-np.cos(a) * 1.35, np.sin(a) * 1.35], 1)
    c = np.array([.62, 0], F)
    b = np.linspace(1, -1, 13) * np.arctan2(out[-1, 1], c[0] - out[-1, 0])
    m.add(prism(np.concatenate([out, c + np.stack([-np.cos(b), np.sin(b)], 1) * np.linalg.norm(out[-1] - c)]), .34, .05).rot('z', 24).rot('y', 45).move(0, 9.4, 0).color('#FFE9A8').emit(1.2).noao(), tube([(0, 7.5, 0), (0, 8.4, 0)], .10, 7).color('#4C5BB8'))


def pixel_face(m, w, h, mood=0):
    """Экран с мордочкой Байта, лицом к -Z, центр в нуле."""
    out = [rbox(w, h, .22, .10, 1).color('#0B1030').gloss(.7)]
    s = h / 9.
    for sx in (-1, 1):
        for i, j in ((0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2)):
            out.append(quad(s * .86, s * .86).move(sx * w * .22 + (i - .5) * s, h * .10 + (j - 1) * s, -.125).color(GREEN).emit(1.5).noao())
    for i in range(-3, 4):
        out.append(quad(s * .86, s * .86).move(i * s, -h * .24 + (s if abs(i) == 3 else 0), -.125).color(GREEN).emit(1.5).noao())
    return out


def night_city_d(m):
    tower(m, .5, .3, 3.0, 3.2, 6.4, '#2A2F78', '#5E70D8', 16, win=CITY, off='#141B45', gx=1.0, gy=1.2, ww=.52, wh=.60)
    tower(m, -1.2, .7, 1.7, 2.2, 4.6, '#333C93', '#6D7DE8', 17, win=CITY, off='#141B45', gx=.9, gy=1.2)
    for s in (-1, 1):
        m.add(tube([(.4 + s * 1.0, 6.3, .2), (.4 + s * 1.0, 7.4, .2)], .08, 6).color('#0B1030'))
    for p in pixel_face(m, 3.6, 2.5):
        m.add(p.rot('y', 32).move(.4, 8.5, .1))
    neon(m, [np.array([np.cos(t) * x * 1.92 - 0, y * 1.36, 0]) @ rotm('y', 32).T + [.4, 8.5, .1] - [.08, 0, .12] for t, x, y in ((0, -1, -1), (0, 1, -1), (0, 1, 1), (0, -1, 1))], PINK, .06, 1.6, True)


def night_city_s(m):
    m.add(cyl(.30, .34, .04, 12, r2=.36).move(0, .17, 0).color('#4C5BB8').gloss(.5), tube(bez((0, .3, 0), (.10, .9, 0), (0, 1.55, .04), n=6), [.075, .065, .06, .055, .05, .045], 7).color('#312E81').gloss(.4))
    for k in range(7):
        a = k * TAU / 7
        d = np.array([np.sin(a), 0, np.cos(a)], F)
        m.add(tube(bez((0, 1.52, .04), d * .36 + [0, 1.86, .04], d * .66 + [0, 1.40, .04], n=6), [.03, .055, .062, .055, .036, .006], 5).color('#F472B6' if k % 2 else '#22D3EE').emit(.75).noao())


def night_city_t(m):
    m.add(cyl(.20, .10, .03, 12).move(0, .05, 0).color('#26306B'), tube([(0, .05, 0), (0, 1.35, 0)], .045, 7).color('#4C5BB8').gloss(.6), rbox(.34, .92, .34, .08, 1).move(0, 1.52, 0).color('#0F1640').gloss(.6))
    for k, c in enumerate((GREEN, GOLD, RED)):
        for r in (0, 90, 180, 270):
            m.add(cyl(.10, .04, .012, 12).rot('x', 90).move(0, 1.26 + k * .26, -.175).rot('y', r).color(c).emit(1.2 if k == 0 else .35).noao())


# ---------------------------------------------------------------- 3. лес монстров

def forest_a(m):
    f = lambda p: smin(np.hypot(p[:, 0] - .25 * np.sin(p[:, 1] * .5), p[:, 2]) - np.interp(p[:, 1], [-.1, .5, 1.5, 4.2, 5.4], [1.35, .95, .78, .62, .9]) - .07 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 7 + p[:, 1]), s_cap(p, (.1, 4.0, 0), (-1.5, 5.6, -.4), .42, .25), .3)
    g = lambda p: smax(f(p) * .8, np.maximum(-p[:, 1] - .1, p[:, 1] - 5.6), .1)
    m.add(sdf(g, (-2.2, -.2, -1.8), (1.9, 5.8, 1.8), .19, 1500).color(lambda v, n: mix(hexc('#4B3226'), hexc('#9A6A46'), smooth(-.8, .8, noise(v, 3.2, 1) + n[:, 1] * .4 - n[:, 2] * .3))).gloss(.1))
    face = lambda v: np.asarray(v, F) @ rotm('y', 40).T
    for s in (-1, 1):   # у дерева есть глаза
        q = face((s * .36, 2.62, -.72))
        m.add(ball(1, 14, 10).scale(.24, .30, .13).rot('y', 40).move(*q).color('#FFE85A').emit(1.15).noao(), ball(1, 10, 8).scale(.07, .21, .06).rot('y', 40).move(*(q + face((-.02, -.02, -.12)))).color('#1B120C').noao())
        m.add(tube([face((s * .10, 2.94, -.80)), face((s * .62, 3.12, -.66))], [.07, .10], 6).color('#3B271C'))
    m.add(prism(np.array([(-.44, .10), (-.22, -.06), (0, .04), (.20, -.08), (.44, .12), (.26, -.24), (0, -.16), (-.26, -.26)], F), .10, .02).rot('y', 40).move(*face((0, 1.92, -.80))).color('#1B120C').noao())
    m.add(lump([(0, 7.0, 0, 1.75), (1.35, 6.4, .5, 1.25), (-1.45, 6.5, -.2, 1.25), (.2, 6.3, -1.2, 1.15), (.3, 8.3, .3, 1.20), (-.3, 6.4, 1.2, 1.2)], .30, 1500, .10, .5, 3.2).color(leaf('#0F5A3C', '#5FE08A')).gloss(.15))


def shroom(m, x, z, h, r, c, dot='#FFF3D6', bend=.0, seed=0, under='#FFE3A8'):
    top = np.array([x + bend, h, z], F)
    m.add(tube(bez((x, -.1, z), (x - bend * .2, h * .5, z), top, n=6), np.linspace(r * .34, r * .22, 6), 9).color('#E9DAC0').shade(1.05, .75).gloss(.2))
    m.add(cyl(r * .86, r * .10, .02, 18, r2=r * .92).move(*(top - [0, r * .02, 0])).color(under).emit(.85).noao())
    cap = lathe([(r * .90, .0), (r, r * .07), (r * .93, r * .30), (r * .70, r * .56), (r * .36, r * .72), (0, r * .77)], 18).color(c).shade(1.12, .85).gloss(.6).emit(.06)
    m.add(cap.move(*top))
    rnd = np.random.default_rng(seed)
    for k in range(7):
        a, t = np.radians(rnd.uniform(150, 300)), rnd.uniform(.25, .9)
        rr = r * t
        y = np.interp(t, [0, .36, .70, .93, 1], [.77, .72, .56, .30, .07]) * r
        o = np.array([np.cos(a) * t, .75, np.sin(a) * t], F)
        o /= np.linalg.norm(o)
        s = r * rnd.uniform(.08, .13)
        b = ball(1, 9, 6).scale(s, s * .4, s).rot('z', -np.degrees(np.arcsin(o[0]))).rot('x', np.degrees(np.arctan2(o[2], o[1])))
        m.add(b.move(*(top + [np.cos(a) * rr, y, np.sin(a) * rr])).color(dot).emit(.55).noao())


def forest_b(m):
    shroom(m, .5, .6, 6.2, 2.1, '#D83A7C', bend=-.3, seed=1)
    shroom(m, -1.2, -.4, 4.0, 1.4, '#8B5CF6', bend=-.2, seed=2, under='#BFF7FF')
    shroom(m, 1.0, -1.1, 2.5, .95, '#F59E0B', bend=.2, seed=3)
    m.add(rock((-.2, .1, -1.4), (.6, .4, .5), '#4A6B52', 4), rock((1.7, .1, .4), (.5, .35, .5), '#4A6B52', 5))


def forest_c(m):
    for x, z, h, r, s in ((.4, .6, 9.6, 1.75, 0), (-1.3, -.2, 7.4, 1.35, 1), (1.4, -.9, 6.0, 1.20, 2), (-.3, -1.5, 4.4, .95, 3)):
        pine(m, x, z, h, r, '#0E5146', '#3FBF8A', n=4, seed=s)


def forest_d(m):
    m.add(tube(bez((0, -.1, 0), (.25, 2.4, 0), (-.1, 4.8, 0), n=6), [1.0, .70, .60, .56, .55, .62], 10).color('#7A5238').shade(1.05, .75).gloss(.1))
    m.add(cyl(1.75, .22, .05, 18).move(0, 3.0, 0).color('#8A5F3E').gloss(.15))
    m.add(cyl(1.30, 1.75, .06, 16, r2=1.42).move(0, 3.95, 0).color('#A9744C').shade(1.08, .8).gloss(.15), lathe([(1.95, 4.75), (1.10, 5.7), (0, 7.0)], 12).color('#B0426B').shade(1.1, .85).gloss(.3))
    for a, y, r in ((18, 4.0, .34), (72, 4.05, .30)):
        d = lambda v, a=a: np.asarray(v, F) @ rotm('y', a).T
        m.add(cyl(r + .08, .10, .02, 16).rot('x', 90).rot('y', a).move(*d((0, y, -1.37))).color('#5B3A26'), cyl(r, .13, .02, 16).rot('x', 90).rot('y', a).move(*d((0, y, -1.38))).color('#FFD98A').emit(1.1).noao())
    for s in (-1, 1):
        m.add(tube([(-.9 + s * .22, 0, -1.55), (-.9 + s * .22, 3.1, -1.30)], .05, 5).color('#5B3A26'))
    for k in range(7):
        m.add(tube([(-1.14, .4 + k * .42, -1.52 + k * .035), (-.66, .4 + k * .42, -1.52 + k * .035)], .04, 5).color('#8A5F3E'))
    m.add(lump([(.9, 6.6, .9, 1.3), (-.8, 6.9, 1.0, 1.35), (.2, 8.0, .8, 1.35), (1.6, 7.4, .2, 1.0)], .30, 900, .10, .5, 3.2).color(leaf('#176B45', '#7BEB92')).gloss(.15))
    m.add(tube([(-1.6, 3.1, -.6), (-1.75, 2.7, -.7)], .03, 5).color('#3B271C'), ball(.20, 10, 8).move(-1.76, 2.5, -.7).color('#FFC96B').emit(1.6).noao(), ball(.75, 10, 8).move(-1.76, 2.5, -.7).color('#FFC96B').halo(.30))


forest_s = bush('#14532D', '#4ADE80', eyes='#FFE85A')


def forest_t(m):
    for x, z, h, r, c in ((0, 0, .55, .34, '#E11D48'), (.34, .18, .34, .22, '#F59E0B'), (-.28, .22, .26, .18, '#A855F7')):
        m.add(cyl(r * .30, h, .02, 8, r2=r * .22).move(x, h / 2, z).color('#F3E3C8'), cyl(r * .84, .03, .01, 12).move(x, h, z).color('#FFE3A8').emit(.8).noao(), lathe([(r * .92, 0), (r, r * .1), (r * .72, r * .52), (0, r * .74)], 12).move(x, h, z).color(c).gloss(.6))
        for a in (.5, 2.2, 4.0):
            m.add(ball(r * .12, 6, 5).move(x + np.sin(a) * r * .62, h + r * .55, z + np.cos(a) * r * .62).color('#FFFFFF').noao())


# ---------------------------------------------------------------- 4. подземелье

CAVE = ('#5B4032', '#B98A66')


def underground_a(m):
    for k, (x, z, h, r) in enumerate(((.3, .7, 10.0, 1.35), (-1.2, .1, 6.8, 1.0), (1.4, -.4, 5.4, .85), (-.2, -1.2, 3.8, .75), (-1.8, -1.2, 2.2, .5))):
        m.add(spike((x, -.1, z), h, r, CAVE[0], k, CAVE[1], 10, .25 * (-1) ** k))
    for k, (x, z, h, a) in enumerate(((-1.0, -1.1, 1.9, -20), (-.6, -1.6, 1.3, 8), (.9, -1.5, 1.6, 20), (1.3, -1.1, 1.0, -8))):
        m.add(shard((x, -.1, z), (x + np.sin(np.radians(a)) * h * .5, h, z - .15), .24, ('#F59E0B', '#A855F7')[k % 2], 6, .4, .95, .65, '#FFF3C4' if k % 2 == 0 else '#F0D9FF', k))


def underground_b(m):
    b = lathe([(1.9, -.1), (1.45, 1.2), (1.15, 3.4), (1.05, 6.0), (1.35, 8.6), (2.1, 11.0), (2.4, 11.8)], 13)
    k = 1 + .16 * noise(b.v, 1.1, 4)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    m.add(facet(b.color(grad((0, '#5B4032'), (6, '#A67A58'), (12, '#5B4032'))), .12, 4).gloss(.12).move(.3, 0, .5))
    for x in (-1.9, -.4):   # строительные леса с фонарями
        for z in (-1.6, -.5):
            m.add(rbox(.16, 5.4, .16, .02, 0).move(x, 2.6, z).color('#8A5F3E'))
    for y in (1.9, 4.2):
        m.add(rbox(1.95, .12, 1.4, .02, 0).move(-1.15, y, -1.05).color('#B07C50').gloss(.15), rbox(1.9, .10, .08, .01, 0).move(-1.15, y + .62, -1.66).color('#8A5F3E'))
        m.add(rbox(.24, .32, .24, .04, 1).move(-1.9, y + .55, -1.62).color('#FFC46B').emit(1.5).noao(), ball(.9, 10, 8).move(-1.9, y + .55, -1.62).color('#FFB24D').halo(.28))
    m.add(rbox(.12, 3.0, .10, .01, 0).rot('z', 32).move(-1.15, 3.0, -1.62).color('#8A5F3E'))


def underground_c(m):
    q = np.array([-.35, .55, -.55], F) / np.linalg.norm([-.35, .55, -.55])
    c = np.array([.1, 2.2, .3], F)
    w = lambda p: 1.0 * noise(p, 1.4, 6) * .16
    f = lambda p: smax(s_ball(p, c, 2.35) + w(p), -(s_ball(p, c + q * 1.05, 1.85)), .08)
    g = sdf(f, (-2.6, -.3, -2.5), (2.8, 4.9, 3.0), .21, 1500)
    d = ln(g.v - (c + q * 1.05))
    g.c = mix(hexc('#E9C9FF'), mix(hexc('#4F382C'), hexc('#A67A58'), smooth(.5, 4.2, g.v[:, 1])), smooth(1.86, 2.02, d))
    m.add(facet(g, .10, 6).gloss(.15))
    rnd = np.random.default_rng(6)
    for k in range(20):   # внутри жеоды — кристаллы
        o = rnd.normal(size=3)
        o = o / np.linalg.norm(o)
        if o @ q > .10:
            o -= q * (o @ q) * 1.5
            o /= np.linalg.norm(o)
        a = c + q * 1.05 + o * 1.92
        m.add(shard(a, a - o * rnd.uniform(.7, 1.25) + q * .25, rnd.uniform(.15, .26), '#A855F7' if k % 3 else '#38BDF8', 6, .45, 1, .75, '#FBE8FF', k))
    for k, (x, z, h) in enumerate(((-2.0, -.8, 1.5), (1.9, -1.2, 2.2))):
        m.add(spike((x, -.1, z), h, .55, CAVE[0], k + 8, CAVE[1], 8))


def underground_d(m):
    m.add(rock((.4, 1.6, .9), (2.5, 2.9, 1.9), '#6B4A38', 7, .12, 13, 9, .16, '#B98A66'), rock((-1.6, .7, .9), (1.1, 1.5, 1.1), '#5B4032', 8, top='#A67A58'), rock((1.9, 4.0, 1.2), (1.1, 1.0, 1.0), '#5B4032', 9, top='#A67A58'))
    m.add(quad(1.9, 2.3).move(-.1, 1.15, -1.20).color('#2A140C').noao(), quad(1.3, 1.5).move(-.1, .85, -1.22).color('#FF9A3D').emit(.55).noao())
    for s in (-1, 1):
        m.add(rbox(.32, 2.6, .36, .04, 1).move(-.1 + s * 1.08, 1.2, -1.35).color('#A9744C').shade(1.05, .8).gloss(.15))
    m.add(rbox(2.9, .36, .42, .05, 1).move(-.1, 2.62, -1.36).color('#B98355').gloss(.15), rbox(.95, .44, .08, .03, 1).move(-.1, 2.62, -1.62).color('#FFD98A').gloss(.3))
    for s in (-1, 1):   # рельсы и вагонетка
        m.add(rbox(.08, .10, 2.2, .01, 0).move(-.1 + s * .42, .02, -2.2).color('#9FB0C9').gloss(.9))
    for k in range(4):
        m.add(rbox(1.3, .07, .20, .01, 0).move(-.1, -.03, -1.5 - k * .5).color('#7A5238'))
    m.add(rbox(1.0, .62, .95, .06, 1).move(-.1, .56, -2.2).color('#64748B').gloss(.6), rbox(1.12, .10, 1.07, .03, 1).move(-.1, .86, -2.2).color('#94A3B8').gloss(.7))
    for k, (x, z) in enumerate(((-.3, -2.35), (.12, -2.0), (-.05, -2.45), (.15, -2.4))):
        m.add(shard((x, .75, z), (x * 1.3, 1.45, z), .17, ('#F59E0B', '#22D3EE')[k % 2], 6, .5, 1, .7, '#FFFFFF', k))


def underground_s(m):
    for k in range(5):
        a = k * 1.35
        h = .9 - .12 * k
        m.add(shard((np.sin(a) * .16, -.05, np.cos(a) * .16), (np.sin(a) * .42, h, np.cos(a) * .42), .10, ('#F59E0B', '#C084FC')[k % 2], 6, .42, 1, .6, '#FFF7E0', k))


def underground_t(m):
    m.add(rock((0, .18, 0), (.46, .34, .40), '#6B4A38', 2, top='#A67A58'), rock((.42, .10, .18), (.24, .20, .22), '#6B4A38', 3, top='#A67A58'))
    m.add(cyl(.10, .05, .01, 10).move(0, .52, 0).color('#3B2C24').gloss(.6), cyl(.085, .20, .02, 10).move(0, .64, 0).color('#FFC46B').emit(1.5).noao(), lathe([(.13, .74), (0, .88)], 10).color('#3B2C24').gloss(.6), ball(.42, 9, 7).move(0, .64, 0).color('#FFB24D').halo(.32))


# ---------------------------------------------------------------- 5. ледяная планета

def ice_a(m):
    for k, (x, z, h, r, a) in enumerate(((.4, .6, 9.6, 1.05, 4), (-.9, .1, 7.2, .85, -9), (1.5, -.3, 5.6, .72, 13), (-1.7, -.7, 3.9, .58, -18), (.4, -1.2, 4.2, .62, 6), (-.6, -1.6, 2.4, .42, -10))):
        m.add(shard((x, -.2, z), (x + np.tan(np.radians(a)) * h * .55, h, z), r, '#5BB3E8', 6, .34, 1, .20, '#EFFBFF', k))
    m.add(lump([(0, -.1, -.4, 1.0), (1.2, -.2, .2, .9), (-1.3, -.2, -.3, .9), (.2, -.3, -1.5, .8)], .22, 300, 0, .4).color('#EAF4FF').gloss(.4))


def ice_b(m):
    m.add(facet(lathe([(2.7, -.2), (2.3, 2.6), (1.7, 5.0), (.7, 6.6), (0, 7.0)], 9).color(grad((0, '#6FB6E6'), (7, '#F2FBFF'))), .12, 3).gloss(.8).move(1.1, 0, 1.6))
    r = 1.72
    f = ball(r, 26, 14)
    f.f = f.f[f.v[f.f].mean(1)[:, 1] > -.05]
    m.add(f.scale(1, .92, 1).move(-.5, 0, -.6).color('#F4FAFF').shade(1.04, .86).gloss(.35))
    for k, y in enumerate((.42, .86, 1.24)):   # швы снежных блоков
        q = np.sqrt(max(r * r - (y / .92) ** 2, .01)) + .012
        m.add(tube([(np.cos(a) * q - .5, y, np.sin(a) * q - .6) for a in np.arange(26) * TAU / 26], .022, 4, closed=True).color('#A9CDEB'))
        for i in range(9):
            a = (i + .5 * (k % 2)) * TAU / 9
            y1 = (.0, .42, .86)[k]
            q1 = np.sqrt(max(r * r - (y1 / .92) ** 2, .01)) + .012
            m.add(tube([(np.cos(a) * q1 - .5, y1, np.sin(a) * q1 - .6), (np.cos(a) * q - .5, y, np.sin(a) * q - .6)], .020, 4, caps=False).color('#A9CDEB'))
    e = lambda v: np.asarray(v, F) @ rotm('y', 38).T + np.array([-.5, 0, -.6], F)
    arch = [(-.62, 0), (.62, 0)] + [(np.cos(a) * .62, .42 + np.sin(a) * .62) for a in np.linspace(0, np.pi, 11)]
    m.add(prism(np.array(arch, F), 1.1, .05).rot('y', 38).move(*e((0, 0, -1.75))).color('#E3F1FD').shade(1.02, .86).gloss(.35))
    m.add(prism(np.array(arch, F) * .72, .06, .0).rot('y', 38).move(*e((0, 0, -2.33))).color('#FFB95A').emit(1.0).noao())
    m.add(tube([(-.5, 1.5, -.6), (-.5, 2.9, -.6)], .04, 6).color('#5B6B8C'), prism(np.array([(0, 0), (.95, .22), (0, .52)], F), .04, .0).move(-.48, 2.34, -.6).color(PINK).gloss(.3))
    m.add(lump([(-2.0, -.2, -1.2, .6), (1.4, -.2, -1.5, .75), (.4, -.3, -2.0, .6)], .2, 160).color('#F2F8FF').gloss(.3))


def ice_c(m):
    for x, z, h, r, s in ((.5, .6, 9.0, 1.7, 0), (-1.2, -.1, 6.8, 1.35, 1), (1.5, -.8, 5.2, 1.10, 2), (-.2, -1.5, 3.8, .90, 3)):
        pine(m, x, z, h, r, '#1D5C74', '#4FA8BE', '#F6FBFF', n=4, seed=s)
    m.add(lump([(0, -.5, 0, 1.1), (1.2, -.5, -.4, .9), (-1.2, -.5, -.3, .9), (-.2, -.5, -1.4, .85)], .24, 220).color('#EEF6FF').gloss(.3))


def ice_d(m):
    b = lathe([(2.5, -.2), (2.1, 1.6), (1.5, 4.0), (.85, 6.4), (.3, 8.0), (0, 8.4)], 11)
    k = 1 + .20 * noise(b.v, .9, 9)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    snow = lambda v, n: mix(mix(hexc('#4E6C96'), hexc('#7FA3CC'), smooth(0, 5, v[:, 1])), hexc('#FFFFFF'), smooth(3.6, 5.2, v[:, 1] + 1.1 * noise(v, 1.8, 2)))
    m.add(facet(b.color(snow), .09, 9).gloss(.25).move(.2, 0, .4))
    side = lambda y: np.interp(y, [0, 1.6, 4.0, 6.4], [2.55, 2.2, 1.62, .95])
    for a, y0, w in ((222, 5.6, .34), (232, 4.9, .26), (213, 4.6, .24)):   # замёрзший водопад
        t = np.radians(a)
        m.add(tube([(np.cos(t) * side(y) + .2, y, np.sin(t) * side(y) + .4) for y in np.linspace(y0, .0, 7)], [w * .5, w * .8, w, w * 1.05, w * 1.1, w * 1.2, w * 1.4], 7).color(grad((0, '#CFF1FF'), (5, '#8FD6FA'))).gloss(1).emit(.22))
    m.add(lump([(-1.5, -.3, -1.6, .8), (0, -.3, -2.0, .7), (1.7, -.3, -1.4, .8)], .2, 160).color('#F2F8FF').gloss(.3))


def ice_s(m):
    m.add(lump([(0, -.02, 0, .40), (.36, -.06, .12, .28), (-.34, -.06, -.08, .30)], .09, 160).color('#F6FBFF').gloss(.35))
    for k in range(4):
        a = k * 1.7 + .4
        m.add(shard((np.sin(a) * .12, .1, np.cos(a) * .12), (np.sin(a) * .36, .86 - .12 * k, np.cos(a) * .36), .085, '#5BC8F5', 6, .42, 1, .35, '#FFFFFF', k))


def ice_t(m):
    for y, r in ((.28, .32), (.72, .23), (1.05, .16)):
        m.add(ball(r, 14, 10).move(0, y, 0).color('#F6FBFF').shade(1.03, .88).gloss(.3))
    for sg in (0, 180):   # лицо с обеих сторон: снеговик виден с любого поворота
        m.add(lathe([(.035, 0), (0, .20)], 7).rot('x', 90).move(0, 1.05, .14).rot('y', sg).color('#FB923C'))
        for s in (-1, 1):
            m.add(ball(.022, 7, 5).move(s * .055, 1.10, .145).rot('y', sg).color('#14101F').noao())
        for y in (.62, .76):
            m.add(ball(.024, 7, 5).move(0, y, .225).rot('y', sg).color('#14101F').noao())
    m.add(cyl(.19, .025, .008, 14).move(0, 1.19, 0).color('#4C1D95'), cyl(.12, .20, .02, 14).move(0, 1.29, 0).color('#6D28D9').gloss(.3), tube([(np.cos(a) * .17, .90, np.sin(a) * .17) for a in np.arange(14) * TAU / 14], .045, 6, closed=True).color(RED))
    for s in (-1, 1):
        m.add(tube([(s * .20, .76, 0), (s * .48, .98, .02), (s * .56, 1.10, .0)], [.022, .018, .008], 5).color('#6B4528'))


# ---------------------------------------------------------------- 6. вулканический город

LAVA = lambda v, n: mix(hexc('#FF4A12'), hexc('#FFD23F'), smooth(-.4, .8, noise(v, 3.0, 5)))


def volcano_a(m):
    prof = [(2.6, -.1), (2.2, 1.6), (1.6, 3.8), (1.05, 5.9), (.82, 6.8), (.92, 7.0), (.72, 6.9), (.55, 6.4), (0, 6.3)]
    b = lathe(prof, 12)
    k = 1 + .14 * noise(b.v, 1.0, 11)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    m.add(facet(b.color(grad((0, '#3A2228'), (4, '#6B3F42'), (7, '#8A5048'))), .12, 11).gloss(.2))
    m.add(cyl(.72, .1, .03, 14).move(0, 6.62, 0).color('#FFB020').emit(1.4).noao())
    side = lambda y: np.interp(y, [0, 1.6, 3.8, 5.9, 6.9], [2.62, 2.24, 1.66, 1.12, .92])
    for a, y1, w, s in ((222, .0, .26, 0), (206, 2.6, .18, 1), (246, 1.6, .20, 2), (262, 3.6, .15, 3)):
        t = np.radians(a)
        ps = [(np.cos(t + .10 * np.sin(y * 1.6 + s)) * side(y), y, np.sin(t + .10 * np.sin(y * 1.6 + s)) * side(y)) for y in np.linspace(6.95, y1, 8)]
        m.add(tube(ps, w * np.array([.6, .7, .8, .9, 1.0, 1.1, 1.2, 1.3]), 7).color(LAVA).emit(1.2).noao())
    for x, y, z, r in ((.1, 7.9, 0, .55), (.5, 8.6, .2, .70), (-.1, 9.4, .4, .85)):
        m.add(ball(r, 10, 8).move(x, y, z).color('#5B3A44').shade(1.2, .7).gloss(.0).emit(.04))
    for x, y, z in ((-.6, 7.7, -.5), (.6, 7.6, -.7), (-.2, 8.4, -.9)):
        m.add(ball(.10, 7, 5).move(x, y, z).color('#FF8A1F').emit(1.8).noao())


def volcano_b(m):
    rnd = np.random.default_rng(12)
    for i in range(-2, 3):   # базальтовые столбы
        for j in range(-2, 3):
            x, z = i * .92 + (j % 2) * .46, j * .80
            if x * x + z * z > 5.2:
                continue
            h = 3.0 + 1.15 * (i + j) + rnd.uniform(-.7, .9) + 2.2
            h = max(h, .8)
            c = lathe([(.50, -.1), (.50, h - .06), (.44, h), (0, h)], 8).rot('y', 15)
            m.add(facet(c.color(grad((0, '#2E1C24'), (h, '#7A5058'))), .10, i * 5 + j + 20).gloss(.25).move(x, 0, z))
            if (i + 2 * j) % 3 == 0:
                m.add(cyl(.26, .05, .02, 6).move(x, h + .02, z).color('#FF8A1F').emit(1.2).noao())
    for k, (x, z, h) in enumerate(((-1.62, -1.02, 2.6), (-.70, -1.85, 1.7), (-2.02, -.02, 3.2))):
        m.add(tube([(x, -.05, z), (x + .04, h * .5, z - .05), (x - .02, h, z)], [.10, .07, .03], 5).color('#FF7A1F').emit(1.5).noao())


def volcano_c(m):
    FIRE = ('#FF8A1F', '#FFB347', '#FFD23F')
    tower(m, .2, .3, 3.2, 3.0, 6.2, '#4A2A32', '#7A4A4A', 21, win=FIRE, lit=.75, off='#1E0F12', gx=1.05, gy=1.5, ww=.42, wh=.74)
    for x, z in ((-1.4, -1.2), (1.8, -1.2), (-1.4, 1.8)):
        m.add(lathe([(.34, 6.1), (.30, 7.0), (0, 8.2)], 6).move(x, 0, z).color('#7A4A4A').gloss(.3))
    for x, z, h in ((.9, .9, 9.6), (-.3, 1.0, 8.6)):
        m.add(cyl(.48, h - 5.4, .05, 14, r2=.40).move(x, 5.4 + (h - 5.4) / 2, z).color('#5B343A').shade(1.05, .8).gloss(.2), cyl(.52, .24, .04, 14).move(x, h, z).color('#8A5A52'), cyl(.36, .10, .02, 12).move(x, h + .12, z).color('#FF8A1F').emit(1.6).noao(), ball(1.0, 10, 8).move(x, h + .5, z).color('#FF6A1F').halo(.32))
    arch = [(-.62, 0), (.62, 0)] + [(np.cos(a) * .62, 1.1 + np.sin(a) * .62) for a in np.linspace(0, np.pi, 9)]
    m.add(prism(np.array(arch, F) * 1.18, .16, .03).move(.2, -.05, -1.26).color('#7A4A4A'), prism(np.array(arch, F), .06, .0).move(.2, 0, -1.37).color('#FF7A1F').emit(1.15).noao())
    for k in range(4):
        m.add(rbox(.07, 1.6, .06, .01, 0).move(-.22 + k * .28, .80, -1.42).color('#2A1418'))


def volcano_d(m):
    R = rotm('y', 40)
    f = lambda q: smin(smin(s_ell(q, (0, 3.6, .3), (1.35, 1.15, 1.45)), s_cap(np.stack([q[:, 0] * .9, q[:, 1], q[:, 2]], 1), (0, 3.1, -.6), (0, 2.55, -2.1), .88, .52), .35), s_cap(np.stack([np.abs(q[:, 0]), q[:, 1], q[:, 2]], 1), (.75, 4.2, -.6), (.95, 4.0, .5), .34, .30), .25)

    def g(p):
        q = p @ R     # в систему черепа
        a = np.abs(q[:, 0])
        e = np.stack([a, q[:, 1], q[:, 2]], 1)
        d = smax(f(q), .42 - ln(e - np.array([.66, 3.78, -1.02], F)), .06)
        return smax(d, .17 - ln(e - np.array([.24, 2.92, -2.55], F)), .04)
    m.add(facet(sdf(g, (-2.6, 1.4, -2.9), (2.8, 5.2, 2.6), .17, 1900).color(lambda v, n: mix(hexc('#B79A86'), hexc('#FFF1DC'), smooth(-.6, .7, n[:, 1]))), .06, 3).gloss(.25))
    P = lambda *v: np.asarray(v, F) @ R.T
    for s in (-1, 1):
        m.add(ball(.27, 11, 8).move(*P(s * .64, 3.74, -.98)).color('#FF7A1F').emit(1.9).noao(), ball(.8, 10, 8).move(*P(s * .66, 3.76, -1.1)).color('#FF6A1F').halo(.35))
        m.add(tube([P(*q) for q in bez((s * .85, 4.45, .5), (s * 1.9, 5.6, 1.0), (s * 1.7, 6.9, .2), n=9)], [.36, .35, .33, .30, .26, .21, .15, .08, .01], 9).color(lambda v, n: mix(hexc('#6B4A42'), hexc('#E9C9A0'), smooth(4.4, 6.8, v[:, 1]))).gloss(.4))
        for k in range(4):   # зубы
            a = P(s * (.62 - k * .10), 2.38 - k * .02, -1.05 - k * .40)
            m.add(lathe([(0, -.46), (.10, -.10), (.13, .06)], 7).move(*a).color('#FFF7E8').gloss(.5))
    m.add(rock((0, .5, .2), (2.5, 1.5, 2.1), '#4A2A30', 13, .12, 12, 8, .16, '#7A4E50'), rock((-1.6, .2, -1.5), (.9, .6, .8), '#3A2228', 14, top='#6B3F42'))
    m.add(tube([(-1.9, .35, -1.3), (-1.0, .95, -1.75), (.2, .75, -1.95), (1.1, .4, -1.8)], [.05, .10, .09, .04], 6).color('#FF7A1F').emit(1.4).noao())


def volcano_s(m):
    m.add(rock((0, .16, 0), (.46, .36, .42), '#3A2228', 5, top='#6B3F42'), rock((.40, .08, .20), (.26, .20, .24), '#3A2228', 6, top='#6B3F42'), rock((-.34, .10, -.16), (.28, .24, .26), '#3A2228', 7, top='#6B3F42'))
    for a in (.4, 2.6, 4.4):
        m.add(tube([(np.sin(a) * .20, .46, np.cos(a) * .20), (np.sin(a) * .40, .30, np.cos(a) * .40), (np.sin(a + .2) * .46, .06, np.cos(a + .2) * .46)], [.02, .045, .03], 5).color('#FF7A1F').emit(1.5).noao())


def volcano_t(m):
    m.add(cyl(.22, .10, .03, 12).move(0, .05, 0).color('#4A2A32'), cyl(.075, .90, .02, 9, r2=.06).move(0, .50, 0).color('#5B343A').gloss(.4), lathe([(.06, .92), (.26, 1.10), (.30, 1.18), (.24, 1.17), (0, 1.08)], 12).color('#8A5A52').gloss(.5))
    m.add(flame_big((0, 1.10, 0), .72, .19), flame_big((.10, 1.10, .04), .42, .11, bend=.12), flame_big((-.09, 1.10, -.05), .46, .12, bend=-.12), ball(.62, 10, 8).move(0, 1.4, 0).color('#FF8A1F').halo(.30))


# ---------------------------------------------------------------- 7. подводный мир

def coral(m, a, d, L, r, depth, col, tip, rnd):
    d = d / np.linalg.norm(d)
    e = a + d * L
    mid = (a + e) / 2 + rnd.uniform(-.10, .10, 3) * L
    m.add(tube(bez(a, mid, e, n=4), np.linspace(r, r * .72, 4), 7).color(mix(hexc(tip), hexc(col), min(depth / 3, 1.))).gloss(.35).emit(.10))
    if depth == 0:
        m.add(ball(r * 1.05, 8, 6).move(*e).color(tip).gloss(.5).emit(.35).noao())
        return
    for k in range(2 if depth > 2 else 3):
        q = d + np.array([rnd.uniform(-.9, .9), rnd.uniform(-.05, .5), rnd.uniform(-.6, .6)], F)
        coral(m, e, q, L * rnd.uniform(.62, .80), r * .70, depth - 1, col, tip, rnd)


def underwater_a(m):
    coral(m, np.array([.2, -.1, .3], F), np.array([0, 1, 0], F), 2.4, .46, 3, '#E11D74', '#FFB3D1', np.random.default_rng(3))
    coral(m, np.array([-1.3, -.1, -.6], F), np.array([-.1, 1, 0], F), 1.2, .26, 2, '#EA580C', '#FED7AA', np.random.default_rng(8))
    m.add(rock((.3, .1, .2), (1.5, .6, 1.2), '#4F7480', 3, top='#9CC4C4'), rock((-1.4, .0, -.8), (.8, .45, .7), '#4F7480', 4, top='#9CC4C4'))


def underwater_b(m):
    rnd = np.random.default_rng(4)
    m.add(rock((.5, .6, .6), (1.7, 1.7, 1.4), '#466A78', 5, top='#8FBFC2'), rock((-1.2, .2, -.4), (1.0, .8, .9), '#466A78', 6, top='#8FBFC2'), rock((1.3, .1, -1.3), (.8, .5, .7), '#466A78', 7, top='#8FBFC2'))
    for k, (x, z, h) in enumerate(((-.5, .6, 9.6), (.5, -.6, 8.2), (-1.4, -.5, 6.6), (1.5, .4, 8.8), (.1, -1.5, 5.4), (-1.9, .6, 7.8), (1.2, -1.5, 4.2))):
        t = np.linspace(0, 1, 11)
        p = np.stack([x + .34 * np.sin(t * 7 + k) * t ** .5, t * h, z + .20 * np.cos(t * 6 + k) * t ** .5], 1)
        m.add(tube(p, .20 * np.sin(np.pi * np.clip(t * .86 + .10, 0, 1)) ** .6 + .02, 6).scale(1, 1, .45, at=(x, 0, z)).color(grad((0, '#0B5C45'), (h, '#8BE86A'))).gloss(.4).emit(.06))
    for k in range(7):
        m.add(ball(rnd.uniform(.08, .20), 9, 7).move(rnd.uniform(-1.8, 1.6), rnd.uniform(2, 9), rnd.uniform(-1.9, -.9)).color('#D6FBFF').halo(.55))


def underwater_c(m):
    pts = []
    for k in range(11):   # спиральная раковина-домик
        a, r = -2.2 + k * .80, 1.95 * .86 ** k
        pts.append((np.cos(a) * r * .42 + .1, 1.55 + k * .47 + (1 - .86 ** k) * .4, np.sin(a) * r * .42 + .1, r))
    f = lump(pts, .23, 1500, 0, .16)
    f.color(lambda v, n: mix(mix(hexc('#E0568C'), hexc('#FFD6E5'), smooth(-.5, .7, n[:, 1])), hexc('#FFF6EA'), smooth(.2, .7, np.sin(v[:, 1] * 6.5 + np.arctan2(v[:, 0], v[:, 2]) * 1.0)) * .7)).gloss(.75)
    m.add(f)
    R = lambda *v: np.asarray(v, F) @ rotm('y', 36).T + np.array([.1, 0, .1], F)
    arch = [(-.52, 0), (.52, 0)] + [(np.cos(a) * .52, .85 + np.sin(a) * .52) for a in np.linspace(0, np.pi, 9)]
    m.add(prism(np.array(arch, F) * 1.2, .30, .04).rot('y', 36).move(*R(0, -.02, -2.28)).color('#FFE3B8').gloss(.4), prism(np.array(arch, F), .06, 0).rot('y', 36).move(*R(0, 0, -2.46)).color('#0E7490').emit(.35).noao(), ball(.07, 8, 6).move(*R(.30, .72, -2.52)).color(GOLD).gloss(.9))
    for x, y, r in ((-1.0, 2.35, .30), (.95, 2.7, .26), (-.2, 3.55, .24)):
        z = -np.sqrt(max(1.95 ** 2 - x * x, .2)) * (1 - max(y - 2.2, 0) * .16)
        m.add(cyl(r + .08, .16, .03, 14).rot('x', 90).rot('y', 36).move(*R(x, y, z)).color(GOLD).gloss(.8), cyl(r, .20, .03, 14).rot('x', 90).rot('y', 36).move(*R(x, y, z - .01)).color('#8FF3FF').emit(1.0).noao())
    m.add(rock((1.9, .1, -1.1), (.7, .5, .6), '#4F7480', 8, top='#9CC4C4'))
    coral(m, np.array([-1.9, -.1, -.4], F), np.array([-.1, 1, 0], F), .8, .16, 2, '#F59E0B', '#FEF3C7', np.random.default_rng(12))


def underwater_d(m):
    C = '#B9D0CC'
    for x, z, h, a in ((-1.4, -.4, 5.6, 0), (.2, -.4, 5.6, 0), (1.7, .2, 3.4, 4), (.6, 1.6, 6.6, 0)):   # развалины затонувшего храма
        P = [cyl(.62, .30, .05, 14).move(0, .12, 0), cyl(.44, h - .5, .03, 14, r2=.38).move(0, h / 2, 0), cyl(.60, .28, .05, 14).move(0, h - .1, 0)]
        for k in range(5):
            t = np.radians(190 + k * 20)
            P.append(tube([(np.cos(t) * .44, .4, np.sin(t) * .44), (np.cos(t) * .385, h - .3, np.sin(t) * .385)], .035, 4, caps=False))
        for i, p in enumerate(P):
            m.add(p.rot('z', a).move(x, 0, z).color(C if i < 3 else '#8FB0AE').gloss(.2))
    m.add(rbox(2.9, .55, 1.1, .08, 1, sub=.8).move(-.6, 5.95, -.4).color('#C7DCD6').shade(1.05, .85).gloss(.2), gable(2.6, .8, 1.0, '#C7DCD6', (-.6, 6.2, -.4), .1))
    m.add(cyl(.42, 1.8, .03, 14).rot('z', 84).rot('y', 24).move(.4, .35, -1.7).color(C).gloss(.2), rock((-1.9, .0, -1.3), (.7, .4, .6), '#4F7480', 9, top='#9CC4C4'))
    coral(m, np.array([1.9, -.1, -1.1], F), np.array([.1, 1, 0], F), .95, .20, 2, '#DB2777', '#FBCFE8', np.random.default_rng(6))
    m.add(prism(star(5, .26, .5), .08, .02).move(-.6, 6.62, -.86).color(GOLD).gloss(.9))


def underwater_s(m):
    m.add(cyl(.24, .16, .05, 12, r2=.28).move(0, .08, 0).color('#7C3AED').gloss(.4))
    for k in range(13):
        a, r = k * 2.4, .055 * np.sqrt(k)
        q = np.array([np.sin(a) * r, .15, np.cos(a) * r], F)
        o = np.array([np.sin(a) * r * 1.9, .62 - r * .5, np.cos(a) * r * 1.9], F)
        m.add(tube(bez(q, (q + o) / 2 + [0, .06, 0], o, n=4), [.040, .036, .032, .036], 6).color('#F472B6' if k % 2 else '#FBCFE8').gloss(.5).emit(.18), ball(.044, 7, 5).move(*o).color('#FDF2F8').emit(.6).noao())


def underwater_t(m):
    for s, a in ((1, 0), (-1, -58)):
        n = 9
        b = lathe([(.02, .0), (.30, .05), (.44, .14), (.47, .18)], 18)
        t = np.arctan2(b.v[:, 0], b.v[:, 2])
        b.v[:, 1] += .018 * np.cos(t * n) * np.hypot(b.v[:, 0], b.v[:, 2]) / .47
        b2 = b.copy()
        b2.n = -b2.n
        b2.f = b2.f[:, ::-1]
        b2.v[:, 1] += .012
        for q, c in ((b, '#E879A8'), (b2, '#FFE9F1')):
            if s < 0:
                q.scale(1, -1, 1)
                q.f = q.f[:, ::-1]
                q.move(0, .36, 0).rot('x', a, (0, .18, -.42))
            m.add(q.color(c).gloss(.7))
    m.add(ball(.15, 14, 10).move(0, .20, .04).color('#FFFFFF').gloss(1).emit(.45).noao())


# ---------------------------------------------------------------- 8. космическая станция

HULL, HULL2 = '#C9D2EC', '#7C87B3'


def space_a(m):
    for y, r, h, c in ((1.0, 1.75, 2.1, HULL2), (3.4, 1.25, 2.9, HULL), (6.6, 1.05, 2.4, HULL), (8.6, .75, 1.7, HULL2)):
        m.add(cyl(r, h, .12, 20).move(0, y, 0).color(c).shade(1.08, .75).gloss(.65))
    m.add(tube([(np.cos(a) * 1.85, 5.1, np.sin(a) * 1.85) for a in np.arange(30) * TAU / 30], .52, 12, closed=True).color(HULL).shade(1.06, .75).gloss(.7))
    for i in range(12):
        a = np.radians(165 + i * 11.5)
        o = np.array([np.cos(a), 0, np.sin(a)], F)
        m.add(ball(1, 9, 6).scale(.16, .16, .08).rot('y', np.degrees(np.arctan2(o[0], o[2]))).move(*(o * 2.35 + [0, 5.1, 0])).color('#8FE9FF' if i % 3 else '#FFD98A').emit(1.2).noao())
    for y, r in ((2.1, 1.77), (7.85, 1.07)):
        neon(m, [(np.cos(a) * r, y, np.sin(a) * r) for a in np.arange(24) * TAU / 24], '#5CC8FF', .06, 1.5, True)
    for i in range(5):
        a = np.radians(185 + i * 20)
        m.add(quad(.34, .85).move(0, 0, -1.262).rot('y', 85 - i * 20).move(0, 3.6, 0).color('#8FE9FF').emit(.9).noao())
    m.add(tube([(0, 9.4, 0), (0, 11.6, 0)], [.08, .03], 6).color(HULL2).gloss(.8), ball(.14, 9, 7).move(0, 11.65, 0).color(RED).emit(1.8).noao())
    m.add(lathe([(0, 0), (.6, .10), (1.0, .38), (1.05, .42)], 18).rot('x', -58).rot('y', 36).move(-.55, 9.7, -.6).color('#EEF2FF').gloss(.7), ball(.10, 8, 6).move(-.95, 10.2, -1.15).color('#5CC8FF').emit(1.4).noao())


def space_b(m):
    m.add(cyl(.95, .5, .10, 16).move(0, .2, 0).color(HULL2).gloss(.6), cyl(.26, 7.6, .04, 12, r2=.18).move(0, 4.0, 0).color(HULL).gloss(.7), ball(.42, 14, 10).move(0, 7.9, 0).color(HULL2).gloss(.8), ball(.15, 8, 6).move(0, 8.45, 0).color('#5CFF9C').emit(1.6).noao())
    for y, a in ((3.6, 0), (6.4, 0)):   # солнечные батареи
        for s in (-1, 1):
            P = [rbox(2.0, .08, 1.75, .02, 0).color(HULL).gloss(.6)]
            for i in range(4):
                for j in range(3):
                    P.append(flat(quad(.42, .50)).move(-.72 + i * .48, .050, -.56 + j * .56).color(('#2446B8', '#2F5AD8')[(i + j) % 2]).gloss(1).emit(.30).noao())
            for p in P:
                m.add(p.rot('x', -34).rot('y', 8 * s).move(s * 1.32, y, -.18))
        m.add(rbox(2.9, .10, .10, .02, 0).move(0, y, -.10).color(HULL2).gloss(.6))
    m.add(rbox(1.1, .9, .9, .08, 1).move(1.3, .4, .8).color(HULL2).gloss(.5), quad(.5, .3).move(1.3, .5, .33).color('#5CFF9C').emit(1.0).noao())


def space_c(m):
    m.add(cyl(2.0, .40, .10, 22).move(0, .12, 0).color('#4A5278').gloss(.5))
    neon(m, [(np.cos(a) * 1.9, .36, np.sin(a) * 1.9) for a in np.arange(24) * TAU / 24], '#FFD447', .06, 1.3, True)
    m.add(lathe([(.42, .9), (.72, 1.2), (1.02, 2.6), (1.08, 4.4), (.96, 6.2), (.62, 7.9), (.22, 9.2), (0, 9.7)], 20).color(lambda v, n: np.where((v[:, 1] > 7.4)[:, None], hexc(RED), np.where((np.abs(v[:, 1] - 2.9) < .34)[:, None], hexc(V), hexc('#F1F4FF')))).shade(1.04, .82).gloss(.75))
    m.add(cyl(.55, .5, .08, 16, r2=.40).move(0, .80, 0).color('#3A4166').gloss(.8), cyl(.42, .06, .02, 14).move(0, .54, 0).color('#FFB347').emit(1.3).noao())
    fin = np.array([(0, 0), (1.05, -.9), (1.05, .2), (.25, 2.0), (0, 2.0)], F)
    for a in (35, 125, 215, 305):
        for q in (prism(fin, .14, .03), prism(fin * [-1, 1], .14, .03).rot('y', 180)):
            m.add(q.move(.82, 1.35, 0).rot('y', a).color(RED).gloss(.6))
    for y, r, x in ((5.3, .36, 1.05), (3.95, .26, 1.08)):
        d = np.array([-.70, 0, -.71], F)
        m.add(cyl(r + .10, .14, .03, 16).rot('x', 90).rot('y', 45).move(*(d * x + [0, y, 0])).color(GOLD).gloss(.9), cyl(r, .20, .03, 16).rot('x', 90).rot('y', 45).move(*(d * (x + .01) + [0, y, 0])).color('#8FE9FF').emit(.9).noao())
    m.add(rbox(.30, 7.2, .30, .03, 0).move(1.75, 3.6, 1.2).color('#7C87B3').gloss(.5))   # заправочная мачта
    for y in (3.0, 5.6):
        m.add(rbox(1.0, .16, .16, .02, 0).rot('y', 34).move(1.25, y, .9).color('#7C87B3'))
    m.add(ball(.14, 8, 6).move(1.75, 7.3, 1.2).color(RED).emit(1.8).noao())


def space_d(m):
    m.add(cyl(2.15, .70, .12, 26).move(0, .28, 0).color(HULL2).shade(1.05, .8).gloss(.6), cyl(1.98, .10, .03, 26).move(0, .66, 0).color('#3E7A4C').gloss(.1))
    neon(m, [(np.cos(a) * 2.16, .52, np.sin(a) * 2.16) for a in np.arange(28) * TAU / 28], '#5CFF9C', .05, 1.4, True)
    # Оранжерея под куполом.
    for x, z, h, r, c in ((-.5, -.3, 1.6, .68, ('#15803D', '#86EFAC')), (.75, .3, 2.1, .74, ('#0F766E', '#7FF0D0')), (.4, -1.0, 1.0, .46, ('#4D7C0F', '#D9F99D')), (-1.1, .7, 1.2, .52, ('#15803D', '#A7F3D0'))):
        m.add(tube([(x, .6, z), (x, h, z)], .09, 6).color('#7A5238'), lump([(x, h + r * .6, z, r), (x + r * .5, h + r * .2, z, r * .65), (x - r * .5, h + r * .25, z - .1, r * .65)], .2, 200, .03, .2, 6).color(leaf(*c)).gloss(.2))
    f = ball(2.02, 24, 14)
    f.f = f.f[f.v[f.f].mean(1)[:, 1] > .0]
    m.add(f.scale(1, 1.25, 1).move(0, .66, 0).color('#BFF3FF').halo(.20))
    for a in range(0, 180, 45):
        t = np.linspace(0, np.pi, 15)
        m.add(tube(np.stack([np.cos(t) * 2.03, np.sin(t) * 2.53 + .66, t * 0], 1), .045, 5, caps=False).rot('y', a + 12).color('#EEF2FF').gloss(.8))
    m.add(tube([(np.cos(a) * 1.72, 1.98, np.sin(a) * 1.72) for a in np.arange(24) * TAU / 24], .045, 5, closed=True).color('#EEF2FF').gloss(.8), ball(.16, 9, 7).move(0, 3.25, 0).color('#5CC8FF').emit(1.5).noao())


def space_s(m):
    m.add(rbox(.62, .56, .62, .06, 1).move(0, .28, 0).color('#5B658F').gloss(.5), rbox(.66, .10, .66, .03, 1).move(0, .52, 0).color('#8A94BD').gloss(.6))
    for r in (0, 90, 180, 270):
        m.add(quad(.30, .16).move(0, .28, -.315).rot('y', r).color('#5CC8FF' if r % 180 else '#FFD447').emit(1.1).noao())
    m.add(cyl(.16, .42, .04, 12).move(.44, .21, .26).color('#FF9F43').gloss(.5), cyl(.165, .06, .01, 12).move(.44, .28, .26).color('#F8FAFC'))


def space_t(m):
    m.add(cyl(.26, .12, .04, 14).move(0, .06, 0).color('#5B658F').gloss(.6), tube([(0, .1, 0), (0, 1.25, 0)], [.05, .035], 7).color('#C9D2EC').gloss(.8), ball(.12, 11, 8).move(0, 1.34, 0).color('#5CFF9C').emit(1.6).noao(), ball(.44, 10, 8).move(0, 1.34, 0).color('#5CFF9C').halo(.30))
    m.add(lathe([(0, 0), (.16, .03), (.27, .11), (.28, .12)], 14).rot('x', -50).move(0, .80, -.05).color('#EEF2FF').gloss(.7))


# ---------------------------------------------------------------- 9. кристальная галактика

def crystal_galaxy_a(m):
    C = (('#A21CAF', '#FFD9FB'), ('#6D28D9', '#DDD6FE'), ('#DB2777', '#FFE4F1'), ('#0E7FB8', '#CFFAFE'))
    for k, (x, z, h, r, a) in enumerate(((.3, .6, 10.2, 1.0, 3), (-1.0, .2, 7.4, .82, -10), (1.5, -.1, 6.4, .74, 13), (-1.9, -.7, 4.2, .52, -20), (.5, -1.2, 4.8, .60, 8), (-.6, -1.6, 2.9, .44, -9), (1.7, -1.5, 2.3, .36, 18))):
        m.add(shard((x, -.2, z), (x + np.tan(np.radians(a)) * h * .5, h, z), r, C[k % 4][0], 6, .28, 1, .38, C[k % 4][1], k))
    m.add(ball(2.2, 12, 9).move(0, .8, -.6).color('#E879F9').halo(.18))


def isle(m, at, r, h, col, grass, seed):
    b = lathe([(0, -h), (r * .34, -h * .62), (r * .74, -h * .24), (r, -.04), (r * .96, .06), (0, .10)], 11)
    k = 1 + .14 * noise(b.v, 1.6, seed)
    b.v[:, 0] *= k
    b.v[:, 2] *= k
    m.add(facet(b.color(lambda v, n: mix(mix(hexc('#3B1B5C'), hexc(col), smooth(-h, 0, v[:, 1])), hexc(grass), smooth(.35, .7, n[:, 1]))), .10, seed).gloss(.2).move(*at))


def crystal_galaxy_b(m):
    isle(m, (.3, 4.2, .4), 1.9, 3.0, '#8656AC', '#F0A6E8', 1)
    isle(m, (-1.4, 2.0, -.9), 1.0, 1.6, '#8656AC', '#F0A6E8', 2)
    isle(m, (1.5, 6.6, .9), .95, 1.4, '#8656AC', '#F0A6E8', 3)
    for k, (x, y, z, h, r, a) in enumerate(((.2, 4.2, .6, 3.2, .46, -4), (1.1, 4.2, .2, 2.1, .36, 14), (-.6, 4.2, .2, 1.8, .34, -14), (.3, 4.2, -.7, 1.1, .24, 5), (-1.4, 2.0, -.9, 1.5, .28, -6), (-1.0, 2.0, -1.2, .8, .18, 12), (1.5, 6.6, .9, 1.6, .30, 5))):
        m.add(shard((x, y, z), (x + np.sin(np.radians(a)) * h * .5, y + h, z), r, ('#DB2777', '#7C3AED', '#0891B2')[k % 3], 6, .36, 1, .45, '#FFF0FB', k))
    for x, y, z, l in ((.3, 1.3, .4, 1.6), (-1.4, .5, -.9, .9)):
        m.add(lathe([(0, y), (.34, y + l * .5), (.62, y + l)], 10).move(x, 0, z).color('#E879F9').halo(.35))


def crystal_galaxy_c(m):
    t = np.linspace(np.pi, 0, 12)   # арка из сросшихся кристаллов
    rnd = np.random.default_rng(5)
    for k, a in enumerate(t):
        p = np.array([np.cos(a) * 2.0, .4 + np.sin(a) * 5.6, .2], F)
        d = np.array([np.cos(a), np.sin(a) * .9 + .12, 0], F)
        w = 1.5 + rnd.uniform(-.1, .5) + .5 * np.sin(a)
        m.add(shard(p - d * w * .45, p + d * w * .75 + [0, 0, rnd.uniform(-.2, .2)], .46, ('#7C3AED', '#DB2777', '#A21CAF')[k % 3], 6, .42, 1, .40, '#FFE4FB', k))
        if 0 < k < 11 and k % 2:
            m.add(shard(p - d * .4, p - d * .4 - [0, 1.1, 0], .14, '#22D3EE', 5, .7, 1, .9, '#ECFEFF', k + 20))
    for x in (-2.0, 2.0):
        m.add(rock((x, .1, .1), (.9, .6, .9), '#5B2F7E', 4 + int(x), top='#B07AD8'))
    m.add(ball(1.6, 12, 10).scale(1, 1.6, .5).move(0, 2.6, .3).color('#A78BFA').halo(.22))


def crystal_galaxy_d(m):
    m.add(tube(bez((.2, -.1, .2), (-.3, 2.0, .2), (.2, 3.9, .1), n=7), [.62, .48, .40, .36, .34, .34, .38], 8).color('#4C1D95').shade(1.2, .8).gloss(.6))
    for a, e in ((-1.1, (-1.5, 5.2, -.4)), (.9, (1.6, 5.0, .2)), (0, (.0, 5.9, .6)), (.3, (.6, 5.0, -1.2))):
        m.add(tube(bez((.2, 3.6, .1), ((e[0] + .2) / 2, 4.3, e[2] / 2), e, n=5), [.30, .24, .19, .15, .11], 7).color('#5B21B6').gloss(.6))
    rnd = np.random.default_rng(7)
    for cx, cy, cz, n, L in ((-1.5, 5.4, -.4, 9, 1.5), (1.6, 5.2, .2, 9, 1.5), (0, 6.4, .6, 11, 1.8), (.6, 5.2, -1.2, 9, 1.4)):
        for k in range(n):   # листва — веер кристаллов
            y = 1 - 1.35 * (k + .5) / n
            a = k * 2.39996
            o = np.array([np.cos(a) * np.sqrt(max(1 - y * y, 0)), y, np.sin(a) * np.sqrt(max(1 - y * y, 0))], F)
            if o @ VIEW > .55:
                continue
            c = np.array([cx, cy, cz], F)
            m.add(shard(c + o * .15, c + o * L * rnd.uniform(.8, 1.1), .27, ('#F472B6', '#E879F9', '#C084FC')[k % 3], 5, .55, 1, .45, '#FFF0FB', k))
    m.add(rock((.3, .0, .2), (1.2, .5, 1.1), '#5B2F7E', 9, top='#B07AD8'))


def crystal_galaxy_s(m):
    for k in range(6):
        a = k * 1.1
        h = 1.0 - .11 * k
        m.add(shard((np.sin(a) * .12, -.05, np.cos(a) * .12), (np.sin(a) * .46, h, np.cos(a) * .46), .10, ('#E879F9', '#818CF8', '#22D3EE')[k % 3], 6, .42, 1, .55, '#FFFFFF', k))


def crystal_galaxy_t(m):
    m.add(tube(bez((0, 0, 0), (.08, .4, 0), (0, .78, .02), n=5), .032, 6).color('#7C3AED'))
    for k in range(7):
        a = k * TAU / 7
        d = np.array([np.sin(a), 0, np.cos(a)], F)
        m.add(shard(np.array([0, .78, .02]) + d * .04, np.array([0, .90, .02]) + d * .34, .075, '#F472B6', 5, .5, 1, .55, '#FFF0FB', k))
    m.add(ball(.10, 10, 8).move(0, .84, .02).color('#FFF3B0').emit(1.6).noao(), ball(.42, 9, 7).move(0, .84, .02).color('#F9A8D4').halo(.28))
    for a in (.6, 3.4):
        m.add(tube(bez((0, .1, 0), (np.sin(a) * .22, .34, np.cos(a) * .22), (np.sin(a) * .40, .20, np.cos(a) * .40), n=5), [.02, .045, .05, .035, .005], 5).color('#A78BFA').gloss(.5))


# ---------------------------------------------------------------- 10. бесконечность

VOID, RUNE = '#2A1650', '#FFD447'


def infinity_a(m):
    m.add(facet(lathe([(1.9, -.1), (1.8, .5), (1.35, .7), (1.18, 8.6), (.62, 10.4), (0, 10.6)], 6).rot('y', 15).color(grad((0, '#1B0D38'), (10, '#4B2C86'))), .10, 2).gloss(.75))
    glyph = ([(-.3, .3), (.3, .3), (0, -.3)], [(-.3, -.3), (-.3, .3), (.3, .3)], [(-.3, 0), (.3, 0), (0, .35), (0, -.35)], [(-.3, .3), (.3, -.3)], [(0, .35), (-.3, 0), (0, -.35), (.3, 0), (0, .35)])
    for side, a in ((0, 15), (1, 75)):
        for k in range(5):   # светящиеся руны
            y = 1.7 + k * 1.45
            r = np.interp(y, [.7, 8.6], [1.35, 1.18]) * np.cos(np.pi / 6) + .03
            g = glyph[(k * 2 + side) % 5]
            m.add(tube([np.array([x, y + q, -r], F) @ rotm('y', a).T for x, q in g], .055, 5).color(RUNE if (k + side) % 2 else '#67E8F9').emit(1.6).noao())
    m.add(ball(.30, 12, 9).move(0, 11.3, 0).color('#FFF3B0').emit(1.8).noao(), ball(1.1, 10, 8).move(0, 11.3, 0).color(GOLD).halo(.35))


def infinity_b(m):
    for k in range(3):
        m.add(cyl(2.1 - k * .42, .34, .05, 6).rot('y', 30).move(0, .12 + k * .30, 0).color(('#2A1650', '#3B2170', '#4B2C86')[k]).gloss(.7))
    R = rotm('y', 40)
    P = lambda *v: np.asarray(v, F) @ R.T + np.array([0, 3.6, 0], F)
    a = np.arange(40) * TAU / 40
    m.add(tube([P(np.cos(t) * 2.3, np.sin(t) * 2.3, 0) for t in a], .30, 9, closed=True).color(GOLD).shade(1.1, .8).gloss(.95).emit(.12))
    for k in range(8):
        t = k * TAU / 8
        m.add(ball(.20, 9, 7).move(*P(np.cos(t) * 2.3, np.sin(t) * 2.3, -.24)).color('#67E8F9').emit(1.5).noao())
    m.add(cyl(2.05, .06, .01, 34).rot('x', 90).rot('y', 40).move(0, 3.6, 0).color('#4C1D95').emit(.55).noao())
    for k in range(4):
        u = np.linspace(0, 1, 13)
        t = k * TAU / 4 + u * 2.6
        m.add(tube([P(np.cos(q) * 2.0 * (1 - w * .94), np.sin(q) * 2.0 * (1 - w * .94), -.08) for q, w in zip(t, u)], .13 * (1 - u * .8), 6).color(('#E879F9', '#67E8F9')[k % 2]).emit(1.5).noao())
    m.add(ball(2.5, 14, 10).scale(1, 1, .4).rot('y', 40).move(0, 3.6, 0).color('#A855F7').halo(.22))


def infinity_c(m):
    m.add(facet(lathe([(1.5, -.1), (1.4, .4), (.72, .8), (.52, 3.0), (.70, 5.2), (1.05, 5.6), (1.0, 5.8), (0, 5.85)], 8).color(grad((0, '#1B0D38'), (6, '#5B3AA0'))), .08, 3).gloss(.7))
    n = 44
    t = np.arange(n) * TAU / n
    d = 1 + np.sin(t) ** 2
    p = np.stack([2.05 * np.cos(t) / d, 2.05 * np.sin(t) * np.cos(t) / d * 1.5, .34 * np.sin(t)], 1).astype(F) @ rotm('y', 40).T + np.array([0, 7.6, 0], F)
    m.add(tube(p, .34, 10, closed=True).color(GOLD).shade(1.15, .78).gloss(1).emit(.18))
    for y, r, c in ((2.2, 1.5, '#67E8F9'), (3.7, 1.25, '#E879F9')):
        neon(m, [(np.cos(a) * r, y + .22 * np.sin(a), np.sin(a) * r) for a in np.arange(30) * TAU / 30], c, .06, 1.6, True)
    m.add(ball(1.9, 12, 9).scale(1.2, .8, 1).move(0, 7.6, 0).color(GOLD).halo(.14))


def infinity_d(m):
    for k, (x, y, z, s) in enumerate(((.2, .8, .4, 1.9), (-.7, 2.5, -.4, 1.35), (.8, 3.9, .3, 1.5), (-.4, 5.6, .5, 1.2), (.6, 7.0, -.2, 1.0), (-.1, 8.4, .4, .75))):
        a = 14 + k * 9
        P = [rbox(s, s, s, .05, 1).color(('#2A1650', '#3B2170')[k % 2]).shade(1.15, .8).gloss(.75)]
        h, c = s / 2 + .01, (GOLD, '#67E8F9', '#E879F9')[k % 3]
        for u in (-1, 1):
            for w in (-1, 1):
                P += [tube([(-h, u * h, w * h), (h, u * h, w * h)], .045, 4, caps=False), tube([(u * h, -h, w * h), (u * h, h, w * h)], .045, 4, caps=False), tube([(u * h, w * h, -h), (u * h, w * h, h)], .045, 4, caps=False)]
        for q in P[1:]:
            q.color(c).emit(1.4).noao()
        P.append(prism(star(4, s * .26, .4), .04, .0).move(0, 0, -s / 2 - .03).color(c).emit(1.2).noao())
        P.append(prism(star(4, s * .26, .4), .04, .0).move(0, 0, -s / 2 - .03).rot('y', 90).color(c).emit(1.2).noao())
        for q in P:
            m.add(q.rot('y', a).move(x, y, z))


def infinity_s(m):
    m.add(cyl(.20, .10, .03, 6).move(0, .05, 0).color('#3B2170').gloss(.7), tube([(0, .1, 0), (0, .95, 0)], .035, 6).color('#5B3AA0').gloss(.7))
    for a in (0, 90):
        m.add(prism(star(5, .24, .5), .10, .03).move(0, 1.20, -.0).rot('y', a).color(GOLD).emit(1.0).noao(), prism(star(5, .24, .5), .10, .03).move(0, 1.20, -.0).rot('y', a + 180).color(GOLD).emit(1.0).noao())
    m.add(ball(.55, 10, 8).move(0, 1.2, 0).color(GOLD).halo(.28))


def infinity_t(m):
    m.add(facet(lathe([(.30, -.02), (.24, .12), (.17, .9), (0, 1.18)], 6).color(grad((0, '#1B0D38'), (1.2, '#6D45C8'))), .08, 4).gloss(.75))
    for a in (0, 120, 240):
        m.add(tube([np.array([x, y, -.205 + (y - .3) * .06], F) @ rotm('y', a + 30).T for x, y in ((-.06, .34), (.06, .52), (-.06, .70))], .018, 5).color('#67E8F9').emit(1.6).noao())


# ---------------------------------------------------------------- дороги

def sheet(x0, z0, x1, z1, nx, nz, y, color, emit=0., gloss=.2, wave=None):
    """Прямоугольная сетка на земле; color и emit — число/цвет или функция от (v)."""
    X, Z = np.meshgrid(np.linspace(x0, x1, nx + 1), np.linspace(z0, z1, nz + 1))
    v = np.stack([X, X * 0 + y, Z], 2).reshape(-1, 3).astype(F)
    if wave is not None:
        v[:, 1] += wave(v)
    k = nx + 1
    i, j = np.meshgrid(np.arange(nz), np.arange(nx), indexing='ij')
    q = (i * k + j).ravel()
    m = fix_winding(Mesh(v, np.tile([0, 1, 0], (len(v), 1)), np.vstack([np.stack([q, q + k, q + k + 1], 1), np.stack([q, q + k + 1, q + 1], 1)])))
    if callable(color):
        m.c = np.clip(color(v), 0, 1).astype(F)
    else:
        m.color(color)
    if callable(emit):
        m.e = np.clip(emit(v), 0, 4).astype(F)
    else:
        m.emit(emit)
    return m.gloss(gloss)


Z0, Z1, RX0, RX1 = -24.0, 30.0, -11.6, -3.10


def walk(m, cols, seed=10, gloss=.22, bev=.014, size=.70, jitter=.04, y=-.014, t=.014):
    rnd = np.random.default_rng(seed)
    for i in range(4):
        for j in range(int((Z1 - Z0) / .714)):
            m.add(flat(tile(size, size, t, bev)).move(-.45 - i * .714, y, Z0 + .36 + j * .714).color(np.clip(hexc(cols[rnd.integers(len(cols))]) * rnd.uniform(1 - jitter, 1 + jitter), 0, 1)).gloss(gloss))


def curb(m, col, gloss=.25, emit=0., h=.22, step=1.4, w=.20):
    for j in range(int((Z1 - Z0) / step) + 1):
        m.add(rbox(w, h, step - .04, .035, 1).move(-3.05, -.105 + (h - .22) / 2, Z0 + step / 2 + j * step).color(col).gloss(gloss).emit(emit))


def stones(m, cols, seed=1, n=170, r=(.22, .40), gloss=.15, back=None):
    """Тротуар из отдельных плоских камней неправильной формы."""
    rnd = np.random.default_rng(seed)
    if back:
        m.add(sheet(-3.0, Z0, -.08, Z1, 3, 27, -.045, back, 0, .1))
    for i in range(4):
        for j in range(int((Z1 - Z0) / .90)):
            x, z = -.46 - i * .72 + rnd.uniform(-.08, .08), Z0 + .45 + j * .90 + (i % 2) * .42 + rnd.uniform(-.10, .10)
            if z > Z1:
                continue
            k = rnd.integers(6, 8)
            a = np.arange(k) * TAU / k + rnd.uniform(0, 1)
            q = np.stack([np.cos(a) * .36, np.sin(a) * .43], 1) * rnd.uniform(.86, 1.10, (k, 1))
            m.add(prism(q, .05, .02).rot('x', 90).move(x, -.035, z).color(np.clip(hexc(cols[rnd.integers(len(cols))]) * rnd.uniform(.93, 1.07), 0, 1)).gloss(gloss))


def road_garage(m):
    walk(m, ['#8D7FB4', '#8577AC', '#968ABD'])
    curb(m, '#B7A9DD')
    m.add(sheet(RX0, Z0, RX1, Z1, 5, 30, -.115, '#3A2F58', 0, .22))
    for k in range(18):
        m.add(flat(tile(.16, 1.5, .006, .01)).move(-7.35, -.112, Z0 + .8 + k * 3).color('#E9DEFF').gloss(.2).noao())
    for x in (-3.45, -11.25):
        for k in range(27):
            m.add(flat(tile(.09, 1.96, .005, .008)).move(x, -.112, Z0 + 1 + k * 2).color('#FFD98A').gloss(.2).noao())
    for k in range(8):   # переход напротив двери
        m.add(flat(tile(.52, 2.0, .006, .01)).move(-10.7 + k * .95, -.111, 2.6).color('#E9DEFF').gloss(.2).noao())
    m.add(cyl(.47, .02, .008, 28).move(-5.4, -.108, -1.2).color('#4B3E6E').gloss(.6))
    m.add(tube([(-5.4 + np.sin(a) * .39, -.098, -1.2 + np.cos(a) * .39) for a in np.linspace(0, TAU, 29)], .016, 6).color('#8574B0').gloss(.7).noao(), prism(star(5, .24, .5), .012, .004).rot('x', -90).rot('y', 45).move(-5.4, -.096, -1.2).color('#8574B0').gloss(.7).noao())


def road_night_city(m):
    walk(m, ['#4C5BA8', '#45539C', '#5565B4'], gloss=.55)
    curb(m, '#7C90F0', .6)
    wet = lambda v: mix(hexc('#161C40'), hexc('#2B3A86'), smooth(-.3, .9, noise(v * [1, 0, .6], .9, 3)))
    m.add(sheet(RX0, Z0, RX1, Z1, 14, 72, -.115, wet, 0, .85))
    for x, c in ((-3.42, '#22D3EE'), (-11.28, '#F472B6')):
        m.add(flat(quad(.11, Z1 - Z0)).move(x, -.108, (Z0 + Z1) / 2).color(c).emit(1.5).noao())
    for k in range(18):
        m.add(flat(quad(.15, 1.5)).move(-7.35, -.110, Z0 + .8 + k * 3).color('#E0E7FF').emit(.55).noao())
    for k in range(8):
        m.add(flat(quad(.52, 2.0)).move(-10.7 + k * .95, -.109, 2.6).color('#C7D2FE' if k % 2 else '#A5F3FC').emit(.55).noao())


def road_monster_forest(m):
    stones(m, ['#9AA383', '#8B9675', '#A9B191'], 3, back='#2F6B45')
    rnd = np.random.default_rng(5)
    for k in range(37):   # бордюр из брёвен
        z = Z0 + .72 + k * 1.44
        m.add(cyl(.13, 1.36, .03, 9).rot('x', 90).move(-3.06, -.07, z).color('#8A5F3E').shade(1.1, .8).gloss(.1), cyl(.10, 1.38, .02, 9).rot('x', 90).move(-3.06, -.07, z).color('#D9B48A').gloss(.1))
    dirt = lambda v: mix(mix(hexc('#5B4630'), hexc('#8A6C48'), smooth(-.5, .7, noise(v * [1, 0, 1], .8, 6))), hexc('#2F6B45'), smooth(3.4, 4.2, np.abs(v[:, 0] + 7.35) + .35 * np.sin(v[:, 2] * 1.3)))
    m.add(sheet(RX0, Z0, RX1, Z1, 22, 100, -.115, dirt, 0, .08))
    for x in (-5.9, -8.8):   # колея
        m.add(sheet(x - .22, Z0, x + .22, Z1, 2, 60, -.112, lambda v: mix(hexc('#4A3826'), hexc('#5F4A33'), smooth(-.5, .7, noise(v, 1.2, 8))), 0, .15))
    for k in range(40):
        x, z = rnd.choice([rnd.uniform(-11.4, -10.6), rnd.uniform(-4.0, -3.4), rnd.uniform(-7.8, -6.9)]), rnd.uniform(Z0, Z1)
        for i in range(4):
            a = rnd.uniform(0, TAU)
            m.add(tube([(x, -.12, z), (x + np.sin(a) * .06, .02, z + np.cos(a) * .06), (x + np.sin(a) * .15, .10, z + np.cos(a) * .15)], [.022, .018, .002], 4, caps=False).color(('#3FA35F', '#5FCB7B')[i % 2]))
    for k in range(6):   # бревенчатый переход
        m.add(cyl(.20, 2.2, .05, 10).rot('x', 90).move(-10.4 + k * 1.24, -.09, 2.6).color('#A9744C').shade(1.1, .8).gloss(.12))
    for x, z, r in ((-5.6, -4.2, .62), (-9.2, 9.4, .8), (-6.4, 18.5, .7)):
        m.add(cyl(r, .008, .002, 18).scale(1, 1, .72).move(x, -.110, z).color('#5FA8B8').gloss(1).emit(.10))


def road_underground(m):
    stones(m, ['#8A6E5C', '#7A5F4E', '#9A7E6A'], 4, back='#3A2820')
    for k in range(37):
        m.add(rbox(.20, .22, 1.40, .03, 1).move(-3.06, -.105, Z0 + .72 + k * 1.44).color('#8A5F3E' if k % 2 else '#7A5238').gloss(.12))
    m.add(sheet(RX0, Z0, RX1, Z1, 16, 80, -.115, lambda v: mix(hexc('#3B2920'), hexc('#66493A'), smooth(-.6, .7, noise(v * [1, 0, 1], 1.0, 9))), 0, .1))
    for c in (-5.35, -9.35):   # две колеи рельсов
        for j in range(63):
            m.add(rbox(1.75, .06, .26, .01, 0).move(c, -.10, Z0 + .4 + j * .85).color('#7A5238' if j % 3 else '#694530').gloss(.1))
        for s in (-1, 1):
            m.add(rbox(.09, .10, Z1 - Z0, .01, 0).move(c + s * .55, -.03, (Z0 + Z1) / 2).color('#AEBBD0').gloss(.95), rbox(.17, .03, Z1 - Z0, .01, 0).move(c + s * .55, -.075, (Z0 + Z1) / 2).color('#6B7890').gloss(.7))
    for k in range(5):   # дощатый переход
        m.add(rbox(8.2, .05, .36, .01, 0).move(-7.35, .015, 1.78 + k * .41).color(('#B98355', '#A9744C')[k % 2]).gloss(.12))
    rnd = np.random.default_rng(9)
    for k in range(26):
        m.add(rock((rnd.choice([rnd.uniform(-11.5, -10.6), rnd.uniform(-7.9, -6.8), rnd.uniform(-4.1, -3.5)]), -.08, rnd.uniform(Z0, Z1)), (rnd.uniform(.08, .20), rnd.uniform(.06, .13), rnd.uniform(.08, .20)), '#6B4A38', k, seg=7, rings=5, top='#A67A58'))
    for z in (-20, -12, -4, 6, 14, 23):
        m.add(shard((-7.35, -.12, z), (-7.2, .62, z + .1), .12, '#F59E0B', 6, .45, 1, .7, '#FFF3C4', z + 30), shard((-7.15, -.12, z + .2), (-6.9, .36, z + .35), .08, '#C084FC', 5, .45, 1, .7, '#F5E8FF', z + 31))


def road_ice_planet(m):
    walk(m, ['#A9C6E6', '#9BBBE0', '#B8D2EE'], gloss=.55)
    m.add(sheet(-3.45, Z0, -2.92, Z1, 5, 86, -.05, '#F4FAFF', 0, .3, lambda v: .16 * np.exp(-((v[:, 0] + 3.18) / .16) ** 2) * (1 + .5 * np.sin(v[:, 2] * 1.7) * np.sin(v[:, 2] * .7 + 1)) - .08))
    ice = lambda v: mix(mix(hexc('#4F9FD8'), hexc('#A6DCF8'), smooth(-.6, .7, noise(v * [1, 0, 1], .55, 4))), hexc('#EEF7FF'), smooth(3.5, 4.3, np.abs(v[:, 0] + 7.35) + .3 * np.sin(v[:, 2] * .9)))
    m.add(sheet(RX0, Z0, RX1, Z1, 22, 110, -.115, ice, .06, 1))
    rnd = np.random.default_rng(3)
    for k in range(16):   # трещины во льду
        x, z = rnd.uniform(-10.4, -4.4), rnd.uniform(Z0 + 1, Z1 - 1)
        for a in rnd.uniform(0, TAU, 3):
            p = [np.array([x, -.110, z], F)]
            for i in range(4):
                a += rnd.uniform(-.6, .6)
                p.append(p[-1] + np.array([np.sin(a), 0, np.cos(a)], F) * rnd.uniform(.25, .5))
            m.add(tube(p, [.022, .018, .014, .009, .003], 4, caps=False).scale(1, .3, 1, at=(0, -.11, 0)).color('#F2FBFF').emit(.25).noao())
    for k in range(6):   # переход из снежных плит
        m.add(rbox(.95, .08, 2.1, .03, 1).move(-10.4 + k * 1.24, -.09, 2.6).color('#F8FCFF').gloss(.4))
    for k in range(18):
        s = rnd.choice([-1, 1])
        m.add(shard((-7.35 + s * 4.0, -.14, (z := rnd.uniform(Z0, Z1))), (-7.35 + s * 3.8, rnd.uniform(.25, .6), z + .1), .09, '#5BC8F5', 5, .5, 1, .3, '#FFFFFF', k))


def road_volcano_city(m):
    walk(m, ['#6B4A50', '#5F4148', '#77545A'], gloss=.25)
    curb(m, '#8A5A5A', .3, h=.30)
    flow = lambda v: noise(v * [1.5, 0, .55] + [0, 0, 1.2] * np.sin(v[:, :1] * 1.1), 1.0, 12)
    crust = lambda v: smooth(.08, .40, flow(v))
    m.add(sheet(RX0, Z0, RX1, Z1, 30, 165, -.115, lambda v: mix(mix(hexc('#FF3D0A'), hexc('#FFC42E'), smooth(-.8, .1, flow(v))), hexc('#3A1A1C'), crust(v)), lambda v: 1.25 * (1 - crust(v)) + .04, .25))
    for s in (-1, 1):   # берега
        rnd = np.random.default_rng(20 + s)
        for k in range(37):
            m.add(rock((-7.35 + s * 4.12, -.10, Z0 + k * 1.5 + rnd.uniform(-.2, .2)), (rnd.uniform(.28, .46), rnd.uniform(.14, .26), rnd.uniform(.5, .8)), '#3A2228', k, seg=8, rings=5, top='#6B3F42'))
    # Каменный мост напротив двери.
    for k in range(9):
        x = -11.0 + k * .92
        y = .10 * np.sin(np.pi * k / 8)
        m.add(rbox(.88, .22, 2.3, .04, 1).move(x, -.02 + y, 2.6).color(('#8A5F5F', '#7A5252')[k % 2]).gloss(.25))
        if k % 2 == 0:
            for s in (-1, 1):
                m.add(rbox(.24, .52, .24, .04, 1).move(x, .28 + y, 2.6 + s * 1.1).color('#6B4448').gloss(.3), ball(.10, 8, 6).move(x, .60 + y, 2.6 + s * 1.1).color('#FFB347').emit(1.5).noao())


def road_underwater(m):
    stones(m, ['#8FC4C9', '#7FB4BC', '#A3D2D2'], 6, back='#A89E72', gloss=.4)
    rnd = np.random.default_rng(6)
    for k in range(54):
        m.add(rock((-3.06, -.07, Z0 + .5 + k * 1.0), (.17, .16, .40), '#5F8E98', k, seg=8, rings=5, top='#A8D8D6'))
    sand = lambda v: mix(mix(hexc('#A89866'), hexc('#E3D49C'), smooth(-.5, .7, noise(v * [1, 0, 1], .6, 7))), hexc('#5FB8C4'), .16 + .14 * np.sin(v[:, 2] * 2.6 + np.sin(v[:, 0] * 1.4) * 1.2))
    m.add(sheet(RX0, Z0, RX1, Z1, 20, 180, -.110, sand, 0, .15, lambda v: .018 * np.sin(v[:, 2] * 5.2 + np.sin(v[:, 0] * 1.4) * 2.4)))
    for k in range(14):   # морское течение: светлые стрелки
        z = Z0 + 2 + k * 4
        if abs(z - 2.6) < 1.8:
            continue
        for x in (-5.4, -9.3):
            for i in range(2):
                q = np.array([(-.55, -.30), (0, .22), (.55, -.30), (.55, -.02), (0, .50), (-.55, -.02)], F) * [1, 1 if x > -7 else -1]
                m.add(prism(q, .01, 0).rot('x', 90).move(x, -.070, z + i * .75).color('#A5F3FC').emit(.35).noao())
    for k in range(24):
        x, z, c = rnd.uniform(-11.2, -3.7), rnd.uniform(Z0, Z1), ('#FB7185', '#FDBA74', '#F9A8D4')[k % 3]
        if k % 2:
            m.add(prism(star(5, .20, .46), .07, .03).rot('x', 90).rot('y', rnd.uniform(0, 360)).move(x, -.06, z).color(c).gloss(.3))
        else:
            m.add(ball(1, 11, 7).scale(.15, .07, .13).move(x, -.09, z).color(lambda v, n: mix(hexc('#FFF7ED'), hexc(c), smooth(-.2, .5, np.sin(np.arctan2(v[:, 0], v[:, 2]) * 9)))).gloss(.5))
    for k in range(7):   # переход из раковин-плит
        m.add(cyl(.50, .07, .02, 14).move(-10.6 + k * 1.10, -.075, 2.6 + .32 * (-1) ** k).color('#DFF3EF').gloss(.5))


def road_space_station(m):
    walk(m, ['#8790B8', '#7C85AD', '#929BC4'], gloss=.65)
    curb(m, '#C9D2EC', .7)
    for i in range(3):   # взлётная полоса из плит
        for j in range(19):
            m.add(flat(tile(2.74, 2.84, .012, .03)).move(-4.55 - i * 2.80, -.105, Z0 + 1.45 + j * 2.92).color(('#3D4568', '#444D73')[(i + j) % 2]).gloss(.6))
    m.add(sheet(RX0, Z0, RX1, Z1, 4, 16, -.122, '#1B2038', 0, .3))
    for x in (-3.62, -11.10):
        for k in range(37):
            m.add(ball(1, 9, 6).scale(.075, .045, .075).move(x, -.085, Z0 + .8 + k * 1.46).color('#5CC8FF' if k % 2 else '#8FE9FF').emit(1.8).noao())
    for k in range(19):
        m.add(flat(quad(.20, 1.3)).move(-7.35, -.088, Z0 + 1.4 + k * 2.92).color('#FFD447').emit(.6).noao())
    for k in range(9):   # полосатый переход
        m.add(flat(quad(.46, 2.0)).move(-10.9 + k * .89, -.086, 2.6).color('#FFD447' if k % 2 == 0 else '#1B2038').emit(.45 if k % 2 == 0 else 0).noao())
    for z in (-6.5, 12.5):   # посадочные круги
        m.add(tube([(-7.35 + np.cos(a) * 2.1, -.088, z + np.sin(a) * 2.1) for a in np.arange(36) * TAU / 36], .055, 5, closed=True).scale(1, .3, 1, at=(0, -.088, 0)).color('#5CFF9C').emit(1.2).noao())
        m.add(prism(star(5, 1.0, .5), .01, 0).rot('x', 90).rot('y', 45).move(-7.35, -.080, z).color('#8790B8').emit(.15).noao())


def road_crystal_galaxy(m):
    walk(m, ['#A778CC', '#9A6BC0', '#B588D8'], gloss=.8)
    rnd = np.random.default_rng(8)
    for k in range(76):
        z = Z0 + .35 + k * .71
        m.add(shard((-3.06 + rnd.uniform(-.04, .04), -.16, z), (-3.06 + rnd.uniform(-.10, .10), rnd.uniform(.08, .26), z + rnd.uniform(-.06, .06)), .15, ('#E879F9', '#A78BFA', '#F472B6')[k % 3], 6, .4, 1, .35, '#FFF0FB', k))
    # Дорога из гранёных плит, между ними светятся швы.
    m.add(sheet(RX0, Z0, RX1, Z1, 4, 16, -.122, '#FF8AE0', .75, .4))
    for i in range(6):
        for j in range(38):
            o = (j % 2) * .70
            x = -3.86 - i * 1.42 - o
            if x < -11.5:
                continue
            q = np.array([(-.66, 0), (-.34, .66), (.34, .66), (.66, 0), (.34, -.66), (-.34, -.66)], F) * [1.0, 1.04]
            m.add(facet(prism(q, .05, .10).rot('x', 90).color(('#5B2F8A', '#6A3A9C', '#4F2A80')[rnd.integers(3)]), .10, i * 40 + j).gloss(1).move(x, -.095, Z0 + .7 + j * 1.42))
    for k in range(6):
        m.add(rbox(.80, .05, 2.0, .02, 1).move(-10.3 + k * 1.2, -.062, 2.6).color('#FFD9FB').gloss(.9).emit(.35))


def road_infinity(m):
    walk(m, ['#5B3FA0', '#523893', '#6547AE'], gloss=.8)
    curb(m, GOLD, .95, .18)
    space = lambda v: mix(hexc('#0A0420'), mix(hexc('#3B1480'), hexc('#8B1E8A'), smooth(-.2, .8, noise(v, .5, 5))), smooth(-.2, .9, noise(v * [1, 0, 1], .45, 14)))
    m.add(sheet(RX0, Z0, RX1, Z1, 20, 100, -.120, space, lambda v: .30 + .30 * smooth(0, .9, noise(v * [1, 0, 1], .45, 14)), .8))
    rnd = np.random.default_rng(10)
    for k in range(180):   # под ногами — звёзды
        x, z, r = rnd.uniform(RX0 + .2, RX1 - .3), rnd.uniform(Z0, Z1), rnd.uniform(.02, .055) * (2.2 if k % 12 == 0 else 1)
        m.add(prism(star(4, r * 1.8, .32), .004, 0).rot('x', 90).rot('y', rnd.uniform(0, 90)).move(x, -.110, z).color(('#FFFFFF', '#FFE9A8', '#A5F3FC', '#F5D0FE')[k % 4]).emit(1.7).noao())
    for x in (-3.50, -11.20):
        m.add(flat(quad(.10, Z1 - Z0)).move(x, -.106, (Z0 + Z1) / 2).color(GOLD).emit(1.2).noao())
    n = 40
    for z0 in (-19., -8.5, 9.5, 22.):   # знаки бесконечности на дороге
        t = np.arange(n) * TAU / n
        d = 1 + np.sin(t) ** 2
        m.add(tube(np.stack([-7.35 + 1.05 * np.sin(t) * np.cos(t) / d * 1.5, t * 0 - .105, z0 + 2.2 * np.cos(t) / d], 1), .07, 5, closed=True).scale(1, .35, 1, at=(0, -.105, 0)).color(GOLD).emit(1.0).noao())
    for k in range(7):   # парящие плиты перехода
        m.add(rbox(.96, .08, 2.0, .03, 1).move(-10.75 + k * 1.10, -.055 + .02 * (k % 2), 2.6).color(('#6D45C8', '#5B3AA0')[k % 2]).gloss(.8), flat(quad(.50, 1.4)).move(-10.75 + k * 1.10, -.010 + .02 * (k % 2), 2.6).color('#67E8F9').emit(.40).noao())


NAMES = dict(garage='garage', night_city='night_city', forest='monster_forest', underground='underground', ice='ice_planet', volcano='volcano_city',
             underwater='underwater', space='space_station', crystal_galaxy='crystal_galaxy', infinity='infinity')
ALL = {}


def _scene(name, fn, small):
    def run():
        m = Model(name)
        fn(m)
        if not small:
            cull(m)
        m.save(ao=.35 if small else 1.4, ground=True, strength=.9)
    ALL[name] = run


def _road(name, fn):
    def run():
        m = Model(name)
        fn(m)
        cull(m)
        m.save(ao=.5, strength=.8)
    ALL[name] = run


for _k, _w in NAMES.items():
    for _s in 'abcdst':
        _scene(f'scene_{_w}_{_s}', globals()[f'{_k}_{_s}'], _s in 'st')
    _road(f'road_{_w}', globals()[f'road_{_w}'])


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    names = []
    for a in sys.argv[1:]:   # «underwater» — весь мир целиком
        names += [a] if a in ALL else [n for n in ALL if a in n]
    run_all(ALL, build, names)
