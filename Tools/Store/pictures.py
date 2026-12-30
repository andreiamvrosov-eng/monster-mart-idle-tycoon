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
# Кадр, подпись; часть в звёздочках — золотом. Только то, что в игре уже есть.
CAPTIONS = {
    'ru': [('home', 'Построй магазин\n*для монстров!*'), ('guests', 'Обслуживай\n*забавных монстров!*'), ('turbo', 'Разгоняй кассу\n*до TURBO!*'),
           ('goods', 'Продавай самые\n*странные товары!*'), ('upgrades', 'Улучшай всё:\n*от полок до вывески!*'), ('growth', 'Из гаража —\n*в неоновый магазин!*')],
    'en': [('home', 'Build your\n*monster store!*'), ('guests', 'Serve\n*crazy customers!*'), ('turbo', 'Tap fast and\n*go TURBO!*'),
           ('goods', 'Sell the\n*weirdest goods!*'), ('upgrades', 'Upgrade shelves,\n*signs and more!*'), ('growth', 'From an old garage\n*to a neon shop!*')],
    'cs': [('home', 'Postav obchod\n*pro příšerky!*'), ('guests', 'Obsluhuj\n*bláznivé zákazníky!*'), ('turbo', 'Rozjeď pokladnu\n*na TURBO!*'),
           ('goods', 'Prodávej\n*nejdivnější zboží!*'), ('upgrades', 'Vylepšuj regály,\n*ceduli i pokladnu!*'), ('growth', 'Ze staré garáže\n*neonový obchod!*')]}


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


def growth(folder):
    """Гараж сверху, магазин снизу: один и тот же угол камеры."""
    out = Image.new('RGB', (W, H))
    half = H // 2
    for i, name in enumerate(('garage', 'shop')):
        shot = Image.open(os.path.join(folder, name + '.png')).convert('RGB')
        out.paste(shot.crop((0, 330, W, 330 + half)), (0, i * half))
    d = ImageDraw.Draw(out)
    d.rectangle((0, half - 5, W, half + 5), fill=(205, 184, 255))
    # Стрелка между «до» и «после».
    big = Image.new('L', (720, 720), 0)
    p = ImageDraw.Draw(big)
    p.ellipse((60, 60, 660, 660), fill=255)
    out.paste((205, 184, 255), (W // 2 - 90, half - 90), big.resize((180, 180), Image.LANCZOS))
    p.rectangle((0, 0, 720, 720), fill=0)
    p.ellipse((86, 86, 634, 634), fill=255)
    out.paste((72, 190, 58), (W // 2 - 90, half - 90), big.resize((180, 180), Image.LANCZOS))
    p.rectangle((0, 0, 720, 720), fill=0)
    p.polygon([(300, 190), (420, 190), (420, 360), (520, 360), (360, 550), (200, 360), (300, 360)], fill=255)
    out.paste((255, 255, 255), (W // 2 - 90, half - 90), big.resize((180, 180), Image.LANCZOS))
    return out


def screens(code, raw):
    folder = os.path.join(raw, code)
    run(STAND, '--out', folder, '--script', os.path.join(HERE, 'shots.txt'), '--size', '2160x3840', '--shrink', '2', '--safe', '52,32', '--lang', code)
    target = os.path.join(OUT, 'screens', code)
    os.makedirs(target, exist_ok=True)
    base = backdrop(W, H, .16)
    for n, (name, text) in enumerate(CAPTIONS[code], 1):
        shot = growth(folder) if name == 'growth' else Image.open(os.path.join(folder, name + '.png')).convert('RGB')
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


def feature(raw):
    """Большая картинка: персонажи и вывеска из игры на фоне магазина. Слов, кроме названия, нет."""
    folder = os.path.join(raw, 'feature')
    run(STAND, '--out', folder, '--script', os.path.join(HERE, 'wide.txt'), '--size', '4096x2000', '--shrink', '2', '--safe', '0,0')
    run(VIEWER, 'sign_3:0:3:1:0:,zombie:158:8:1:0:,skeleton:166:8:1:0:,slime:186:10:1:0:,little_ghost:198:8:1:0:,robot:205:8:1:0:,byte:180:4:1:0:', '--icon', '--out', folder, '--cell', '700')
    im = Image.open(os.path.join(folder, 'wide.png')).convert('RGBA').filter(ImageFilter.GaussianBlur(7))
    w, h = im.size
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    k = np.clip(np.hypot((x - w / 2) / w * 1.5, (y - h * .42) / h * 1.2), 0, 1)
    shade = Image.fromarray(np.dstack([np.full((h, w), 26, np.uint8), np.full((h, w), 8, np.uint8), np.full((h, w), 74, np.uint8), (90 + 120 * k).astype(np.uint8)]), 'RGBA')
    im.alpha_composite(shade)
    glow = Image.fromarray(np.dstack([np.full((h, w), 168, np.uint8), np.full((h, w), 96, np.uint8), np.full((h, w), 255, np.uint8),
                                      (np.exp(-(((x - w / 2) / 760) ** 2 + ((y - 330) / 330) ** 2)) * 165).astype(np.uint8)]), 'RGBA')
    im.alpha_composite(glow)
    # Имя, высота, центр по горизонтали, нижний край.
    for name, height, cx, base in (('skeleton', 690, 520, 985), ('little_ghost', 610, 1535, 965), ('zombie', 790, 235, 1030), ('robot', 830, 1815, 1040),
                                   ('sign_3', 560, 1024, 590), ('slime', 420, 872, 992), ('byte', 330, 1230, 960)):
        m = cut(folder, name, height)
        full = Image.new('L', im.size, 0)
        full.paste(m.getchannel('A'), (int(cx - m.width / 2), base - height))
        im.paste(Image.new('RGBA', im.size, (18, 5, 50, 255)), (0, 0), Image.fromarray(np.roll(np.asarray(full.filter(ImageFilter.GaussianBlur(18))), 14, 0)).point(lambda v: int(v * .6)))
        im.alpha_composite(m, (int(cx - m.width / 2), base - height)) if cx - m.width / 2 >= 0 and base <= h else im.paste(m, (int(cx - m.width / 2), base - height), m)
    os.makedirs(OUT, exist_ok=True)
    im.convert('RGB').resize((1024, 500), Image.LANCZOS).save(os.path.join(OUT, 'feature_1024x500.png'), optimize=True)


def main():
    raw = sys.argv[1] if len(sys.argv) > 1 else tempfile.mkdtemp(prefix='store-')
    for folder in (STAND, VIEWER):
        subprocess.run(['dotnet', 'build', '--nologo', '-v', 'q'], cwd=folder, check=True, stdout=subprocess.DEVNULL)
    # Отрисовка занимает все ядра, поэтому языки идут по два.
    with ThreadPoolExecutor(2) as pool:
        jobs = [pool.submit(feature, raw)] + [pool.submit(screens, code, raw) for code in CAPTIONS]
        for j in jobs:
            j.result()
    print('Готово:', OUT)


if __name__ == '__main__':
    main()
