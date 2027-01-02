"""Машины монстров на улице: такси, катафалк, карт, фургон, тележка с ракетой, улитка, капсула, рыба, автобус и остановка.
Перёд смотрит на +Z, колёса стоят на y=0. Кости: body — качается, wheelF и wheelB — крутятся, extra — то, что болтается.
Сокеты: seat… — места водителя и пассажиров, puff… — откуда идёт дым.
Запуск: python3 cars.py [имя ...]"""
import sys
from mm.geo import *
from mm.char import *
from mm.guy import grad
from mm.text3d import text
from mm.bake import Model
from env import bag_monster
from products import plate

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE, PINK, DEEP = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC', '#FF7AB6', '#1E1338'
IVORY, GLASS, RUBBER = '#FFF1D0', '#1B1236', '#2C2344'
TAU = 2 * np.pi
SIDES = (1, -1)


def surf(f, p):
    """Ближайшая точка поверхности f=0 и нормаль в ней."""
    q = snap(f, p)
    n = np.array([(f((q + d).reshape(1, 3)) - f((q - d).reshape(1, 3)))[0] for d in np.eye(3, dtype=F) * .004], F)
    return q, n / max(np.linalg.norm(n), 1e-9)


def stick(mesh, at, n, face=-1, lift=0., up=(0, 1, 0)):
    """Прикрепить деталь к поверхности. face=-1 — деталь смотрит на -Z (буквы, prism), 1 — на +Z."""
    n = np.asarray(n, F)
    z = n * face
    x = np.cross(np.asarray(up, F), z)
    x /= max(np.linalg.norm(x), 1e-9)
    r = np.stack([x, np.cross(z, x), z])
    mesh.v, mesh.n = (mesh.v @ r + np.asarray(at, F) + n * lift).astype(F), (mesh.n @ r).astype(F)
    return mesh


def wheel(m, bone, x, z, r=.30, w=.25, hub=GOLD, cap=V, wall='#4B3B70'):
    """Толстое колесо со звездой на диске: по ней видно, что оно крутится. Ось вдоль X."""
    s = 1 if x > 0 else -1
    t = lathe([(r * .50, -w * .38), (r * .76, -w * .50), (r * .94, -w * .40), (r, -w * .15), (r, w * .15), (r * .94, w * .40), (r * .76, w * .50), (r * .50, w * .38)], 22)
    m.add(t.rot('z', 90).move(x, r, z).color(RUBBER).gloss(.3).bone(bone))
    m.add(tube([(x + s * w * .46, r + np.sin(a) * r * .74, z + np.cos(a) * r * .74) for a in np.arange(22) * TAU / 22], r * .05, 5, closed=True).color(wall).gloss(.3).bone(bone))
    m.add(cyl(r * .56, w * .98, .02, 18).rot('z', 90).move(x, r, z).color(hub).gloss(.9).bone(bone))
    m.add(stick(prism(star(5, r * .44, .52), .03, .008), (x + s * w * .50, r, z), (s, 0, 0)).color(cap).gloss(.8).bone(bone))


def arches(f, zs, r=.38, y=.30, inner=.46):
    """Вырезы под колёса."""
    def g(p):
        d = f(p)
        for z in zs:
            d = smax(d, -np.maximum(np.hypot(p[:, 1] - y, p[:, 2] - z) - r, inner - np.abs(p[:, 0])), .03)
        return d
    return g


def rrect(a, b, ca, cb, ha, hb, r):
    """Контур скруглённого прямоугольника по двум координатам (номера осей a и b)."""
    def shape(p):
        q = np.abs(np.stack([p[:, a] - ca, p[:, b] - cb], 1)) - (np.array([ha, hb], F) - r)
        return np.hypot(np.maximum(q[:, 0], 0), np.maximum(q[:, 1], 0)) + np.minimum(q.max(1), 0) - r
    return shape


def rounded(pts, r=.10, n=4):
    """Многоугольник в пространстве со скруглёнными углами — для гладких кантов."""
    p, out = np.asarray(pts, F), []
    for k in range(len(p)):
        a, b, c = p[k - 1], p[k], p[(k + 1) % len(p)]
        u, w = a - b, c - b
        q0, q1 = b + u * min(r / np.linalg.norm(u), .45), b + w * min(r / np.linalg.norm(w), .45)
        out += [(1 - t) ** 2 * q0 + 2 * t * (1 - t) * b + t * t * q1 for t in np.linspace(0, 1, n)]
    return np.array(out, F)


def headlights(m, f, x, y, z, r, skin, look=(.10, -.05), lid=26, iris='#2B1548', **kw):
    """Фары-глаза: моргают и смотрят по сторонам."""
    for s in SIDES:
        q = snap(f, (s * x, y, z))
        bones, parts = eye(s, q - np.array([0, 0, r * .30], F), r, parent='body', skin=skin, look=(-s * look[0], look[1]), lid=lid, iris=iris, glow=.22, **kw)
        for b in bones:
            m.bone(*b)
        m.add(*parts)


def horns(m, x, y, z, h, r, color=IVORY, tip='#E8B45A', lean=.5, bone='body'):
    for s in SIDES:
        pts = bez((s * x, y, z), (s * (x + h * lean), y + h * .25, z), (s * (x + h * lean * 1.1), y + h, z + .04), n=8)
        m.add(tube(pts, [r, r * .97, r * .90, r * .80, r * .66, r * .50, r * .32, r * .10], 9).color(lambda v, n: mix(hexc(color), hexc(tip), smooth(y + h * .45, y + h, v[:, 1]))).gloss(.5).bone(bone))


def letters(m, string, h, at, n, up=(0, 1, 0), color=WHITE, emit=.15, bone='body', gap=.01, depth=.035, tris=200):
    """Надпись на ровной стенке: at — середина нижнего края, n — куда смотрит."""
    ls, _ = text(string, h, depth, depth * .3, tris, gap)
    for q, _ in ls:
        m.add(stick(q, at, n, up=up).color(color).gloss(.6).emit(emit).bone(bone))


# ---------------------------------------------------------------- машины

