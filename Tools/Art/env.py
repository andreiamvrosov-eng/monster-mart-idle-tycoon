"""Окружение: комната магазина (5 уровней), вывеска, лампы, дверь, улица, город. Запуск: python3 env.py [имя ...]
Комната: пол 7x7 м, стены z=7 и x=7. Предметы на стенах строятся в плоскости XY лицом к -Z."""
import sys
from mm.geo import *
from mm.bake import Model
from mm.text3d import text

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'
INDIGO, DEEP, PINK = '#2B1B52', '#1E1338', '#FF7AB6'
WALL = 3.0


def tile(w, h, t=.02, bev=.02, sub=1):
    """Плитка или кирпич лицом к -Z: лицевая грань и четыре фаски."""
    a, b = w / 2, h / 2
    ia, ib = a - bev, b - bev
    m = quad(ia * 2, ib * 2, sub).move(0, 0, -t)
    out = [m]
    for (x0, y0, x1, y1, nx, ny) in ((-1, -1, 1, -1, 0, -1), (1, -1, 1, 1, 1, 0), (1, 1, -1, 1, 0, 1), (-1, 1, -1, -1, -1, 0)):
        v = [(x0 * a, y0 * b, 0), (x1 * a, y1 * b, 0), (x1 * ia, y1 * ib, -t), (x0 * ia, y0 * ib, -t)]
        n = np.array([nx, ny, -.35], F)
        n2 = np.array([nx * .5, ny * .5, -1], F)
        n, n2 = n / np.linalg.norm(n), n2 / np.linalg.norm(n2)
        out.append(fix_winding(Mesh(v, [n, n, n2, n2], [(0, 1, 2), (0, 2, 3)])))
    return join(*out)


def flat(m):
    """Кладёт плитку на пол лицом вверх."""
    return m.rot('x', 90)


def on_z(m):
    return m.move(0, 0, 7)


def on_x(m):
    """Стена x=7: локальный x отсчитывается от угла (мировое z = 7 - x)."""
    return m.rot('y', 90).move(7, 0, 7)


def poly(pts, t, bev=.004, z=0.):
    return prism(pts, t, bev, z)


def halo_tube(pts, r, c, power=.5, closed=False, seg=8):
    return tube(pts, r, seg, closed=closed, caps=not closed).color(c).halo(power)


# ---------------------------------------------------------------- комната

def bricks(m, place, rnd, cols, mortar, rows=12, skip=lambda x, y: False, paint=None, rough=1.0):
    h = WALL / rows
    m.add(place(rbox(7.2, WALL, .20, .02, 0, sub=.7).move(3.4 if place is on_z else 3.6, WALL / 2, .10)).color(mortar).gloss(.08))
    for r in range(rows):
        x = -.25 if r % 2 else 0.
        while x < 7:
            w = .5
            x0, x1 = max(x, 0), min(x + w, 7)
            x += w
            if x1 - x0 < .08:
                continue
            cx, cy = (x0 + x1) / 2, (r + .5) * h
            if skip(cx, cy):
                continue
            if rnd.random() < .022 * rough:
                continue
            t = .030 + rnd.uniform(-.008, .010) * rough
            b = tile(x1 - x0 - .022, h - .022, t, .016).move(cx, cy, 0)
            c = hexc(cols[rnd.integers(len(cols))]) * rnd.uniform(.90, 1.08)
            if paint is not None:
                c = mix(paint(cx, cy), c, .10)
            m.add(place(b).color(np.clip(c, 0, 1)).gloss(.12 if paint is None else .25))


def caps(m, c, gloss=.3, emit=0., t=.07):
    """Верхний карниз стен."""
    m.add(rbox(7.34, t, .30, .02, 1, sub=.6).move(3.55, WALL + t / 2 - .01, 7.08).color(c).gloss(gloss).emit(emit))
    m.add(rbox(.30, t, 7.24, .02, 1, sub=.6).move(7.08, WALL + t / 2 - .01, 3.45).color(c).gloss(gloss).emit(emit))


def base(m, c, h=.14, t=.05, gloss=.35, emit=0.):
    for p in (on_z, on_x):
        m.add(p(rbox(7.0, h, t, .014, 1, sub=.45).move(3.5, h / 2, -t / 2)).color(c).gloss(gloss).emit(emit))


def slab(m, c):
    """Боковина пола на открытых сторонах."""
    m.add(rbox(7.2, .30, .10, .015, 1, sub=.7).move(3.5, -.153, -.05).color(c).gloss(.2), rbox(.10, .30, 7.2, .015, 1, sub=.7).move(-.05, -.153, 3.5).color(c).gloss(.2))


def floor(m, n, pick, rnd, grout, t=.012, bev=.010, gloss=.3, jitter=.04, sub=1):
    m.add(flat(quad(7.0, 7.0, 10)).move(3.5, -.012, 3.5).color(grout).gloss(.1))
    s = 7.0 / n
    for i in range(n):
        for j in range(n):
            c = pick(i, j)
            k = 1 + rnd.uniform(-jitter, jitter)
            m.add(flat(tile(s - .010, s - .010, t, bev, sub)).move((i + .5) * s, -t, (j + .5) * s).color(np.clip(hexc(c) * k, 0, 1)).gloss(gloss))


def window(m, place, x, y, w, h, frame, glass, boards=False, curtain=None):
    m.add(place(rbox(w + .16, h + .16, .09, .025, 1).move(x, y, -.03)).color(frame).gloss(.35))
    m.add(place(quad(w, h, 4).move(x, y, -.080)).color(glass).gloss(.9).emit(.75).noao())
    m.add(place(rbox(.045, h, .05, .012, 1).move(x, y, -.085)).color(frame).gloss(.35), place(rbox(w, .045, .05, .012, 1).move(x, y, -.085)).color(frame).gloss(.35))
    m.add(place(rbox(w + .26, .06, .17, .02, 1).move(x, y - h / 2 - .09, -.07)).color(frame).gloss(.35))
    if boards:
        for k, (dy, a) in enumerate(((.26, 9), (-.02, -7), (-.30, 5))):
            m.add(place(rbox(w + .34, .15, .035, .010, 1, sub=.3).rot('z', a).move(x, y + dy * h, -.135)).color(['#8A5A3A', '#A9744C', '#7A4D30'][k]).shade().gloss(.1))
            for s in (1, -1):
                m.add(place(ball(.014, 6, 5).move(x + s * (w / 2 + .10), y + dy * h + s * np.sin(np.radians(a)) * (w / 2 + .1), -.158)).color('#5E5470').gloss(.7).noao())
    if curtain:
        for s in (1, -1):
            for k in range(4):
                m.add(place(tube([(x + s * (w / 2 - k * .055), y + h / 2 + .05, -.12), (x + s * (w / 2 - k * .050 + .02), y - .05, -.13), (x + s * (w / 2 - k * .030 + .035), y - h / 2 - .02, -.12)], .036, 7)).color(curtain).shade(1.1, .8).gloss(.15))
        m.add(place(tube([(x - w / 2 - .16, y + h / 2 + .08, -.13), (x + w / 2 + .16, y + h / 2 + .08, -.13)], .018, 7)).color(GOLD).gloss(.8))


def shutter(m, place, x, w, h, c, trim, star_c=None):
    """Рольставни гаража."""
    n = 11
    for k in range(n):
        m.add(place(rbox(w, h / n - .012, .06, .022, 1, sub=.5).move(x, (k + .5) * h / n, -.035)).color(c).shade(1.06, .86).gloss(.45))
    for s in (1, -1):
        m.add(place(rbox(.10, h + .08, .12, .02, 1, sub=.5).move(x + s * (w / 2 + .05), h / 2 + .04, -.05)).color(trim).gloss(.4))
    m.add(place(rbox(w + .24, .24, .22, .06, 2, sub=.5).move(x, h + .15, -.10)).color(trim).gloss(.4))
    m.add(place(rbox(.30, .05, .06, .015, 1).move(x, .18, -.085)).color('#2A2140').gloss(.6))
    if star_c:
        m.add(place(poly(star(5, .42, .5) + np.array([x, h * .56]), .05, .012, z=-.07)).color(star_c).gloss(.5).emit(.1).thin())


def pipe(m, place, pts, r, c, seg=9):
    m.add(place(tube(pts, r, seg)).color(c).gloss(.6))
    for p in pts[1:-1]:
        m.add(place(ball(r * 1.35, 9, 7).move(*p)).color(c).gloss(.6))


def cobweb(m, at, dx, dz, size=.75):
    """Паутина в верхнем углу."""
    x, y, z = at
    rays = [np.array([dx * np.cos(a), -np.sin(a), dz * np.cos(a)], F) * size for a in np.radians([4, 26, 48, 70, 88])]
    for r in rays:
        m.add(tube([(x, y, z), tuple(np.array([x, y, z]) + r)], .0045, 4, caps=False).color('#D9CDF2').noao())
    for q in (.35, .6, .85):
        pts = [np.array([x, y, z]) + r * q * (1 if k % 2 == 0 else .97) for k, r in enumerate(rays)]
        mid = []
        for a, b in zip(pts[:-1], pts[1:]):
            mid += [a, (a + b) / 2 * .93 + np.array([x, y, z]) * .07]
        m.add(tube(mid + [pts[-1]], .0038, 4, caps=False).color('#D9CDF2').noao())


