"""Конструктор персонажей: тело, лицо, одежда и мелочи в одном стиле. Лицом к +Z, ноги на y=0, правая сторона +X."""
from .geo import *
from .char import *
from .bake import Model

SIDES = ((1, 'R'), (-1, 'L'))


def blob(f, step=None, tris=400, **kw):
    """sdf() без ручных границ: они находятся сами по грубой сетке."""
    c = .045
    ax = [np.arange(-1.3, 1.31, c, dtype=F), np.arange(-.15, 2.5, c, dtype=F), np.arange(-1.3, 1.31, c, dtype=F)]
    g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    inside = g[f(g) < c * .9]
    assert len(inside), 'фигура пуста'
    lo, hi = inside.min(0) - c * 1.3, inside.max(0) + c * 1.3
    return sdf(f, lo, hi, step or float(np.clip((hi - lo).max() / 48, .007, .024)), tris, **kw)


def grad(*stops):
    """Цвет по высоте: (y, цвет), (y, цвет)…"""
    ys, cs = np.array([s[0] for s in stops], F), np.stack([hexc(s[1]) for s in stops])
    return lambda v, n: np.stack([np.interp(v[:, 1], ys, cs[:, i]) for i in range(3)], 1)


def noise(v, k=9., seed=0):
    r = np.random.default_rng(seed)
    out = np.zeros(len(v), F)
    for _ in range(5):
        d = r.normal(size=3)
        out += np.sin((v @ (d / np.linalg.norm(d))) * k * r.uniform(.6, 1.6) + r.uniform(0, 6))
    return out / 5


def facet(m, vary=0., seed=0):
    """Гранёная поверхность: у каждого треугольника своя нормаль и чуть свой оттенок."""
    v = m.v[m.f].reshape(-1, 3)
    n = np.cross(m.v[m.f[:, 1]] - m.v[m.f[:, 0]], m.v[m.f[:, 2]] - m.v[m.f[:, 0]])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    r = Mesh(v, np.repeat(n, 3, 0), np.arange(len(v)).reshape(-1, 3))
    r.c = np.repeat(m.c[m.f].mean(1), 3, 0)
    if vary:
        k = np.random.default_rng(seed).uniform(1 - vary, 1 + vary, len(n))
        r.c = np.clip(r.c * np.repeat(k, 3)[:, None], 0, 1)
    r.g, r.e = np.repeat(m.g[m.f].mean(1), 3), np.repeat(m.e[m.f].mean(1), 3)
    r.b, r.ao, r.kind, r.cast, r.ao_scale = m.b, m.ao, m.kind, m.cast, m.ao_scale
    return r


def shard(a, b, r, color, sides=6, tip=.32, gloss=.95, emit=.12, top=None, seed=0):
    """Кристалл от a к b: гранёный столбик с остриём."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    L = float(np.linalg.norm(b - a))
    d = (b - a) / L
    u = np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0])
    u /= np.linalg.norm(u)
    w = np.cross(d, u)
    rnd = np.random.default_rng(seed + int(r * 1e4))
    ang = np.arange(sides) * 2 * np.pi / sides + rnd.uniform(-.18, .18, sides)
    ring = lambda t, k: np.array([a + d * L * t + (u * np.cos(q) + w * np.sin(q)) * r * k for q in ang], F)
    v = np.vstack([ring(0, .72), ring(1 - tip, 1.), [b]])
    f = [(i, (i + 1) % sides, sides + i) for i in range(sides)] + [((i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)] + [(sides + i, sides + (i + 1) % sides, 2 * sides) for i in range(sides)]
    m = Mesh(v, v - (a + b) / 2, f)
    m = facet(fix_winding(m))
    c0, c1 = hexc(color), hexc(top) if top else np.clip(hexc(color) * 1.35 + .12, 0, 1)
    t = np.clip(((m.v - a) @ d) / L, 0, 1)
    m.c = np.clip(mix(c0 * .72, c1, smooth(0, 1, t)) * np.repeat(rnd.uniform(.86, 1.12, len(m.f)), 3)[:, None], 0, 1)
    return m.gloss(gloss).emit(emit)


def bolt(a, b, w=.03, n=5, seed=0, r=.012, color='#FFF27A', emit=2.4):
    """Молния: ломаная светящаяся трубка."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    rnd = np.random.default_rng(seed)
    p = [a + (b - a) * t + (rnd.uniform(-w, w, 3) if 0 < t < 1 else 0) for t in np.linspace(0, 1, n)]
    return tube(p, r, 5).color(color).emit(emit).gloss(.2).noao()