def car_taxi(m):
    """Такси-монстр: рога, зубастая решётка и фары, которые моргают."""
    c, d = '#FFC928', '#E88B00'
    zs = (.90, -.90)
    m.bone('body', 'root', (0, .34, 0)).bone('wheelF', 'root', (0, .31, zs[0])).bone('wheelB', 'root', (0, .31, zs[1])).bone('extra', 'body', (0, 1.36, -.18))
    f0 = lambda p: smin(smin(s_box(p, (0, .62, -.02), (.77, .28, 1.36), .24), s_box(p, (0, 1.02, -.20), (.63, .36, .74), .27), .16), s_ell(p, (0, .64, 1.08), (.72, .34, .46)), .14)
    f = arches(f0, zs, .385, .31)
    m.add(sdf(f, (-.95, .22, -1.60), (.95, 1.55, 1.70), .046, 4200).color(lambda v, n: mix(hexc(d), hexc(c), smooth(.30, .74, v[:, 1] + .10 * n[:, 1]))).gloss(.8).bone('body'))
    for zc, hz in ((.10, .215), (-.46, .215)):
        m.add(patch(f, rrect(2, 1, zc, 1.085, hz, .165, .09), (-.75, .88, zc - .3), (.75, 1.30, zc + .3), .016, 900, .006, .014).color(GLASS).gloss(1).bone('body'))
    m.add(patch(f, rrect(0, 1, 0, 1.07, .46, .18, .11), (-.56, .84, .25), (.56, 1.32, .70), .016, 900, .006, .014).color(GLASS).gloss(1).bone('body'),
          patch(f, rrect(0, 1, 0, 1.07, .44, .16, .10), (-.56, .84, -1.15), (.56, 1.32, -.70), .018, 600, .006, .014).color(GLASS).gloss(1).bone('body'))
    for s in SIDES:   # блик на лобовом стекле
        m.add(patch(f, lambda p, s=s: np.abs((p[:, 0] - s * .22) + (p[:, 1] - 1.07) * .6) - .035, (s * .22 - .2, .93, .30), (s * .22 + .2, 1.20, .70), .022, 60, .012, .012).color('#6E5AA8').gloss(1).bone('body'))
    for s in SIDES:   # шашечки
        for i in range(13):
            for j in range(2):
                q, n = surf(f, (s * .9, .735 + j * .088, -1.02 + i * .17))
                m.add(stick(rbox(.158, .082, .016, .004, 1), q, n, lift=.004).color('#1E1338' if (i + j) % 2 else WHITE).gloss(.6).bone('body').thin())
    headlights(m, f, .42, .86, 1.15, .235, '#F5A800', lid=47)
    m.add(*smile(f, tuple(snap(f, (0, .66, 1.5))), 1.02, .27, 'body', '#3A1030', teeth=[(x, .105, .085, True) for x in (-.36, -.24, -.12, 0, .12, .24, .36)] + [(-.22, .12, .11, False), (.22, .12, .11, False)], step=.014))
    for z0, z1, y in ((1.20, 1.58, .34), (-1.20, -1.44, .36)):
        m.add(tube(bez((-.80, y, z0), (-.74, y, z1 * 1.05), (.74, y, z1 * 1.05), (.80, y, z0), n=13), .072, 9).color(V).gloss(.85).bone('body'))
    for s in SIDES:
        m.add(ball(.085, 12, 8).scale(1, 1, .5).move(s * .56, .70, -1.37).color(RED).emit(.9).noao().bone('body'))
    horns(m, .46, 1.30, .16, .40, .095)
    m.add(rbox(.66, .25, .20, .06, 2).move(0, 1.49, -.18).color('#FFF6CF').emit(.75).gloss(.5).bone('extra'), rbox(.40, .07, .16, .02, 1).move(0, 1.355, -.18).color(DEEP).gloss(.6).bone('extra'))
    letters(m, 'TAXI', .145, (0, 1.418, -.075), (0, 0, 1), color=DEEP, emit=0, bone='extra')
    letters(m, 'TAXI', .145, (0, 1.418, -.285), (0, 0, -1), color=DEEP, emit=0, bone='extra')
    for x in (.69, -.69):
        for z in zs:
            wheel(m, 'wheelF' if z > 0 else 'wheelB', x, z, .31, .25, WHITE, V)
    m.socket('puff0', 'body', (-.40, .30, -1.50)).socket('top', 'body', (0, 1.75, 0))


def car_coffin(m):
    """Открытый катафалк: гроб на колёсах с бархатом внутри, крыльями летучей мыши и свечами. За рулём — гость."""
    zs = (.98, -.92)
    m.bone('body', 'root', (0, .36, 0)).bone('wheelF', 'root', (0, .31, zs[0])).bone('wheelB', 'root', (0, .35, zs[1]))
    m.bone('wingR', 'body', (.60, .92, -1.05)).bone('wingL', 'body', (-.60, .92, -1.05)).bone('extra', 'body', (0, .95, 1.34))
    pts = [(-.40, 1.50), (.40, 1.50), (.78, -.45), (.50, -1.42), (-.50, -1.42), (-.78, -.45)]
    ins = [(-.27, .78), (.27, .78), (.62, -.43), (.38, -1.24), (-.38, -1.24), (-.62, -.43)]
    cav = lambda p: extr(s_poly(p[:, [0, 2]], ins) - .02, p[:, 1] - 1.02, .74, .04)
    f = lambda p: smax(extr(s_poly(p[:, [0, 2]], pts) - .04, p[:, 1] - .66, .60, .06), -cav(p), .03)
    m.add(sdf(f, (-.95, .30, -1.6), (.95, 1.05, 1.7), .040, 3600).color(lambda v, n: np.where((cav(v) < .02)[:, None], hexc('#C2184B') * (.72 + .28 * smooth(.62, .95, v[:, 1]))[:, None], mix(hexc('#2A174F'), hexc('#5A3593'), smooth(.36, .96, v[:, 1])))).gloss(.75).bone('body'))
    m.add(tube(rounded([(x * 1.045, .965, z * 1.03) for x, z in pts]), .036, 8, closed=True).color(GOLD).gloss(.95).bone('body'), tube(rounded([(x * 1.06, .44, z * 1.035) for x, z in pts]), .030, 8, closed=True).color(GOLD).gloss(.95).bone('body'))
    m.add(tube(rounded([(x * 1.06, .965, z * 1.03) for x, z in ins], .06), .034, 8, closed=True).color('#E11D5A').gloss(.5).bone('body'))
    for k in range(3):   # стежки бархата
        m.add(ball(.10, 10, 7).scale(1.5, .9, .6).move((k - 1) * .22, .80, -1.14).color('#E11D5A').gloss(.45).bone('body'))
    # Капот: крест-звезда и решётка с клыками.
    m.add(stick(prism(star(5, .15, .5), .05, .014), (0, .965, 1.10), (0, 1, 0), up=(0, 0, 1)).color(GOLD).gloss(.95).emit(.12).bone('body'))
    m.add(rbox(.62, .40, .10, .05, 2).move(0, .68, 1.545).color('#CBD5E1').gloss(.95).bone('body'), rbox(.52, .30, .06, .03, 1).move(0, .68, 1.585).color('#22103F').gloss(.7).bone('body'))
    for x in (-.20, -.10, 0, .10, .20):
        m.add(tube([(x, .55, 1.62), (x, .81, 1.62)], .018, 6).color('#E2E8F0').gloss(.95).bone('body'))
    for x in (-.15, .15):
        m.add(prism([(x - .055, .565), (x + .055, .565), (x, .42)], .05, .012, z=-1.635).rot('y', 180).color(IVORY).gloss(.7).bone('body'))
    hood = lambda p: s_box(p, (0, .80, 1.2), (.42, .17, .38), .06)
    headlights(m, hood, .41, 1.03, 1.40, .190, '#4A2A85', look=(.1, -.05), lid=54, white='#FFE66B', iris='#7A0F2E')
    # Летучая мышь на капоте.
    m.add(ball(.065, 12, 9).move(0, 1.06, 1.36).color('#4C1D95').gloss(.6).bone('extra'))
    for s in SIDES:
        bat = [(.03, .02), (.13, .11), (.30, .10), (.34, -.03), (.25, .015), (.19, -.05), (.12, .005), (.05, -.045)]
        m.add(plate([(s * x, y) for x, y in bat], .022, .006).move(0, 1.07, 1.36).color('#6D28D9').gloss(.6).bone('extra'), prism([(s * .015, .05), (s * .055, .05), (s * .045, .115)], .03, .006).move(0, 1.06, 1.36).color('#4C1D95').bone('extra'))
        m.add(ball(.014, 6, 5).move(s * .028, 1.075, 1.418).color(GOLD).emit(1.4).noao().bone('extra'))
    # Крылья-плавники.
    for s, b in ((1, 'wingR'), (-1, 'wingL')):
        w = [(0, 0), (.10, .36), (.34, .62), (.66, .70), (.56, .47), (.60, .25), (.42, .24), (.36, .03), (.20, .10)]
        m.add(plate([(x, y) for x, y in w], .045, .012).rot('y', 32 if s > 0 else 148).move(s * .58, .90, -1.05).color('#7C3AED').gloss(.5).bone(b))
        q = lambda x, y: np.array([x * np.cos(np.radians(32)) * s, y, -x * np.sin(np.radians(32))], F) + [s * .58, .90, -1.05]
        for tip in ((.66, .70), (.60, .25), (.36, .03)):
            m.add(tube([q(0, 0), q(tip[0] * .5, tip[1] * .5 + .10), q(*tip)], [.040, .032, .012], 7).color('#3B1D7A').gloss(.6).bone(b))
    for s in SIDES:   # свечи
        m.add(cyl(.062, .20, .014, 12).move(s * .40, 1.06, -1.30).color(IVORY).gloss(.5).bone('body'), cyl(.10, .035, .010, 14).move(s * .40, .975, -1.30).color(GOLD).gloss(.95).bone('body'))
        m.add(lathe([(0, 1.155), (.036, 1.195), (.026, 1.245), (0, 1.315)], 10).move(s * .40, 0, -1.30).color('#FFB020').emit(1.9).noao().bone('body'), ball(.16, 12, 8).move(s * .40, 1.23, -1.30).color('#FF9F1C').halo(.5).bone('body'))
    m.add(tube([(0 + np.cos(a) * .17, 1.02 + np.sin(a) * .15, .60 - np.sin(a) * .07) for a in np.arange(18) * TAU / 18], .026, 7, closed=True).color(GOLD).gloss(.9).bone('body'), tube([(0, 1.02, .60), (0, .88, .80)], .024, 6).color('#3B1D7A').bone('body'))
    for x in (.60, -.60):
        wheel(m, 'wheelF', x, zs[0], .31, .20, GOLD, '#B3123F')
    for x in (.70, -.70):
        wheel(m, 'wheelB', x, zs[1], .35, .24, GOLD, '#B3123F')
    m.socket('seat', 'body', (0, .62, .02)).socket('puff0', 'body', (.30, .40, -1.50)).socket('top', 'body', (0, 1.9, 0))


