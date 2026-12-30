"""Инструменты моделирования Monster Mart: скруглённые детали, SDF-формы, трубки, тела вращения.

Система координат Unity: левосторонняя, Y вверх, персонаж смотрит вдоль +Z.
Лицевая сторона треугольника — та, куда направлен cross(v1 - v0, v2 - v0).
"""
import numpy as np
from skimage import measure
import fast_simplification

F = np.float32
SEG = .78  # общий множитель числа сегментов у круглых деталей
SUB = 1.4  # общий множитель длины ребра при дроблении плоскостей под запечённую тень


def _seg(n, lo=5):
    return max(lo, int(round(n * SEG)))


def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], F)


def mix(a, b, t):
    a, b = np.asarray(a, F), np.asarray(b, F)
    t = np.asarray(t, F)
    return a + (b - a) * (t[..., None] if t.ndim else t)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rotm(axis, deg):
    a = np.radians(deg)
    c, s = np.cos(a), np.sin(a)
    # Повороты в левосторонней системе Unity: положительный угол — по часовой, если смотреть вдоль оси к началу.
    if axis == 'x':
        return np.array([[1, 0, 0], [0, c, -s], [0, s, c]], F)
    if axis == 'y':
        return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]], F)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]], F)


class Mesh:
    """Кусок модели: вершины, нормали, треугольники, цвет, глянец, свечение, кость."""

    def __init__(self, v, n, f):
        self.v = np.asarray(v, F).reshape(-1, 3)
        self.n = np.asarray(n, F).reshape(-1, 3)
        self.f = np.asarray(f, np.int32).reshape(-1, 3)
        k = len(self.v)
        self.c = np.ones((k, 3), F)
        self.g = np.full(k, .35, F)
        self.e = np.zeros(k, F)
        self.uv = np.zeros((k, 2), F)
        self.b = 'root'
        self.ao = True
        self.kind = 0
        self.ao_scale = 1.0
        self.cast = True

    def copy(self):
        m = Mesh(self.v.copy(), self.n.copy(), self.f.copy())
        m.c, m.g, m.e, m.uv = self.c.copy(), self.g.copy(), self.e.copy(), self.uv.copy()
        m.b, m.ao, m.kind, m.ao_scale, m.cast = self.b, self.ao, self.kind, self.ao_scale, self.cast
        return m

    def move(self, x=0, y=0, z=0):
        self.v = self.v + np.array([x, y, z], F)
        return self

    def rot(self, axis, deg, at=(0, 0, 0)):
        r, p = rotm(axis, deg), np.asarray(at, F)
        self.v = (self.v - p) @ r.T + p
        self.n = self.n @ r.T
        return self

    def scale(self, x, y=None, z=None, at=(0, 0, 0)):
        s = np.array([x, x if y is None else y, x if z is None else z], F)
        p = np.asarray(at, F)
        self.v = (self.v - p) * s + p
        n = self.n / s
        self.n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        if np.prod(s) < 0:
            self.f = self.f[:, ::-1]
        return self

    def mirror(self):
        return self.copy().scale(-1, 1, 1)

    def color(self, c):
        if callable(c):
            self.c = np.clip(np.asarray(c(self.v, self.n), F), 0, 1)
        else:
            self.c = np.tile(hexc(c) if isinstance(c, str) else np.asarray(c, F), (len(self.v), 1))
        return self

    def shade(self, top=1.08, bottom=.86):
        """Лёгкий вертикальный градиент, чтобы деталь не выглядела плоской."""
        lo, hi = self.v[:, 1].min(), self.v[:, 1].max()
        t = (self.v[:, 1] - lo) / max(hi - lo, 1e-6)
        self.c = np.clip(self.c * (bottom + (top - bottom) * t)[:, None], 0, 1)
        return self

    def gloss(self, g):
        self.g[:] = g
        return self

    def emit(self, e):
        self.e[:] = e
        return self

    def bone(self, b):
        self.b = b
        return self

    def noao(self):
        self.ao = False
        return self

    def thin(self):
        """Тонкая накладка: сама затеняется, но не пачкает тенью поверхность под собой."""
        self.cast = False
        return self

    def glow(self):
        self.kind = 1
        self.ao = False
        self.g[:] = 0
        return self

    def halo(self, power=.5):
        """Мягкий ореол: оболочка, прозрачная по краям (флаг в глянце читает шейдер Glow)."""
        self.kind, self.ao = 1, False
        self.g[:] = 1
        self.e[:] = power
        return self

    def rim(self, power=.6):
        """Плёнка мыльного пузыря: почти прозрачная посередине, светится у края."""
        self.halo(power)
        self.g[:] = .5
        return self

    def screen(self):
        self.kind = 2
        self.ao = False
        return self

    def subdivide(self, longest):
        """Делит длинные рёбра, чтобы запечённая тень на больших плоскостях была мягкой."""
        for _ in range(8):
            v, f = self.v, self.f
            e = np.stack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]], 1)
            ln = np.linalg.norm(v[e[..., 0]] - v[e[..., 1]], axis=2)
            bad = ln.max(1) > longest
            if not bad.any():
                break
            edges, inv = np.unique(np.sort(e.reshape(-1, 2), 1), axis=0, return_inverse=True)
            inv = inv.reshape(-1, 3)
            el = np.linalg.norm(v[edges[:, 0]] - v[edges[:, 1]], axis=1)
            split = el > longest
            idx = np.full(len(edges), -1)
            idx[split] = len(v) + np.arange(split.sum())
            a, b = edges[split, 0], edges[split, 1]
            mid = lambda x: (x[a] + x[b]) * .5
            nv, nn = np.vstack([v, mid(v)]), np.vstack([self.n, mid(self.n)])
            nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9)
            out = []
            for t in range(len(f)):
                i, m = f[t], idx[inv[t]]
                k = (m >= 0).sum()
                if k == 0:
                    out.append(i)
                elif k == 3:
                    out += [[i[0], m[0], m[2]], [m[0], i[1], m[1]], [m[2], m[1], i[2]], [m[0], m[1], m[2]]]
                elif k == 1:
                    s = int(np.argmax(m >= 0))
                    p, q, r = i[s], i[(s + 1) % 3], i[(s + 2) % 3]
                    out += [[p, m[s], r], [m[s], q, r]]
                else:
                    s = int(np.argmax(m < 0))
                    p, q, r = i[s], i[(s + 1) % 3], i[(s + 2) % 3]
                    m1, m2 = m[(s + 1) % 3], m[(s + 2) % 3]
                    out += [[m1, r, m2], [p, q, m1], [p, m1, m2]]
            c, g, em, uv = np.vstack([self.c, mid(self.c)]), np.concatenate([self.g, mid(self.g)]), np.concatenate([self.e, mid(self.e)]), np.vstack([self.uv, mid(self.uv)])
            self.v, self.n, self.f, self.c, self.g, self.e, self.uv = nv, nn, np.asarray(out, np.int32), c, g, em, uv
        return self


