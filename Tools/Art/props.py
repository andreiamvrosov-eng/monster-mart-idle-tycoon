"""Товары, мебель и оборудование. Запуск: python3 props.py [имя ...]
Мебель смотрит вдоль +Z (к покупателю). Сокеты s0..s14 — места для товаров на полке."""
import sys
from mm.geo import *
from mm.char import patch, snap, disc
from mm.bake import Model
from mm.text3d import text

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'
INDIGO, DEEP, LILAC = '#2B1B52', '#1E1338', '#E4DBFA'


# ---------------------------------------------------------------- товары

def product(name, build, light=False):
    """light — облегчённая копия для полки: там стоят сразу 15 штук."""
    import mm.geo as geo
    keep = geo.QUALITY, geo.SEG
    if light:
        geo.QUALITY, geo.SEG = .17, .42
    m = Model(name)
    build(m)
    m.save(ao=.12, ground=True, strength=.9)
    geo.QUALITY, geo.SEG = keep


def jelly_brains(m):
    m.add(lathe([(0, .0), (.070, .0), (.086, .006), (.094, .030), (.106, .090), (.118, .098), (.120, .108), (.110, .112), (.098, .104), (0, .100)], 22).color(lambda v, n: np.where((v[:, 1] > .088)[:, None], hexc('#FFFFFF'), hexc(V))).gloss(.6))
    for k in range(10):
        a = k / 10 * 2 * np.pi
        m.add(tube([(np.sin(a) * .090, .022, np.cos(a) * .090), (np.sin(a) * .105, .086, np.cos(a) * .105)], .0085, 5).color('#D8C6FF').gloss(.6))

    def brain(p):
        q = p - np.array([0, .158, 0], F)
        w = np.sin(48 * q[:, 0] + 4 * np.sin(33 * q[:, 2]) + 3 * np.sin(39 * q[:, 1])) * np.sin(43 * q[:, 2] + 4 * np.sin(29 * q[:, 0]))
        return s_ell(p, (0, .152, 0), (.108, .088, .102)) - .0075 * np.tanh(w * 2) + .012 * np.exp(-(q[:, 0] / .010) ** 2)
    m.add(sdf(brain, (-.14, .07, -.14), (.14, .27, .14), .0065, 1000).color(lambda v, n: mix(hexc('#E9559A'), hexc('#FFA6D2'), smooth(.12, .235, v[:, 1]))).gloss(.96).emit(.10))


def space_soda(m):
    m.add(lathe([(0, .002), (.050, .0), (.056, .006), (.066, .024), (.068, .034), (.068, .196), (.064, .208), (.056, .220), (.056, .226), (.050, .227), (.048, .221), (0, .220)], 22).color(
        lambda v, n: mix(mix(hexc('#3B2BD9'), hexc('#2FA8FF'), smooth(.03, .20, v[:, 1])), hexc('#DDE7F5'), np.maximum(1 - smooth(.026, .032, v[:, 1]), smooth(.198, .206, v[:, 1])))).gloss(.9))
    c = lambda p: np.hypot(p[:, 0], p[:, 2]) - .068
    m.add(patch(c, disc((0, .118), .032), (-.05, .07, .02), (.05, .17, .1), .0055, 260, .003, .006).color(GOLD).gloss(.7).emit(.25))
    ring = lambda p: np.abs(np.hypot((p[:, 0] * .94 + (p[:, 1] - .118) * .34) / 1.0, (-p[:, 0] * .34 + (p[:, 1] - .118) * .94) / .30) - .047) - .0075
    m.add(patch(c, ring, (-.062, .07, .01), (.062, .17, .1), .0050, 420, .006, .006).color(WHITE).gloss(.7).emit(.2))
    for x, y in ((-.030, .172), (.034, .066), (.028, .176)):
        m.add(patch(c, lambda p, x=x, y=y: s_poly(np.stack([p[:, 0] - x, p[:, 1] - y], 1), star(4, .011, .35)), (x - .015, y - .015, .02), (x + .015, y + .015, .1), .003, 60, .003, .004).color(WHITE).emit(.5).noao())
    m.add(tube([(.018, .222, .0), (.026, .275, .004), (.030, .292, .006), (.052, .312, .012)], .0085, 7).color('#FF7AB6').gloss(.5))