def car_slime(m):
    """Карт, на который вылили ведро слизи. За рулём — гость."""
    zs = (.86, -.84)
    m.bone('body', 'root', (0, .30, 0)).bone('wheelF', 'root', (0, .29, zs[0])).bone('wheelB', 'root', (0, .35, zs[1])).bone('extra', 'body', (-.34, .80, -1.16))
    c = '#FF4F9A'
    f = lambda p: smax(smin(smin(smin(s_box(p, (0, .40, -.10), (.40, .15, 1.02), .12), s_ell(p, (0, .42, 1.10), (.34, .20, .56)), .12), s_box(p, (0, .36, 0), (.74, .12, .42), .11), .10), s_box(p, (0, .60, -1.00), (.44, .26, .30), .13), .12), -s_box(p, (0, .78, -.16), (.30, .34, .52), .10), .04)
    m.add(sdf(f, (-.9, .15, -1.5), (.9, 1.0, 1.75), .040, 2600).color(lambda v, n: mix(hexc('#C2186B'), hexc(c), smooth(.24, .56, v[:, 1]))).gloss(.85).bone('body'))
    m.add(rbox(1.16, .06, .24, .028, 2).move(0, .24, 1.46).color(WHITE).gloss(.8).bone('body'))   # переднее крыло
    for s in SIDES:
        m.add(rbox(.05, .17, .30, .022, 2).move(s * .58, .29, 1.46).color(V).gloss(.8).bone('body'))
        m.add(tube([(s * .30, .44, -1.06), (s * .34, .98, -1.20)], .035, 7).color('#94A3B8').gloss(.9).bone('body'))
    m.add(rbox(1.18, .055, .36, .025, 2).rot('x', 12).move(0, 1.03, -1.22).color(WHITE).gloss(.8).bone('body'))
    for s in SIDES:
        m.add(rbox(.045, .22, .40, .02, 2).move(s * .59, 1.03, -1.22).color(V).gloss(.8).bone('body'))
    q, n = surf(f, (0, .70, 1.16))
    m.add(stick(cyl(.17, .03, .010, 20).rot('x', 90), q, n, lift=.004, up=(0, 0, -1)).color(WHITE).gloss(.7).bone('body'))
    ls, _ = text('7', .19, .03, .008, 200)
    for g, _ in ls:
        m.add(stick(g.move(0, -.095, 0), q, n, lift=.022, up=(0, 0, -1)).color(DEEP).gloss(.6).bone('body'))
    # Слизь стекает с антикрыла, бортов и носа.
    def goo(p):
        d = s_ell(p, (0, 1.07, -1.22), (.60, .085, .22))
        for x, y0, y1, r in ((-.46, 1.05, .72, .055), (-.20, 1.04, .84, .045), (.10, 1.04, .68, .058), (.34, 1.05, .82, .046), (.52, 1.05, .74, .050)):
            d = smin(d, s_cap(p, (x, y0, -1.06), (x, y1, -1.03), r * .85, r), .05)
        return d
    def goo2(p):
        d = smin(s_ell(p, (.50, .49, .0), (.26, .060, .34)), s_ell(p, (-.52, .49, -.06), (.24, .060, .30)), .04)
        for x, z, y1, r in ((.735, .18, .22, .050), (.745, -.10, .30, .044), (-.745, .06, .20, .052), (-.740, -.22, .30, .042)):
            d = smin(d, s_cap(p, (x * .98, .46, z), (x * 1.01, y1, z), r * .9, r), .05)
        return d
    col = lambda v, n: mix(hexc('#1FA83A'), hexc('#8CFF5A'), smooth(-.5, .8, n[:, 1]))
    m.add(sdf(goo, (-.75, .55, -1.55), (.75, 1.25, -.85), .026, 1100).color(col).gloss(.98).emit(.16).bone('body'), sdf(goo2, (-.95, .08, -.5), (.95, .65, .5), .026, 1100).color(col).gloss(.98).emit(.16).bone('body'))
    for x, y, z, r in ((.18, 1.16, -1.16, .045), (-.28, 1.15, -1.26, .035), (.55, .56, .08, .035), (-.50, .56, -.14, .04)):
        m.add(ball(r, 10, 7).move(x, y, z).color('#C6FF9E').gloss(1).emit(.25).bone('body'))
    # Двигатель: колбы со светящейся слизью.
    for s in SIDES:
        m.add(cyl(.095, .30, .03, 14).rot('x', 90).move(s * .20, .80, -1.24).color('#94A3B8').gloss(.9).bone('body'), ball(.085, 12, 8).move(s * .20, .80, -1.40).color(GREEN).emit(1.3).noao().bone('body'))
    m.add(tube([(np.cos(a) * .15, .74 + np.sin(a) * .13, .34 - np.sin(a) * .07) for a in np.arange(18) * TAU / 18], .024, 7, closed=True).color(DEEP).gloss(.7).bone('body'), tube([(0, .74, .34), (0, .52, .52)], .022, 6).color('#94A3B8').gloss(.9).bone('body'))
    m.add(tube([(-.34, .80, -1.16), (-.36, 1.72, -1.24)], .014, 5).color('#CBD5E1').gloss(.9).bone('extra'), plate([(0, 0), (.44, -.12), (0, -.26)], .016, .004).rot('y', 90).move(-.36, 1.70, -1.24).color(GREEN).emit(.25).bone('extra'))
    for x in (.56, -.56):
        wheel(m, 'wheelF', x, zs[0], .29, .28, GREEN, V)
        m.add(tube([(x * .5, .36, zs[0]), (x, .30, zs[0])], .030, 6).color('#94A3B8').gloss(.9).bone('body'))
    for x in (.62, -.62):
        wheel(m, 'wheelB', x, zs[1], .35, .34, GREEN, V)
    m.socket('seat', 'body', (0, .36, -.26)).socket('puff0', 'body', (.20, .80, -1.55)).socket('puff1', 'body', (-.20, .80, -1.55)).socket('top', 'body', (0, 1.75, 0))


