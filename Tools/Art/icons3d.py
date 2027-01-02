"""Объёмные модели, которые нужны только для иконок интерфейса (в игру не попадают)."""
from mm.geo import *
from mm.bake import Model

V, V2, GREEN, GOLD, BLUE, TEAL, RED, WHITE = '#8B5CF6', '#A855F7', '#73FF57', '#FFD447', '#38BDF8', '#25D9DE', '#FF4267', '#F8FAFC'


def slab(m, pts, t, r, c, top=1.15, bottom=.78, gloss=.8, emit=.12, z=0., step=.028, tris=1600):
    p = np.asarray(pts, F)
    lo, hi = p.min(0) - .12, p.max(0) + .12
    m.add(sdf(lambda q: extr(s_poly(q[:, :2], p) - r * .5, q[:, 2] - z, t, r), (*lo, z - t), (*hi, z + t), step, tris).color(c).shade(top, bottom).gloss(gloss).emit(emit))


def star3(m):
    slab(m, star(5, .46, .56), .30, .10, GOLD)


def heart(m):
    a = np.linspace(0, 2 * np.pi, 41)[:-1]
    slab(m, np.stack([.44 * np.sin(a) ** 3, .40 * (.8125 * np.cos(a) - .3125 * np.cos(2 * a) - .125 * np.cos(3 * a) - .0625 * np.cos(4 * a))], 1), .32, .12, '#FF4F86')


BOLT = [(.10, .50), (-.30, -.06), (-.05, -.06), (-.14, -.50), (.30, .10), (.05, .10), (.20, .50)]


def bolt(m):
    slab(m, BOLT, .22, .06, GOLD, emit=.25)


def flame(m):
    f = lambda q: smin(smin(s_ell(q, (0, -.12, 0), (.33, .34, .20)), s_cap(q, (.05, .05, 0), (.02, .50, 0), .20, .03), .10), s_cap(q, (-.17, .05, 0), (-.25, .28, 0), .12, .02), .06)
    m.add(sdf(f, (-.45, -.55, -.3), (.45, .62, .3), .026, 1600).color(lambda v, n: mix(hexc('#FFB52E'), hexc('#FF4A2E'), smooth(-.25, .42, v[:, 1]))).gloss(.7).emit(.25))
    g = lambda q: smin(s_ell(q, (.01, -.22, -.12), (.19, .20, .13)), s_cap(q, (.03, -.12, -.12), (.03, .12, -.12), .11, .015), .06)
    m.add(sdf(g, (-.3, -.5, -.35), (.3, .25, .1), .022, 800).color(lambda v, n: mix(hexc('#FFF6B0'), hexc('#FFD447'), smooth(-.3, .1, v[:, 1]))).gloss(.6).emit(.55).noao())


def arrow(m):
    slab(m, [(0, .50), (-.44, .04), (-.19, .04), (-.19, -.46), (.19, -.46), (.19, .04), (.44, .04)], .28, .07, GREEN)


def hammer(m):
    m.add(cyl(.062, .86, .03, 20).move(0, -.10, 0).color('#C98A4B').shade(1.1, .8).gloss(.4), cyl(.078, .24, .03, 20).move(0, -.44, 0).color(V).gloss(.5))
    m.add(rbox(.30, .25, .26, .05, 3).move(-.12, .38, 0).color('#C9BEE6').shade(1.1, .8).gloss(.9), rbox(.10, .30, .31, .04, 3).move(-.30, .38, 0).color('#E9E1FC').shade(1.1, .8).gloss(.9))
    m.add(sdf(lambda q: extr(s_poly(q[:, :2], [(.02, .27), (.02, .50), (.22, .47), (.40, .30), (.36, .27), (.20, .32)]) - .015, q[:, 2], .20, .04), (-.05, .18, -.2), (.48, .58, .2), .02, 700).color('#C9BEE6').shade(1.1, .8).gloss(.9))
    for p in m.parts:
        p.rot('z', -32)


def gift(m):
    m.add(rbox(.72, .50, .60, .05, 3).move(0, -.16, 0).color(V).shade(1.1, .8).gloss(.6), rbox(.80, .16, .68, .045, 3).move(0, .15, 0).color('#A47BFF').shade(1.08, .85).gloss(.6))
    m.add(rbox(.15, .66, .62, .02, 2).move(0, -.09, 0).scale(1, 1.0, 1.02).color(GOLD).gloss(.8).emit(.1), rbox(.74, .505, .13, .02, 2).move(0, -.16, 0).color(GOLD).gloss(.8).emit(.1), rbox(.82, .165, .14, .02, 2).move(0, .152, 0).color(GOLD).gloss(.8).emit(.1))
    for s in (1, -1):
        m.add(tube(bez((0, .24, 0), (s * .10, .52, 0), (s * .42, .50, 0), (s * .30, .26, 0), (0, .24, 0), n=15), .045, 10).color(GOLD).gloss(.8).emit(.1))
    m.add(ball(.075, 14, 10).move(0, .27, -.02).color('#FFE98A').gloss(.8).emit(.1))


