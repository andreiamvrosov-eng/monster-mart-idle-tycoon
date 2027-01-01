"""Украшения зала decor_*, мусор litter_* и предметы событий (портал, тарелка, чёрная дыра, дракон, рука великана).
Запуск: python3 decor.py [имя ...]. Украшения стоят лицом к +Z и видны со всех сторон: игрок поворачивает их сам."""
import sys
from mm.geo import *
from mm.char import patch, snap, disc, smile
from mm.guy import shard, facet, grad, noise, blob
from mm.bake import Model
from mm.text3d import text
from products import plate, ring, shape, swirl

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'
PINK, DARK, INDIGO = '#FF7AB6', '#1E1338', '#2B1B52'
TAU = 2 * np.pi
YAWS = (0, 90, 180, 270)


def turned(m, deg=180):
    """Плоские буквы и фигуры смотрят на -Z, а лицо украшения — на +Z."""
    return m.rot('y', deg)


def eyes(m, c, dx, r, bone='root', white='#FFFFFF', look=0.):
    """Круглые весёлые глаза на поверхности, обращённой к +Z."""
    c = np.asarray(c, F)
    for s in (-1, 1):
        q = c + [s * dx, 0, 0]
        m.add(ball(r, 14, 10).scale(1, 1.08, .55).move(*q).color(white).gloss(.95).noao().bone(bone),
              ball(r * .56, 11, 8).scale(1, 1.12, .5).move(*(q + [look * r, 0, r * .42])).color('#1A1030').gloss(1).noao().bone(bone),
              ball(r * .17, 7, 5).move(*(q + [look * r - r * .16, r * .22, r * .66])).color('#FFFFFF').emit(.6).noao().bone(bone))


def smile_tube(m, c, w, h, r, bone='root', col='#1A1030'):
    c = np.asarray(c, F)
    m.add(tube(bez(c + [-w, 0, -.004], c + [-w * .4, -h, .004], c + [w * .4, -h, .004], c + [w, 0, -.004], n=9), r, 6).color(col).noao().bone(bone))


# ---------------------------------------------------------------- украшения

def plant(m):
    """Кактус-монстрик в горшке: руки-отростки покачиваются."""
    m.bone('sway', 'root', (0, .34, 0)).bone('armA', 'sway', (.14, .62, 0)).bone('sway2', 'sway', (0, .95, 0))
    m.add(lathe([(.17, 0), (.20, .02), (.245, .28), (.275, .30), (.275, .36), (.235, .37), (.225, .33), (0, .33)], 22).color(lambda v, n: mix(hexc('#7C3AED'), hexc('#A78BFA'), smooth(.0, .36, v[:, 1]))).gloss(.55))
    m.add(cyl(.222, .02, .005, 20).move(0, .335, 0).color('#4A2F22'))
    for a in range(0, 360, 60):
        m.add(turned(prism(star(5, .042, .5), .012, .003), 180).move(0, .17, .232).rot('y', a).color(GOLD).gloss(.8).emit(.12).thin())
    f = lambda p: smin(smin(s_cap(p, (0, .40, 0), (0, .88, 0), .150, .135), s_cap(p, (.12, .60, 0), (.255, .64, .01), .055, .060), .04),
                       s_cap(p, (.262, .64, .01), (.270, .80, .015), .062, .056), .03)
    g = lambda p: smin(f(p), smin(s_cap(p, (-.12, .52, 0), (-.235, .55, .01), .050, .054), s_cap(p, (-.240, .55, .01), (-.250, .69, .015), .056, .050), .03), .04) - .006 * np.cos(np.arctan2(p[:, 0], p[:, 2]) * 10)
    m.add(sdf(g, (-.35, .28, -.2), (.36, 1.06, .2), .020, 1100).color(lambda v, n: mix(hexc('#15803D'), hexc('#7BE88A'), smooth(-.4, .8, n[:, 1] + .3 * np.cos(np.arctan2(v[:, 0], v[:, 2]) * 10)))).gloss(.35).bone('sway'))
    rnd = np.random.default_rng(2)
    for k in range(26):
        a, y = rnd.uniform(0, TAU), rnd.uniform(.45, .95)
        o = np.array([np.sin(a), 0, np.cos(a)], F)
        if o[2] > .75 and .62 < y < .90:
            continue
        q = np.array([0, y, 0], F) + o * (.150 - .02 * smooth(.5, .95, y))
        m.add(tube([q, q + o * .040 + [0, .010, 0]], [.0045, .001], 4, caps=False).color('#F5FFE0').noao().bone('sway'))
    eyes(m, (0, .79, .125), .058, .046, 'sway', look=.08)
    smile_tube(m, (0, .700, .152), .040, .040, .0085, 'sway', '#0F3D22')
    for k in range(7):
        a = k * TAU / 7
        m.add(ball(1, 10, 7).scale(.036, .016, .060).move(0, 0, .055).rot('x', -28).rot('y', np.degrees(a)).move(0, 1.015, 0).color(lambda v, n: mix(hexc('#F43F8E'), hexc('#FFB3D6'), smooth(1.01, 1.06, v[:, 1]))).gloss(.4).bone('sway'))
    m.add(ball(.032, 11, 8).move(0, 1.030, 0).color(GOLD).emit(.3).bone('sway'))


def bench_soft(m):
    c, d = '#A855F7', '#6D28D9'
    m.add(rbox(1.34, .20, .52, .085, 3, sub=.35).move(0, .36, 0).color(c).shade(1.08, .78).gloss(.35))
    m.add(rbox(1.30, .06, .48, .02, 1).move(0, .235, 0).color(GOLD).gloss(.9))
    for x in (-.44, -.15, .15, .44):   # стёжка пуговицами
        for z in (-.11, .11):
            m.add(ball(1, 10, 7).scale(.024, .012, .024).move(x, .458, z).color(GOLD).gloss(.9))
    for x in (-.295, 0, .295):
        m.add(tube([(x, .463, -.22), (x, .456, 0), (x, .463, .22)], .006, 5).color(d).thin())
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.add(cyl(.022, .22, .008, 10, r2=.034).move(sx * .56, .11, sz * .17).color(GOLD).gloss(.95))
        m.add(cyl(.085, .50, .035, 16).rot('x', 90).move(sx * .60, .515, 0).color('#7C3AED').gloss(.35))   # валики
        for sz in (-1, 1):
            m.add(cyl(.050, .02, .008, 14).rot('x', 90).move(sx * .60, .515, sz * .252).color(GOLD).gloss(.9), plate(star(5, .034, .5), .02).move(sx * .60, .515, sz * .262).color('#FFF7D6').emit(.15).thin())


def gumball(m):
    m.add(lathe([(.24, 0), (.26, .03), (.24, .07), (.15, .12), (.135, .30), (.17, .36), (.235, .40), (.25, .44), (.25, .70), (.235, .74), (.16, .76), (0, .76)], 22).color(RED).shade(1.05, .8).gloss(.75))
    m.add(cyl(.258, .035, .012, 22).move(0, .74, 0).color(GOLD).gloss(.95), cyl(.255, .03, .01, 22).move(0, .425, 0).color(GOLD).gloss(.95))
    for a in (0, 180):
        P = [rbox(.17, .19, .03, .015, 1).move(0, .575, .245).color('#E5E7EB').gloss(.9), cyl(.045, .03, .01, 16).rot('x', 90).move(0, .60, .268).color('#94A3B8').gloss(.9),
             rbox(.075, .022, .03, .006, 1).rot('z', 28).move(0, .60, .288).color('#F8FAFC').gloss(.9), rbox(.10, .055, .035, .012, 1).move(0, .505, .262).color('#334155').gloss(.4)]
        for p in P:
            m.add(p.rot('y', a))
    rnd = np.random.default_rng(3)
    c = np.array([0, 1.02, 0], F)
    cols = ('#FF4267', '#38BDF8', '#73FF57', '#FFD447', '#A855F7', '#FF9F43', '#F8FAFC')
    k = 0
    for i in range(120):   # жвачки: только видимый снаружи слой
        y = 1 - 2 * (i + .5) / 120
        a = i * 2.39996
        if y > .42:
            continue
        o = np.array([np.sin(a) * np.sqrt(1 - y * y), y, np.cos(a) * np.sqrt(1 - y * y)], F)
        m.add(ball(.042, 8, 6).move(*(c + o * .232 * rnd.uniform(.97, 1.02))).color(cols[k % 7]).gloss(.9).emit(.06))
        k += 1
    for i in range(20):
        a, r = i * 2.4, .045 * np.sqrt(i)
        m.add(ball(.042, 8, 6).move(np.sin(a) * r, 1.115 + rnd.uniform(-.01, .015), np.cos(a) * r).color(cols[i % 7]).gloss(.9).emit(.06))
    m.add(ball(.285, 24, 16).move(*c).color('#CDEBFF').halo(.42))
    m.add(cyl(.115, .05, .02, 18).move(0, 1.30, 0).color(RED).gloss(.75), ball(.05, 12, 9).move(0, 1.35, 0).color(GOLD).gloss(.95))


def balloons(m):
    """Связка шариков с подарком-грузиком."""
    m.bone('sway', 'root', (0, .24, 0)).bone('sway2', 'root', (0, .24, 0))
    m.add(rbox(.24, .20, .24, .02, 2).move(0, .10, 0).color('#38BDF8').gloss(.5), rbox(.26, .05, .26, .015, 1).move(0, .205, 0).color('#7DD3FC').gloss(.5))
    for r in (0, 90):
        m.add(rbox(.05, .235, .266, .008, 0).rot('y', r).move(0, .1175, 0).color(PINK).gloss(.6))
    B = [((-.16, 1.30, .03), .165, '#FF4267', 0), ((.17, 1.42, -.03), .170, '#38BDF8', 1), ((.01, 1.68, .02), .175, '#FFD447', 0), ((-.20, 1.02, -.12), .140, '#73FF57', 1), ((.22, 1.10, .10), .150, '#A855F7', 0), ((.02, 1.24, .20), .150, '#FF7AB6', 1)]
    for c, r, col, k in B:
        b = ('sway', 'sway2')[k]
        c = np.array(c, F)
        q = ball(r, 18, 13)
        q.v[:, 1] *= np.where(q.v[:, 1] < 0, 1.24, 1.04)
        m.add(q.move(*c).color(col).shade(1.12, .80).gloss(.95).emit(.05).bone(b), lathe([(0, .0), (.030, .0), (.008, .026)], 8).move(c[0], c[1] - r * 1.24 - .022, c[2]).color(col).gloss(.7).bone(b))
        s = c - [0, r * 1.24 + .022, 0]
        m.add(tube(bez(s, (s[0] * .6, s[1] * .55 + .1, s[2] * .6), (0, .24, 0), n=7), .0040, 4, caps=False).color('#F1F5F9').noao().bone(b))
    eyes(m, (.02, 1.27, .325), .045, .034, 'sway2')
    smile_tube(m, (.02, 1.205, .340), .030, .030, .006, 'sway2')