def car_van(m):
    """Фургон доставки Monster Mart: на крыше — фирменный пакет-монстр."""
    c, d = '#8B5CF6', '#5B2FC4'
    zs = (.98, -.92)
    m.bone('body', 'root', (0, .36, 0)).bone('wheelF', 'root', (0, .32, zs[0])).bone('wheelB', 'root', (0, .32, zs[1])).bone('extra', 'body', (0, 1.78, -.42))
    f0 = lambda p: smin(s_box(p, (0, .70, .02), (.80, .34, 1.48), .20), smax(s_box(p, (0, 1.16, -.20), (.78, .62, 1.24), .20), (p[:, 2] * .80 + p[:, 1] * .60) - 1.50, .10), .10)
    f = arches(f0, zs, .40, .32, .48)
    m.add(sdf(f, (-.95, .28, -1.7), (.95, 1.95, 1.75), .048, 4200).color(lambda v, n: np.where((v[:, 1] < .74)[:, None], mix(hexc('#3C1E93'), hexc(d), smooth(.34, .72, v[:, 1])), mix(hexc('#7C4DF0'), hexc('#A98BFF'), smooth(.8, 1.75, v[:, 1])))).gloss(.8).bone('body'))
    for s in SIDES:
        m.add(tube([(s * .815, .745, z) for z in np.linspace(-1.36, 1.30, 9)], .026, 6).color(GREEN).emit(.5).gloss(.7).bone('body'))
    m.add(patch(f, rrect(0, 1, 0, 1.30, .60, .25, .12), (-.70, .98, .30), (.70, 1.62, 1.15), .017, 1000, .006, .016).color(GLASS).gloss(1).bone('body'))
    m.add(patch(f, rrect(2, 1, .42, 1.25, .25, .20, .09), (-.95, 1.0, .12), (.95, 1.50, .72), .017, 800, .006, .016).color(GLASS).gloss(1).bone('body'))
    headlights(m, f, .50, .90, 1.48, .225, '#7C3AED', lid=52)
    m.add(*smile(f, tuple(snap(f, (0, .76, 1.7))), .80, .24, 'body', '#3A1030', tongue='#FF6FA8', teeth=[(-.20, .12, .10, True), (.20, .12, .10, True)], step=.018))
    for z0, z1, y in ((1.26, 1.66, .38), (-1.28, -1.58, .40)):
        m.add(tube(bez((-.84, y, z0), (-.78, y, z1 * 1.04), (.78, y, z1 * 1.04), (.84, y, z0), n=13), .070, 9).color('#E2E8F0').gloss(.95).bone('body'))
    for s in SIDES:   # знак магазина на бортах
        o = lambda p, s=s: stick(p.scale(.66, .66, .50), (s * .80, 1.20, -.58), (s, 0, 0)).bone('body')
        m.add(stick(cyl(.47, .03, .010, 30).rot('x', 90), (s * .785, 1.25, -.58), (s, 0, 0)).color(GOLD).gloss(.9).bone('body'), stick(cyl(.43, .036, .008, 30).rot('x', 90), (s * .786, 1.25, -.58), (s, 0, 0)).color('#2B1B52').gloss(.6).bone('body'), *[q.thin() for q in bag_monster(o)])
        m.add(ball(.085, 12, 8).scale(1, 1, .5).move(s * .62, .86, -1.45).color(RED).emit(.9).noao().bone('body'))
    # Фигура на крыше.
    m.add(cyl(.34, .08, .02, 24).move(0, 1.80, -.42).color(GOLD).gloss(.95).bone('extra'))
    m.add(*[q.rot('y', 180).move(0, 2.24, -.42).bone('extra') for q in bag_monster(lambda p: p.scale(.92, .92, .92), True)])
    for x in (.70, -.70):
        for z in zs:
            wheel(m, 'wheelF' if z > 0 else 'wheelB', x, z, .32, .26, GREEN, '#2B1B52')
    m.socket('puff0', 'body', (-.45, .32, -1.62)).socket('top', 'body', (0, 2.6, -.3))