def hand(m):
    """Белая перчатка, указательный палец вытянут."""
    f = lambda q: smin(s_box(q, (0, -.12, 0), (.20, .20, .10), .09), s_cap(q, (-.115, .02, 0), (-.125, .47, -.01), .078, .070), .05)
    m.add(sdf(f, (-.4, -.45, -.25), (.35, .62, .25), .021, 1500).color(WHITE).shade(1.05, .88).gloss(.35))
    for k, x in enumerate((.015, .115, .205)):
        m.add(sdf(lambda q, x=x: s_cap(q, (x, .035 - k * .02, -.08), (x, -.085 - k * .015, -.125), .062, .058), (x - .12, -.25, -.25), (x + .12, .18, .05), .017, 360).color(WHITE).shade(1.05, .86).gloss(.35))
    m.add(sdf(lambda q: s_cap(q, (-.20, -.18, -.04), (-.02, -.055, -.135), .070, .056), (-.36, -.32, -.26), (.12, .10, .1), .017, 420).color(WHITE).shade(1.05, .86).gloss(.35))
    m.add(rbox(.46, .13, .25, .055, 3).move(0, -.36, 0).color(V).shade(1.08, .85).gloss(.5))
    for p in m.parts:
        p.rot('z', 24)


def trophy(m):
    m.add(lathe([(0, -.46), (.24, -.46), (.25, -.40), (.16, -.36), (.07, -.30), (.055, -.16), (.10, -.09), (.24, .04), (.29, .22), (.30, .42), (.27, .43), (.24, .24), (0, .10)], 34).color(GOLD).shade(1.15, .78).gloss(.95).emit(.08))
    for s in (1, -1):
        m.add(tube(bez((s * .28, .34, 0), (s * .52, .38, 0), (s * .48, .02, 0), (s * .18, .0, 0), n=13), .036, 10).color(GOLD).gloss(.95))
    slab(m, star(5, .13, .55) + np.array([0, .19]), .06, .02, '#FFF3C4', z=-.29, step=.014, tris=500)


def shop(m):
    """Магазинчик: значок уровня и строительства."""
    m.add(rbox(.90, .56, .56, .03, 3).move(0, -.18, 0).color('#EDE4FF').shade(1.05, .85).gloss(.4), rbox(1.0, .07, .64, .02, 2).move(0, -.47, 0).color('#5B3FB0').gloss(.4))
    m.add(rbox(.26, .40, .03, .015, 2).move(-.20, -.24, -.285).color(V).gloss(.6), rbox(.20, .24, .035, .01, 1).move(-.20, -.18, -.290).color('#FFE9A8').emit(.6).noao())
    m.add(rbox(.36, .28, .03, .015, 2).move(.18, -.18, -.285).color(V).gloss(.6), rbox(.31, .23, .035, .01, 1).move(.18, -.18, -.290).color('#FFE9A8').emit(.6).noao())
    for k in range(6):
        x = -.425 + k * .17
        m.add(rbox(.168, .05, .36, .015, 2).rot('x', -26).move(x, .17, -.38).color(RED if k % 2 else WHITE).gloss(.4), cyl(.084, .03, .008, 18).rot('x', 90).move(x, .09, -.535).color(RED if k % 2 else WHITE).gloss(.4))
    m.add(rbox(.94, .10, .60, .03, 2).move(0, .15, 0).color('#5B3FB0').gloss(.4))
    slab(m, star(5, .17, .55) + np.array([0, .37]), .10, .03, GOLD, z=-.16, step=.016, tris=600)


def bulb(m):
    m.add(sdf(lambda q: smin(s_ball(q, (0, .12, 0), .30), s_cap(q, (0, -.10, 0), (0, -.20, 0), .15, .13), .16), (-.4, -.36, -.4), (.4, .5, .4), .024, 1700).color(lambda v, n: mix(hexc('#FFB52E'), hexc('#FFF1A8'), smooth(-.3, .35, v[:, 1]))).gloss(.95).emit(.45))
    for k in range(3):
        m.add(cyl(.135 - k * .008, .055, .022, 22).move(0, -.315 - k * .058, 0).color('#C9BEE6').shade(1.1, .8).gloss(.9))
    m.add(ball(.07, 14, 9).scale(1, .6, 1).move(0, -.475, 0).color('#4A3690').gloss(.6))
    for k in range(5):
        a = np.radians(-20 + k * 55)
        o = np.array([np.cos(a), np.sin(a), 0], F)
        m.add(tube([o * .40 + [0, .12, 0], o * .50 + [0, .12, 0]], .028, 9).color('#FFE98A').emit(.8).noao())


def register(m):
    from props import register_old
    m.bone('register', 'root', (0, 0, 0)).bone('drawer', 'root', (0, 0, 0))
    register_old(m, 0)


def logo(m):
    from env import bag_monster
    m.add(*bag_monster(lambda p: p, True))


# ---------------------------------------------------------------- новые разделы игры