def frame(m, place, x, y, w, h, c, paper, draw):
    m.add(place(rbox(w + .09, h + .09, .045, .015, 1).move(x, y, -.022)).color(c).gloss(.6))
    m.add(place(quad(w, h, 3).move(x, y, -.0465)).color(paper).gloss(.2))
    for p in draw:
        m.add(place(p.move(x, y, -.052)))


def pic_star(c):
    return [poly(star(5, .13, .5), .014, .004).color(c).gloss(.5)]


def pic_ghost(c='#EDE5FF'):
    f = lambda p: smin(np.hypot(p[:, 0], p[:, 1] - .03) - .10, np.maximum(np.maximum(np.abs(p[:, 0]) - .10, p[:, 1] - .03), -.13 + .022 * np.cos(p[:, 0] * 62) - p[:, 1]), .01)
    ps = [sdf(lambda p: extr(f(p), p[:, 2], .016, .004), (-.14, -.18, -.03), (.14, .16, .03), .011, 260).color(c).gloss(.4)]
    for s in (1, -1):
        ps.append(ball(.018, 8, 6).scale(1, 1.4, .4).move(s * .036, .04, -.010).color('#2A1646').noao())
    return ps


def pic_brain():
    return [sdf(lambda p: s_ell(p, (0, 0, 0), (.12, .095, .02)) + .006 * np.sin(p[:, 0] * 90) * np.sin(p[:, 1] * 80), (-.15, -.13, -.04), (.15, .13, .04), .010, 300).color(PINK).gloss(.6), rbox(.012, .19, .02, .004, 0).move(0, 0, -.012).color('#D9468A')]


def clock(m, place, x, y, c):
    m.add(place(cyl(.24, .06, .02, 24).rot('x', 90).move(x, y, -.03)).color(c).gloss(.7), place(cyl(.195, .012, .004, 24).rot('x', 90).move(x, y, -.064)).color('#FFF8EC').gloss(.3).emit(.12))
    for k in range(12):
        a = k * np.pi / 6
        m.add(place(rbox(.012, .035 if k % 3 == 0 else .02, .006, .002, 0).rot('z', -np.degrees(a)).move(x + np.sin(a) * .165, y + np.cos(a) * .165, -.072)).color(DEEP).noao())
    m.add(place(rbox(.018, .11, .008, .003, 1).move(0, .045, 0).rot('z', 32).move(x, y, -.078)).color(DEEP).noao(), place(rbox(.012, .15, .008, .003, 1).move(0, .065, 0).rot('z', -95).move(x, y, -.084)).color(RED).noao())


def room_1(m):
    """Заброшенный гараж."""
    rnd = np.random.default_rng(1)
    cols = ['#7C6794', '#6E5A88', '#8A7199', '#75608F', '#93759A']
    skip_z = lambda x, y: 2.62 < x < 3.62 and 1.62 < y < 2.62
    skip_x = lambda x, y: 4.62 < x < 6.72 and y < 2.42
    bricks(m, on_z, rnd, cols, '#3B2F52', skip=skip_z)
    bricks(m, on_x, rnd, cols, '#3B2F52', skip=skip_x)
    cs = ['#8E829F', '#857A98', '#968AA6', '#8A7E9C']
    floor(m, 5, lambda i, j: cs[(i * 7 + j * 3) % 4], rnd, '#3A3050', t=.014, bev=.014, gloss=.22, jitter=.05, sub=2)
    # Трещины и пятна масла.
    for pts in ([(1.2, .7), (1.45, 1.05), (1.38, 1.35), (1.75, 1.72), (1.70, 2.05)], [(1.45, 1.05), (1.75, 1.10), (1.98, .96)], [(3.0, 4.2), (3.25, 4.5), (3.2, 4.85), (3.5, 5.15)], [(5.2, 2.6), (5.55, 2.45), (5.75, 2.65)], [(.4, 4.9), (.75, 5.15), (.7, 5.5)]):
        m.add(tube([(x, .001, z) for x, z in pts], .013, 5, caps=False).scale(1, .25, 1).color('#4B3F63').gloss(.1).noao())
    for x, z, r, s in ((2.6, 2.2, .42, 1), (1.0, 3.9, .30, 5), (5.4, 4.9, .34, 9)):
        a = np.linspace(0, 2 * np.pi, 19)[:-1]
        rr = r * (1 + .20 * np.sin(a * 3 + s) + .12 * np.sin(a * 5 + s * 2))
        m.add(flat(poly(np.stack([np.cos(a) * rr, np.sin(a) * rr], 1)[::-1], .006, .002)).move(x, .001, z).color('#5A4C78').gloss(.75).noao())
    slab(m, '#5B4C75')
    caps(m, '#54466E', .15)
    shutter(m, on_x, 5.67, 1.90, 2.28, '#7FA3A8', '#54466E')
    for x, y, r in ((5.1, .55, .16), (6.2, 1.2, .12), (5.4, 1.75, .10)):    # ржавчина
        a = np.linspace(0, 2 * np.pi, 15)[:-1]
        rr = r * (1 + .25 * np.sin(a * 3 + x * 7) + .15 * np.sin(a * 4 + y))
        m.add(on_x(poly(np.stack([x + np.cos(a) * rr, y + np.sin(a) * rr], 1), .008, .003, z=-.066)).color('#B5714F').gloss(.1).noao())
    window(m, on_z, 3.12, 2.12, .80, .74, '#5E4A3C', '#7A8BE8', boards=True)
    pipe(m, on_z, [(.15, 2.80, -.10), (2.2, 2.80, -.10), (4.4, 2.80, -.10), (6.85, 2.80, -.10)], .055, '#9A7B8E')
    pipe(m, on_z, [(.42, 2.80, -.10), (.42, 1.9, -.10), (.42, 0, -.10)], .040, '#8A6C80')
    for x in (1.4, 3.4, 5.6):
        m.add(on_z(rbox(.05, .16, .14, .01, 1).move(x, 2.82, -.08)).color('#54466E').gloss(.5))
    # Доска с инструментами.
    m.add(on_x(rbox(.95, .62, .04, .012, 1, sub=.35).move(1.62, 2.05, -.03)).color('#B98A5A').gloss(.1))
    m.add(on_x(tube([(1.30, 1.90, -.075), (1.30, 2.18, -.075)], .020, 7)).color('#C9BEE6').gloss(.8), on_x(tube([(1.265, 2.24, -.075), (1.30, 2.18, -.075), (1.335, 2.24, -.075)], .018, 7)).color('#C9BEE6').gloss(.8))
    m.add(on_x(tube([(1.62, 1.84, -.075), (1.62, 2.15, -.075)], .018, 7)).color('#8A5A3A').gloss(.2), on_x(rbox(.17, .075, .06, .015, 1).move(1.62, 2.19, -.075)).color('#6F6688').gloss(.7))
    m.add(on_x(tube([(1.92, 2.08, -.075), (1.92, 2.26, -.075)], .009, 6)).color('#C9BEE6').gloss(.8), on_x(tube([(1.92, 1.88, -.075), (1.92, 2.07, -.075)], .023, 7)).color(RED).gloss(.6))
    cobweb(m, (6.95, 2.95, 6.95), -1, 0)
    cobweb(m, (6.95, 2.95, 6.95), 0, -1)
    m.add(on_z(tube(bez((5.2, 2.75, -.12), (5.5, 2.2, -.14), (6.2, 2.15, -.14), (6.5, 2.74, -.12), n=11), .014, 6)).color('#2A2140').gloss(.3))


def room_2(m):
    """Гараж после уборки: кирпич покрашен, гирлянда, окно светится."""
    rnd = np.random.default_rng(2)
    paint = lambda x, y: hexc('#8468D8') if y < 1.0 else hexc('#CDBDF4')
    skip_z = lambda x, y: 2.62 < x < 3.62 and 1.62 < y < 2.62
    skip_x = lambda x, y: 4.62 < x < 6.72 and y < 2.42
    bricks(m, on_z, rnd, ['#B8A6E0'], '#8A78B8', skip=skip_z, paint=paint, rough=.0)
    bricks(m, on_x, rnd, ['#B8A6E0'], '#8A78B8', skip=skip_x, paint=paint, rough=.0)
    for p in (on_z, on_x):
        m.add(p(rbox(7.0, .055, .05, .014, 1, sub=.5).move(3.5, 1.0, -.045)).color(WHITE).gloss(.4))
    floor(m, 7, lambda i, j: '#A797CC' if (i + j) % 2 else '#9484BD', rnd, '#6F6096', t=.012, bev=.012, gloss=.42, jitter=.02)
    slab(m, '#6D5A98')
    caps(m, V, .5)
    base(m, '#5B3FB0')
    shutter(m, on_x, 5.67, 1.90, 2.28, '#9B7BF0', '#6D45E0', GOLD)
    window(m, on_z, 3.12, 2.12, .80, .74, WHITE, '#FFE9A8', curtain=PINK)
    pipe(m, on_z, [(.15, 2.86, -.08), (3.4, 2.86, -.08), (6.85, 2.86, -.08)], .035, WHITE)
    flags(m)
    frame(m, on_x, 1.55, 2.10, .46, .56, V, '#FFF2D0', pic_star(V))
    frame(m, on_x, 2.35, 2.10, .46, .56, TEAL, '#33205E', pic_ghost())


