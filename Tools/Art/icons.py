"""Иконки интерфейса: объёмные рисует стенд (Tools/Preview/Viewer) из моделей повышенного качества,
плоские рисуются здесь. Результат — атлас Textures/UI/icons.png и описание icons.txt. Запуск: python3 icons.py"""
import os
import re
import shutil
import subprocess
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.abspath(os.path.join(HERE, '../../UnityProject/Assets/MonsterMart/Resources'))
VIEWER = os.path.abspath(os.path.join(HERE, '../Preview/Viewer'))
TMP = os.environ.get('MM_TMP', '/tmp/mm-icons')
UI = os.path.join(RES, 'Textures/UI')

CONTENT = os.path.abspath(os.path.join(HERE, '../../UnityProject/Assets/MonsterMart/Scripts/Core/Config/DefaultContent.cs'))

# имя иконки: (модель, рысканье, тангаж, увеличение или p — портрет, сдвиг по y, размер)
# Модели i_* рисуются только для иконок (icons3d.py), остальные берутся из игры.
UI3D = dict(
    coin=('coin', 205, 12, 1, 0, 160), crystal=('crystal', 200, 14, 1, 0, 160), byte=('byte;73FF57', 196, 6, 1.0, 0, 192),
    shelf_0=('shelf_0', 212, 22, 1, 0, 128), shelf_1=('shelf_1', 212, 22, 1, 0, 128), shelf_2=('shelf_2', 212, 22, 1, 0, 128), shelf_3=('shelf_3', 212, 22, 1, 0, 128),
    checkout_0=('checkout_0', 28, 26, 1, 0, 128), checkout_1=('checkout_1', 28, 26, 1, 0, 128), checkout_2=('checkout_2', 28, 26, 1, 0, 128), checkout_3=('checkout_3', 28, 26, 1, 0, 128),
    storage=('storage_0', 28, 28, 1, 0, 160), drone=('drone', 208, 20, 1, 0, 128), basket=('basket', 208, 24, 1, 0, 128), box=('box', 208, 26, 1, 0, 160),
    sign=('sign_1', 14, 6, 1, 0, 160), portal=('portal', 205, 10, 1, 0, 128), saucer=('saucer', 205, 12, 1, 0, 128), black_hole=('black_hole', 205, 14, 1, 0, 128),
    bus=('car_bus', 212, 16, 1, 0, 160), giant_hand=('giant_hand', 200, 14, 1, 0, 128), litter=('litter_3', 200, 24, 1, 0, 128),
    world_2=('scene_night_city_s', 205, 10, 1, 0, 128), world_3=('scene_monster_forest_t', 205, 12, 1, 0, 128), world_4=('scene_underground_s', 215, 12, 1, 0, 128),
    world_5=('scene_ice_planet_t', 200, 8, 1, 0, 128), world_6=('scene_volcano_city_t', 200, 8, 'p', 0, 128), world_7=('scene_underwater_t', 205, 16, 1, 0, 128),
    world_8=('scene_space_station_d', 215, 16, 1, 0, 128), world_9=('scene_crystal_galaxy_s', 205, 12, 1, 0, 128), world_10=('scene_infinity_b', 185, 8, 1, 0, 128))

ICON = {k: (v[0], v[1], v[2], 1, 0, v[3]) for k, v in dict(
    lamp=('i_bulb', 16, 4, 128), register=('i_register', 28, 24, 128), logo=('i_logo', 14, 5, 224), star=('i_star', 14, 6, 128), heart=('i_heart', 14, 6, 128), bolt=('i_bolt', 16, 6, 128),
    flame=('i_flame', 14, 6, 128), arrow=('i_arrow', 14, 8, 128), hammer=('i_hammer', 20, 10, 128), gift=('i_gift', 24, 22, 176), hand=('i_hand', 12, 6, 224), trophy=('i_trophy', 14, 10, 160),
    shop=('i_shop', 22, 16, 160), key=('i_key', 16, 6, 128), crown=('i_crown', 14, 14, 160), quests=('i_quests', 16, 6, 128), medal=('i_medal', 16, 6, 128), album=('i_album', 16, 6, 128),
    planet=('i_planet', 14, 10, 128), bag=('i_bag', 24, 14, 128), coins=('i_coins', 14, 16, 160), chest=('i_chest', 24, 16, 192), advert=('i_advert', 18, 8, 128), road=('i_road', 20, 14, 128),
    core=('i_core', 12, 8, 128), ticket=('i_ticket', 14, 8, 128), car=('i_car', 200, 14, 128), pad=('i_pad', 14, 16, 128), cog=('i_cog', 20, 10, 128), chip=('i_chip', 22, 20, 128),
    chart=('i_chart', 22, 14, 128), moon=('i_moon', 14, 6, 128), party=('i_party', 14, 8, 128), crystals2=('i_crystals2', 16, 8, 128), crystals3=('i_crystals3', 16, 14, 160),
    bucket=('i_bucket', 16, 14, 128), nova=('i_nova', 14, 6, 128), loop=('i_loop', 14, 8, 128), scanner=('i_scanner', 18, 10, 128), calendar=('i_calendar', 20, 12, 128),
    callbell=('i_callbell', 14, 14, 176)).items()}