def key(m):
    """Фиолетовый ключ раздела «Коды»."""
    m.add(sdf(lambda q: smax(smin(s_torus(q, (0, .24, 0), .19, .072, 2), s_cap(q, (0, .04, 0), (0, -.44, 0), .058, .058), .03), -(np.hypot(q[:, 0], q[:, 1] - .24) - .105), .02), (-.32, -.52, -.14), (.32, .52, .14), .02, 1500).color(V).shade(1.2, .8).gloss(.95).emit(.12))
    m.add(rbox(.17, .075, .085, .02, 2).move(.10, -.40, 0).color(V2).shade(1.1, .85).gloss(.95), rbox(.13, .075, .085, .02, 2).move(.08, -.26, 0).color(V2).shade(1.1, .85).gloss(.95))
    slab(m, star(5, .075, .55) + np.array([0, .24]), .07, .02, GOLD, z=-.02, step=.012, tris=400)
    for p in m.parts:
        p.rot('z', -32)


def crown(m):
    pts = 7
    m.add(lathe([(.40, -.26), (.42, -.26), (.43, -.12), (.40, -.12)], 40).color(GOLD).shade(1.1, .85).gloss(.95).emit(.08))
    for k in range(pts):
        a = 2 * np.pi * k / pts + np.pi / 2 * 3
        o = np.array([np.cos(a), 0, np.sin(a)], F)
        m.add(sdf(lambda q, o=o: s_cap(q, o * .41 + np.array([0, -.10, 0], F), o * .47 + np.array([0, .26, 0], F), .105, .020), tuple(o * .44 - np.array([.16, .22, .16], F)), tuple(o * .44 + np.array([.16, .34, .16], F)), .022, 260).color(GOLD).shade(1.15, .85).gloss(.95).emit(.08))
        m.add(ball(.055, 14, 10).move(*(o * .475 + np.array([0, .31, 0], F))).color('#FFF1B0').gloss(.95).emit(.15), ball(.052, 12, 9).move(*(o * .425 + np.array([0, -.19, 0], F))).color(V2 if k % 2 else '#FF7AB6').gloss(1).emit(.3))
    m.add(lathe([(0, .02), (.36, -.02), (.39, -.14), (.38, -.24)], 32).color('#6D28D9').shade(1.1, .8).gloss(.35))


def quests(m):
    """Планшет со списком заданий."""
    m.add(rbox(.70, .92, .09, .07, 4).color(V).shade(1.1, .82).gloss(.7), rbox(.56, .74, .04, .03, 3).move(0, -.035, -.045).color('#FBF7FF').gloss(.3))
    m.add(rbox(.30, .12, .10, .045, 3).move(0, .43, -.03).color(GOLD).shade(1.1, .85).gloss(.9), cyl(.055, .06, .015, 18).rot('x', 90).move(0, .50, -.03).color('#FFE98A').gloss(.9))
    for k, y in enumerate((.17, -.05, -.27)):
        m.add(rbox(.13, .13, .03, .025, 2).move(-.17, y, -.075).color('#D8CCF5').gloss(.4), rbox(.25, .055, .02, .012, 1).move(.09, y, -.07).color('#A78BFA').gloss(.3))
        if k < 2:
            m.add(tube(np.array([[-.215, y + .005, -.10], [-.18, y - .035, -.10], [-.105, y + .065, -.10]], F), .024, 9).color('#22C55E').gloss(.6).emit(.25))
    for p in m.parts:
        p.rot('z', -7)


def medal(m):
    for s, c in ((1, '#8B5CF6'), (-1, '#A855F7')):
        m.add(rbox(.17, .52, .035, .012, 1).rot('z', s * 24).move(s * .15, .30, .02).color(c).shade(1.1, .8).gloss(.4), rbox(.055, .52, .042, .01, 1).rot('z', s * 24).move(s * .15, .30, .019).color('#F8FAFC').gloss(.4))
    m.add(cyl(.31, .09, .03, 44).rot('x', 90).move(0, -.16, 0).color(GOLD).shade(1.15, .8).gloss(.95).emit(.08), cyl(.24, .10, .02, 40).rot('x', 90).move(0, -.16, -.006).color('#FFE58A').gloss(.95).emit(.05))
    slab(m, star(5, .175, .55) + np.array([0, -.155]), .10, .03, '#F59E0B', z=-.05, step=.015, tris=600)


def album(m):
    """Альбом коллекций: карточка монстра с короной."""
    m.add(rbox(.58, .78, .07, .05, 3).rot('z', 10).move(.11, .02, .10).color('#38BDF8').shade(1.1, .8).gloss(.7), rbox(.58, .78, .07, .05, 3).rot('z', -3).move(-.01, 0, .03).color(GOLD).shade(1.1, .8).gloss(.8))
    m.add(rbox(.60, .80, .08, .055, 3).rot('z', -15).move(-.12, -.02, -.07).color('#F8FAFC').shade(1.05, .85).gloss(.7), rbox(.50, .52, .02, .03, 2).rot('z', -15).move(-.095, .06, -.115).color('#6D43DC').shade(1.2, .8).gloss(.6))
    m.add(sdf(lambda q: smin(s_ell(q, (0, 0, 0), (.175, .165, .09)), s_ell(q, (0, -.12, 0), (.20, .09, .09)), .05), (-.24, -.24, -.12), (.24, .2, .12), .016, 900).rot('z', -15).move(-.095, .05, -.12).color('#73FF57').shade(1.1, .75).gloss(.8))
    for x in (-.155, -.03):
        m.add(ball(.052, 16, 11).scale(1, 1, .6).move(x, .085 + (x + .095) * -.26, -.20).color('#FFFFFF').gloss(.9), ball(.026, 12, 8).scale(1, 1, .6).move(x, .08 + (x + .095) * -.26, -.232).color('#1E1338').gloss(1))
    m.add(rbox(.36, .07, .02, .02, 2).rot('z', -15).move(-.185, -.27, -.115).color('#C4B5FD').gloss(.5))