def join(*meshes):
    """Склеивает куски одного вида и одной кости."""
    ms = [m for m in meshes if len(m.f)]
    r = Mesh(np.vstack([m.v for m in ms]), np.vstack([m.n for m in ms]), np.zeros((0, 3)))
    off, fs = 0, []
    for m in ms:
        fs.append(m.f + off)
        off += len(m.v)
    r.f = np.vstack(fs)
    r.c, r.uv = np.vstack([m.c for m in ms]), np.vstack([m.uv for m in ms])
    r.g, r.e = np.concatenate([m.g for m in ms]), np.concatenate([m.e for m in ms])
    r.b, r.ao, r.kind, r.cast = ms[0].b, ms[0].ao, ms[0].kind, ms[0].cast
    return r


def fix_winding(m):
    a, b, c = m.v[m.f[:, 0]], m.v[m.f[:, 1]], m.v[m.f[:, 2]]
    fn = np.cross(b - a, c - a)
    avg = m.n[m.f].sum(1)
    bad = (fn * avg).sum(1) < 0
    m.f[bad] = m.f[bad][:, ::-1]
    return m


# ---------- точные примитивы ----------

def rbox(w, h, d, r=.03, seg=2, sub=None):
    r = min(r, w / 2 - 1e-4, h / 2 - 1e-4, d / 2 - 1e-4)
    if seg == 0:
        r = 0
    half = np.array([w, h, d], F) / 2
    inner = half - r
    ks = [(-1, 0.), (1, 0.)] if seg == 0 else [(-1, -np.tan(np.radians(45 * (1 - k / seg)))) for k in range(seg + 1)] + [(1, np.tan(np.radians(45 * k / seg))) for k in range(seg + 1)]
    m = len(ks)
    sg = np.array([k[0] for k in ks], F)
    tn = np.array([k[1] for k in ks], F)
    V, N, T = [], [], []
    for ax in range(3):
        u, w_ = (ax + 1) % 3, (ax + 2) % 3
        for s in (-1, 1):
            dirs = np.zeros((m, m, 3), F)
            base = np.zeros((m, m, 3), F)
            dirs[..., ax] = s
            dirs[..., u] = tn[:, None]
            dirs[..., w_] = tn[None, :]
            dirs /= np.linalg.norm(dirs, axis=2, keepdims=True)
            base[..., ax] = s * inner[ax]
            base[..., u] = sg[:, None] * inner[u]
            base[..., w_] = sg[None, :] * inner[w_]
            off = len(V) * m * m
            V.append((base + dirs * r).reshape(-1, 3))
            N.append(dirs.reshape(-1, 3))
            i, j = np.meshgrid(np.arange(m - 1), np.arange(m - 1), indexing='ij')
            a = (i * m + j).ravel() + off
            T.append(np.vstack([np.stack([a, a + m, a + m + 1], 1), np.stack([a, a + m + 1, a + 1], 1)]))
    mesh = fix_winding(Mesh(np.vstack(V), np.vstack(N), np.vstack(T)))
    return mesh.subdivide(sub * SUB) if sub else mesh