def flags(m, cols=(GREEN, GOLD, PINK, TEAL, V2)):
    for w, (a, b) in ((on_z, (.3, 6.7)), (on_x, (.3, 4.4))):
        n = int((b - a) / .30)
        xs = np.linspace(a, b, n + 1)
        span = 4
        y = lambda x: 2.74 - .16 * np.sin(np.pi * (((x - a) / (b - a) * span) % 1.0))
        m.add(w(tube([(x, y(x), -.13) for x in np.linspace(a, b - 1e-3, 41)], .008, 5, caps=False)).color(WHITE).gloss(.2))
        for k in range(n):
            x = (xs[k] + xs[k + 1]) / 2
            t = np.array([(-.085, 0), (0, -.20), (.085, 0)], F)
            m.add(w(poly(t[::-1], .012, .004).move(x, y(x), -.13)).color(cols[k % len(cols)]).gloss(.25).emit(.08))


def room_3(m):
    """Маленькая лавка: шахматный пол, деревянные панели, полосатые обои."""
    rnd = np.random.default_rng(3)
    for p in (on_z, on_x):
        m.add(p(rbox(7.2, WALL, .20, .02, 0, sub=.5).move(3.4 if p is on_z else 3.6, WALL / 2, .10)).color('#EADFFF').gloss(.15))
        for k in range(28):
            m.add(p(quad(.25, 1.98, 5).move(.125 + k * .25, 2.02, -.006)).color('#CDB8FA' if k % 2 else '#E3D6FF').gloss(.15).thin())
        for k in range(20):
            m.add(p(rbox(.335, .92, .035, .014, 1, sub=.35).move(.175 + k * .35, .54, -.012)).color('#7C58E6').shade(1.05, .85).gloss(.4))
        m.add(p(rbox(7.0, .075, .09, .022, 1, sub=.45).move(3.5, 1.03, -.04)).color(WHITE).gloss(.5))
    floor(m, 10, lambda i, j: '#7D5EDB' if (i + j) % 2 else '#D6C8F0', rnd, '#5B45A0', t=.011, bev=.010, gloss=.62, jitter=.012)
    slab(m, '#5B3FB0')
    caps(m, WHITE, .5)
    base(m, WHITE, .16)
    window(m, on_z, 3.12, 2.12, .86, .78, WHITE, '#FFE9A8', curtain=V)
    clock(m, on_x, 5.65, 2.05, GOLD)
    frame(m, on_x, 4.85, 1.98, .44, .54, GOLD, '#33205E', pic_ghost())
    frame(m, on_x, 6.42, 1.98, .44, .54, GOLD, '#FFF2D0', pic_brain())
    frame(m, on_x, 1.62, 2.12, .50, .60, V, '#25D9DE', pic_star(WHITE))
    flags(m, (V, WHITE, GOLD, WHITE))


def room_4(m):
    """Лавка побогаче: бирюзовые арки и крупная плитка."""
    rnd = np.random.default_rng(4)
    for p in (on_z, on_x):
        m.add(p(rbox(7.2, WALL, .20, .02, 0, sub=.5).move(3.4 if p is on_z else 3.6, WALL / 2, .10)).color('#5236A6').gloss(.3))
        for k in range(5):
            x = .72 + k * 1.39
            arch = lambda q, x=x: extr(smin(np.maximum(np.abs(q[:, 0] - x) - .54, np.maximum(q[:, 1] - 1.95, .22 - q[:, 1])), np.maximum(np.hypot(q[:, 0] - x, q[:, 1] - 1.95) - .54, 1.90 - q[:, 1]), .01), q[:, 2] + .004, .034, .008)
            m.add(p(sdf(arch, (x - .6, .16, -.05), (x + .6, 2.55, .03), .045, 420).color('#7F63E0').shade(1.12, .86).gloss(.35).thin()))
            a = np.linspace(0, np.pi, 13)
            m.add(p(tube([(x + .54, .22, -.024)] + [(x + np.cos(t) * .54, 1.95 + np.sin(t) * .54, -.024) for t in a] + [(x - .54, .22, -.024)], .017, 7)).color(TEAL).gloss(.7).emit(.55))
        m.add(p(rbox(7.0, .05, .05, .014, 1, sub=.5).move(3.5, 2.80, -.03)).color('#FFE9A8').emit(1.05).noao(), p(halo_tube([(.05, 2.80, -.05), (3.5, 2.80, -.05), (6.95, 2.80, -.05)], .13, '#FFD98A', .32)))
    floor(m, 7, lambda i, j: '#B7A6E2' if (i + j) % 2 else '#A491D8', rnd, '#7A63C0', t=.011, bev=.010, gloss=.75, jitter=.010)
    for i in range(1, 7):
        for j in range(1, 7):
            m.add(flat(tile(.17, .17, .006, .008).rot('z', 45)).move(i, .0005, j).color(TEAL if (i + j) % 2 else V).gloss(.8).noao())
    slab(m, '#4A2F9C')
    caps(m, TEAL, .6, .12)
    base(m, '#F1ECFD', .15)
    clock(m, on_x, 5.65, 2.05, TEAL)
    frame(m, on_x, 1.42, 1.75, .46, .56, GOLD, '#33205E', pic_ghost())
    frame(m, on_z, 2.86, 2.05, .46, .56, GOLD, '#FFF2D0', pic_star(V))


def room_5(m):
    """Ночной ларёк: тёмный глянец и неон."""
    rnd = np.random.default_rng(5)
    for p in (on_z, on_x):
        m.add(p(rbox(7.2, WALL, .20, .02, 0, sub=.5).move(3.4 if p is on_z else 3.6, WALL / 2, .10)).color('#2C1B5A').gloss(.45))
        for k in range(7):
            m.add(p(rbox(.94, 1.12, .05, .03, 1, sub=.4).move(.5 + k, .74, -.018)).color('#3D2880').shade(1.1, .85).gloss(.7).thin())
            m.add(p(rbox(.94, 1.36, .05, .03, 1, sub=.4).move(.5 + k, 2.08, -.018)).color('#35226F' if k % 2 else '#3A2678').shade(1.12, .9).gloss(.7).thin())
        for y, c in ((1.345, V2), (.115, TEAL)):
            m.add(p(rbox(6.96, .030, .035, .010, 1, sub=.8).move(3.5, y, -.040)).color(c).emit(1.35).noao(), p(halo_tube([(.05, y, -.05), (3.5, y, -.05), (6.95, y, -.05)], .14, c, .42)))
    floor(m, 7, lambda i, j: '#43308A' if (i + j) % 2 else '#4C379A', rnd, '#22D3EE', t=.011, bev=.007, gloss=.95, jitter=.012)
    m.parts[-50].emit(.7)
    for k in range(1, 7):
        for a, b in (((k, .004, .05), (k, .004, 6.95)), ((.05, .004, k), (6.95, .004, k))):
            m.add(halo_tube([a, tuple((np.array(a) + b) / 2), b], .045, TEAL if k % 2 else V2, .30, seg=6))
    slab(m, '#2C1B5A')
    m.add(rbox(7.1, .035, .03, .01, 1).move(3.5, -.02, -.105).color(V2).emit(1.3).noao(), rbox(.03, .035, 7.1, .01, 1).move(-.105, -.02, 3.5).color(V2).emit(1.3).noao())
    caps(m, V2, .7, 1.15, .05)
    # Неоновая луна со звёздами.
    a = np.linspace(np.radians(60), np.radians(300), 19)
    moon = [(3.05 + np.cos(t) * .36, 2.18 + np.sin(t) * .36, -.09) for t in a]
    b = np.linspace(np.radians(285), np.radians(75), 13)
    moon += [(3.19 + np.cos(t) * .28, 2.18 + np.sin(t) * .325, -.09) for t in b]
    m.add(on_z(tube(moon, .020, 7, closed=True)).color(GOLD).emit(1.4).noao(), on_z(halo_tube(moon, .085, GOLD, .5, True)))
    for x, y, r, c in ((3.52, 2.42, .10, TEAL), (3.66, 2.06, .07, PINK), (2.56, 2.44, .075, GREEN)):
        s = star(5, r, .5) + np.array([x, y])
        pts = [(q[0], q[1], -.085) for q in s]
        m.add(on_z(tube(pts, .012, 6, closed=True)).color(c).emit(1.4).noao(), on_z(halo_tube(pts, .055, c, .45, True)))
    clock(m, on_x, 5.65, 2.05, V2)