def planet(m):
    f = lambda v, n: mix(mix(hexc('#38BDF8'), hexc('#6366F1'), smooth(-.3, .3, v[:, 1])), hexc('#73FF57'), (noise3(v * 4.2) > .13).astype(F) * 1.)
    m.add(ball(.34, 56, 40).color(f).shade(1.15, .75).gloss(.7).emit(.05))
    ring = lathe([(.44, -.012), (.62, -.012), (.62, .012), (.44, .012)], 60).color(GOLD).shade(1.05, .9).gloss(.9).emit(.12)
    m.add(ring.rot('x', -16).rot('z', 17))


def noise3(v):
    return np.sin(v[:, 0] * 1.7 + 1.3) * np.sin(v[:, 1] * 2.1 + .7) + np.sin(v[:, 2] * 1.9 + v[:, 0] * .8) * .5


def bag(m):
    """Сумка с покупками: вкладка «Магазин»."""
    m.add(sdf(lambda q: s_box(np.stack([q[:, 0] / (1 - .16 * np.clip(q[:, 1], -.5, .5)), q[:, 1], q[:, 2]], 1), (0, -.10, 0), (.36, .36, .20), .05), (-.48, -.52, -.28), (.48, .34, .28), .026, 1500).color(V).shade(1.18, .78).gloss(.7).emit(.05))
    m.add(rbox(.70, .09, .42, .035, 2).move(0, .23, 0).color('#A47BFF').shade(1.05, .85).gloss(.7))
    for z in (-.13, .13):
        m.add(tube(bez((-.17, .22, z), (-.17, .56, z), (.17, .56, z), (.17, .22, z), n=15), .034, 10).color(GOLD).shade(1.1, .85).gloss(.9))
    slab(m, star(5, .19, .56) + np.array([0, -.11]), .08, .03, GOLD, z=-.205, step=.016, tris=600, emit=.2)


def coins(m):
    """Стопка монет — двойные деньги."""
    for x, z, n, r in ((-.20, .06, 3, 8), (.20, .10, 5, -5), (.02, -.16, 2, 0)):
        for k in range(n):
            y = -.40 + k * .105
            m.add(cyl(.215, .095, .028, 34).move(x + .012 * ((k * 7) % 3 - 1), y, z).color(GOLD).shade(1.12, .8).gloss(.95).emit(.06), cyl(.165, .10, .012, 30).move(x + .012 * ((k * 7) % 3 - 1), y, z).color('#FFE58A').gloss(.95).emit(.05))
    c = [cyl(.27, .09, .03, 42).color(GOLD).shade(1.12, .8).gloss(.95).emit(.1), cyl(.21, .10, .014, 38).color('#FFE58A').gloss(.95).emit(.06)]
    s = sdf(lambda q: extr(s_poly(q[:, :2], star(5, .125, .56)) - .01, q[:, 2], .07, .02), (-.2, -.2, -.09), (.2, .2, .09), .014, 500).color('#F59E0B').gloss(.9)
    for p in c:
        p.rot('x', 90)
    for p in c + [s]:
        m.add(p.rot('z', 12).move(-.13, .20, -.10 if p is not s else -.13))


def chest(m):
    wood, gold = '#7C3AED', GOLD
    m.add(rbox(.88, .40, .56, .045, 3).move(0, -.24, 0).color(wood).shade(1.1, .78).gloss(.6))
    lid = sdf(lambda q: smax(smax(np.hypot(q[:, 1], q[:, 2]) - .28, np.abs(q[:, 0]) - .44, .03), -q[:, 1] - .01, .02), (-.5, -.06, -.34), (.5, .34, .34), .024, 1200).color('#8B5CF6').shade(1.12, .8).gloss(.6)
    m.add(lid.rot('x', 28).move(0, .10, .10))
    for x in (-.33, .33):
        m.add(rbox(.11, .42, .60, .02, 2).move(x, -.24, 0).color(gold).shade(1.1, .8).gloss(.95), tube([(x, .10 + .295 * np.sin(a) * np.cos(.49) + .0, .10 - .295 * np.cos(a)) for a in np.linspace(-.45, np.pi - .45, 15)], .035, 8).color(gold).gloss(.95))
    m.add(rbox(.92, .075, .60, .02, 2).move(0, -.03, 0).color(gold).shade(1.1, .85).gloss(.95), rbox(.19, .21, .07, .035, 3).move(0, -.08, -.30).color('#FFE58A').shade(1.1, .8).gloss(.95).emit(.1), ball(.035, 12, 9).move(0, -.075, -.345).color('#5B2FC4').gloss(.8))
    for x, y, c in ((-.18, .05, '#C084FC'), (.02, .09, GOLD), (.21, .05, '#67E8F9'), (-.05, .03, '#FF7AB6')):
        m.add(ball(.10, 14, 10).move(x, y, -.17).color(c).gloss(1).emit(.35))