def lathe(profile, seg=20, arc=360):
    """Тело вращения вокруг Y. profile — [(радиус, y)] снизу вверх по внешней стороне."""
    seg = _seg(seg, 6)
    p = np.asarray(profile, F)
    d = np.gradient(p, axis=0)
    nr, ny = d[:, 1], -d[:, 0]
    ln = np.maximum(np.hypot(nr, ny), 1e-9)
    nr, ny = nr / ln, ny / ln
    full = arc >= 360
    a = np.radians(np.linspace(0, arc, seg + 1))
    ca, sa = np.cos(a), np.sin(a)
    V = np.stack([p[:, None, 0] * ca, np.repeat(p[:, None, 1], seg + 1, 1), p[:, None, 0] * sa], 2).reshape(-1, 3)
    N = np.stack([nr[:, None] * ca, np.repeat(ny[:, None], seg + 1, 1), nr[:, None] * sa], 2).reshape(-1, 3)
    k = seg + 1
    i, j = np.meshgrid(np.arange(len(p) - 1), np.arange(seg), indexing='ij')
    q = (i * k + j).ravel()
    T = np.vstack([np.stack([q, q + k, q + k + 1], 1), np.stack([q, q + k + 1, q + 1], 1)])
    m = Mesh(V, N, T)
    area = np.linalg.norm(np.cross(m.v[m.f[:, 1]] - m.v[m.f[:, 0]], m.v[m.f[:, 2]] - m.v[m.f[:, 0]]), axis=1)
    m.f = m.f[area > 1e-10]
    return fix_winding(m)


def cyl(r, h, bevel=.02, seg=20, r2=None, bs=2):
    """Цилиндр (или усечённый конус) со скруглёнными кромками, центр в начале координат."""
    r2 = r if r2 is None else r2
    b = min(bevel, r - 1e-3, r2 - 1e-3 if r2 > 2e-3 else bevel, h / 2 - 1e-3)
    P = [(0, -h / 2), (max(r - b, 1e-4) * .5, -h / 2), (r - b, -h / 2)]
    for k in range(1, bs + 1):
        a = np.pi / 2 * k / bs
        P.append((r - b + b * np.sin(a), -h / 2 + b - b * np.cos(a)))
    P.append((r + (r2 - r) * .02, -h / 2 + b + (h - 2 * b) * .02))
    P.append((r + (r2 - r) * .98, -h / 2 + b + (h - 2 * b) * .98))
    for k in range(0, bs + 1):
        a = np.pi / 2 * k / bs
        P.append((r2 - b + b * np.cos(a), h / 2 - b + b * np.sin(a)))
    P += [(max(r2 - b, 1e-4) * .5, h / 2), (0, h / 2)]
    return lathe(P, seg)