# ---------------------------------------------------------------- вывеска

def bag_monster(o, glow=False):
    """Фирменный знак: пакет из магазина, который оказался монстром. o — функция размещения детали."""
    e = .30 if glow else .06
    body = lambda p: extr(s_poly(p[:, :2], [(-.33, -.42), (.33, -.42), (.40, .34), (-.40, .34)]) - .03, p[:, 2], .26, .05)
    ps = [sdf(body, (-.5, -.5, -.2), (.5, .42, .2), .030, 520).color('#25D9DE').shade(1.12, .78).gloss(.55).emit(e)]
    zig = [(-.385, .385)] + [(-.385 + k * .77 / 10, .385 if k % 2 == 0 else .335) for k in range(1, 10)] + [(.385, .385), (.372, .235), (-.372, .235)]
    ps.append(prism(zig, .03, .006, z=-.142).color('#0FB3BE').gloss(.5).emit(e))
    for z in (-.09, .09):
        ps.append(tube(bez((-.17, .34, z), (-.20, .66, z), (.20, .66, z), (.17, .34, z), n=11), .026, 7).color(GOLD).gloss(.6).emit(e))
    for x, y, r, dx in ((-.155, .105, .150, .03), (.185, .130, .108, -.03)):
        ps += [ball(r, 18, 12).scale(1, 1, .5).move(x, y, -.13).color('#FFFFFF').gloss(.9).emit(.12 + e).noao(), ball(r * .52, 14, 10).scale(1, 1, .5).move(x + dx, y - .01, -.13 - r * .36).color('#33135E').gloss(.95).noao(), ball(r * .17, 8, 6).move(x + dx + r * .16, y + r * .18, -.13 - r * .60).color('#FFFFFF').emit(1).noao()]
    mouth = [(-.25, -.115), (.25, -.115), (.215, -.235), (.10, -.315), (-.10, -.315), (-.215, -.235)]
    ps.append(prism(mouth, .03, .008, z=-.140).color('#3A1159').gloss(.4).noao())
    for x, w, h in ((-.175, .075, .085), (-.06, .055, .050), (.055, .055, .050), (.170, .075, .085)):
        ps.append(prism([(x - w / 2, -.112), (x + w / 2, -.112), (x + w * .12, -.112 - h), (x - w * .12, -.112 - h)], .035, .008, z=-.158).color('#FFFFFF').gloss(.6).emit(e).noao())
    ps.append(ball(.095, 12, 8).scale(1, .42, .22).move(.02, -.285, -.152).color('#FF6FA8').gloss(.5).noao())
    return [o(p) for p in ps]


def emblem(m, x, y, s, bone, glow=False):
    m.add(*[p.thin() for p in bag_monster(lambda p: p.scale(s, s, s).move(x, y - .02, -.02).bone(bone), glow)])


def sign(m, tier):
    """Вывеска над стеной z=7: начало координат — середина верхнего края стены. Буквы c0..c10 — отдельные кости."""
    rnd = np.random.default_rng(8)
    H = .50
    top, _ = text('MONSTER', H, .11, .028, 300, .035)
    low, _ = text('MART', H, .11, .028, 300, .055)
    letters = [(m_.move(0, .98, -.10), c, .98 + H / 2) for m_, c in top] + [(m_.move(-.52, .24, -.10), c - .52, .24 + H / 2) for m_, c in low]
    for k, (_, cx, cy) in enumerate(letters):
        m.bone(f'c{k}', 'root', (cx, cy, -.10))
    m.bone('mark', 'root', (1.18, .50, -.12))
    W, HH, cy = 3.86, 1.52, .86
    for s in (1, -1):
        m.add(rbox(.12, .5, .12, .02, 1).move(s * 1.35, .02, .10).color(['#6E4526', '#5B3FB0', '#1E1338', '#C98A2C'][tier]).gloss(.4))
    if tier == 0:
        for k in range(5):
            m.add(rbox(W + rnd.uniform(-.14, .10), .285, .06, .014, 1, sub=.45).rot('z', rnd.uniform(-1.0, 1.0)).move(rnd.uniform(-.04, .04), .285 + k * .298, .02).color(['#8A5A3A', '#A9744C', '#96653F', '#A9744C', '#8A5A3A'][k]).shade(1.06, .84).gloss(.1))
        for s in (1, -1):
            m.add(rbox(.11, 1.55, .05, .012, 1, sub=.4).move(s * 1.52, .87, .065).color('#6E4526').gloss(.1))
        for k, (g, cx, cy_) in enumerate(letters):
            a = rnd.uniform(-5, 5)
            if k == 4:
                g.rot('z', 24, (cx - .12, cy_ + .2, 0)).move(0, -.05, 0)
            else:
                g.rot('z', a, (cx, cy_, 0))
            m.add(g.color('#D9CBB8' if k % 3 else '#C9B8C8').shade(1.04, .84).gloss(.15).bone(f'c{k}').thin())
        emblem(m, 1.18, .50, .78, 'mark')
        return
    if tier == 1:
        m.add(rbox(W, HH, .10, .10, 2, sub=.4).move(0, cy, .02).color('#6D45E0').shade(1.12, .82).gloss(.5))
        ring = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1] - cy, p[:, 2] * 0], 1), (0, 0, 0), (W / 2, HH / 2, 1), .10)) - .040, np.abs(p[:, 2] + .035) - .045) - .012
        m.add(sdf(ring, (-W / 2 - .1, cy - HH / 2 - .1, -.13), (W / 2 + .1, cy + HH / 2 + .1, .06), .035, 1500).color(GOLD).gloss(.7))
        cols = [WHITE] * 7 + [GOLD] * 4
        em = .30
    elif tier == 2:
        m.add(rbox(W, HH, .10, .10, 2, sub=.4).move(0, cy, .02).color('#1B1038').gloss(.8))
        cols = [GREEN] * 7 + [V2] * 4
        em = 1.25
    else:
        m.add(rbox(W, HH, .10, .10, 2, sub=.4).move(0, cy, .02).color('#33186E').shade(1.2, .8).gloss(.9))
        ring = lambda p: np.maximum(np.abs(s_box(np.stack([p[:, 0], p[:, 1] - cy, p[:, 2] * 0], 1), (0, 0, 0), (W / 2, HH / 2, 1), .10)) - .055, np.abs(p[:, 2] + .035) - .05) - .014
        m.add(sdf(ring, (-W / 2 - .12, cy - HH / 2 - .12, -.14), (W / 2 + .12, cy + HH / 2 + .12, .06), .035, 1700).color(GOLD).gloss(.95).emit(.12))
        cr = np.array([(-.34, 0), (.34, 0), (.42, .36), (.20, .18), (0, .44), (-.20, .18), (-.42, .36)], F) + np.array([0, cy + HH / 2 + .02], F)
        m.add(poly(cr, .12, .03).color(GOLD).gloss(.95).emit(.2))
        for q in ((-.42, .40), (0, .48), (.42, .40)):
            m.add(ball(.060, 10, 8).move(q[0], cy + HH / 2 + .02 + q[1], 0).color(V2).emit(1).gloss(.95), ball(.16, 10, 8).move(q[0], cy + HH / 2 + .02 + q[1], 0).color(V2).halo(.5))
        cols = [WHITE] * 7 + [GOLD] * 4
        em = .95
    for k, (g, cx, cy_) in enumerate(letters):
        m.add(g.color(cols[k]).shade(1.02, .92).gloss(.6).emit(em).bone(f'c{k}').thin())
        if tier >= 2:
            hc = cols[k] if tier == 2 else (V2 if k < 7 else GOLD)
            m.add(ball(.42, 12, 9).scale(.95, 1, .35).move(cx, cy_, -.10).color(hc).halo(.36).bone(f'c{k}'))
    emblem(m, 1.18, .50, .82, 'mark', tier >= 2)
    if tier == 1 or tier == 3:   # лампочки по рамке: кости b0 и b1 мигают по очереди
        m.bone('b0', 'root', (0, 0, 0)).bone('b1', 'root', (0, 0, 0))
        n, per = 34, 2 * (W + HH)
        for k in range(n):
            t = k / n * per
            if t < W: q = (-W / 2 + t, cy + HH / 2)
            elif t < W + HH: q = (W / 2, cy + HH / 2 - (t - W))
            elif t < 2 * W + HH: q = (W / 2 - (t - W - HH), cy - HH / 2)
            else: q = (-W / 2, cy - HH / 2 + (t - 2 * W - HH))
            c = '#FFE9A8' if tier == 1 else ('#FFF3C4' if k % 2 else V2)
            m.add(ball(.033, 8, 6).move(q[0], q[1], -.10).color(c).emit(1.3).noao().bone(f'b{k % 2}'), ball(.095, 8, 6).move(q[0], q[1], -.10).color(c).halo(.42).bone(f'b{k % 2}'))
    if tier == 2:
        r = [(-W / 2, cy - HH / 2 + .1), (-W / 2, cy + HH / 2 - .1), (-W / 2 + .1, cy + HH / 2), (W / 2 - .1, cy + HH / 2), (W / 2, cy + HH / 2 - .1), (W / 2, cy - HH / 2 + .1), (W / 2 - .1, cy - HH / 2), (-W / 2 + .1, cy - HH / 2)]
        pts = [(x, y, -.055) for x, y in r]
        m.add(tube(pts, .026, 8, closed=True).color(TEAL).emit(1.35).noao(), halo_tube(pts, .13, TEAL, .5, True))