def zigzag(w=.10, h=.20):
    """Плоский значок молнии."""
    return np.array([(.12, .5), (-.42, -.08), (-.04, -.08), (-.14, -.5), (.42, .12), (.04, .12), (.32, .5)], F) * [w, h]


class Guy:
    def __init__(self, name, hip=.40, neck=.80, arm=(.215, .735), leg=.105, reach=(.03, .16), fore=.17, legs=True, arms=True, body=None):
        m = self.m = Model(name)
        self.hip, self.neck, self.leg, self.fore = hip, neck, leg, fore
        self.sh = np.array([arm[0], arm[1], 0], F)
        self.el = self.sh + np.array([reach[0], -reach[1], 0], F)
        if legs:
            m.bone('hips', 'root', (0, hip, 0)).bone('body', 'hips', (0, hip + .04, 0))
        else:
            m.bone('body', 'root', (0, hip if body is None else body, 0))
        m.bone('head', 'body', (0, neck, 0))
        for s, n in SIDES:
            if arms:
                m.bone('arm' + n, 'body', self.sh * [s, 1, 1]).bone('hand' + n, 'arm' + n, self.el * [s, 1, 1])
            if legs:
                m.bone('leg' + n, 'hips', (s * leg, hip - .02, 0))
        self.tf = self.hf = None
        self.shift = 0

    def bone(self, *a):
        self.m.bone(*a)
        return self

    def add(self, *parts):
        self.m.add(*parts)
        return self

    def on(self, x, y, f=None, out=0., z=.9):
        """Точка на лице (или на другой поверхности f) спереди."""
        f = f or self.hf
        zs = np.linspace(z, -z, 400, dtype=F)
        p = np.stack([np.full(400, x, F), np.full(400, y, F), zs], 1)
        d = f(p)
        i = int(np.argmax(d < 0)) if (d < 0).any() else int(np.argmin(np.abs(d)))
        q = snap(f, p[i], 6)
        e = .003
        n = np.array([f(q[None] + np.eye(3, dtype=F)[k] * e)[0] - f(q[None] - np.eye(3, dtype=F)[k] * e)[0] for k in range(3)], F)
        return q + n / max(np.linalg.norm(n), 1e-9) * out

    # ---------- тело ----------

    def torso(self, color, f=None, w=.198, h=.20, d=.168, y=.575, tris=420, gloss=.3, emit=0., bone='body', chest=.175):
        self.tf = f or (lambda p: smin(s_ell(p, (0, y, .012), (w, h, d)), s_ell(p, (0, y + .15, 0), (chest, .12, d * .8)), .07))
        return self.add(blob(self.tf, None, tris).color(color).gloss(gloss).emit(emit).bone(bone))

    def skull(self, color, f, tris=1500, gloss=.32, emit=0., bone='head', step=.016):
        self.hf = f
        return self.add(blob(f, step, tris).color(color).gloss(gloss).emit(emit).bone(bone))

    def shell(self, color, y0, y1, f=None, out=.014, thick=.012, hem=None, cut=None, tris=520, gloss=.16, bone='body', emit=0.):
        """Одежда: оболочка вокруг тела между высотами y0 и y1. hem — рваный край, cut(p) < 0 — вырезанная часть."""
        f = f or self.tf

        def g(p):
            a = np.arctan2(p[:, 0], p[:, 2])
            lo = y0 + (hem * (np.abs(((a * 7 / np.pi) % 2) - 1) + .6 * np.sin(a * 3 + 1)) if hem else 0)
            q = np.maximum(np.abs(f(p) - out) - thick, np.maximum(lo - p[:, 1], p[:, 1] - y1))
            return (np.maximum(q, -cut(p)) if cut else q) - .002
        return self.add(blob(g, .0135, tris).color(color).gloss(gloss).emit(emit).bone(bone))

    def pants(self, color, w=.192, top=.475, gloss=.2, y=.44):
        return self.add(blob(lambda p: smax(smin(s_ell(p, (0, y, .005), (w, .115, w * .86)), s_ell(p, (0, y - .04, .005), (w * .88, .09, w * .78)), .03), p[:, 1] - top, .01), .015, 420).color(color).shade().gloss(gloss).bone('hips'))

    def belt(self, y, color='#2B1B52', buckle='#FFD447', f=None, out=.030, r=.020, gloss=.5):
        f = f or self.tf
        self.add(blob(lambda p: np.maximum(np.abs(f(p) - out) - .010, np.abs(p[:, 1] - y) - r) - .004, .011, 420).color(color).gloss(gloss).bone('body'))
        if buckle:
            q = self.on(0, y, f, out + .012)
            self.add(rbox(.066, r * 2.7, .016, .008, 1).move(*q).color(buckle).gloss(.85).bone('body'))
        return self

    def arms(self, color, r=.050, fore=None, sleeve=None, cuff=None, hand='hand', skin=None, size=1., gloss=.32, sides=(1, -1), claws=None, emit=0.):
        """Плечо, предплечье и кисть. hand: hand, mitten, claw, robot, none."""
        fr = fore or r * .94
        for s, n in SIDES:
            if s not in sides:
                continue
            sh, el = self.sh * [s, 1, 1], self.el * [s, 1, 1]
            wr = el + np.array([s * .010, -self.fore * .72, .010], F)
            if sleeve:
                self.add(blob(lambda p: s_cap(p, sh, el, r * 1.42, r * 1.34), .013, 260).color(sleeve).gloss(.18).bone('arm' + n))
            else:
                self.add(blob(lambda p: s_cap(p, sh, el, r * 1.12, r), .013, 200).color(color).gloss(gloss).emit(emit).bone('arm' + n))
            fc = cuff if cuff and sleeve else color
            if cuff and sleeve:   # рукав до запястья
                self.add(blob(lambda p: s_cap(p, el, wr, fr * 1.36, fr * 1.30), .013, 240).color(sleeve).gloss(.18).bone('hand' + n), blob(lambda p: s_cap(p, wr - [0, .004, 0], wr - [0, .012, 0], fr * 1.42), .011, 140).color(cuff).gloss(.3).bone('hand' + n))
            c = wr + np.array([s * .003, -.05 * size, .004], F)
            hs = skin or color
            arm = (lambda p: s_cap(p, el, wr, fr, fr * .92)) if not (cuff and sleeve) else (lambda p: np.full(len(p), 9., F))
            if hand == 'none':
                self.add(blob(lambda p: s_cap(p, el, wr, fr, fr * .92), .012, 220).color(color).gloss(gloss).emit(emit).bone('hand' + n))
            elif hand == 'mitten':
                f = lambda p: smin(smin(arm(p), s_ell(p, c, np.array([.046, .062, .058]) * size), .03), s_cap(p, c + np.array([-s * .02, .02, .035], F) * size, c + np.array([-s * .045, -.012, .062], F) * size, .023 * size, .019 * size), .014)
                self.add(blob(f, .0115, 380).color(hs).gloss(gloss).emit(emit).bone('hand' + n))
            elif hand in ('hand', 'claw'):
                def f(p):
                    d = smin(arm(p), s_ell(p, c, np.array([.048, .056, .043]) * size), .03)
                    for a in (-.032, 0, .032):
                        d = smin(d, s_cap(p, c + np.array([0, -.020, a * .8], F) * size, c + np.array([-s * .002, -.070, .006 + a], F) * size, .0185 * size, .0165 * size), .012 * size)
                    return smin(d, s_cap(p, c + np.array([-s * .022, 0, .018], F) * size, c + np.array([-s * .052, -.035, .043], F) * size, .019 * size, .016 * size), .015 * size)
                self.add(blob(f, .0105, 460).color(hs).gloss(gloss).emit(emit).bone('hand' + n))
                if hand == 'claw':
                    for a in (-.032, 0, .032):
                        q = c + np.array([-s * .002, -.078, .008 + a], F) * size
                        self.add(tube([q, q + np.array([-s * .004, -.036, .010], F) * size], [.013 * size, .002], 6).color(claws or '#FFF3DC').gloss(.6).bone('hand' + n))
            elif hand == 'robot':
                self.add(cyl(fr * 1.15, .10, .018, 14).move(*(wr + [0, .02, 0])).color(color).gloss(gloss).bone('hand' + n))
                for q in (1, -1):
                    self.add(tube([c + np.array([0, .02, q * .018], F) * size, c + np.array([0, -.025, q * .052], F) * size, c + np.array([0, -.078, q * .030], F) * size], [.019 * size, .018 * size, .012 * size], 7).color(hs).gloss(.75).bone('hand' + n))
        self.palm = self.el + np.array([.013, -self.fore * .72 - .05 * size, .014], F)
        return self

    def legs(self, color, r=.052, pants=None, hem=.232, foot='shoe', shoe='#FF4267', sole='#F8FAFC', size=1., gloss=.3, claws='#FFF3DC', ragged=0., boot=None):
        for s, n in SIDES:
            x, h, b = s * self.leg, self.hip, 'leg' + n
            if pants:
                self.add(blob(lambda p: smax(s_cap(p, (x, h, 0), (x * 1.08, hem + .003, .005), r * 1.70, r * 1.60), hem + ragged * np.sin(p[:, 0] * 80 + p[:, 2] * 60) - p[:, 1], .008), .014, 260).color(pants).shade().gloss(.2).bone(b))
            self.add(tube([(x, h - .06, 0), (x * 1.05, .09, 0)], r, 10).color(color).gloss(gloss).bone(b))
            if foot == 'shoe':
                self.add(blob(lambda p: smax(smin(s_ell(p, (x + s * .006, .062, .045), np.array([.074, .062, .115]) * size), s_ell(p, (x, .095, -.012), np.array([.064, .062, .068]) * size), .03), .022 - p[:, 1], .006), .0125, 300).color(shoe).gloss(.45).bone(b))
                self.add(blob(lambda p: np.maximum(np.abs(p[:, 1] - .018) - .016, np.hypot((p[:, 0] - x - s * .006) / .72, p[:, 2] - .034) - .122 * size) - .004, .012, 180).color(sole).gloss(.35).bone(b))
            elif foot == 'boot':
                top = boot or .20
                self.add(blob(lambda p: smax(smin(s_ell(p, (x + s * .004, .058, .042), np.array([.076, .060, .115]) * size), s_cap(p, (x, .10, -.006), (x, top, 0), r * 1.42, r * 1.55), .035), np.maximum(.004 - p[:, 1], p[:, 1] - top), .008), .0125, 360).color(shoe).gloss(.5).bone(b))
                self.add(blob(lambda p: np.maximum(np.hypot(p[:, 0] - x, p[:, 2]) - r * 1.72, np.abs(p[:, 1] - top) - .014) - .006, .012, 160).color(sole).gloss(.4).bone(b))
            else:   # paw, claw, bare
                def f(p):
                    d = smin(s_ell(p, (x, .045, .035), np.array([.066, .050, .100]) * size), s_ell(p, (x, .08, -.01), np.array([.056, .062, .060]) * size), .03)
                    for k in range(3):
                        d = smin(d, s_ball(p, (x + (k - 1) * .040 * size, .032, (.125 - abs(k - 1) * .014) * size), .027 * size), .012)
                    return smax(d, .002 - p[:, 1], .006)
                self.add(blob(f, .012, 380).color(shoe if foot != 'bare' else color).gloss(gloss).bone(b))
                if foot == 'claw':
                    for k in range(3):
                        q = np.array([x + (k - 1) * .040 * size, .026, (.146 - abs(k - 1) * .014) * size], F)
                        self.add(tube([q, q + np.array([0, -.010, .034], F) * size], [.013 * size, .002], 6).color(claws).gloss(.6).bone(b))
        return self

    # ---------- лицо ----------

    def eyes(self, x, y, r, depth=.42, sizes=(1, 1), parent='head', **kw):
        for k, (s, n) in enumerate(SIDES):
            rr = r * sizes[k]
            c = self.on(s * x, y) - np.array([0, 0, rr * depth], F)
            lk = kw.get('look', (-.08, 0))
            b, p = eye(s, c, rr, parent=parent, **{**kw, 'look': (s * lk[0], lk[1])})
            for q in b:
                self.m.bone(*q)
            self.add(*p)
        return self

    def eye1(self, x, y, r, depth=.42, prefix='C', parent='head', **kw):
        """Отдельный глаз: у одноглазых — prefix='R', чтобы он моргал."""
        b, p = eye(1, self.on(x, y) - np.array([0, 0, r * depth], F), r, parent=parent, prefix=prefix, **kw)
        for q in b:
            self.m.bone(*q)
        return self.add(*p)

    def dark_eyes(self, x, y, r, sq=1.4, tilt=0., color='#1B0F33', shine='#FFFFFF', bone='head', emit=0., gloss=.98):
        """Цельные блестящие глаза-накладки."""
        for s, _ in SIDES:
            t = np.radians(tilt) * s
            ca, sa = np.cos(t), np.sin(t)
            q0 = self.on(s * x, y)

            def sh(p):
                dx, dy = p[:, 0] - s * x, p[:, 1] - y
                return np.hypot(dx * ca + dy * sa, (-dx * sa + dy * ca) / sq) - r
            R = r * sq * 1.25
            self.add(patch(self.hf, sh, (s * x - R, y - R, q0[2] - R * 1.1), (s * x + R, y + R, q0[2] + R * .6), max(r / 9, .004), 300, .004, .012).color(color).gloss(gloss).emit(emit).noao().bone(bone))
            if shine:
                for dx, dy, k in ((-.32, .45, .30), (.30, -.42, .15)):
                    q = self.on(s * x + dx * r, y + dy * r * sq, out=.012)
                    self.add(ball(r * k, 9, 7).scale(1, 1, .5).move(*q).color(shine).emit(1.1).noao().bone(bone))
        return self

    def grin(self, y, w, h, x=0., dark='#3A1030', tongue='#FF6FA8', teeth=(), bone='head', **kw):
        return self.add(*smile(self.hf, tuple(self.on(x, y)), w, h, bone=bone, dark=dark, tongue=tongue, teeth=teeth, **kw))

    def cheeks(self, x, y, r=.040, color='#FF9CCB', bone='head'):
        for s, _ in SIDES:
            self.add(ball(r, 11, 8).scale(1, .62, .30).move(*self.on(s * x, y)).color(color).gloss(.35).noao().bone(bone))
        return self

    def nose(self, y, r=(.05, .045, .05), color='#7FD75E', out=.01, bone='head', gloss=.4):
        return self.add(ball(1, 14, 10).scale(*r).move(*self.on(0, y, out=out)).color(color).gloss(gloss).bone(bone))

    def brows(self, x, y, w=.10, r=.016, tilt=10, color='#2B1548', bone='head', out=.012):
        for s, _ in SIDES:
            k = np.tan(np.radians(tilt))
            pts = [self.on(s * x + t * w * .5, y + s * t * w * .5 * k + .012 * (1 - t * t), out=out) for t in (-1, -.5, 0, .5, 1)]
            self.add(tube(pts, [r * .7, r, r * 1.1, r, r * .7], 7).color(color).gloss(.2).bone(bone))
        return self

    def mustache(self, y, w=.17, r=.030, color='#3B2C5C', curl=.05, droop=.03, bone='head'):
        for s, _ in SIDES:
            pts = [self.on(s * w * t, y - droop * np.sin(t * np.pi) , out=r * .5) for t in (.02, .25, .5, .75)]
            e = pts[-1]
            pts += [e + np.array([s * w * .18, curl * .5, -.01], F), e + np.array([s * w * .22, curl, -.01], F)]
            self.add(tube(pts, [r, r * 1.1, r, r * .8, r * .5, r * .25], 8).color(color).gloss(.3).bone(bone))
        return self

    def hair(self, color, cover, out=.030, tris=900, gloss=.3, bone='head', k=.02, emit=0.):
        """Волосы, шапка или маска: оболочка головы там, где cover(p) < 0."""
        return self.add(blob(lambda p: smax(self.hf(p) - out, cover(p), k), .015, tris).color(color).gloss(gloss).emit(emit).bone(bone))

    # ---------- уши, рога, хвост ----------

    def ears(self, kind, color, inner='#FF9CCB', at=(.20, 1.28), h=.17, w=.10, lean=18, bone='head', z=-.02):
        for s, _ in SIDES:
            b = np.array([s * at[0], at[1], z], F)
            t = np.radians(lean) * s
            d, u = np.array([np.sin(t), np.cos(t), 0], F), np.array([np.cos(t), -np.sin(t), 0], F)

            def loc(p):
                q = p - b
                return np.stack([q @ u, q @ d, q[:, 2]], 1)
            if kind == 'round':
                f = lambda p: smax(s_ell(loc(p), (0, h * .45, 0), (w, w, .045)), -s_ell(loc(p), (0, h * .47, .050), (w * .62, w * .62, .034)), .012)
                g = lambda p: s_ell(loc(p), (0, h * .46, .012), (w * .60, w * .60, .020))
            else:   # острое ухо: клин, скруглённый к вершине
                poly = np.array([(-w, -h * .25), (w, -h * .25), (w * .82, h * .25), (w * .16, h), (-w * .16, h), (-w * .82, h * .25)], F) if kind == 'cat' else np.array([(-w * .8, -h * .2), (w * .8, -h * .2), (w, h * .22), (w * .55, h * .7), (0, h), (-w * .55, h * .7), (-w, h * .22)], F)
                f = lambda p: smax(extr(s_poly(loc(p)[:, :2], poly) - .012, loc(p)[:, 2], .070, .028), -s_ell(loc(p), (0, h * .28, .055), (w * .55, h * .52, .034)), .012)
                g = lambda p: np.maximum(s_poly(loc(p)[:, :2], poly * .62 + [0, h * .06]), np.abs(loc(p)[:, 2] - .020) - .006) - .004
            self.add(blob(f, .012, 320).color(color).gloss(.28).bone(bone))
            if inner:
                self.add(blob(g, .010, 160).color(inner).gloss(.3).noao().bone(bone))
        return self

    def pair(self, points, r, color, bone='head', sides=8, gloss=.45, emit=0., shade=None):
        """Две зеркальные трубки: рога, усики, антенны."""
        for s, n in SIDES:
            p = np.asarray(points, F) * [s, 1, 1]
            self.add(tube(p, r, sides).color(color).gloss(gloss).emit(emit).bone(bone.replace('*', n)))
        return self

    def tail(self, points, r, color, tip=None, bone='body', gloss=.3, sides=9, split=None):
        p = np.asarray(points, F)
        r = np.broadcast_to(np.asarray(r, F), (len(p),)) if np.ndim(r) else np.full(len(p), r, F)
        k = split or len(p) // 2
        self.m.bone('tail', bone, p[0]).bone('tail2', 'tail', p[k])
        self.add(tube(p[:k + 1], r[:k + 1], sides).color(color).gloss(gloss).bone('tail'), tube(p[k:], r[k:], sides).color(tip or color).gloss(gloss).bone('tail2'))
        return self

    # ---------- наряды ----------

    def cape(self, color, lining=None, top=.80, bottom=.12, r0=.17, r1=.36, arc=115, wave=.022, collar=None, gloss=.25, back=0., emit=0., pattern=None):
        """Плащ за спиной: изогнутая складчатая полоса на кости cape."""
        self.m.bone('cape', 'body', (0, top, -.06 - back))
        n, k = 15, 9
        a = np.radians(np.linspace(180 - arc, 180 + arc, n))
        t = np.linspace(0, 1, k)
        A, T = np.meshgrid(a, t)
        R = r0 + (r1 - r0) * T ** .8 + wave * T * np.sin(A * 7)
        P = np.stack([np.sin(A) * R, top + (bottom - top) * T + .02 * np.cos(A - np.pi) * (1 - T), np.cos(A) * R * .92 - back], 2)
        du, dv = np.gradient(P, axis=1), np.gradient(P, axis=0)
        N = np.cross(du, dv)
        N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9)
        out = np.stack([np.sin(A), A * 0, np.cos(A)], 2)
        N = np.where((N * out).sum(2, keepdims=True) < 0, -N, N)
        i, j = np.meshgrid(np.arange(k - 1), np.arange(n - 1), indexing='ij')
        q = (i * n + j).ravel()
        fs = np.vstack([np.stack([q, q + n, q + n + 1], 1), np.stack([q, q + n + 1, q + 1], 1)])
        for sgn, c in ((1, color), (-1, lining or color)):
            m = fix_winding(Mesh((P + N * .006 * sgn).reshape(-1, 3), (N * sgn).reshape(-1, 3), fs.copy()))
            self.add(m.color(pattern if pattern and sgn > 0 else c).gloss(gloss).emit(emit if sgn > 0 else 0).bone('cape'))
        for e in (0, n - 1):
            self.add(tube(P[:, e], .011, 6).color(color).gloss(gloss).bone('cape'))
        self.add(tube(P[-1], .011, 6).color(color).gloss(gloss).bone('cape'))
        if collar:
            def f(p):
                a = np.arctan2(p[:, 0], -p[:, 2] - back)
                y = np.clip((p[:, 1] - top + .03) / collar, 0, 1)
                R = r0 * .92 + .11 * y ** 1.4
                hgt = top - .03 + collar * (.62 + .38 * np.abs(np.sin(a * .9)))
                return smax(np.maximum(np.abs(np.hypot(p[:, 0], (p[:, 2] + back) / .95) - R) - .011, np.maximum(top - .05 - p[:, 1], p[:, 1] - hgt)), np.abs(a) - 2.05, .01)
            self.add(blob(f, .012, 700).color(lambda v, nn: np.where(((v * [1, 0, 1]) * nn).sum(1)[:, None] > 0, hexc(color), hexc(lining or color))).gloss(gloss).bone('body'))
        return self

    def tophat(self, at, r=.135, h=.18, color='#2B1A4A', band='#A855F7', tilt=(-7, -10), bone='hat', brim=1.6, parent='head'):
        x, y, z = at
        self.m.bone(bone, parent, at)
        for q in (lathe([(0, -.005), (r * brim * .94, -.010), (r * brim, .003), (r * brim * .94, .016), (r * 1.02, .020), (r * .96, .035)], 20).color(color).gloss(.35),
                  cyl(r * .95, h, .014, 20, r2=r * 1.06).move(0, h / 2 + .012, 0).color(color).gloss(.35), cyl(r * 1.0, .040, .006, 20, r2=r * 1.015).move(0, .047, 0).color(band).gloss(.5).emit(.12)):
            self.add(q.rot('x', tilt[0]).rot('z', tilt[1]).move(x, y, z).bone(bone))
        return self

    def crown(self, at, r=.13, h=.12, color='#FFD447', gem='#FF4267', n=6, bone='crown', parent='head', tilt=(0, 0), emit=.06):
        x, y, z = at
        if bone == 'crown':
            self.m.bone('crown', parent, at)
        ring = lathe([(r * .94, 0), (r, -.004), (r * 1.02, .010), (r * 1.03, h * .36), (r * .99, h * .40), (r * .94, h * .38), (r * .94, 0)], 24)
        parts = [ring.color(color).gloss(.92).emit(emit)]
        for k in range(n):
            a = 2 * np.pi * k / n + np.pi / n * 0
            d = np.array([np.sin(a), 0, np.cos(a)], F)
            sd = np.array([np.cos(a), 0, -np.sin(a)], F)
            b = d * r * .985 + [0, h * .30, 0]
            w = r * np.pi / n * .92
            v = np.array([b - sd * w, b + sd * w, d * r * 1.10 + [0, h, 0], b - sd * w - d * .014, b + sd * w - d * .014], F)
            t = fix_winding(Mesh(v, np.array([d, d, d, -d, -d], F), [(0, 1, 2), (3, 4, 2)]))
            parts.append(facet(t).color(color).gloss(.92).emit(emit))
            parts.append(ball(r * .13, 9, 7).move(*(d * r * 1.10 + [0, h + r * .06, 0])).color(color).gloss(.9).emit(emit + .1))
            parts.append(ball(r * .12, 8, 6).scale(1, 1, 1).move(*(d * r * 1.02 + [0, h * .19, 0])).color(gem if k % 2 == 0 else '#38BDF8').gloss(.95).emit(.35).noao())
        for q in parts:
            self.add(q.rot('x', tilt[0]).rot('z', tilt[1]).move(x, y, z).bone(bone))
        return self

    def bow(self, at, w=.09, color='#FF4267', bone='body'):
        x, y, z = at
        for s, _ in SIDES:
            f = lambda p: smax(s_ell(p, (x + s * w * .55, y, z), (w * .55, w * .42, w * .26)), -(s * (p[:, 0] - x)) , .01)
            self.add(blob(f, .009, 160).color(color).gloss(.35).bone(bone))
        return self.add(ball(w * .22, 10, 8).move(x, y, z + w * .12).color(color).shade(1.3, 1.1).gloss(.4).bone(bone))

    def star(self, x, y, r, color='#FFD447', f=None, emit=.4, bone='body', out=.016, pts=None):
        f = f or self.tf
        q = self.on(x, y, f)
        sh = star(5, r, .5) if pts is None else pts
        g = lambda p: f(p) - out
        self.add(patch(g, lambda p: s_poly(np.stack([p[:, 0] - x, p[:, 1] - y], 1), sh), (x - r * 1.5, y - r * 1.5, q[2] - r * 1.3), (x + r * 1.5, y + r * 1.5, q[2] + r), max(r / 7, .0045), 190, .003, .008).color(color).gloss(.6).emit(emit).noao().bone(bone))
        return self

    def dome(self, at, r, color='#BFEFFF', power=.42, rim='#C9D3EA', bone='head', cut=-.55, ry=None):
        """Стеклянный шлем: прозрачный ореол и кольцо у основания."""
        x, y, z = at
        a = np.linspace(np.arcsin(cut), np.pi / 2, 12)
        m = lathe(np.stack([np.cos(a) * r, np.sin(a) * (ry or r)], 1), 24)
        self.add(m.move(x, y, z).color(color).halo(power).bone(bone))
        q = [(np.cos(t) * r * np.cos(np.arcsin(cut)), y + cut * (ry or r), z + np.sin(t) * r * np.cos(np.arcsin(cut))) for t in np.linspace(0, 2 * np.pi, 25)[:-1]]
        self.add(tube(np.array(q) + [x, 0, 0], .026, 8, closed=True).color(rim).gloss(.8).bone(bone))
        p0 = np.array([x - r * .42, y + (ry or r) * .50, z + r * .72], F)
        self.add(tube(bez(p0 + [-.05, -.10, .02], p0 + [-.03, 0, .03], p0 + [.05, .08, 0], n=7), [.004, .012, .015, .015, .013, .010, .004], 6).color('#FFFFFF').glow().emit(.55).bone(bone))
        return self

    def hold(self, *parts):
        """Предмет в правой руке: кость tool не используется, предмет всегда на виду."""
        return self.add(*[p.bone('handR') for p in parts])

    # ---------- запись ----------

    def save(self, top=1.5, hold=None, k=1., lift=0., ao=.32, ground=True, strength=1., topbone='head', halo=None, left=False):
        """left — корзина в левой руке: правая занята."""
        m = self.m
        m.socket('top', topbone, (0, top, 0))
        hp = hold if hold is not None else (tuple(self.palm + np.array([0, -.03, .035], F)) if hasattr(self, 'palm') else (0, top, 0))
        if left:
            hp = (-hp[0], hp[1], hp[2])
        side = 'handL' if left else 'handR'
        m.socket('hold', side if any(b[0] == side for b in m.bones) else topbone, hp)
        if halo:
            f, out, color, power = halo
            m.add(blob(lambda p: f(p) - out, .03, 420).color(color).halo(power).bone('body'))
        if k != 1 or lift:
            o = np.array([0, lift, 0], F)
            for p in m.parts:
                p.v = p.v * k + o
            m.bones = [(b[0], b[1], tuple(np.array(b[2], F) * k + (o if b[0] != 'root' else 0))) for b in m.bones]
            m.sockets = [(q[0], q[1], tuple(np.array(q[2], F) * k + o)) for q in m.sockets]
        return m.save(ao=ao * k, ground=ground, strength=strength)
