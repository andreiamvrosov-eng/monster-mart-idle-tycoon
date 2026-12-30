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


ALL = {k: v for k, v in dict(i_bulb=bulb, i_register=register, i_logo=logo, i_star=star3, i_heart=heart, i_bolt=bolt, i_flame=flame, i_arrow=arrow, i_hammer=hammer, i_gift=gift, i_hand=hand, i_trophy=trophy, i_shop=shop).items()}


def build(name, out):
    m = Model(name)
    ALL[name](m)
    m.save(ao=.22, strength=.8, out=out)