def ghost_ice_cream(m):
    m.add(lathe([(0, .0), (.050, .0), (.056, .004), (.066, .072), (.074, .076), (.080, .082), (.082, .108), (.078, .114), (0, .112)], 20).color('#E7A658').gloss(.25))
    for k in range(9):
        a = k / 9 * 2 * np.pi
        for s in (1, -1):
            m.add(tube([(np.sin(a) * .0535, .006, np.cos(a) * .0535), (np.sin(a + s * .42) * .0665, .072, np.cos(a + s * .42) * .0665)], .0035, 4, caps=False).color('#B97733').gloss(.2))

    def g(p):
        a = np.arctan2(p[:, 0], p[:, 2])
        d = s_ell(p, (0, .165, 0), (.082, .078, .080))
        d = smin(d, s_cap(p, (0, .225, 0), (.030, .280, -.012), .036, .008), .035)
        return smin(d, s_ell(p, (0, .120, 0), (.090 + .008 * np.sin(a * 7), .022, .090 + .008 * np.sin(a * 7))), .02)
    m.add(sdf(g, (-.12, .08, -.12), (.12, .31, .12), .0068, 900).color(lambda v, n: mix(hexc('#C9B2FF'), hexc('#FFFFFF'), smooth(.11, .19, v[:, 1]))).gloss(.7).emit(.12))
    for s in (1, -1):
        m.add(patch(g, disc((s * .026, .178), .0125, 1.45), (s * .026 - .02, .15, .03), (s * .026 + .02, .21, .12), .004, 110, .002, .005).color('#2A1646').gloss(.9).noao())
        m.add(ball(.0042, 6, 5).move(*(snap(g, (s * .026 - .004, .186, .09)) + np.array([0, 0, .004], F))).color('#FFFFFF').emit(1).noao())
        m.add(ball(.0105, 8, 6).scale(1, .65, .4).move(*snap(g, (s * .050, .158, .07))).color('#FF9CCB').noao())
    m.add(patch(g, disc((0, .158), .0085), (-.02, .14, .03), (.02, .18, .12), .0035, 60, .002, .005).color('#5A1B4A').noao())


def moon_cookies(m):
    cres = lambda x, y: smax(np.hypot(x, y) - .105, -(np.hypot(x - .050, y - .018) - .078), .012)
    f = lambda p: extr(cres(p[:, 0] - .010, p[:, 1] - .128), p[:, 2] - .030, .052, .022) - .004 * np.sin(p[:, 0] * 90) * np.sin(p[:, 1] * 80)
    m.add(sdf(f, (-.13, .0, -.03), (.14, .26, .09), .0070, 800).color(lambda v, n: mix(hexc('#E0943A'), hexc('#FFD98A'), smooth(-.1, .8, n[:, 2]) * .8 + .1)).gloss(.3))
    for x, y in ((-.062, .125), (-.058, .172), (-.040, .080), (-.022, .208), (.012, .052), (-.080, .150), (.052, .044)):
        m.add(ball(.0135, 7, 5).scale(1, 1, .55).move(*snap(f, (x + .01, y, .09))).color('#5B2E1E').gloss(.5).noao())
    g = lambda p: s_cyl(np.stack([p[:, 0] - .060, p[:, 2] + .048, p[:, 1] - .082], 1), (0, 0, 0), .080, .044, .018)
    m.add(sdf(g, (-.04, -.01, -.09), (.16, .18, .0), .0080, 420).color(lambda v, n: mix(hexc('#D98B34'), hexc('#FFCF78'), smooth(-.1, .8, n[:, 2]) * .8 + .1)).gloss(.3))
    for x, y in ((.085, .112), (.108, .070), (.070, .140), (.112, .125)):
        m.add(ball(.0135, 7, 5).scale(1, 1, .5).move(x, y, -.026).color('#5B2E1E').gloss(.5).noao())


def batteries(m):
    def cell(x, z, h, r, ang, main):
        ps = [lathe([(0, 0), (r * .86, 0), (r, .010), (r, h * .40), (r * .999, h * .41), (r, h - .014), (r * .90, h), (0, h)], 20).color(lambda v, n: np.where((v[:, 1] < h * .405)[:, None], hexc('#33204F'), hexc(main))).gloss(.8),
              cyl(r * .42, .026, .006, 14).move(0, h + .010, 0).color(GOLD).gloss(.9),
              cyl(r * 1.015, .012, .004, 20).move(0, h * .41, 0).color(WHITE).gloss(.7)]
        c = lambda p: np.hypot(p[:, 0], p[:, 2]) - r
        b = np.array([(.012, .046), (-.020, -.004), (-.002, -.004), (-.012, -.046), (.020, .008), (.002, .008)], F) * (r / .055)
        ps.append(patch(c, lambda p: s_poly(np.stack([p[:, 0], p[:, 1] - h * .60], 1), b[::-1]), (-.035, h * .30, 0), (.035, h * .92, r * 1.4), .0042, 220, .003, .006).color('#FFF27A').emit(.7).noao())
        for p in ps:
            m.add(p.rot('y', ang).move(x, 0, z))
    cell(-.040, .030, .205, .058, 8, '#58E847')
    cell(.066, -.034, .168, .050, -16, '#25D9DE')


PRODUCTS = dict(jelly_brains=jelly_brains, space_soda=space_soda, ghost_ice_cream=ghost_ice_cream, moon_cookies=moon_cookies, batteries=batteries)


# ---------------------------------------------------------------- мелочи

def coin(m):
    a = lathe([(0, -.030), (.34, -.030), (.36, -.034), (.40, -.052), (.455, -.056), (.49, -.040), (.50, 0), (.49, .040), (.455, .056), (.40, .052), (.36, .034), (.34, .030), (0, .030)], 30).rot('x', 90)
    r = np.hypot(a.v[:, 0], a.v[:, 1])
    a.c = np.where((r < .37)[:, None], hexc('#F2A91E'), hexc('#FFD447'))
    m.add(a.gloss(.95).emit(.22))
    st = star(5, .25, .52)
    for s in (1, -1):
        m.add(sdf(lambda p: extr(s_poly(p[:, :2], st), p[:, 2] - s * .032, .040, .014), (-.3, -.3, s * .032 - .05), (.3, .3, s * .032 + .05), .018, 420).color('#FFE98A').gloss(.95).emit(.35))