def ball(r=1, seg=18, rings=12, ry=None, rz=None):
    a = np.linspace(-np.pi / 2, np.pi / 2, _seg(rings, 4) + 1)
    m = lathe(np.stack([np.maximum(np.cos(a), 0) * r, np.sin(a) * r], 1), seg)
    m.n = m.v / np.maximum(np.linalg.norm(m.v, axis=1, keepdims=True), 1e-9)
    if ry is not None or rz is not None:
        m.scale(1, (r if ry is None else ry) / r, (r if rz is None else rz) / r)
    return m


def tube(points, r, seg=8, closed=False, caps=True):
    """Трубка вдоль ломаной. r — число или список радиусов."""
    seg = _seg(seg, 5)
    p = np.asarray(points, F)
    n = len(p)
    rr = np.broadcast_to(np.asarray(r, F), (n,)).copy()
    t = np.empty_like(p)
    if closed:
        t = np.roll(p, -1, 0) - np.roll(p, 1, 0)
    else:
        t[1:-1] = p[2:] - p[:-2]
        t[0], t[-1] = p[1] - p[0], p[-1] - p[-2]
    t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    ref = np.array([0, 1, 0], F) if abs(t[0][1]) < .9 else np.array([1, 0, 0], F)
    u = np.cross(t[0], ref)
    u /= np.linalg.norm(u)
    U = [u]
    for i in range(1, n):
        u = U[-1] - t[i] * np.dot(U[-1], t[i])
        U.append(u / max(np.linalg.norm(u), 1e-9))
    U = np.array(U)
    W = np.cross(t, U)
    a = np.linspace(0, 2 * np.pi, seg + 1)
    N = U[:, None] * np.cos(a)[None, :, None] + W[:, None] * np.sin(a)[None, :, None]
    V = p[:, None] + N * rr[:, None, None]
    k = seg + 1
    rows = n if closed else n - 1
    i, j = np.meshgrid(np.arange(rows), np.arange(seg), indexing='ij')
    q, q2 = (i * k + j).ravel(), (((i + 1) % n) * k + j).ravel()
    T = np.vstack([np.stack([q, q2, q2 + 1], 1), np.stack([q, q2 + 1, q + 1], 1)])
    m = fix_winding(Mesh(V.reshape(-1, 3), N.reshape(-1, 3), T))
    if caps and not closed:
        m = join(m, ball(rr[0], 7, 5).move(*p[0]), ball(rr[-1], 7, 5).move(*p[-1]))
    return m


def bez(*pts, n=12):
    p = np.asarray(pts, F)
    t = np.linspace(0, 1, n)[:, None]
    while len(p.shape) == 2 and len(p) > 1:
        if p.shape[0] == len(pts):
            q = [np.repeat(x[None], n, 0) for x in p]
        while len(q) > 1:
            q = [q[i] * (1 - t) + q[i + 1] * t for i in range(len(q) - 1)]
        return q[0]


def quad(w, h, sub=1):
    """Плоскость XY лицом к -Z (к зрителю, который смотрит вдоль +Z)."""
    xs, ys = np.linspace(-w / 2, w / 2, sub + 1), np.linspace(-h / 2, h / 2, sub + 1)
    X, Y = np.meshgrid(xs, ys)
    V = np.stack([X, Y, X * 0], 2).reshape(-1, 3)
    k = sub + 1
    i, j = np.meshgrid(np.arange(sub), np.arange(sub), indexing='ij')
    q = (i * k + j).ravel()
    m = Mesh(V, np.tile([0, 0, -1], (len(V), 1)), np.vstack([np.stack([q, q + k, q + k + 1], 1), np.stack([q, q + k + 1, q + 1], 1)]))
    m.uv = np.stack([X / w + .5, Y / h + .5], 2).reshape(-1, 2).astype(F)
    return fix_winding(m)


