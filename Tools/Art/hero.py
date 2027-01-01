"""Картинка для значка приложения: большой зелёный монстр с золотой тележкой, полной товаров, и робот Байт;
отдельно — светящийся супермаркет для фона. В игру эти модели не попадают.
Запуск: python3 hero.py <папка Resources/Models> [имя…]"""
import os
import sys
from concurrent.futures import ProcessPoolExecutor
import mm.char as char
import mm.geo as geo

geo.QUALITY, geo.SEG = 2.6, 1.7
from mm.geo import *
from mm.guy import Guy, blob, grad, shard, snap, smile, patch, disc, SIDES
from mm.bake import Model
import characters

def sub(m, parts, k, at, yaw=0., tilt=0., roll=0.):
    """Готовую модель целиком вставить в сцену: масштаб, поворот, место."""
    for q in parts:
        m.add(q.copy().scale(k).rot('y', yaw).rot('x', tilt).rot('z', roll).move(*at).bone('root'))


def captured(build):
    """Детали персонажа из его собственного сборщика, не записывая файл."""
    got = []
    save = Model.save
    fine = lambda f, lo, hi, step, tris, **k: sdf(f, lo, hi, step * .55, tris * 2.2, **k)
    characters.sdf = char.sdf = fine
    Model.save = lambda self, *a, **k: got.append(self.parts)
    try:
        build()
    finally:
        Model.save = save
        characters.sdf = char.sdf = sdf
    return got[0]


def big_eye(m, c, r, look, lid):
    """Большой блестящий глаз: белок, фиолетовая радужка, зрачок, два блика и приподнятое веко."""
    c = np.asarray(c, F)
    f = lambda p: s_ell(p, c, (r, r, r))
    b = lambda q: m.add(q.bone('root'))
    d = np.array([look[0], look[1], 1.], F)
    d /= np.linalg.norm(d)
    u = np.cross([0, 1, 0], d)
    u /= np.linalg.norm(u)
    w = np.cross(d, u)
    b(ball(r, 34, 24).move(*c).color('#FFFFFF').gloss(.9).emit(.28))

    def cap(k, deg, col, e):
        t = np.radians(np.linspace(0, deg, 12))
        q = lathe(np.stack([np.sin(t), np.cos(t)], 1)[::-1], 40)
        for name in ('v', 'n'):
            p = getattr(q, name)
            setattr(q, name, (p[:, :1] * u + p[:, 1:2] * d + p[:, 2:] * w).astype(F))
        q.scale(r * k).move(*c)
        b(fix_winding(q).color(col).gloss(.9).emit(e).noao())
    y = c[1] + d[1] * r
    cap(1.012, 41, '#3B1480', 0)
    cap(1.018, 38, lambda v, n: mix(hexc('#6D28D9'), hexc('#E3A6FF'), smooth(y + r * .25, y - r * .55, v[:, 1])), .20)
    cap(1.030, 24, '#12071F', 0)
    for dx, dy, k in ((.20, .26, .19), (-.20, -.24, .09)):
        q = d + u * dx + w * dy
        b(ball(r * k, 18, 12).scale(1, 1, .6).move(*(c + q / np.linalg.norm(q) * r * 1.02)).color('#FFFFFF').emit(1.4).noao())
    t = np.radians(lid)
    cut = np.array([0, -np.cos(t), np.sin(t)], F)
    q = lambda p: p - c
    b(sdf(lambda p: smax(np.abs(ln(q(p)) - r * 1.07) - r * .065, q(p) @ cut, r * .07), c - r * 1.25, c + r * 1.25, r / 20, 900).color('#3FAE35').gloss(.4))