def crystal(m):
    n = 6
    ring = lambda r, y, o=0.: [np.array([np.cos((k + o) / n * 2 * np.pi) * r, y, np.sin((k + o) / n * 2 * np.pi) * r], F) for k in range(n)]
    lo, a, b, hi = np.array([0, -.5, 0], F), ring(.30, -.10), ring(.30, .16), np.array([0, .5, 0], F)
    tris = []
    for k in range(n):
        q = (k + 1) % n
        tris += [(lo, a[q], a[k]), (a[k], a[q], b[q]), (a[k], b[q], b[k]), (b[k], b[q], hi)]
    v = np.array(tris, F).reshape(-1, 3)
    nn = np.repeat(np.cross(v[1::3] - v[0::3], v[2::3] - v[0::3]), 3, 0)
    nn /= np.linalg.norm(nn, axis=1, keepdims=True)
    nn *= np.sign((nn * v).sum(1))[:, None]
    g = fix_winding(Mesh(v, nn, np.arange(len(v)).reshape(-1, 3)))
    shade = np.repeat(np.tile([.80, .95, 1.0, 1.12], n) * np.repeat([1.0, .82, 1.1, .9, 1.15, .86], 4), 3)
    g.c = np.clip(mix(hexc('#8A3CF0'), hexc('#D79BFF'), smooth(-.4, .45, v[:, 1])) * shade[:, None], 0, 1)
    m.add(g.gloss(1).emit(.35).noao())


def box(m):
    m.bone('flapL', 'root', (-.30, .44, 0)).bone('flapR', 'root', (.30, .44, 0)).bone('flapF', 'root', (0, .44, .24)).bone('flapB', 'root', (0, .44, -.24))
    c, c2 = '#D79A5B', '#B87C42'
    t = .022
    m.add(rbox(.62, t, .50, .008, 1, sub=.2).move(0, t / 2, 0).color(c2))
    for s in (1, -1):
        m.add(rbox(.62, .44, t, .009, 1, sub=.16).move(0, .22, s * .24).color(c).shade(1.05, .85).gloss(.12))
        m.add(rbox(t, .44, .48, .009, 1, sub=.16).move(s * .30, .22, 0).color(c).shade(1.05, .85).gloss(.12))
        m.add(rbox(.31, .018, .49, .008, 1, sub=.2).move(-s * .155, .445, 0).color('#E3AC70').gloss(.12).bone('flap' + ('R' if s > 0 else 'L')) if False else rbox(.305, .018, .49, .008, 1, sub=.2).move(s * .1525, .447, 0).color('#E3AC70').gloss(.12).bone('flap' + ('R' if s > 0 else 'L')))
        m.add(rbox(.58, .016, .235, .007, 1, sub=.2).move(0, .430, s * .1175).color(c2).gloss(.12).bone('flap' + ('F' if s > 0 else 'B')))
        m.add(rbox(.085, .30, .006, .002, 0).move(0, .30, s * .2525).color(V).gloss(.5).thin())
        m.add(prism(star(5, .062, .5), .010, .003).rot('y', 0 if s < 0 else 180).move(-.19, .16, s * .254).color('#6D45E0').gloss(.4).thin())
        m.add(rbox(.13, .09, .006, .003, 0).move(.18, .13, s * .252).color('#FFF6E6').gloss(.2).thin())
    m.socket('inside', 'root', (0, .20, 0))


def basket(m):
    """Корзинка покупателя. Ручка поворачивается."""
    m.bone('handle', 'root', (0, .13, 0))
    for y, w, d in ((.012, .20, .13), (.070, .225, .15), (.128, .25, .17)):
        a = np.linspace(0, 2 * np.pi, 21)[:-1]
        sq = lambda t: (np.sign(np.cos(t)) * np.abs(np.cos(t)) ** .5 * w / 2, np.sign(np.sin(t)) * np.abs(np.sin(t)) ** .5 * d / 2)
        m.add(tube([(sq(t)[0], y, sq(t)[1]) for t in a], .0085 if y > .1 else .006, 6, closed=True).color(V if y > .1 else V2).gloss(.5))
    m.add(rbox(.205, .010, .135, .004, 1).move(0, .010, 0).color('#6D45E0').gloss(.3))
    for k in range(7):
        x = -.09 + k * .03
        for s in (1, -1):
            m.add(tube([(x * .95, .012, s * .066), (x * 1.15, .128, s * .085)], .0045, 4, caps=False).color('#B794FF').gloss(.5))
    for s in (1, -1):
        for z in (-.035, 0, .035):
            m.add(tube([(s * .101, .012, z), (s * .125, .128, z * 1.2)], .0045, 4, caps=False).color('#B794FF').gloss(.5))
    t = np.linspace(0, np.pi, 11)
    m.add(tube([(np.cos(q) * .118, .130 + np.sin(q) * .105, 0) for q in t], .0085, 6).color(TEAL).gloss(.5).bone('handle'))
    m.socket('content', 'root', (0, .02, 0))


