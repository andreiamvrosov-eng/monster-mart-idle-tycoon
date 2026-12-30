"""Общие приёмы для персонажей: глаза, веки, рты-накладки, швы."""
from .geo import *


def snap(f, p, it=12):
    """Ближайшая точка на поверхности f=0."""
    p = np.asarray(p, F).reshape(1, 3).copy()
    for _ in range(it):
        e = .002
        g = np.array([[f(p + np.eye(3, dtype=F)[i] * e)[0] - f(p - np.eye(3, dtype=F)[i] * e)[0] for i in range(3)]], F)
        g /= max(np.linalg.norm(g), 1e-9)
        p -= g * f(p)[0]
    return p[0]


def patch(f, shape, lo, hi, step=.006, tris=260, out=.006, thick=.012):
    """Накладка, повторяющая поверхность f: shape(p) < 0 задаёт её контур."""
    return sdf(lambda p: smax(np.abs(f(p) - out) - thick, shape(p), .004), lo, hi, step, tris, eps=step * .5)


def disc(c, r, sq=1.0):
    """Круглый контур в плоскости XY."""
    return lambda p: np.hypot(p[:, 0] - c[0], (p[:, 1] - c[1]) / sq) - r


def eye(side, c, r, parent='head', white='#FFF7D6', iris='#2B1548', pr=.45, look=(0, 0), skin='#7FD75E', lid=28, shine=True, prefix=None, sq=1.0, slit=1.0, glow=.05):
    """Глаз: белок, зрачок с бликом и веко. Возвращает (кости, детали).
    lid — насколько градусов веко опущено в спокойном состоянии."""
    s = prefix or ('R' if side > 0 else 'L')
    c = np.asarray(c, F)
    f = lambda p: s_ell(p, c, (r, r * sq, r))
    parts = [ball(r, 18, 12).scale(1, sq, 1).move(*c).color(white).gloss(.92).emit(glow).bone(parent)]
    pc = (c[0] + look[0] * r, c[1] + look[1] * r)
    rr = r * pr
    pup = patch(f, lambda p: np.hypot((p[:, 0] - pc[0]) / slit, (p[:, 1] - pc[1]) / sq) - rr if slit == 1 else (np.hypot((p[:, 0] - pc[0]) / slit, (p[:, 1] - pc[1]) / sq) - rr) * slit, (pc[0] - rr * 1.4, pc[1] - rr * 1.6, c[2]), (pc[0] + rr * 1.4, pc[1] + rr * 1.6, c[2] + r * 1.3), max(rr / 7, .003), 170, r * .012, r * .035)
    parts.append(pup.color(iris).gloss(.95).bone('pupil' + s))
    if shine:
        hc = snap(f, (pc[0] - rr * .38 * slit, pc[1] + rr * .42, c[2] + r))
        parts.append(ball(rr * .30, 8, 6).scale(1, 1, .45).move(*(hc + np.array([0, 0, r * .05]))).color('#FFFFFF').emit(1.2).noao().bone('pupil' + s))
        hc = snap(f, (pc[0] + rr * .36 * slit, pc[1] - rr * .34, c[2] + r))
        parts.append(ball(rr * .15, 6, 5).scale(1, 1, .45).move(*(hc + np.array([0, 0, r * .05]))).color('#FFFFFF').emit(.8).noao().bone('pupil' + s))
    # Веко — половина сферы-скорлупы, поворачивается вокруг центра глаза.
    a = np.radians(lid)
    cut = np.array([0, -np.cos(a), np.sin(a)], F)  # передний край века под углом lid над серединой глаза
    q = lambda p: (p - c) / np.array([1, sq, 1], F)
    lidm = sdf(lambda p: smax(np.abs(ln(q(p)) - r * 1.075) - r * .055, (q(p) @ cut), r * .05), c - r * 1.25, c + r * 1.25, r / 11, 420)
    parts.append(lidm.color(skin).gloss(.35).bone('lid' + s))
    bones = [('pupil' + s, parent, tuple(c)), ('lid' + s, parent, tuple(c))]
    return bones, parts