# ---------- SDF ----------

def ln(p):
    return np.sqrt((p * p).sum(-1))


def s_ball(p, c, r):
    return ln(p - np.asarray(c, F)) - r


def s_ell(p, c, r):
    """Эллипсоид. Полуоси могут быть числами или массивами (своё значение для каждой точки)."""
    r = np.stack(np.broadcast_arrays(*r), -1).astype(F) if any(np.ndim(k) for k in r) else np.asarray(r, F)
    q = p - np.asarray(c, F)
    k0, k1 = ln(q / r), ln(q / (r * r))
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def s_cap(p, a, b, ra, rb=None):
    a, b = np.asarray(a, F), np.asarray(b, F)
    rb = ra if rb is None else rb
    ab = b - a
    t = np.clip(((p - a) @ ab) / max(ab @ ab, 1e-9), 0, 1)
    return ln(p - a - t[..., None] * ab) - (ra + (rb - ra) * t)


def s_box(p, c, half, r=0):
    q = np.abs(p - np.asarray(c, F)) - (np.asarray(half, F) - r)
    return ln(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r


def s_cyl(p, c, r, h, rd=0):
    q = p - np.asarray(c, F)
    dx, dy = np.hypot(q[..., 0], q[..., 2]) - (r - rd), np.abs(q[..., 1]) - (h / 2 - rd)
    return np.minimum(np.maximum(dx, dy), 0) + np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) - rd


def s_torus(p, c, R, r, axis=1):
    q = p - np.asarray(c, F)
    o = [i for i in range(3) if i != axis]
    return np.hypot(np.hypot(q[..., o[0]], q[..., o[1]]) - R, q[..., axis]) - r


def s_poly(p2, pts):
    """2D-расстояние до многоугольника (внутри отрицательное)."""
    v = np.asarray(pts, F)
    d = np.full(p2.shape[0], 1e9, F)
    s = np.ones(p2.shape[0], F)
    for i in range(len(v)):
        a, b = v[i], v[i - 1]
        e, w = b - a, p2 - a
        t = np.clip((w @ e) / (e @ e), 0, 1)
        q = w - t[:, None] * e
        d = np.minimum(d, (q * q).sum(1))
        c1, c2, c3 = p2[:, 1] >= a[1], p2[:, 1] < b[1], e[0] * w[:, 1] > e[1] * w[:, 0]
        s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
    return s * np.sqrt(d)


def extr(d2, z, h, r=0):
    """Выдавливание 2D-поля на толщину h со скруглением r."""
    a, b = d2 + r, np.abs(z) - h / 2 + r
    return np.minimum(np.maximum(a, b), 0) + np.hypot(np.maximum(a, 0), np.maximum(b, 0)) - r


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def star(n=5, r=1, inner=.5, phase=90):
    a = np.radians(phase + np.arange(n * 2) * 180 / n)
    rr = np.where(np.arange(n * 2) % 2 == 0, r, r * inner)
    return np.stack([np.cos(a) * rr, np.sin(a) * rr], 1)


QUALITY = .52  # общий множитель бюджета треугольников