def tray(m):
    """Поднос с пустым местом для новой полки: пунктирная разметка на полу."""
    for x in np.linspace(-.88, .88, 8):
        for s in (1, -1):
            m.add(rbox(.15, .012, .045, .005, 1).move(x, .008, s * .33).color(TEAL).emit(.9).noao())
    for z in (-.17, 0, .17):
        for s in (1, -1):
            m.add(rbox(.045, .012, .11, .005, 1).move(s * .96, .008, z).color(TEAL).emit(.9).noao())
    m.add(rbox(.32, .014, .085, .006, 1).move(0, .009, 0).color(TEAL).emit(.9).noao(), rbox(.085, .014, .32, .006, 1).move(0, .009, 0).color(TEAL).emit(.9).noao())


# ---------------------------------------------------------------- полки

ROWS = ((.215, .185), (.665, .040), (1.115, -.105))   # высота доски и сдвиг товара по z
SLOTS = (-.74, -.37, 0., .37, .74)
SIDE = [(-.33, 0), (.37, 0), (.38, .27), (.235, .72), (.09, 1.16), (.03, 1.44), (-.33, 1.44)]


def side_panel(x, th, r=.03, tris=520):
    pts = SIDE[::-1]
    return sdf(lambda p: extr(s_poly(np.stack([p[:, 2], p[:, 1]], 1), pts), p[:, 0] - x, th, r), (x - th, -.03, -.38), (x + th, 1.49, .43), .024, tris)


def front_line(x, off=0.):
    return [(x, y, z + off) for z, y in ((.385, .05), (.392, .27), (.245, .72), (.102, 1.16), (.044, 1.42))]