def advert(m):
    """Экранчик с кнопкой «играть»: добровольная реклама."""
    m.add(rbox(.96, .66, .14, .10, 4).move(0, .05, 0).color(V).shade(1.12, .8).gloss(.75), rbox(.80, .50, .05, .055, 3).move(0, .05, -.06).color('#1E1338').gloss(.95))
    slab(m, np.array([(-.12, .19), (-.12, -.19), (.21, 0)]) + np.array([-.01, .05]), .08, .045, GREEN, z=-.10, step=.016, tris=600, emit=.35)
    m.add(rbox(.36, .06, .24, .025, 2).move(0, -.38, 0).color('#5B2FC4').gloss(.6), rbox(.12, .12, .10, .02, 2).move(0, -.31, 0).color('#6D43DC').gloss(.6))
    for s in (1, -1):
        m.add(tube([(s * .04, .37, 0), (s * .20, .56, 0)], .020, 8).color('#C9BEE6').gloss(.9), ball(.045, 12, 9).move(s * .20, .57, 0).color(GOLD).gloss(.9).emit(.2))


def road(m):
    """Дорога уровней: флажок на вершине ступеней."""
    for k, c in enumerate(('#6D43DC', '#8B5CF6', '#A78BFA')):
        h = .16 + k * .17
        m.add(rbox(.30, h, .40, .035, 3).move(-.32 + k * .31, -.48 + h * .5, 0).color(c).shade(1.12, .82).gloss(.6))
        m.add(cyl(.085, .02, .008, 22).move(-.32 + k * .31, -.475 + h, 0).color(GOLD).gloss(.9).emit(.15))
    m.add(cyl(.026, .60, .01, 14).move(.30, .30, 0).color('#F8FAFC').gloss(.6), ball(.05, 14, 10).move(.30, .61, 0).color(GOLD).gloss(.9))
    m.add(sdf(lambda q: extr(s_poly(q[:, :2], [(.30, .57), (-.12, .46), (.02, .40), (-.10, .28), (.30, .30)]) - .012, q[:, 2] - .03 * np.sin(q[:, 0] * 9), .045, .02), (-.2, .22, -.12), (.36, .64, .12), .016, 700).color(GREEN).shade(1.1, .85).gloss(.6).emit(.12))


def core(m):
    """Ядро перерождения: светящийся шар и орбиты."""
    m.add(ball(.20, 32, 22).color('#E9D5FF').shade(1.05, .9).gloss(1).emit(.75), ball(.235, 30, 20).color('#A855F7').halo(1.0))
    for a, c in ((20, '#A855F7'), (80, '#25D9DE'), (140, '#FF7AB6')):
        t = np.linspace(0, 2 * np.pi, 49)[:-1]
        r = tube(np.stack([.46 * np.cos(t), .17 * np.sin(t), .17 * np.sin(t) * .4], 1), .024, 9, True).color(c).gloss(.9).emit(.4)
        m.add(r.rot('z', a))
        o = rotm('z', a) @ np.array([.46, 0, 0], F)
        m.add(ball(.058, 14, 10).move(*o).color('#FFFFFF').gloss(1).emit(.5))


def ticket(m):
    f = lambda q: smax(smax(s_box(q, (0, 0, 0), (.48, .27, .045), .03), -(np.hypot(q[:, 0] + .48, q[:, 1]) - .085), .01), -(np.hypot(q[:, 0] - .48, q[:, 1]) - .085), .01)
    m.add(sdf(f, (-.52, -.32, -.08), (.52, .32, .08), .02, 1300).color(lambda v, n: mix(hexc('#FF7AB6'), hexc('#8B5CF6'), smooth(-.4, .4, v[:, 0]))).shade(1.1, .85).gloss(.7))
    for k in range(5):
        m.add(rbox(.02, .055, .11, .008, 1).move(.22, -.20 + k * .10, 0).color('#F8FAFC').gloss(.3))
    slab(m, star(5, .17, .56) + np.array([-.11, 0]), .05, .02, GOLD, z=-.055, step=.014, tris=500, emit=.2)
    for p in m.parts:
        p.rot('z', 16)


def car(m):
    """Парковка: машинка-каток."""
    body = '#38BDF8'
    m.add(sdf(lambda q: smin(s_box(q, (0, -.08, 0), (.50, .13, .25), .10), s_box(q, (-.04, .12, 0), (.27, .15, .20), .10), .07), (-.56, -.26, -.32), (.56, .34, .32), .026, 1700).color(body).shade(1.18, .8).gloss(.95))
    m.add(rbox(.21, .16, .43, .04, 2).move(-.17, .15, 0).color('#1E1338').gloss(1), rbox(.21, .16, .43, .04, 2).move(.08, .15, 0).color('#1E1338').gloss(1))
    for x in (-.29, .29):
        for z in (-.24, .24):
            m.add(cyl(.125, .10, .03, 26).rot('x', 90).move(x, -.20, z).color('#2A1E4A').gloss(.5), cyl(.065, .11, .02, 20).rot('x', 90).move(x, -.20, z).color('#E2E8F0').gloss(.9))
    for z in (-.15, .15):
        m.add(ball(.05, 14, 10).move(-.49, -.06, z).color('#FFF1A8').emit(.7).gloss(.9))