def monster(m):
    g = Guy.__new__(Guy)
    g.m = m
    f = lambda p: smin(smin(s_ell(p, (0, .78, 0), (.66, .60, .48)), s_ell(p, (0, .20, 0), (.60, .46, .46)), .24), s_ell(p, (0, .60, .18), (.47, .30, .32)), .12)
    g.hf = g.tf = f
    def skin(v, n):
        c = mix(mix(hexc('#1F9A3C'), hexc('#4CCB33'), smooth(-.1, .5, v[:, 1])), hexc('#A4F25A'), smooth(.65, 1.38, v[:, 1]) * .8)
        c = mix(c, hexc('#CFFF9A'), np.clip(smooth(.50, .30, np.hypot(v[:, 0], v[:, 1] - .12)) * smooth(.1, .32, v[:, 2]), 0, 1) * .8)
        return mix(c, hexc('#FF86BE'), smooth(.13, .03, np.hypot(np.abs(v[:, 0]) - .505, (v[:, 1] - .84) * 1.15)) * (v[:, 2] > 0) * .85)
    g.add(blob(f, .0125, 11500).color(skin).gloss(.42).emit(.05).bone('root'))
    # Рожки и ушки.
    for s, _ in SIDES:
        p = bez((s * .34, 1.24, -.02), (s * .46, 1.42, -.02), (s * .50, 1.56, .00), (s * .40, 1.70, .03), n=14)
        g.add(tube(p, np.linspace(1, 0, 14) ** .62 * .105 + .012, 22).color(lambda v, n: mix(hexc('#FFB84D'), hexc('#FFF3CF'), smooth(1.25, 1.52, v[:, 1]))).gloss(.6).emit(.08).bone('root'))
        ear = np.array([s * .70, .96, -.03], F)
        g.add(blob(lambda p: s_ell(p, ear, (.15, .12, .065)), .011, 700).rot('z', s * 16, ear).color('#4CCB33').gloss(.4).bone('root'))
        g.add(blob(lambda p: s_ell(p, ear + [s * .012, .003, .050], (.088, .066, .032)), .009, 400).rot('z', s * 16, ear).color('#FF9CCB').gloss(.35).emit(.08).bone('root'))
    for s, r in ((1, .225), (-1, .205)):
        c = g.on(s * .225, 1.03) - np.array([0, 0, r * .28], F)
        big_eye(m, c, r, (s * -.10, -.10), 57)
    teeth = [(-.27, .125, .105, True), (-.092, .165, .125, True), (.092, .165, .125, True), (.27, .125, .105, True)]
    g.add(*[q.emit(.16) if i > 1 else q for i, q in enumerate(smile(f, tuple(g.on(0, .80)), .94, .43, bone='root', dark='#4A0F38', tongue='#FF6FA8', teeth=teeth, step=.0042, open_=1.0))])
    for x, y, r in ((.02, 1.335, .060), (.17, 1.300, .036), (-.16, 1.290, .042)):
        g.add(ball(r, 20, 14).scale(1, .8, .34).move(*g.on(x, y)).color('#2C9A34').gloss(.4).noao().bone('root'))


BACK, LEFT = .74, .625   # ручка тележки и место лап на ней


def arms(m):
    """Лапы держат ручку тележки с двух сторон."""
    for s, _ in SIDES:
        sh, el, wr = (s * .54, .40, .04), (s * .76, .12, .34), (s * LEFT, .17, BACK - .06)
        def f(p):
            d = smin(smin(s_cap(p, sh, el, .155, .130), s_cap(p, el, wr, .130, .112), .05), s_ell(p, (s * LEFT, .185, BACK), (.140, .110, .120)), .05)
            for k in (-.090, 0, .090):
                d = smin(d, s_cap(p, (s * LEFT + k, .225, BACK + .05), (s * LEFT + k, .125, BACK + .115), .056, .050), .018)
            return d
        m.add(blob(f, .013, 2600).color(grad((.0, '#3DBB33'), (.5, '#7FE04A'))).gloss(.42).emit(.05).bone('root'))