def shelf(m, tier):
    for r, (y, z) in enumerate(ROWS):
        for c, x in enumerate(SLOTS):
            m.socket(f's{r * 5 + c}', 'root', (x, y + .012, z))
    front = [.37, .225, .08]
    if tier == 0:
        rnd = np.random.default_rng(11)
        w1, w2, w3 = '#A9744C', '#8A5A3A', '#C08A5C'
        for s in (1, -1):
            for k, (z0, z1, h) in enumerate(((-.33, -.10, 1.44), (-.09, .13, 1.12), (.14, .37, .66))):
                pl = rbox(.045, h + rnd.uniform(-.03, .03), z1 - z0 - .012, .012, 1, sub=.3).move(s * .965, h / 2, (z0 + z1) / 2).rot('x', rnd.uniform(-1.2, 1.2), (s * .965, 0, 0))
                m.add(pl.color([w1, w2, w3][(k + (s > 0)) % 3]).shade(1.08, .8).gloss(.12))
                for q in (.12, h - .12):
                    m.add(ball(.013, 7, 5).move(s * .990, q, (z0 + z1) / 2).color('#5E5470').gloss(.7).noao())
        for k in range(5):
            h = 1.36 + rnd.uniform(-.07, .10)
            m.add(rbox(.375, h, .03, .010, 1, sub=.32).move(-.76 + k * .38, h / 2 + .05, -.315).rot('z', rnd.uniform(-.8, .8), (-.76 + k * .38, .6, 0)).color([w2, w1, w2, w3, w1][k]).shade(1.05, .8).gloss(.1))
        for r, (y, z) in enumerate(ROWS):
            d = front[r] + .30
            tilt = (0, -1.1, .7)[r]
            for q in range(2):
                m.add(rbox(1.90, .042, d / 2 - .008, .012, 1, sub=.28).move(0, y - .012, -.30 + d * (q + .5) / 2).rot('z', tilt, (0, y, 0)).color([w3, w1][q]).shade(1.1, .85).gloss(.14))
            for x in (-.86, .86):
                m.add(ball(.012, 7, 5).move(x, y + .010, front[r] - .06).color('#5E5470').gloss(.7).noao())
        m.add(rbox(.44, .20, .022, .008, 1).rot('z', 9).move(.42, 1.37, -.285).color('#D9B48A').gloss(.1))
        for q in ((.24, 1.32), (.60, 1.43)):
            m.add(ball(.012, 7, 5).move(q[0], q[1], -.268).color('#5E5470').gloss(.7).noao())
        for k in range(4):   # паутинка
            a = np.radians(8 + k * 25)
            m.add(tube([(-.935, 1.10, -.29), (-.935 + np.sin(a) * .26, 1.10 - np.cos(a) * .26, -.285)], .0028, 4, caps=False).color('#EDE7FF').noao())
        for q in (.10, .17, .24):
            m.add(tube([(-.935 + np.sin(np.radians(a)) * q, 1.10 - np.cos(np.radians(a)) * q * (1 - .06 * np.sin(np.radians(a * 7.2))), -.285) for a in np.linspace(8, 83, 8)], .0025, 4, caps=False).color('#EDE7FF').noao())
        return
    body, trim, board, lip = [None, ('#CBBCEB', V, '#D9CEF2', V), (INDIGO, TEAL, '#4A3690', TEAL), ('#E9CF8E', GOLD, '#7A52C8', GOLD)][tier]
    gl = [0, .55, .85, .9][tier]
    for s in (1, -1):
        m.add(side_panel(s * .965, .062).color(body).shade(1.04, .82).gloss(gl))
        m.add(tube(front_line(s * .965), .024 if tier != 2 else .017, 8).color(trim).gloss(.8).emit([0, 0, 1.25, .12][tier]))
        if tier == 2:
            m.add(tube(front_line(s * .965), .075, 8).color(TEAL).halo(.55))
        if tier == 1:
            m.add(prism(star(5, .105, .5), .016, .005).rot('y', 90 if s < 0 else -90).move(s * 1.000, .62, -.02).color(V).gloss(.6).thin())
        else:
            for q in (.34, .50, .66):
                m.add(rbox(.012, .030, .34 - (q - .34) * .4, .005, 1).move(s * .999, q, -.06).color([None, None, V2, GOLD][tier]).emit([0, 0, 1.1, .1][tier]).gloss(.7).noao())
    m.add(rbox(1.90, 1.40, .035, .012, 1, sub=.3).move(0, .72, -.315).color([None, '#A894DE', '#38246B', '#4F2F96'][tier]).shade(1.05, .85).gloss(gl * .7))
    for r, (y, z) in enumerate(ROWS):
        d = front[r] + .30
        m.add(rbox(1.88, .040, d, .014, 1, sub=.26).move(0, y - .012, -.30 + d / 2).color(board).shade(1.02, .9).gloss(gl))
        m.add(rbox(1.88, .066, .026, .012, 1, sub=.4).move(0, y - .012, front[r] + .006).color(lip).gloss(.75).emit([0, 0, .9, .1][tier]))
        if tier == 2:
            m.add(tube([(-.92, y - .012, front[r] + .02), (0, y - .012, front[r] + .02), (.92, y - .012, front[r] + .02)], .065, 8).color(TEAL).halo(.42))
        else:
            for x in SLOTS:
                m.add(rbox(.13, .046, .010, .004, 0).move(x, y - .012, front[r] + .021).color(WHITE).gloss(.3).emit(.15).thin())
    # Козырёк.
    if tier == 1:
        m.add(rbox(2.02, .17, .24, .055, 2, sub=.35).move(0, 1.485, -.215).color(V).shade(1.1, .85).gloss(.6))
        m.add(prism(star(5, .062, .5), .030, .009).rot('y', 180).move(0, 1.485, -.090).color(GOLD).gloss(.7).emit(.25).thin())
        for s in (1, -1):
            m.add(rbox(.50, .030, .012, .005, 0).move(s * .42, 1.485, -.092).color('#D8C6FF').gloss(.5).emit(.2).thin())
    if tier == 2:
        m.add(rbox(2.02, .18, .22, .05, 2, sub=.35).move(0, 1.49, -.225).color(INDIGO).gloss(.9))
        zz = [(-.80, 1.49), (-.45, 1.49), (-.34, 1.54), (-.20, 1.44), (-.08, 1.49), (.08, 1.49), (.20, 1.54), (.34, 1.44), (.45, 1.49), (.80, 1.49)]
        m.add(tube([(x, y, -.108) for x, y in zz], .014, 7).color(V2).emit(1.4).gloss(.5).noao(), tube([(x, y, -.105) for x, y in zz], .062, 7).color(V2).halo(.6))
    if tier == 3:
        m.add(rbox(2.04, .16, .26, .05, 2, sub=.35).move(0, 1.48, -.205).color(GOLD).shade(1.1, .82).gloss(.95).emit(.08))
        cr = [(-.17, 0), (.17, 0), (.21, .19), (.10, .10), (0, .23), (-.10, .10), (-.21, .19)]
        m.add(sdf(lambda p: extr(s_poly(np.stack([p[:, 0], p[:, 1] - 1.55], 1), cr), p[:, 2] + .20, .070, .018), (-.25, 1.52, -.26), (.25, 1.82, -.14), .0125, 460).color(GOLD).gloss(.95).emit(.15))
        for x, y in ((-.21, 1.755), (0, 1.80), (.21, 1.755)):
            m.add(ball(.034, 10, 8).move(x, y, -.20).color(V2).emit(.9).gloss(.9), ball(.085, 10, 8).move(x, y, -.20).color(V2).halo(.5))


# ---------------------------------------------------------------- касса