def car_cart(m):
    """Тележка из магазина с ракетными двигателями. В корзине — гость и покупки."""
    c = '#D7E0F5'
    m.bone('body', 'root', (0, .30, 0)).bone('wheelF', 'root', (0, .17, .74)).bone('wheelB', 'root', (0, .17, -.70)).bone('extra', 'body', (0, .78, -1.10))
    top, bot = [(-.62, 1.16, -.92), (.62, 1.16, -.92), (.52, 1.02, 1.05), (-.52, 1.02, 1.05)], [(-.48, .44, -.72), (.48, .44, -.72), (.40, .44, .82), (-.40, .44, .82)]
    for r_, r in ((top, .042), (bot, .034)):
        m.add(tube(rounded(r_), r, 8, closed=True).color(c).gloss(.95).bone('body'))
    P = lambda q: np.array(q, F)
    for i in range(4):
        a, b, e, g = P(top[i]), P(top[(i + 1) % 4]), P(bot[i]), P(bot[(i + 1) % 4])
        n = 6 if i % 2 == 0 else 9
        for k in range(n + 1):
            t = k / n
            m.add(tube([a + (b - a) * t, e + (g - e) * t], .015, 5, caps=False).color(c).gloss(.95).bone('body'))
        for t in (.33, .66):
            m.add(tube([a + (e - a) * t, b + (g - b) * t], .015, 5, caps=False).color(c).gloss(.95).bone('body'))
    m.add(rbox(.94, .05, 1.52, .02, 1).move(0, .43, .05).color('#8FA0C8').gloss(.8).bone('body'))
    for s in SIDES:
        m.add(tube([(s * .60, 1.14, -.90), (s * .60, 1.36, -1.10)], .036, 7).color(c).gloss(.95).bone('body'), tube([(s * .46, .44, -.70), (s * .40, .24, -.72), (s * .38, .24, .76), (s * .38, .44, .80)], .036, 7).color('#A9B8DC').gloss(.95).bone('body'))
    m.add(tube([(-.64, 1.37, -1.11), (.64, 1.37, -1.11)], .060, 10).color(RED).gloss(.6).bone('body'))
    # Табличка с глазами спереди: тележка тоже живая.
    m.add(rbox(.86, .34, .08, .07, 2).move(0, .76, 1.02).color(V).gloss(.75).bone('body'))
    headlights(m, lambda p: s_box(p, (0, .76, 1.02), (.43, .17, .04), .03), .20, .82, 1.10, .150, '#6D28D9', lid=52)
    m.add(tube(bez((-.15, .655, 1.075), (-.05, .61, 1.085), (.05, .61, 1.085), (.15, .655, 1.075), n=8), .018, 6).color('#1A1030').noao().bone('body'))
    # Ракеты.
    for s in SIDES:
        x, y, z = s * .40, .66, -1.02
        m.add(lathe([(.10, -.44), (.17, -.38), (.185, -.10), (.185, .22), (.15, .40), (.08, .54), (0, .60)], 20).rot('x', 90).move(x, y, z).color(lambda v, n: np.where(((v[:, 2] > z + .18) | (np.abs(v[:, 2] - z + .16) < .05))[:, None], hexc(RED), hexc(WHITE))).gloss(.85).bone('body'))
        m.add(lathe([(.08, 0), (.15, -.12), (.17, -.16)], 18).rot('x', 90).move(x, y, z - .42).color('#475569').gloss(.85).bone('body'))
        for a in (20, 140, 260):
            m.add(plate([(0, 0), (.20, -.16), (.20, .0), (.04, .26)], .03, .008).rot('x', 90).move(.16, 0, -.28).rot('z', a).move(x, y, z).color(GOLD).gloss(.8).bone('body'))
        for r, h, col in ((.13, .62, '#FF7A1F'), (.085, .46, '#FFE14D')):
            m.add(lathe([(0, -h), (r * .7, -h * .55), (r, -.06), (r * .8, 0)], 12).rot('x', 90).move(x, y, z - .54).color(col).emit(1.7).noao().bone('extra'))
        m.add(ball(.26, 12, 8).scale(1, 1, 1.5).move(x, y, z - .74).color('#FF9F43').halo(.45).bone('extra'))
    for x, y, z, w, h, col, rb in ((-.24, .62, .46, .36, .34, '#25D9DE', WHITE), (.24, .60, .52, .32, .30, '#FFD447', RED), (.02, .88, .50, .30, .26, '#FF7AB6', WHITE), (-.28, .58, -.52, .30, .28, '#73FF57', V)):
        m.add(rbox(w, h, w, .02, 1).move(x, y, z).color(col).gloss(.55).bone('body'), rbox(w * .2, h + .008, w + .008, .004, 0).move(x, y, z).color(rb).gloss(.7).bone('body'), rbox(w + .008, h + .008, w * .2, .004, 0).move(x, y, z).color(rb).gloss(.7).bone('body'))
    for x in (.40, -.40):
        for z, b in ((.74, 'wheelF'), (-.70, 'wheelB')):
            wheel(m, b, x, z, .17, .13, '#CBD5E1', V)
    m.socket('seat', 'body', (.05, .46, -.20)).socket('puff0', 'body', (.40, .66, -2.0)).socket('puff1', 'body', (-.40, .66, -2.0)).socket('top', 'body', (0, 1.9, 0))


def car_snail(m):
    """Улитка с домиком вместо раковины: едет не спеша."""
    m.bone('body', 'root', (0, .20, 0)).bone('extra', 'body', (0, .55, -.25)).bone('stalkR', 'body', (.20, .86, 1.02)).bone('stalkL', 'body', (-.20, .86, 1.02))
    sk, dk = '#FFD29B', '#F2894A'
    f = lambda p: smin(smin(smax(s_ell(p, (0, .16, -.10), (.52, .34, 1.52)), -p[:, 1] + .01, .04), s_cap(p, (0, .30, .82), (0, .66, 1.08), .30, .36), .22), s_cap(p, (0, .14, -1.0), (0, .07, -1.72), .20, .05), .14)
    m.add(sdf(f, (-.7, -.02, -1.95), (.7, 1.15, 1.6), .040, 2600).color(lambda v, n: np.where((v[:, 1] < .12)[:, None], hexc('#FF9F6B'), mix(hexc(dk), hexc(sk), smooth(-.5, .7, n[:, 1] + .25 * np.sin(v[:, 2] * 9) * (v[:, 1] < .5))))).gloss(.75).bone('body'))
    for s, b in ((1, 'stalkR'), (-1, 'stalkL')):
        m.add(tube(bez((s * .17, .88, 1.02), (s * .24, 1.12, 1.04), (s * .25, 1.36, 1.14), n=6), [.085, .072, .064, .060, .060, .062], 9).color(sk).gloss(.7).bone(b))
        c = np.array([s * .25, 1.45, 1.15], F)
        m.add(ball(.165, 16, 11).move(*c).color(WHITE).gloss(.95).emit(.12).bone(b), ball(.090, 13, 9).scale(1, 1, .5).move(*(c + [-s * .015, -.01, .130])).color('#2B1548').gloss(1).noao().bone(b), ball(.030, 8, 6).move(*(c + [.03, .05, .165])).color(WHITE).emit(1).noao().bone(b))
        l = ball(.176, 16, 11)
        l.f = l.f[l.v[l.f].mean(1)[:, 1] > .035]
        m.add(l.rot('x', -14).move(*c).color(dk).gloss(.5).bone(b))
    m.add(*smile(f, tuple(snap(f, (0, .70, 1.45))), .36, .13, 'body', '#5A1A30', tongue='#FF6FA8', step=.010))
    for s in SIDES:
        m.add(ball(.075, 11, 8).scale(1, .62, .30).move(*snap(f, (s * .25, .70, 1.38))).color('#FF8FA8').gloss(.35).noao().bone('body'))
    # Домик-раковина: спираль, дверь, окна и труба.
    o = np.array([0, .98, -.34], F)
    shell = lambda p: s_ell(p, o, (.56, .74, .80))
    m.add(sdf(lambda p: shell(p) - .022 * np.cos(np.arctan2(p[:, 1] - o[1], p[:, 2] - o[2]) * 2 - np.hypot(p[:, 1] - o[1], p[:, 2] - o[2]) * 13) * smooth(.0, .3, np.abs(p[:, 0])), (-.75, .15, -1.25), (.75, 1.85, .6), .036, 6400)
          .color(lambda v, n: mix(hexc('#FF5FA2'), hexc('#8B5CF6'), smooth(-.3, .3, np.sin(np.arctan2(v[:, 1] - o[1], v[:, 2] - o[2]) * 2 - np.hypot(v[:, 1] - o[1], v[:, 2] - o[2]) * 13)))).gloss(.7).bone('extra'))
    for s in SIDES:
        for z, y, r in ((-.62, 1.20, .135), (-.02, 1.22, .135)):
            q, n = surf(shell, (s * .8, y, z))
            m.add(stick(cyl(r + .035, .05, .014, 20).rot('x', 90), q, n, lift=.012).color(GOLD).gloss(.9).bone('extra'), stick(cyl(r, .056, .010, 20).rot('x', 90), q, n, lift=.016).color('#FFE58A').emit(.95).noao().bone('extra'))
            m.add(stick(rbox(r * 2, .022, .02, .004, 0), q, n, lift=.048).color(GOLD).bone('extra'), stick(rbox(.022, r * 2, .02, .004, 0), q, n, lift=.048).color(GOLD).bone('extra'))
        q, n = surf(shell, (s * .8, .74, -.32))
        door = [(-.14, -.24), (.14, -.24), (.14, .06), (.10, .17), (0, .22), (-.10, .17), (-.14, .06)]
        m.add(stick(prism([(x * 1.22, y * 1.16) for x, y in door], .05, .012), q, n, lift=.014).color(GOLD).gloss(.9).bone('extra'), stick(prism(door, .06, .010), q, n, lift=.022).color('#0FB3BE').gloss(.6).bone('extra'), stick(ball(.022, 8, 6).move(.08, -.05, -.04), q, n, lift=.022).color(GOLD).gloss(.9).bone('extra'))
    m.add(rbox(.22, .34, .22, .03, 1).move(.14, 1.76, -.58).color('#E8875A').gloss(.3).bone('extra'), rbox(.28, .07, .28, .02, 1).move(.14, 1.93, -.58).color('#B85A34').gloss(.3).bone('extra'))
    m.socket('puff0', 'extra', (.14, 2.05, -.58)).socket('top', 'body', (0, 2.1, 0))