def cart(m):
    """Золотая тележка: толстые прутья, чтобы читались в маленьком размере."""
    P = lambda x, y, z: np.array([x, y, z], F)
    top = [(-.56, .05, 1.22), (.56, .05, 1.22), (.50, .05, .72), (-.50, .05, .72)]
    bot = [(-.42, -.40, 1.12), (.42, -.40, 1.12), (.40, -.40, .76), (-.40, -.40, .76)]
    gold = lambda q, e=.52: q.color('#FFC21F').shade(1.10, .90).gloss(.85).emit(e).bone('root')
    m.add(gold(tube(top, .050, 18, closed=True), .36), gold(tube(bot, .038, 14, closed=True)))
    for i, n in ((0, 6), (1, 2), (2, 6), (3, 2)):
        a, b, e, f = P(*top[i]), P(*top[(i + 1) % 4]), P(*bot[i]), P(*bot[(i + 1) % 4])
        back = i == 2
        for k in range(n + 1):
            t = k / n
            m.add(gold(tube([a + (b - a) * t, e + (f - e) * t], .025, 11, caps=False), .12 if back else .52))
        m.add(gold(tube([a + (e - a) * .52, b + (f - b) * .52], .025, 11, caps=False), .12 if back else .52))
    m.add(rbox(.82, .03, .36, .01, 1).move(0, -.40, .94).color('#C98A12').gloss(.8).bone('root'))
    m.add(tube([(-.82, .165, BACK), (.82, .165, BACK)], .052, 20).color('#7C3AED').gloss(.65).emit(.15).bone('root'))
    for s in (1, -1):
        m.add(ball(.066, 18, 12).move(s * .82, .165, BACK).color('#A855F7').gloss(.6).emit(.15).bone('root'), gold(tube([(s * .50, .05, .72), (s * .52, .165, BACK)], .034, 12)))
        for z in (1.08, .80):
            m.add(cyl(.105, .070, .022, 30).rot('z', 90).rot('y', 78 * s).move(s * .32, -.56, z).color('#5B2FC4').gloss(.6).bone('root'),
                  cyl(.050, .082, .012, 20).rot('z', 90).rot('y', 78 * s).move(s * .32, -.56, z).color('#FFC21F').gloss(.9).emit(.3).bone('root'), gold(tube([(s * .32, -.52, z), (s * .32, -.40, z)], .024, 9)))


def goods(m):
    """Горка товаров: крупные простые предметы ярких цветов."""
    b = lambda q: m.add(q.bone('root'))
    R, r = .140, .084
    d = lambda p: s_torus(p, (0, 0, 0), R, r)
    donut = [blob(d, .010, 1500).color('#F0A85A').gloss(.35).emit(.1),
             blob(lambda p: np.maximum(d(p) - .013, .004 + .018 * np.sin(np.arctan2(p[:, 2], p[:, 0]) * 6) - p[:, 1]), .0095, 1700).color('#FF5FAE').gloss(.75).emit(.16)]
    for i in range(12):
        a, rr = i * 2.4, R + .045 * np.sin(i * 1.7)
        c = np.array([np.cos(a) * rr, np.sqrt(r * r - (rr - R) ** 2) + .016, np.sin(a) * rr], F)
        t = np.array([np.cos(a * 3.1), 0, np.sin(a * 3.1)], F) * .022
        donut.append(tube([c - t, c + t], .0115, 9).color(('#FFD447', '#73FF57', '#38BDF8', '#FFFFFF')[i % 4]).gloss(.5).emit(.4))
    apple = [blob(lambda p: smax(s_ell(p, (0, 0, 0), (.165, .150, .165)), -s_ell(p, (0, .185, 0), (.06, .07, .06)), .05), .011, 1500).color(lambda v, n: mix(hexc('#D5123B'), hexc('#FF5A55'), smooth(-.1, .13, v[:, 1]))).gloss(.85).emit(.14),
             tube([(0, .09, 0), (.012, .17, 0), (.035, .225, 0)], [.016, .014, .018], 10).color('#6B3F22'),
             blob(lambda p: s_ell(p, (.095, .195, 0), (.080, .034, .022)), .008, 400).color('#73FF57').gloss(.5).emit(.15)]
    can = [cyl(.112, .32, .026, 36).color('#1E9BF0').gloss(.85).emit(.14), cyl(.094, .026, .008, 34).move(0, .166, 0).color('#F2F6FF').gloss(.9).emit(.1), cyl(.094, .020, .008, 34).move(0, -.166, 0).color('#E8F0FF').gloss(.9),
           prism(star(5, .078, .5), .05, .004).rot('y', 180).move(0, 0, .100).color('#FFFFFF').gloss(.5).emit(.5)]
    gift = [rbox(.26, .25, .26, .024, 3).color('#16CFC9').gloss(.6).emit(.14), rbox(.070, .258, .268, .008, 1).color('#FFFFFF').gloss(.6).emit(.2), rbox(.268, .258, .070, .008, 1).color('#FFFFFF').gloss(.6).emit(.2)]
    for s in (1, -1):
        gift.append(tube(bez((0, .125, 0), (s * .05, .25, 0), (s * .18, .23, 0), (s * .12, .125, 0), (0, .125, 0), n=16), .024, 11).color('#FFFFFF').gloss(.6).emit(.2))
    coin = [cyl(.130, .045, .014, 44).rot('x', 90).color('#FFC21F').gloss(.85).emit(.34), cyl(.100, .050, .008, 40).rot('x', 90).color('#FFDB5C').gloss(.85).emit(.34), prism(star(5, .074, .5), .03, .004).rot('y', 180).move(0, 0, .030).color('#FFF7D1').gloss(.5).emit(.5)]
    f = lambda p: smax(extr(s_poly(p[:, :2], [(-.17, -.09), (.17, -.09), (.17, .03), (-.17, .13)]) - .01, p[:, 2], .18, .02), -np.minimum(np.minimum(s_ball(p, (.05, -.02, .09), .036), s_ball(p, (-.08, .02, .09), .046)), s_ball(p, (.12, -.055, .09), .024)), .008)
    cheese = [blob(f, .008, 1400).color('#FFD23A').gloss(.4).emit(.22)]
    sub(m, donut, 1.20, (.325, .255, .985), 0, 70, -12)
    sub(m, can, 1.10, (.03, .195, 1.06), 0, 8, 9)
    sub(m, apple, 1.08, (-.310, .165, 1.09), 0, 8, 10)
    sub(m, gift, 1.05, (-.16, .285, .86), 24, 6, 8)
    sub(m, coin, 1.05, (.40, .345, .88), -14, 0, 10)
    sub(m, cheese, 1.00, (-.43, .300, .87), -14, 6, -14)
    for a, c, rr, col in (((.15, .10, .84), (.155, .455, .88), .088, '#B03CFF'), ((.23, .10, .86), (.275, .36, .90), .060, '#E05BFF'), ((.08, .10, .86), (.055, .35, .90), .055, '#8F3CFF')):
        b(shard(a, c, rr, col, 6, .36, .9, .40, seed=3))