def register_old(m, x):
    b, o = 'register', lambda p: p.move(x, 0, 0).bone('register')
    m.add(o(rbox(.42, .13, .38, .03, 2).move(0, .905, 0).color('#8C5A34').shade(1.1, .85).gloss(.4)))
    body = lambda p: s_box(p, (0, 1.06, -.02), (.18, .12, .15), .06)
    m.add(o(sdf(lambda p: smax(body(p), (p[:, 1] - 1.12) * .82 + (p[:, 2] - .02) * -.57 * -1 - .02, .03), (-.22, .92, -.2), (.22, 1.22, .16), .014, 520).color('#C98A3C').shade(1.12, .85).gloss(.75)))
    for r in range(3):
        for c in range(4):
            m.add(o(cyl(.017, .022, .006, 10).rot('x', 35).move(-.095 + c * .063, 1.00 + r * .042, .150 - r * .030).color([WHITE, WHITE, RED][r] if c < 3 else GREEN).gloss(.6)))
    m.add(o(rbox(.30, .13, .05, .018, 1).move(0, 1.225, -.06).color('#8C5A34').gloss(.4)), o(rbox(.25, .08, .02, .008, 1).move(0, 1.228, -.088).color('#FFF3C4').emit(.5).gloss(.3)), o(rbox(.25, .08, .02, .008, 1).move(0, 1.228, -.032).color('#FFF3C4').emit(.5).gloss(.3)))
    m.add(o(tube([(.215, .98, 0), (.255, .98, 0), (.262, 1.05, .02)], .012, 7).color('#D9D2EC').gloss(.8)), o(ball(.026, 10, 7).move(.264, 1.07, .025).color(RED).gloss(.7)))
    m.add(rbox(.34, .085, .30, .015, 1).move(x, .900, .04).color('#6E4526').gloss(.3).bone('drawer'), ball(.018, 8, 6).move(x, .900, .20).color(GOLD).gloss(.9).bone('drawer'))


def register_new(m, x, body, trim, tier):
    o = lambda p: p.move(x, 0, 0).bone('register')
    m.add(o(rbox(.42, .10, .36, .035, 2).move(0, .895, 0).color(body).shade(1.05, .85).gloss(.7)))
    m.add(rbox(.35, .060, .30, .014, 1).move(x, .892, .035).color(trim).gloss(.6).bone('drawer'))
    m.add(o(cyl(.030, .16, .010, 12).move(0, 1.01, -.02).color('#C9BEE6').gloss(.8)))
    w, h = (.40, .27) if tier < 3 else (.44, .30)
    # Экран развёрнут к игроку, поэтому виден с камеры.
    for q in (m.add(o(rbox(w, h, .045, .020, 2).move(0, 1.20, 0).rot('x', -16, (0, 1.20, 0)).rot('y', 0).color(body).gloss(.75))),):
        pass
    scr = quad(w - .055, h - .055, 4)
    scr.move(0, 1.20, -.0245).rot('x', -16, (0, 1.20, 0))
    m.add(o(scr.screen()))
    scr2 = quad(w - .055, h - .055, 1).rot('y', 180).move(0, 1.20, .0245).rot('x', -16, (0, 1.20, 0)).color(trim).gloss(.8).emit([0, .35, .8, .3][tier])
    m.add(o(scr2))