def car_ufo(m):
    """Парящая капсула: колёс нет, под днищем светится кольцо."""
    m.bone('body', 'root', (0, .55, 0)).bone('extra', 'body', (0, .60, 0))
    f = lambda p: smin(s_ell(p, (0, .60, -.05), (.90, .34, 1.32)), s_ell(p, (0, .64, 1.0), (.46, .28, .55)), .2)
    m.add(sdf(f, (-1.1, .2, -1.6), (1.1, 1.0, 1.75), .045, 2400).color(lambda v, n: mix(hexc('#6D5BD0'), hexc('#C9D2F5'), smooth(.38, .86, v[:, 1]))).gloss(.95).bone('body'))
    m.add(tube([(np.cos(a) * .935, .60, np.sin(a) * 1.36 - .04) for a in np.arange(36) * TAU / 36], .050, 8, closed=True).color(V).gloss(.9).bone('body'))
    for k in range(12):
        a = (k + .5) * TAU / 12
        m.add(ball(.055, 9, 7).move(np.cos(a) * .80, .775, np.sin(a) * 1.14 - .05).color((GREEN, GOLD, PINK, BLUE)[k % 4]).emit(1.5).noao().bone('body'))
    m.add(tube([(np.cos(a) * .50, .36, np.sin(a) * .80 - .05) for a in np.arange(30) * TAU / 30], .045, 7, closed=True).color('#67E8F9').emit(1.9).noao().bone('body'))
    m.add(cyl(.95, .012, .004, 30).scale(1, 1, 1.45).move(0, .03, -.05).color('#67E8F9').glow().emit(.30).bone('body'))
    headlights(m, f, .24, .80, 1.34, .165, '#8B7BE8', lid=52)
    m.add(tube(bez((-.14, .565, 1.535), (-.05, .52, 1.56), (.05, .52, 1.56), (.14, .565, 1.535), n=8), .018, 6).color('#1A1030').noao().bone('body'))
    dome = ball(.62, 26, 13)
    dome.f = dome.f[dome.v[dome.f].mean(1)[:, 1] > -.02]
    m.add(dome.scale(1, 1.28, 1.16).move(0, .88, -.22).color('#BAE6FD').halo(.48).bone('body'), tube([(np.cos(a) * .63, .905, np.sin(a) * .73 - .22) for a in np.arange(28) * TAU / 28], .040, 8, closed=True).color(GOLD).gloss(.95).bone('body'))
    for s in SIDES:
        m.add(plate([(0, 0), (-.50, .36), (-.66, .34), (-.46, -.08)], .05, .014).rot('y', -90).move(s * .62, .66, -.95).color(V2).gloss(.8).bone('body'), cyl(.13, .34, .04, 16).rot('x', 90).move(s * .42, .60, -1.36).color('#64748B').gloss(.9).bone('body'), ball(.11, 12, 8).move(s * .42, .60, -1.52).color('#67E8F9').emit(1.8).noao().bone('body'))
    m.add(tube([(0, 1.66, -.22), (0, 1.88, -.24)], .014, 5).color('#CBD5E1').gloss(.9).bone('extra'), ball(.050, 10, 7).move(0, 1.91, -.24).color(RED).emit(1.6).noao().bone('extra'))
    m.socket('seat', 'body', (0, .64, -.22)).socket('puff0', 'body', (.42, .60, -1.65)).socket('puff1', 'body', (-.42, .60, -1.65)).socket('top', 'body', (0, 2.0, 0))