# Наряды, под которыми антенна Байта прячется. Тот же список — в ByteLooks.cs.
NO_ANTENNA = 'cap chef detective party pirate wizard crest crown santa pumpkin aerial crystals rainbow tophat'.split()


def content():
    """Иконки по данным игры: покупатели, товары, сотрудники, украшения, облики."""
    src = open(CONTENT, encoding='utf-8').read()
    out = {}
    for i in re.findall(r'\bC\(l, \d+, "(\w+)"', src):
        model = 'byte@FFD447@FFF1A8' if i == 'golden_byte' else i
        out['customer_' + i] = (model, 200, 8, 'p', 0, 128)
    for i in sorted(f[8:-6] for f in os.listdir(os.path.join(RES, 'Models')) if f.startswith('product_') and f.endswith('.bytes')):
        out['product_' + i] = ('product_' + i, 200, 18, 1, 0, 120)
    staff = {'octavia': ('octavia', 0, 'Cashier')}
    for i, role, model, hue in re.findall(r'\bE\(l, "(\w+)", EmployeeRole\.(\w+), .*?, "(\w+)", (\d+)f, "#', src):
        staff[i] = (model, int(hue), role)
    for i, hue in re.findall(r'\bLoader\(l, "(\w+)", \d+, (\d+)f', src):
        staff[i] = ('bobo', int(hue), 'Loader')
    for i, (model, hue, role) in staff.items():
        out['employee_' + i] = (model + (('#' if role in ('Cashier', 'Manager', 'Courier', 'Scientist') else '~') + str(hue) if hue else ''), 200, 8, 'p', 0, 128)
    for f in sorted(os.listdir(os.path.join(RES, 'Models'))):
        if f.startswith('decor_') and f.endswith('.bytes'):
            out[f[:-6]] = (f[:-6], 205, 16, 1, 0, 112)
    for i, a, b, acc in re.findall(r'\bLook\(l, "(\w+)", Rarity\.\w+, \d+, "#(\w+)", "#(\w+)", "(\w*)"\)', src):
        model = 'byte' if i == 'byte_classic' else f'byte@{a}@{b}'
        out['look_' + i] = (model + ('+byte_' + acc if acc else '') + ';' + b + (';-antenna' if acc in NO_ANTENNA else ''), 196, 6, 1, 0, 120)
    for kind, i, a, b in re.findall(r'CosmeticKind\.(Sign|Checkout|Furniture), "(\w+)", Rarity\.\w+, \d+, \d+, "#(\w+)", "#(\w+)"', src):
        model, yaw, pitch = dict(Sign=('sign_3', 14, 6), Checkout=('checkout_4', 28, 26), Furniture=('shelf_3', 212, 22))[kind]
        out['look_' + i] = (f'{model}@{a}@{b}', yaw, pitch, 1, 0, 112)
    out['look_cart_golden'] = ('basket@FFD447@FFF1A8', 208, 24, 1, 0, 112)
    return out


