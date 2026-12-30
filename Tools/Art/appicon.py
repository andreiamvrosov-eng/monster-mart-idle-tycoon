"""Значок приложения: адаптивные слои Android, круглый и квадратный варианты, картинка 512×512 для Google Play,
заставка запуска. Для DEVELOPER-сборки — отдельная расцветка с меткой DEV. Запуск: python3 appicon.py"""
import os
import subprocess
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import icons

OUT = os.path.abspath(os.path.join(icons.HERE, '../../UnityProject/Assets/MonsterMart/Branding'))
STORE = os.path.abspath(os.path.join(icons.HERE, '../../Docs/Store'))
FONT = os.path.join(icons.HERE, 'fonts/Nunito-Black.ttf')
# Холст адаптивного значка — 108 dp, видимая часть — 72 dp в середине.
N, VISIBLE = 1536, 1024


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def background(inner, mid, outer, ray, glow):
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    dx, dy = (x - N / 2) / (N / 2), (y - N * .52) / (N / 2)
    r, a = np.hypot(dx, dy), np.arctan2(dy, dx)
    t = np.clip(r / .98, 0, 1)[..., None]
    c = np.where(t < .5, rgb(inner) + (rgb(mid) - rgb(inner)) * (t / .5), rgb(mid) + (rgb(outer) - rgb(mid)) * ((t - .5) / .5))
    rays = np.clip(np.sin(a * 9 + .4) * 3.2 + .5, 0, 1) * np.clip(1.15 - r, 0, 1) * np.clip(r * 3 - .2, 0, 1)
    c = c + (rgb(ray) - c) * (rays * .26)[..., None]
    halo = np.exp(-(r / .43) ** 2)[..., None]
    c = c + (rgb(glow) - c) * halo * .55
    im = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8), 'RGB').convert('RGBA')
    # Несколько искр студийной звездой.
    for sx, sy, s, k in ((.312, .345, 50, 1.), (.700, .318, 34, .85), (.728, .600, 42, .9), (.290, .655, 28, .75)):
        spark(im, N * sx, N * sy, s, k)
    return im


def spark(im, x, y, s, k):
    d = Image.new('L', (int(s * 4), int(s * 4)), 0)
    p, c = ImageDraw.Draw(d), s * 2
    pts = [(c + (s * 1.7 if i % 2 == 0 else s * .34) * np.cos(np.pi / 4 * i), c + (s * 1.7 if i % 2 == 0 else s * .34) * np.sin(np.pi / 4 * i)) for i in range(8)]
    p.polygon(pts, fill=int(255 * k))
    d = d.filter(ImageFilter.GaussianBlur(1.4))
    im.paste(Image.new('RGBA', d.size, (255, 244, 214, 255)), (int(x - c), int(y - c)), d)


def monster():
    """Объёмный знак высокого разрешения из той же модели, что вывеска магазина."""
    icons.SHOTS = dict(logo=('i_logo', 14, 5, 1, 0, 256))
    icons.models()
    d = os.path.join(icons.TMP, 'app')
    subprocess.run(['dotnet', 'run', '--no-build', '--', 'i_logo:14:5:1:0', '--icon', '--out', d, '--cell', '512', '--res', os.path.join(icons.TMP, 'res')], cwd=icons.VIEWER, check=True, stdout=subprocess.DEVNULL)
    im = Image.open(os.path.join(d, 'i_logo.png')).convert('RGBA')
    return im.crop(im.getbbox())