def car_fish(m):
    """Рыба-подлодка: иллюминаторы, винт и фонарик на удочке."""
    m.bone('body', 'root', (0, .80, 0)).bone('extra', 'body', (0, .82, -1.34)).bone('lamp', 'body', (0, 1.42, .90)).bone('finR', 'body', (.56, .70, .20)).bone('finL', 'body', (-.56, .70, .20))
    c, d = '#FF8A3D', '#FFD27A'
    f = lambda p: smin(s_ell(p, (0, .84, .12), (.66, .64, 1.24)), s_cap(p, (0, .82, -.9), (0, .82, -1.30), .30, .20), .2)
    m.add(sdf(f, (-.9, .1, -1.7), (.9, 1.7, 1.6), .046, 3000).color(lambda v, n: mix(hexc(d), hexc(c), smooth(.40, .95, v[:, 1])) * np.where((np.sin(v[:, 2] * 7.5) > .55) & (v[:, 1] > .55), .82, 1.)[:, None]).gloss(.85).bone('body'))
    headlights(m, f, .40, 1.06, 1.05, .250, '#E8641B', lid=52)
    m.add(*smile(f, tuple(snap(f, (0, .66, 1.4))), .62, .20, 'body', '#5A1A30', tongue='#FF6FA8', teeth=[(-.13, .10, .08, True), (.13, .10, .08, True)], step=.016))
    for s, b in ((1, 'finR'), (-1, 'finL')):
        for z in (-.42, .10):
            q, n = surf(f, (s * .9, .92, z))
            m.add(stick(cyl(.175, .05, .014, 22).rot('x', 90), q, n, lift=.012).color(GOLD).gloss(.95).bone('body'), stick(cyl(.130, .056, .010, 20).rot('x', 90), q, n, lift=.016).color('#67E8F9').emit(.65).gloss(1).bone('body'))
        m.add(plate([(0, .10), (.50, .02), (.60, -.16), (.40, -.24), (.08, -.14)], .05, .014).rot('y', 90 - s * 62).move(s * .58, .66, .30).color('#FFB45E').gloss(.6).bone(b))
    m.add(plate([(.62, 0), (.30, .40), (-.30, .48), (-.62, .22), (-.56, 0)], .07, .02).rot('y', -90).move(0, 1.38, -.10).color('#FFB45E').gloss(.6).bone('body'))
    m.add(tube(bez((0, 1.42, .90), (0, 1.90, 1.02), (0, 1.92, 1.50), (0, 1.66, 1.56), n=10), .026, 7).color('#B85A1E').gloss(.6).bone('lamp'), ball(.115, 14, 10).move(0, 1.58, 1.56).color('#D9FF7A').emit(1.8).noao().bone('lamp'), ball(.28, 14, 9).move(0, 1.58, 1.56).color('#D9FF7A').halo(.45).bone('lamp'))
    m.add(cyl(.085, .18, .03, 14).rot('x', 90).move(0, .82, -1.44).color(GOLD).gloss(.95).bone('extra'))
    for a in (0, 120, 240):
        m.add(ball(1, 14, 8).scale(.13, .34, .035).rot('y', 28).move(0, .26, 0).rot('z', a).move(0, .82, -1.48).color(GOLD).gloss(.95).bone('extra'))
    m.add(cyl(.80, .012, .004, 28).scale(1, 1, 1.5).move(0, .03, 0).color('#7DD3FC').glow().emit(.12).bone('body'))
    m.socket('puff0', 'body', (0, .82, -1.65)).socket('top', 'body', (0, 1.9, 0))


def car_bus(m):
    """Дракон-автобус с открытым верхом: в нём сразу видно всех, кто едет в магазин."""
    zs, R1, R0 = (1.42, -1.42), '#FF5B45', '#C81E4A'
    m.bone('body', 'root', (0, .45, 0)).bone('wheelF', 'root', (0, .36, zs[0])).bone('wheelB', 'root', (0, .36, zs[1])).bone('tail', 'body', (0, .95, -2.12))
    m.bone('wingR', 'body', (.82, 1.20, 1.12)).bone('wingL', 'body', (-.82, 1.20, 1.12)).bone('extra', 'body', (0, 1.28, 1.22))
    cav = lambda p: s_box(p, (0, 1.42, -.50), (.70, .72, 1.52), .12)
    tub = lambda p: smin(s_box(p, (0, .80, -.20), (.86, .46, 2.00), .28), s_ell(p, (0, .84, 1.62), (.86, .60, .74)), .22)
    head = lambda p: smin(smin(tub(p), s_ell(p, (0, .66, 2.12), (.70, .38, .50)), .20), np.minimum(s_ell(p, (.40, 1.26, 1.72), (.30, .27, .30)), s_ell(p, (-.40, 1.26, 1.72), (.30, .27, .30))), .12)
    f0 = lambda p: smax(head(p), -cav(p), .05)
    f = arches(f0, zs, .44, .36, .52)
    def paint(v, n):
        c = mix(hexc(R0), hexc(R1), smooth(.40, 1.05, v[:, 1] + .15 * n[:, 1]))
        belly = smooth(.62, .54, v[:, 1]) * smooth(1.2, 1.7, v[:, 2])
        c = mix(c, hexc('#FFE3B0') * (1 - .10 * (np.sin(v[:, 1] * 46) > .2))[:, None], belly)
        return np.where((cav(v) < .03)[:, None], mix(hexc('#3C1E86'), hexc('#7C4DF0'), smooth(.7, 1.25, v[:, 1])), c)
    m.add(sdf(f, (-1.0, .25, -2.4), (1.0, 1.75, 2.85), .050, 6400).color(paint).gloss(.8).bone('body'))
    # Кромка бортов, лента с названием, сиденья.
    rim = [(x, 1.262, z) for x, z in [(.78, .96), (.80, .80), (.80, -1.90), (.72, -2.06), (.56, -2.13), (-.56, -2.13), (-.72, -2.06), (-.80, -1.90), (-.80, .80), (-.78, .96)]]
    m.add(tube(rim, .048, 9).color(GOLD).gloss(.95).bone('body'))
    for s in SIDES:
        m.add(rbox(.05, .34, 2.24, .02, 1).move(s * .858, .985, -.50).color('#4C1D95').gloss(.6).bone('body'))
        for y in (.815, 1.155):
            m.add(tube([(s * .880, y, -1.62), (s * .880, y, .62)], .018, 6).color(GOLD).gloss(.95).bone('body'))
        letters(m, 'MONSTER BUS', .215, (s * .884, .878, -.50), (s, 0, 0), color='#FFF3C4', emit=.45, gap=.012, depth=.045)
    for r in range(5):
        z = .62 - r * .54
        m.add(rbox(1.28, .40, .10, .045, 2).move(0, .93, z - .24).color((TEAL, PINK)[r % 2]).shade(1.1, .8).gloss(.5).bone('body'))
        for k, s in enumerate(SIDES):
            m.socket(f'seat{r * 2 + k}', 'body', (s * .33, .74, z))
    # Морда: глаза-фары, ноздри с дымом, клыки, рога и табличка маршрута.
    headlights(m, head, .40, 1.30, 1.90, .245, '#E8402E', look=(.10, -.08), lid=50)
    m.add(*smile(head, tuple(snap(head, (0, .62, 2.62))), 1.04, .25, 'body', '#4A0F2A', tongue='#FF7AB6', teeth=[(x, .10, .09, True) for x in (-.36, -.24, .24, .36)] + [(-.12, .09, .07, True), (0, .09, .07, True), (.12, .09, .07, True), (-.30, .11, .12, False), (.30, .11, .12, False)], step=.018))
    for s in SIDES:
        q = snap(head, (s * .20, .94, 2.50))
        m.add(ball(.085, 12, 9).scale(1.1, .8, .8).move(*q).color(R1).gloss(.7).bone('body'), ball(.050, 10, 7).scale(1.1, .9, .7).move(*(q + [0, .01, .050])).color('#5A0F2A').noao().bone('body'))
        m.socket('puff%d' % (0 if s > 0 else 1), 'body', tuple(q + np.array([0, .04, .14], F)))
        fin = [(0, -.14), (.20, -.28), (.42, -.14), (.34, .02), (.50, .18), (.30, .22), (.28, .42), (.08, .28), (0, .16)]
        m.add(plate([(s * x, y) for x, y in fin], .05, .014).rot('y', -s * 34).move(s * .74, .98, 1.50).color('#FFB020').gloss(.5).bone('body'))
        ls = tube(bez((s * .24, 1.60, 1.86), (s * .42, 1.72, 1.92), (s * .62, 1.58, 1.86), n=7), [.020, .034, .042, .042, .036, .028, .014], 7)
        m.add(ls.color('#9F1239').gloss(.4).bone('body'))
    horns(m, .42, 1.42, 1.44, .52, .105, lean=.45)
    m.add(rbox(.98, .30, .10, .05, 2).rot('x', -8).move(0, 1.62, 1.16).color('#160C2C').gloss(.8).bone('extra'), tube([(-.50, 1.465, 1.18), (.50, 1.465, 1.18), (.50, 1.775, 1.14), (-.50, 1.775, 1.14)], .026, 7, closed=True).color(GOLD).gloss(.95).bone('extra'))
    for x in (-.34, .34):
        m.add(tube([(x, 1.22, 1.10), (x, 1.48, 1.15)], .030, 7).color(GOLD).gloss(.9).bone('extra'))
    letters(m, 'MART', .185, (0, 1.53, 1.222), (0, -.139, .990), up=(0, 1, 0), color=GREEN, emit=1.5, bone='extra', gap=.02)
    # Хвост со стрелкой, шипы и крылья.
    tail = bez((0, .90, -2.27), (0, 1.00, -2.86), (0, 1.75, -2.85), (0, 1.86, -2.42), n=12)
    m.add(tube(tail, [.24, .225, .205, .185, .165, .145, .125, .108, .092, .078, .066, .056], 10).color(lambda v, n: mix(hexc(R0), hexc(R1), smooth(.8, 1.3, v[:, 1]))).gloss(.75).bone('tail'), plate([(0, .30), (.22, -.02), (.07, .03), (0, -.10), (-.07, .03), (-.22, -.02)], .06, .016).rot('x', 24).move(0, 1.90, -2.36).color(GOLD).gloss(.85).bone('tail'))
    for k in (2, 4, 6):
        a, b = tail[k], tail[k + 1]
        d = (b - a) / np.linalg.norm(b - a)
        u = np.array([0, d[2], -d[1]], F) * (1 if d[2] > 0 else -1) * -1
        m.add(tube([a + u * .10, a + u * .32], [.075, .010], 7).color(GOLD).gloss(.8).bone('tail'))
    for s, b in ((1, 'wingR'), (-1, 'wingL')):
        w = [(x * .74, y * .74) for x, y in ((0, -.05), (.10, .40), (.30, .66), (.62, .72), (.50, .46), (.58, .24), (.38, .22), (.34, .0), (.16, .07))]
        ang = 34
        m.add(plate(w, .05, .014).rot('y', ang if s > 0 else 180 - ang).move(s * .84, 1.20, 1.12).color('#FFB020').gloss(.5).bone(b))
        q = lambda x, y: np.array([x * np.cos(np.radians(ang)) * s, y, -x * np.sin(np.radians(ang))], F) + [s * .84, 1.20, 1.12]
        for tip in ((.46, .53), (.43, .18), (.25, 0)):
            m.add(tube([q(0, 0), q(tip[0] * .5, tip[1] * .5 + .10), q(*tip)], [.040, .030, .012], 7).color(R0).gloss(.6).bone(b))
    for s in SIDES:
        m.add(ball(.10, 12, 8).scale(1, 1, .5).move(s * .58, .82, -2.19).color(GOLD).emit(1.).noao().bone('body'))
    for x in (.76, -.76):
        for z in zs:
            wheel(m, 'wheelF' if z > 0 else 'wheelB', x, z, .36, .28, GOLD, '#B3123F')
    m.socket('top', 'body', (0, 2.1, 0))