def pad(m):
    """Телепорт: площадка с лучом."""
    m.add(cyl(.46, .12, .04, 44).move(0, -.40, 0).color('#5B2FC4').shade(1.1, .8).gloss(.7), cyl(.39, .05, .02, 44).move(0, -.33, 0).color('#25D9DE').gloss(.9).emit(.5), cyl(.29, .06, .02, 40).move(0, -.32, 0).color('#1E1338').gloss(.9))
    m.add(lathe([(.30, -.30), (.27, .42)], 34).color('#25D9DE').halo(.45))
    for k, (y, r) in enumerate(((-.10, .30), (.12, .26), (.34, .22))):
        t = np.linspace(0, 2 * np.pi, 41)[:-1]
        m.add(tube(np.stack([r * np.cos(t), np.full(40, y), r * np.sin(t)], 1), .020, 8, True).color('#A5F3FC').emit(.7).gloss(.9))
    slab(m, star(4, .16, .38) + np.array([0, .10]), .07, .02, '#FFFFFF', z=0, step=.014, tris=400, emit=.7)


def cog(m):
    """Автоматизация: шестерня с кнопкой «играть»."""
    a = np.linspace(0, 2 * np.pi, 97)[:-1]
    r = np.where((np.floor(a / (2 * np.pi) * 16).astype(int) % 2) == 0, .47, .36)
    pts = np.stack([r * np.cos(a), r * np.sin(a)], 1)
    slab(m, pts, .22, .06, '#A78BFA', step=.024, tris=2200, emit=.03)
    m.add(cyl(.24, .26, .03, 34).rot('x', 90).color('#1E1338').gloss(.9))
    slab(m, np.array([(-.08, .14), (-.08, -.14), (.16, 0)]), .08, .035, GREEN, z=-.13, step=.014, tris=500, emit=.4)


def chip(m):
    m.add(rbox(.62, .62, .12, .05, 3).color('#4338CA').shade(1.15, .8).gloss(.6), rbox(.36, .36, .15, .04, 3).color('#1E1338').gloss(.95), rbox(.20, .20, .17, .03, 2).color(GREEN).gloss(.9).emit(.55))
    for k in range(4):
        q = -.21 + k * .14
        for s in (1, -1):
            m.add(rbox(.13, .05, .05, .012, 1).move(s * .36, q, 0).color(GOLD).gloss(.95), rbox(.05, .13, .05, .012, 1).move(q, s * .36, 0).color(GOLD).gloss(.95))
    for p in m.parts:
        p.rot('z', 12)


def chart(m):
    m.add(rbox(1.0, .09, .40, .03, 2).move(0, -.44, 0).color('#5B2FC4').shade(1.1, .8).gloss(.6))
    for k, (h, c) in enumerate(((.26, '#38BDF8'), (.46, '#8B5CF6'), (.72, GREEN))):
        m.add(rbox(.22, h, .22, .04, 3).move(-.31 + k * .31, -.40 + h * .5, .04).color(c).shade(1.15, .8).gloss(.7).emit(.08))
    m.add(tube(bez((-.42, -.02, -.12), (-.10, .08, -.12), (.05, .20, -.12), (.30, .48, -.12), n=13), .028, 9).color(GOLD).gloss(.9).emit(.2))
    m.add(sdf(lambda q: extr(s_poly(q[:, :2], [(.18, .52), (.42, .60), (.36, .35)]) - .01, q[:, 2] + .12, .07, .02), (.1, .28, -.2), (.5, .66, 0), .014, 300).color(GOLD).gloss(.9).emit(.2))


def moon(m):
    """Ночная распродажа."""
    m.add(sdf(lambda q: smax(np.hypot(np.hypot(q[:, 0], q[:, 1]), q[:, 2] * 1.7) - .42, -(np.hypot(np.hypot(q[:, 0] - .20, q[:, 1] - .10), q[:, 2] * .9) - .33), .04), (-.48, -.48, -.3), (.48, .48, .3), .024, 1800).color('#FFE58A').shade(1.12, .85).gloss(.7).emit(.28))
    slab(m, star(5, .15, .56) + np.array([.24, .18]), .10, .03, WHITE, step=.015, tris=500, emit=.5)
    slab(m, star(5, .08, .56) + np.array([.12, -.12]), .08, .02, '#C4B5FD', step=.012, tris=300, emit=.5)