def hero(m):
    monster(m)
    sub(m, captured(characters.byte), 1.46, (-.90, .29, .34), 10, 0, 7)


def load(m):
    """Лапы, тележка и товары — отдельная модель: в одну столько вершин не помещается."""
    arms(m)
    cart(m)
    goods(m)


def market(m):
    """Светящийся супермаркет: витрины, дверь и полосатый навес."""
    b = lambda q: m.add(q.bone('root'))
    b(rbox(4.6, 2.5, .5, .10, 3).move(0, 1.25, -.35).color('#5B34C9').shade(1.1, .8).gloss(.4))
    b(rbox(4.8, .26, .7, .08, 3).move(0, 2.55, -.30).color('#8B5CF6').gloss(.6).emit(.15))
    for x, w in ((-1.45, 1.25), (1.45, 1.25), (0, 1.15)):
        b(rbox(w + .14, 1.34, .08, .03, 2).move(x, .86, -.10).color('#2B1B52').gloss(.5))
        b(rbox(w, 1.20, .08, .03, 2).move(x, .86, -.07).color(lambda v, n: mix(hexc('#FF9E2E'), hexc('#FFE08A'), smooth(.25, 1.35, v[:, 1]))).emit(.75).noao())
    n = 12
    for i in range(n):
        x0 = -2.4 + i * 4.8 / n
        b(blob_box(x0, 4.8 / n).color('#FFFFFF' if i % 2 else '#FF5FA2').gloss(.45).emit(.18))
    for i in range(9):
        b(ball(.085, 16, 12).move(-2.1 + i * .525, 2.27, .06).color('#FFD65A').emit(.9).noao())


def blob_box(x0, w):
    """Полоса навеса с круглым краем."""
    return sdf(lambda p: np.maximum(np.abs((p - [x0 + w / 2, 1.62, .25]) @ np.array([0, .86, .51], F)) - .05,
                                    np.maximum(np.abs(p[:, 0] - x0 - w / 2) - w / 2, np.where(p[:, 1] < 1.52, np.hypot(p[:, 0] - x0 - w / 2, (p[:, 1] - 1.52) * 1.0) - w / 2, p[:, 1] - 1.95))),
               (x0 - .03, 1.2, -.3), (x0 + w + .03, 2.05, .9), .03, 300)


ALL = {'i_hero': hero, 'i_load': load, 'i_market': market}


def one(name, out):
    m = Model(name)
    ALL[name](m)
    m.save(ao=.16, strength=.85, out=out)
    return name


if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    with ProcessPoolExecutor(3) as pool:
        for r in [pool.submit(one, n, out) for n in (sys.argv[2:] or ALL)]:
            print(r.result())