# ---------------------------------------------------------------- лампы на кронштейнах

def lamp(m, tier):
    """Начало координат — точка крепления к стене, лампа свисает на 0.95 м в комнату (-Z)."""
    m.bone('swing', 'root', (0, 0, -.95))
    c = ['#54466E', V, '#1E1338', GOLD][tier]
    m.add(cyl(.09, .04, .012, 14).rot('x', 90).move(0, 0, -.02).color(c).gloss(.6))
    m.add(tube([(0, 0, -.02), (0, .05, -.5), (0, .02, -.95)], .022, 7).color(c).gloss(.6))
    if tier == 0:
        m.add(tube([(0, .02, -.95), (.01, -.18, -.95), (0, -.34, -.95)], .009, 6).color('#1B1328').gloss(.3).bone('swing'), cyl(.036, .075, .010, 12).move(0, -.37, -.95).color('#2A2140').gloss(.5).bone('swing'))
        m.add(ball(.074, 14, 10).scale(1, 1.12, 1).move(0, -.465, -.95).color('#FFE2A0').emit(1.5).noao().bone('swing'), ball(.26, 14, 10).move(0, -.465, -.95).color('#FFC96B').halo(.5).bone('swing'))
    elif tier == 1:
        m.add(tube([(0, .02, -.95), (0, -.20, -.95)], .009, 6).color(WHITE).gloss(.4).bone('swing'))
        m.add(lathe([(.012, -.20), (.045, -.21), (.10, -.26), (.19, -.37), (.235, -.43), (.225, -.435), (.17, -.37), (.08, -.27), (0, -.24)][::-1], 22).move(0, 0, -.95).color(V).gloss(.6).bone('swing'))
        m.add(ball(.105, 14, 10).move(0, -.405, -.95).color('#FFF0C2').emit(1.4).noao().bone('swing'), ball(.36, 14, 10).move(0, -.43, -.95).color('#FFD98A').halo(.5).bone('swing'))
    elif tier == 2:
        for s in (1, -1):
            m.add(tube([(s * .36, .02, -.95), (s * .36, -.24, -.95)], .007, 5).color('#8C7BB8').gloss(.7).bone('swing'))
        m.add(tube([(-.36, .02, -.95), (.36, .02, -.95)], .016, 7).color('#8C7BB8').gloss(.7))
        m.add(rbox(.98, .055, .12, .024, 1).move(0, -.25, -.95).color('#1E1338').gloss(.8).bone('swing'))
        for z, q in ((-.985, TEAL), (-.915, V2)):
            m.add(tube([(-.44, -.292, z), (.44, -.292, z)], .021, 8).color(q).emit(1.4).noao().bone('swing'), halo_tube([(-.44, -.30, z), (0, -.30, z), (.44, -.30, z)], .13, q, .5).bone('swing'))
    else:
        m.add(tube([(0, .02, -.95), (0, -.16, -.95)], .012, 6).color(GOLD).gloss(.9).bone('swing'), ball(.06, 12, 9).move(0, -.20, -.95).color(GOLD).gloss(.95).bone('swing'))
        for k in range(6):
            a = k * np.pi / 3
            d = np.array([np.sin(a), 0, np.cos(a)], F)
            o = np.array([0, -.20, -.95], F)
            m.add(tube([o, o + d * .15 + [0, -.10, 0], o + d * .27 + [0, -.04, 0]], .013, 6).color(GOLD).gloss(.95).bone('swing'))
            m.add(ball(.048, 10, 8).scale(1, 1.3, 1).move(*(o + d * .27 + [0, .02, 0])).color('#FFF3C4').emit(1.4).noao().bone('swing'), ball(.15, 10, 8).move(*(o + d * .27 + [0, .02, 0])).color('#FFD98A').halo(.42).bone('swing'))
            m.add(ball(.026, 8, 6).scale(1, 1.6, 1).move(*(o + d * .21 + [0, -.17, 0])).color('#D79BFF').gloss(1).emit(.5).bone('swing'))
        m.add(ball(.055, 10, 8).scale(1, 1.5, 1).move(0, -.36, -.95).color('#D79BFF').gloss(1).emit(.6).bone('swing'))
    m.socket('light', 'swing', (0, -.45, -.95))


# ---------------------------------------------------------------- дверь (лицом к +Z, то есть на улицу)

def door(m, tier):
    m.bone('doorL', 'root', (-.60, 0, 0)).bone('doorR', 'root', (.60, 0, 0)).bone('board', 'root', (0, 2.18, 0))
    if tier == 0:
        for s in (1, -1):
            m.add(rbox(.13, 2.16, .16, .018, 1, sub=.4).move(s * .665, 1.08, 0).rot('z', s * -.6).color('#7A4D30').shade(1.05, .8).gloss(.12))
            n = 'doorR' if s > 0 else 'doorL'
            for k in range(3):
                m.add(rbox(.178, .92 + (.05, -.03, .02)[k], .035, .010, 1, sub=.35).move(s * (.10 + k * .185), .98, 0).color(['#A9744C', '#8A5A3A', '#B57F52'][k]).shade(1.05, .85).gloss(.12).bone(n))
            for y in (.68, 1.24):
                m.add(rbox(.54, .08, .055, .012, 1).move(s * .285, y, 0).color('#6E4526').gloss(.12).bone(n))
        m.add(rbox(1.62, .17, .19, .018, 1, sub=.4).move(0, 2.17, 0).rot('z', 1.2).color('#6E4526').gloss(.12))
        for s in (1, -1):
            m.add(tube([(s * .30, 2.10, .10), (s * .27, 1.98, .11)], .008, 5).color('#D9CBB8').bone('board'))
        m.add(rbox(.78, .27, .035, .012, 1, sub=.3).rot('z', -3).move(0, 1.86, .11).color('#C99566').gloss(.12).bone('board'))
        ls, _ = text('OPEN', .15, .022, .006, 110, .02)
        for g, _c in ls:
            m.add(g.rot('y', 180).rot('z', -3).move(0, 1.785, .135).color(WHITE).gloss(.2).bone('board').noao())
        return
    f, tr = [None, ('#F1ECFD', V), (INDIGO, TEAL)][tier]
    for s in (1, -1):
        m.add(rbox(.15, 2.30, .24, .04, 2, sub=.4).move(s * .675, 1.15, 0).color(f).shade(1.02, .85).gloss(.65))
        m.add(tube([(s * .675, .12, .125), (s * .675, 1.2, .125), (s * .675, 2.22, .125)], .018, 7).color(tr).gloss(.7).emit([0, .25, 1.35][tier]))
        if tier == 2:
            m.add(halo_tube([(s * .675, .12, .13), (s * .675, 1.2, .13), (s * .675, 2.22, .13)], .11, TEAL, .5))
        n = 'doorR' if s > 0 else 'doorL'
        for y in (.05, 2.05):
            m.add(rbox(.585, .07, .045, .014, 1).move(s * .295, y, 0).color(tr if tier == 1 else '#4A3690').gloss(.6).bone(n))
        for x in (.022, .568):
            m.add(rbox(.045, 2.06, .045, .014, 1).move(s * x, 1.05, 0).color(tr if tier == 1 else '#4A3690').gloss(.6).bone(n))
        g = [None, '#9AD8FF', V2][tier]
        m.add(quad(.52, 1.96, 1).move(s * .295, 1.05, .010).rot('y', 0).color(g).glow().bone(n), quad(.52, 1.96, 1).rot('y', 180).move(s * .295, 1.05, -.010).color(g).glow().bone(n))
        m.parts[-1].e[:] = m.parts[-2].e[:] = [0, .17, .30][tier]
        m.add(rbox(.022, .30, .035, .010, 1).move(s * .085, 1.08, .035).color(GOLD).gloss(.9).bone(n))
    m.add(rbox(1.60, .46, .28, .06, 2, sub=.35).move(0, 2.46, 0).color(f if tier == 1 else '#1B1038').shade(1.02, .9).gloss(.7))
    ls, _ = text('OPEN', .25, .05, .016, 150, .035)
    for g, cx in ls:
        m.add(g.rot('y', 180).move(0, 2.335, .165).color(GREEN).emit(1.35).noao().bone('board'), ball(.24, 12, 9).scale(1, 1, .4).move(-cx, 2.46, .165).color(GREEN).halo(.38).bone('board'))
    if tier == 1:   # полосатый навес
        for k in range(8):
            x = -.77 + k * .22
            m.add(rbox(.218, .025, .62, .010, 1, sub=.3).rot('x', 24).move(x, 2.70, .30).color(V if k % 2 else WHITE).gloss(.3), sdf(lambda p, x=x: extr(np.maximum(np.hypot(p[:, 0] - x, p[:, 1] - 2.565) - .108, p[:, 1] - 2.58), p[:, 2] - .585, .022, .006), (x - .13, 2.43, .55), (x + .13, 2.60, .62), .014, 90).color(V if k % 2 else WHITE).gloss(.3))
    else:
        r = [(-.80, 2.25, .15), (-.80, 2.67, .15), (.80, 2.67, .15), (.80, 2.25, .15)]
        m.add(tube(r, .018, 7, closed=True).color(V2).emit(1.35).noao(), halo_tube(r, .10, V2, .5, True))


