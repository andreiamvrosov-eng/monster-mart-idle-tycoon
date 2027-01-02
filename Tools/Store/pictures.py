"""Картинки для страницы игры в Google Play: снимки экрана 1080×1920 на трёх языках и большая картинка 1024×500.
Кадры снимаются из настоящего кода игры на стенде Tools/Preview, сверху добавляется только подпись.
Запуск: python3 pictures.py [папка для черновиков]"""
import os
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
STAND, VIEWER = os.path.join(HERE, '../Preview/Desktop'), os.path.join(HERE, '../Preview/Viewer')
OUT = os.path.abspath(os.path.join(HERE, '../../Docs/Store'))
FONT = os.path.join(HERE, '../Art/fonts/Nunito-Black.ttf')
W, H = 1080, 1920
INK, GOLD = (23, 8, 54), (255, 212, 71)
ART = os.path.join(HERE, '../Art')
RES = os.path.abspath(os.path.join(HERE, '../../UnityProject/Assets/MonsterMart/Resources'))
# Кадр, подпись; часть в звёздочках — золотом. Подписи заданы владельцем (раздел 67 задания), кадры — настоящая игра.
CAPTIONS = {
    'ru': [('build', 'ПОСТРОЙ МАГАЗИН\n*ДЛЯ МОНСТРОВ!*'), ('customers', 'ОБСЛУЖИВАЙ\n*ЧУДНЫХ ПОКУПАТЕЛЕЙ!*'), ('robots', 'НАНИМАЙ\n*РОБОТОВ!*'), ('billions', 'СТАНЬ\n*МИЛЛИАРДЕРОМ!*'),
           ('secrets', 'НАЙДИ СЕКРЕТНЫХ\n*МОНСТРОВ!*'), ('worlds', 'ОТКРЫВАЙ\n*НОВЫЕ МИРЫ!*'), ('giant', 'ВСТРЕЧАЙ\n*ВЕЛИКАНОВ!*'), ('empire', 'ПОСТРОЙ\n*СВОЮ ИМПЕРИЮ!*')],
    'en': [('build', 'BUILD YOUR\n*MONSTER STORE!*'), ('customers', 'SERVE CRAZY\n*CUSTOMERS!*'), ('robots', 'HIRE\n*ROBOTS!*'), ('billions', 'BECOME A\n*BILLIONAIRE!*'),
           ('secrets', 'DISCOVER SECRET\n*MONSTERS!*'), ('worlds', 'UNLOCK\n*NEW WORLDS!*'), ('giant', 'MEET GIANT\n*CUSTOMERS!*'), ('empire', 'BUILD YOUR\n*EMPIRE!*')],
    'cs': [('build', 'POSTAV OBCHOD\n*PRO PŘÍŠERKY!*'), ('customers', 'OBSLUHUJ BLÁZNIVÉ\n*ZÁKAZNÍKY!*'), ('robots', 'NAJÍMEJ\n*ROBOTY!*'), ('billions', 'STAŇ SE\n*MILIARDÁŘEM!*'),
           ('secrets', 'OBJEVUJ TAJNÉ\n*PŘÍŠERKY!*'), ('worlds', 'ODEMYKEJ\n*NOVÉ SVĚTY!*'), ('giant', 'POTKEJ OBŘÍ\n*ZÁKAZNÍKY!*'), ('empire', 'VYBUDUJ\n*SVÉ IMPÉRIUM!*')]}
SCENES = 'abcde'


def run(folder, *args):
    subprocess.run(['dotnet', 'run', '--no-build', '--', *args], cwd=folder, check=True, stdout=subprocess.DEVNULL)