def place(mark, height, cx=.5, cy=.5):
    """Знак на прозрачном холсте с мягкой тенью и светлой каймой."""
    k = height / mark.height
    m = Image.fromarray((np.clip(resize(mark, k), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')
    full = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    full.paste(m, (int(N * cx - m.width / 2), int(N * cy - m.height / 2)))
    a = full.getchannel('A')
    edge = a.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(2.2))
    drop = Image.fromarray(np.roll(np.asarray(a.filter(ImageFilter.GaussianBlur(20))), 26, 0))
    out = Image.composite(Image.new('RGBA', (N, N), (18, 6, 48, 255)), Image.new('RGBA', (N, N), (18, 6, 48, 0)), drop.point(lambda v: int(v * .55)))
    out = Image.alpha_composite(out, Image.composite(Image.new('RGBA', (N, N), (43, 14, 92, 255)), Image.new('RGBA', (N, N), (43, 14, 92, 0)), edge))
    return Image.alpha_composite(out, full)


def resize(im, k):
    a = icons.premul(im)
    size = (max(1, round(im.width * k)), max(1, round(im.height * k)))
    b = np.stack([np.asarray(Image.fromarray(a[..., c]).resize(size, Image.LANCZOS)) for c in range(4)], 2)
    b[..., :3] = np.where(b[..., 3:] > .004, b[..., :3] / np.maximum(b[..., 3:], .004), 0)
    return b


def silhouette():
    """Одноцветный слой для «тематических значков» Android 13+."""
    q = 3
    im = Image.new('L', (N * q, N * q), 0)
    d = ImageDraw.Draw(im)
    s, ox, oy = N * q * .50, N * q * .5, N * q * .535
    at = lambda x, y: (ox + x * s, oy - y * s)
    d.arc([*at(-.20, .66), *at(.20, .16)], 180, 360, fill=255, width=int(s * .062))
    d.polygon([at(-.34, -.44), at(.34, -.44), at(.41, .36), at(-.41, .36)], fill=255)
    for x, y, r in ((-.155, .105, .150), (.185, .130, .108)):
        d.ellipse([*at(x - r, y + r), *at(x + r, y - r)], fill=0)
        d.ellipse([*at(x - r * .5, y + r * .5), *at(x + r * .5, y - r * .5)], fill=255)
    d.polygon([at(x, y) for x, y in ((-.25, -.115), (.25, -.115), (.215, -.235), (.10, -.315), (-.10, -.315), (-.215, -.235))], fill=0)
    for x, w, h in ((-.175, .085, .085), (.170, .085, .085)):
        d.polygon([at(x - w / 2, -.112), at(x + w / 2, -.112), at(x, -.112 - h)], fill=255)
    im = im.resize((N, N), Image.LANCZOS)
    return Image.merge('RGBA', [Image.new('L', (N, N), 255)] * 3 + [im])


def visible(im):
    o = (N - VISIBLE) // 2
    return im.crop((o, o, o + VISIBLE, o + VISIBLE))


def mask(kind):
    m = Image.new('L', (VISIBLE * 2, VISIBLE * 2), 0)
    d = ImageDraw.Draw(m)
    if kind == 'round':
        d.ellipse([8, 8, VISIBLE * 2 - 8, VISIBLE * 2 - 8], fill=255)
    else:
        d.rounded_rectangle([40, 40, VISIBLE * 2 - 40, VISIBLE * 2 - 40], 380, fill=255)
    return m.resize((VISIBLE, VISIBLE), Image.LANCZOS)


def ribbon(im):
    """Метка DEV внизу видимой части."""
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONT, 150)
    y0, y1 = N * .5 + VISIBLE * .235, N * .5 + VISIBLE * .235 + 176
    d.rounded_rectangle([N * .5 - 250, y0, N * .5 + 250, y1], 60, fill=(23, 16, 39, 255), outline=(255, 212, 71, 255), width=12)
    d.text((N * .5, (y0 + y1) / 2 - 4), 'DEV', font=f, fill=(255, 212, 71, 255), anchor='mm')
    return im


def save(im, name, size, folder=OUT):
    b = resize(im, size / im.width)
    a = Image.fromarray((np.clip(b, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')
    a.save(os.path.join(folder, name), optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(STORE, exist_ok=True)
    mark = monster()
    front = place(mark, VISIBLE * .70, .5, .492)
    for prefix, back, top in (('icon', background('#B26BFF', '#6D28D9', '#2A0F63', '#D9B8FF', '#73FF57'), front),
                              ('icon_dev', background('#FFC24A', '#E2611C', '#5B1A0E', '#FFE3B0', '#FFF3C4'), ribbon(front.copy()))):
        save(back, prefix + '_background.png', 432)
        save(top, prefix + '_foreground.png', 432)
        whole = visible(Image.alpha_composite(back, top))
        for kind, name in (('round', '_round.png'), ('square', '_square.png')):
            cut = Image.new('RGBA', whole.size, (0, 0, 0, 0))
            cut.paste(whole, (0, 0), mask(kind))
            save(cut, prefix + name, 192)
        if prefix == 'icon':
            save(whole, 'google_play_icon_512.png', 512, STORE)
    save(silhouette(), 'icon_monochrome.png', 432)
    Image.new('RGB', (64, 64), (0x17, 0x10, 0x27)).save(os.path.join(OUT, 'splash.png'))


if __name__ == '__main__':
    main()