# ---------------------------------------------------------------- хлам гаража и уличные предметы

def tire(x, y, z, r=.33, w=.20, tilt=0):
    a = np.linspace(0, 2 * np.pi, 21)[:-1]
    ps = [lathe([(r * .58, -w * .42), (r * .80, -w * .5), (r * .96, -w * .36), (r, 0), (r * .96, w * .36), (r * .80, w * .5), (r * .58, w * .42)], 22).color('#3A3050').gloss(.35)]
    return [p.rot('x', tilt).move(x, y, z) for p in ps]


def junk_a(m):
    """Хлам на месте второй полки: покрышки, ящик, старый телевизор."""
    m.add(*tire(-.52, .11, .02), *tire(-.49, .32, .05), *tire(-.54, .53, .0))
    m.add(*tire(.02, .33, .30, tilt=78))
    m.add(rbox(.62, .46, .48, .02, 1, sub=.25).move(.55, .23, -.05).color('#A9744C').shade(1.05, .8).gloss(.12))
    for x in (.29, .81):
        m.add(rbox(.07, .48, .50, .012, 1).move(x, .235, -.05).color('#7A4D30').gloss(.12))
    m.add(rbox(.50, .38, .40, .05, 2, sub=.25).rot('y', 8).move(.52, .66, -.05).color('#7D6B9E').shade(1.06, .85).gloss(.4), rbox(.32, .25, .03, .02, 1).rot('y', 8).move(.48, .67, .155).color('#241A3C').gloss(.95))
    for k in (0, 1):
        m.add(cyl(.024, .03, .008, 10).rot('x', 90).rot('y', 8).move(.715, .72 - k * .09, .125).color(GOLD).gloss(.6))
    m.add(tube([(.50, .85, -.05), (.36, 1.12, -.06)], .008, 5).color('#C9BEE6').gloss(.8), tube([(.54, .85, -.05), (.70, 1.10, -.04)], .008, 5).color('#C9BEE6').gloss(.8), ball(.018, 7, 5).move(.36, 1.12, -.06).color(RED), ball(.018, 7, 5).move(.70, 1.10, -.04).color(RED))


def junk_b(m):
    """Хлам на месте третьей полки: бочка, коробки, велосипедное колесо, конус."""
    m.add(lathe([(0, 0), (.27, 0), (.29, .02), (.29, .25), (.305, .27), (.29, .29), (.29, .52), (.305, .54), (.29, .56), (.29, .80), (.27, .82), (.25, .80), (0, .79)], 24).move(-.55, 0, -.02).color(lambda v, n: mix(hexc('#3E8E86'), hexc('#B5714F'), smooth(.3, .9, np.sin(v[:, 0] * 9 + v[:, 1] * 7) * np.sin(v[:, 2] * 11 + 1) * 1.2))).gloss(.4))
    m.add(rbox(.56, .40, .46, .014, 1, sub=.3).rot('y', -8).move(.20, .20, -.06).color('#C4864A').shade(1.05, .82).gloss(.12), rbox(.10, .405, .465, .006, 1).rot('y', -8).move(.20, .20, -.06).color('#E3C08C').gloss(.3))
    m.add(rbox(.44, .30, .38, .014, 1, sub=.3).rot('y', 13).move(.16, .55, -.06).color('#D79A5B').shade(1.05, .82).gloss(.12))
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    m.add(tube([(np.cos(t) * .30, np.sin(t) * .30, 0) for t in a], .024, 7, closed=True).rot('x', -14).move(.62, .33, .20).color('#2A2140').gloss(.3))
    for k in range(6):
        t = k * np.pi / 6
        m.add(tube([(np.cos(t) * .29, np.sin(t) * .29, 0), (-np.cos(t) * .29, -np.sin(t) * .29, 0)], .005, 4, caps=False).rot('x', -14).move(.62, .33, .20).color('#C9BEE6').gloss(.8))
    m.add(rbox(.30, .03, .30, .012, 1).move(-.02, .015, .32).color('#FF8B3D').gloss(.3), lathe([(.115, .03), (.082, .15), (.06, .24), (.028, .36), (0, .37)], 16).move(-.02, 0, .32).color(lambda v, n: np.where(((v[:, 1] > .13) & (v[:, 1] < .23))[:, None], hexc(WHITE), hexc('#FF8B3D'))).gloss(.35))


def street_lamp(m):
    m.add(cyl(.13, .16, .03, 14).move(0, .08, 0).color('#3B2C5C').gloss(.5), cyl(.055, 2.9, .012, 12, r2=.040).move(0, 1.6, 0).color('#4A3690').gloss(.6))
    m.add(tube(bez((0, 3.0, 0), (0, 3.45, 0), (.45, 3.50, 0), (.62, 3.22, 0), n=11), .034, 8).color('#4A3690').gloss(.6))
    m.add(lathe([(.02, .16), (.06, .13), (.16, .02), (.17, 0), (.155, 0), (.05, .10), (0, .11)][::-1], 18).move(.62, 3.06, 0).color('#6D45E0').gloss(.6))
    m.add(ball(.115, 14, 10).move(.62, 3.03, 0).color('#FFE9B0').emit(1.5).noao(), ball(.52, 14, 10).move(.62, 3.0, 0).color('#FFC96B').halo(.42))
    for y in (.55, .62):
        m.add(cyl(.066, .02, .006, 12).move(0, y, 0).color(TEAL).gloss(.6))
    m.socket('light', 'root', (.62, 2.9, 0))


def hidden_button(m):
    """Тайная кнопка у пола под первой кассой, лицом к -Z. Колпачок — отдельная кость: он вдавливается."""
    m.bone('cap', 'root', (0, .11, -.03))
    m.add(rbox(.21, .21, .05, .022, 2).move(0, .11, 0).color('#2A1F45').gloss(.6), cyl(.078, .03, .008, 20).rot('x', 90).move(0, .11, -.03).color(GOLD).gloss(.9))
    m.add(ball(.058, 18, 12).scale(1, 1, .75).move(0, .11, -.046).color(RED).emit(1).gloss(.9).noao().bone('cap'))
    m.add(ball(.19, 14, 10).move(0, .11, -.06).color(RED).halo(.55).bone('cap'))
def trash(m):
    """Мусорный бак, в котором живёт кто-то глазастый."""
    m.bone('lid', 'root', (0, .74, -.24)).bone('eyes', 'root', (0, .74, .02))
    m.add(cyl(.27, .70, .03, 20, r2=.31).move(0, .36, 0).color('#5B8E8A').shade(1.05, .8).gloss(.5))
    for k in range(10):
        a = k * np.pi / 5
        m.add(rbox(.045, .54, .03, .012, 1).rot('y', np.degrees(a)).move(np.sin(a) * .288, .37, np.cos(a) * .288).color('#4B7A78').gloss(.5))
    m.add(cyl(.33, .05, .02, 22).move(0, .72, 0).color('#6FA8A2').gloss(.55))
    m.add(cyl(.335, .06, .025, 22).move(0, .78, 0).color('#6FA8A2').gloss(.6).bone('lid'), ball(.29, 16, 8).scale(1, .32, 1).move(0, .80, 0).color('#7BB8B1').gloss(.6).bone('lid'), tube([(-.08, .885, 0), (-.05, .93, 0), (.05, .93, 0), (.08, .885, 0)], .014, 6).color('#3E6664').gloss(.6).bone('lid'))
    m.add(ball(.245, 14, 8).scale(1, .5, 1).move(0, .70, 0).color('#1B1030').noao().bone('eyes'))
    for s in (1, -1):
        m.add(ball(.068, 12, 9).move(s * .085, .78, .13).color('#E9FF9C').emit(1.1).noao().bone('eyes'), ball(.032, 10, 7).scale(.6, 1.3, .6).move(s * .085, .78, .188).color('#1B1030').noao().bone('eyes'))