def bus_stop(m):
    """Знак остановки: столбик с мордочкой автобуса и расписание."""
    m.bone('sign', 'root', (0, 1.72, 0))
    m.add(lathe([(.20, 0), (.20, .05), (.14, .09), (.075, .13), (.05, .18)], 18).color('#4C1D95').gloss(.7), cyl(.040, 1.62, .01, 12).move(0, .95, 0).color('#7C4DF0').gloss(.8), ball(.060, 11, 8).move(0, 1.77, 0).color(GOLD).gloss(.95))
    f = lambda p: s_ell(p, (0, 2.06, 0), (.34, .30, .13))
    m.add(sdf(f, (-.42, 1.7, -.2), (.42, 2.42, .2), .030, 600).color(lambda v, n: mix(hexc('#C81E4A'), hexc('#FF5B45'), smooth(1.85, 2.2, v[:, 1]))).gloss(.8).bone('sign'))
    for s in SIDES:
        m.add(ball(.105, 14, 10).scale(1, 1, .6).move(s * .135, 2.15, .09).color(WHITE).gloss(.95).emit(.15).noao().bone('sign'), ball(.055, 11, 8).scale(1, 1, .5).move(s * .120, 2.145, .142).color('#2B1548').gloss(1).noao().bone('sign'), ball(.018, 7, 5).move(s * .120 + .018, 2.170, .166).color(WHITE).emit(1).noao().bone('sign'))
        m.add(tube(bez((s * .19, 2.27, 0), (s * .33, 2.32, 0), (s * .33, 2.50, 0), n=6), [.046, .042, .036, .028, .018, .006], 7).color(IVORY).gloss(.5).bone('sign'))
    m.add(*smile(f, (0, 2.015, .12), .34, .10, 'sign', '#4A0F2A', teeth=[(-.07, .05, .04, True), (.07, .05, .04, True)], step=.010))
    m.add(rbox(.62, .24, .07, .04, 2).move(0, 1.60, .05).color('#160C2C').gloss(.8).bone('sign'), tube([(-.31, 1.48, .055), (.31, 1.48, .055), (.31, 1.72, .055), (-.31, 1.72, .055)], .018, 6, closed=True).color(GOLD).gloss(.95).bone('sign'))
    letters(m, 'BUS', .145, (0, 1.53, .092), (0, 0, 1), color=GREEN, emit=1.4, bone='sign', gap=.02)
    m.add(rbox(.40, .46, .04, .02, 1).move(0, 1.08, .05).color(WHITE).gloss(.5), rbox(.34, .07, .05, .01, 1).move(0, 1.25, .052).color(V).gloss(.5))
    for k in range(4):
        m.add(rbox(.09, .035, .05, .008, 1).move(-.11, 1.165 - k * .075, .052).color((GREEN, GOLD, PINK, BLUE)[k]).gloss(.5), rbox(.18, .022, .05, .006, 1).move(.06, 1.165 - k * .075, .052).color('#A79BCB').gloss(.4))


ALL = {}


def _add(name, fn, shadow=(), **kw):
    def run():
        m = Model(name)
        fn(m)
        if shadow:
            m.shadow(.45, 32, yaws=shadow)
        m.save(**kw)
    ALL[name] = run


for _f in (car_taxi, car_coffin, car_slime, car_van, car_cart, car_snail, car_bus):
    _add(_f.__name__, _f, (180,), ao=.40, ground=True)
for _f in (car_ufo, car_fish):
    _add(_f.__name__, _f, (180,), ao=.40)
_add('bus_stop', bus_stop, (225,), ao=.25, ground=True)


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