def models():
    """Модели повышенного качества для крупных иконок — во временной папке Resources."""
    code = '''
import sys, os
sys.path.insert(0, %r)
import mm.geo as g
g.QUALITY, g.SEG = 2.6, 1.7
import mm.bake as b
b.OUT = %r
b.Model.shadow = lambda self, *a, **k: self
save = b.Model.save
b.Model.save = lambda self, *a, **k: save(self, *a, **dict(k, out=b.OUT))
import characters, props, env, icons3d
def one(n):
    for t in (characters, props, env):
        if n in t.ALL:
            return t.build(n)
    if n in icons3d.ALL:
        icons3d.build(n, b.OUT)
if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(4) as p:
        for r in [p.submit(one, n) for n in sys.argv[1:]]:
            r.result()
''' % (HERE, os.path.join(TMP, 'res/Models'))
    os.makedirs(os.path.join(TMP, 'res/Models'), exist_ok=True)
    with open(os.path.join(TMP, 'hq.py'), 'w') as f:
        f.write(code)
    names = {s[0] for s in ICON.values()} | {'coin', 'crystal', 'byte', 'drone', 'basket', 'box'} | {f'{m}_{k}' for m in ('shelf', 'checkout') for k in range(4)} | {'storage_0', 'sign_1'}
    subprocess.run([sys.executable, os.path.join(TMP, 'hq.py')] + sorted(names), check=True, stdout=subprocess.DEVNULL)


def shots(table):
    out = os.path.join(TMP, 'png')
    shutil.rmtree(out, ignore_errors=True)
    # Две половины снимаются одновременно: так быстрее вдвое.
    names, runs = list(table), []
    for k in range(2):
        spec = os.path.join(TMP, f'shots{k}.txt')
        with open(spec, 'w') as f:
            f.write('\n'.join(f'{n}=' + ':'.join(str(v) for v in table[n][:5]) for n in names[k::2]))
        runs.append(subprocess.Popen(['dotnet', 'run', '--no-build', '--', '@' + spec, '--out', out, '--cell', '256', '--res', RES + ';' + os.path.join(TMP, 'res')], cwd=VIEWER, stdout=subprocess.DEVNULL))
    if any(r.wait() for r in runs):
        raise SystemExit('Просмотрщик моделей завершился с ошибкой')
    for n in names:
        yield n, table[n], Image.open(os.path.join(out, n + '.png')).convert('RGBA')


def soften(im):
    """Портрет обрезан снизу: край мягко растворяется."""
    a = np.asarray(im, np.float32).copy()
    h = a.shape[0]
    if a[-3:, :, 3].max() > 40:
        fade = np.clip((h - 1 - np.arange(h)) / (h * .07), 0, 1)
        a[..., 3] *= (fade * fade * (3 - 2 * fade))[:, None]
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def premul(im):
    a = np.asarray(im, np.float32) / 255
    a[..., :3] *= a[..., 3:]
    return a