def hydrant(m):
    c = RED
    m.add(cyl(.17, .06, .02, 16).move(0, .03, 0).color('#B32747').gloss(.6), cyl(.115, .44, .02, 16, r2=.105).move(0, .27, 0).color(c).shade(1.06, .85).gloss(.7), cyl(.14, .04, .014, 16).move(0, .47, 0).color('#B32747').gloss(.6), ball(.115, 14, 9).scale(1, .75, 1).move(0, .49, 0).color(c).gloss(.75), cyl(.035, .05, .01, 6).move(0, .595, 0).color(GOLD).gloss(.8))
    for s in (1, -1):
        m.add(cyl(.05, .09, .012, 12).rot('z', 90).move(s * .14, .34, 0).color(GOLD).gloss(.7))
    m.add(cyl(.062, .08, .014, 12).rot('x', 90).move(0, .30, .13).color(GOLD).gloss(.7))


def plant(m):
    """Хищный цветок в горшке: стебли — кости, покачиваются."""
    m.bone('s0', 'root', (0, .40, 0)).bone('s1', 'root', (-.08, .40, .04)).bone('s2', 'root', (.08, .40, .05)).bone('jaw', 's0', (.02, 1.02, .02))
    m.add(lathe([(0, 0), (.19, 0), (.21, .02), (.25, .32), (.285, .33), (.29, .41), (.265, .42), (.25, .38), (0, .37)], 22).color('#F1ECFD').shade(1.02, .85).gloss(.5), cyl(.248, .03, .008, 20).move(0, .372, 0).color('#4A3357').gloss(.1))
    m.add(cyl(.2615, .06, .006, 22, r2=.267).move(0, .20, 0).scale(.93, 1, .93).color(V).gloss(.5))
    m.add(tube(bez((0, .38, 0), (.06, .62, -.02), (-.08, .80, .02), (.0, 1.0, .02), n=9), .034, 8).color('#3FBF6A').gloss(.4).bone('s0'))
    head = lambda p: smax(s_ball(p, (.02, 1.10, .05), .165), -(p[:, 1] - 1.085 + (p[:, 2] - .05) * .25), .015)
    m.add(sdf(head, (-.2, .9, -.2), (.25, 1.32, .3), .017, 420).color('#E05BB0').shade(1.12, .88).gloss(.6).bone('s0'))
    low = lambda p: smax(s_ball(p, (.02, 1.10, .05), .158), (p[:, 1] - 1.075 + (p[:, 2] - .05) * .45), .015)
    m.add(sdf(low, (-.2, .9, -.2), (.25, 1.32, .3), .017, 340).color('#C93F9A').shade(1.1, .85).gloss(.6).bone('jaw'))
    rnd = np.random.default_rng(6)
    for k in range(8):
        a, y = rnd.uniform(-1.6, 1.6), rnd.uniform(1.15, 1.24)
        r = np.sqrt(max(.165 ** 2 - (y - 1.10) ** 2, 0))
        m.add(ball(.022, 7, 5).scale(1, 1, 1).move(.02 + np.sin(a) * r, y, .05 + np.cos(a) * r).color('#FFD3F4').gloss(.5).bone('s0').noao())
    for k in range(7):
        a = -1.15 + k * .383
        m.add(lathe([(.017, 0), (.012, -.03), (0, -.055)][::-1], 6).move(.02 + np.sin(a) * .150, 1.078 - np.cos(a) * .035, .05 + np.cos(a) * .150).color(WHITE).gloss(.6).bone('s0').noao())
    for b, x, s in (('s1', -.08, -1), ('s2', .08, 1)):
        m.add(tube(bez((x, .38, .04), (x + s * .05, .58, .08), (x + s * .20, .66, .08), n=7), .018, 6).color('#3FBF6A').gloss(.4).bone(b))
        leaf = lambda p, x=x, s=s: s_ell(np.stack([(p[:, 0] - x - s * .30) * .94 + (p[:, 1] - .66) * s * .34, -(p[:, 0] - x - s * .30) * s * .34 + (p[:, 1] - .66) * .94, p[:, 2] - .09], 1), (0, 0, 0), (.15, .022, .075))
        m.add(sdf(leaf, (min(x + s * .1, x + s * .5), .52, -.02), (max(x + s * .1, x + s * .5), .82, .2), .014, 200).color('#55D97C').shade(1.1, .85).gloss(.5).bone(b))
    for a in (30, 100, 170, 240, 310):
        t = np.radians(a)
        m.add(tube(bez((np.sin(t) * .10, .38, np.cos(t) * .10), (np.sin(t) * .24, .52, np.cos(t) * .24), (np.sin(t) * .36, .40, np.cos(t) * .36), n=7), [.012, .020, .028, .032, .028, .018, .006], 6).color('#2FA65A').gloss(.4))


def bench(m):
    for k in range(3):
        m.add(rbox(1.3, .045, .13, .014, 1, sub=.4).move(0, .43, -.14 + k * .15).color('#8B6BE8').gloss(.35))
    for k in range(2):
        m.add(rbox(1.3, .13, .04, .014, 1, sub=.4).rot('x', -10).move(0, .62 + k * .17, -.27 - k * .03).color('#8B6BE8').gloss(.35))
    for s in (1, -1):
        m.add(tube([(s * .5, 0, .16), (s * .5, .40, .14), (s * .5, .41, -.20), (s * .5, .86, -.31)], .022, 7).color('#2A2140').gloss(.6), tube([(s * .5, 0, -.26), (s * .5, .41, -.20)], .022, 7).color('#2A2140').gloss(.6))


def drone(m):
    """Дрон доставки: приносит коробки на склад."""
    m.bone('body', 'root', (0, 0, 0))
    for k in range(4):
        a = np.radians(45 + 90 * k)
        m.bone(f'r{k}', 'body', (np.sin(a) * .40, .12, np.cos(a) * .40))
    m.add(sdf(lambda p: s_ell(p, (0, 0, 0), (.25, .13, .25)), (-.3, -.2, -.3), (.3, .2, .3), .028, 620).color('#F1ECFD').shade(1.05, .8).gloss(.7).bone('body'))
    m.add(cyl(.255, .045, .018, 24).color(V).gloss(.7).bone('body'), ball(.105, 14, 10).scale(1, 1, .6).move(0, .005, .20).color('#1B1030').gloss(.95).bone('body'), ball(.055, 12, 9).scale(1, 1, .5).move(0, .005, .255).color(TEAL).emit(1.2).noao().bone('body'), ball(.16, 12, 9).move(0, .005, .25).color(TEAL).halo(.4).bone('body'))
    for k in range(4):
        a = np.radians(45 + 90 * k)
        d = np.array([np.sin(a), 0, np.cos(a)], F)
        m.add(tube([d * .2, d * .40 + [0, .06, 0]], .022, 7).color('#6D45E0').gloss(.6).bone('body'), cyl(.045, .08, .014, 12).move(*(d * .40 + [0, .08, 0])).color('#6D45E0').gloss(.6).bone('body'))
        for q in (0, 90):
            m.add(rbox(.36, .008, .035, .003, 1).rot('y', q).move(*(d * .40 + [0, .135, 0])).color('#C9BEE6').gloss(.6).bone(f'r{k}'))
        m.add(ball(.018, 7, 5).move(*(d * .43 + [0, .03, 0])).color(GREEN if k < 2 else RED).emit(1.4).noao().bone('body'))
    for s in (1, -1):
        m.add(tube([(s * .15, -.08, 0), (s * .24, -.20, 0), (s * .20, -.30, 0)], .014, 6).color('#8C7BB8').gloss(.8).bone('body'))
    m.socket('cargo', 'body', (0, -.62, 0))


def street(m):
    """Тротуар, дорога и площадка вокруг магазина."""
    rnd = np.random.default_rng(10)
    m.add(flat(quad(44, 60, 14)).move(-2, -.14, 4).color('#2A1F45').gloss(.15))
    # Дорога: асфальт и разметка.
    m.add(flat(quad(8.2, 52, 12)).move(-7.35, -.115, 5).color('#3A2F58').gloss(.22))
    for k in range(17):
        m.add(flat(tile(.16, 1.5, .006, .01)).move(-7.35, -.112, -18 + k * 3).color('#E9DEFF').gloss(.2).noao())
    for x in (-3.45, -11.25):
        for k in range(26):
            m.add(flat(tile(.09, 1.96, .005, .008)).move(x, -.112, -20 + k * 2).color('#FFD98A').gloss(.2).noao())
    for k in range(8):   # переход напротив двери
        m.add(flat(tile(.52, 2.0, .006, .01)).move(-10.7 + k * .95, -.111, 2.6).color('#E9DEFF').gloss(.2).noao())
    # Тротуар с бордюром.
    cs = ['#8D7FB4', '#8577AC', '#968ABD']
    for i in range(4):
        for j in range(46):
            m.add(flat(tile(.70, .70, .014, .014)).move(-.45 - i * .714, -.014, -12.6 + j * .714).color(hexc(cs[rnd.integers(3)]) * rnd.uniform(.96, 1.04)).gloss(.22))
    for j in range(24):
        m.add(rbox(.20, .22, 1.36, .035, 1).move(-3.05, -.105, -12.3 + j * 1.4).color('#B7A9DD').gloss(.25))
    # Площадка перед открытой стороной (z < 0).
    for i in range(18):
        for j in range(11):
            m.add(flat(tile(.98, .98, .012, .016)).move(.52 + i, -.026, -.62 - j).color(hexc('#5C4C86' if (i + j) % 2 else '#544580') * rnd.uniform(.96, 1.04)).gloss(.25))
    # Газон за стенами и за площадкой.
    for (w, d, x, z) in ((14, 6.0, 6.8, 10.3), (6.5, 12, 10.6, 3.5)):
        m.add(rbox(w, .10, d, .03, 1, sub=1.6).move(x, -.09, z).color('#2C3563').gloss(.1))
    # Люк.
    m.add(cyl(.47, .02, .008, 28).move(-5.4, -.108, -1.2).color('#4B3E6E').gloss(.6))
    m.add(tube([(-5.4 + np.sin(a) * .39, -.098, -1.2 + np.cos(a) * .39) for a in np.linspace(0, 2 * np.pi, 29)], .016, 6).color('#8574B0').gloss(.7).noao())
    m.add(prism(star(5, .24, .5), .012, .004).rot('x', -90).rot('y', 45).move(-5.4, -.096, -1.2).color('#8574B0').gloss(.7).noao())