def sdf(f, lo, hi, step, tris, iters=3, eps=None):
    """Поверхность f(p)=0 → сетка с точными нормалями. step — шаг решётки, tris — бюджет треугольников."""
    tris = max(int(tris * QUALITY), 24)
    lo, hi = np.asarray(lo, F), np.asarray(hi, F)
    n = np.maximum(np.ceil((hi - lo) / step).astype(int) + 1, 4)
    ax = [lo[i] + np.arange(n[i], dtype=F) * step for i in range(3)]
    g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    d = np.empty(len(g), F)
    for k in range(0, len(g), 400000):
        d[k:k + 400000] = f(g[k:k + 400000])
    v, t, _, _ = measure.marching_cubes(d.reshape(n), 0, spacing=(step,) * 3)
    v = v.astype(F) + lo
    if len(t) > tris:
        v, t = fast_simplification.simplify(v, t.astype(np.int32), target_reduction=float(1 - tris / len(t)), agg=4)
    eps = step * .35 if eps is None else eps

    def grad(p):
        o = np.zeros((3, 3), F)
        np.fill_diagonal(o, eps)
        r = np.stack([f(p + o[i]) - f(p - o[i]) for i in range(3)], 1)
        return r / np.maximum(np.linalg.norm(r, axis=1, keepdims=True), 1e-9)

    v = np.asarray(v, F)
    for _ in range(iters):
        v = v - grad(v) * np.clip(f(v), -step, step)[:, None] * .9
    m = Mesh(v, grad(v), t)
    a = np.linalg.norm(np.cross(m.v[m.f[:, 1]] - m.v[m.f[:, 0]], m.v[m.f[:, 2]] - m.v[m.f[:, 0]]), axis=1)
    m.f = m.f[a > 1e-9]
    return fix_winding(m)


# ---------- точное выдавливание многоугольника ----------

def _area2(p):
    x, y = p[:, 0], p[:, 1]
    return float((x * np.roll(y, -1) - np.roll(x, -1) * y).sum())


def _ears(p):
    """Триангуляция простого многоугольника отсечением ушей (обход против часовой стрелки)."""
    idx, out = list(range(len(p))), []
    cr = lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    guard = 0
    while len(idx) > 3 and guard < 10000:
        guard += 1
        best = None
        for k in range(len(idx)):
            a, b, c = p[idx[k - 1]], p[idx[k]], p[idx[(k + 1) % len(idx)]]
            if cr(a, b, c) <= 1e-12:
                continue
            if any(cr(a, b, p[j]) >= 0 and cr(b, c, p[j]) >= 0 and cr(c, a, p[j]) >= 0 for j in idx if j not in (idx[k - 1], idx[k], idx[(k + 1) % len(idx)])):
                continue
            q = min(np.linalg.norm(a - b), np.linalg.norm(b - c), np.linalg.norm(c - a)) / max(np.linalg.norm(a - c), 1e-9)
            if best is None or q > best[0]:
                best = (q, k)
        if best is None:
            break
        k = best[1]
        out.append((idx[k - 1], idx[k], idx[(k + 1) % len(idx)]))
        idx.pop(k)
    out.append(tuple(idx[:3]))
    return out


def prism(pts, t, bev=0., z=0.):
    """Плоская фигура толщиной t лицом к -Z с фаской; задняя сторона не строится."""
    p = np.asarray(pts, F)
    if _area2(p) < 0:
        p = p[::-1]
    a, b = p - np.roll(p, 1, 0), np.roll(p, -1, 0) - p
    na = np.stack([a[:, 1], -a[:, 0]], 1) / np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9)
    nb = np.stack([b[:, 1], -b[:, 0]], 1) / np.maximum(np.linalg.norm(b, axis=1, keepdims=True), 1e-9)
    mt = na + nb
    mt = mt / np.maximum((mt * mt).sum(1, keepdims=True) / 2, .25)
    ins = p - mt * bev
    z0, z1, z2 = z + t / 2, z - t / 2 + bev, z - t / 2
    ring = lambda q, zz: np.column_stack([q, np.full(len(q), zz)])
    out = [Mesh(ring(ins, z2), np.tile([0, 0, -1], (len(p), 1)), _ears(ins))]
    n = len(p)
    for q0, za, q1, zb, tilt in ((p, z0, p, z1, 0.), (p, z1, ins, z2, 1.)):
        if za == zb:
            continue
        V, N, T = [], [], []
        for k in range(n):
            j = (k + 1) % n
            nn = np.array([nb[k][0], nb[k][1], -tilt], F)
            nn /= np.linalg.norm(nn)
            i = len(V)
            V += [(*q0[k], za), (*q0[j], za), (*q1[j], zb), (*q1[k], zb)]
            N += [nn] * 4
            T += [(i, i + 1, i + 2), (i, i + 2, i + 3)]
        out.append(Mesh(V, N, T))
    return fix_winding(join(*out))