def checkout(m, tier):
    # 4 и 5 — кассы под покраску: корпус яркий, а не белый, поэтому золотая касса выходит целиком золотой.
    # 4 — высшая ступень с голограммой, 5 — обычная.
    paint, tier = tier > 3, {4: 3, 5: 1}.get(tier, tier)
    m.bone('register', 'root', (.60, .85, 0)).bone('drawer', 'register', (.60, .895, 0)).bone('scan', 'root', (.02, .85, 0))
    m.socket('customer', 'root', (-.62, .87, .12)).socket('scan', 'root', (.02, .90, 0)).socket('bag', 'root', (1.0, .86, 0)).socket('register', 'root', (.60, 1.10, 0))
    if tier == 0:
        rnd = np.random.default_rng(4)
        cols = ['#A9744C', '#8A5A3A', '#C08A5C', '#96653F']
        for s in (1, -1):
            for k in range(8):
                m.add(rbox(.288, .74 + rnd.uniform(-.015, .015), .035, .010, 1, sub=.3).move(-1.02 + k * .291, .40, s * .345).color(cols[(k * 3 + (s > 0)) % 4]).shade(1.06, .78).gloss(.1))
            m.add(rbox(2.36, .07, .03, .010, 1, sub=.4).move(0, .13, s * .372).color('#7A4D30').gloss(.1), rbox(2.36, .07, .03, .010, 1, sub=.4).move(0, .68, s * .372).color('#7A4D30').gloss(.1))
            for x in (-1.05, -.35, .35, 1.05):
                m.add(ball(.014, 7, 5).move(x, .68, s * .390).color('#5E5470').gloss(.7).noao(), ball(.014, 7, 5).move(x, .13, s * .390).color('#5E5470').gloss(.7).noao())
            m.add(rbox(.035, .74, .66, .010, 1, sub=.3).move(s * 1.165, .40, 0).color('#8A5A3A').shade(1.05, .8).gloss(.1))
        for q in range(3):
            m.add(rbox(2.42, .05, .262, .014, 1, sub=.26).move(0, .815, -.27 + q * .27).color(['#C08A5C', '#B57F52', '#C99566'][q]).gloss(.22))
        m.add(prism(star(5, .17, .5), .018, .005).move(-.30, .40, -.392).color('#D8B28A').gloss(.1).thin())
        m.add(rbox(.52, .012, .40, .005, 1).move(-.12, .846, 0).color('#6D45E0').gloss(.2))
        m.add(lathe([(0, 0), (.055, 0), (.060, .008), (.050, .014), (.046, .020), (.034, .042), (.012, .052), (.010, .062), (0, .064)], 16).move(.24, .842, .22).color(GOLD).gloss(.95))
        register_old(m, .60)
        m.add(rbox(.24, .012, .05, .005, 1).move(.02, .857, 0).color(RED).emit(.7).noao().bone('scan'))
        return
    body, trim, top, belt = [None, ('#F1ECFD', V, WHITE, '#3B2C5C'), (INDIGO, TEAL, '#3A2872', DEEP), ('#FFF7E0', GOLD, WHITE, '#3B2C5C')][tier]
    gl, em = [0, .55, .9, .9][tier], [0, 0, 1.25, .12][tier]
    panel, mark = [None, '#DDD2F8', '#3A2872', '#F6E3B0'][tier], [None, V, V2, GOLD][tier]
    if paint:
        body, trim, top, gl, em, panel, mark = V, GOLD, '#A78BFA', .9, .12, '#7746EA', GOLD
    m.add(rbox(2.36, .74, .70, .07, 2, sub=.32).move(0, .42, 0).color(body).shade(1.03, .8).gloss(gl))
    m.add(rbox(2.26, .08, .62, .03, 1, sub=.4).move(0, .04, 0).color(DEEP).gloss(.3))
    m.add(rbox(2.46, .055, .80, .024, 2, sub=.26).move(0, .815, 0).color(top).gloss(gl))
    for s in (1, -1):
        m.add(rbox(2.30, .035, .016, .006, 1).move(0, .70, s * .356).color(trim).gloss(.7).emit(em).thin(), rbox(2.30, .035, .016, .006, 1).move(0, .16, s * .356).color(trim).gloss(.7).emit(em).thin())
        if tier == 2:
            for y in (.70, .16):
                m.add(tube([(-1.15, y, s * .366), (0, y, s * .366), (1.15, y, s * .366)], .075, 8).color(TEAL).halo(.5))
        for k in range(3):
            m.add(rbox(.62, .38, .014, .006, 1).move(-.74 + k * .74, .43, s * .354).color(panel).gloss(gl).thin())
    m.add(prism(star(5, .15, .5), .026, .008).move(0, .43, -.368).color(mark).gloss(.7).emit([0, .1, 1.3, .15][tier]).thin())
    if tier == 2:
        m.add(ball(.26, 14, 10).scale(1, 1, .25).move(0, .43, -.385).color(V2).halo(.5))
    m.add(prism(star(5, .15, .5), .026, .008).rot('y', 180).move(0, .43, .368).color(mark).gloss(.7).emit([0, .1, 1.3, .15][tier]).thin())
    # Лента и сканер.
    m.add(rbox(1.02, .030, .46, .012, 1, sub=.3).move(-.66, .848, 0).color(belt).gloss(.35))
    for k in range(9):
        m.add(rbox(.016, .010, .42, .004, 0).move(-1.10 + k * .11, .866, 0).color('#5A478A').gloss(.3))
    for s in (1, -1):
        m.add(rbox(1.06, .045, .030, .012, 1).move(-.66, .855, s * .245).color(trim).gloss(.75).emit(em * .7))
    m.add(rbox(.26, .036, .46, .012, 1).move(.02, .850, 0).color('#C9BEE6').gloss(.85))
    m.add(rbox(.17, .010, .34, .004, 1).move(.02, .870, 0).color('#1B1030').gloss(.95), rbox(.020, .012, .32, .005, 1).move(.02, .876, 0).color(RED if tier < 2 else GREEN).emit(1.4).noao().bone('scan'))
    m.add(tube([(.02, .876, -.16), (.02, .876, .16)], .050, 8).color(RED if tier < 2 else GREEN).halo(.55).bone('scan'))
    register_new(m, .60, '#9A73F8' if paint else [None, '#E9E1FC', '#33216A', '#FFF3D0'][tier], trim, tier)
    if tier >= 2:   # голограмма над кассой
        c = TEAL if tier == 2 else GOLD
        m.bone('holo', 'register', (.60, 1.62, 0))
        m.add(sdf(lambda p: extr(s_poly(np.stack([p[:, 0] - .60, p[:, 1] - 1.62], 1), star(5, .12, .5)), p[:, 2], .05, .015), (.45, 1.48, -.05), (.75, 1.76, .05), .011, 260).color(c).emit(1.3).gloss(.8).noao().bone('holo'), ball(.24, 14, 10).move(.60, 1.62, 0).color(c).halo(.5).bone('holo'))
    if tier == 3:
        for s in (1, -1):
            m.add(cyl(.045, .10, .015, 14).move(s * 1.14, .89, .30).color(GOLD).gloss(.95), ball(.050, 12, 9).move(s * 1.14, .975, .30).color(V2).emit(.9).gloss(.95), ball(.12, 12, 9).move(s * 1.14, .975, .30).color(V2).halo(.5))


# ---------------------------------------------------------------- склад

def crate(m, x, y, z, w, h, d, c, ang=0, star_=True, tape=V):
    ps = [rbox(w, h, d, .014, 1, sub=.3).color(c).shade(1.05, .82).gloss(.14), rbox(w * .16, h + .006, d + .006, .006, 0).color(tape).gloss(.45).thin()]
    if star_:
        ps.append(prism(star(5, min(w, h) * .17, .5), .012, .003).move(-w * .28, -h * .12, -d / 2).color('#6D45E0').gloss(.4).thin())
    for p in ps:
        m.add(p.rot('y', ang).move(x, y + h / 2, z))