def building(m, x, z, w, d, h, col, rnd, trim, crown=0):
    m.add(rbox(w, h, d, .08, 1, sub=1.4).move(x, h / 2 - .1, z).color(col).shade(1.10, .72).gloss(.3))
    m.add(rbox(w + .18, .16, d + .18, .04, 1).move(x, h - .06, z).color(trim).gloss(.4), rbox(w + .10, .10, d + .10, .03, 1).move(x, h * .5, z).color(trim).gloss(.4))
    warm = ['#FFD98A', '#FFC46B', '#B79BFF', '#7FE7F2', '#FF9CCB']
    nx, ny, nz = max(1, int(w / .85)), max(2, int((h - .8) / .95)), max(1, int(d / .85))
    for j in range(ny):
        y = .85 + j * (h - .9) / ny
        for i in range(nx):
            on = rnd.random() < .58
            c = warm[rnd.integers(5)] if on else '#231744'
            m.add(rbox(.46, .56, .05, .012, 0).move(x - w / 2 + (i + .5) * w / nx, y, z - d / 2 - .012).color('#1E1338').gloss(.4), quad(.36, .46).move(x - w / 2 + (i + .5) * w / nx, y, z - d / 2 - .040).color(c).emit(.85 if on else 0).gloss(.8).noao())
        for i in range(nz):
            on = rnd.random() < .58
            c = warm[rnd.integers(5)] if on else '#231744'
            m.add(rbox(.05, .56, .46, .012, 0).move(x - w / 2 - .012, y, z - d / 2 + (i + .5) * d / nz).color('#1E1338').gloss(.4), quad(.36, .46).rot('y', 90).move(x - w / 2 - .040, y, z - d / 2 + (i + .5) * d / nz).color(c).emit(.85 if on else 0).gloss(.8).noao())
    if crown == 1:     # водонапорная башня
        for a in (0, 90, 180, 270):
            t = np.radians(a + 45)
            m.add(tube([(x + np.sin(t) * .34, h, z + np.cos(t) * .34), (x + np.sin(t) * .26, h + .6, z + np.cos(t) * .26)], .03, 5).color('#1E1338'))
        m.add(cyl(.46, .72, .04, 16).move(x, h + .95, z).color('#8A5A7A').gloss(.3), lathe([(.52, h + 1.30), (0, h + 1.72)], 16).move(x, 0, z).color('#5B3F7A').gloss(.3))
    elif crown == 2:   # антенна с огоньком
        m.add(tube([(x, h, z), (x, h + 1.5, z)], [.035, .015], 5).color('#1E1338'), ball(.07, 9, 7).move(x, h + 1.55, z).color(RED).emit(1.5).noao(), ball(.28, 9, 7).move(x, h + 1.55, z).color(RED).halo(.5))
    elif crown == 3:   # купол обсерватории с телескопом
        m.add(cyl(min(w, d) * .38, .30, .04, 20).move(x, h + .12, z).color('#5B45A0').gloss(.4), ball(min(w, d) * .36, 18, 10).scale(1, .9, 1).move(x, h + .22, z).color('#C05BC9').shade(1.1, .8).gloss(.7).emit(.08))
        m.add(cyl(.16, .95, .03, 14, r2=.20).rot('x', -38).rot('y', 38).move(x - .42, h + 1.02, z - .54).color('#E9DEFF').gloss(.7), ball(.17, 12, 8).move(x - .62, h + 1.38, z - .80).color('#7FE7F2').emit(.9).noao())
    elif crown == 4:   # крыша-шатёр
        m.add(lathe([(min(w, d) * .62, h), (min(w, d) * .30, h + .75), (0, h + 1.8)], 4).rot('y', 45).move(x * 0, 0, 0).move(x, 0, z).color('#5B2F8F').gloss(.35))


def city(m):
    """Ночной город за стенами магазина."""
    rnd = np.random.default_rng(12)
    P = ['#3D2B70', '#45307C', '#34255F', '#4A2F78', '#2F2A66']
    T = ['#5B45A0', '#6D4FB8', '#4A3690']
    k = 0
    for x, z, w, d, h, c in ((1.2, 11.2, 2.6, 2.4, 5.4, 2), (4.4, 11.6, 2.9, 2.6, 6.8, 1), (7.8, 11.4, 2.7, 2.5, 5.6, 3), (11.6, 11.2, 3.0, 2.8, 7.6, 0), (11.4, 7.6, 2.8, 2.6, 5.2, 4), (11.6, 4.0, 2.6, 2.8, 6.6, 1), (11.3, .6, 2.6, 2.4, 5.0, 2),
                          (2.6, 15.4, 3.2, 2.8, 8.6, 0), (6.4, 15.6, 3.0, 2.8, 9.6, 2), (15.4, 9.4, 3.0, 3.0, 9.2, 2), (15.6, 5.2, 3.0, 3.0, 8.6, 3), (15.4, 1.0, 3.0, 2.8, 8.0, 1), (15.2, 14.2, 3.4, 3.2, 10.5, 1),
                          (-13.6, 3.4, 2.8, 3.0, 4.6, 0), (-13.6, 8.0, 2.8, 3.2, 5.6, 1), (-13.6, 12.6, 2.8, 3.0, 6.6, 3)):
        building(m, x, z, w, d, h, P[k % 5], rnd, T[k % 3], c)
        k += 1
    # Неоновые вертикальные вывески.
    for x, y, z, c in ((2.75, 3.9, 9.9, PINK), (9.95, 4.6, 9.75, GREEN), (10.1, 3.6, 5.55, TEAL)):
        m.add(rbox(.12, 1.5, .42, .03, 1).move(x, y, z).color(DEEP).gloss(.5))
        for q in range(4):
            m.add(rbox(.03, .20, .24, .01, 0).move(x - .07, y + .50 - q * .33, z).color(c).emit(1.35).noao())
        m.add(ball(.62, 12, 9).scale(.35, 1.4, .7).move(x - .08, y, z).color(c).halo(.45))
    # Кусты вдоль газона.
    for x, z, r in ((.9, 8.3, .42), (1.7, 8.5, .34), (8.3, 6.3, .40), (8.6, 5.6, .32), (8.4, 1.6, .44), (8.7, .9, .33), (5.6, 8.4, .36)):
        m.add(sdf(lambda p, r=r: s_ball(p, (0, 0, 0), r) + .03 * np.sin(p[:, 0] * 16) * np.sin(p[:, 1] * 17) * np.sin(p[:, 2] * 15), (-r * 1.3,) * 3, (r * 1.3,) * 3, r / 5, 240).move(x, r * .6, z).color('#3E9E78').shade(1.25, .6).gloss(.2))


ALL = {}


def simple(name, fn, shadow=False, skip=(), **kw):
    def run():
        m = Model(name)
        fn(m)
        if shadow:
            m.shadow(skip=skip, yaws=shadow if isinstance(shadow, tuple) else (0,))
        m.save(**kw)
    ALL[name] = run


for i, fn in enumerate((room_1, room_2, room_3, room_4, room_5)):
    simple(f'room_{i + 1}', fn, ao=.9, strength=.95, floor=.30)
for i in range(4):
    simple(f'sign_{i}', lambda m, i=i: sign(m, i), ao=.35)
    simple(f'lamp_{i}', lambda m, i=i: lamp(m, i), ao=.2)
for i in range(3):
    simple(f'door_{i}', lambda m, i=i: door(m, i), shadow=(270,), skip=('doorL', 'doorR'), ao=.35, ground=True)
for fn, yaw in ((junk_a, 180), (junk_b, 270), (street_lamp, 0), (trash, 0), (hydrant, 0), (plant, 0), (bench, 270)):
    simple(fn.__name__, fn, shadow=(yaw,), ao=.45, ground=True)
simple('drone', drone, ao=.2)
simple('hidden_button', hidden_button, ao=.3)


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