def backdrop(w, h, cy=.42, rays=11):
    """Фиолетовый фон с лучами, как у значка игры."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = (x - w / 2) / w, (y - h * cy) / w
    r, a = np.hypot(dx, dy), np.arctan2(dy, dx)
    c = [np.array(v, np.float32) for v in ((142, 92, 246), (91, 44, 200), (38, 14, 96))]
    t = np.clip(r / .95, 0, 1)[..., None]
    im = np.where(t < .45, c[0] + (c[1] - c[0]) * (t / .45), c[1] + (c[2] - c[1]) * ((t - .45) / .55))
    beam = np.clip(np.sin(a * rays + .5) * 3 + .5, 0, 1) * np.clip(1.1 - r, 0, 1)
    im += (np.array((186, 140, 255), np.float32) - im) * (beam * .20)[..., None]
    return Image.fromarray(np.clip(im, 0, 255).astype(np.uint8), 'RGB').convert('RGBA')


def rounded(size, radius):
    m = Image.new('L', (size[0] * 2, size[1] * 2), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] * 2 - 1, size[1] * 2 - 1), radius * 2, fill=255)
    return m.resize(size, Image.LANCZOS)


def card(im, shot, x, y, radius=46, border=7):
    """Кадр игры со скруглёнными углами, рамкой и тенью."""
    w, h = shot.size
    shade = Image.new('L', im.size, 0)
    shade.paste(rounded((w + border * 2, h + border * 2), radius + border), (x - border, y - border + 18))
    im.paste(Image.new('RGBA', im.size, (14, 4, 40, 255)), (0, 0), shade.filter(ImageFilter.GaussianBlur(26)).point(lambda v: int(v * .75)))
    frame = rounded((w + border * 2, h + border * 2), radius + border)
    im.paste(Image.new('RGBA', frame.size, (205, 184, 255, 255)), (x - border, y - border), frame)
    im.paste(shot.convert('RGBA'), (x, y), rounded((w, h), radius))


def caption(im, text, top, bottom, width):
    """Подпись в стиле заголовков игры: белый и золотой текст с тёмной обводкой."""
    lines = text.split('\n')
    size = 104
    while True:
        font = ImageFont.truetype(FONT, size)
        if max(font.getlength(s.strip('*')) for s in lines) <= width or size < 40:
            break
        size -= 2
    step = size * 1.16
    y = (top + bottom) / 2 - step * (len(lines) - 1) / 2
    for blur in (True, False):
        layer = Image.new('RGBA', im.size, (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        for i, s in enumerate(lines):
            at = (im.width / 2, y + i * step + (size * .09 if blur else 0))
            d.text(at, s.strip('*'), font=font, anchor='mm', fill=(*INK, 190) if blur else (*(GOLD if s[0] == '*' else (255, 255, 255)), 255),
                   stroke_width=round(size * .10), stroke_fill=(*INK, 190 if blur else 255))
        im.alpha_composite(layer.filter(ImageFilter.GaussianBlur(5)) if blur else layer)


def photograph(code, raw, scene):
    run(STAND, '--out', os.path.join(raw, code), '--script', os.path.join(HERE, f'shots_{scene}.txt'), '--size', '2160x3840', '--shrink', '2', '--safe', '52,32', '--lang', code)


def screens(code, raw):
    folder, target = os.path.join(raw, code), os.path.join(OUT, 'screens', code)
    os.makedirs(target, exist_ok=True)
    for old in os.listdir(target):
        os.remove(os.path.join(target, old))
    base = backdrop(W, H, .16)
    for n, (name, text) in enumerate(CAPTIONS[code], 1):
        shot = Image.open(os.path.join(folder, name + '.png')).convert('RGB')
        im = base.copy()
        w = 876
        card(im, shot.resize((w, round(w * H / W)), Image.LANCZOS), (W - w) // 2, 330)
        caption(im, text, 22, 306, W - 90)
        im.convert('RGB').save(os.path.join(target, '%d_%s.jpg' % (n, name)), quality=90, subsampling=0, optimize=True)


def cut(folder, name, height, flip=False):
    im = Image.open(os.path.join(folder, name + '.png')).convert('RGBA')
    im = im.crop(im.getbbox())
    a = np.asarray(im).astype(np.float32)
    a[..., :3] *= a[..., 3:] / 255
    size = (round(im.width * height / im.height), height)
    a = np.stack([np.asarray(Image.fromarray(a[..., c]).resize(size, Image.LANCZOS)) for c in range(4)], 2)
    a[..., :3] = np.where(a[..., 3:] > 1, a[..., :3] / np.maximum(a[..., 3:], 1) * 255, 0)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    return im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im


CAST = 'sign_3=sign_3:0:3:1:0,hero=i_hero+i_load:186:10:1:0,zombie=zombie:200:8:1:0,ghost=little_ghost:190:8:1:0,dragon=dragon:206:8:1:0,slime=slime:196:10:1:0,robot=robot:196:8:1:0,cat=night_cat:186:8:1:0'


def cast(folder):
    """Портреты без фона: герой значка, гости, вывеска. Нужны большой картинке и последнему кадру ролика."""
    subprocess.run([sys.executable, os.path.join(ART, 'hero.py'), os.path.join(folder, 'res/Models'), 'i_hero', 'i_load'], check=True, stdout=subprocess.DEVNULL)
    run(VIEWER, CAST, '--out', folder, '--cell', '700', '--res', RES + ';' + os.path.join(folder, 'res'))


def feature(raw):
    """Большая картинка: герой значка, гости и вывеска из игры на фоне магазина. Слов, кроме названия, нет."""
    folder = os.path.join(raw, 'feature')
    cast(folder)
    run(STAND, '--out', folder, '--script', os.path.join(HERE, 'wide.txt'), '--size', '4096x2000', '--shrink', '2', '--safe', '0,0')
    im = Image.open(os.path.join(folder, 'wide.png')).convert('RGBA').filter(ImageFilter.GaussianBlur(6))
    w, h = im.size
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    k = np.clip(np.hypot((x - w / 2) / w * 1.5, (y - h * .42) / h * 1.2), 0, 1)
    tint = lambda c, a: Image.fromarray(np.dstack([np.full((h, w), v, np.uint8) for v in c] + [np.clip(a, 0, 255).astype(np.uint8)]), 'RGBA')
    im.alpha_composite(tint((26, 8, 74), 70 + 130 * k))
    im.alpha_composite(tint((168, 96, 255), np.exp(-(((x - w * .70) / 620) ** 2 + ((y - 420) / 430) ** 2)) * 190))
    im.alpha_composite(tint((120, 70, 240), np.exp(-(((x - w * .30) / 640) ** 2 + ((y - 300) / 300) ** 2)) * 150))
    # Имя, высота, центр по горизонтали, нижний край.
    for name, height, cx, base in (('dragon', 560, 1085, 930), ('sign_3', 520, 600, 540), ('ghost', 380, 165, 900), ('cat', 360, 655, 870), ('zombie', 450, 390, 985), ('robot', 455, 905, 1000), ('slime', 270, 660, 985),
                                   ('hero', 1000, 1560, 1030)):
        m = cut(folder, name, height)
        at = (int(cx - m.width / 2), base - height)
        full = Image.new('L', im.size, 0)
        full.paste(m.getchannel('A'), at)
        im.paste(Image.new('RGBA', im.size, (18, 5, 50, 255)), (0, 0), Image.fromarray(np.roll(np.asarray(full.filter(ImageFilter.GaussianBlur(18))), 14, 0)).point(lambda v: int(v * .65)))
        im.paste(m, at, m)
    os.makedirs(OUT, exist_ok=True)
    im.convert('RGB').resize((1024, 500), Image.LANCZOS).save(os.path.join(OUT, 'feature_1024x500.png'), optimize=True)


def main():
    """Запуск: python3 pictures.py [папка черновиков] [feature|ru|en|cs …] — можно переснять только часть."""
    raw = sys.argv[1] if len(sys.argv) > 1 else tempfile.mkdtemp(prefix='store-')
    what = sys.argv[2:] or ['feature', *CAPTIONS]
    for folder in (STAND, VIEWER):
        subprocess.run(['dotnet', 'build', '--nologo', '-v', 'q'], cwd=folder, check=True, stdout=subprocess.DEVNULL)
    # Отрисовка занимает все ядра, поэтому съёмки идут по три.
    codes = [c for c in what if c in CAPTIONS]
    with ThreadPoolExecutor(3) as pool:
        jobs = [pool.submit(photograph, c, raw, s) for c in codes for s in SCENES] + ([pool.submit(feature, raw)] if 'feature' in what else [])
        for j in jobs:
            j.result()
        for j in [pool.submit(screens, c, raw) for c in codes]:
            j.result()
    print('Готово:', OUT)


if __name__ == '__main__':
    main()