def party(m):
    """Праздничная хлопушка."""
    m.add(sdf(lambda q: s_cap(q, (0, -.40, 0), (0, .02, 0), .045, .20), (-.26, -.5, -.26), (.26, .24, .26), .024, 1100).color(lambda v, n: np.where((np.floor((v[:, 1:2] + v[:, 0:1] * .6) * 8) % 2) == 0, hexc('#8B5CF6'), hexc(GOLD))).shade(1.1, .85).gloss(.7))
    m.add(cyl(.215, .05, .02, 32).move(0, .06, 0).color('#F8FAFC').gloss(.7))
    rnd = np.random.default_rng(4)
    for k, c in enumerate(('#FF4267', '#73FF57', '#38BDF8', '#FFD447', '#FF7AB6', '#25D9DE', '#A855F7', '#FF9F1C')):
        a = -1.15 + k * .33
        r = .30 + .16 * rnd.random()
        x, y = np.sin(a) * r * 1.15, .14 + np.cos(a) * r
        m.add((ball(.052, 12, 9) if k % 3 == 0 else rbox(.10, .07, .02, .01, 1).rot('z', rnd.random() * 180)).move(x, y, -.05 + .1 * rnd.random()).color(c).gloss(.6).emit(.3))
    for s, c in ((-1, '#FF7AB6'), (1, '#73FF57')):
        t = np.linspace(0, 1, 25)
        m.add(tube(np.stack([s * (.05 + .30 * t), .12 + .42 * t, .05 * np.sin(t * 18)], 1) + np.stack([.045 * np.sin(t * 18), np.zeros(25), np.zeros(25)], 1), .018, 7).color(c).emit(.3))
    for p in m.parts:
        p.rot('z', -24)


def crystals2(m):
    for x, y, r, s, c in ((-.24, -.12, 14, .8, '#A855F7'), (.24, -.14, -16, .78, '#38BDF8'), (0, .06, 0, 1.15, '#C084FC')):
        m.add(prismgem(.18 * s, .34 * s, c).rot('z', r).move(x, y, 0 if x else -.10))


def crystals3(m):
    m.add(sdf(lambda q: smax(smin(s_ell(q, (0, -.22, 0), (.42, .26, .34)), s_cyl2(q, .30, -.05, .08), .10), q[:, 1] - .04, .02), (-.5, -.52, -.42), (.5, .12, .42), .028, 1400).color('#7C4A2A').shade(1.15, .75).gloss(.35), cyl(.31, .06, .025, 34).move(0, .01, 0).color(GOLD).gloss(.9))
    rnd = np.random.default_rng(2)
    for k in range(9):
        a, r = k * 2.4, .05 + .19 * (k / 9)
        m.add(prismgem(.10, .19, ('#A855F7', '#38BDF8', '#F0ABFC', '#8B5CF6')[k % 4]).rot('z', (rnd.random() - .5) * 60).rot('x', (rnd.random() - .5) * 40).move(np.cos(a) * r * 1.1, .15 + .16 * (1 - k / 9), np.sin(a) * r))
    slab(m, star(5, .13, .56) + np.array([0, -.22]), .06, .02, GOLD, z=-.33, step=.014, tris=400, emit=.2)


def s_cyl2(q, r, y0, y1):
    return np.maximum(np.hypot(q[:, 0], q[:, 2]) - r, np.maximum(y0 - q[:, 1], q[:, 1] - y1))


def prismgem(r, h, c):
    """Гранёный кристалл: шесть граней, острые концы."""
    g = lathe([(0, -h), (r, -h * .45), (r, h * .42), (0, h)], 6)
    return g.color(c).shade(1.25, .8).gloss(1).emit(.28)


def bucket(m):
    """Ведро краски и кисть: облики и отделка."""
    m.add(lathe([(0, -.44), (.27, -.44), (.33, .10), (.30, .10), (.26, -.38), (0, -.38)], 36).color('#E2E8F0').shade(1.1, .8).gloss(.9), cyl(.295, .03, .01, 34).move(0, .06, 0).color('#FF7AB6').gloss(.9).emit(.1))
    m.add(sdf(lambda q: smin(smin(s_cap(q, (.10, .06, -.31), (.10, -.16, -.34), .06, .05), s_cap(q, (-.06, .06, -.31), (-.06, -.04, -.33), .055, .045), .05), s_box(q, (.02, .085, -.29), (.17, .03, .04), .025), .04), (-.25, -.3, -.42), (.3, .16, -.2), .018, 700).color('#FF7AB6').gloss(.9).emit(.1))
    m.add(tube(bez((-.33, .06, 0), (-.36, .50, 0), (.36, .50, 0), (.33, .06, 0), n=15), .020, 9).color('#94A3B8').gloss(.9))
    b = [cyl(.042, .46, .02, 14).move(0, .30, 0).color(V).gloss(.6), rbox(.17, .12, .08, .02, 2).move(0, .03, 0).color('#C9BEE6').gloss(.9), rbox(.16, .20, .07, .03, 2).move(0, -.12, 0).color('#FFD447').gloss(.4)]
    for p in b:
        m.add(p.rot('z', -38).move(.20, .16, -.12))


def loop(m):
    """Две стрелки по кругу: обратная реальность, обмен."""
    for k, c in ((0, '#25D9DE'), (1, '#FF7AB6')):
        a = np.radians(np.linspace(20, 150, 19) + k * 180)
        m.add(tube(np.stack([.36 * np.cos(a), .36 * np.sin(a), 0 * a], 1), .068, 12).color(c).shade(1.12, .82).gloss(.8).emit(.08))
        e = np.radians(150 + k * 180)
        tip = np.array([.36 * np.cos(e), .36 * np.sin(e)])
        d, n = np.array([-np.sin(e), np.cos(e)]), np.array([np.cos(e), np.sin(e)])
        pts = np.stack([tip + d * .24, tip + n * .19 - d * .03, tip - n * .19 - d * .03])
        slab(m, pts, .15, .05, c, step=.018, tris=700, emit=.08)