def stitches(f, a, b, n=4, w=.045, r=.007, color='#2C5A34', bone='head'):
    """Шов: линия вдоль поверхности и поперечные стежки."""
    a, b = np.asarray(a, F), np.asarray(b, F)
    pts = [snap(f, a + (b - a) * t) for t in np.linspace(0, 1, 9)]
    parts = [tube(pts, r, 6).color(color).gloss(.2).bone(bone)]
    for t in np.linspace(.1, .9, n):
        m = snap(f, a + (b - a) * t)
        d = snap(f, a + (b - a) * min(t + .05, 1)) - snap(f, a + (b - a) * max(t - .05, 0))
        d /= max(np.linalg.norm(d), 1e-6)
        nrm = m - np.array([0, m[1], 0], F)
        nrm /= max(np.linalg.norm(nrm), 1e-6)
        u = np.cross(d, nrm)
        u /= max(np.linalg.norm(u), 1e-6)
        parts.append(tube([snap(f, m - u * w / 2), snap(f, m) + nrm * .004, snap(f, m + u * w / 2)], r * .95, 6).color(color).gloss(.2).bone(bone))
    return parts


def smile(f, c, w, h, bone='head', dark='#3A1030', tongue=None, teeth=(), step=.006, open_=1.0, out=.004):
    """Улыбка-накладка: дуга шириной w и глубиной h с центром верхнего края в c."""
    cx, cy, cz = c

    def shape(p):
        x, y = p[:, 0] - cx, p[:, 1] - cy
        t = np.clip(1 - (x / (w / 2)) ** 2, 0, 1)
        top = y - (-h * .55 * t * (1 - open_ * .55))
        bot = (-h * (np.sqrt(t))) - y
        return np.maximum(np.maximum(top, bot), np.abs(x) - w / 2)

    lo, hi = (cx - w * .6, cy - h * 1.35, cz - .16), (cx + w * .6, cy + h * .4, cz + .16)
    parts = [patch(f, shape, lo, hi, step, 420, out, .010).color(dark).gloss(.5).bone(bone)]
    if tongue:
        ts = lambda p: np.maximum(shape(p) + .008, np.hypot((p[:, 0] - cx) / 1.35, p[:, 1] - (cy - h * 1.02)) - h * .52)
        parts.append(patch(f, ts, lo, hi, step, 160, out + .006, .010).color(tongue).gloss(.6).bone(bone))
    for tx, tw, th, up in teeth:
        def tooth(p, tx=tx, tw=tw, th=th, up=up):
            x = p[:, 0] - (cx + tx)
            t = np.clip(1 - ((p[:, 0] - cx) / (w / 2)) ** 2, 0, 1)
            edge = cy - h * .55 * t * (1 - open_ * .55) if up else cy - h * np.sqrt(t)
            y = p[:, 1] - edge
            yy = (y + th / 2) if up else (y - th / 2)
            return np.maximum(np.abs(x) - tw / 2, np.abs(yy) - th / 2 - .004) - .003
        parts.append(patch(f, tooth, lo, hi, step * .8, 90, out + .010, .011).color('#FFFDF0').gloss(.7).bone(bone))
    return parts


def screen(f, c, w, h, r, lo_z, hi_z, bone, step=.010, tris=500, out=.003):
    """Экран-накладка с развёрткой 0..1 (u растёт вправо для зрителя, который смотрит персонажу в лицо)."""
    cx, cy = c

    def shape(p):
        q = np.abs(np.stack([p[:, 0] - cx, p[:, 1] - cy], 1)) - (np.array([w / 2, h / 2], F) - r)
        return ln(np.maximum(q, 0)) + np.minimum(q.max(1), 0) - r
    m = patch(f, shape, (cx - w * .56, cy - h * .56, lo_z), (cx + w * .56, cy + h * .56, hi_z), step, tris, out, .010)
    m.uv = np.stack([.5 - (m.v[:, 0] - cx) / w, .5 + (m.v[:, 1] - cy) / h], 1).astype(F)
    return m.screen().bone(bone)