def arcade(m):
    """Игровой автомат с пиксельными монстрами."""
    side = np.array([(-.36, 0), (.36, 0), (.36, .62), (.25, .80), (.16, 1.18), (.30, 1.30), (.30, 1.62), (-.36, 1.62)], F)
    for s in (-1, 1):   # боковины: профиль в плоскости ZY
        for f in (90, 270):
            p = side * [1 if f == 90 else -1, 1]
            m.add(prism(p, .025, .008).rot('y', f).move(s * .36 + (-.0125 if f == 90 else .0125), 0, 0).color('#7C3AED').shade(1.08, .75).gloss(.6))
        m.add(plate(star(5, .13, .5), .012).rot('y', 90).move(s * .378, .48, -.02).color(GOLD).gloss(.8).emit(.15).thin())
        m.add(tube([(s * .362, y, z) for z, y in side[[1, 2, 3, 4, 5, 6]]], .015, 6).color('#22D3EE').emit(1.1).noao())
    box = lambda w, h, d, x, y, z, c, r=.0: rbox(w, h, d, .012, 1).rot('x', r).move(x, y, z).color(c)
    m.add(box(.69, 1.60, .48, 0, .80, -.115, INDIGO).shade(1.1, .8).gloss(.4), box(.69, .62, .30, 0, .31, .195, INDIGO).gloss(.4))
    m.add(box(.69, .05, .26, 0, .70, .255, '#4C1D95', 40).gloss(.6))
    pan = lambda x, z: np.array([x, .735 - (z) * .84, .255 + z * .77], F)   # точка на наклонной панели
    m.add(cyl(.034, .02, .006, 14).rot('x', 40).move(*pan(-.18, .01)).color('#111827'), tube([pan(-.18, .01), pan(-.18, .01) + [0, .10, .055]], .012, 7).color('#CBD5E1').gloss(.9), ball(.034, 13, 10).move(*(pan(-.18, .01) + [0, .118, .066])).color(RED).gloss(.9))
    for k, c in enumerate((GREEN, GOLD, PINK, BLUE)):
        m.add(cyl(.027, .026, .008, 14).rot('x', 40).move(*pan(.04 + (k % 2) * .085 + (k // 2) * .03, -.03 + (k // 2) * .075)).color(c).gloss(.8).emit(.35))
    # Экран: чужие в три ряда и пушка.
    S = lambda q: q.rot('y', 180).rot('x', -13).move(0, 1.00, .175)
    m.add(S(quad(.60, .44)).color('#0B0720').gloss(.9).noao())
    bug = ('00100100', '00011000', '00111100', '01011010', '11111111', '10100101')
    s = .0125
    for r, (c, y) in enumerate((('#FF7AB6', .14), ('#73FF57', .035), ('#38BDF8', -.07))):
        for i in range(4):
            for j, row in enumerate(bug):
                k = 0
                while k < 8:
                    if row[k] == '0':
                        k += 1
                        continue
                    e = k
                    while e < 8 and row[e] == '1':
                        e += 1
                    m.add(S(quad((e - k) * s, s).move((k + e - 8) / 2 * s - .21 + i * .14, y - (j - 2.5) * s, -.006)).color(c).emit(1.35).noao())
                    k = e
    m.add(S(quad(.07, .018).move(.05, -.185, -.006)).color('#FFFFFF').emit(1.3).noao(), S(quad(.018, .018).move(.05, -.168, -.006)).color('#FFFFFF').emit(1.3).noao(), S(quad(.007, .05).move(.05, -.125, -.006)).color(GOLD).emit(1.6).noao())
    m.add(box(.70, .27, .10, 0, 1.46, .272, '#1E1338').gloss(.5), quad(.62, .20).rot('y', 180).move(0, 1.46, .324).color('#F472B6').emit(.75).noao())
    gs, w = text('NOVA', .135, .02, .003, 260)
    for g, _ in gs:
        m.add(turned(g).move(0, 1.46 - .0675, .334).color('#FFF7D6').emit(1.4).noao())
    m.add(rbox(.18, .15, .02, .006, 1).move(-.14, .36, .352).color('#111827'), rbox(.18, .15, .02, .006, 1).move(.14, .36, .352).color('#111827'))
    for x in (-.14, .14):
        m.add(rbox(.025, .055, .02, .004, 0).move(x, .37, .362).color(GOLD).emit(.8).noao())


def aquarium(m):
    """Аквариум: стекло прозрачное, поэтому рыбок видно с любой стороны."""
    W, D, Y, H = 1.30, .58, .52, .56
    m.add(rbox(W, .44, D, .03, 1, sub=.4).move(0, .22, 0).color('#5B3A8C').shade(1.08, .75).gloss(.5), rbox(W + .05, .06, D + .05, .02, 1).move(0, .47, 0).color(GOLD).gloss(.9))
    for s in (-1, 1):
        for sg in (0, 180):
            m.add(rbox(.56, .32, .02, .01, 1).move(s * .31, .22, D / 2 + .004).rot('y', sg).color('#6D45B0').gloss(.5), ball(.022, 9, 7).move(s * .07, .24, D / 2 + .022).rot('y', sg).color(GOLD).gloss(.9))
    m.add(rbox(W - .02, .07, D - .02, .02, 1, sub=.12).move(0, Y + .02, 0).color(lambda v, n: mix(hexc('#C9A86A'), hexc('#F6E3B0'), smooth(-.6, .7, noise(v, 9, 1)))))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.add(rbox(.030, H, .030, .008, 1).move(sx * W / 2, Y + H / 2, sz * D / 2).color('#E2E8F0').gloss(.9))
    for y in (Y, Y + H):
        for s in (-1, 1):
            m.add(rbox(W + .03, .035, .035, .01, 1).move(0, y, s * D / 2).color('#E2E8F0').gloss(.9), rbox(.035, .035, D, .01, 1).move(s * W / 2, y, 0).color('#E2E8F0').gloss(.9))
    # Вода и стекло — лёгкое свечение, а не плотный цвет.
    for sg in (0, 180):
        m.add(quad(W, H - .07).move(0, Y + H / 2 - .035, -D / 2).rot('y', sg).glow().emit(.16).color('#38BDF8'), quad(D, H - .07).move(0, Y + H / 2 - .035, -W / 2).rot('y', 90 + sg).glow().emit(.16).color('#38BDF8'))
    w = quad(W, D, 6).rot('x', 90).move(0, Y + H - .08, 0)
    w.v[:, 1] += .010 * np.sin(w.v[:, 0] * 14) * np.cos(w.v[:, 2] * 17)
    m.add(w.glow().emit(.26).color('#A5F3FC'))
    rnd = np.random.default_rng(4)
    for x, z, h, c in ((-.50, -.12, .36, '#22C55E'), (-.44, .10, .26, '#4ADE80'), (.50, .08, .34, '#22C55E'), (.40, -.16, .24, '#A3E635'), (.02, -.18, .20, '#4ADE80')):
        for k in range(3):
            t = np.linspace(0, 1, 7)
            q = np.stack([x + k * .025 + .022 * np.sin(t * 6 + k), Y + .04 + t * h * (1 - .18 * k), z + .02 * np.cos(t * 5 + k * 2)], 1)
            m.add(tube(q, [.012, .015, .016, .014, .012, .008, .002], 5).color(c).emit(.12))
    m.add(rock_small((.22, Y + .05, .05), .09, '#7C6BA8', 1), rock_small((.31, Y + .04, .11), .055, '#6D5C99', 2))
    m.add(cyl(.050, .15, .01, 12).move(-.16, Y + .12, -.03).color('#E9D5FF').gloss(.4), lathe([(.066, Y + .19), (0, Y + .29)], 12).move(-.16, 0, -.03).color(PINK).gloss(.5), cyl(.036, .10, .01, 12).move(-.08, Y + .09, .02).color('#DDD6FE').gloss(.4), lathe([(.050, Y + .135), (0, Y + .21)], 12).move(-.08, 0, .02).color('#A855F7').gloss(.5))
    for k, (y, c, d) in enumerate(((Y + .24, '#FF8A3D', '#FFFFFF'), (Y + .36, '#FFE14D', '#FF7AB6'), (Y + .16, '#E879F9', '#FFFFFF'))):
        b = f'fish{k}'
        m.bone(b, 'root', (0, y, .02 * (k - 1)))
        o = np.array([0, y, .02 * (k - 1)], F)
        s = (1.15, .95, 1.05)[k]
        P = [ball(1, 12, 9).scale(.026 * s, .046 * s, .062 * s).color(c), rbox(.054 * s, .10 * s, .014 * s, .004, 1).scale(1, .86, 1).move(0, 0, .012).color(d)]
        fin = np.array([(0, 0), (-.050, .044), (-.040, 0), (-.050, -.044)], F) * s
        for sg in (90, 270):
            P.append(prism(fin * [1 if sg == 270 else -1, 1], .006, .0).rot('y', sg).move(0, 0, -.050 * s).color(c))
        for q in (-1, 1):
            P.append(ball(.010 * s, 7, 5).move(q * .023 * s, .010, .040 * s).color('#FFFFFF').noao())
            P.append(ball(.006 * s, 6, 5).move(q * .031 * s, .010, .042 * s).color('#120A1E').noao())
        for q in P:
            m.add(q.move(*o).gloss(.7).emit(.12).bone(b))
    for k in range(9):
        m.add(ball(rnd.uniform(.007, .014), 7, 5).move(.42 + rnd.uniform(-.03, .03), Y + .08 + k * .045, .12 + rnd.uniform(-.02, .02)).color('#E0FBFF').halo(.8))


def rock_small(at, r, col, seed):
    b = ball(1, 9, 7)
    b.v *= (1 + .22 * noise(b.v, 2.6, seed))[:, None] * np.array([r, r * .75, r], F)
    b.n = b.v / np.maximum(np.linalg.norm(b.v, axis=1, keepdims=True), 1e-9)
    b.c = mix(hexc(col) * .75, np.clip(hexc(col) * 1.3, 0, 1), smooth(-r, r, b.v[:, 1]))
    return facet(b, .10, seed).gloss(.2).move(*at)


def jukebox(m):
    """Музыкальный автомат с неоновой аркой."""
    a = np.linspace(0, np.pi, 17)
    arch = lambda w, y0, y1: np.array([(w, y0)] + [(np.cos(t) * w, y1 + np.sin(t) * w) for t in a] + [(-w, y0)], F)
    for f in (0, 180):
        m.add(prism(arch(.40, 0, 1.06), .24, .035).move(0, 0, -.12).rot('y', f).color('#7A3E1D').shade(1.1, .8).gloss(.6))
        m.add(prism(arch(.335, .10, 1.06), .05, .02).move(0, 0, -.265).rot('y', f).color('#F6D9A8').gloss(.5))
    for r, c, z in ((.365, '#FF4267', .262), (.320, '#FFD447', .285), (.275, '#38BDF8', .300)):
        m.add(tube([(x, y, z) for x, y in arch(r, .22, 1.06)], .018, 8).color(c).emit(1.25).noao())
        m.add(tube([(x, y, -z) for x, y in arch(r, .22, 1.06)], .018, 8).color(c).emit(1.25).noao())
    for s in (-1, 1):
        m.add(rbox(.03, .74, .42, .012, 1).move(s * .405, .62, 0).color(GOLD).gloss(.9))
    for f in (0, 180):
        P = [cyl(.185, .03, .008, 26).rot('x', 90).move(0, 1.10, .285).color('#120A1E').gloss(.95), cyl(.062, .012, .004, 18).rot('x', 90).move(0, 1.10, .304).color(PINK).emit(.45), cyl(.012, .012, .003, 9).rot('x', 90).move(0, 1.10, .312).color('#FFFFFF')]
        for r in (.10, .135, .165):
            P.append(tube([(np.cos(t) * r, 1.10 + np.sin(t) * r, .301) for t in np.arange(26) * TAU / 26], .0025, 4, closed=True).color('#4B3A6E').noao())
        for k in range(6):   # решётка динамика
            P.append(rbox(.44 - .03 * abs(k - 2.5), .022, .03, .008, 1).move(0, .28 + k * .062, .285).color(GOLD).gloss(.9))
        P.append(rbox(.50, .10, .06, .02, 1).move(0, .755, .285).color('#E5E7EB').gloss(.9))
        for k in range(6):
            P.append(rbox(.055, .045, .03, .010, 1).move(-.185 + k * .074, .757, .312).color((RED, GOLD, GREEN, BLUE, V, PINK)[k]).emit(.55))
        P.append(plate(star(5, .055, .5), .02).move(0, .165, .29).color(GOLD).gloss(.9).emit(.2))
        for p in P:
            m.add(p.rot('y', f))
    m.add(rbox(.86, .08, .56, .025, 1).move(0, .04, 0).color('#4A2412').gloss(.5), ball(.06, 13, 10).move(0, 1.485, 0).color(GOLD).gloss(.95), cyl(.075, .05, .015, 14).move(0, 1.445, 0).color(GOLD).gloss(.9))


def neon_flamingo(m):
    """Неоновый фламинго: одна светящаяся линия."""
    m.add(cyl(.27, .06, .02, 24).move(0, .03, 0).color('#1E1338').gloss(.7), cyl(.23, .02, .008, 24).move(0, .066, 0).color('#4C1D95').gloss(.6))
    pink, hot = '#FF7AC8', '#FF3D9A'

    def neon(p, c, r=.017, e=1.55):
        p = np.asarray(p, F)
        m.add(tube(p, r, 7).color(c).emit(e).noao(), tube(p, r * 3.4, 7).color(c).halo(.20))
    neon([(-.02, .07, 0), (.01, .30, 0), (-.03, .52, 0), (.0, .72, 0)], hot, .014)
    neon([(.05, .72, 0), (.13, .52, 0), (.03, .44, 0), (.13, .46, 0)], hot, .014)
    t = np.linspace(0, 1, 18)
    body = bez((-.05, .72, 0), (.30, .62, 0), (.36, .98, 0), (.02, .98, 0), n=16)
    neon(np.vstack([body, bez((.02, .98, 0), (-.30, .96, 0), (-.30, .72, 0), (-.05, .72, 0), n=12)[1:]]), pink)
    neon(bez((-.17, .92, 0), (-.40, 1.10, 0), (-.02, 1.22, 0), (-.13, 1.42, 0), n=14), pink)
    neon(np.vstack([bez((-.13, 1.42, 0), (-.18, 1.56, 0), (-.34, 1.52, 0), (-.31, 1.42, 0), n=10), bez((-.31, 1.42, 0), (-.30, 1.36, 0), (-.36, 1.30, 0), n=5)[1:]]), pink)
    neon(bez((-.31, 1.44, 0), (-.40, 1.42, 0), (-.41, 1.33, 0), (-.36, 1.30, 0), n=6), '#FFF3B0', .012)
    m.add(ball(.017, 8, 6).move(-.225, 1.475, 0).color('#E0FBFF').emit(1.8).noao())
    for k in range(3):   # перья крыла
        neon(bez((-.02 + k * .06, .90 - k * .055, .012), (.12 + k * .04, .92 - k * .06, .012), (.20 + k * .025, .82 - k * .05, .012), n=7), '#A5F3FC' if k == 1 else hot, .011, 1.4)
    for x, y in ((-.02, .60), (.02, 1.0)):
        m.add(tube([(x, y, -.02), (x, y, -.05), (0, .06, -.05)], .008, 5).color('#94A3B8').gloss(.8))


def fountain(m):
    c, d = '#C9BEE6', '#8E7FBF'
    m.add(lathe([(.62, 0), (.66, .03), (.66, .10), (.60, .13), (.61, .26), (.67, .30), (.67, .35), (.58, .36), (.56, .30), (0, .30)], 26).color(c).shade(1.05, .78).gloss(.45))
    w = lathe([(.572, .325), (.30, .327), (0, .327)][::1], 26)
    m.add(w.color('#38BDF8').gloss(1).emit(.35).noao())
    m.add(lathe([(.17, .30), (.12, .36), (.075, .46), (.085, .60), (.13, .68), (.33, .76), (.36, .80), (.35, .83), (.30, .825), (.27, .79), (0, .785)], 22).color(c).shade(1.08, .8).gloss(.45))
    m.add(lathe([(.292, .808), (0, .812)], 22).color('#7DD3FC').gloss(1).emit(.45).noao())
    m.add(lathe([(.055, .78), (.045, .94), (.075, 1.0), (.155, 1.045), (.17, 1.075), (.13, 1.08), (0, 1.06)], 18).color(c).gloss(.45), lathe([(.125, 1.074), (0, 1.08)], 16).color('#BAE6FD').gloss(1).emit(.55).noao())
    for k in range(8):   # струи
        a = k * TAU / 8 + .2
        o = np.array([np.sin(a), 0, np.cos(a)], F)
        m.add(tube(bez(o * .33 + [0, .82, 0], o * .43 + [0, .80, 0], o * .46 + [0, .33, 0], n=7), [.010, .014, .015, .016, .017, .019, .021], 5).color('#D8F6FF').gloss(1).emit(.5).noao())
        if k % 2:
            m.add(tube(bez(o * .15 + [0, 1.075, 0], o * .23 + [0, 1.06, 0], o * .25 + [0, .815, 0], n=6), [.008, .010, .011, .012, .013, .014], 5).color('#D8F6FF').gloss(1).emit(.55).noao())
    rnd = np.random.default_rng(6)
    for k in range(18):   # монетки на счастье
        a, r = rnd.uniform(0, TAU), rnd.uniform(.20, .52)
        m.add(cyl(.026, .008, .003, 10).rot('x', rnd.uniform(-14, 14)).move(np.sin(a) * r, .332, np.cos(a) * r).color(GOLD).gloss(.95).emit(.25).noao())
    for k in range(6):
        a = k * TAU / 6
        m.add(plate(star(5, .055, .5), .02).move(0, .195, .612).rot('y', np.degrees(a)).color(GOLD).gloss(.9).emit(.12))


def byte_statue(m):
    """Золотая статуя Байта на постаменте."""
    import characters

    class Catch:
        def __init__(self, *_): self.parts = []
        def bone(self, *_): return self
        def socket(self, *_): return self
        def save(self, **_): return self
        def add(self, *p):
            self.parts += p
            return self
    keep, got = characters.Model, Catch()
    characters.Model = lambda *_: got
    try:
        characters.byte()
    finally:
        characters.Model = keep
    m.add(cyl(.42, .10, .03, 8).rot('y', 22.5).move(0, .05, 0).color('#4C3A86').gloss(.6), rbox(.58, .32, .58, .05, 2).move(0, .24, 0).color('#6D55B8').shade(1.05, .8).gloss(.6), cyl(.40, .07, .02, 8).rot('y', 22.5).move(0, .42, 0).color('#4C3A86').gloss(.6))
    for sg in (0, 180):
        for g, _ in text('BYTE', .105, .02, .003, 240)[0]:
            m.add(turned(g).move(0, .235 - .052, .297).rot('y', sg).color(GOLD).gloss(.9).emit(.12))
    for p in got.parts:
        if p.kind == 1:
            continue
        q = p.copy() if p.kind == 0 else p.copy()
        lit = float(p.e.max()) > .3
        q.kind = 0
        q.color('#73FF57' if lit and p.v.mean(0)[1] > .5 else GOLD).gloss(.95).emit(.9 if lit and p.v.mean(0)[1] > .5 else .06)
        if p.kind == 2:   # экран: тёмное золото и вырезанная улыбка
            q.color('#7A5200').emit(0)
        q.ao, q.b = True, 'root'
        m.add(q.scale(1.62).move(0, .355, 0))
    f = lambda p: smin(s_ell(p, (0, .335, 0), (.232, .205, .205)), s_ell(p, (0, .225, 0), (.165, .125, .155)), .09)
    for s in (-1, 1):
        q = np.array([s * .068, .365, .205], F) * 1.62 + [0, .355, 0]
        m.add(rbox(.075, .115, .03, .012, 1).move(*q).color('#FFF3B0').emit(.75).noao())
    smile_tube(m, np.array([0, .305, .222], F) * 1.62 + [0, .355, 0], .060, .055, .012, col='#FFF3B0')


def robot_dog(m):
    c, d, l = '#E2E8F0', '#8B5CF6', '#C4B5FD'
    m.bone('sway', 'root', (0, .50, .10)).bone('tail', 'root', (0, .42, -.24))
    m.add(rbox(.27, .25, .46, .10, 3).move(0, .36, -.02).color(c).shade(1.05, .8).gloss(.75), rbox(.285, .09, .30, .04, 2).move(0, .43, -.04).color(d).gloss(.7))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.add(cyl(.045, .20, .015, 12).move(sx * .10, .16, sz * .15 - .02).color('#94A3B8').gloss(.8), ball(.062, 13, 9).scale(1, .72, 1.25).move(sx * .10, .045, sz * .15 + .005).color(d).gloss(.7), ball(.052, 11, 8).move(sx * .105, .27, sz * .15 - .02).color(l).gloss(.7))
    m.add(cyl(.050, .12, .015, 12).rot('x', 28).move(0, .50, .16).color('#94A3B8').gloss(.8).bone('sway'))
    m.add(rbox(.31, .25, .27, .09, 3).move(0, .66, .20).color(c).shade(1.05, .85).gloss(.75).bone('sway'), rbox(.17, .11, .13, .045, 2).move(0, .60, .36).color(l).gloss(.7).bone('sway'), ball(.030, 11, 8).scale(1.2, .85, .8).move(0, .640, .420).color('#1A1030').gloss(.95).bone('sway'))
    m.add(rbox(.25, .12, .02, .045, 2).move(0, .705, .335).color('#120A1E').gloss(.95).bone('sway'))
    for s in (-1, 1):
        m.add(rbox(.045, .060, .012, .010, 1).move(s * .062, .705, .347).color(GREEN).emit(1.5).noao().bone('sway'))
        m.add(rbox(.055, .17, .09, .025, 2).rot('z', s * -16).move(s * .185, .70, .17).color(d).gloss(.7).bone('sway'))
    m.add(tube(bez((.012, .578, .425), (.012, .545, .432), (.018, .520, .412), n=5), [.018, .021, .022, .020, .010], 7).scale(1.5, 1, .6, at=(.012, .55, .42)).color('#FF6FA8').gloss(.6).bone('sway'))
    m.add(tube([(np.cos(a) * .078, .515 + .02 * np.sin(a), .165 + np.sin(a) * .070) for a in np.arange(16) * TAU / 16], .016, 7, closed=True).color(RED).gloss(.7).bone('sway'), plate(star(5, .034, .5), .016).move(0, .470, .258).color(GOLD).gloss(.9).emit(.2).bone('sway'))
    m.add(tube(bez((0, .43, -.24), (0, .50, -.33), (0, .62, -.32), n=6), [.024, .022, .020, .018, .016, .014], 7).color('#94A3B8').gloss(.8).bone('tail'), ball(.036, 11, 8).move(0, .635, -.32).color(GREEN).emit(1.2).noao().bone('tail'))
    m.add(tube([(0, .78, .20), (0, .88, .19)], .008, 5).color('#94A3B8').gloss(.8).bone('sway'), ball(.022, 9, 7).move(0, .895, .19).color(RED).emit(1.2).noao().bone('sway'))


def rocket(m):
    m.bone('hover', 'root', (0, .3, 0))
    m.add(cyl(.42, .10, .03, 24).move(0, .05, 0).color('#334155').gloss(.6), cyl(.34, .04, .012, 24).move(0, .115, 0).color('#475569').gloss(.6))
    for k in range(12):
        a = k * TAU / 12
        m.add(ball(.020, 8, 6).move(np.sin(a) * .375, .105, np.cos(a) * .375).color(GOLD if k % 2 else '#FF9F43').emit(1.3).noao())
    prof = np.array([(.10, .42), (.17, .50), (.215, .65), (.235, .78), (.245, .95), (.245, 1.08), (.232, 1.25), (.20, 1.42), (.155, 1.57), (.10, 1.70), (.05, 1.78), (0, 1.82)], F)
    at = lambda y: (float(np.interp(y, prof[:, 1], prof[:, 0])), y)
    for y0, y1, c in ((.42, .66, '#F8FAFC'), (.66, .77, V), (.77, 1.40, '#F8FAFC'), (1.40, 1.82, RED)):   # чёткие полосы
        band = [at(y0)] + [tuple(p) for p in prof if y0 + .01 < p[1] < y1 - .01] + [at(y1)]
        m.add(lathe(band, 22).color(c).gloss(.8).bone('hover'))
    m.add(tube([(np.cos(a) * .206, 1.40, np.sin(a) * .206) for a in np.arange(26) * TAU / 26], .013, 6, closed=True).color(GOLD).gloss(.95).bone('hover'))
    m.add(cyl(.115, .10, .02, 16, r2=.085).move(0, .40, 0).color('#475569').gloss(.8).bone('hover'), ball(.028, 9, 7).move(0, 1.84, 0).color(GOLD).gloss(.9).bone('hover'))
    fin = np.array([(0, 0), (.21, -.18), (.22, .06), (.06, .40), (0, .42)], F)
    for a in (45, 135, 225, 315):
        m.add(plate(fin, .035, .008).move(.175, .50, 0).rot('y', a).color(RED).gloss(.7).bone('hover'))
    for sg in (0, 180):
        m.add(cyl(.088, .03, .012, 20).rot('x', 90).move(0, 1.12, .238).rot('y', sg).color(GOLD).gloss(.9).bone('hover'), cyl(.066, .034, .008, 18).rot('x', 90).move(0, 1.12, .243).rot('y', sg).color('#67E8F9').emit(.45).gloss(1).bone('hover'))
        for s in (-1, 1):   # из иллюминатора кто-то смотрит
            m.add(ball(.013, 8, 6).scale(1, 1.4, .5).move(s * .024, 1.125, .264).rot('y', sg).color('#120A1E').noao().bone('hover'))
    for r, h, c in ((.075, .24, '#FF7A1F'), (.045, .18, '#FFE14D')):
        m.add(lathe([(0, .36 - h), (r, .36 - h * .35), (r * .85, .36)], 12).color(c).emit(1.5).noao().bone('hover'))
    m.add(ball(.24, 12, 9).move(0, .26, 0).color('#FF9F43').halo(.40).bone('hover'))


def crystals(m):
    m.bone('hover', 'root', (0, .9, 0)).bone('spin', 'hover', (0, .9, 0))
    m.add(lathe([(.36, 0), (.38, .04), (.34, .10), (.22, .14), (.20, .22), (.28, .28), (.30, .32), (.24, .34), (0, .30)], 8).color('#4C1D95').shade(1.15, .8).gloss(.7))
    m.add(tube([(np.cos(a) * .29, .325, np.sin(a) * .29) for a in np.arange(24) * TAU / 24], .014, 6, closed=True).color('#E879F9').emit(1.4).noao(), lathe([(.20, .345), (.02, .86)], 14).color('#C084FC').halo(.24))
    for k, (x, y, z, h, r, c) in enumerate(((0, .58, 0, .72, .125, '#A855F7'), (.21, .72, .04, .36, .070, '#38BDF8'), (-.20, .80, .06, .40, .075, '#F472B6'), (.06, .78, -.22, .34, .066, '#22D3EE'), (-.09, .62, -.19, .28, .056, '#E879F9'), (.07, .66, .21, .30, .060, '#818CF8'))):
        g = lathe([(0, 0), (r * .92, h * .30), (r, h * .62), (0, h)], 6)
        t = np.clip(g.v[:, 1:2] / h, 0, 1)
        g.c = mix(hexc(c) * .62, np.clip(hexc(c) * 1.25 + .10, 0, 1), t[:, 0] ** 1.3).astype(F)
        m.add(facet(g, .20, k).gloss(1).emit(.22).rot('y', k * 23).rot('z', -x * 40).rot('x', z * 40).move(x, y, z).bone('spin'))
    m.add(ball(.52, 14, 10).scale(1, 1.1, 1).move(0, .95, 0).color('#C084FC').halo(.16).bone('hover'))


def dragon_egg(m):
    m.bone('sway', 'root', (0, .20, 0))
    rnd = np.random.default_rng(8)
    for k in range(13):   # гнездо из золота и камней
        a = k * TAU / 13
        m.add(rock_small((np.sin(a) * .29, .075, np.cos(a) * .29), rnd.uniform(.085, .115), '#5B3A3A' if k % 3 else '#D9A520', k))
    m.add(cyl(.29, .08, .02, 18).move(0, .05, 0).color('#3A2226'))
    for k in range(14):
        a, r = rnd.uniform(0, TAU), rnd.uniform(.20, .27)
        m.add(cyl(.036, .012, .004, 11).rot('x', rnd.uniform(-40, 40)).rot('y', rnd.uniform(0, 360)).move(np.sin(a) * r, .14 + rnd.uniform(0, .03), np.cos(a) * r).color(GOLD).gloss(.95).emit(.10))
    prof = [(0, .10), (.12, .125), (.205, .22), (.245, .36), (.235, .50), (.19, .64), (.115, .75), (0, .80)]
    rr = lambda y: np.interp(y, [p[1] for p in prof], [p[0] for p in prof])
    m.add(lathe(prof, 24).color(grad((.1, '#7F1D1D'), (.45, '#DC2626'), (.8, '#FB923C'))).gloss(.6).bone('sway'))
    ys = (.20, .275, .35, .425, .50, .57, .635, .695, .745)
    for j, y in enumerate(ys):   # чешуя сверху вниз внахлёст
        r = float(rr(y))
        n = max(5, int(TAU * r / .118))
        t = float((rr(y + .02) - rr(y - .02)) / .04)
        for i in range(n):
            a = (i + .5 * (j % 2)) * TAU / n
            s = ball(1, 7, 5)
            s.f = s.f[s.v[s.f].mean(1)[:, 2] > -.25]
            s = s.scale(.060 * (1 - .035 * j), .054, .018).rot('x', np.degrees(np.arctan(t)) + 7).move(0, y, r + .002).rot('y', np.degrees(a))
            m.add(s.color(mix(hexc('#991B1B'), hexc('#FDBA74'), smooth(.12, .78, np.float32(y))) * rnd.uniform(.92, 1.08)).gloss(.75).bone('sway'))
    m.add(ball(1, 11, 8).scale(.075, .046, .075).move(0, .775, 0).color('#FDC07F').gloss(.75).bone('sway'))
    for a0, pts in ((14, [(-.4, .62), (-.05, .54), (-.25, .47), (.15, .40), (.0, .32)]), (194, [(.3, .58), (.0, .50), (.25, .42), (-.05, .34)])):   # светящаяся трещина
        q = [np.array([np.sin(np.radians(a0) + x) * (rr(y) + .017), y, np.cos(np.radians(a0) + x) * (rr(y) + .017)], F) for x, y in pts]
        m.add(tube(q, [.004] + [.011] * (len(q) - 2) + [.003], 5).color('#FFE14D').emit(1.9).noao().bone('sway'))
    m.add(ball(.40, 12, 9).move(0, .44, 0).color('#FF8A1F').halo(.13).bone('sway'))


def golden_cart(m):
    """Золотая тележка, полная подарков. Едет вдоль X."""
    c, d = GOLD, '#C98A12'
    P = lambda x, y, z: np.array([x, y, z], F)
    top, bot = [(-.42, .78, -.25), (.40, .70, -.21), (.40, .70, .21), (-.42, .78, .25)], [(-.30, .40, -.18), (.31, .40, -.15), (.31, .40, .15), (-.30, .40, .18)]
    for ring_ in (top, bot):
        m.add(tube(ring_, .017, 7, closed=True).color(c).gloss(.95).emit(.05))
    for i in range(4):
        a, b, e, f = P(*top[i]), P(*top[(i + 1) % 4]), P(*bot[i]), P(*bot[(i + 1) % 4])
        n = 7 if i % 2 == 0 else 4
        for k in range(n + 1):
            t = k / n
            m.add(tube([a + (b - a) * t, e + (f - e) * t], .0065, 5, caps=False).color(c).gloss(.95).emit(.05))
        for t in (.33, .66):
            m.add(tube([a + (e - a) * t, b + (f - b) * t], .0065, 5, caps=False).color(c).gloss(.95).emit(.05))
    m.add(rbox(.62, .02, .32, .006, 1).move(0, .40, 0).color(d).gloss(.8))
    for z in (-.19, .19):
        m.add(tube([(-.42, .78, z * 1.3), (-.52, .90, z * 1.2), (-.38, .16, z), (.32, .16, z * .85)], .016, 7).color(c).gloss(.95).emit(.05))
    m.add(tube([(-.52, .90, -.23), (-.52, .90, .23)], .024, 9).color('#7C3AED').gloss(.6))
    for x, z in ((-.34, .19), (-.34, -.19), (.30, .16), (.30, -.16)):
        m.add(cyl(.062, .035, .012, 16).rot('x', 90).move(x, .064, z).color('#3B2C5C').gloss(.6), cyl(.026, .040, .008, 11).rot('x', 90).move(x, .064, z).color(c).gloss(.95), tube([(x, .07, z), (x, .16, z)], .012, 6).color(c).gloss(.95))
    for x, y, z, w, h, col, rb in ((-.17, .55, .03, .24, .26, '#A855F7', GOLD), (.12, .53, -.05, .22, .22, '#38BDF8', '#FFFFFF'), (.02, .735, .03, .20, .16, '#FF4267', GOLD), (.26, .52, .07, .15, .18, '#73FF57', '#FF7AB6')):
        m.add(rbox(w, h, w, .015, 1).move(x, y, z).color(col).gloss(.55), rbox(w * .2, h + .006, w + .006, .003, 0).move(x, y, z).color(rb).gloss(.7), rbox(w + .006, h + .006, w * .2, .003, 0).move(x, y, z).color(rb).gloss(.7))
        for s in (-1, 1):
            m.add(tube([(x, y + h / 2, z), (x + s * .05, y + h / 2 + .055, z), (x + s * .07, y + h / 2 + .02, z), (x, y + h / 2, z)], .012, 6).color(rb).gloss(.7))
    for k in range(9):
        a = k * 2.4
        m.add(cyl(.036, .012, .004, 12).rot('x', 30 * np.sin(a)).rot('z', 30 * np.cos(a * 1.3)).move(-.02 + np.sin(a) * .22, .685 + .02 * np.cos(a * 2), np.cos(a) * .12).color(GOLD).gloss(.95).emit(.15))


def nova_star(m):
    """Звезда NOVA — главная награда: парит над постаментом, вокруг неё кружатся искры."""
    m.bone('hover', 'root', (0, 1.0, 0)).bone('spin', 'hover', (0, 1.0, 0))
    for k, (r, y, c) in enumerate(((.40, .05, '#2B1B52'), (.33, .14, '#4C1D95'), (.25, .22, '#6D28D9'))):
        m.add(cyl(r, .09, .025, 5).rot('y', 36).move(0, y, 0).color(c).gloss(.75), tube([(np.sin(a) * r * .97, y + .045, np.cos(a) * r * .97) for a in np.arange(5) * TAU / 5 + np.radians(36)], .009, 5, closed=True).color(GOLD).emit(.7).gloss(.9))
    m.add(lathe([(.17, .27), (.05, .80)], 14).color('#C084FC').halo(.34))
    pts = star(5, .40, .52)
    n = len(pts)
    v, f, col = [], [], []
    for z in (.13, -.13):   # объёмная гранёная звезда
        for i in range(n):
            a, b = np.append(pts[i], 0), np.append(pts[(i + 1) % n], 0)
            k = len(v)
            v += [(0, 0, z), a, b]
            f.append((k, k + 1, k + 2) if z > 0 else (k, k + 2, k + 1))
            t = .5 + .5 * np.sin(i * 2.1 + (0 if z > 0 else 1))
            col += [mix(hexc('#8B5CF6'), hexc('#E9D5FF'), t)] * 3
    s = fix_winding(Mesh(np.array(v, F), np.zeros((len(v), 3), F), np.array(f)))
    tri = s.v[s.f]
    nn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
    nn /= np.linalg.norm(nn, axis=1, keepdims=True)
    s.n[s.f.ravel()] = np.repeat(nn, 3, 0)
    s.c = np.array(col, F)
    m.add(s.gloss(1).emit(.34).move(0, 1.10, 0).noao().bone('spin'))
    m.add(ball(.60, 16, 11).move(0, 1.10, 0).color('#A855F7').halo(.26).bone('hover'))
    for tilt, c in ((24, GOLD), (-30, '#67E8F9')):
        m.add(ring((0, 1.10, 0), .50, .010, 34, 'y', (('z', tilt),)).color(c).emit(1.0).noao().bone('hover'))
    for k in range(6):
        a = k * TAU / 6
        m.add(plate(star(5, .046, .5), .022).move(0, .085 * np.sin(a * 2), .50).rot('y', np.degrees(a)).move(0, 1.10, 0).color(GOLD).emit(.8).noao().bone('spin'))


# ---------------------------------------------------------------- мусор

def litter_0(m):   # скомканная бумага и фантик
    for (x, z, r), c, s in (((-.05, .02, .125), '#F1F5F9', 1), ((.15, -.09, .075), '#FDE68A', 2)):
        b = ball(1, 11, 8)
        b.v *= r * (1 + .28 * noise(b.v, 4.2, s))[:, None]
        b.color(c)
        m.add(facet(b, .16, s).gloss(.1).move(x, r * .82, z))
    m.add(ball(1, 11, 8).scale(.060, .038, .040).move(.02, .040, .20).color(PINK).gloss(.8))
    for s in (-1, 1):
        m.add(facet(lathe([(.006, 0), (.050, .062), (.040, .068)], 9).rot('z', s * -90).move(.02 + s * .055, .040, .20).color('#FFD1E6'), .1, 3).gloss(.7))
        m.add(facet(lathe([(.040, .068), (.050, .062), (.006, 0)][::1], 9).rot('z', s * -90).move(.02 + s * .055, .040, .20).color('#FFB3D6'), .1, 4).gloss(.7))


def litter_1(m):   # лужица слизи
    f = lambda p: smin(smin(s_ell(p, (0, 0, 0), (.27, .045, .20)), s_ell(p, (.17, 0, .13), (.14, .040, .11)), .05), smin(s_ell(p, (-.20, 0, -.10), (.13, .038, .10)), s_ell(p, (-.05, .01, .02), (.12, .075, .10)), .05), .05)
    m.add(sdf(lambda p: np.maximum(f(p), -p[:, 1]), (-.40, -.03, -.30), (.40, .13, .32), .020, 520).color(lambda v, n: mix(hexc('#3FAF2C'), hexc('#B6FF7A'), smooth(-.2, .9, n[:, 1] - np.hypot(v[:, 0], v[:, 2]) * 1.2 + .3))).gloss(1).emit(.10))
    for x, y, z, r in ((.06, .055, .05, .036), (-.13, .040, .06, .024), (.20, .035, .15, .028), (-.22, .032, -.12, .022)):
        m.add(ball(r, 11, 8).move(x, y, z).color('#D9FF9E').gloss(1).emit(.22))


def litter_2(m):   # рыбий скелет и мятая банка
    c = '#F1F5F9'
    m.add(tube([(-.20, .030, .06), (-.04, .036, .02), (.14, .030, -.04)], .012, 6).color(c).gloss(.3))
    for k in range(5):
        t = k / 4
        o = np.array([-.14 + t * .20, .034, .045 - t * .055], F)
        h = .085 - .035 * abs(t - .35)
        for s in (-1, 1):
            m.add(tube([o, o + [-.02, .012, s * h]], [.009, .004], 5).color(c).gloss(.3))
    m.add(lathe([(0, -.072), (.050, -.030), (.052, .02), (.022, .058), (0, .062)], 11).scale(1, 1, .5).rot('x', 90).rot('y', 108).move(.19, .036, -.058).color(c).gloss(.3), ball(.013, 7, 5).move(.20, .066, -.058).color('#120A1E').noao())
    for s in (-1, 1):
        m.add(tube([(-.20, .030, .06), (-.27, .034, .06 + s * .06)], [.012, .020], 5).color(c).gloss(.3))
    b = lathe([(0, -.095), (.058, -.095), (.066, -.082), (.066, .082), (.058, .095), (0, .095)], 15)
    b.v[:, 0] *= 1 - .28 * np.exp(-((b.v[:, 1]) / .05) ** 2)
    m.add(b.rot('z', 90).rot('y', 34).move(-.02, .066, -.20).color('#38BDF8').shade(1.1, .75).gloss(.9))
    m.add(tube([(np.cos(a) * .067, .02, np.sin(a) * .067) for a in np.arange(14) * TAU / 14], .007, 5, closed=True).rot('z', 90).rot('y', 34).move(-.02, .066, -.20).color('#FFFFFF').gloss(.8))


def litter_3(m):   # банановая кожура и огрызок
    for k in range(4):
        a = np.radians(k * 90 + 30)
        o = np.array([np.sin(a), 0, np.cos(a)], F)
        q = bez((0, .17, 0), o * .07 + [0, .16, 0], o * .13 + [0, .03, 0], o * .23 + [0, .020, 0], n=8)
        w = np.array([.020, .030, .036, .038, .036, .030, .020, .004])
        m.add(tube(q, w, 7).color(lambda v, n: mix(hexc('#FFF3B8'), hexc('#FACC15'), smooth(-.2, .4, n[:, 1]))).gloss(.45))
    m.add(tube([(0, .165, 0), (.01, .215, .005)], [.020, .013], 7).color('#8A6A1F').gloss(.3))
    m.add(lathe([(0, -.075), (.048, -.066), (.052, -.052), (.024, -.022), (.022, .022), (.050, .052), (.046, .066), (0, .072)], 14).rot('z', 78).rot('y', -28).move(.22, .050, -.17).color(lambda v, n: mix(hexc('#FFF7DC'), hexc('#EF4444'), smooth(.034, .046, np.hypot(v[:, 1] - .05, (v[:, 0] - .22) * .47 + (v[:, 2] + .17) * -.88 * 0)))).gloss(.4))
    m.add(tube([(.292, .066, -.133), (.330, .085, -.112)], [.006, .004], 5).color('#6B4528'))


# ---------------------------------------------------------------- события

def bubble_big(m):
    m.add(ball(.42, 22, 15).color(lambda v, n: mix(hexc('#A5F3FC'), hexc('#F5D0FE'), smooth(-.4, .5, n[:, 1] + n[:, 0] * .5))).rim(.95))
    for x, y, z, r, k in ((-.16, .22, .28, .060, .62), (.18, -.22, .26, .030, .6), (-.24, .13, .27, .024, .6)):
        for s in (1, -1):
            o = ln_unit((x * s, y, z * s))
            m.add(ball(1, 10, 6).scale(r, r * k, .006).rot('x', -np.degrees(np.arcsin(o[1]))).rot('y', np.degrees(np.arctan2(o[0], o[2]))).move(*(o * .415)).color('#FFFFFF').glow().emit(.75))


def ln_unit(v):
    v = np.asarray(v, F)
    return v / np.linalg.norm(v)


def spiral(R, turns, w0, w1, col, z, phase=0., n=26, inner=.10, emit=1.3):
    """Рукав воронки: плоская лента от края к центру, лицом к +Z."""
    t = np.linspace(0, 1, n)
    a, r = phase + t * turns * TAU, R * (1 - t) ** .9 + inner * t
    w = w0 * (1 - t) + w1 * t
    p, q = np.stack([np.cos(a) * (r + w), np.sin(a) * (r + w)], 1), np.stack([np.cos(a) * np.maximum(r - w, .01), np.sin(a) * np.maximum(r - w, .01)], 1)
    v = np.zeros((2 * n, 3), F)
    v[:n, :2], v[n:, :2], v[:, 2] = p, q, z
    i = np.arange(n - 1)
    m = Mesh(v, np.tile([0, 0, 1], (2 * n, 1)), np.vstack([np.stack([i, i + n, i + 1], 1), np.stack([i + 1, i + n, i + n + 1], 1)]))
    return fix_winding(m).color(col).emit(emit).noao()


def portal(m):
    C = np.array([0, 1.16, 0], F)
    m.bone('spin', 'root', C).bone('spin2', 'root', C)
    a = np.arange(44) * TAU / 44
    m.add(tube([(np.cos(t) * .98, 1.16 + np.sin(t) * 1.06, 0) for t in a], .100, 10, closed=True).color('#4C1D95').shade(1.2, .75).gloss(.8))
    for k in range(14):   # камни и руны на раме
        t = k * TAU / 14
        q = np.array([np.cos(t) * .98, 1.16 + np.sin(t) * 1.06, 0], F)
        m.add(rbox(.17, .15, .25, .04, 1).rot('z', np.degrees(t)).move(*q).color('#6D28D9' if k % 2 else '#5B21B6').gloss(.7), rbox(.030, .075, .27, .006, 1).rot('z', np.degrees(t) + 90 * (k % 2)).move(*q).color('#67E8F9' if k % 2 else '#F0ABFC').emit(1.6).noao())
    m.add(rbox(1.5, .14, .62, .05, 2).move(0, .07, 0).color('#4C1D95').gloss(.7), rbox(1.1, .10, .44, .03, 2).move(0, .17, 0).color('#6D28D9').gloss(.7))
    disk = ball(1, 30, 6).scale(.93, 1.01, .012).move(*C)
    m.add(disk.color(lambda v, n: mix(hexc('#F5E9FF'), mix(hexc('#A21CAF'), hexc('#1E0A4A'), smooth(.35, .95, np.hypot(v[:, 0], v[:, 1] - C[1]))), smooth(.02, .32, np.hypot(v[:, 0], v[:, 1] - C[1])))).emit(.85).noao())
    for k in range(3):
        for sg, z in ((1, .020), (-1, -.020)):
            m.add(spiral(.88, .95, .085, .012, ('#E879F9', '#A78BFA', '#F472B6')[k], z, k * TAU / 3).move(*C).bone('spin'), spiral(.80, -.75, .034, .006, '#A5F3FC', z * 1.5, k * TAU / 3 + .6, emit=1.7).move(*C).bone('spin2'))
    m.add(ball(1.0, 18, 12).scale(1.15, 1.22, .42).move(*C).color('#C084FC').halo(.42))


def saucer(m):
    m.bone('spin', 'root', (0, 0, 0)).bone('beam', 'root', (0, -.26, 0))
    m.add(lathe([(0, -.26), (.42, -.25), (.62, -.20), (1.18, -.06), (1.42, .03), (1.44, .07), (1.36, .11), (.95, .21), (.62, .28), (0, .30)], 34).color(lambda v, n: mix(hexc('#8A94BD'), hexc('#EEF2FF'), smooth(-.25, .25, v[:, 1]))).gloss(.85))
    m.add(tube([(np.cos(a) * 1.43, .05, np.sin(a) * 1.43) for a in np.arange(40) * TAU / 40], .045, 8, closed=True).color(V).gloss(.8), lathe([(.64, .26), (.66, .31), (.58, .35)], 26).color(V).gloss(.8))
    for k in range(14):
        a = k * TAU / 14
        m.add(ball(.062, 10, 7).move(np.cos(a) * 1.15, .155, np.sin(a) * 1.15).color((GREEN, '#FFD447', '#FF7AB6', '#38BDF8')[k % 4]).emit(1.6).noao().bone('spin'), ball(.055, 9, 6).move(np.cos(a) * 1.02, -.115, np.sin(a) * 1.02).color((GOLD, '#67E8F9')[k % 2]).emit(1.5).noao().bone('spin'))
    # Пилот под куполом.
    m.add(ball(.24, 16, 11).scale(1, 1.12, .96).move(0, .52, 0).color('#86EFAC').shade(1.05, .85).gloss(.6), cyl(.18, .12, .03, 14).move(0, .32, 0).color('#6D28D9').gloss(.6))
    for r in (0, 180):
        for s in (-1, 1):
            m.add(ball(1, 12, 9).scale(.062, .092, .04).rot('z', s * 18).move(s * .095, .55, .205).rot('y', r).color('#120A1E').gloss(1).noao(), ball(.015, 6, 5).move(s * .080, .59, .245).rot('y', r).color('#FFFFFF').emit(.6).noao())
        m.add(tube(bez((-.045, .435, .222), (0, .410, .236), (.045, .435, .222), n=6), .009, 5).rot('y', r).color('#14532D').noao())
    for s in (-1, 1):
        m.add(tube([(s * .08, .76, 0), (s * .14, .90, 0)], .012, 5).color('#4ADE80'), ball(.035, 9, 7).move(s * .145, .92, 0).color(GOLD).emit(1.2).noao())
    d = ball(.60, 26, 12)
    d.f = d.f[d.v[d.f].mean(1)[:, 1] > -.02]
    m.add(d.scale(1, 1.18, 1).move(0, .30, 0).color('#BAE6FD').halo(.50))
    m.add(lathe([(.86, -2.08), (.30, -.26)], 22).color('#A7F3D0').halo(.42).bone('beam'), lathe([(.50, -2.06), (.20, -.26)], 18).color('#ECFDF5').halo(.34).bone('beam'), cyl(.30, .05, .02, 20).move(0, -.27, 0).color('#A7F3D0').emit(1.7).noao())
    m.add(cyl(.86, .012, .004, 26).move(0, -2.075, 0).color('#A7F3D0').glow().emit(.22).bone('beam'))


def black_hole(m):
    m.bone('spin', 'root', (0, 0, 0))
    m.add(ball(.40, 26, 17).color('#05020D').gloss(0).noao())
    n, k = 60, 7
    r = np.linspace(.50, 1.18, k)
    a = np.arange(n) * TAU / n
    A, R = np.meshgrid(a, r)
    for up in (1, -1):   # вихрь раскалённого газа
        v = np.stack([np.cos(A) * R, up * .012 + 0 * A, np.sin(A) * R], 2).reshape(-1, 3).astype(F)
        i, j = np.meshgrid(np.arange(k - 1), np.arange(n), indexing='ij')
        q, w = (i * n + j).ravel(), (i * n + (j + 1) % n).ravel()
        f = np.vstack([np.stack([q, q + n, w], 1), np.stack([w, q + n, w + n], 1)])
        d = Mesh(v, np.tile([0, up, 0], (len(v), 1)), f if up > 0 else f[:, ::-1])
        x = (np.hypot(v[:, 0], v[:, 2]) - .5) / .68
        t = np.arctan2(v[:, 2], v[:, 0])
        s = .5 + .5 * np.sin(t * 3 + x * 7) * .7 + .15 * np.sin(t * 7 - x * 5)
        d.c = mix(mix(hexc('#FFF3C4'), hexc('#F472B6'), smooth(.0, .45, x)), hexc('#6D28D9'), smooth(.35, 1., x)).astype(F)
        d.glow()
        d.e = (np.clip(1.25 - x * 1.15, 0, 1) * np.clip(s, .15, 1)).astype(F)
        m.add(fix_winding(d).bone('spin'))
    m.add(tube([(np.cos(t) * .455, 0, np.sin(t) * .455) for t in a[::2]], .022, 7, closed=True).color('#FFF7DC').emit(2.4).noao().bone('spin'))
    m.add(ball(.415, 26, 17).color('#E9D5FF').rim(1.0))
def dragon_flying(m):
    """Дракон для полёта: вытянут вдоль +Z, крылья машут."""
    c, d, b = '#EF4444', '#991B1B', '#FDE68A'
    m.bone('wingR', 'root', (.22, .30, .30)).bone('wingL', 'root', (-.22, .30, .30)).bone('tailA', 'root', (0, .10, -.7))
    f = lambda p: smin(smin(s_ell(p, (0, .05, 0), (.40, .38, .78)), s_cap(p, (0, .20, .55), (0, .55, 1.05), .23, .17), .16),
                       smin(s_cap(p, (0, .05, -.55), (.10, .12, -1.45), .24, .11), s_cap(p, (.10, .12, -1.45), (-.05, .30, -2.15), .11, .03), .08), .12)
    m.add(blob_box(f, (-.6, -.5, -2.3), (.6, .9, 1.35), .055, 1500).color(lambda v, n: mix(mix(hexc(d), hexc(c), smooth(-.3, .5, n[:, 1])), hexc(b), smooth(.35, .75, -n[:, 1]))).gloss(.55))
    h = lambda p: smin(smin(s_ell(p, (0, .64, 1.22), (.23, .20, .27)), s_ell(p, (0, .56, 1.50), (.15, .11, .22)), .08), s_ell(p, (0, .70, 1.12), (.25, .17, .20)), .06)
    m.add(blob_box(h, (-.4, .3, .8), (.4, 1.0, 1.85), .038, 800).color(lambda v, n: mix(mix(hexc(d), hexc(c), smooth(-.4, .4, n[:, 1])), hexc(b), smooth(.45, .8, -n[:, 1]))).gloss(.55))
    for s in (-1, 1):
        m.add(ball(1, 12, 9).scale(.045, .062, .055).move(s * .175, .73, 1.33).color('#FFE85A').emit(.9).noao(), ball(1, 9, 7).scale(.022, .050, .028).move(s * .205, .735, 1.365).color('#120A1E').noao())
        m.add(tube(bez((s * .13, .80, 1.10), (s * .22, 1.02, .92), (s * .20, 1.12, .68), n=7), [.055, .052, .046, .038, .028, .016, .003], 8).color('#FFF1D0').gloss(.6))
        m.add(ball(.028, 8, 6).move(s * .060, .615, 1.690).color('#120A1E').noao())
        for z, y in ((.30, -.24), (-.38, -.22)):   # поджатые лапы
            m.add(tube(bez((s * .24, y + .10, z), (s * .34, y - .10, z + .05), (s * .28, y - .20, z - .14), n=5), [.11, .10, .085, .07, .06], 8).color(c).gloss(.5))
            for k in (-1, 0, 1):
                m.add(tube([(s * .28 + k * .045, y - .20, z - .14), (s * .28 + k * .06, y - .27, z - .06)], [.026, .004], 5).color('#FFF1D0').gloss(.6))
        # Крыло: пальцы и перепонка.
        w = 'wing' + ('R' if s > 0 else 'L')
        o = np.array([s * .22, .30, .30], F)
        el, tip = o + [s * .85, .28, .18], [o + [s * 2.05, .10, .10], o + [s * 1.75, -.02, -.65], o + [s * 1.15, -.04, -.95], o + [s * .45, -.02, -.85]]
        m.add(tube([o, el], [.085, .055], 8).color(d).gloss(.5).bone(w), ball(.062, 10, 8).move(*el).color(d).gloss(.5).bone(w), tube([el, el + [s * .02, .14, .10]], [.03, .004], 6).color('#FFF1D0').bone(w))
        for t in tip:
            m.add(tube([el, (el + t) / 2 + [0, .06, 0], t], [.042, .032, .008], 7).color(d).gloss(.5).bone(w))
        fan = [o + [0, 0, .02]] + [None] * 0
        rim = [tip[0]]
        for i in range(3):
            rim += [(tip[i] + tip[i + 1]) / 2 + (el - (tip[i] + tip[i + 1]) / 2) * .22, tip[i + 1]]
        rim += [o + [s * .02, -.02, -.60], o]
        vv = np.array([el] + rim, F)
        ff = np.array([(0, i, i + 1) for i in range(1, len(vv) - 1)])
        for up in (1, -1):
            q = Mesh(vv + [0, up * .006, 0], np.tile([0, up, 0], (len(vv), 1)), ff)
            fix_winding(q)
            q.c = mix(hexc('#FCA5A5'), hexc('#DC2626'), smooth(.2, 1.4, np.linalg.norm(vv - el, axis=1))).astype(F)
            m.add(q.gloss(.3).emit(.06).bone(w))
    for k in range(11):   # гребень
        z = .95 - k * .26
        y = np.interp(z, [-2.1, -1.45, -.6, 0, .55, 1.05], [.33, .22, .30, .43, .42, .72])
        x = np.interp(z, [-2.1, -1.45, -.6], [-.04, .10, 0])
        s = .15 - .008 * k
        m.add(plate(np.array([(-s * .55, 0), (s * .55, 0), (-s * .3, s * 1.15)], F), .035, .006).rot('y', -90).move(x, y - .02, z).color('#F59E0B').gloss(.5))
    m.add(plate(np.array([(0, .30), (.20, 0), (0, -.14), (-.20, 0)], F), .05, .01).rot('x', -90).move(-.05, .31, -2.22).color('#F59E0B').gloss(.5))
    m.socket('mouth', 'root', (0, .52, 1.74))


def blob_box(f, lo, hi, step, tris):
    return sdf(f, lo, hi, step, tris)


def giant_hand(m):
    """Огромная рука: пальцы сверху, большой палец снизу — как клешня. Запястье сзади и выше ладони."""
    c = lambda v, n: mix(hexc('#6D45D8'), hexc('#A583F8'), smooth(-.6, .7, n[:, 1]))
    f = lambda p: smin(s_ell(p, (0, .30, -.26), (.40, .20, .32)), s_cap(p, (0, .40, -.36), (0, .58, -.62), .23, .26), .14)
    m.add(sdf(f, (-.55, -.05, -1.0), (.55, .98, .22), .042, 900).color(c).gloss(.45))
    for i in range(4):
        x, L = -.285 + i * .19, (.40, .47, .46, .38)[i]
        q = np.array([x, .36, -.02], F)
        m.bone(f'f{i}', 'root', q)
        p = bez(q, q + [0, .10, L * .5], q + [0, -.02, L * 1.0], q + [0, -.22, L * 1.12], n=9)
        m.add(tube(p, [.108, .112, .106, .100, .098, .094, .088, .078, .050], 10).color(c).gloss(.45).bone(f'f{i}'))
        m.add(ball(1, 11, 8).scale(.060, .030, .075).rot('x', 52).move(*(p[6] + [0, .070, .045])).color('#38BDF8').gloss(.9).bone(f'f{i}'))
        for k in (3,):
            m.add(ball(1, 10, 7).scale(.075, .035, .07).move(*(p[k] + [0, .085, 0])).color(c).gloss(.45).bone(f'f{i}'))
    q = np.array([-.06, .16, -.22], F)
    m.bone('f4', 'root', q)
    p = bez(q, q + [.04, -.20, .16], q + [.06, -.24, .42], q + [.06, -.10, .56], n=9)
    m.add(tube(p, [.120, .125, .122, .118, .112, .106, .098, .084, .052], 10).color(c).gloss(.45).bone('f4'))
    m.add(ball(1, 11, 8).scale(.066, .030, .078).rot('x', -48).move(*(p[7] + [0, -.075, .03])).color('#38BDF8').gloss(.9).bone('f4'))


def giant_arm(m):
    c = lambda v, n: mix(hexc('#6D45D8'), hexc('#A583F8'), smooth(-.6, .7, n[:, 1]))
    z = np.linspace(0, 1, 9)
    m.add(tube(np.stack([z * 0, z * 0, z], 1), [.34, .37, .38, .37, .35, .33, .31, .29, .27], 14).color(c).gloss(.45))


# ---------------------------------------------------------------- VIP-зона во дворе

def crown_shape(m, at, r, bone='root'):
    """Золотая корона с камнями."""
    at = np.asarray(at, F)
    o = lambda q: q.move(*at).bone(bone)
    m.add(o(lathe([(r * .92, 0), (r, .02 * r), (r, .30 * r), (r * .94, .32 * r), (r * .90, .30 * r), (r * .90, 0)], 26).color(GOLD).gloss(.95).emit(.10)))
    for k in range(8):
        a = TAU * k / 8
        s = np.array([np.sin(a), 0, np.cos(a)], F)
        m.add(o(tube([s * r * .95 + [0, .24 * r, 0], s * r * 1.06 + [0, .78 * r, 0]], [r * .20, r * .03], 7).color(GOLD).gloss(.95).emit(.10)),
              o(ball(r * .10, 10, 7).move(*(s * r * 1.07 + [0, .84 * r, 0])).color('#FFF7D6').gloss(.95).emit(.35)),
              o(ball(r * .085, 9, 7).move(*(s * r * 1.0 + [0, .16 * r, 0])).color((RED, V2)[k % 2]).gloss(.95).emit(.5)))


def vip_lounge(m):
    """Площадка на улице: ковёр, диваны, столик, канаты и большие буквы. Открыта к дороге, то есть к -Z и -X."""
    velvet, dark, rope = '#7C3AED', '#5B21B6', '#E11D6A'
    m.bone('crown', 'root', (.10, 1.98, 1.18))
    # Ковёр: золотой кант, фиолетовое поле и звезда посередине.
    m.add(rbox(3.50, .050, 2.70, .020, 1, sub=.5).move(0, .012, 0).color(GOLD).gloss(.85))
    m.add(rbox(3.34, .020, 2.54, .008, 1, sub=.42).move(0, .038, 0).color(lambda v, n: mix(hexc('#4C1D95'), hexc('#6D28D9'), smooth(1.9, .2, np.hypot(v[:, 0], v[:, 2])))).gloss(.12))
    m.add(rbox(3.10, .006, .030, .002, 0).move(0, .050, -1.12).color(GOLD).gloss(.8), rbox(3.10, .006, .030, .002, 0).move(0, .050, 1.12).color(GOLD).gloss(.8),
          rbox(.030, .006, 2.24, .002, 0).move(-1.54, .050, 0).color(GOLD).gloss(.8), rbox(.030, .006, 2.24, .002, 0).move(1.54, .050, 0).color(GOLD).gloss(.8))

    def sofa(w):
        """Диван шириной w лицом к -Z."""
        q = [rbox(w, .22, .62, .06, 1, sub=.6).move(0, .24, 0).color(dark).gloss(.35), rbox(w, .52, .20, .09, 2, sub=.6).move(0, .56, .24).color(velvet).shade(1.1, .8).gloss(.35)]
        n = max(2, int(round(w / .62)))
        for k in range(n):
            x = (k + .5) * (w - .30) / n - (w - .30) / 2
            q += [rbox((w - .30) / n - .02, .15, .46, .060, 2).move(x, .405, -.055).color(velvet).shade(1.12, .85).gloss(.35), ball(1, 9, 7).scale(.024, .024, .012).move(x, .62, .138).color(GOLD).gloss(.95)]
        for s in (-1, 1):
            q += [rbox(.17, .42, .60, .075, 2).move(s * (w / 2 - .07), .40, -.01).color('#8B5CF6').shade(1.08, .8).gloss(.35), cyl(.055, .02, .008, 16).rot('x', 90).move(s * (w / 2 - .07), .53, -.318).color(GOLD).gloss(.95)]
            for z in (-.22, .22):
                q.append(cyl(.026, .14, .008, 10, r2=.036).move(s * (w / 2 - .12), .09, z).color(GOLD).gloss(.95))
        q.append(rbox(w - .1, .028, .205, .012, 1).move(0, .822, .24).color(GOLD).gloss(.95))
        return q
    for q in sofa(2.10):
        m.add(q.move(-.20, .03, .78))
    for q in sofa(1.50):
        m.add(q.rot('y', 90).move(1.28, .03, -.20))
    for x, z, c, a in ((-.95, .70, GOLD, 18), (.42, .70, PINK, -14)):   # подушки
        m.add(rbox(.30, .30, .12, .060, 2).rot('x', 16).rot('y', a).move(x, .66, z).color(c).gloss(.35))
    # Столик с кристаллом на подушечке и пончиками.
    m.add(cyl(.20, .03, .012, 22).move(.18, .065, -.22).color(GOLD).gloss(.95), cyl(.035, .36, .01, 12).move(.18, .24, -.22).color(GOLD).gloss(.95),
          cyl(.37, .045, .018, 30).move(.18, .440, -.22).color(GOLD).gloss(.95), cyl(.335, .02, .006, 30).move(.18, .458, -.22).color('#2B1B52').gloss(.95))
    m.add(rbox(.17, .05, .17, .025, 2).rot('y', 45).move(.18, .490, -.22).color(RED).gloss(.3))
    gem = join(lathe([(0, 0), (.070, .085), (.050, .125), (0, .130)], 7), lathe([(.071, .083), (.071, .087)], 7))
    m.add(facet(gem).move(.18, .515, -.22).color(V2).gloss(.95).emit(.9), ball(.17, 12, 9).move(.18, .59, -.22).color(V2).halo(.45))
    for k, (a, c) in enumerate(((200, PINK), (20, '#7DD3FC'), (290, GREEN))):
        x, z = .18 + .225 * np.cos(np.radians(a)), -.22 + .225 * np.sin(np.radians(a))
        m.add(tube([(x + .034 * np.cos(t), .486, z + .034 * np.sin(t)) for t in np.linspace(0, TAU, 13)[:-1]], .022, 7, closed=True).color(c).gloss(.6))
    # Буквы VIP на золотых стойках за диваном, сверху парит корона.
    for x in (-.86, 1.06):
        m.add(cyl(.032, 1.70, .010, 12).move(x, .88, 1.18).color(GOLD).gloss(.95), ball(.055, 12, 9).move(x, 1.75, 1.18).color(GOLD).gloss(.95))
    m.add(rbox(1.98, .76, .070, .050, 2, sub=.6).move(.10, 1.34, 1.18).color('#2B1B52').gloss(.7), rbox(2.06, .84, .040, .055, 1).move(.10, 1.34, 1.20).color(GOLD).gloss(.95))
    for q, _ in text('VIP', .50, .070, .014, 260, .07)[0]:
        m.add(q.move(.10, 1.335, 1.12).color(GOLD).gloss(.9).emit(.55))
    m.add(ball(1, 16, 11).scale(.95, .42, .12).move(.10, 1.34, 1.10).color(GOLD).halo(.34))
    crown_shape(m, (.10, 1.86, 1.18), .155, 'crown')
    m.add(ball(.32, 14, 10).move(.10, 1.95, 1.18).color(GOLD).halo(.40).bone('crown'))
    for k in range(9):   # лампочки по краю таблички
        x = -.80 + k * .225
        for y in (.975, 1.705):
            m.add(ball(.021, 8, 6).move(x, y, 1.172).color('#FFF7D6').emit(1.3).noao().thin())
    # Столбики с бархатными канатами: вход оставлен со стороны дорожки.
    P = [(-1.58, 1.14), (-1.58, .16), (-1.58, -1.14), (-.62, -1.14), (.46, -1.14), (1.58, -1.14)]
    for x, z in P:
        m.add(cyl(.105, .030, .012, 20).move(x, .062, z).color(GOLD).gloss(.95), cyl(.024, .74, .008, 12).move(x, .44, z).color(GOLD).gloss(.95),
              ball(.048, 12, 9).move(x, .83, z).color(GOLD).gloss(.95).emit(.08), cyl(.040, .028, .008, 14).move(x, .745, z).color(GOLD).gloss(.95))
    for a, b in ((0, 1), (1, 2), (2, 3), (4, 5)):
        (x0, z0), (x1, z1) = P[a], P[b]
        m.add(tube([(x0 + (x1 - x0) * t, .745 - .21 * 4 * t * (1 - t), z0 + (z1 - z0) * t) for t in np.linspace(0, 1, 9)], .027, 6).color(rope).gloss(.35))
    # Два светильника-шара по углам.
    for x, z in ((1.56, 1.14),):
        m.add(cyl(.10, .03, .012, 18).move(x, .062, z).color(GOLD).gloss(.95), cyl(.020, 1.20, .006, 10).move(x, .66, z).color(GOLD).gloss(.95), ball(.125, 18, 13).move(x, 1.36, z).color('#FFF1C2').emit(1.25).noao(), ball(.36, 14, 10).move(x, 1.36, z).color(GOLD).halo(.5))


ALL = {}


def _add(name, fn, shadow=(), **kw):
    def run():
        m = Model(name)
        fn(m)
        if shadow:
            m.shadow(.45, 40, yaws=shadow)
        m.save(**kw)
    ALL[name] = run


for _f in (plant, bench_soft, gumball, balloons, arcade, aquarium, jukebox, neon_flamingo, fountain, byte_statue, robot_dog, rocket, crystals, dragon_egg, golden_cart, nova_star):
    _add('decor_' + _f.__name__, _f, YAWS, ao=.34, ground=True)
_add('vip_lounge', vip_lounge, (0,), ao=.34, ground=True)
for _f in (litter_0, litter_1, litter_2, litter_3):
    _add(_f.__name__, _f, ao=.10, ground=True, strength=.8)
for _f, _kw in ((bubble_big, {}), (portal, dict(ao=.3, ground=True)), (saucer, dict(ao=.4)), (black_hole, {}), (dragon_flying, dict(ao=.4)), (giant_hand, dict(ao=.25)), (giant_arm, dict(ao=.2))):
    _add(_f.__name__, _f, **_kw)


def build(name):
    ALL[name]()


if __name__ == '__main__':
    from mm.bake import run_all
    run_all(ALL, build, sys.argv[1:])