def scanner(m):
    """Ручной сканер с лучом."""
    m.add(sdf(lambda q: smin(s_box(q, (0, .20, 0), (.30, .13, .15), .07), s_cap(q, (.16, .10, 0), (.24, -.42, 0), .098, .088), .05), (-.38, -.56, -.22), (.38, .40, .22), .024, 1700).color('#6D43DC').shade(1.2, .8).gloss(.75))
    m.add(rbox(.07, .20, .22, .03, 3).move(-.30, .20, 0).color('#1E1338').gloss(1), rbox(.03, .05, .17, .01, 2).move(-.335, .20, 0).color('#FF4267').emit(1.1), rbox(.10, .10, .06, .03, 2).move(.08, .02, 0).color(GOLD).gloss(.8))
    m.add(rbox(.24, .06, .20, .02, 2).move(.02, .335, 0).color(GREEN).gloss(.8).emit(.3))
    m.add(prism(np.array([(-.35, .215), (-.35, .185), (-.66, .06), (-.66, .34)]), .012, 0, 0).color('#FF4267').emit(.8), prism(np.array([(-.35, .215), (-.35, .185), (-.66, .06), (-.66, .34)]), .012, 0, 0).rot('y', 180, (-.505, 0, 0)).color('#FF4267').emit(.8))


def calendar(m):
    m.add(rbox(.86, .80, .16, .08, 4).move(0, -.04, 0).color('#F8F5FF').shade(1.04, .85).gloss(.5), rbox(.87, .24, .17, .07, 4).move(0, .27, 0).color('#FF4267').shade(1.12, .82).gloss(.7))
    for x in (-.22, .22):
        m.add(rbox(.075, .20, .10, .035, 3).move(x, .40, -.03).color('#E2E8F0').shade(1.1, .8).gloss(.95))
    for r in range(3):
        for c in range(4):
            k = r * 4 + c
            m.add(rbox(.125, .105, .03, .02, 2).move(-.27 + c * .18, .05 - r * .155, -.08).color(GOLD if k == 6 else '#73FF57' if k < 6 else '#CFC3EE').gloss(.5).emit(.15 if k <= 6 else 0))


def nova(m):
    """Фиолетовая звезда — знак NOVA Games."""
    slab(m, star(5, .47, .50), .28, .10, V2, emit=.30)
    slab(m, star(5, .25, .52), .10, .04, '#F0ABFC', z=-.15, step=.018, tris=700, emit=.6)


def callbell(m):
    """Настольный звонок с кнопкой: золотой купол на тёмной подставке."""
    m.add(lathe([(0, -.46), (.47, -.46), (.50, -.42), (.50, -.34), (.46, -.29), (.30, -.27), (0, -.27)], 44).color('#5B2FC4').shade(1.2, .8).gloss(.75).emit(.06))
    m.add(lathe([(.475, -.345), (.512, -.345), (.512, -.375), (.475, -.375)], 44).color('#C9A7FF').gloss(.9).emit(.15))
    m.add(lathe([(.43, -.235), (.455, -.205), (.435, -.14), (.395, .0), (.30, .135), (.16, .215), (.06, .235), (0, .235)], 48).color(GOLD).shade(1.18, .74).gloss(1).emit(.09))
    m.add(lathe([(.43, -.235), (.40, -.245), (0, -.245)], 48).color('#B9771A').gloss(.6))
    m.add(cyl(.05, .13, .015, 20).move(0, .28, 0).color('#FFE98A').gloss(.95), ball(.105, 22, 16).scale(1, .72, 1).move(0, .36, 0).color(RED).shade(1.15, .8).gloss(1).emit(.14))
    # Звон: две дуги по бокам.
    for s in (1, -1):
        for r, w in ((.60, .030), (.74, .024)):
            a = np.linspace(-.42, .42, 9) + .16
            m.add(tube(np.stack([s * r * np.cos(a), r * np.sin(a) * .95 + .10, np.full(9, -.05)], 1), w, 8).color('#FFF3C4').gloss(.6).emit(.45).noao())


ALL = {k: v for k, v in dict(i_callbell=callbell, i_key=key, i_crown=crown, i_quests=quests, i_medal=medal, i_album=album, i_planet=planet, i_bag=bag, i_coins=coins, i_chest=chest, i_advert=advert, i_road=road,
                             i_core=core, i_ticket=ticket, i_car=car, i_pad=pad, i_cog=cog, i_chip=chip, i_chart=chart, i_moon=moon, i_party=party, i_crystals2=crystals2, i_crystals3=crystals3,
                             i_bucket=bucket, i_nova=nova, i_loop=loop, i_scanner=scanner, i_calendar=calendar, i_bulb=bulb, i_register=register, i_logo=logo, i_star=star3, i_heart=heart, i_bolt=bolt, i_flame=flame, i_arrow=arrow, i_hammer=hammer, i_gift=gift, i_hand=hand, i_trophy=trophy, i_shop=shop).items()}


def build(name, out):
    m = Model(name)
    ALL[name](m)
    m.save(ao=.22, strength=.8, out=out)