def fit(im, size):
    """Уменьшает с правильным учётом прозрачности."""
    a = np.asarray(im, np.float32) / 255
    a[..., :3] *= a[..., 3:]
    ch = [Image.fromarray(a[..., k]).resize((size, size), Image.LANCZOS) for k in range(4)]
    b = np.stack([np.asarray(c) for c in ch], 2)
    b = np.clip(b, 0, 1)
    b[..., :3] = np.where(b[..., 3:] > .004, b[..., :3] / np.maximum(b[..., 3:], .004), 0)
    return Image.fromarray((np.clip(b, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')


# ---------------------------------------------------------------- плоские значки

S, Q = 96, 8   # размер и запас сглаживания


class Glyph:
    def __init__(self):
        self.im = Image.new('L', (S * Q, S * Q), 0)
        self.d = ImageDraw.Draw(self.im)

    def k(self, pts):
        return [(x * Q, y * Q) for x, y in pts]

    def line(self, pts, w=9, fill=255, closed=False):
        p = self.k(pts)
        if closed:
            p = p + [p[0], p[1]]
        self.d.line(p, fill=fill, width=int(w * Q), joint='curve')
        r = w * Q / 2
        for x, y in p:
            self.d.ellipse((x - r, y - r, x + r, y + r), fill=fill)
        return self

    def circle(self, x, y, r, fill=255):
        self.d.ellipse(((x - r) * Q, (y - r) * Q, (x + r) * Q, (y + r) * Q), fill=fill)
        return self

    def ring(self, x, y, r, w=9, a0=0, a1=360):
        t = np.radians(np.linspace(a0, a1, 73))
        return self.line([(x + np.cos(a) * r, y + np.sin(a) * r) for a in t], w)

    def poly(self, pts, r=3, fill=255):
        p = self.k(pts)
        self.d.polygon(p, fill=fill)
        if r:
            self.line(pts, r * 2, fill, True)
        return self

    def box(self, x0, y0, x1, y1, r=5, fill=255):
        self.d.rounded_rectangle((x0 * Q, y0 * Q, x1 * Q, y1 * Q), r * Q, fill=fill)
        return self

    def out(self):
        a = self.im.resize((S, S), Image.LANCZOS)
        im = Image.new('RGBA', (S, S), (255, 255, 255, 0))
        im.putalpha(a)
        return im


def glyphs():
    G = {}
    g = Glyph()
    for k in range(8):
        a = np.radians(k * 45)
        g.line([(48 + np.cos(a) * 24, 48 + np.sin(a) * 24), (48 + np.cos(a) * 35, 48 + np.sin(a) * 35)], 14)
    G['gear'] = g.circle(48, 48, 28).circle(48, 48, 12, 0)
    G['lock'] = Glyph().ring(48, 38, 15, 9, 180, 360).line([(33, 38), (33, 50)], 9).line([(63, 38), (63, 50)], 9).box(22, 44, 74, 82, 9).circle(48, 60, 6, 0).line([(48, 62), (48, 70)], 5, 0)
    G['check'] = Glyph().line([(22, 50), (41, 69), (75, 30)], 13)
    G['close'] = Glyph().line([(28, 28), (68, 68)], 13).line([(68, 28), (28, 68)], 13)
    G['plus'] = Glyph().line([(48, 22), (48, 74)], 14).line([(22, 48), (74, 48)], 14)
    G['minus'] = Glyph().line([(22, 48), (74, 48)], 14)
    G['up'] = Glyph().line([(24, 58), (48, 32), (72, 58)], 13)
    G['down'] = Glyph().line([(24, 38), (48, 64), (72, 38)], 13)
    G['left'] = Glyph().line([(60, 22), (34, 48), (60, 74)], 13)
    G['right'] = Glyph().line([(36, 22), (62, 48), (36, 74)], 13)
    G['next'] = Glyph().line([(16, 48), (74, 48)], 11).line([(54, 26), (78, 48), (54, 70)], 11)
    t = np.radians(-90 + np.arange(10) * 36)
    G['star_flat'] = Glyph().poly([(48 + np.cos(a) * (36 if k % 2 == 0 else 17), 50 + np.sin(a) * (36 if k % 2 == 0 else 17)) for k, a in enumerate(t)], 4)
    G['bolt_flat'] = Glyph().poly([(55, 12), (24, 54), (45, 54), (39, 84), (72, 40), (51, 40)], 3)
    G['speaker'] = Glyph().poly([(16, 39), (30, 39), (48, 23), (48, 73), (30, 57), (16, 57)], 4).ring(48, 48, 18, 7, -42, 42).ring(48, 48, 32, 7, -42, 42)
    G['music'] = Glyph().line([(36, 68), (36, 26), (72, 18), (72, 60)], 8).circle(28, 69, 11).circle(64, 61, 11)
    G['vibrate'] = Glyph().box(33, 18, 63, 78, 7).box(39, 27, 57, 65, 2, 0).line([(22, 36), (22, 60)], 7).line([(74, 36), (74, 60)], 7).line([(10, 42), (10, 54)], 7).line([(86, 42), (86, 54)], 7)
    G['camera'] = Glyph().box(12, 30, 84, 76, 10).poly([(34, 32), (40, 20), (56, 20), (62, 32)], 3).circle(48, 53, 17, 0).circle(48, 53, 10)
    eye = [(10 + 76 * k / 24, 48 - 25 * np.sin(np.pi * k / 24)) for k in range(25)] + [(86 - 76 * k / 24, 48 + 25 * np.sin(np.pi * k / 24)) for k in range(1, 24)]
    G['eye'] = Glyph().poly(eye, 3).circle(48, 48, 18, 0).circle(48, 48, 11)
    G['target'] = Glyph().ring(48, 48, 24, 8).circle(48, 48, 8).line([(48, 8), (48, 20)], 8).line([(48, 76), (48, 88)], 8).line([(8, 48), (20, 48)], 8).line([(76, 48), (88, 48)], 8)
    G['info'] = Glyph().circle(48, 48, 37).circle(48, 30, 6.5, 0).line([(48, 46), (48, 66)], 10, 0)
    G['reset'] = Glyph().ring(48, 50, 26, 10, -50, 230).poly([(58, 10), (80, 26), (56, 40)], 3)
    G['trash'] = Glyph().box(26, 32, 70, 84, 8).box(18, 20, 78, 30, 4).box(38, 12, 58, 22, 4).line([(39, 44), (39, 72)], 6, 0).line([(57, 44), (57, 72)], 6, 0)
    G['clock'] = Glyph().ring(48, 48, 32, 9).line([(48, 28), (48, 49), (62, 58)], 8)
    G['truck'] = Glyph().box(8, 28, 56, 64, 5).poly([(60, 38), (74, 38), (86, 52), (86, 64), (60, 64)], 3).circle(26, 68, 12, 0).circle(26, 68, 8.5).circle(70, 68, 12, 0).circle(70, 68, 8.5)
    G['globe'] = Glyph().ring(48, 48, 34, 8).line([(16, 48), (80, 48)], 7)
    e = [(48 + 14 * np.cos(a), 48 + 34 * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 41)]
    G['globe'].line(e, 7)
    G['flame_flat'] = Glyph().poly([(50, 10), (66, 34), (72, 52), (68, 70), (56, 82), (40, 82), (28, 72), (24, 56), (30, 40), (38, 46), (42, 28)], 5).poly([(49, 50), (58, 64), (54, 74), (43, 74), (39, 64)], 3, 0)
    G['shield'] = Glyph().poly([(48, 12), (78, 24), (76, 52), (64, 72), (48, 84), (32, 72), (20, 52), (18, 24)], 4).line([(34, 48), (45, 59), (63, 37)], 8, 0)
    G['mail'] = Glyph().box(12, 24, 84, 74, 8).line([(20, 34), (48, 55), (76, 34)], 7, 0)
    G['pause'] = Glyph().box(26, 20, 42, 76, 5).box(54, 20, 70, 76, 5)
    G['play'] = Glyph().poly([(32, 22), (74, 48), (32, 74)], 5)
    G['smile'] = Glyph().circle(48, 48, 37).circle(35, 40, 5.5, 0).circle(61, 40, 5.5, 0)
    G['smile'].line([(48 + 19 * np.cos(a), 50 + 17 * np.sin(a)) for a in np.linspace(.25, np.pi - .25, 15)], 6.5, 0)
    G['sad'] = Glyph().circle(48, 48, 37).circle(35, 42, 5.5, 0).circle(61, 42, 5.5, 0)
    G['sad'].line([(48 + 16 * np.cos(a), 72 + 13 * np.sin(a)) for a in np.linspace(np.pi + .3, 2 * np.pi - .3, 15)], 6.5, 0)
    G['users'] = Glyph().circle(36, 32, 15).box(12, 52, 60, 80, 14).circle(66, 36, 12).box(64, 54, 86, 78, 11)
    G['palette'] = Glyph().circle(48, 48, 36).circle(34, 34, 6.5, 0).circle(56, 28, 6.5, 0).circle(70, 44, 6.5, 0).circle(28, 54, 6.5, 0).circle(62, 72, 13, 0)
    G['resize'] = Glyph().line([(22, 40), (22, 22), (40, 22)], 9).line([(56, 74), (74, 74), (74, 56)], 9).line([(24, 24), (72, 72)], 8)
    G['shadow'] = Glyph().circle(48, 38, 24)
    G['shadow'].d.ellipse((16 * Q, 66 * Q, 80 * Q, 84 * Q), fill=150)
    G['spark'] = Glyph().poly([(48, 8), (55, 41), (88, 48), (55, 55), (48, 88), (41, 55), (8, 48), (41, 41)], 2)
    G['speed'] = Glyph().ring(48, 56, 32, 9, 160, 380).line([(48, 56), (64, 38)], 8).circle(48, 56, 7)
    G['chat'] = Glyph().box(12, 18, 84, 66, 14).poly([(28, 62), (50, 62), (28, 82)], 3).circle(32, 42, 5, 0).circle(48, 42, 5, 0).circle(64, 42, 5, 0)
    G['shake'] = Glyph().box(28, 28, 68, 68, 8).line([(14, 38), (14, 58)], 7).line([(82, 38), (82, 58)], 7).line([(38, 14), (58, 14)], 7).line([(38, 82), (58, 82)], 7)
    G['tag'] = Glyph().poly([(16, 16), (48, 16), (84, 52), (52, 84), (16, 48)], 5).circle(32, 32, 7, 0)
    G['swap'] = Glyph().line([(20, 36), (72, 36)], 9).line([(58, 20), (76, 36), (58, 50)], 9).line([(76, 64), (24, 64)], 9).line([(38, 48), (20, 64), (38, 80)], 9)
    G['document'] = Glyph().poly([(24, 12), (58, 12), (76, 30), (76, 84), (24, 84)], 4).line([(36, 44), (64, 44)], 6, 0).line([(36, 57), (64, 57)], 6, 0).line([(36, 70), (54, 70)], 6, 0)
    G['fps'] = Glyph().box(12, 20, 84, 66, 7).box(20, 28, 76, 58, 2, 0).line([(28, 48), (40, 40), (50, 50), (68, 34)], 6).box(34, 72, 62, 80, 4)
    G['home'] = Glyph().poly([(48, 14), (86, 48), (76, 48), (76, 82), (20, 82), (20, 48), (10, 48)], 4).box(39, 54, 57, 84, 3, 0)
    G['search'] = Glyph().ring(41, 41, 24, 10).line([(60, 60), (80, 80)], 13)
    G['rotate'] = Glyph().ring(48, 50, 27, 10, 40, 320).poly([(56, 14), (84, 28), (62, 46)], 3)
    G['move'] = Glyph().line([(48, 16), (48, 80)], 9).line([(16, 48), (80, 48)], 9)
    for dx, dy in ((0, -1), (0, 1), (1, 0), (-1, 0)):
        c = np.array([48 + dx * 36, 48 + dy * 36])
        n = np.array([-dy, dx]) * 12
        G['move'].poly([tuple(c + np.array([dx, dy]) * 3), tuple(c + n - np.array([dx, dy]) * 12), tuple(c - n - np.array([dx, dy]) * 12)], 2)
    G['heart_flat'] = Glyph().circle(33, 36, 19).circle(63, 36, 19).poly([(17, 46), (79, 46), (48, 80)], 4).poly([(30, 40), (66, 40), (48, 70)], 4)
    G['crown_flat'] = Glyph().poly([(16, 30), (32, 48), (48, 20), (64, 48), (80, 30), (74, 72), (22, 72)], 4).circle(16, 27, 6).circle(48, 17, 6).circle(80, 27, 6)
    G['bell'] = Glyph().poly([(48, 16), (64, 22), (70, 38), (72, 58), (82, 70), (14, 70), (24, 58), (26, 38), (32, 22)], 4).circle(48, 78, 9).circle(48, 14, 6)
    G['cloud'] = Glyph().circle(34, 54, 18).circle(54, 42, 22).circle(68, 58, 15).box(22, 52, 78, 73, 10)
    G['share'] = Glyph().line([(28, 48), (68, 26)], 8).line([(28, 48), (68, 70)], 8).circle(26, 48, 12).circle(70, 25, 12).circle(70, 71, 12)
    G['back'] = Glyph().line([(26, 34), (60, 34), (74, 48), (60, 66), (34, 66)], 10).poly([(32, 14), (32, 54), (10, 34)], 3)
    G['user'] = Glyph().circle(48, 32, 18).box(16, 56, 80, 84, 16)
    G['question'] = Glyph().ring(48, 34, 18, 11, 180, 420).line([(57, 49), (48, 57), (48, 62)], 11).circle(48, 80, 7)
    G['wifi'] = Glyph().ring(48, 74, 50, 9, 225, 315).ring(48, 74, 32, 9, 225, 315).circle(48, 72, 9)
    G['wifi_off'] = Glyph().ring(48, 74, 50, 9, 225, 315).ring(48, 74, 32, 9, 225, 315).circle(48, 72, 9).line([(18, 14), (80, 84)], 18, 0).line([(18, 14), (80, 84)], 8)
    G['cart'] = Glyph().line([(10, 20), (24, 20), (34, 58), (72, 58)], 8).poly([(27, 30), (82, 30), (74, 52), (33, 52)], 3).circle(40, 76, 8).circle(68, 76, 8)
    G['flag'] = Glyph().line([(24, 14), (24, 84)], 9).poly([(28, 18), (76, 18), (64, 34), (76, 52), (28, 52)], 3)
    G['list'] = Glyph().circle(20, 26, 7).circle(20, 48, 7).circle(20, 70, 7).line([(38, 26), (80, 26)], 9).line([(38, 48), (80, 48)], 9).line([(38, 70), (80, 70)], 9)
    G['download'] = Glyph().line([(48, 14), (48, 54)], 11).line([(30, 38), (48, 56), (66, 38)], 11).line([(18, 60), (18, 78), (78, 78), (78, 60)], 9)
    G['map'] = Glyph().poly([(12, 24), (34, 14), (34, 72), (12, 82)], 3).poly([(38, 14), (58, 24), (58, 82), (38, 72)], 3).poly([(62, 24), (84, 14), (84, 72), (62, 82)], 3)
    G['expand'] = Glyph().line([(34, 18), (18, 18), (18, 34)], 9).line([(62, 18), (78, 18), (78, 34)], 9).line([(34, 78), (18, 78), (18, 62)], 9).line([(62, 78), (78, 78), (78, 62)], 9)
    G['wrench'] = Glyph().line([(28, 72), (58, 40)], 16).circle(64, 32, 20).poly([(64, 32), (92, 24), (72, 4)], 3, 0).circle(28, 72, 4, 0)
    return {k: v.out() for k, v in G.items()}


def pack(items, width, pad=3):
    """Полочная упаковка; возвращает размер и координаты (x, y сверху)."""
    order = sorted(items, key=lambda k: (-items[k].size[1], -items[k].size[0], k))
    x = y = row = 0
    pos = {}
    for k in order:
        w, h = items[k].size
        if x + w + pad > width:
            x, y, row = 0, y + row, 0
        pos[k] = (x + pad, y + pad)
        x += w + pad * 2
        row = max(row, h + pad * 2)
    return y + row, pos


def bleed(im, steps=4):
    """Растягивает цвет за край прозрачности, чтобы при фильтрации не было тёмной каймы."""
    a = np.asarray(im).astype(np.float32)
    rgb, al = a[..., :3].copy(), a[..., 3] > 8
    for _ in range(steps):
        s, w = np.zeros_like(rgb), np.zeros(al.shape, np.float32)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            m = np.roll(al, (dy, dx), (0, 1))
            s += np.roll(rgb, (dy, dx), (0, 1)) * m[..., None]
            w += m
        new = (~al) & (w > 0)
        rgb[new] = s[new] / w[new][:, None]
        al = al | new
    a[..., :3] = rgb
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def main():
    os.makedirs(UI, exist_ok=True)
    if '--fast' not in sys.argv:
        models()
    table = dict(UI3D, **content())
    table.update(ICON)
    items = {}
    for k, s, im in shots(table):
        items[k] = soften(fit(im, s[5])) if s[3] == 'p' else fit(im, s[5])
    items.update(glyphs())
    h, pos = pack(items, 2048)
    H = (h + 255) // 256 * 256
    atlas = Image.new('RGBA', (2048, H), (0, 0, 0, 0))
    rows = []
    for k, im in items.items():
        atlas.paste(im, pos[k])
        rows.append(f'{k} {pos[k][0]} {H - pos[k][1] - im.size[1]} {im.size[0]} {im.size[1]}')
    a = np.asarray(bleed(atlas)).copy()
    # Младшие разряды цвета глазу не видны, а картинка без них весит почти вдвое меньше.
    rgb = a[..., :3].astype(np.int32)
    a[..., :3] = np.where(a[..., 3:] > 0, np.clip((rgb + 2) // 4 * 4 + rgb // 85, 0, 255), 0)
    a[..., 3] = np.where(a[..., 3] < 6, 0, np.where(a[..., 3] > 250, 255, a[..., 3] // 4 * 4))
    Image.fromarray(a, 'RGBA').save(os.path.join(UI, 'icons.png'), optimize=True)
    with open(os.path.join(UI, 'icons.txt'), 'w') as f:
        f.write('\n'.join(sorted(rows)) + '\n')
    print(f'{len(items)} иконок, атлас 2048x{H}, занято {h} строк, {os.path.getsize(os.path.join(UI, "icons.png")) // 1024} КБ')


if __name__ == '__main__':
    main()