def storage(m, tier):
    """Склад в углу, лицом к -Z/-X (к камере)."""
    card, card2 = '#D79A5B', '#C4864A'
    if tier == 0:
        for k in range(5):
            m.add(rbox(1.12, .035, .17, .010, 1, sub=.4).move(0, .115, -.44 + k * .22).color(['#8A5A3A', '#A9744C'][k % 2]).gloss(.1))
        for x in (-.46, 0, .46):
            m.add(rbox(.10, .09, 1.05, .012, 1, sub=.4).move(x, .05, 0).color('#7A4D30').gloss(.1))
        crate(m, -.22, .135, .20, .58, .44, .52, card, 6)
        crate(m, .33, .135, -.05, .44, .36, .44, card2, -10)
        crate(m, -.24, .135, -.32, .40, .30, .34, card2, 14, False)
        crate(m, -.15, .575, .20, .42, .34, .40, card, -13)
        return
    post, brd = [None, ('#8B7FB8', '#C9BEE6'), ('#4A3690', '#6D45E0'), (GOLD, '#FFF3D0')][tier]
    H = [0, 1.55, 1.75, 1.85][tier]
    for x in (-.60, .60):
        for z in (-.30, .42):
            m.add(rbox(.055, H, .055, .014, 1, sub=.4).move(x, H / 2, z).color(post).gloss(.7))
    ys = [(.10, .62, 1.14), (.10, .62, 1.14), (.10, .62, 1.14)][tier - 1]
    for y in ys:
        m.add(rbox(1.26, .045, .80, .014, 1, sub=.3).move(0, y, .06).color(brd).gloss(.6))
        if tier >= 2:
            m.add(rbox(1.22, .026, .018, .007, 1).move(0, y, -.350).color(TEAL if tier == 2 else V2).emit(1.2).noao(), tube([(-.6, y, -.36), (.6, y, -.36)], .055, 7).color(TEAL if tier == 2 else V2).halo(.45))
    cs = [[card, card2], ['#8B5CF6', '#C9BEE6'], ['#8B5CF6', '#FFF3D0']][tier - 1]
    tp = [V, WHITE, GOLD][tier - 1]
    crate(m, -.30, .125, .06, .52, .40, .56, cs[0], 0, True, tp)
    crate(m, .30, .125, .06, .50, .34, .54, cs[1], 3, True, tp if tier == 1 else V)
    crate(m, -.33, .645, .06, .44, .32, .50, cs[1], -4, True, tp if tier == 1 else V)
    crate(m, .24, .645, .06, .60, .38, .56, cs[0], 0, True, tp)
    crate(m, -.20, 1.165, .06, .66, .34, .54, cs[0], 2, True, tp)
    crate(m, .40, 1.165, .06, .34, .28, .44, cs[1], -8, False, tp if tier == 1 else V)
    if tier == 3:
        m.add(sdf(lambda p: s_poly(np.stack([p[:, 0], p[:, 1] - 1.98], 1), star(5, .15, .5)) * 0 + extr(s_poly(np.stack([p[:, 0], p[:, 1] - 1.98], 1), star(5, .15, .5)), p[:, 2] - .06, .07, .02), (-.2, 1.8, 0), (.2, 2.16, .13), .0135, 260).color(GOLD).emit(.6).gloss(.95), ball(.28, 14, 10).move(0, 1.98, .06).color(GOLD).halo(.45))


ALL = {}
for k, fn in PRODUCTS.items():
    ALL['product_' + k] = lambda k=k, fn=fn: product('product_' + k, fn)
    ALL['shelf_product_' + k] = lambda k=k, fn=fn: product('shelf_product_' + k, fn, True)


def simple(name, fn, shadow=False, **kw):
    def run():
        m = Model(name)
        fn(m)
        if shadow:
            m.shadow(yaws=shadow if isinstance(shadow, tuple) else (0,))
        m.save(**kw)
    ALL[name] = run


simple('coin', coin, ao=.2, strength=.6)
simple('crystal', crystal, ao=.2)
simple('box', box, ao=.25, ground=True)
simple('basket', basket, ao=.08)
simple('build_spot', tray, ao=.1)
for t in range(4):
    # Полки и кассы игрок может повернуть, поэтому тень нужна для каждой из четырёх сторон.
    simple(f'shelf_{t}', lambda m, t=t: shelf(m, t), shadow=(0, 90, 180, 270), ao=.38, ground=True)
    simple(f'checkout_{t}', lambda m, t=t: checkout(m, t), shadow=(0, 90, 180, 270), ao=.38, ground=True)
    simple(f'storage_{t}', lambda m, t=t: storage(m, t), shadow=True, ao=.38, ground=True)
for t in (4, 5):
    simple(f'checkout_{t}', lambda m, t=t: checkout(m, t), shadow=(0, 90, 180, 270), ao=.38, ground=True)
def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
